using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

// Staging remains read-only here. A future authenticated transaction owns any destination and its atomic publication.
internal sealed class WindowsNativeApplicationPayloads : IAsyncDisposable
{
    private const long MaximumRosterBytes = 4L * 1024 * 1024 * 1024;
    private readonly ProtectedDirectory directory;
    private readonly Dictionary<string, NativeServicePayloadArchive> archives;
    private readonly NativeApprovedInstallationPlan plan;
    private readonly TimeProvider? clock;
    private readonly SemaphoreSlim reader = new(1);
    private bool disposed;

    private WindowsNativeApplicationPayloads(ProtectedDirectory directory, Dictionary<string, NativeServicePayloadArchive> archives,
        NativeApprovedInstallationPlan plan, TimeProvider? clock)
    {
        this.directory = directory;
        this.archives = archives;
        this.plan = plan;
        this.clock = clock;
        Files = new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<NativeApplicationFile>>(
            archives.ToDictionary(item => item.Key, item => item.Value.Files, StringComparer.Ordinal));
    }

    internal IReadOnlyDictionary<string, IReadOnlyList<NativeApplicationFile>> Files { get; }
    internal bool Matches(NativeApprovedInstallationPlan expected) =>
        plan.Request == expected.Request && plan.Release.TokenSha256 == expected.Release.TokenSha256;

    internal static async Task<WindowsNativeApplicationPayloads> OpenAsync(WindowsNativeVerifiedBundle bundle, NativeApprovedInstallationPlan plan,
        string protectedStagingRoot, string operatorSid, TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native application payloads require Windows."); }
        ProtectedDirectory? directory = null;
        var archives = new Dictionary<string, NativeServicePayloadArchive>(StringComparer.Ordinal);
        try
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            if (bundle.Release.TokenSha256 != plan.Release.TokenSha256) { throw Invalid(); }
            var inspection = await NativeBundleArchive.InspectAsync(bundle.Payload, bundle.Release, clock, token);
            NativeBundleArchive.Check(plan.Release, clock, token);
            directory = new ProtectedDirectory(protectedStagingRoot, operatorSid, maximumFiles: 64);
            var marker = await directory.ReadAsync(WindowsNativeBundleStager.MarkerName, 4096, token);
            if (marker is null || !marker.AsSpan().SequenceEqual(WindowsNativeBundleStager.EncodeMarker(plan))) { throw Invalid(); }
            long total = 0;
            foreach (var service in NativeServiceCatalog.Services)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                var payload = inspection.Payloads.Single(item => item.ComponentId == "service-" + service.Id);
                if (payload.Bytes > NativeServicePayloadArchive.MaximumArchiveBytes) { throw Invalid(); }
                var source = directory.OpenRead(payload.Sha256 + ".object", payload.Bytes);
                var archive = await NativeServicePayloadArchive.OpenAsync(source, payload, plan, service.Id, clock, token);
                archives.Add(service.Id, archive);
                total += archive.ExpandedBytes;
                if (total > MaximumRosterBytes) { throw Invalid(); }
            }
            NativeBundleArchive.Check(plan.Release, clock, token);
            return new(directory, archives, plan, clock);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { Release(); throw new OperationCanceledException(token); }
        catch { Release(); throw Invalid(); }

        void Release()
        {
            try { foreach (var archive in archives.Values) { archive.Dispose(); } }
            finally { directory?.Dispose(); }
        }
    }

    // Callers must discard uncommitted destination bytes on failure, cancellation or expiry.
    internal async Task CopyFileAsync(string serviceId, string relativePath, Stream destination, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        await reader.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            NativeBundleArchive.Check(plan.Release, clock, token);
            if (!archives.TryGetValue(serviceId, out var archive)) { throw Invalid(); }
            await archive.CopyAsync(relativePath, destination, token);
            NativeBundleArchive.Check(plan.Release, clock, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch (ObjectDisposedException) when (disposed) { throw; }
        catch { throw Invalid(); }
        finally { reader.Release(); }
    }

    public async ValueTask DisposeAsync()
    {
        await reader.WaitAsync().ConfigureAwait(false);
        try
        {
            if (disposed) { return; }
            disposed = true;
            try { foreach (var archive in archives.Values) { archive.Dispose(); } }
            finally { directory.Dispose(); }
        }
        finally { reader.Release(); }
    }

    private static InvalidOperationException Invalid() => new("Verified native application payloads are unavailable.");
}
