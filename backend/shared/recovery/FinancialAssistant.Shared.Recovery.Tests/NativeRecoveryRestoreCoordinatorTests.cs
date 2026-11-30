using System.Security.Cryptography;
using System.Text;
using FinancialAssistant.Shared.Hosting;
using Xunit;

namespace FinancialAssistant.Shared.Recovery.Tests;

public sealed class NativeRecoveryRestoreCoordinatorTests
{
    [Fact]
    public async Task CompletePreparationAuthenticatesStagesReconcilesAndNeverAuthorizesActivation()
    {
        using var fixture = new Fixture();
        var result = await fixture.Prepare();
        Assert.Equal(new[] { "acquire", "inspect:1", "stage:0", "inspect:2" }, fixture.Events.Take(4));
        Assert.Equal(new[] { "restore", "inspect:32", "reconcile", "inspect:33", "dispose" }, fixture.Events.TakeLast(5));
        Assert.Equal(30, fixture.Staged.Count); Assert.Equal(33, fixture.Inspections); Assert.Equal(1, fixture.Disposals);
        Assert.Equal(fixture.Authorization, result.Authorization); Assert.Equal(fixture.Clock.Now, result.PreparedAtUtc);
        Assert.True(result.PreparedOnly); Assert.False(result.ActivationPermitted); Assert.False(result.Installed); Assert.False(result.ReleaseReady);
        AssertCleared(fixture); Assert.DoesNotContain("synthetic", result.ToString());
        Assert.DoesNotContain(typeof(INativeRecoveryRestoreBoundary).GetMethods(), method => method.Name.Contains("Activate", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("source")]
    [InlineData("backup")]
    [InlineData("digest-length")]
    [InlineData("digest")]
    [InlineData("installer")]
    [InlineData("installer-length")]
    [InlineData("version")]
    [InlineData("target-empty")]
    [InlineData("target-source")]
    [InlineData("boundary-empty")]
    [InlineData("boundary-source")]
    public async Task UnapprovedOrForeignPackageAndInvalidNewTargetNeverAcquireTheTarget(string mutation)
    {
        using var fixture = new Fixture(); var value = fixture.Authorization;
        fixture.Authorization = mutation switch
        {
            "source" => value with { SourceInstallationId = Guid.NewGuid() },
            "backup" => value with { BackupId = Guid.NewGuid() },
            "digest-length" => value with { ApprovedPackageSha256 = "invalid" },
            "digest" => value with { ApprovedPackageSha256 = new string('F', 64) },
            "installer" => value with { ApprovedInstallerManifestSha256 = new string('F', 64) },
            "installer-length" => value with { ApprovedInstallerManifestSha256 = "invalid" },
            "version" => value with { ApplicationVersion = "2.0.0" },
            "target-empty" => value with { TargetInstallationId = Guid.Empty },
            "target-source" => value with { TargetInstallationId = value.SourceInstallationId },
            "boundary-empty" => value with { RestoreBoundaryId = Guid.Empty },
            "boundary-source" => value with { RestoreBoundaryId = fixture.Metadata.ConsistencyBoundaryId },
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare); Assert.Empty(fixture.Events);
    }

    [Fact]
    public async Task WrongUnlockDisposedPackageAndPreCancellationNeverAcquireOrWriteTheTarget()
    {
        using var fixture = new Fixture();
        var correct = fixture.Passphrase[0]; fixture.Passphrase[0] ^= 1;
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare); fixture.Passphrase[0] = correct;
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Coordinator.PrepareAsync(fixture.Package, fixture.Authorization, new byte[31], fixture));
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Coordinator.PrepareAsync(fixture.Package, fixture.Authorization, new byte[1025], fixture));
        fixture.Cancellation.Cancel(); await Assert.ThrowsAnyAsync<OperationCanceledException>(fixture.Prepare);
        Assert.Empty(fixture.Events);
        using var disposed = new Fixture(); disposed.Package.Dispose();
        await Assert.ThrowsAsync<InvalidOperationException>(disposed.Prepare); Assert.Empty(disposed.Events);
    }

    [Fact]
    public async Task MatchingSourceIdsDoNotAuthorizeDifferentEncryptedPackageBytes()
    {
        using var fixture = new Fixture();
        using var replacement = NativeRecoveryPackage.Create(fixture.Metadata, fixture.Captures, fixture.Passphrase);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Coordinator.PrepareAsync(replacement, fixture.Authorization, fixture.Passphrase, fixture));
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData("acquire")]
    [InlineData("inspect:1")]
    [InlineData("stage:0")]
    [InlineData("stage:15")]
    [InlineData("stage:29")]
    [InlineData("inspect:16")]
    [InlineData("inspect:31")]
    [InlineData("restore")]
    [InlineData("inspect:32")]
    [InlineData("reconcile")]
    [InlineData("inspect:33")]
    [InlineData("dispose")]
    public async Task FailuresPreserveAnInactiveTargetAndClearAllExposedPlaintext(string stage)
    {
        using var fixture = new Fixture { FailAt = stage };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare);
        Assert.Null(error.InnerException); Assert.DoesNotContain("private-fixture-diagnostic", error.ToString());
        Assert.Equal(stage == "acquire" ? 0 : 1, fixture.Disposals); AssertCleared(fixture);
    }

    [Theory]
    [InlineData("acquire")]
    [InlineData("stage:0")]
    [InlineData("stage:15")]
    [InlineData("stage:29")]
    [InlineData("inspect:31")]
    [InlineData("restore")]
    [InlineData("reconcile")]
    [InlineData("inspect:33")]
    [InlineData("dispose")]
    public async Task CallerCancellationAtEveryPhaseReleasesOnlyTheLeaseAndClearsPlaintext(string stage)
    {
        using var fixture = new Fixture { CancelAt = stage };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(fixture.Prepare);
        Assert.Equal(stage == "acquire" ? 0 : 1, fixture.Disposals); AssertCleared(fixture);
    }

    [Fact]
    public async Task AcquisitionReturningALeaseAfterCancellationDoesNotStageAnyResource()
    {
        using var fixture = new Fixture { CancelAt = "acquire", IgnoreAcquireCancellation = true };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(fixture.Prepare);
        Assert.Equal(new[] { "acquire", "dispose" }, fixture.Events); Assert.Empty(fixture.Exposed);
    }

    [Fact]
    public async Task ForeignCancellationIsSanitizedRatherThanReportedAsCallerCancellation()
    {
        using var fixture = new Fixture { FailAt = "foreign-cancellation" };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare); Assert.Empty(fixture.Exposed);
    }

    [Theory]
    [InlineData("source")]
    [InlineData("backup")]
    [InlineData("target")]
    [InlineData("boundary")]
    [InlineData("cached")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("offset")]
    [InlineData("existing-target")]
    [InlineData("approval")]
    [InlineData("approved-digest")]
    [InlineData("activation-barrier")]
    [InlineData("ingress")]
    [InlineData("scheduled")]
    [InlineData("providers")]
    [InlineData("database-clients")]
    [InlineData("negative-clients")]
    [InlineData("receipt-writers")]
    [InlineData("ready")]
    [InlineData("unacknowledged")]
    [InlineData("missing-writer")]
    [InlineData("duplicate-writer")]
    [InlineData("foreign-writer")]
    [InlineData("null-writers")]
    [InlineData("missing-artifact")]
    [InlineData("duplicate-artifact")]
    [InlineData("foreign-artifact")]
    [InlineData("artifact-order")]
    [InlineData("artifact-digest")]
    [InlineData("artifact-owner")]
    [InlineData("artifact-kind")]
    [InlineData("artifact-size")]
    [InlineData("artifact-schema")]
    [InlineData("artifact-migration")]
    [InlineData("null-artifacts")]
    [InlineData("already-restored")]
    [InlineData("null-proof")]
    public async Task DriftingOrIncompleteStagingProofStopsBeforeRestore(string mutation)
    {
        using var fixture = new Fixture { StateMutation = mutation, MutateOnInspection = 16 };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare);
        Assert.Equal(15, fixture.Exposed.Count); Assert.DoesNotContain("restore", fixture.Events); AssertCleared(fixture);
    }

    [Fact]
    public async Task ExistingTargetIsRefusedBeforeAnyStageAndFinalDriftPreventsAPreparedReceipt()
    {
        using var existing = new Fixture { StateMutation = "existing-target", MutateOnInspection = 1 };
        await Assert.ThrowsAsync<InvalidOperationException>(existing.Prepare); Assert.Empty(existing.Exposed);
        using var drift = new Fixture { StateMutation = "providers", MutateOnInspection = 33 };
        await Assert.ThrowsAsync<InvalidOperationException>(drift.Prepare); Assert.Contains("reconcile", drift.Events); AssertCleared(drift);
    }

    [Fact]
    public async Task CatalogApprovalMustBeIndependentlyVerifiedBeforeStaging()
    {
        using var fixture = new Fixture { StateMutation = "approval", MutateOnInspection = 1 };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare); Assert.Empty(fixture.Exposed);
    }

    [Fact]
    public async Task PreviouslyActivatedTargetsCannotBeReusedAsNewRestoreTargets()
    {
        using var fixture = new Fixture { StateMutation = "activation-barrier", MutateOnInspection = 1 };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare); Assert.Empty(fixture.Exposed);
    }

    [Fact]
    public async Task ExactOwnedPartialJournalResumesWithoutRestagingTheCompletedPrefix()
    {
        using var fixture = new Fixture { FailAt = "stage:15" };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare);
        Assert.Equal(15, fixture.Staged.Count); AssertCleared(fixture);
        fixture.FailAt = null; fixture.Events.Clear();
        var result = await fixture.Prepare();
        Assert.Equal(new[] { "acquire", "inspect:17", "stage:15", "inspect:18" }, fixture.Events.Take(4));
        Assert.Equal(30, fixture.Staged.Count); Assert.False(result.ActivationPermitted); AssertCleared(fixture);
    }

    [Fact]
    public async Task CompletedOwnedRestoreReconcilesAgainWithoutRestagingOrRestoring()
    {
        using var fixture = new Fixture(); await fixture.Prepare(); fixture.Events.Clear();
        var result = await fixture.Prepare();
        Assert.Equal(new[] { "acquire", "inspect:34", "reconcile", "inspect:35", "dispose" }, fixture.Events);
        Assert.Equal(30, fixture.Staged.Count); Assert.True(result.PreparedOnly); AssertCleared(fixture);
    }

    [Fact]
    public async Task MismatchedPartialJournalCannotResumeAndKeepsOwnedStateIntact()
    {
        using var fixture = new Fixture { FailAt = "stage:15" };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare);
        var first = fixture.Staged[0]; fixture.Staged[0] = first with { PlaintextSha256 = new string('F', 64) };
        fixture.FailAt = null; fixture.Events.Clear();
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare);
        Assert.Equal(new[] { "acquire", "inspect:17", "dispose" }, fixture.Events);
        Assert.Equal(15, fixture.Staged.Count); Assert.Equal(new string('F', 64), fixture.Staged[0].PlaintextSha256); AssertCleared(fixture);
    }

    [Fact]
    public async Task MissingRestoreAcknowledgementNeverReachesBusinessReconciliation()
    {
        using var fixture = new Fixture { StateMutation = "already-restored", MutateOnInspection = 32 };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare);
        Assert.Contains("restore", fixture.Events); Assert.DoesNotContain("reconcile", fixture.Events); AssertCleared(fixture);
    }

    [Theory]
    [InlineData("source")]
    [InlineData("backup")]
    [InlineData("target")]
    [InlineData("boundary")]
    [InlineData("cached")]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("offset")]
    [InlineData("missing-owner")]
    [InlineData("duplicate-owner")]
    [InlineData("foreign-owner")]
    [InlineData("keys")]
    [InlineData("state")]
    [InlineData("replay")]
    [InlineData("objects")]
    [InlineData("retention")]
    [InlineData("configuration")]
    [InlineData("provider-send")]
    [InlineData("negative-send")]
    [InlineData("null-owners")]
    [InlineData("null-proof")]
    public async Task EveryOwnerAndObjectConfigurationReplayBoundaryMustReconcile(string mutation)
    {
        using var fixture = new Fixture { ReconciliationMutation = mutation };
        await Assert.ThrowsAsync<InvalidOperationException>(fixture.Prepare); AssertCleared(fixture);
        Assert.Contains("restore", fixture.Events); Assert.Contains("reconcile", fixture.Events);
    }

    [Fact]
    public async Task PublishedPlanIsImmutableAndItsDigestMatchesThePublicSerializedPackage()
    {
        using var fixture = new Fixture { CheckImmutablePlan = true };
        await fixture.Prepare(); Assert.True(fixture.ImmutablePlanChecked); AssertCleared(fixture);
    }

    private static void AssertCleared(Fixture fixture)
    {
        foreach (var memory in fixture.Exposed) { Assert.All(memory.ToArray(), value => Assert.Equal((byte)0, value)); }
        Assert.DoesNotContain(fixture.Events, value => value.Contains("activate", StringComparison.Ordinal) || value.Contains("delete", StringComparison.Ordinal));
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-11-23T00:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Fixture : INativeRecoveryRestoreTarget, INativeRecoveryRestoreBoundary, IDisposable
    {
        public Fixture()
        {
            Metadata = new()
            {
                SchemaVersion = 1,
                SourceInstallationId = Guid.NewGuid(),
                BackupId = Guid.NewGuid(),
                ManifestId = Guid.NewGuid(),
                ConsistencyBoundaryId = Guid.NewGuid(),
                CapturedAtUtc = Clock.Now,
                ApplicationVersion = "1.0.0",
                InstallerManifestSha256 = new string('A', 64),
                PostgresMajorVersion = 18,
                BrokerPolicy = NativeRecoveryBrokerPolicy.DrainedThenRecreate,
                SearchPolicy = NativeRecoverySearchPolicy.RebuildFromOwnedState
            };
            Captures = NativeRecoveryManifest.RequiredResources.Select(resource => new NativeRecoveryCapture
            {
                Owner = resource.Owner,
                Kind = resource.Kind,
                Plaintext = Encoding.UTF8.GetBytes("synthetic-" + resource.Owner + "-" + resource.Kind),
                MigrationChecksum = resource.Kind == NativeRecoveryArtifactKind.Database ? new string('B', 64) : null
            }).ToArray();
            Package = NativeRecoveryPackage.Create(Metadata, Captures, Passphrase);
            using var serialized = new MemoryStream(); Package.WriteTo(serialized);
            Authorization = new(Metadata.SourceInstallationId, Metadata.BackupId, Convert.ToHexString(SHA256.HashData(serialized.ToArray())),
                Metadata.InstallerManifestSha256, Metadata.ApplicationVersion, Guid.NewGuid(), Guid.NewGuid());
            Coordinator = new(Clock);
        }
        public Clock Clock { get; } = new();
        public NativeRecoveryCapture[] Captures { get; }
        public NativeRecoveryManifestDocument Metadata { get; }
        public NativeRecoveryPackage Package { get; }
        public byte[] Passphrase { get; } = Encoding.UTF8.GetBytes("synthetic-independent-operator-recovery-material-only");
        public NativeRecoveryRestoreAuthorization Authorization { get; set; }
        public NativeRecoveryRestoreCoordinator Coordinator { get; }
        public CancellationTokenSource Cancellation { get; } = new();
        public List<string> Events { get; } = new();
        public List<ReadOnlyMemory<byte>> Exposed { get; } = new();
        public List<NativeRecoveryRestoreArtifact> Staged { get; } = new();
        public string? FailAt { get; set; }
        public string? CancelAt { get; init; }
        public bool IgnoreAcquireCancellation { get; init; }
        public string? StateMutation { get; init; }
        public int MutateOnInspection { get; init; }
        public string? ReconciliationMutation { get; init; }
        public bool CheckImmutablePlan { get; init; }
        public bool ImmutablePlanChecked { get; private set; }
        public int Inspections { get; private set; }
        public int Disposals { get; private set; }
        private NativeRecoveryRestorePlan? plan;
        private bool restored;
        public Task<NativeRecoveryPreparedRestore> Prepare() => Coordinator.PrepareAsync(Package, Authorization, Passphrase, this, Cancellation.Token);

        public ValueTask<INativeRecoveryRestoreBoundary> AcquireAsync(NativeRecoveryRestorePlan value, CancellationToken token)
        {
            plan = value;
            if (CheckImmutablePlan)
            {
                var items = Assert.IsAssignableFrom<IList<NativeRecoveryRestoreArtifact>>(value.Artifacts);
                Assert.Throws<NotSupportedException>(() => items[0] = items[0] with { Bytes = 1 }); ImmutablePlanChecked = true;
            }
            Step("acquire", token, IgnoreAcquireCancellation);
            if (FailAt == "foreign-cancellation") { throw new OperationCanceledException(new CancellationToken(true)); }
            return ValueTask.FromResult<INativeRecoveryRestoreBoundary>(this);
        }

        public ValueTask StageAsync(NativeRecoveryRestoreArtifact artifact, ReadOnlyMemory<byte> plaintext, CancellationToken token)
        {
            Exposed.Add(plaintext); Step("stage:" + Staged.Count, token);
            Assert.Equal(artifact.Bytes, plaintext.Length); Assert.Equal(artifact.PlaintextSha256, Convert.ToHexString(SHA256.HashData(plaintext.Span)));
            Staged.Add(artifact); Clock.Now = Clock.Now.AddSeconds(1); return ValueTask.CompletedTask;
        }

        public ValueTask RestoreStagedAsync(CancellationToken token)
        { Step("restore", token); Assert.Equal(30, Staged.Count); restored = true; return ValueTask.CompletedTask; }

        public ValueTask<NativeRecoveryRestoreState> InspectAsync(CancellationToken token)
        {
            Step("inspect:" + ++Inspections, token); var a = plan!.Authorization;
            var value = new NativeRecoveryRestoreState(a.SourceInstallationId, a.BackupId, a.TargetInstallationId, a.RestoreBoundaryId,
                Clock.Now, a.ApprovedPackageSha256, true, true, true, true, true, true, 0, 0, 0, 0,
                NativeServiceCatalog.Services.Select(service => service.Id).Append("financial-summary").ToArray(), Staged.ToArray(), restored);
            if (Inspections != MutateOnInspection) { return ValueTask.FromResult(value); }
            if (StateMutation == "stale") { Clock.Now = Clock.Now.AddSeconds(6); }
            value = StateMutation switch
            {
                "source" => value with { SourceInstallationId = Guid.NewGuid() },
                "backup" => value with { BackupId = Guid.NewGuid() },
                "target" => value with { TargetInstallationId = Guid.NewGuid() },
                "boundary" => value with { RestoreBoundaryId = Guid.NewGuid() },
                "cached" => value with { ObservedAtUtc = Clock.Now.AddTicks(-1) },
                "stale" => value,
                "future" => value with { ObservedAtUtc = Clock.Now.AddSeconds(1) },
                "offset" => value with { ObservedAtUtc = Clock.Now.ToOffset(TimeSpan.FromHours(1)) },
                "existing-target" => value with { NewTargetReserved = false },
                "ingress" => value with { IngressDisabled = false },
                "approval" => value with { SourceApprovalVerified = false },
                "approved-digest" => value with { ApprovedPackageSha256 = new string('F', 64) },
                "activation-barrier" => value with { ActivationBarrierHeld = false },
                "scheduled" => value with { ScheduledWorkDisabled = false },
                "providers" => value with { ExternalProvidersDisabled = false },
                "database-clients" => value with { ActiveDatabaseClients = 1 },
                "receipt-writers" => value with { ActiveReceiptWriters = 1 },
                "negative-clients" => value with { ActiveDatabaseClients = -1 },
                "ready" => value with { ReadyMessages = 1 },
                "unacknowledged" => value with { UnacknowledgedMessages = 1 },
                "missing-writer" => value with { StoppedWriters = value.StoppedWriters.Skip(1).ToArray() },
                "duplicate-writer" => value with { StoppedWriters = value.StoppedWriters.Skip(1).Append(value.StoppedWriters[1]).ToArray() },
                "foreign-writer" => value with { StoppedWriters = value.StoppedWriters.Skip(1).Append("foreign").ToArray() },
                "null-writers" => value with { StoppedWriters = null! },
                "missing-artifact" => value with { StagedArtifacts = Staged.Skip(1).ToArray() },
                "duplicate-artifact" => value with { StagedArtifacts = Staged.Skip(1).Append(Staged[1]).ToArray() },
                "foreign-artifact" => value with { StagedArtifacts = Changed(Staged[0] with { Id = Guid.NewGuid() }) },
                "artifact-order" => value with { StagedArtifacts = Staged.AsEnumerable().Reverse().ToArray() },
                "artifact-digest" => value with { StagedArtifacts = Changed(Staged[0] with { PlaintextSha256 = new string('F', 64) }) },
                "artifact-owner" => value with { StagedArtifacts = Changed(Staged[0] with { Resource = new("foreign", Staged[0].Resource.Kind) }) },
                "artifact-kind" => value with { StagedArtifacts = Changed(Staged[0] with { Resource = Staged[0].Resource with { Kind = NativeRecoveryArtifactKind.Manifest } }) },
                "artifact-size" => value with { StagedArtifacts = Changed(Staged[0] with { Bytes = 1 }) },
                "artifact-schema" => value with { StagedArtifacts = Changed(Staged[0] with { DataSchemaVersion = 2 }) },
                "artifact-migration" => value with { StagedArtifacts = Changed(Staged[0] with { MigrationChecksum = new string('F', 64) }) },
                "null-artifacts" => value with { StagedArtifacts = null! },
                "already-restored" => value with { RestoreApplied = !restored },
                "null-proof" => null!,
                _ => throw new InvalidOperationException()
            };
            return ValueTask.FromResult(value);
        }

        private NativeRecoveryRestoreArtifact[] Changed(NativeRecoveryRestoreArtifact first) => Staged.Select((item, index) => index == 0 ? first : item).ToArray();

        public ValueTask<NativeRecoveryRestoreReconciliation> ReconcileAsync(CancellationToken token)
        {
            Step("reconcile", token); var a = plan!.Authorization;
            var owners = NativeRecoveryManifest.RequiredResources.Where(resource => resource.Kind == NativeRecoveryArtifactKind.Database)
                .Select(resource => new NativeRecoveryOwnerReconciliation(resource.Owner, true, true, true)).ToArray();
            var value = new NativeRecoveryRestoreReconciliation(a.SourceInstallationId, a.BackupId, a.TargetInstallationId, a.RestoreBoundaryId,
                Clock.Now, owners, true, true, true, 0);
            if (ReconciliationMutation is null) { return ValueTask.FromResult(value); }
            if (ReconciliationMutation == "stale") { Clock.Now = Clock.Now.AddSeconds(6); }
            value = ReconciliationMutation switch
            {
                "source" => value with { SourceInstallationId = Guid.NewGuid() },
                "backup" => value with { BackupId = Guid.NewGuid() },
                "target" => value with { TargetInstallationId = Guid.NewGuid() },
                "boundary" => value with { RestoreBoundaryId = Guid.NewGuid() },
                "cached" => value with { ObservedAtUtc = Clock.Now.AddTicks(-1) },
                "stale" => value,
                "future" => value with { ObservedAtUtc = Clock.Now.AddSeconds(1) },
                "offset" => value with { ObservedAtUtc = Clock.Now.ToOffset(TimeSpan.FromHours(1)) },
                "missing-owner" => value with { Owners = owners.Skip(1).ToArray() },
                "duplicate-owner" => value with { Owners = owners.Skip(1).Append(owners[1]).ToArray() },
                "foreign-owner" => value with { Owners = owners.Skip(1).Append(owners[0] with { Owner = "foreign" }).ToArray() },
                "keys" => value with { Owners = owners.Select((owner, index) => index == 0 ? owner with { SchemaAndKeyAccessVerified = false } : owner).ToArray() },
                "state" => value with { Owners = owners.Select((owner, index) => index == 0 ? owner with { OwnedStateVerified = false } : owner).ToArray() },
                "replay" => value with { Owners = owners.Select((owner, index) => index == 0 ? owner with { ConservativeReplayVerified = false } : owner).ToArray() },
                "objects" => value with { ReceiptObjectsVerified = false },
                "retention" => value with { RetentionAndDeletionVerified = false },
                "configuration" => value with { ProtectedConfigurationRebound = false },
                "provider-send" => value with { ExternalRequestsSent = 1 },
                "negative-send" => value with { ExternalRequestsSent = -1 },
                "null-owners" => value with { Owners = null! },
                "null-proof" => null!,
                _ => throw new InvalidOperationException()
            };
            return ValueTask.FromResult(value);
        }

        public ValueTask DisposeAsync()
        { Disposals++; Step("dispose", CancellationToken.None); return ValueTask.CompletedTask; }
        private void Step(string name, CancellationToken token, bool ignoreCancellation = false)
        {
            Events.Add(name);
            if (FailAt == name) { throw new IOException("private-fixture-diagnostic"); }
            if (CancelAt == name) { Cancellation.Cancel(); }
            if (!ignoreCancellation) { token.ThrowIfCancellationRequested(); }
        }
        public void Dispose()
        {
            Package.Dispose(); Cancellation.Dispose(); CryptographicOperations.ZeroMemory(Passphrase);
            foreach (var capture in Captures)
            { if (System.Runtime.InteropServices.MemoryMarshal.TryGetArray(capture.Plaintext, out var bytes)) { CryptographicOperations.ZeroMemory(bytes.AsSpan()); } }
        }
    }
}
