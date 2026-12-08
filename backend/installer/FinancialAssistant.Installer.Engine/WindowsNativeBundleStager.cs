using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

public sealed record NativeBundleStagingResult(int WrittenObjects, int ReusedObjects)
{
    public bool StagedOnly => true;
    public bool NestedPayloadContentsVerified => false;
    public bool ExecutionAuthorized => false;
    public bool Installed => false;
}

public static class WindowsNativeBundleStager
{
    internal static readonly string MarkerName = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes("FinancialAssistant.NativeBundleStaging.v1"))) + ".object";

    internal static byte[] EncodeMarker(NativeApprovedInstallationPlan plan) => JsonSerializer.SerializeToUtf8Bytes(new
    {
        SchemaVersion = 1,
        plan.Request.InstallationId,
        plan.Request.OperationId,
        plan.Request.ApprovedPlanSha256,
        plan.Release.TokenSha256
    });

    // The trusted adapter selects a pre-created protected staging root, separate from the pinned source cache.
    public static async Task<NativeBundleStagingResult> StageAsync(WindowsNativeVerifiedBundle bundle, NativeApprovedInstallationPlan plan,
        string protectedStagingRoot, string operatorSid, TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native staging requires Windows."); }
        ArgumentNullException.ThrowIfNull(bundle); ArgumentNullException.ThrowIfNull(plan);
        try
        {
            NativeBundleArchive.Check(bundle.Release, clock, token);
            if (bundle.Release.TokenSha256 != plan.Release.TokenSha256) { throw Invalid(); }
            var source = bundle.Payload;
            var inspection = await NativeBundleArchive.InspectAsync(source, bundle.Release, clock, token);
            NativeBundleArchive.Check(bundle.Release, clock, token);
            var payloads = inspection.Payloads.GroupBy(payload => payload.Sha256, StringComparer.Ordinal).Select(group =>
            {
                if (group.Any(payload => payload.Bytes != group.First().Bytes)) { throw Invalid(); }
                return group.First();
            }).ToArray();
            var allowed = payloads.Select(payload => payload.Sha256 + ".object").ToHashSet(StringComparer.Ordinal);
            if (allowed.Contains(MarkerName)) { throw Invalid(); }
            var marker = EncodeMarker(plan);
            using var target = new ProtectedDirectory(protectedStagingRoot, operatorSid, maximumFiles: 64);
            NativeBundleArchive.Check(bundle.Release, clock, token);
            var files = target.ListFiles();
            var existingMarker = await target.ReadAsync(MarkerName, 4096, token);
            if (existingMarker is null)
            {
                // Never adopt even digest-matching objects from an unbound/foreign operation.
                if (files.Any(name => !name.EndsWith(".tmp", StringComparison.Ordinal))) { throw Invalid(); }
            }
            else if (!existingMarker.AsSpan().SequenceEqual(marker) || files.Any(name => name != MarkerName &&
                !name.EndsWith(".tmp", StringComparison.Ordinal) && !allowed.Contains(name))) { throw Invalid(); }
            foreach (var temporary in files.Where(name => name.EndsWith(".tmp", StringComparison.Ordinal)))
            { NativeBundleArchive.Check(bundle.Release, clock, token); target.DeleteTemporary(temporary); }
            if (existingMarker is null)
            {
                NativeBundleArchive.Check(bundle.Release, clock, token);
                await target.WriteAsync(MarkerName, marker, replace: false, token);
            }
            var readback = await target.ReadAsync(MarkerName, 4096, token);
            if (readback is null || !readback.AsSpan().SequenceEqual(marker)) { throw Invalid(); }
            source.Position = 0;
            using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
            var written = 0; var reused = 0;
            foreach (var payload in payloads)
            {
                NativeBundleArchive.Check(bundle.Release, clock, token);
                var name = payload.Sha256 + ".object";
                if (target.ListFiles().Contains(name, StringComparer.Ordinal))
                {
                    using var existing = target.OpenRead(name, payload.Bytes);
                    await NativeStreamIntegrity.VerifyAsync(existing, payload.Bytes, Convert.FromHexString(payload.Sha256), token: token);
                    reused++;
                }
                else
                {
                    using var input = archive.GetEntry(NativeBundleArchive.EntryName(payload.ComponentId))!.Open();
                    await target.WriteFromAsync(name, input, payload.Bytes, Convert.FromHexString(payload.Sha256), token);
                    written++;
                }
                NativeBundleArchive.Check(bundle.Release, clock, token);
            }
            NativeBundleArchive.Check(bundle.Release, clock, token);
            return new(written, reused);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }
    private static InvalidOperationException Invalid() => new("Native operation-owned staging is unavailable or invalid.");
}
