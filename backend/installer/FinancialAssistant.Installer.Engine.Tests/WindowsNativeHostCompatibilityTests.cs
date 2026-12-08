using System.Runtime.InteropServices;
using Microsoft.Win32;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeHostCompatibilityTests
{
    private static readonly string[] Targets = ["windows-11", "windows-server-2022", "windows-server-2025"];

    [Theory]
    [InlineData("Client", 26100, "windows-11")]
    [InlineData("Client", 26200, "windows-11")]
    [InlineData("Client", 26300, "windows-11")]
    [InlineData("Client", 28000, "windows-11")]
    [InlineData("Server", 20348, "windows-server-2022")]
    [InlineData("Server", 26100, "windows-server-2025")]
    public void KnownBuildFamiliesRequireTheExactInstallationType(string type, int build, string target)
    {
        Assert.Equal(target, Require(type, build, Targets));
        Assert.Throws<InvalidOperationException>(() => Require(type, build, Targets.Where(value => value != target).ToArray()));
    }

    [Theory]
    [InlineData("Server Core", 20348)]
    [InlineData("Server Core", 26100)]
    [InlineData("Nano Server", 26100)]
    [InlineData("Client", 19045)]
    [InlineData("Client", 22631)]
    [InlineData("Client", 20348)]
    [InlineData("Server", 17763)]
    [InlineData("Server", 26200)]
    [InlineData("Client", 99999)]
    [InlineData("server", 26100)]
    [InlineData("Server ", 26100)]
    [InlineData(null, 26100)]
    public void UnsupportedMismatchedOrMissingFactsFailClosed(string? type, int build)
    {
        var error = Assert.Throws<InvalidOperationException>(() => Require(type, build, Targets));
        Assert.Null(error.InnerException);
    }

    [Theory]
    [InlineData(Architecture.Arm64, Architecture.X64)]
    [InlineData(Architecture.X64, Architecture.X86)]
    [InlineData(Architecture.X64, Architecture.Arm64)]
    public void RejectsEmulatedOrMismatchedHostAndProcessArchitecture(Architecture os, Architecture process) =>
        Assert.Throws<InvalidOperationException>(() =>
            WindowsNativeHostCompatibility.RequireTarget(new Version(10, 0, 26100), os, process, "Client", Targets));

    [Fact]
    public void RejectsUnknownKernelVersionAndTargetAliases()
    {
        Assert.Throws<InvalidOperationException>(() =>
            WindowsNativeHostCompatibility.RequireTarget(new Version(11, 0, 26100), Architecture.X64, Architecture.X64, "Client", Targets));
        Assert.Throws<InvalidOperationException>(() => Require("Client", 26100, ["Windows-11"]));
    }

    [Fact]
    public void ReadOnlyLocalProbeNeverApprovesATargetMissingFromTheSignedPolicy()
    {
        if (!OperatingSystem.IsWindows())
        {
            Assert.Throws<PlatformNotSupportedException>(() => WindowsNativeHostCompatibility.RequireLocalTarget(Targets));
            return;
        }
        Assert.Throws<InvalidOperationException>(() => WindowsNativeHostCompatibility.RequireLocalTarget([]));
        var type = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "InstallationType", null) as string;
        var version = Environment.OSVersion.Version;
        string? expected = null;
        var unsupported = Record.Exception(() => expected = WindowsNativeHostCompatibility.RequireTarget(version,
            RuntimeInformation.OSArchitecture, RuntimeInformation.ProcessArchitecture, type, Targets));
        if (unsupported is not null)
        {
            Assert.IsType<InvalidOperationException>(unsupported);
            Assert.Throws<InvalidOperationException>(() => WindowsNativeHostCompatibility.RequireLocalTarget(Targets));
        }
        else { Assert.Equal(expected, WindowsNativeHostCompatibility.RequireLocalTarget(Targets)); }
    }

    private static string Require(string? type, int build, IReadOnlyList<string> targets) =>
        WindowsNativeHostCompatibility.RequireTarget(new Version(10, 0, build), Architecture.X64, Architecture.X64, type, targets);
}
