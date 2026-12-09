using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativePostgresClusterExecutionTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    private const ulong SyntheticIdentity = 12345678901234567890;

    [Fact]
    public async Task DurableIntentPrecedesInitAndVerifiedIdentitySurvivesWorkerRestart()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnInit = async () =>
        {
            Assert.Contains("\"ClusterSha256\":null", await fixture.ReceiptText());
            host.Facts = new(NativePostgresClusterPresence.Initialized, SyntheticIdentity);
        };
        Assert.Equal(NativeInstallationObservation.NotApplied, await Create().InspectAsync());
        Assert.Empty(fixture.Files.ListFiles());
        await Create().ApplyAsync();
        Assert.DoesNotContain(SyntheticIdentity.ToString(System.Globalization.CultureInfo.InvariantCulture), await fixture.ReceiptText());
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Applied, await Create().InspectAsync());
        await Create().ApplyAsync();
        Assert.Equal(1, host.Calls);
        WindowsNativePostgresClusterExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterruptedInitNeverPermitsAnAutomaticSecondAttempt(bool hasEffect)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnInit = () =>
        {
            if (hasEffect) { host.Facts = new(NativePostgresClusterPresence.Initialized, SyntheticIdentity); }
            throw new IOException("synthetic interrupted operation");
        };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Create().ApplyAsync().AsTask());
        Assert.Null(error.InnerException);
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Unknown, await Create().InspectAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().ApplyAsync().AsTask());
        Assert.Equal(1, host.Calls);
        WindowsNativePostgresClusterExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("uncertain")]
    [InlineData("gate-denied")]
    public async Task ForeignAndUncertainDataAreNotAdoptedOrOverwritten(string scenario)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        if (scenario == "foreign") { host.Facts = new(NativePostgresClusterPresence.Initialized, SyntheticIdentity); }
        if (scenario == "uncertain") { host.Facts = new(NativePostgresClusterPresence.OwnedEmpty, SyntheticIdentity); }
        var gates = 0;
        var execution = new WindowsNativePostgresClusterExecution(plan, fixture.Files, host, _ =>
        {
            if (++gates == 3 && scenario == "gate-denied") { throw new InvalidOperationException(); }
            return ValueTask.CompletedTask;
        }, data.Clock);
        await Assert.ThrowsAsync<InvalidOperationException>(() => execution.ApplyAsync().AsTask());
        Assert.Equal(0, host.Calls);
        Assert.Equal(scenario == "gate-denied" ? 1 : 0, fixture.Files.ListFiles().Count);
        Assert.Equal(NativeInstallationObservation.Unknown, await execution.InspectAsync());
    }

    [Theory]
    [InlineData("substituted")]
    [InlineData("changed-receipt")]
    [InlineData("wrong-plan")]
    public async Task CompletedReceiptRequiresExactPlanAndDatabaseIdentity(string scenario)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnInit = () => { host.Facts = new(NativePostgresClusterPresence.Initialized, SyntheticIdentity); return ValueTask.CompletedTask; };
        await Create(plan).ApplyAsync();
        var expected = plan;
        if (scenario == "substituted") { host.Facts = new(NativePostgresClusterPresence.Initialized, SyntheticIdentity + 1); }
        if (scenario == "changed-receipt") { await fixture.Files.WriteAsync(Assert.Single(fixture.Files.ListFiles()), "{}"u8.ToArray(), replace: true); }
        if (scenario == "wrong-plan") { expected = await MakePlan(data); }
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Unknown, await Create(expected).InspectAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(expected).ApplyAsync().AsTask());
        Assert.Equal(1, host.Calls);
        WindowsNativePostgresClusterExecution Create(NativeApprovedInstallationPlan approved) =>
            new(approved, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Fact]
    public async Task CancellationDuringInitStillRecordsTheIndependentlyVerifiedEffect()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        using var canceled = new CancellationTokenSource();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnInit = () =>
        {
            host.Facts = new(NativePostgresClusterPresence.Initialized, SyntheticIdentity);
            canceled.Cancel();
            return ValueTask.CompletedTask;
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().ApplyAsync(canceled.Token).AsTask());
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Applied, await Create().InspectAsync());
        Assert.Equal(1, host.Calls);
        WindowsNativePostgresClusterExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    private static async Task<NativeApprovedInstallationPlan> MakePlan(SyntheticNativeBundle test) =>
        NativeApprovedInstallationPlan.Create(await test.Release(test.Build()), Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), test.Clock);

    private sealed class Host(NativeApprovedInstallationPlan expected) : INativePostgresClusterOperations
    {
        internal NativePostgresClusterFacts Facts { get; set; } = new(NativePostgresClusterPresence.OwnedEmpty, 0);
        internal int Calls { get; private set; }
        internal Func<ValueTask> OnInit { get; set; } = () => throw new InvalidOperationException();

        public ValueTask<NativePostgresClusterFacts> InspectAsync(NativeApprovedInstallationPlan plan, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            Assert.Equal(expected.Request, plan.Request);
            return ValueTask.FromResult(Facts);
        }
        public ValueTask InitializeAsync(NativeApprovedInstallationPlan plan)
        {
            Assert.Equal(expected.Request, plan.Request);
            Calls++;
            return OnInit();
        }
    }

    private sealed class Fixture : IDisposable
    {
        private readonly string root;
        private readonly string sid;
        internal ProtectedDirectory Files { get; private set; }
        internal Fixture()
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            var repo = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(repo.FullName, "FinancialAssistant.Backend.sln")))
            { repo = repo.Parent ?? throw new DirectoryNotFoundException(); }
            root = Path.Combine(repo.FullName, ".codex-runtime", "postgres-cluster-receipts", Guid.NewGuid().ToString("N"));
            using var identity = WindowsIdentity.GetCurrent();
            var owner = identity.User ?? throw new InvalidOperationException();
            sid = owner.Value;
            Directory.CreateDirectory(root);
            var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false); acl.SetOwner(owner);
            acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(root).SetAccessControl(acl);
            Files = new ProtectedDirectory(root, sid, 64);
        }
        internal async Task<string> ReceiptText() =>
            Encoding.UTF8.GetString((await Files.ReadAsync(Assert.Single(Files.ListFiles()), 2048))!);
        internal void Reopen() { Files.Dispose(); Files = new ProtectedDirectory(root, sid, 64); }
        public void Dispose()
        {
            try { foreach (var name in Files.ListFiles()) { Files.DeleteFile(name); } }
            finally { Files.Dispose(); }
            File.Delete(Path.Combine(root, ".lease"));
            Directory.Delete(root);
        }
    }
}
