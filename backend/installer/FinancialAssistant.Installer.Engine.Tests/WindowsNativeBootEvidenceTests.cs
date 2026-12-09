using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeBootEvidenceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 9, 2, 0, 0, TimeSpan.Zero);

    [Fact]
    public void StableBootEvidenceDoesNotDependOnSamplingTimeOrRecordLag()
    {
        var first = WindowsNativeBootEvidence.Identify(Start, Start.AddSeconds(1), Start.AddSeconds(1), 0, 0,
            Start.AddHours(1), 3600000);
        var sameBoot = WindowsNativeBootEvidence.Identify(Start, Start.AddSeconds(2), Start.AddSeconds(1), 0, 0,
            Start.AddHours(2).AddSeconds(3), 7200000);
        var next = Start.AddDays(1);
        Assert.NotEqual(Guid.Empty, first);
        Assert.Equal(first, sameBoot);
        Assert.NotEqual(first, WindowsNativeBootEvidence.Identify(next, next.AddSeconds(1), next.AddSeconds(1), 0, 0,
            next.AddMinutes(1), 60000));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(0, 1)]
    [InlineData(0, 2)]
    [InlineData(0, 255)]
    public void SafeBootFastStartupHibernationAndUnknownModesAreNotFullBootEvidence(uint mode, uint type) =>
        Assert.Throws<InvalidOperationException>(() =>
            WindowsNativeBootEvidence.Identify(Start, Start, Start, mode, type, Start.AddMinutes(1), 60000));

    [Fact]
    public void MissingFutureMismatchedAndStaleEvidenceFailsClosed()
    {
        var now = Start.AddMinutes(1);
        Assert.Throws<InvalidOperationException>(() => WindowsNativeBootEvidence.Identify(default, Start, Start, 0, 0, now, 60000));
        Assert.Throws<InvalidOperationException>(() => WindowsNativeBootEvidence.Identify(Start, Start, now.AddSeconds(1), 0, 0, now, 60000));
        Assert.Throws<InvalidOperationException>(() => WindowsNativeBootEvidence.Identify(Start, Start, Start.AddSeconds(-3), 0, 0, now, 60000));
        Assert.Throws<InvalidOperationException>(() => WindowsNativeBootEvidence.Identify(Start, Start.AddSeconds(11), Start.AddSeconds(11), 0, 0, now, 60000));
        Assert.Throws<InvalidOperationException>(() => WindowsNativeBootEvidence.Identify(Start, Start, Start, 0, 0, now, 48000));
        Assert.Throws<InvalidOperationException>(() => WindowsNativeBootEvidence.Identify(Start, Start, Start, 0, 0, now.ToOffset(TimeSpan.FromHours(2)), 60000));
    }

    [Fact]
    public void CanceledReadDoesNotOpenSystemLog()
    {
        Assert.ThrowsAny<OperationCanceledException>(() => WindowsNativeBootEvidence.Read(new CancellationToken(true)));
        if (!OperatingSystem.IsWindows())
        { Assert.Throws<PlatformNotSupportedException>(() => WindowsNativeBootEvidence.Read()); }
    }
}
