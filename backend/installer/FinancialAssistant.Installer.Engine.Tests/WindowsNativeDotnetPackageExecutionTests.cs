using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeDotnetPackageExecutionTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task InstallsOnlyMissingPackagesInOrderAfterDurableIntent()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new ReceiptFixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.Verified.Add(NativeDotnetPackage.Runtime);
        host.OnLaunch = async package =>
        {
            var states = await ReadReceipts(fixture);
            Assert.Single(states, state => state.Contains("\"State\":\"Intent\"", StringComparison.Ordinal));
            Assert.Contains(states, state => state.Contains($"\"Package\":\"{package}\",\"State\":\"Intent\"", StringComparison.Ordinal));
            host.Verified.Add(package);
            return 0;
        };
        var engine = Create();
        Assert.Equal(NativeInstallationObservation.NotApplied, await engine.InspectAsync());
        Assert.Empty(fixture.Files.ListFiles());
        Assert.Equal(NativeInstallationObservation.Applied, await engine.ApplyAsync());
        Assert.Equal(new[] { NativeDotnetPackage.AspNetCore, NativeDotnetPackage.WindowsDesktop }, host.Launched);
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Applied, await Create().ApplyAsync());
        Assert.Equal(2, host.Launched.Count);
        WindowsNativeDotnetPackageExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Fact]
    public async Task RebootLeavesLaterPackagesUntouchedAndNeedsIndependentVerificationAfterBoot()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new ReceiptFixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan) { OnLaunch = _ => ValueTask.FromResult(3010) };
        Assert.Equal(NativeInstallationObservation.RebootRequired, await Create().ApplyAsync());
        Assert.Equal(NativeDotnetPackage.Runtime, Assert.Single(host.Launched));
        Assert.Single(fixture.Files.ListFiles());
        fixture.Reopen();
        host.Verified.Add(NativeDotnetPackage.Runtime);
        Assert.Equal(NativeInstallationObservation.RebootRequired, await Create().ApplyAsync());
        Assert.Single(host.Launched);

        host.BootId = Guid.NewGuid();
        host.Verified.Clear();
        Assert.Equal(NativeInstallationObservation.Unknown, await Create().InspectAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().ApplyAsync().AsTask());
        Assert.Single(host.Launched);
        host.Verified.Add(NativeDotnetPackage.Runtime);
        host.OnLaunch = package => { host.Verified.Add(package); return ValueTask.FromResult(0); };
        Assert.Equal(NativeInstallationObservation.Applied, await Create().ApplyAsync());
        Assert.Equal(3, host.Launched.Count);
        WindowsNativeDotnetPackageExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1603)]
    [InlineData(1641)]
    public async Task UnknownOrDisallowedResultsCannotBeRetriedEvenIfThePackageLooksPresent(int code)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new ReceiptFixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnLaunch = package =>
        {
            host.Verified.Add(package);
            if (code == -1) { throw new IOException("synthetic interrupted installer"); }
            return ValueTask.FromResult(code);
        };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Create().ApplyAsync().AsTask());
        Assert.Null(error.InnerException);
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Unknown, await Create().InspectAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().ApplyAsync().AsTask());
        Assert.Single(host.Launched);
        Assert.Contains("\"State\":\"Intent\"", Assert.Single(await ReadReceipts(fixture)));
        WindowsNativeDotnetPackageExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Fact]
    public async Task RecordsProcessResultBeforeReturningCancellation()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new ReceiptFixture();
        using var cancellation = new CancellationTokenSource();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnLaunch = package =>
        {
            host.Verified.Add(package);
            cancellation.Cancel();
            return ValueTask.FromResult(0);
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().ApplyAsync(cancellation.Token).AsTask());
        Assert.Contains("\"State\":\"ExitedSuccessfully\"", Assert.Single(await ReadReceipts(fixture)));
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.NotApplied, await Create().InspectAsync());
        Assert.Single(host.Launched);
        WindowsNativeDotnetPackageExecution Create() => new(plan, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Theory]
    [InlineData("uncertain")]
    [InlineData("boot")]
    [InlineData("unauthorized")]
    [InlineData("expired")]
    public async Task UnverifiedTargetStateNeverLaunchesAPackage(string problem)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new ReceiptFixture();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        if (problem == "uncertain") { host.Unknown = NativeDotnetPackage.WindowsDesktop; }
        if (problem == "boot") { host.BootId = Guid.Empty; }
        var gates = 0;
        var engine = new WindowsNativeDotnetPackageExecution(plan, fixture.Files, host, _ =>
        {
            if (++gates != 3) { return ValueTask.CompletedTask; }
            if (problem == "unauthorized") { throw new InvalidOperationException(); }
            if (problem == "expired") { data.Clock.Now = plan.Release.ValidUntilUtc; }
            return ValueTask.CompletedTask;
        }, data.Clock);
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.ApplyAsync().AsTask());
        Assert.Empty(host.Launched);
        Assert.Equal(problem is "uncertain" or "boot" ? 0 : 1, fixture.Files.ListFiles().Count);
        Assert.Equal(NativeInstallationObservation.Unknown, await engine.InspectAsync());
    }

    [Theory]
    [InlineData("foreign-plan")]
    [InlineData("modified-receipt")]
    [InlineData("missing-after-success")]
    public async Task ForeignReceiptsAndDriftBlockAlreadyCompletedPackages(string problem)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new ReceiptFixture();
        using var cancellation = new CancellationTokenSource();
        var data = new SyntheticNativeBundle(signer);
        var plan = await MakePlan(data);
        var host = new Host(plan);
        host.OnLaunch = package =>
        {
            host.Verified.Add(package);
            cancellation.Cancel();
            return ValueTask.FromResult(0);
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(plan).ApplyAsync(cancellation.Token).AsTask());
        var expected = plan;
        if (problem == "foreign-plan") { expected = await MakePlan(data); }
        if (problem == "modified-receipt")
        {
            var file = Assert.Single(fixture.Files.ListFiles());
            await fixture.Files.WriteAsync(file, "{}"u8.ToArray(), replace: true);
        }
        if (problem == "missing-after-success") { host.Verified.Clear(); }
        fixture.Reopen();
        Assert.Equal(NativeInstallationObservation.Unknown, await Create(expected).InspectAsync());
        await Assert.ThrowsAsync<InvalidOperationException>(() => Create(expected).ApplyAsync().AsTask());
        Assert.Single(host.Launched);
        WindowsNativeDotnetPackageExecution Create(NativeApprovedInstallationPlan approved) =>
            new(approved, fixture.Files, host, _ => ValueTask.CompletedTask, data.Clock);
    }

    private static async Task<NativeApprovedInstallationPlan> MakePlan(SyntheticNativeBundle data) =>
        NativeApprovedInstallationPlan.Create(await data.Release(data.Build()), Guid.NewGuid(), Guid.NewGuid(), new string('A', 64), data.Clock);

    private static async Task<string[]> ReadReceipts(ReceiptFixture fixture) =>
        await Task.WhenAll(fixture.Files.ListFiles().Select(async name => Encoding.UTF8.GetString((await fixture.Files.ReadAsync(name, 2048))!)));

    private sealed class Host(NativeApprovedInstallationPlan expected) : INativeDotnetPackageOperations
    {
        internal Guid BootId { get; set; } = Guid.NewGuid();
        internal NativeDotnetPackage? Unknown { get; set; }
        internal List<NativeDotnetPackage> Launched { get; } = [];
        internal HashSet<NativeDotnetPackage> Verified { get; } = [];
        internal Func<NativeDotnetPackage, ValueTask<int>> OnLaunch { get; set; } = _ => throw new InvalidOperationException();
        public ValueTask<Guid> ReadBootIdAsync(CancellationToken token) => ValueTask.FromResult(BootId);
        public ValueTask<NativeDotnetPackagePresence> InspectAsync(NativeApprovedInstallationPlan plan, NativeDotnetPackage package, CancellationToken token)
        {
            Assert.Equal(expected.Request, plan.Request);
            return ValueTask.FromResult(package == Unknown ? NativeDotnetPackagePresence.Unknown :
                Verified.Contains(package) ? NativeDotnetPackagePresence.Verified : NativeDotnetPackagePresence.Absent);
        }
        public ValueTask<int> InstallOfflineAsync(NativeApprovedInstallationPlan plan, NativeDotnetPackage package)
        {
            Assert.Equal(expected.Request, plan.Request);
            Launched.Add(package);
            return OnLaunch(package);
        }
    }

    private sealed class ReceiptFixture : IDisposable
    {
        private readonly string root;
        private readonly string sid;
        internal ProtectedDirectory Files { get; private set; }
        internal ReceiptFixture()
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(repository.FullName, "FinancialAssistant.Backend.sln")))
            { repository = repository.Parent ?? throw new DirectoryNotFoundException(); }
            root = Path.Combine(repository.FullName, ".codex-runtime", "dotnet-package-receipts", Guid.NewGuid().ToString("N"));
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
