using System.Security.AccessControl;
using System.Security.Principal;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeServiceRegistrationTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task WritesIntentBeforeCreateAndDoesNotRepeatCompletedRegistrations()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        scm.OnCreate = service => Assert.Contains(fixture.Files.ListFiles(), file => file == service.ReceiptName);
        await Apply(fixture, data, plan, scm);
        Assert.Equal(15, scm.Created.Count);
        Assert.All(scm.Created, service =>
        {
            Assert.Equal("NT SERVICE\\" + service.Name, service.Account);
            Assert.StartsWith("\"C:\\Program Files\\FinancialAssistant\\releases\\poc-test\\services\\", service.Command);
            Assert.EndsWith("\" --environment WindowsNative", service.Command);
        });
        await Apply(fixture, data, plan, scm);
        Assert.Equal(15, scm.Created.Count); Assert.Equal(15, fixture.Files.ListFiles().Count);
    }

    [Theory]
    [InlineData("foreign")]
    [InlineData("matching")]
    [InlineData("unreadable")]
    public async Task LateRosterConflictBlocksEveryCreateBeforeAnyReceipt(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        var service = DisabledNativeService.Create(plan, NativeServiceCatalog.Services[^1].Id);
        if (mutation == "unreadable") { scm.OnRead = name => { if (name == service.Name) { throw new IOException("private synthetic diagnostic"); } }; }
        else { scm.State[service.Name] = Facts(service) with { DisplayName = mutation == "foreign" ? "foreign" : service.DisplayName }; }
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
        Assert.Empty(scm.Created); Assert.Empty(fixture.Files.ListFiles()); Assert.Null(error.InnerException);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RestartDoesNotAdoptAnUnconfirmedEffectButCanRetryAnAbsentService(bool effect)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        scm.OnCreate = service =>
        {
            if (scm.Created.Count != 1) { return; }
            if (effect) { scm.State[service.Name] = Facts(service); }
            throw new IOException("synthetic native interruption");
        };
        await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
        Assert.Single(scm.Created); Assert.Equal(2, fixture.Files.ListFiles().Count);
        fixture.Reopen();
        scm.OnCreate = null;
        if (effect)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
            Assert.Single(scm.Created); Assert.Equal(2, scm.State.Count);
        }
        else
        {
            await Apply(fixture, data, plan, scm);
            Assert.Equal(15, scm.State.Count); Assert.Equal(15, scm.Created.Count);
        }
    }

    [Fact]
    public async Task CancellationDuringCreatePersistsConfirmationBeforeReturningAndResumes()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        using var cancellation = new CancellationTokenSource();
        scm.OnCreate = _ => cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Apply(fixture, data, plan, scm, token: cancellation.Token));
        Assert.Single(scm.Created); Assert.Single(fixture.Files.ListFiles());
        scm.OnCreate = null; await Apply(fixture, data, plan, scm); Assert.Equal(15, scm.Created.Count);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("running")]
    [InlineData("replaced")]
    [InlineData("enabled")]
    [InlineData("arguments")]
    [InlineData("wrong-plan")]
    [InlineData("invalid-receipt")]
    [InlineData("unexpected-file")]
    public async Task DriftOrForeignReceiptsNeverCauseRecreationOrRepair(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        await Apply(fixture, data, plan, scm);
        var service = scm.Created[0]; var actual = scm.State[service.Name];
        switch (mutation)
        {
            case "missing": scm.State.Remove(service.Name); break;
            case "running": scm.State[service.Name] = actual with { State = 4 }; break;
            case "replaced": scm.State[service.Name] = actual with { DisplayName = service.Name }; break;
            case "enabled": scm.State[service.Name] = actual with { StartType = 2 }; break;
            case "arguments": scm.State[service.Name] = actual with { BinaryCommand = actual.BinaryCommand + " --unknown" }; break;
            case "wrong-plan": plan = await Plan(data); break;
            case "invalid-receipt": await fixture.Files.WriteAsync(service.ReceiptName, new byte[] { 1 }, replace: true); break;
            case "unexpected-file": await fixture.Files.WriteAsync(new string('A', 64) + ".object", new byte[] { 1 }, replace: false); break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
        Assert.Equal(15, scm.Created.Count);
    }

    [Theory]
    [InlineData("deny")]
    [InlineData("cancel")]
    [InlineData("expire")]
    [InlineData("name-race")]
    public async Task RechecksLiveAuthorizationAndAbsenceAfterDurableIntent(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        using var cancellation = new CancellationTokenSource();
        var calls = 0;
        ValueTask Gate(CancellationToken _)
        {
            if (++calls == 2)
            {
                Assert.Single(fixture.Files.ListFiles());
                var service = DisabledNativeService.Create(plan, NativeServiceCatalog.Services[0].Id);
                if (mutation == "cancel") { cancellation.Cancel(); }
                if (mutation == "deny") { throw new InvalidOperationException(); }
                if (mutation == "expire") { data.Clock.Now = plan.Release.ValidUntilUtc; }
                if (mutation == "name-race") { scm.State[service.Name] = Facts(service); }
            }
            return ValueTask.CompletedTask;
        }
        var action = () => Apply(fixture, data, plan, scm, Gate, cancellation.Token);
        if (mutation == "cancel") { await Assert.ThrowsAnyAsync<OperationCanceledException>(action); }
        else { await Assert.ThrowsAsync<InvalidOperationException>(action); }
        Assert.Empty(scm.Created); Assert.Single(fixture.Files.ListFiles());
    }

    [Fact]
    public async Task MismatchingNativeReadbackCannotCommitOwnership()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm
        { Readback = facts => facts with { State = 4 } };
        await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
        Assert.Single(scm.Created); Assert.Single(fixture.Files.ListFiles());
    }

    private static Task PlatformGuard() => Assert.ThrowsAsync<PlatformNotSupportedException>(() =>
        WindowsNativeServiceRegistration.RegisterAsync(null!, null!, null!, null!));

    [Theory]
    [InlineData("empty", NativeInstallationObservation.NotApplied)]
    [InlineData("intent-before-create", NativeInstallationObservation.NotApplied)]
    [InlineData("partial", NativeInstallationObservation.NotApplied)]
    [InlineData("uncertain", NativeInstallationObservation.Unknown)]
    [InlineData("foreign", NativeInstallationObservation.Unknown)]
    [InlineData("completed", NativeInstallationObservation.Applied)]
    [InlineData("drift", NativeInstallationObservation.Unknown)]
    public async Task ReconciliationIsReadOnlyAndRechecksActualScmState(string state, NativeInstallationObservation expected)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture();
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data); var scm = new FakeScm();
        var first = DisabledNativeService.Create(plan, NativeServiceCatalog.Services[0].Id);
        if (state is "intent-before-create" or "partial" or "uncertain")
        {
            scm.OnCreate = service =>
            {
                if (state == "partial" && scm.Created.Count == 0) { return; }
                if (state == "uncertain") { scm.State[service.Name] = Facts(service); }
                throw new IOException("synthetic interruption");
            };
            await Assert.ThrowsAsync<InvalidOperationException>(() => Apply(fixture, data, plan, scm));
        }
        if (state == "foreign") { scm.State[first.Name] = Facts(first); }
        if (state is "completed" or "drift") { await Apply(fixture, data, plan, scm); }
        if (state == "drift") { scm.State[first.Name] = Facts(first) with { State = 4 }; }
        var created = scm.Created.Count;
        var names = fixture.Files.ListFiles();
        Assert.Equal(expected, await WindowsNativeServiceRegistration.InspectCoreAsync(plan, fixture.Files, scm, data.Clock));
        Assert.Equal(created, scm.Created.Count);
        Assert.Equal(names, fixture.Files.ListFiles());
    }
    private static Task Apply(Fixture fixture, SyntheticNativeBundle data, NativeApprovedInstallationPlan plan, FakeScm scm,
        Func<CancellationToken, ValueTask>? gate = null, CancellationToken token = default) =>
        WindowsNativeServiceRegistration.RegisterCoreAsync(plan, fixture.Files, scm, gate ?? (_ => ValueTask.CompletedTask), data.Clock, token);
    private static async Task<NativeApprovedInstallationPlan> Plan(SyntheticNativeBundle data) =>
        NativeApprovedInstallationPlan.Create(await data.Release([1]), Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), data.Clock);
    private static NativeServiceReadFacts Facts(DisabledNativeService service) =>
        new(0x10, 4, 1, service.Command, service.Account, false, false, 1, service.DisplayName);

    private sealed class FakeScm : INativeServiceRegistration
    {
        public Dictionary<string, NativeServiceReadFacts> State { get; } = new(StringComparer.Ordinal);
        public List<DisabledNativeService> Created { get; } = [];
        public Action<DisabledNativeService>? OnCreate { get; set; }
        public Action<string>? OnRead { get; set; }
        public Func<NativeServiceReadFacts, NativeServiceReadFacts>? Readback { get; init; }
        public NativeServiceReadFacts? Read(string name) { OnRead?.Invoke(name); return State.GetValueOrDefault(name); }
        public NativeServiceReadFacts CreateDisabled(DisabledNativeService service)
        {
            OnCreate?.Invoke(service);
            var facts = Facts(service);
            State.Add(service.Name, facts); Created.Add(service);
            return Readback?.Invoke(facts) ?? facts;
        }
    }

    private sealed class Fixture : IDisposable
    {
        private readonly string root;
        private readonly string sid;
        public ProtectedDirectory Files { get; private set; }
        public Fixture()
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(repository.FullName, "FinancialAssistant.Backend.sln")))
            { repository = repository.Parent ?? throw new DirectoryNotFoundException(); }
            root = Path.Combine(repository.FullName, ".codex-runtime", "service-receipts", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw new InvalidOperationException();
            sid = owner.Value;
            var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false); acl.SetOwner(owner);
            acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            new DirectoryInfo(root).SetAccessControl(acl);
            Files = new ProtectedDirectory(root, sid, 64);
        }
        public void Reopen() { Files.Dispose(); Files = new ProtectedDirectory(root, sid, 64); }
        public void Dispose() { Files.Dispose(); Directory.Delete(root, recursive: true); }
    }
}
