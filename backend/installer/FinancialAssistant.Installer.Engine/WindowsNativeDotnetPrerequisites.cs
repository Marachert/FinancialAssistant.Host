using System.Globalization;
using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using FinancialAssistant.Shared.Hosting;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace FinancialAssistant.Installer.Engine;

internal static class WindowsNativeDotnetPrerequisites
{
    private const int MaximumVersionEntries = 128;
    private const string TrustedInstaller = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";
    // File/directory writes, deletes, change-permissions, take-ownership, GENERIC_WRITE and GENERIC_ALL.
    private const int MutationRights = 0x500D0156;
    private static readonly string[] CoreFiles =
        ["coreclr.dll", "hostpolicy.dll", "System.Private.CoreLib.dll", "Microsoft.NETCore.App.deps.json"];
    private static readonly string[] AspNetFiles = ["Microsoft.AspNetCore.Hosting.dll", "Microsoft.AspNetCore.App.deps.json"];
    private static readonly string[] DesktopFiles = ["PresentationFramework.dll", "Microsoft.WindowsDesktop.App.deps.json"];

    internal static NativeInstallationObservation Confirm(NativeInstallationObservation observed, string runtimeTarget, CancellationToken token) =>
        observed == NativeInstallationObservation.Applied && !IsPresent(runtimeTarget, token)
            ? NativeInstallationObservation.Unknown : observed;

    internal static bool IsPresent(string runtimeTarget, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var major = NativeDotnetRequirements.Major(runtimeTarget);
        if (major == 0 || !OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 ||
            RuntimeInformation.ProcessArchitecture != Architecture.X64) { return false; }
        try { return InspectMachine(major, token); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException or BadImageFormatException)
        { return false; }
    }

    internal static NativeDotnetPackagePresence InspectPackage(NativeDotnetPackage package, string runtimeTarget,
        Version minimum, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var major = NativeDotnetRequirements.Major(runtimeTarget);
        if (major == 0 || minimum.Major != major || minimum.Minor != 0 || minimum.Build < 0 || minimum.Revision != -1 ||
            !OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 ||
            RuntimeInformation.ProcessArchitecture != Architecture.X64) { return NativeDotnetPackagePresence.Unknown; }
        try
        {
            var result = InspectMachinePackage(package, minimum, token);
            token.ThrowIfCancellationRequested();
            return result;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException or BadImageFormatException)
        { return NativeDotnetPackagePresence.Unknown; }
    }

    [SupportedOSPlatform("windows")]
    private static NativeDotnetPackagePresence InspectMachinePackage(NativeDotnetPackage package, Version minimum, CancellationToken token)
    {
        var (framework, files) = package switch
        {
            NativeDotnetPackage.Runtime => ("Microsoft.NETCore.App", CoreFiles),
            NativeDotnetPackage.AspNetCore => ("Microsoft.AspNetCore.App", AspNetFiles),
            NativeDotnetPackage.WindowsDesktop => ("Microsoft.WindowsDesktop.App", DesktopFiles),
            _ => throw Unavailable()
        };
        var pinned = new Stack<SafeFileHandle>();
        try
        {
            var root = Path.Combine(PinProgramFiles(pinned, token), "dotnet");
            var recorded = ReadRegistration(root, framework, minimum.Major, token);
            using var distribution = OpenIfPresent(root, directory: true);
            if (distribution is null)
            {
                return ClassifyInventory(null, minimum, recorded.Location || recorded.AnyPackage, recorded.Patch);
            }
            if (package == NativeDotnetPackage.Runtime) { CheckFile(root, "dotnet.exe", nativeX64: true); }
            var shared = Path.Combine(root, "shared");
            using var sharedHandle = Open(shared, directory: true);
            var directory = Path.Combine(shared, framework);
            using var frameworkHandle = OpenIfPresent(directory, directory: true);
            if (frameworkHandle is null)
            {
                return ClassifyInventory(null, minimum, package == NativeDotnetPackage.Runtime || recorded.AnyPackage, recorded.Patch);
            }
            var names = Directory.EnumerateFileSystemEntries(NativeConfigurationFileHandles.ExtendedLocalPath(directory))
                .Select(Path.GetFileName).Take(MaximumVersionEntries + 1).ToArray();
            var selected = SelectVersion(names, minimum.Major, hostFxr: false, token);
            var classification = ClassifyInventory(selected, minimum,
                recorded.AnyPackage || names.Any(name => IsFamilyEntry(name, minimum.Major)), recorded.Patch);
            if (classification != NativeDotnetPackagePresence.Verified) { return classification; }
            if (package == NativeDotnetPackage.Runtime) { CheckHost(root, minimum.Major, token); }
            CheckVersionFiles(directory, selected!, package == NativeDotnetPackage.Runtime ? "coreclr.dll" : null, files, token);
            token.ThrowIfCancellationRequested();
            return classification;
        }
        finally { while (pinned.TryPop(out var handle)) { handle.Dispose(); } }
    }

