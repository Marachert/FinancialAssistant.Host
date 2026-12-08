using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace FinancialAssistant.Installer.Engine;

internal static class WindowsNativeHostCompatibility
{
    internal static string RequireLocalTarget(IReadOnlyList<string> approvedTargets)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native installation requires Windows."); }
        try
        {
            using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var version = machine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", writable: false);
            var installationType = version?.GetValue("InstallationType", null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
            return RequireTarget(Environment.OSVersion.Version, RuntimeInformation.OSArchitecture,
                RuntimeInformation.ProcessArchitecture, installationType, approvedTargets);
        }
        catch { throw Invalid(); }
    }

    // Build families are explicit; unknown builds are not automatically approved.
    internal static string RequireTarget(Version version, Architecture osArchitecture, Architecture processArchitecture,
        string? installationType, IReadOnlyList<string> approvedTargets)
    {
        if (version.Major != 10 || version.Minor != 0 || osArchitecture != Architecture.X64 || processArchitecture != Architecture.X64)
        { throw Invalid(); }
        var target = (installationType, version.Build) switch
        {
            ("Client", 26100 or 26200 or 26300 or 28000) => "windows-11",
            ("Server", 20348) => "windows-server-2022",
            ("Server", 26100) => "windows-server-2025",
            _ => throw Invalid()
        };
        return approvedTargets.Contains(target, StringComparer.Ordinal) ? target : throw Invalid();
    }

    private static InvalidOperationException Invalid() => new("This Windows edition, build or architecture is not approved for native installation.");
}
