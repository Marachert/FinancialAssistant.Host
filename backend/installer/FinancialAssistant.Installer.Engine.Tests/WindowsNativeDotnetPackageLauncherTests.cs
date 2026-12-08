using System.Text;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeDotnetPackageLauncherTests
{
    [Fact]
    public void BuildsOnlyFixedOfflineArgumentsAndAnAllowlistedUnicodeEnvironment()
    {
        var fixture = Path.GetFullPath("fixture root");
        var executable = Path.Combine(fixture, "dotnet-runtime.exe");
        var system = Path.Combine(fixture, "System32");
        var data = Path.Combine(fixture, "ProgramData");
        var scratch = Path.Combine(data, "scratch");
        var result = WindowsNativeDotnetPackageLauncher.BuildCommand(executable, system, fixture, data, scratch);
        Assert.Equal($"\"{executable}\" /install /quiet /norestart", result.Command);
        var environment = Encoding.Unicode.GetString(result.Environment);
        Assert.EndsWith("\0\0", environment);
        Assert.Equal(new[]
        {
            $"PATH={system}", $"ProgramData={data}", $"SystemDrive={Path.GetPathRoot(fixture)!.TrimEnd(Path.DirectorySeparatorChar)}",
            $"SystemRoot={fixture}", $"TEMP={scratch}", $"TMP={scratch}", $"windir={fixture}"
        }, environment.Split('\0', StringSplitOptions.RemoveEmptyEntries));
    }

    [Theory]
    [InlineData("relative.exe")]
    [InlineData("\\\\share\\path\\foreign.exe")]
    [InlineData("path\"break")]
    [InlineData("path\0break")]
    public void RejectsUnqualifiedOrMalformedProcessPaths(string path)
    {
        var fixture = Path.GetFullPath("fixture");
        Assert.Throws<InvalidOperationException>(() =>
            WindowsNativeDotnetPackageLauncher.BuildCommand(path, fixture, fixture, fixture, fixture));
    }
}
