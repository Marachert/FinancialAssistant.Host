using System.Reflection.PortableExecutable;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using FinancialAssistant.Shared.Hosting;
using Microsoft.Win32.SafeHandles;

namespace FinancialAssistant.Installer.Engine;

internal static class WindowsNativeDotnetPrerequisites
{
    private const int MaximumVersionEntries = 128;
    private const string TrustedInstaller = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";
    // File/directory writes, deletes, change-permissions, take-ownership, GENERIC_WRITE and GENERIC_ALL.
    private const int MutationRights = 0x500D0156;

    internal static NativeInstallationObservation Confirm(NativeInstallationObservation observed, string runtimeTarget, CancellationToken token) =>
        observed == NativeInstallationObservation.Applied && !IsPresent(runtimeTarget, token)
            ? NativeInstallationObservation.Unknown : observed;

    internal static bool IsPresent(string runtimeTarget, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var major = runtimeTarget switch { "net8.0" => 8, "net10.0" => 10, _ => 0 };
        if (major == 0 || !OperatingSystem.IsWindows() || RuntimeInformation.OSArchitecture != Architecture.X64 ||
            RuntimeInformation.ProcessArchitecture != Architecture.X64) { return false; }
        try { return InspectMachine(major, token); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException or BadImageFormatException)
        { return false; }
    }

    [SupportedOSPlatform("windows")]
    private static bool InspectMachine(int major, CancellationToken token)
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        if (programFiles.Length < 4 || !char.IsAsciiLetter(programFiles[0]) ||
            programFiles[1] != ':' || programFiles[2] != Path.DirectorySeparatorChar ||
            !string.Equals(programFiles, Path.GetFullPath(programFiles), StringComparison.Ordinal)) { return false; }
        var drive = new DriveInfo(Path.GetPathRoot(programFiles)!);
        if (drive.DriveType != DriveType.Fixed || !string.Equals(drive.DriveFormat, "NTFS", StringComparison.OrdinalIgnoreCase)) { return false; }

        var parents = new Stack<string>();
        for (string? path = programFiles; path is not null; path = Path.GetDirectoryName(path)) { parents.Push(path); }
        var pinned = new Stack<SafeFileHandle>();
        try
        {
            foreach (var path in parents)
            {
                token.ThrowIfCancellationRequested();
                pinned.Push(Open(path, directory: true, checkAcl: !string.Equals(path, drive.RootDirectory.FullName, StringComparison.OrdinalIgnoreCase)));
            }
            var root = Path.Combine(programFiles, "dotnet");
            pinned.Push(Open(root, directory: true));
            CheckFile(root, "dotnet.exe", nativeX64: true);
            var host = Path.Combine(root, "host");
            pinned.Push(Open(host, directory: true));
            CheckVersion(Path.Combine(host, "fxr"), major, hostFxr: true, "hostfxr.dll", ["hostfxr.dll"], token);
            var shared = Path.Combine(root, "shared");
            pinned.Push(Open(shared, directory: true));
            CheckVersion(Path.Combine(shared, "Microsoft.NETCore.App"), major, hostFxr: false, "coreclr.dll",
                ["coreclr.dll", "hostpolicy.dll", "System.Private.CoreLib.dll", "Microsoft.NETCore.App.deps.json"], token);
            CheckVersion(Path.Combine(shared, "Microsoft.AspNetCore.App"), major, hostFxr: false, null,
                ["Microsoft.AspNetCore.Hosting.dll", "Microsoft.AspNetCore.App.deps.json"], token);
            CheckVersion(Path.Combine(shared, "Microsoft.WindowsDesktop.App"), major, hostFxr: false, null,
                ["PresentationFramework.dll", "Microsoft.WindowsDesktop.App.deps.json"], token);
            token.ThrowIfCancellationRequested();
            return true;
        }
        finally { while (pinned.TryPop(out var handle)) { handle.Dispose(); } }
    }

    [SupportedOSPlatform("windows")]
    private static void CheckVersion(string path, int major, bool hostFxr, string? nativeX64File, string[] files, CancellationToken token)
    {
        using var folder = Open(path, directory: true);
        var version = SelectVersion(Directory.EnumerateFileSystemEntries(NativeConfigurationFileHandles.ExtendedLocalPath(path))
            .Select(Path.GetFileName), major, hostFxr, token) ?? throw Unavailable();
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
    private static SafeFileHandle Open(string path, bool directory, bool checkAcl = true)
    {
        var handle = NativeConfigurationFileHandles.Open(path, directory);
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
