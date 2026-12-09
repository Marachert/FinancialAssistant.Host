using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;
using Microsoft.Win32.SafeHandles;

namespace FinancialAssistant.Installer.Engine;

internal enum NativePostgresTool { Server, Initialize, Control, Client }

internal sealed class NativeApplicationPublication : IDisposable
{
    private readonly List<IDisposable> held;
    private readonly NativeApprovedInstallationPlan plan;
    private readonly bool canonicalRoot;
    private readonly string? runtimeDirectory;
    private readonly string? postgresDirectory;
    private bool disposed;

    internal NativeApplicationPublication(List<IDisposable> held, NativeApprovedInstallationPlan plan, bool canonicalRoot,
        string? runtimeDirectory, string? postgresDirectory)
    {
        this.held = held;
        this.plan = plan;
        this.canonicalRoot = canonicalRoot;
        this.runtimeDirectory = runtimeDirectory;
        this.postgresDirectory = postgresDirectory;
    }

    internal void CheckRegistrationBinding(NativeApprovedInstallationPlan expected, TimeProvider? clock, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        NativeBundleArchive.Check(plan.Release, clock, token);
        if (!canonicalRoot || expected.Request != plan.Request || expected.Release.TokenSha256 != plan.Release.TokenSha256)
        { throw new InvalidOperationException("Native installed files are not bound to this registration."); }
    }

    internal string GetRuntimeInstallerPath(NativeApprovedInstallationPlan expected, NativeDotnetPackage package,
        TimeProvider? clock, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        NativeBundleArchive.Check(plan.Release, clock, token);
        if (runtimeDirectory is null || expected.Request != plan.Request || expected.Release.TokenSha256 != plan.Release.TokenSha256)
        { throw new InvalidOperationException("Native runtime package is not bound to this installation."); }
        return Path.Combine(runtimeDirectory, WindowsNativeApplicationPublisher.RuntimeFileName(package));
    }

    internal string GetPostgresToolPath(NativeApprovedInstallationPlan expected, NativePostgresTool tool, TimeProvider? clock, CancellationToken token)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        NativeBundleArchive.Check(plan.Release, clock, token);
        if (postgresDirectory is null || expected.Request != plan.Request || expected.Release.TokenSha256 != plan.Release.TokenSha256)
        { throw new InvalidOperationException("Native PostgreSQL files are not bound to this installation."); }
        var executable = tool switch
        {
            NativePostgresTool.Server => "postgres.exe",
            NativePostgresTool.Initialize => "initdb.exe",
            NativePostgresTool.Control => "pg_ctl.exe",
            NativePostgresTool.Client => "psql.exe",
            _ => throw new ArgumentOutOfRangeException(nameof(tool))
        };
        return Path.Combine(postgresDirectory, "bin", executable);
    }

    public void Dispose()
    {
        if (disposed) { return; }
        disposed = true;
        for (var i = held.Count - 1; i >= 0; i--) { held[i].Dispose(); }
    }
}

internal static class WindowsNativeApplicationPublisher
{
    private const string Ownership = ".owner";
    private const string LeaseName = ".publish.lock";
    private enum Publication { Application, RuntimePackages, RuntimeFixture, PostgresPackage, PostgresFixture }
    private sealed record PublicationFile(long Bytes, string Sha256, Func<Stream, CancellationToken, Task> Copy);

    // Production uses the same fixed releases root as the SCM command plan.
    internal static Task<NativeApplicationPublication> PublishAsync(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan,
        Func<CancellationToken, ValueTask> verifyAuthorizedTarget, TimeProvider? clock = null, CancellationToken token = default) =>
        PublishCoreAsync(payloads, plan, NativeServicePlan.ReleasesRoot, verifyAuthorizedTarget, clock, token);

    // This root is provided by trusted installer composition, never by a UI or the ZIP.
    internal static async Task<NativeApplicationPublication> PublishCoreAsync(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan,
        string releasesRoot, Func<CancellationToken, ValueTask> verifyAuthorizedTarget, TimeProvider? clock = null, CancellationToken token = default) =>
        await AccessAsync(payloads, plan, releasesRoot, verifyAuthorizedTarget, Publication.Application, publish: true, clock, token) ?? throw Invalid();

