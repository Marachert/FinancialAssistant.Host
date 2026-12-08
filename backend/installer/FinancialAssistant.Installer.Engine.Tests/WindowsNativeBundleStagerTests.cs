using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeBundleStagerTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task ActualProtectedStagingPublishesThirtyObjectsAndResumesWithoutRewriting()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Prepare(); var plan = fixture.Plan(release);
        using var bundle = await fixture.Open(release);
        var staged = await fixture.Stage(bundle, plan);
        Assert.Equal(30, staged.WrittenObjects); Assert.Equal(0, staged.ReusedObjects);
        Assert.True(staged.StagedOnly); Assert.False(staged.NestedPayloadContentsVerified); Assert.False(staged.ExecutionAuthorized); Assert.False(staged.Installed);
        Assert.Equal(31, Directory.GetFiles(fixture.Target, "*.object").Length);
        var snapshots = Directory.GetFiles(fixture.Target, "*.object").ToDictionary(path => path, File.GetLastWriteTimeUtc);
        var resumed = await fixture.Stage(bundle, plan); Assert.Equal(0, resumed.WrittenObjects); Assert.Equal(30, resumed.ReusedObjects);
        foreach (var pair in fixture.Data.Payloads)
        {
            var path = Path.Combine(fixture.Target, Convert.ToHexString(SHA256.HashData(pair.Value)) + ".object");
            Assert.Equal(pair.Value, File.ReadAllBytes(path));
        }
        foreach (var pair in snapshots) { Assert.Equal(pair.Value, File.GetLastWriteTimeUtc(pair.Key)); }
    }

    [Theory]
    [InlineData("changed-payload")]
    [InlineData("traversal")]
    [InlineData("missing-entry")]
    public async Task InvalidArchiveNeverAcquiresOrWritesTarget(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Prepare(mutation); using var bundle = await fixture.Open(release);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Stage(bundle, fixture.Plan(release)));
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Target)); Assert.Null(error.InnerException); Assert.DoesNotContain(fixture.Target, error.ToString());
    }

    [Theory]
    [InlineData("operation")]
    [InlineData("installation")]
    [InlineData("settings")]
    [InlineData("marker")]
    [InlineData("extra")]
    [InlineData("corruption")]
    public async Task ForeignOrDamagedStagingIsRefusedAndPreserved(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Prepare(); var plan = fixture.Plan(release); using var bundle = await fixture.Open(release);
        await fixture.Stage(bundle, plan);
        if (mutation == "operation") { plan = NativeApprovedInstallationPlan.Create(release, plan.Request.InstallationId, Guid.NewGuid(), plan.SettingsSha256, fixture.Data.Clock); }
        if (mutation == "installation") { plan = NativeApprovedInstallationPlan.Create(release, Guid.NewGuid(), plan.Request.OperationId, plan.SettingsSha256, fixture.Data.Clock); }
        if (mutation == "settings") { plan = NativeApprovedInstallationPlan.Create(release, plan.Request.InstallationId, plan.Request.OperationId, new string('C', 64), fixture.Data.Clock); }
        if (mutation == "extra") { File.WriteAllBytes(Path.Combine(fixture.Target, new string('E', 64) + ".object"), [1]); }
        if (mutation == "corruption")
        {
            var first = fixture.Data.Payloads.First().Value;
            File.WriteAllBytes(Path.Combine(fixture.Target, Convert.ToHexString(SHA256.HashData(first)) + ".object"), new byte[first.Length]);
        }
        if (mutation == "marker")
        {
            var hashes = fixture.Data.Payloads.Values.Select(bytes => Convert.ToHexString(SHA256.HashData(bytes)) + ".object").ToHashSet(StringComparer.Ordinal);
            var marker = Directory.GetFiles(fixture.Target, "*.object").Single(path => !hashes.Contains(Path.GetFileName(path)));
            File.WriteAllBytes(marker, "foreign"u8.ToArray());
        }
        var snapshot = Directory.GetFiles(fixture.Target, "*.object").ToDictionary(path => path, File.ReadAllBytes);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Stage(bundle, plan));
        foreach (var pair in snapshot) { Assert.Equal(pair.Value, File.ReadAllBytes(pair.Key)); }
    }

    [Fact]
    public async Task UnboundObjectsAndMismatchedReleaseCannotBeAdopted()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Prepare(); var plan = fixture.Plan(release); using var bundle = await fixture.Open(release);
        var changed = new SyntheticNativeBundle(signer); var bytes = changed.Build(); var foreign = await changed.Release(bytes);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Stage(bundle, fixture.Plan(foreign)));
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Target));
        var value = fixture.Data.Payloads.First().Value;
        var path = Path.Combine(fixture.Target, Convert.ToHexString(SHA256.HashData(value)) + ".object"); File.WriteAllBytes(path, value);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Stage(bundle, plan)); Assert.Equal(value, File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(fixture.Target, "*.object"));
    }

    [Fact]
    public async Task CancelledPartialOperationKeepsCommittedObjectsAndResumesSamePlan()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Prepare(); var plan = fixture.Plan(release); using var bundle = await fixture.Open(release);
        using var cancellation = new CancellationTokenSource();
        var clock = new SyntheticNativeBundle.CallbackClock(fixture.Data.Clock.Now, _ =>
        { if (Directory.GetFiles(fixture.Target, "*.object").Length >= 2) { cancellation.Cancel(); } });
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Stage(bundle, plan, clock, cancellation.Token));
        Assert.Equal(2, Directory.GetFiles(fixture.Target, "*.object").Length);
        var committed = Directory.GetFiles(fixture.Target, "*.object").ToDictionary(path => path, File.ReadAllBytes);
        // Simulate an interrupted write after the durable operation marker, under the same protected directory.
        for (var i = 0; i < 10; i++) { File.WriteAllBytes(Path.Combine(fixture.Target, Guid.NewGuid().ToString("N") + ".tmp"), [1]); }
        var resumed = await fixture.Stage(bundle, plan); Assert.Equal(29, resumed.WrittenObjects); Assert.Equal(1, resumed.ReusedObjects);
        Assert.Empty(Directory.GetFiles(fixture.Target, "*.tmp"));
        foreach (var pair in committed) { Assert.Equal(pair.Value, File.ReadAllBytes(pair.Key)); }
    }

    [Fact]
    public async Task ExpiryBeforeTargetOrDuringStagingCannotReportSuccess()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Prepare(); var plan = fixture.Plan(release); using var bundle = await fixture.Open(release);
        fixture.Data.Clock.Now = release.ValidUntilUtc;
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Stage(bundle, plan)); Assert.Empty(Directory.GetFileSystemEntries(fixture.Target));
        fixture.Data.Clock.Now = release.ValidFromUtc.AddMinutes(1);
        var clock = new SyntheticNativeBundle.CallbackClock(fixture.Data.Clock.Now, _ =>
        { if (Directory.GetFiles(fixture.Target, "*.object").Length >= 2) { fixture.Data.Clock.Now = release.ValidUntilUtc; } }, () => fixture.Data.Clock.Now);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Stage(bundle, plan, clock));
        Assert.Equal(2, Directory.GetFiles(fixture.Target, "*.object").Length);
        fixture.Data.Clock.Now = release.ValidFromUtc.AddMinutes(1);
        var resumed = await fixture.Stage(bundle, plan); Assert.Equal(1, resumed.ReusedObjects);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("long")]
    [InlineData("hash")]
    [InlineData("cancel")]
    public async Task StreamedPublicationDoesNotCommitInvalidOrCancelledObjects(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); using var target = new ProtectedDirectory(fixture.Target, fixture.Sid, 64);
        byte[] bytes = [1, 2, 3]; var digest = SHA256.HashData(bytes); var name = Convert.ToHexString(digest) + ".object";
        using var input = new MemoryStream(mutation == "hash" ? [4, 5, 6] : bytes);
        if (mutation == "cancel")
        { await Assert.ThrowsAnyAsync<OperationCanceledException>(() => target.WriteFromAsync(name, input, 3, digest, new CancellationToken(true))); }
        else { await Assert.ThrowsAsync<IOException>(() => target.WriteFromAsync(name, input, mutation == "short" ? 4 : mutation == "long" ? 2 : 3, digest)); }
        Assert.Empty(target.ListFiles());
        input.Position = 0;
        using var valid = new MemoryStream(bytes); await target.WriteFromAsync(name, valid, 3, digest);
        valid.Position = 0; await Assert.ThrowsAsync<IOException>(() => target.WriteFromAsync(name, valid, 3, digest));
        Assert.Equal(bytes, await target.ReadAsync(name, 3));
    }

    [Fact]
    public async Task LargeStreamingWriteKeepsBufferedBoundsAndExclusiveLease()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); using var target = new ProtectedDirectory(fixture.Target, fixture.Sid, 64);
        var bytes = new byte[16 * 1024 * 1024]; var hash = SHA256.HashData(bytes); var name = Convert.ToHexString(hash) + ".object";
        using var input = new MemoryStream(bytes); await target.WriteFromAsync(name, input, bytes.Length, hash);
        await Assert.ThrowsAsync<IOException>(() => target.ReadAsync(name, 12 * 1024 * 1024));
        using var opened = target.OpenRead(name, bytes.Length); Assert.Equal(bytes.Length, opened.Length);
        Assert.Throws<InvalidOperationException>(() => new ProtectedDirectory(fixture.Target, fixture.Sid, 64));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterruptedStreamingWriteCleansOnlyItsOwnTemporaryAndCanRetry(bool cancel)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); using var target = new ProtectedDirectory(fixture.Target, fixture.Sid, 64);
        var retained = new string('F', 64) + ".object"; await target.WriteAsync(retained, new byte[] { 9 }, false);
        var bytes = new byte[128 * 1024]; var hash = SHA256.HashData(bytes); var name = Convert.ToHexString(hash) + ".object";
        using var cancellation = new CancellationTokenSource(); using var input = new InterruptedStream(bytes, cancel ? cancellation : null);
        if (cancel) { await Assert.ThrowsAnyAsync<OperationCanceledException>(() => target.WriteFromAsync(name, input, bytes.Length, hash, cancellation.Token)); }
        else { await Assert.ThrowsAsync<IOException>(() => target.WriteFromAsync(name, input, bytes.Length, hash)); }
        Assert.Equal(new[] { retained }, target.ListFiles()); Assert.Equal(new byte[] { 9 }, await target.ReadAsync(retained, 1));
        using var retry = new MemoryStream(bytes); await target.WriteFromAsync(name, retry, bytes.Length, hash);
        Assert.Equal(2, target.ListFiles().Count);
    }

    [Fact]
    public async Task IdenticalPayloadsShareOneVerifiedObjectWithoutLosingComponentInspection()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var first = fixture.Data.Payloads.First().Value;
        foreach (var id in fixture.Data.Payloads.Keys.ToArray()) { fixture.Data.Payloads[id] = first; }
        var release = await fixture.Prepare(); using var bundle = await fixture.Open(release); var plan = fixture.Plan(release);
        var result = await fixture.Stage(bundle, plan); Assert.Equal(1, result.WrittenObjects); Assert.Equal(0, result.ReusedObjects);
        result = await fixture.Stage(bundle, plan); Assert.Equal(0, result.WrittenObjects); Assert.Equal(1, result.ReusedObjects);
        Assert.Equal(2, Directory.GetFiles(fixture.Target, "*.object").Length);
    }

    private sealed class InterruptedStream(byte[] bytes, CancellationTokenSource? cancellation) : MemoryStream(bytes)
    {
        private int reads;
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken token = default)
        {
            if (++reads == 2)
            {
                if (cancellation is null) { throw new IOException("Synthetic interrupted write."); }
                cancellation.Cancel(); token.ThrowIfCancellationRequested();
            }
            return base.ReadAsync(buffer, token);
        }
    }

    private static async Task PlatformGuard() => await Assert.ThrowsAsync<PlatformNotSupportedException>(() =>
        WindowsNativeBundleStager.StageAsync(null!, null!, "/unused", "unused"));

    private sealed class Fixture : IDisposable
    {
        public SyntheticNativeBundle Data { get; }
        public string Root { get; }
        public string Cache => Path.Combine(Root, "cache");
        public string Target => Path.Combine(Root, "target");
        public string Sid { get; }
        public Fixture(NativeReleaseSigningFixture signer)
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            Data = new(signer);
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(repository.FullName, "FinancialAssistant.Backend.sln"))) { repository = repository.Parent ?? throw new DirectoryNotFoundException(); }
            Root = Path.Combine(repository.FullName, ".codex-runtime", "bundle-staging", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Cache); Directory.CreateDirectory(Target);
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw new InvalidOperationException(); Sid = owner.Value;
            foreach (var path in new[] { Cache, Target })
            {
                var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false); acl.SetOwner(owner);
                foreach (var sid in new[] { Sid, "S-1-5-18", "S-1-5-32-544" }.Distinct(StringComparer.Ordinal))
                { acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid), FileSystemRights.FullControl, InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow)); }
                new DirectoryInfo(path).SetAccessControl(acl);
            }
        }
        public async Task<NativeVerifiedRelease> Prepare(string? mutation = null)
        {
            var bytes = Data.Build(mutation); var release = await Data.Release(bytes);
            File.WriteAllBytes(Path.Combine(Cache, release.BundleSha256 + ".object"), bytes); return release;
        }
        public NativeApprovedInstallationPlan Plan(NativeVerifiedRelease release) => NativeApprovedInstallationPlan.Create(release, Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), Data.Clock);
        public Task<WindowsNativeVerifiedBundle> Open(NativeVerifiedRelease release) => WindowsNativeVerifiedBundle.OpenAsync(release, Cache, Sid, Data.Clock);
        public Task<NativeBundleStagingResult> Stage(WindowsNativeVerifiedBundle bundle, NativeApprovedInstallationPlan plan, TimeProvider? clock = null, CancellationToken token = default)
            => WindowsNativeBundleStager.StageAsync(bundle, plan, Target, Sid, clock ?? Data.Clock, token);
        public void Dispose() { if (Directory.Exists(Root)) { Directory.Delete(Root, recursive: true); } }
    }
}
