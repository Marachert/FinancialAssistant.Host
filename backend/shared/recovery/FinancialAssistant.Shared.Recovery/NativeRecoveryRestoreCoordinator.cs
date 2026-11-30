using System.Security.Cryptography;
using FinancialAssistant.Shared.Hosting;

namespace FinancialAssistant.Shared.Recovery;

// Approval and the expected package digest come from the trusted operator catalog, never the imported archive.
public sealed record NativeRecoveryRestoreAuthorization(Guid SourceInstallationId, Guid BackupId,
    string ApprovedPackageSha256, string ApprovedInstallerManifestSha256, string ApplicationVersion,
    Guid TargetInstallationId, Guid RestoreBoundaryId);

public sealed record NativeRecoveryRestoreArtifact(Guid Id, NativeRecoveryResource Resource, int Bytes,
    string PlaintextSha256, int DataSchemaVersion, string? MigrationChecksum);

public sealed class NativeRecoveryRestorePlan
{
    internal NativeRecoveryRestorePlan(NativeRecoveryRestoreAuthorization authorization, NativeRecoveryRestoreArtifact[] artifacts)
    { Authorization = authorization; Artifacts = Array.AsReadOnly(artifacts); }
    public NativeRecoveryRestoreAuthorization Authorization { get; }
    public IReadOnlyList<NativeRecoveryRestoreArtifact> Artifacts { get; }
    public override string ToString() => "Native recovery restore plan (payload and unlock material omitted).";
}

public interface INativeRecoveryRestoreTarget
{
    ValueTask<INativeRecoveryRestoreBoundary> AcquireAsync(NativeRecoveryRestorePlan plan, CancellationToken token);
}

// The privileged adapter independently checks operator-catalog approval and owns the exclusive target lease/journal.
// Reserve a NEW empty target, or resume only this exact approved operation's previously reserved target.
// Failure/disposal preserves partial owned state, never deletes data or activates writers/ingress.
public interface INativeRecoveryRestoreBoundary : IAsyncDisposable
{
    ValueTask<NativeRecoveryRestoreState> InspectAsync(CancellationToken token);
    // Complete only after protected staging is durable; inspection must attest the persisted bytes, not echo the request.
    ValueTask StageAsync(NativeRecoveryRestoreArtifact artifact, ReadOnlyMemory<byte> plaintext, CancellationToken token);
    // Resume the exact owned journal or refuse safely; never erase an existing or mismatched store to retry.
    ValueTask RestoreStagedAsync(CancellationToken token);
    ValueTask<NativeRecoveryRestoreReconciliation> ReconcileAsync(CancellationToken token);
}

public sealed record NativeRecoveryRestoreState(Guid SourceInstallationId, Guid BackupId, Guid TargetInstallationId,
    Guid RestoreBoundaryId, DateTimeOffset ObservedAtUtc, string ApprovedPackageSha256, bool SourceApprovalVerified, bool NewTargetReserved,
    bool ActivationBarrierHeld, bool IngressDisabled,
    bool ScheduledWorkDisabled, bool ExternalProvidersDisabled, long ActiveDatabaseClients, long ActiveReceiptWriters,
    long ReadyMessages, long UnacknowledgedMessages, IReadOnlyList<string> StoppedWriters,
    IReadOnlyList<NativeRecoveryRestoreArtifact> StagedArtifacts, bool RestoreApplied);

public sealed record NativeRecoveryOwnerReconciliation(string Owner, bool SchemaAndKeyAccessVerified,
    bool OwnedStateVerified, bool ConservativeReplayVerified);

public sealed record NativeRecoveryRestoreReconciliation(Guid SourceInstallationId, Guid BackupId, Guid TargetInstallationId,
    Guid RestoreBoundaryId, DateTimeOffset ObservedAtUtc, IReadOnlyList<NativeRecoveryOwnerReconciliation> Owners,
    bool ReceiptObjectsVerified, bool RetentionAndDeletionVerified, bool ProtectedConfigurationRebound, long ExternalRequestsSent);