    internal static Task<NativeApplicationPublication?> InspectAsync(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan,
        Func<CancellationToken, ValueTask> verifyAuthorizedTarget, TimeProvider? clock = null, CancellationToken token = default) =>
        InspectCoreAsync(payloads, plan, NativeServicePlan.ReleasesRoot, verifyAuthorizedTarget, clock, token);

    internal static Task<NativeApplicationPublication?> InspectCoreAsync(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan,
        string releasesRoot, Func<CancellationToken, ValueTask> verifyAuthorizedTarget, TimeProvider? clock = null, CancellationToken token = default) =>
        AccessAsync(payloads, plan, releasesRoot, verifyAuthorizedTarget, Publication.Application, publish: false, clock, token);

    internal static async Task<NativeApplicationPublication> PublishRuntimePackagesAsync(WindowsNativeApplicationPayloads payloads,
        NativeApprovedInstallationPlan plan, Func<CancellationToken, ValueTask> verifyAuthorizedTarget,
        TimeProvider? clock = null, CancellationToken token = default) =>
        await AccessAsync(payloads, plan, PackageRoot("RuntimePackages"), verifyAuthorizedTarget, Publication.RuntimePackages, publish: true, clock, token) ?? throw Invalid();

    internal static async Task<NativeApplicationPublication> PublishRuntimeFixtureAsync(WindowsNativeApplicationPayloads payloads,
        NativeApprovedInstallationPlan plan, string fixtureRoot, Func<CancellationToken, ValueTask> verifyAuthorizedTarget,
        TimeProvider? clock = null, CancellationToken token = default) =>
        await AccessAsync(payloads, plan, fixtureRoot, verifyAuthorizedTarget, Publication.RuntimeFixture, publish: true, clock, token) ?? throw Invalid();

    internal static async Task<NativeApplicationPublication> PublishPostgresPackageAsync(WindowsNativeApplicationPayloads payloads,
        NativeApprovedInstallationPlan plan, Func<CancellationToken, ValueTask> verifyAuthorizedTarget,
        TimeProvider? clock = null, CancellationToken token = default) =>
        await AccessAsync(payloads, plan, PackageRoot("PostgresPackages"), verifyAuthorizedTarget, Publication.PostgresPackage, publish: true, clock, token)
            ?? throw Invalid();

    internal static Task<NativeApplicationPublication?> InspectPostgresPackageAsync(WindowsNativeApplicationPayloads payloads,
        NativeApprovedInstallationPlan plan, Func<CancellationToken, ValueTask> verifyAuthorizedTarget,
        TimeProvider? clock = null, CancellationToken token = default) =>
        AccessAsync(payloads, plan, PackageRoot("PostgresPackages"), verifyAuthorizedTarget, Publication.PostgresPackage, publish: false, clock, token);

    internal static Task<NativeApplicationPublication?> AccessPostgresFixtureAsync(WindowsNativeApplicationPayloads payloads,
        NativeApprovedInstallationPlan plan, string fixtureRoot, Func<CancellationToken, ValueTask> verifyAuthorizedTarget,
        bool publish, TimeProvider? clock = null, CancellationToken token = default) =>
        AccessAsync(payloads, plan, fixtureRoot, verifyAuthorizedTarget, Publication.PostgresFixture, publish, clock, token);

    internal static string RuntimeFileName(NativeDotnetPackage package) => package switch
    {
        NativeDotnetPackage.Runtime => "dotnet-runtime.exe",
        NativeDotnetPackage.AspNetCore => "aspnetcore-runtime.exe",
        NativeDotnetPackage.WindowsDesktop => "windowsdesktop-runtime.exe",
        _ => throw Invalid()
    };

