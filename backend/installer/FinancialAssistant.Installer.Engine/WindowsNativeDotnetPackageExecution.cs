using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

internal enum NativeDotnetPackagePresence { Unknown, Absent, Verified }

// Only an authenticated host supplies these operations. The probe independently verifies the qualified
// package requirement; the launcher accepts only that plan's exact verified offline bytes and fixed arguments.
internal interface INativeDotnetPackageOperations
{
    ValueTask<Guid> ReadBootIdAsync(CancellationToken token);
    ValueTask<NativeDotnetPackagePresence> InspectAsync(NativeApprovedInstallationPlan plan, NativeDotnetPackage package, CancellationToken token);
    // Once started, observe the process outcome before returning; never abandon it on caller cancellation.
    ValueTask<int> InstallOfflineAsync(NativeApprovedInstallationPlan plan, NativeDotnetPackage package);
}

internal sealed class WindowsNativeDotnetPackageExecution(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts,
    INativeDotnetPackageOperations operations, Func<CancellationToken, ValueTask> verifyApprovedTarget, TimeProvider? clock = null)
{
    private const int MaximumReceiptBytes = 2048;
    private static readonly NativeDotnetPackage[] Roster =
        [NativeDotnetPackage.Runtime, NativeDotnetPackage.AspNetCore, NativeDotnetPackage.WindowsDesktop];
    private static readonly Dictionary<NativeDotnetPackage, string> ReceiptNames = Roster.ToDictionary(package => package,
        package => Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes("native-dotnet-install-v1:" + package))) + ".object");

    private enum ReceiptState { Intent, ExitedSuccessfully, RebootRequired }
    private sealed record Receipt(ReceiptState State, Guid BootId);
    private sealed record Snapshot(Guid BootId, NativeInstallationObservation Outcome, NativeDotnetPackage? Next);

    internal static WindowsNativeDotnetPackageExecution CreateVerified(NativeApprovedInstallationPlan plan,
        WindowsNativeApplicationPayloads payloads, ProtectedDirectory receipts,
        Func<CancellationToken, ValueTask> verifyApprovedTarget, TimeProvider? clock = null) =>
        new(plan, receipts, new WindowsNativeDotnetPackageOperations(plan, payloads, verifyApprovedTarget, clock), verifyApprovedTarget, clock);

    internal async ValueTask<NativeInstallationObservation> InspectAsync(CancellationToken token = default)
    {
        try { return (await ReadAsync(token)).Outcome; }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { return NativeInstallationObservation.Unknown; }
    }

    // The caller holds the installation journal lease and a separate operation-owned protected receipt lease.
    // This is the .NET subset only, never evidence that the whole Dependencies step has completed.
    internal async ValueTask<NativeInstallationObservation> ApplyAsync(CancellationToken token = default)
    {
        try
        {
            for (var count = 0; count <= Roster.Length; count++)
            {
                await VerifyAsync(token);
                var current = await ReadAsync(token);
                if (current.Outcome != NativeInstallationObservation.NotApplied) { return current.Outcome; }
                if (count == Roster.Length || current.Next is not { } package) { throw Invalid(); }

                var intent = new Receipt(ReceiptState.Intent, current.BootId);
                await SaveAsync(package, intent, replace: false, token);
                await VerifyAsync(token);
                if (await operations.ReadBootIdAsync(token) != current.BootId ||
                    await operations.InspectAsync(plan, package, token) != NativeDotnetPackagePresence.Absent ||
                    await ReadReceiptAsync(package, token) != intent) { throw Invalid(); }
                await VerifyAsync(token);

                var exitCode = await operations.InstallOfflineAsync(plan, package);
                var result = exitCode switch
                {
                    0 => ReceiptState.ExitedSuccessfully,
                    3010 => ReceiptState.RebootRequired,
                    _ => throw Invalid()
                };
                // A real effect must be recorded even if authorization or caller cancellation changed while it ran.
                await SaveAsync(package, new Receipt(result, current.BootId), replace: true, CancellationToken.None);
                Check(token);
            }
            throw Invalid();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }

    private async ValueTask<Snapshot> ReadAsync(CancellationToken token)
    {
        Check(token);
        var bootId = await operations.ReadBootIdAsync(token);
        if (bootId == Guid.Empty || receipts.ListFiles().Any(name =>
            !ReceiptNames.ContainsValue(name) && !name.EndsWith(".tmp", StringComparison.Ordinal))) { throw Invalid(); }
        var recorded = new Dictionary<NativeDotnetPackage, Receipt>();
        foreach (var package in Roster)
        {
            Check(token);
            var receipt = await ReadReceiptAsync(package, token);
            if (receipt?.State == ReceiptState.Intent) { throw Invalid(); }
            if (receipt is not null) { recorded.Add(package, receipt); }
        }
        if (recorded.Values.Any(receipt => receipt.State == ReceiptState.RebootRequired && receipt.BootId == bootId))
        {
            await CheckBoot();
            return new(bootId, NativeInstallationObservation.RebootRequired, null);
        }
        NativeDotnetPackage? next = null;
        foreach (var package in Roster)
        {
            Check(token);
            var presence = await operations.InspectAsync(plan, package, token);
            if (presence == NativeDotnetPackagePresence.Verified) { continue; }
            if (recorded.ContainsKey(package) || presence != NativeDotnetPackagePresence.Absent) { throw Invalid(); }
            next ??= package;
        }
        await CheckBoot();
        var outcome = next is null ? NativeInstallationObservation.Applied : NativeInstallationObservation.NotApplied;
        return new(bootId, outcome, next);

        async ValueTask CheckBoot()
        {
            if (await operations.ReadBootIdAsync(token) != bootId) { throw Invalid(); }
            Check(token);
        }
    }

    private async ValueTask<Receipt?> ReadReceiptAsync(NativeDotnetPackage package, CancellationToken token)
    {
        var bytes = await receipts.ReadAsync(ReceiptNames[package], MaximumReceiptBytes, token);
        if (bytes is null) { return null; }
        using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 4 });
        var root = document.RootElement;
        if (!root.GetProperty("BootId").TryGetGuid(out var bootId) || bootId == Guid.Empty ||
            !Enum.TryParse<ReceiptState>(root.GetProperty("State").GetString(), out var state) || !Enum.IsDefined(state))
        { throw Invalid(); }
        var receipt = new Receipt(state, bootId);
        if (!bytes.AsSpan().SequenceEqual(Encode(package, receipt))) { throw Invalid(); }
        return receipt;
    }

    private async ValueTask SaveAsync(NativeDotnetPackage package, Receipt receipt, bool replace, CancellationToken token)
    {
        await receipts.WriteAsync(ReceiptNames[package], Encode(package, receipt), replace, token);
        if (await ReadReceiptAsync(package, token) != receipt) { throw Invalid(); }
    }

    private byte[] Encode(NativeDotnetPackage package, Receipt receipt) => JsonSerializer.SerializeToUtf8Bytes(new
    {
        SchemaVersion = 1,
        plan.Request.InstallationId,
        plan.Request.OperationId,
        plan.Request.ApprovedPlanSha256,
        plan.Release.TokenSha256,
        Package = package.ToString(),
        State = receipt.State.ToString(),
        receipt.BootId
    });

    private async ValueTask VerifyAsync(CancellationToken token)
    {
        Check(token);
        await verifyApprovedTarget(token);
        Check(token);
    }

    private void Check(CancellationToken token) => NativeBundleArchive.Check(plan.Release, clock, token);
    private static InvalidOperationException Invalid() => new("Native .NET dependency installation requires operator recovery or verification.");
}