public sealed class NativeRecoveryPreparedRestore
{
    internal NativeRecoveryPreparedRestore(NativeRecoveryRestoreAuthorization authorization, DateTimeOffset preparedAtUtc)
    { Authorization = authorization; PreparedAtUtc = preparedAtUtc; }
    public NativeRecoveryRestoreAuthorization Authorization { get; }
    public DateTimeOffset PreparedAtUtc { get; }
    public bool PreparedOnly => true;
    public bool ActivationPermitted => false;
    public bool Installed => false;
    public bool ReleaseReady => false;
    public override string ToString() => "Prepared native recovery; activation and installed acceptance are not authorized.";
}

public sealed class NativeRecoveryRestoreCoordinator(TimeProvider? timeProvider = null)
{
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;
    private static readonly string[] Writers = NativeServiceCatalog.Services.Select(service => service.Id).Append("financial-summary").ToArray();
    private static readonly string[] Owners = NativeRecoveryManifest.RequiredResources
        .Where(resource => resource.Kind == NativeRecoveryArtifactKind.Database).Select(resource => resource.Owner).ToArray();

    public async Task<NativeRecoveryPreparedRestore> PrepareAsync(NativeRecoveryPackage package,
        NativeRecoveryRestoreAuthorization authorization, ReadOnlyMemory<byte> operatorPassphrase,
        INativeRecoveryRestoreTarget target, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(package); ArgumentNullException.ThrowIfNull(authorization); ArgumentNullException.ThrowIfNull(target);
        IReadOnlyList<NativeRecoveryCapturedResource> opened = [];
        try
        {
            token.ThrowIfCancellationRequested();
            var manifest = package.Manifest;
            if (authorization.SourceInstallationId != manifest.SourceInstallationId || authorization.BackupId != manifest.BackupId ||
                authorization.TargetInstallationId == Guid.Empty || authorization.TargetInstallationId == manifest.SourceInstallationId ||
                authorization.RestoreBoundaryId == Guid.Empty || authorization.RestoreBoundaryId == manifest.ConsistencyBoundaryId ||
                !Digest(authorization.ApprovedPackageSha256) || !Digest(authorization.ApprovedInstallerManifestSha256) ||
                authorization.ApprovedInstallerManifestSha256 != manifest.InstallerManifestSha256 || authorization.ApplicationVersion != manifest.ApplicationVersion ||
                operatorPassphrase.Length is < 32 or > 1024 || package.ContentSha256(token) != authorization.ApprovedPackageSha256) { throw Invalid(); }

            // Authenticate every resource before the first privileged target acquisition or mutation.
            opened = package.OpenCaptures(operatorPassphrase.Span, token);
            var descriptors = manifest.Artifacts.ToArray();
            if (opened.Count != descriptors.Length || opened.Count != NativeRecoveryManifest.RequiredResources.Count) { throw Invalid(); }
            var artifacts = opened.Select((resource, index) => new NativeRecoveryRestoreArtifact(descriptors[index].Id,
                resource.Resource, resource.Plaintext.Length, Convert.ToHexString(SHA256.HashData(resource.Plaintext.Span)),
                resource.DataSchemaVersion, resource.MigrationChecksum)).ToArray();
            var plan = new NativeRecoveryRestorePlan(authorization with { }, artifacts);
            token.ThrowIfCancellationRequested();
            await using (var boundary = await target.AcquireAsync(plan, token) ?? throw Invalid())
            {
                token.ThrowIfCancellationRequested();
                var progress = await Inspect(boundary, plan, null, null, token);
                for (var index = progress.StagedArtifacts.Count; index < artifacts.Length; index++)
                {
                    token.ThrowIfCancellationRequested();
                    await boundary.StageAsync(artifacts[index], opened[index].Plaintext, token);
                    token.ThrowIfCancellationRequested();
                    await Inspect(boundary, plan, index + 1, false, token);
                }
                if (!progress.RestoreApplied)
                {
                    token.ThrowIfCancellationRequested();
                    await boundary.RestoreStagedAsync(token); token.ThrowIfCancellationRequested();
                    await Inspect(boundary, plan, artifacts.Length, true, token);
                }
                var requestedAt = clock.GetUtcNow();
                token.ThrowIfCancellationRequested();
                var proof = await boundary.ReconcileAsync(token); var now = clock.GetUtcNow(); token.ThrowIfCancellationRequested();
                if (proof is null || !Bound(proof.SourceInstallationId, proof.BackupId, proof.TargetInstallationId, proof.RestoreBoundaryId, authorization) ||
                    !Fresh(proof.ObservedAtUtc, requestedAt, now) || proof.Owners is null || proof.Owners.Count != Owners.Length ||
                    proof.Owners.Any(owner => owner is null || !owner.SchemaAndKeyAccessVerified || !owner.OwnedStateVerified || !owner.ConservativeReplayVerified) ||
                    proof.Owners.Select(owner => owner.Owner).Distinct(StringComparer.Ordinal).Count() != Owners.Length ||
                    !proof.Owners.Select(owner => owner.Owner).ToHashSet(StringComparer.Ordinal).SetEquals(Owners) ||
                    !proof.ReceiptObjectsVerified || !proof.RetentionAndDeletionVerified || !proof.ProtectedConfigurationRebound || proof.ExternalRequestsSent != 0)
                { throw Invalid(); }
                await Inspect(boundary, plan, artifacts.Length, true, token);
            }
            token.ThrowIfCancellationRequested();
            return new NativeRecoveryPreparedRestore(authorization with { }, clock.GetUtcNow());
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
        finally { foreach (var resource in opened) { resource.Dispose(); } }
    }

    private async ValueTask<NativeRecoveryRestoreState> Inspect(INativeRecoveryRestoreBoundary boundary, NativeRecoveryRestorePlan plan,
        int? staged, bool? restored, CancellationToken token)
    {
        token.ThrowIfCancellationRequested(); var requestedAt = clock.GetUtcNow();
        var state = await boundary.InspectAsync(token); var now = clock.GetUtcNow(); token.ThrowIfCancellationRequested();
        if (state is null || !Bound(state.SourceInstallationId, state.BackupId, state.TargetInstallationId, state.RestoreBoundaryId, plan.Authorization) ||
            !Fresh(state.ObservedAtUtc, requestedAt, now) || state.ApprovedPackageSha256 != plan.Authorization.ApprovedPackageSha256 ||
            !state.SourceApprovalVerified || !state.NewTargetReserved || !state.ActivationBarrierHeld || !state.IngressDisabled || !state.ScheduledWorkDisabled ||
            !state.ExternalProvidersDisabled || state.ActiveDatabaseClients != 0 || state.ActiveReceiptWriters != 0 || state.ReadyMessages != 0 ||
            state.UnacknowledgedMessages != 0 || restored.HasValue && state.RestoreApplied != restored.Value || state.StoppedWriters is null || state.StoppedWriters.Count != Writers.Length ||
            state.StoppedWriters.Distinct(StringComparer.Ordinal).Count() != Writers.Length || !state.StoppedWriters.ToHashSet(StringComparer.Ordinal).SetEquals(Writers) ||
            state.StagedArtifacts is null || state.StagedArtifacts.Count < 0 || state.StagedArtifacts.Count > plan.Artifacts.Count ||
            staged.HasValue && state.StagedArtifacts.Count != staged.Value || state.RestoreApplied && state.StagedArtifacts.Count != plan.Artifacts.Count ||
            !state.StagedArtifacts.SequenceEqual(plan.Artifacts.Take(state.StagedArtifacts.Count)))
        { throw Invalid(); }
        return state;
    }

    private static bool Bound(Guid source, Guid backup, Guid target, Guid boundary, NativeRecoveryRestoreAuthorization authorization) =>
        source == authorization.SourceInstallationId && backup == authorization.BackupId && target == authorization.TargetInstallationId && boundary == authorization.RestoreBoundaryId;
    private static bool Fresh(DateTimeOffset observed, DateTimeOffset requested, DateTimeOffset now) =>
        observed.Offset == TimeSpan.Zero && observed >= requested && observed <= now && now - observed <= TimeSpan.FromSeconds(5);
    private static bool Digest(string? value) => value is { Length: 64 } && value.All(character => character is >= '0' and <= '9' or >= 'A' and <= 'F');
    private static InvalidOperationException Invalid() => new("Native recovery preparation or reconciliation is unavailable or invalid.");
}