    private static string PackageRoot(string directory)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native package publication requires Windows."); }
        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        if (!Path.IsPathFullyQualified(programData)) { throw Invalid(); }
        return Path.Combine(programData, "FinancialAssistant", "Installer", directory);
    }

    private static async Task<NativeApplicationPublication?> AccessAsync(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan,
        string releasesRoot, Func<CancellationToken, ValueTask> verifyAuthorizedTarget, Publication purpose,
        bool publish, TimeProvider? clock, CancellationToken token)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native application publication requires Windows."); }
        var held = new List<IDisposable>();
        var transferred = false;
        try
        {
            if (!payloads.Matches(plan)) { throw Invalid(); }
            await Verify();
            var postgres = purpose is Publication.PostgresPackage or Publication.PostgresFixture;
            var runtime = purpose is Publication.RuntimePackages or Publication.RuntimeFixture;
            var productionPackage = purpose is Publication.RuntimePackages or Publication.PostgresPackage;
            var postgresFiles = postgres ? await payloads.DescribePostgresFilesAsync(plan, token) : null;
            if (postgresFiles is not null) { await Verify(); }
            var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(releasesRoot));
            if (!Path.IsPathFullyQualified(releasesRoot) || root.StartsWith(@"\\", StringComparison.Ordinal) ||
                root.IndexOf(':', 2) >= 0 || !string.Equals(root, releasesRoot, StringComparison.Ordinal) ||
                string.Equals(root, Path.GetPathRoot(root), StringComparison.OrdinalIgnoreCase)) { throw Invalid(); }
            var drive = new DriveInfo(Path.GetPathRoot(root)!);
            if (drive.DriveType != DriveType.Fixed || drive.DriveFormat != "NTFS") { throw Invalid(); }
            using var identity = WindowsIdentity.GetCurrent();
            var canonical = productionPackage ||
                purpose == Publication.Application && string.Equals(root, NativeServicePlan.ReleasesRoot, StringComparison.OrdinalIgnoreCase);
            if (purpose is Publication.RuntimeFixture or Publication.PostgresFixture)
            {
                foreach (var production in new[] { PackageRoot("RuntimePackages"), PackageRoot("PostgresPackages"), NativeServicePlan.ReleasesRoot })
                {
                    if (root.Equals(production, StringComparison.OrdinalIgnoreCase) ||
                        root.StartsWith(production + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
                        production.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) { throw Invalid(); }
                }
            }
            // A split-token user's ordinary processes must not be able to rewrite installed binaries.
            var fixtureOwner = canonical ? null : identity.User?.Value ?? throw Invalid();
            var chain = new Stack<string>();
            for (var current = new DirectoryInfo(root); current is not null; current = current.Parent) { chain.Push(current.FullName); }
            while (chain.TryPop(out var path))
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                var ancestor = NativeConfigurationFileHandles.Open(path, directory: true);
                held.Add(ancestor);
                RequireCanonical(ancestor, path);
                if (path == root) { ValidateAcl(ancestor, fixtureOwner, directory: true, requireProtected: true); }
            }
            var operationId = plan.Request.OperationId.ToString("N");
            var target = Path.Combine(root, runtime || postgres ? operationId : plan.Release.ReleaseId);
            var pending = Path.Combine(root, ".pending-" + operationId);
            var leasePath = Path.Combine(root, LeaseName);
            using (var currentLease = NativeConfigurationFileHandles.OpenIfPresent(leasePath, directory: false))
            {
                if (currentLease is not null) { CheckHandle(currentLease, leasePath, fixtureOwner, directory: false); }
                else if (!publish)
                {
                    using var visibleTarget = NativeConfigurationFileHandles.OpenIfPresent(target, directory: true);
                    using var visiblePending = NativeConfigurationFileHandles.OpenIfPresent(pending, directory: true);
                    if (visibleTarget is not null || visiblePending is not null) { throw Invalid(); }
                    await Verify();
                    return null;
                }
            }
            var lease = new FileStream(leasePath, publish ? FileMode.OpenOrCreate : FileMode.Open, FileAccess.ReadWrite, FileShare.None);
            held.Add(lease);
            NativeConfigurationFileHandles.Inspect(lease.SafeFileHandle, directory: false);
            CheckHandle(lease.SafeFileHandle, leasePath, fixtureOwner, directory: false);

            var marker = WindowsNativeBundleStager.EncodeMarker(plan);
            if (runtime) { marker = [.. "runtime-package-publication-v1\n"u8, .. marker]; }
            if (postgres) { marker = [.. "postgres-package-publication-v1\n"u8, .. marker]; }
            var files = new Dictionary<string, PublicationFile>(StringComparer.Ordinal);
            var directories = new HashSet<string>(StringComparer.Ordinal);
            var temporaries = new HashSet<string>(StringComparer.Ordinal);
            if (runtime)
            {
                foreach (var package in Enum.GetValues<NativeDotnetPackage>())
                {
                    var file = payloads.DescribeRuntimePackage(package, plan);
                    Add(RuntimeFileName(package), new(file.Bytes, file.Sha256,
                        (destination, cancellation) => payloads.CopyRuntimePackageAsync(package, plan, destination, cancellation)));
                }
            }
            else if (postgresFiles is not null)
            {
                foreach (var file in postgresFiles)
                    Add(file.RelativePath.Replace('/', Path.DirectorySeparatorChar),
                        new(file.Bytes, file.Sha256, (destination, cancellation) =>
                            payloads.CopyPostgresFileAsync(plan, file.RelativePath, destination, cancellation)));
            }
            else
            {
                foreach (var (service, entries) in payloads.Files)
                    foreach (var file in entries)
                        Add(Path.Combine("services", service, file.RelativePath.Replace('/', Path.DirectorySeparatorChar)),
                            new(file.Bytes, file.Sha256, (destination, cancellation) =>
                                payloads.CopyFileAsync(service, file.RelativePath, destination, cancellation)));
            }

            using (var published = NativeConfigurationFileHandles.OpenIfPresent(target, directory: true))
            {
                if (published is not null)
                {
                    CheckHandle(published, target, fixtureOwner, directory: true);
                    await InspectTree(target, held, complete: true);
                    await Verify();
                    return Transfer();
                }
            }

            using (var previous = NativeConfigurationFileHandles.OpenIfPresent(pending, directory: true))
            {
                if (!publish)
                {
                    if (previous is not null) { await InspectTree(pending, held, complete: false); }
                    await Verify();
                    return null;
                }
                if (previous is null)
                {
                    await Verify();
                    if (!CreateDirectoryW(NativeConfigurationFileHandles.ExtendedLocalPath(pending), IntPtr.Zero)) { throw Invalid(); }
                    using var pendingHandle = NativeConfigurationFileHandles.Open(pending, directory: true);
                    CheckHandle(pendingHandle, pending, fixtureOwner, directory: true);
                    using var stream = CreateFile(Path.Combine(pending, Ownership));
                    await stream.WriteAsync(marker, token);
                    Flush(stream, token);
                }
                else { CheckHandle(previous, pending, fixtureOwner, directory: true); }
            }
            var working = new List<IDisposable>();
            try
            {
                var verifiedExisting = await InspectTree(pending, working, complete: false);
                foreach (var directory in directories.OrderBy(name => name.Length).ThenBy(name => name, StringComparer.Ordinal))
                {
                    NativeBundleArchive.Check(plan.Release, clock, token);
                    var path = Path.Combine(pending, directory);
                    if (CreateDirectoryW(NativeConfigurationFileHandles.ExtendedLocalPath(path), IntPtr.Zero))
                    {
                        var handle = NativeConfigurationFileHandles.Open(path, directory: true);
                        working.Add(handle);
                        CheckHandle(handle, path, fixtureOwner, directory: true);
                    }
                    else
                    {
                        if (Marshal.GetLastWin32Error() != 183) { throw Invalid(); }
                        using var handle = NativeConfigurationFileHandles.Open(path, directory: true);
                        CheckHandle(handle, path, fixtureOwner, directory: true);
                    }
                }
                foreach (var (relative, item) in files)
                {
                    NativeBundleArchive.Check(plan.Release, clock, token);
                    var path = Path.Combine(pending, relative);
                    var temporary = Path.Combine(pending, Temporary(relative));
                    using (var oldTemporary = NativeConfigurationFileHandles.OpenIfPresent(temporary, directory: false))
                    {
                        if (oldTemporary is not null)
                        {
                            CheckHandle(oldTemporary, temporary, fixtureOwner, directory: false);
                            oldTemporary.Dispose();
                            File.Delete(temporary);
                        }
                    }
                    using (var existing = NativeConfigurationFileHandles.OpenIfPresent(path, directory: false))
                    {
                        if (existing is not null)
                        {
                            if (!verifiedExisting.Contains(relative)) { throw Invalid(); }
                            continue;
                        }
                    }
                    using (var stream = CreateFile(temporary))
                    {
                        await item.Copy(stream, token);
                        Flush(stream, token);
                    }
                    NativeBundleArchive.Check(plan.Release, clock, token);
                    if (runtime) { await Verify(); }
                    File.Move(temporary, path, overwrite: false);
                }
            }
            finally { DisposeAll(working); }

            var prepared = new List<IDisposable>();
            try { await InspectTree(pending, prepared, complete: true); }
            finally { DisposeAll(prepared); }
            await Verify();
            // A same-volume, no-replace directory rename publishes only the verified complete tree.
            if (!MoveFileExW(NativeConfigurationFileHandles.ExtendedLocalPath(pending),
                NativeConfigurationFileHandles.ExtendedLocalPath(target), 0x8)) { throw Invalid(); }
            await InspectTree(target, held, complete: true);
            await Verify();
            return Transfer();

            async ValueTask Verify()
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                await verifyAuthorizedTarget(token);
                NativeBundleArchive.Check(plan.Release, clock, token);
                if (purpose is Publication.RuntimePackages or Publication.PostgresPackage)
                {
                    using var impersonation = WindowsIdentity.GetCurrent(ifImpersonating: true);
                    using var administrator = WindowsIdentity.GetCurrent();
                    if (impersonation is not null || !new WindowsPrincipal(administrator).IsInRole(WindowsBuiltInRole.Administrator)) { throw Invalid(); }
                }
            }

            void Add(string relative, PublicationFile file)
            {
                files.Add(relative, file);
                for (var parent = Path.GetDirectoryName(relative); parent is not null && parent.Length != 0; parent = Path.GetDirectoryName(parent))
                { directories.Add(parent); }
                temporaries.Add(Temporary(relative));
            }

            FileStream CreateFile(string path)
            {
                var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, FileOptions.WriteThrough);
                try
                {
                    NativeConfigurationFileHandles.Inspect(file.SafeFileHandle, directory: false);
                    CheckHandle(file.SafeFileHandle, path, fixtureOwner, directory: false);
                    return file;
                }
                catch { file.Dispose(); throw; }
            }

            async Task<HashSet<string>> InspectTree(string tree, List<IDisposable> handles, bool complete)
            {
                var seen = new HashSet<string>(StringComparer.Ordinal);
                var rootHandle = NativeConfigurationFileHandles.Open(tree, directory: true);
                handles.Add(rootHandle);
                CheckHandle(rootHandle, tree, fixtureOwner, directory: true);
                var expectedMarker = Path.Combine(tree, Ownership);
                var ownership = OpenVerifiedFile(expectedMarker);
                handles.Add(ownership);
                if (ownership.Length != marker.Length) { throw Invalid(); }
                var actual = new byte[marker.Length];
                await ownership.ReadExactlyAsync(actual, token);
                if (!actual.AsSpan().SequenceEqual(marker)) { throw Invalid(); }
                await InspectDirectory(tree, "");
                if (complete && seen.Count != files.Count) { throw Invalid(); }
                return seen;

                async Task InspectDirectory(string path, string relative)
                {
                    NativeBundleArchive.Check(plan.Release, clock, token);
                    if (relative.Length != 0)
                    {
                        var handle = NativeConfigurationFileHandles.Open(path, directory: true);
                        handles.Add(handle);
                        CheckHandle(handle, path, fixtureOwner, directory: true);
                    }
                    foreach (var child in Directory.EnumerateFileSystemEntries(path))
                    {
                        NativeBundleArchive.Check(plan.Release, clock, token);
                        var name = Path.Combine(relative, Path.GetFileName(child));
                        if (name == Ownership) { continue; }
                        if (directories.Contains(name)) { await InspectDirectory(child, name); }
                        else if (files.TryGetValue(name, out var entry))
                        {
                            if (!seen.Add(name)) { throw Invalid(); }
                            var stream = OpenVerifiedFile(child);
                            handles.Add(stream);
                            if (stream.Length != entry.Bytes) { throw Invalid(); }
                            await NativeStreamIntegrity.VerifyAsync(stream, entry.Bytes, Convert.FromHexString(entry.Sha256), token: token);
                        }
                        else if (!complete && temporaries.Contains(name)) { using var temp = OpenVerifiedFile(child); }
                        else { throw Invalid(); }
                    }
                }
            }

            FileStream OpenVerifiedFile(string path)
            {
                var handle = NativeConfigurationFileHandles.Open(path, directory: false);
                try { CheckHandle(handle, path, fixtureOwner, directory: false); return new(handle, FileAccess.Read); }
                catch { handle.Dispose(); throw; }
            }

            NativeApplicationPublication Transfer()
            {
                var result = new NativeApplicationPublication(held, plan, canonical && purpose == Publication.Application,
                    canonical && runtime ? target : null, canonical && postgres ? target : null);
                transferred = true;
                return result;
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
        finally { if (!transferred) { DisposeAll(held); } }
    }

    private static void Flush(FileStream stream, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        stream.Flush(flushToDisk: true);
    }

    private static string Temporary(string relative)
    {
        var name = ".fa-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(relative)))[..24] + ".tmp";
        return Path.Combine(Path.GetDirectoryName(relative)!, name);
    }

    [SupportedOSPlatform("windows")]
    private static void CheckHandle(SafeFileHandle handle, string path, string? fixtureOwner, bool directory)
    { RequireCanonical(handle, path); ValidateAcl(handle, fixtureOwner, directory, requireProtected: false); }

    [SupportedOSPlatform("windows")]
    private static void RequireCanonical(SafeFileHandle handle, string path)
    {
        if (!string.Equals(NativeConfigurationFileHandles.FinalPath(handle), Path.TrimEndingDirectorySeparator(path), StringComparison.OrdinalIgnoreCase))
        { throw Invalid(); }
    }

    [SupportedOSPlatform("windows")]
    private static void ValidateAcl(SafeFileHandle handle, string? fixtureOwner, bool directory, bool requireProtected)
    {
        var acl = NativeConfigurationFileHandles.ReadAcl(handle, directory);
        if ((requireProtected && !acl.AreAccessRulesProtected) || acl.GetOwner(typeof(SecurityIdentifier)) is not SecurityIdentifier owner ||
            !Trusted(owner.Value)) { throw Invalid(); }
        var access = acl.GetAccessRules(true, true, typeof(SecurityIdentifier));
        if (access.Count == 0) { throw Invalid(); }
        foreach (FileSystemAccessRule rule in access)
        {
            if (rule.AccessControlType != AccessControlType.Allow || (!Trusted(rule.IdentityReference.Value) &&
                (rule.IdentityReference.Value != "S-1-5-11" ||
                 (rule.FileSystemRights & ~(FileSystemRights.ReadAndExecute | FileSystemRights.Synchronize)) != 0))) { throw Invalid(); }
        }

        bool Trusted(string sid) => sid == fixtureOwner || sid is "S-1-5-18" or "S-1-5-32-544";
    }

    private static void DisposeAll(List<IDisposable> handles)
    { for (var i = handles.Count - 1; i >= 0; i--) { handles[i].Dispose(); } }

    private static InvalidOperationException Invalid() => new("Native application publication is unavailable or requires operator recovery.");

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateDirectoryW(string path, IntPtr securityAttributes);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileExW(string existing, string destination, uint flags);
}
