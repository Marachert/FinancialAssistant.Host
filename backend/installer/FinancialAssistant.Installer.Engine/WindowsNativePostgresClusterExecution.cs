using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text.Json;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

internal enum NativePostgresClusterPresence { Unknown, OwnedEmpty, Initialized }
internal sealed record NativePostgresClusterFacts(NativePostgresClusterPresence Presence, ulong SystemIdentifier);

// Supplied by the authorized Windows worker, not wizard input. Observations must prove the exact protected
// directory, service ownership, installed major and catalog identity. Initialization uses the bound initdb
// under the database owner, a protected secret source, and must not start a database service.
internal interface INativePostgresClusterOperations
{
    ValueTask<NativePostgresClusterFacts> InspectAsync(NativeApprovedInstallationPlan plan, CancellationToken token);
    // Return only after observing a clean exit. Once started, do not abandon the process on caller cancellation.
    ValueTask InitializeAsync(NativeApprovedInstallationPlan plan);
}

internal sealed class WindowsNativePostgresClusterExecution(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts,
    INativePostgresClusterOperations operations, Func<CancellationToken, ValueTask> verifyApprovedTarget, TimeProvider? clock = null)
{
    private const int MaximumReceiptBytes = 2048;
    private static readonly string ReceiptName =
        Convert.ToHexString(SHA256.HashData("native-postgres-cluster-v1"u8)) + ".object";
    private sealed record Receipt(string? ClusterSha256);

    internal async ValueTask<NativeInstallationObservation> InspectAsync(CancellationToken token = default)
    {
        try { return await ObserveAsync(token); }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { return NativeInstallationObservation.Unknown; }
    }

    // The caller holds the outer installation journal lease and the dedicated protected PostgreSQL receipt lease.
    internal async ValueTask ApplyAsync(CancellationToken token = default)
    {
        try
        {
            await VerifyAsync(token);
            var before = await ObserveAsync(token);
            if (before == NativeInstallationObservation.Applied) { return; }
            if (before != NativeInstallationObservation.NotApplied) { throw Invalid(); }
            var intent = new Receipt(null);
            await SaveAsync(intent, replace: false, token);
            await VerifyAsync(token);
            if (await ReadReceiptAsync(token) != intent || !IsEmpty(await operations.InspectAsync(plan, token))) { throw Invalid(); }
            await VerifyAsync(token);

            await operations.InitializeAsync(plan);
            // Preserve verified effect evidence before honoring cancellation or expiry after the process exited.
            var actual = await operations.InspectAsync(plan, CancellationToken.None);
            var identity = Identity(actual) ?? throw Invalid();
            await SaveAsync(new Receipt(identity), replace: true, CancellationToken.None);
            Check(token);
            if (await ObserveAsync(token) != NativeInstallationObservation.Applied) { throw Invalid(); }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }

    private async ValueTask<NativeInstallationObservation> ObserveAsync(CancellationToken token)
    {
        Check(token);
        var receipt = await ReadReceiptAsync(token);
        if (receipt is { ClusterSha256: null }) { return NativeInstallationObservation.Unknown; }
        var actual = await operations.InspectAsync(plan, token);
        Check(token);
        if (receipt is null) { return IsEmpty(actual) ? NativeInstallationObservation.NotApplied : NativeInstallationObservation.Unknown; }
        return Identity(actual) == receipt.ClusterSha256 ? NativeInstallationObservation.Applied : NativeInstallationObservation.Unknown;
    }

    private async ValueTask<Receipt?> ReadReceiptAsync(CancellationToken token)
    {
        if (receipts.ListFiles().Any(name => name != ReceiptName && !name.EndsWith(".tmp", StringComparison.Ordinal))) { throw Invalid(); }
        var bytes = await receipts.ReadAsync(ReceiptName, MaximumReceiptBytes, token);
        if (bytes is null) { return null; }
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 4 });
        var value = document.RootElement.GetProperty("ClusterSha256").GetString();
        if (value is not null && !NativeQualifiedReleaseVerifier.Digest(value)) { throw Invalid(); }
        var receipt = new Receipt(value);
        if (!bytes.AsSpan().SequenceEqual(Encode(receipt))) { throw Invalid(); }
        return receipt;
    }

    private async ValueTask SaveAsync(Receipt receipt, bool replace, CancellationToken token)
    {
        await receipts.WriteAsync(ReceiptName, Encode(receipt), replace, token);
        if (await ReadReceiptAsync(token) != receipt) { throw Invalid(); }
    }

    private byte[] Encode(Receipt receipt) => JsonSerializer.SerializeToUtf8Bytes(new
    {
        SchemaVersion = 1,
        plan.Request.InstallationId,
        plan.Request.OperationId,
        plan.Request.ApprovedPlanSha256,
        plan.Release.TokenSha256,
        receipt.ClusterSha256
    });

    private static bool IsEmpty(NativePostgresClusterFacts facts) =>
        facts is { Presence: NativePostgresClusterPresence.OwnedEmpty, SystemIdentifier: 0 };

    private static string? Identity(NativePostgresClusterFacts facts)
    {
        if (facts is not { Presence: NativePostgresClusterPresence.Initialized, SystemIdentifier: > 0 }) { return null; }
        Span<byte> identity = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64LittleEndian(identity, facts.SystemIdentifier);
        return Convert.ToHexString(SHA256.HashData(identity));
    }

    private async ValueTask VerifyAsync(CancellationToken token)
    {
        Check(token);
        await verifyApprovedTarget(token);
        Check(token);
    }

    private void Check(CancellationToken token) => NativeBundleArchive.Check(plan.Release, clock, token);
    private static InvalidOperationException Invalid() => new("Native PostgreSQL cluster initialization requires operator recovery or verification.");
}
