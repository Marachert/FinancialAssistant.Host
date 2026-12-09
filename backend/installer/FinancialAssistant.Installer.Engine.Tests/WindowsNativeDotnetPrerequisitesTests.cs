using System.Security.AccessControl;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeDotnetPrerequisitesTests
{
    [Theory]
    [InlineData(8, "8.0.12")]
    [InlineData(10, "10.0.3")]
    public void SelectsHighestStablePatchInTheSignedFrameworkFamily(int major, string expected)
    {
        string?[] names = ["8.0.2", "8.0.12", "10.0.3", "10.0.1", "11.0.0", "10.1.0", "10.0.999-preview.1", "8.0.99.0",
            "8.0.099", "10.0.50 ", null, "junk"];
        Assert.Equal(Version.Parse(expected), WindowsNativeDotnetPrerequisites.SelectVersion(names, major, hostFxr: false, default));
    }

    [Fact]
    public void OlderPatchAndConflictingRegistryNeverAuthorizeReinstallation()
    {
        var minimum = new Version(10, 0, 15);
        Assert.Equal(NativeDotnetPackagePresence.Absent, Decide(null, false, null));
        Assert.Equal(NativeDotnetPackagePresence.Unknown, Decide(null, true, null));
        Assert.Equal(NativeDotnetPackagePresence.Unknown, Decide(null, false, minimum));
        Assert.Equal(NativeDotnetPackagePresence.Unknown, Decide(new Version(10, 0, 14), true, null));
        Assert.Equal(NativeDotnetPackagePresence.Unknown, Decide(minimum, true, new Version(10, 0, 16)));
        Assert.Equal(NativeDotnetPackagePresence.Verified, Decide(minimum, true, minimum));
        Assert.Equal(NativeDotnetPackagePresence.Verified, Decide(new Version(10, 0, 16), true, minimum));
        NativeDotnetPackagePresence Decide(Version? installed, bool seen, Version? registered) =>
            WindowsNativeDotnetPrerequisites.ClassifyInventory(installed, minimum, seen, registered);
    }

    [Theory]
    [InlineData("10.0.18-preview.1", true)]
    [InlineData("010.0.001", true)]
    [InlineData("10.0", true)]
    [InlineData("11.0.0", false)]
    [InlineData(null, false)]
    public void PreviewAndMalformedFamilyNamesDoNotProveAbsence(string? name, bool expected) =>
        Assert.Equal(expected, WindowsNativeDotnetPrerequisites.IsFamilyEntry(name, 10));

    [Fact]
    public void HostFxrMayBeNewerButNotOlderAndPreviewIsNotEvidence()
    {
        Assert.Equal(new Version(11, 0, 2), WindowsNativeDotnetPrerequisites.SelectVersion(
            ["8.0.34", "11.0.2", "12.0.0-preview.1"], 10, hostFxr: true, default));
        Assert.Null(WindowsNativeDotnetPrerequisites.SelectVersion(["8.0.34", "10.0.4-preview.1", "10.0"], 10, hostFxr: true, default));
        Assert.Null(WindowsNativeDotnetPrerequisites.SelectVersion(["8.0.34", "11.0.2"], 10, hostFxr: false, default));
    }

    [Fact]
    public void CapsAllEntriesAndHonorsCancellation()
    {
        Assert.Equal(new Version(10, 0, 1), WindowsNativeDotnetPrerequisites.SelectVersion(
            Enumerable.Repeat("junk", 127).Append("10.0.1"), 10, hostFxr: false, default));
        Assert.Throws<IOException>(() => WindowsNativeDotnetPrerequisites.SelectVersion(
            Enumerable.Repeat("junk", 128).Prepend("10.0.1"), 10, hostFxr: false, default));
        using var canceled = new CancellationTokenSource();
        canceled.Cancel();
        Assert.Throws<OperationCanceledException>(() => WindowsNativeDotnetPrerequisites.SelectVersion([], 10, hostFxr: false, canceled.Token));
        Assert.Throws<OperationCanceledException>(() => WindowsNativeDotnetPrerequisites.IsPresent("net10.0", canceled.Token));
    }

    [Theory]
    [InlineData(NativeInstallationObservation.Unknown, NativeInstallationObservation.Unknown)]
    [InlineData(NativeInstallationObservation.NotApplied, NativeInstallationObservation.NotApplied)]
    [InlineData(NativeInstallationObservation.RebootRequired, NativeInstallationObservation.RebootRequired)]
    [InlineData(NativeInstallationObservation.Applied, NativeInstallationObservation.Unknown)]
    public void NeverConvertsUnconfirmedDependenciesToApplied(NativeInstallationObservation observed, NativeInstallationObservation expected)
    {
        Assert.Equal(expected, WindowsNativeDotnetPrerequisites.Confirm(observed, "net10.0-preview", default));
        if (!OperatingSystem.IsWindows())
        { Assert.False(WindowsNativeDotnetPrerequisites.IsPresent("net10.0", default)); }
    }

    [Theory]
    [InlineData("O:SYD:(A;;FA;;;SY)(A;;FRFX;;;BU)(A;OICIIO;GA;;;CO)", true)]
    [InlineData("O:BAD:(A;;FA;;;BA)(A;;FRFX;;;AU)", true)]
    [InlineData("O:S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464D:(A;;FA;;;BA)", true)]
    [InlineData("O:BUD:(A;;FA;;;BA)", false)]
    [InlineData("O:SYD:NO_ACCESS_CONTROL", false)]
    [InlineData("O:SYD:(A;;GW;;;BU)", false)]
    [InlineData("O:SYD:(A;;WD;;;BU)", false)]
    [InlineData("O:SYD:(A;;DC;;;AU)", false)]
    [InlineData("O:SYD:(A;;GA;;;AC)", false)]
    [InlineData("O:SYD:(A;;WO;;;WD)", false)]
    public void RuntimeTreeRejectsUntrustedEffectiveWritersAndOwners(string sddl, bool expected)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        Assert.Equal(expected, WindowsNativeDotnetPrerequisites.HasRestrictedWriters(new RawSecurityDescriptor(sddl)));
    }
}
