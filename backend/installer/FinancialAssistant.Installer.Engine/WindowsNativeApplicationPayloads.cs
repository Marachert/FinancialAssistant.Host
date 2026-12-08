using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

internal enum NativeDotnetPackage { Runtime, AspNetCore, WindowsDesktop }

// Staging remains read-only here. A future authenticated transaction owns any destination and its atomic publication.
internal sealed class WindowsNativeApplicationPayloads : IAsyncDisposable
{
    private const long MaximumRosterBytes = 4L * 1024 * 1024 * 1024;
    private const long MaximumRuntimePackageBytes = 128L * 1024 * 1024;
    private static readonly (NativeDotnetPackage Package, string Component)[] RuntimeRoster =
    [
        (NativeDotnetPackage.Runtime, "package-dotnet-runtime"),
        (NativeDotnetPackage.AspNetCore, "package-aspnet-runtime"),
        (NativeDotnetPackage.WindowsDesktop, "package-desktop-runtime")
    ];
    private readonly ProtectedDirectory directory;
    private readonly Dictionary<string, NativeServicePayloadArchive> archives;
    private readonly Dictionary<NativeDotnetPackage, (NativeBundlePayload Payload, Stream Source)> runtimePackages;
    private readonly NativeApprovedInstallationPlan plan;
    private readonly TimeProvider? clock;
    private readonly SemaphoreSlim reader = new(1);
    private bool disposed;

    private WindowsNativeApplicationPayloads(ProtectedDirectory directory, Dictionary<string, NativeServicePayloadArchive> archives,
        Dictionary<NativeDotnetPackage, (NativeBundlePayload Payload, Stream Source)> runtimePackages,
        NativeApprovedInstallationPlan plan, TimeProvider? clock)
    {
        this.directory = directory;
        this.archives = archives;
        this.runtimePackages = runtimePackages;
        this.plan = plan;
        this.clock = clock;
        Files = new System.Collections.ObjectModel.ReadOnlyDictionary<string, IReadOnlyList<NativeApplicationFile>>(
            archives.ToDictionary(item => item.Key, item => item.Value.Files, StringComparer.Ordinal));
    }

    internal IReadOnlyDictionary<string, IReadOnlyList<NativeApplicationFile>> Files { get; }
    internal bool Matches(NativeApprovedInstallationPlan expected) =>
        plan.Request == expected.Request && plan.Release.TokenSha256 == expected.Release.TokenSha256;

    internal NativeBundlePayload DescribeRuntimePackage(NativeDotnetPackage package, NativeApprovedInstallationPlan expected)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        return Matches(expected) && runtimePackages.TryGetValue(package, out var held) ? held.Payload : throw Invalid();
    }

    internal static async Task<WindowsNativeApplicationPayloads> OpenAsync(WindowsNativeVerifiedBundle bundle, NativeApprovedInstallationPlan plan,
        string protectedStagingRoot, string operatorSid, TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native application payloads require Windows."); }
        ProtectedDirectory? directory = null;
        var archives = new Dictionary<string, NativeServicePayloadArchive>(StringComparer.Ordinal);
        var packages = new Dictionary<NativeDotnetPackage, (NativeBundlePayload Payload, Stream Source)>();
        try
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            if (bundle.Release.TokenSha256 != plan.Release.TokenSha256) { throw Invalid(); }
            var inspection = await NativeBundleArchive.InspectAsync(bundle.Payload, bundle.Release, clock, token);
            NativeBundleArchive.Check(plan.Release, clock, token);
            directory = new ProtectedDirectory(protectedStagingRoot, operatorSid, maximumFiles: 64);
            var marker = await directory.ReadAsync(WindowsNativeBundleStager.MarkerName, 4096, token);
            if (marker is null || !marker.AsSpan().SequenceEqual(WindowsNativeBundleStager.EncodeMarker(plan))) { throw Invalid(); }
            foreach (var (id, component) in RuntimeRoster)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                var payload = inspection.Payloads.Single(item => item.ComponentId == component);
                if (payload.Format != "exe" || payload.Bytes > MaximumRuntimePackageBytes) { throw Invalid(); }
                var source = directory.OpenRead(payload.Sha256 + ".object", payload.Bytes);
                packages.Add(id, (payload, source));
                await NativeStreamIntegrity.VerifyAsync(source, payload.Bytes, Convert.FromHexString(payload.Sha256), token: token);
            }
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
            return new(directory, archives, packages, plan, clock);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { Release(); throw new OperationCanceledException(token); }
        catch { Release(); throw Invalid(); }

        void Release() => DisposeSources(archives, packages, directory);
    }

    // This only binds bytes to the plan. Discard an incomplete copy; publication needs independent live authorization.
    internal async Task<NativeBundlePayload> CopyRuntimePackageAsync(NativeDotnetPackage package, NativeApprovedInstallationPlan expected,
        Stream destination, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(destination);
        await reader.WaitAsync(token).ConfigureAwait(false);
        try
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            NativeBundleArchive.Check(plan.Release, clock, token);
            if (!Matches(expected) || !runtimePackages.TryGetValue(package, out var held)) { throw Invalid(); }
            held.Source.Position = 0;
            await NativeStreamIntegrity.VerifyAsync(held.Source, held.Payload.Bytes, Convert.FromHexString(held.Payload.Sha256),
                destination, token);
            NativeBundleArchive.Check(plan.Release, clock, token);
            return held.Payload;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch (ObjectDisposedException) when (disposed) { throw; }
        catch { throw Invalid(); }
        finally { reader.Release(); }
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
            DisposeSources(archives, runtimePackages, directory);
        }
        finally { reader.Release(); }
    }

    private static void DisposeSources(Dictionary<string, NativeServicePayloadArchive> archives,
        Dictionary<NativeDotnetPackage, (NativeBundlePayload Payload, Stream Source)> packages, ProtectedDirectory? directory)
    {
        try { foreach (var archive in archives.Values) { archive.Dispose(); } }
        finally
        {
            try { foreach (var (_, source) in packages.Values) { source.Dispose(); } }
            finally { directory?.Dispose(); }
        }
    }

    private static InvalidOperationException Invalid() => new("Verified native installation payloads are unavailable.");
}
