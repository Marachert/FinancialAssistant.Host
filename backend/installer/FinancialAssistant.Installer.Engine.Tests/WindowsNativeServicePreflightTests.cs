using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using FinancialAssistant.Shared.Hosting;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeServicePreflightTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task PreviewUsesOnlyCanonicalServicesQuotedOwnedExecutablesAndDisabledStart()
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var reader = new Reader();
        var preview = WindowsNativeServicePreflight.InspectCore(plan, reader, data.Clock);
        Assert.Equal(15, preview.Services.Count); Assert.Equal(NativeServiceCatalog.Services.Select(service => service.ServiceName), reader.Calls);
        Assert.Equal(plan.Request.ApprovedPlanSha256, preview.ApprovedPlanSha256); Assert.Equal(plan.Release.TokenSha256, preview.ReleaseTokenSha256);
        Assert.False(preview.HasConflictingRegistrations); Assert.True(preview.RequiresFreshReadBeforeMutation); Assert.False(preview.ExecutionAuthorized); Assert.False(preview.Installed);
        foreach (var item in preview.Services)
        {
            var service = NativeServiceCatalog.Get(item.ServiceId);
            Assert.Equal(service.ServiceName, item.ServiceName); Assert.Equal(service.ServiceAccount, item.ServiceAccount);
            Assert.Equal($"\"C:\\Program Files\\FinancialAssistant\\releases\\poc-test\\services\\{service.Id}\\{service.ExecutableName}\" --environment WindowsNative", item.QuotedBinaryCommand);
            Assert.Equal("Disabled", item.StartMode); Assert.False(item.ExistingRegistration); Assert.False(item.OwnershipVerified);
        }
        Assert.Throws<NotSupportedException>(() => ((IList<NativeServiceRegistrationPreviewItem>)preview.Services).Clear());
    }

    [Theory]
    [InlineData("same")]
    [InlineData("case")]
    [InlineData("system")]
    [InlineData("path")]
    [InlineData("unquoted")]
    [InlineData("arguments")]
    [InlineData("automatic")]
    [InlineData("shared-process")]
    [InlineData("error-control")]
    [InlineData("dependencies")]
    [InlineData("load-group")]
    [InlineData("running")]
    public async Task ExistingServicesAlwaysConflictWithoutProtectedOwnershipEvenWhenConfigurationMatches(string mutation)
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var service = NativeServiceCatalog.Get("income");
        var expected = $"\"C:\\Program Files\\FinancialAssistant\\releases\\poc-test\\services\\income\\{service.ExecutableName}\" --environment WindowsNative";
        var facts = new NativeServiceReadFacts(0x10, 4, 1, expected, service.ServiceAccount, false, false, 1);
        facts = mutation switch
        {
            "case" => facts with { BinaryCommand = expected.ToUpperInvariant(), Account = service.ServiceAccount.ToUpperInvariant() },
            "system" => facts with { Account = "LocalSystem" },
            "path" => facts with { BinaryCommand = "foreign-private-command" },
            "unquoted" => facts with { BinaryCommand = expected.Replace("\"", "", StringComparison.Ordinal) },
            "arguments" => facts with { BinaryCommand = expected + " --foreign" },
            "automatic" => facts with { StartType = 2 },
            "shared-process" => facts with { ServiceType = 0x20 },
            "error-control" => facts with { ErrorControl = 0 },
            "dependencies" => facts with { HasDependencies = true },
            "load-group" => facts with { HasLoadGroup = true },
            "running" => facts with { State = 4 },
            _ => facts
        };
        var reader = new Reader { Query = name => name == service.ServiceName ? facts : null };
        var preview = WindowsNativeServicePreflight.InspectCore(plan, reader, data.Clock);
        var item = preview.Services.Single(value => value.ServiceId == "income");
        Assert.True(preview.HasConflictingRegistrations); Assert.True(item.ExistingRegistration); Assert.False(item.OwnershipVerified);
        Assert.Equal(mutation is "same" or "case" or "running", item.ExistingDisabledConfigurationMatches);
        Assert.Equal(mutation != "running", item.ExistingStopped);
        Assert.DoesNotContain(facts.BinaryCommand, preview.ToString()); Assert.DoesNotContain(facts.BinaryCommand, facts.ToString());
        Assert.False(preview.ExecutionAuthorized);
    }

    [Fact]
    public async Task ReaderFailureIsUnknownNotMissingAndNeverLeaksRawConfiguration()
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var reader = new Reader();
        reader.Query = _ => reader.Calls.Count == 3 ? throw new IOException("private-command-not-for-logs") : null;
        var error = Assert.Throws<InvalidOperationException>(() => WindowsNativeServicePreflight.InspectCore(plan, reader, data.Clock));
        Assert.Equal(3, reader.Calls.Count); Assert.Null(error.InnerException); Assert.DoesNotContain("private-command-not-for-logs", error.ToString());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CancellationBeforeOrDuringQueryCannotPublishAPreview(bool during)
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var reader = new Reader(); using var cancellation = new CancellationTokenSource();
        if (!during) { cancellation.Cancel(); }
        reader.Query = _ => { cancellation.Cancel(); return null; };
        Assert.ThrowsAny<OperationCanceledException>(() => WindowsNativeServicePreflight.InspectCore(plan, reader, data.Clock, cancellation.Token));
        Assert.Equal(during ? 1 : 0, reader.Calls.Count);
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("offset")]
    [InlineData("during")]
    public async Task CurrentUtcApprovalIsCheckedAroundEveryRead(string mutation)
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var reader = new Reader();
        if (mutation == "expired") { data.Clock.Now = plan.Release.ValidUntilUtc; }
        if (mutation == "future") { data.Clock.Now = plan.Release.ValidFromUtc.AddTicks(-1); }
        if (mutation == "offset") { data.Clock.Now = data.Clock.Now.ToOffset(TimeSpan.FromHours(1)); }
        if (mutation == "during") { reader.Query = _ => { data.Clock.Now = plan.Release.ValidUntilUtc; return null; }; }
        Assert.Throws<InvalidOperationException>(() => WindowsNativeServicePreflight.InspectCore(plan, reader, data.Clock));
        Assert.Equal(mutation == "during" ? 1 : 0, reader.Calls.Count);
    }

    [Fact]
    public async Task ActualWindowsQueriesAreReadOnlyAndHaveNoMutationImportsOrAccessRights()
    {
        var imports = typeof(WindowsNativeServiceReader).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .Select(method => method.GetCustomAttribute<DllImportAttribute>()).Where(attribute => attribute is not null).Select(attribute => attribute!.EntryPoint).OrderBy(value => value).ToArray();
        Assert.Equal(new[] { "CloseServiceHandle", "OpenSCManagerW", "OpenServiceW", "QueryServiceConfigW", "QueryServiceStatusEx" }, imports);
        Assert.Equal(0x1u, WindowsNativeServiceReader.ManagerAccess); Assert.Equal(0x5u, WindowsNativeServiceReader.ServiceAccess);
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data);
        if (!OperatingSystem.IsWindows())
        { Assert.Throws<PlatformNotSupportedException>(() => WindowsNativeServicePreflight.Inspect(plan, data.Clock)); return; }
        var preview = WindowsNativeServicePreflight.Inspect(plan, data.Clock);
        Assert.Equal(15, preview.Services.Count); Assert.False(preview.ExecutionAuthorized);
        Assert.Equal(preview.Services.Any(service => service.ExistingRegistration), preview.HasConflictingRegistrations);
        // Fixed built-in service exercises the real config/status buffer branch without creating or changing anything.
        using var reader = new WindowsNativeServiceReader(); var system = reader.Read("EventLog");
        Assert.NotNull(system); Assert.True(system.ServiceType > 0); Assert.True(system.BinaryCommand.Length > 0); Assert.InRange(system.State, 1u, 7u);
    }

    [Theory]
    [InlineData("valid")]
    [InlineData("header")]
    [InlineData("past")]
    [InlineData("unaligned")]
    [InlineData("unterminated")]
    public void NativeConfigurationStringsMustRemainInsideTheBoundedBuffer(string mutation)
    {
        var buffer = Marshal.AllocHGlobal(1024);
        try
        {
            var bytes = new byte[1024]; Encoding.Unicode.GetBytes("synthetic\0").CopyTo(bytes, 256);
            if (mutation == "unterminated") { Array.Fill(bytes, (byte)65, 256, bytes.Length - 256); }
            Marshal.Copy(bytes, 0, buffer, bytes.Length);
            var value = IntPtr.Add(buffer, mutation switch { "header" => 0, "past" => 1024, "unaligned" => 257, _ => 256 });
            if (mutation == "valid") { Assert.Equal("synthetic", WindowsNativeServiceReader.ReadString(buffer, 1024, value)); }
            else { Assert.Throws<InvalidOperationException>(() => WindowsNativeServiceReader.ReadString(buffer, 1024, value)); }
            Assert.Equal(string.Empty, WindowsNativeServiceReader.ReadString(buffer, 1024, IntPtr.Zero));
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static async Task<NativeApprovedInstallationPlan> Plan(SyntheticNativeBundle data) => NativeApprovedInstallationPlan.Create(
        await data.Release([1]), Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), data.Clock);
    private sealed class Reader : INativeServiceReader
    {
        public List<string> Calls { get; } = [];
        public Func<string, NativeServiceReadFacts?> Query { get; set; } = _ => null;
        public NativeServiceReadFacts? Read(string serviceName) { Calls.Add(serviceName); return Query(serviceName); }
    }
}
