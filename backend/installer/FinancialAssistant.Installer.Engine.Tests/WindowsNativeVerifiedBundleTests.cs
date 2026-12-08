using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text.Json;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeVerifiedBundleTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task ActualPinnedReadOnlyBundleIsRewoundAndDeniesReplacementOrAnotherWriter()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer);
        var release = await fixture.Release();
        using (var bundle = await fixture.Open(release))
        {
            Assert.True(bundle.PayloadBytesVerified); Assert.False(bundle.ArchiveContentsVerified);
            Assert.False(bundle.ExecutionAuthorized); Assert.False(bundle.Installed); Assert.False(bundle.Payload.CanWrite);
            Assert.Equal(0, bundle.Payload.Position);
            var bytes = new byte[fixture.Bytes.Length]; await bundle.Payload.ReadExactlyAsync(bytes);
            Assert.Equal(fixture.Bytes, bytes);
            Assert.Throws<NotSupportedException>(() => bundle.Payload.WriteByte(0));
            Assert.Throws<IOException>(() => File.OpenWrite(fixture.Path));
            Assert.Throws<IOException>(() => File.Delete(fixture.Path));
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Open(release));
            Assert.DoesNotContain(fixture.Root, bundle.ToString());
        }
        using var reopened = await fixture.Open(release); Assert.Equal(0, reopened.Payload.Position);
    }

    [Theory]
    [InlineData("bytes")]
    [InlineData("length")]
    [InlineData("missing")]
    public async Task MissingChangedOrMisSizedPayloadIsRefusedAndTheLeaseIsReleased(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Release();
        if (mutation == "missing") { File.Delete(fixture.Path); }
        else if (mutation == "length") { await File.WriteAllBytesAsync(fixture.Path, [1]); }
        else { var bytes = fixture.Bytes.ToArray(); bytes[0] ^= 1; await File.WriteAllBytesAsync(fixture.Path, bytes); }
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Open(release)); Assert.Null(error.InnerException);
        await File.WriteAllBytesAsync(fixture.Path, fixture.Bytes);
        using var verified = await fixture.Open(release); Assert.True(verified.PayloadBytesVerified);
    }

    [Fact]
    public async Task CancellationAndExpiredOrFutureApprovalCannotAcquireTheCacheLease()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Release();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WindowsNativeVerifiedBundle.OpenAsync(
            release, fixture.Root, fixture.Sid, fixture.Clock, new CancellationToken(true)));
        Assert.False(File.Exists(System.IO.Path.Combine(fixture.Root, ".lease")));
        fixture.Clock.Now = release.ValidUntilUtc;
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Open(release));
        fixture.Clock.Now = release.ValidFromUtc.AddTicks(-1);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Open(release));
        Assert.False(File.Exists(System.IO.Path.Combine(fixture.Root, ".lease")));
    }

    [Fact]
    public async Task ApprovalExpiryDuringHashingRejectsTheResultAndReleasesAllHandles()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Release();
        var clock = new JumpClock(fixture.Clock.Now, release.ValidUntilUtc);
        await Assert.ThrowsAsync<InvalidOperationException>(() => WindowsNativeVerifiedBundle.OpenAsync(release, fixture.Root, fixture.Sid, clock));
        using var retry = await fixture.Open(release); Assert.True(retry.PayloadBytesVerified);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task CancellationAtApprovalChecksCannotPublishAVerifiedLease(int check)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Release();
        using var cancellation = new CancellationTokenSource();
        var clock = new CancelClock(fixture.Clock.Now, cancellation, check);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WindowsNativeVerifiedBundle.OpenAsync(
            release, fixture.Root, fixture.Sid, clock, cancellation.Token));
        using var retry = await fixture.Open(release); Assert.True(retry.PayloadBytesVerified);
    }

    [Fact]
    public async Task StreamingLargerPackagesDoesNotWeakenExistingBufferedReadBounds()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer);
        using (var large = new FileStream(fixture.Path, FileMode.Open, FileAccess.Write)) { large.SetLength(16 * 1024 * 1024); }
        var length = new FileInfo(fixture.Path).Length;
        var digest = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(fixture.Path)));
        var renamed = System.IO.Path.Combine(fixture.Root, digest + ".object"); File.Move(fixture.Path, renamed);
        var release = await fixture.Release(length, digest);
        using (var directory = new ProtectedDirectory(fixture.Root, fixture.Sid))
        {
            await Assert.ThrowsAsync<IOException>(() => directory.ReadAsync(digest + ".object", 12 * 1024 * 1024));
            using var streaming = directory.OpenRead(digest + ".object", length); Assert.Equal(length, streaming.Length);
            Assert.Throws<ArgumentOutOfRangeException>(() => directory.OpenRead(digest + ".object", 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => directory.OpenRead(digest + ".object", 8589934593));
        }
        using var bundle = await fixture.Open(release); Assert.Equal(length, bundle.Payload.Length);
    }

    [Fact]
    public async Task DisposedBundleAndDisposedDirectoryCannotExposeNewHandles()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Release();
        var bundle = await fixture.Open(release); bundle.Dispose(); bundle.Dispose();
        Assert.Throws<ObjectDisposedException>(() => bundle.Payload);
        var directory = new ProtectedDirectory(fixture.Root, fixture.Sid); directory.Dispose();
        Assert.Throws<ObjectDisposedException>(() => directory.OpenRead(fixture.Digest + ".object", fixture.Bytes.Length));
    }

    [Fact]
    public async Task WrongIdentityOrUntrustedCachePathCannotBeUsedForPackageVerification()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(signer); var release = await fixture.Release();
        await Assert.ThrowsAsync<InvalidOperationException>(() => WindowsNativeVerifiedBundle.OpenAsync(
            release, fixture.Root, "S-1-5-21-0-0-0-9999", fixture.Clock));
        await Assert.ThrowsAsync<InvalidOperationException>(() => WindowsNativeVerifiedBundle.OpenAsync(
            release, AppContext.BaseDirectory, fixture.Sid, fixture.Clock));
        using var retry = await fixture.Open(release); Assert.True(retry.PayloadBytesVerified);
    }

    private async Task PlatformGuard()
    {
        var clock = new Clock(); var release = await MakeRelease(signer, clock, 4096, new string('A', 64));
        await Assert.ThrowsAsync<PlatformNotSupportedException>(() => WindowsNativeVerifiedBundle.OpenAsync(release, "/unused", "unused", clock));
    }

    private static async Task<NativeVerifiedRelease> MakeRelease(NativeReleaseSigningFixture signer, Clock clock, long bytes, string digest)
    {
        var document = new NativeQualifiedReleaseDocument
        {
            SchemaVersion = 1,
            Kind = "qualified-native-release",
            QualificationId = Guid.NewGuid(),
            ReleaseId = "poc-test",
            ApplicationVersion = "1.0.0",
            RuntimeTarget = "net10.0",
            RuntimeIdentifier = "win-x64",
            PackagingEngine = "nsis",
            BundleFileName = "FinancialAssistant-poc-test-win-x64.zip",
            BundleBytes = bytes,
            BundleSha256 = digest,
            Targets = ["windows-11", "windows-server-2022", "windows-server-2025"],
            Components = NativeQualifiedReleaseVerifier.RequiredComponents.ToArray(),
            Policy = new()
            {
                CompleteOfflineBundle = true,
                AutomaticDownloadsAllowed = false,
                AutomaticSpendingAllowed = false,
                ExternalProvidersEnabled = false,
                UninstallRetainsData = true,
                SharedDependencyRemovalAllowed = false
            }
        };
        var payload = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["iss"] = NativeQualifiedReleaseVerifier.Issuer,
            ["aud"] = NativeQualifiedReleaseVerifier.Audience,
            ["nbf"] = clock.Now.AddMinutes(-1).ToUnixTimeSeconds(),
            ["iat"] = clock.Now.ToUnixTimeSeconds(),
            ["exp"] = clock.Now.AddMinutes(15).ToUnixTimeSeconds(),
            ["manifest"] = document
        }, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        return await new NativeQualifiedReleaseVerifier(signer.PublicKey(), signer.Fingerprint, clock).VerifyAsync(signer.Sign(payload));
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-08T00:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }
    private sealed class JumpClock(DateTimeOffset first, DateTimeOffset next) : TimeProvider
    {
        private int reads;
        public override DateTimeOffset GetUtcNow() => ++reads == 1 ? first : next;
    }
    private sealed class CancelClock(DateTimeOffset now, CancellationTokenSource cancellation, int check) : TimeProvider
    {
        private int reads;
        public override DateTimeOffset GetUtcNow() { if (++reads == check) { cancellation.Cancel(); } return now; }
    }
    private sealed class Fixture : IDisposable
    {
        private readonly NativeReleaseSigningFixture signer;
        public string Root { get; }
        public string Sid { get; }
        public byte[] Bytes { get; } = "synthetic-qualified-bundle-bytes-only"u8.ToArray();
        public string Digest => Convert.ToHexString(SHA256.HashData(Bytes));
        public string Path => System.IO.Path.Combine(Root, Digest + ".object");
        public Clock Clock { get; } = new();
        public Fixture(NativeReleaseSigningFixture signer)
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            this.signer = signer;
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(System.IO.Path.Combine(repository.FullName, "FinancialAssistant.Backend.sln")))
            { repository = repository.Parent ?? throw new DirectoryNotFoundException(); }
            Root = System.IO.Path.Combine(repository.FullName, ".codex-runtime", "qualified-bundle", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw new InvalidOperationException(); Sid = owner.Value;
            var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false); acl.SetOwner(owner);
            foreach (var sid in new[] { Sid, "S-1-5-18", "S-1-5-32-544" }.Distinct(StringComparer.Ordinal))
            {
                acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid), FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            }
            new DirectoryInfo(Root).SetAccessControl(acl); File.WriteAllBytes(Path, Bytes);
        }
        public Task<NativeVerifiedRelease> Release(long? bytes = null, string? digest = null) => MakeRelease(signer, Clock, bytes ?? Bytes.Length, digest ?? Digest);
        public Task<WindowsNativeVerifiedBundle> Open(NativeVerifiedRelease release) => WindowsNativeVerifiedBundle.OpenAsync(release, Root, Sid, Clock);
        public void Dispose() { if (Directory.Exists(Root)) { Directory.Delete(Root, recursive: true); } }
    }
}