    internal static NativeDotnetPackagePresence ClassifyInventory(Version? installed, Version minimum, bool familyEvidence, Version? registered)
    {
        if (installed is null)
        { return familyEvidence || registered is not null ? NativeDotnetPackagePresence.Unknown : NativeDotnetPackagePresence.Absent; }
        return installed < minimum || registered > installed ? NativeDotnetPackagePresence.Unknown : NativeDotnetPackagePresence.Verified;
    }

    internal static bool IsFamilyEntry(string? name, int major)
    {
        if (string.IsNullOrWhiteSpace(name)) { return false; }
        var digits = name.AsSpan().Trim();
        var separator = digits.IndexOf('.');
        return int.TryParse(separator < 0 ? digits : digits[..separator], NumberStyles.None, CultureInfo.InvariantCulture, out var found) &&
            found == major;
    }

    [SupportedOSPlatform("windows")]
    private static (bool Location, bool AnyPackage, Version? Patch) ReadRegistration(string root, string framework, int major, CancellationToken token)
    {
        var location = false;
        var family = false;
        Version? latest = null;
        foreach (var view in new[] { RegistryView.Registry32, RegistryView.Registry64 })
        {
            token.ThrowIfCancellationRequested();
            using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
            using var registration = machine.OpenSubKey(@"SOFTWARE\dotnet\Setup\InstalledVersions\x64");
            var rawLocation = registration?.GetValue("InstallLocation", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (rawLocation is not null)
            {
                if (rawLocation is not string path || !string.Equals(Path.TrimEndingDirectorySeparator(path), root, StringComparison.OrdinalIgnoreCase))
                { throw Unavailable(); }
                location = true;
            }
            using var entry = registration?.OpenSubKey(@"sharedfx\" + framework);
            if (entry is null) { continue; }
            if (entry.ValueCount > MaximumVersionEntries || entry.SubKeyCount != 0) { throw Unavailable(); }
            var names = entry.GetValueNames();
            var registered = SelectVersion(names, major, hostFxr: false, token);
            if (registered > latest) { latest = registered; }
            family |= names.Any(name => IsFamilyEntry(name, major));
        }
        return (location, family, latest);
    }

    [SupportedOSPlatform("windows")]
    private static bool InspectMachine(int major, CancellationToken token)
    {
        var pinned = new Stack<SafeFileHandle>();
        try
        {
            var root = Path.Combine(PinProgramFiles(pinned, token), "dotnet");
            pinned.Push(Open(root, directory: true));
            CheckHost(root, major, token);
            var shared = Path.Combine(root, "shared");
            pinned.Push(Open(shared, directory: true));
            CheckVersion(Path.Combine(shared, "Microsoft.NETCore.App"), major, hostFxr: false, "coreclr.dll", CoreFiles, token);
            CheckVersion(Path.Combine(shared, "Microsoft.AspNetCore.App"), major, hostFxr: false, null, AspNetFiles, token);
            CheckVersion(Path.Combine(shared, "Microsoft.WindowsDesktop.App"), major, hostFxr: false, null, DesktopFiles, token);
            token.ThrowIfCancellationRequested();
            return true;
        }
        finally { while (pinned.TryPop(out var handle)) { handle.Dispose(); } }
    }

    [SupportedOSPlatform("windows")]
    private static string PinProgramFiles(Stack<SafeFileHandle> pinned, CancellationToken token)
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (programFiles.Length < 4 || !char.IsAsciiLetter(programFiles[0]) ||
            programFiles[1] != ':' || programFiles[2] != Path.DirectorySeparatorChar ||
            !string.Equals(programFiles, Path.GetFullPath(programFiles), StringComparison.Ordinal)) { throw Unavailable(); }
        var drive = new DriveInfo(Path.GetPathRoot(programFiles)!);
        if (drive.DriveType != DriveType.Fixed || !string.Equals(drive.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase))
        { throw Unavailable(); }
        var parents = new Stack<string>();
        for (string? path = programFiles; path is not null; path = Path.GetDirectoryName(path)) { parents.Push(path); }
        foreach (var path in parents)
        {
            token.ThrowIfCancellationRequested();
            pinned.Push(Open(path, directory: true, checkAcl: !string.Equals(path, drive.RootDirectory.FullName, StringComparison.OrdinalIgnoreCase)));
        }
        return programFiles;
    }

    [SupportedOSPlatform("windows")]
    private static void CheckHost(string root, int major, CancellationToken token)
    {
        CheckFile(root, "dotnet.exe", nativeX64: true);
        var host = Path.Combine(root, "host");
        using var pinned = Open(host, directory: true);
        CheckVersion(Path.Combine(host, "fxr"), major, hostFxr: true, "hostfxr.dll", ["hostfxr.dll"], token);
    }

    [SupportedOSPlatform("windows")]
    private static void CheckVersion(string path, int major, bool hostFxr, string? nativeX64File, string[] files, CancellationToken token)
    {
        using var folder = Open(path, directory: true);
        var version = SelectVersion(Directory.EnumerateFileSystemEntries(NativeConfigurationFileHandles.ExtendedLocalPath(path))
            .Select(Path.GetFileName), major, hostFxr, token) ?? throw Unavailable();
        CheckVersionFiles(path, version, nativeX64File, files, token);
    }

    [SupportedOSPlatform("windows")]
    private static void CheckVersionFiles(string path, Version version, string? nativeX64File, string[] files, CancellationToken token)
    {
        var versionPath = Path.Combine(path, version.ToString(3));
        using var pinned = Open(versionPath, directory: true);
        foreach (var name in files)
        {
            token.ThrowIfCancellationRequested();
            CheckFile(versionPath, name, name == nativeX64File);
        }
    }

    internal static Version? SelectVersion(IEnumerable<string?> names, int major, bool hostFxr, CancellationToken token)
    {
        var count = 0;
        Version? newest = null;
        foreach (var name in names)
        {
            token.ThrowIfCancellationRequested();
            if (++count > MaximumVersionEntries) { throw Unavailable(); }
            if (!Version.TryParse(name, out var version) || version.Build < 0 || version.Revision != -1 ||
                !string.Equals(name, version.ToString(3), StringComparison.Ordinal)) { continue; }
            if (hostFxr ? version.Major < major : version.Major != major || version.Minor != 0) { continue; }
            if (newest is null || version > newest) { newest = version; }
        }
        token.ThrowIfCancellationRequested();
        return newest;
    }

    [SupportedOSPlatform("windows")]
    private static void CheckFile(string parent, string name, bool nativeX64)
    {
        using var handle = Open(Path.Combine(parent, name), directory: false);
        if (RandomAccess.GetLength(handle) == 0) { throw Unavailable(); }
        if (!nativeX64) { return; }
        using var stream = new FileStream(handle, FileAccess.Read);
        using var image = new PEReader(stream);
        if (image.PEHeaders.CoffHeader.Machine != Machine.Amd64 || image.PEHeaders.PEHeader?.Magic != PEMagic.PE32Plus ||
            image.PEHeaders.CorHeader is not null) { throw Unavailable(); }
    }

    [SupportedOSPlatform("windows")]
    private static SafeFileHandle Open(string path, bool directory, bool checkAcl = true) =>
        OpenIfPresent(path, directory, checkAcl) ?? throw Unavailable();

    [SupportedOSPlatform("windows")]
    private static SafeFileHandle? OpenIfPresent(string path, bool directory, bool checkAcl = true)
    {
        var handle = NativeConfigurationFileHandles.OpenIfPresent(path, directory);
        if (handle is null) { return null; }
        try
        {
            if (!string.Equals(NativeConfigurationFileHandles.FinalPath(handle), Path.TrimEndingDirectorySeparator(path), StringComparison.OrdinalIgnoreCase))
            { throw Unavailable(); }
            if (checkAcl)
            {
                var security = NativeConfigurationFileHandles.ReadAcl(handle, directory).GetSecurityDescriptorBinaryForm();
                if (!HasRestrictedWriters(new RawSecurityDescriptor(security, 0))) { throw Unavailable(); }
            }
            return handle;
        }
        catch { handle.Dispose(); throw; }
    }

    [SupportedOSPlatform("windows")]
    internal static bool HasRestrictedWriters(RawSecurityDescriptor descriptor)
    {
        if (!IsPrivileged(descriptor.Owner?.Value) || descriptor.DiscretionaryAcl is not { } acl) { return false; }
        foreach (GenericAce entry in acl)
        {
            if (entry.AceFlags.HasFlag(AceFlags.InheritOnly)) { continue; }
            if (entry is not CommonAce { IsCallback: false } ace ||
                ace.AceQualifier is not (AceQualifier.AccessAllowed or AceQualifier.AccessDenied)) { return false; }
            if (ace.AceQualifier == AceQualifier.AccessAllowed && (ace.AccessMask & MutationRights) != 0 &&
                !IsPrivileged(ace.SecurityIdentifier.Value)) { return false; }
        }
        return true;
    }

    private static bool IsPrivileged(string? sid) => sid is "S-1-5-18" or "S-1-5-32-544" or TrustedInstaller;
    private static IOException Unavailable() => new("Required machine .NET runtime files could not be verified.");
}
