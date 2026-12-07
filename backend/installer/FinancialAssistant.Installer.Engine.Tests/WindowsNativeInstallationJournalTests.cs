using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class WindowsNativeInstallationJournalTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    [InlineData(10)]
    [InlineData(32)]
    [InlineData(63)]
    public async Task ReopeningCleansBoundedAbandonedWritesWithoutChangingTheCommittedCheckpoint(int count)
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture();
        using (var store = fixture.Open())
        {
            await store.WriteAsync(fixture.Initial);
            await store.WriteAsync(fixture.Initial with { StepPending = true });
        }
        var checkpoint = Directory.EnumerateFiles(fixture.Root, "*.object").Single();
        var before = await File.ReadAllBytesAsync(checkpoint);
        for (var index = 0; index < count; index++)
        { await File.WriteAllBytesAsync(Path.Combine(fixture.Root, Guid.NewGuid().ToString("N") + ".tmp"), "abandoned-write"u8.ToArray()); }
        using var reopened = fixture.Open();
        Assert.Empty(Directory.EnumerateFiles(fixture.Root, "*.tmp"));
        Assert.Equal(before, await File.ReadAllBytesAsync(checkpoint));
        Assert.Equal(fixture.Initial with { StepPending = true }, await reopened.ReadAsync());
        await reopened.WriteAsync(fixture.Initial with { CompletedSteps = 1 });
        Assert.Equal(fixture.Initial with { CompletedSteps = 1 }, await reopened.ReadAsync());
    }

    [Fact]
    public async Task AbandonedWriteCleanupPreservesOtherObjectsAndReleasesTheLeaseAfterDisposal()
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture();
        var other = Path.Combine(fixture.Root, new string('F', 64) + ".object");
        await File.WriteAllBytesAsync(other, "preserve-this-object"u8.ToArray());
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await File.WriteAllBytesAsync(Path.Combine(fixture.Root, Guid.NewGuid().ToString("N") + ".tmp"), "abandoned"u8.ToArray());
            using var store = fixture.Open();
            Assert.Null(await store.ReadAsync()); Assert.Empty(Directory.EnumerateFiles(fixture.Root, "*.tmp"));
            Assert.Equal("preserve-this-object"u8.ToArray(), await File.ReadAllBytesAsync(other));
        }
    }

    [Fact]
    public async Task ActualProtectedJournalSurvivesReopenAndPreventsASecondWriter()
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture();
        using (var store = fixture.Open())
        {
            Assert.Null(await store.ReadAsync()); await store.WriteAsync(fixture.Initial);
            Assert.Throws<InvalidOperationException>(() => fixture.Open());
            await store.WriteAsync(fixture.Initial with { StepPending = true });
            Assert.DoesNotContain(fixture.Root, store.ToString());
        }
        using var reopened = fixture.Open();
        Assert.Equal(fixture.Initial with { StepPending = true }, await reopened.ReadAsync());
        await reopened.WriteAsync(fixture.Initial with { CompletedSteps = 1 });
        Assert.Equal(fixture.Initial with { CompletedSteps = 1 }, await reopened.ReadAsync());
        Assert.All(Directory.EnumerateFiles(fixture.Root), path => Assert.False(path.EndsWith(".tmp", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("installation")]
    [InlineData("operation")]
    [InlineData("digest")]
    [InlineData("negative")]
    [InlineData("overflow")]
    [InlineData("skip")]
    [InlineData("pending-clear")]
    [InlineData("reboot-without-intent")]
    public async Task InvalidOrForeignStateCannotOverwriteAnOwnedJournal(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture(); using var store = fixture.Open();
        var pending = fixture.Initial with { StepPending = true }; await store.WriteAsync(fixture.Initial); await store.WriteAsync(pending);
        var changed = mutation switch
        {
            "installation" => pending with { InstallationId = Guid.NewGuid() },
            "operation" => pending with { OperationId = Guid.NewGuid() },
            "digest" => pending with { ApprovedPlanSha256 = new string('B', 64) },
            "negative" => pending with { CompletedSteps = -1 },
            "overflow" => pending with { CompletedSteps = 7 },
            "skip" => pending with { CompletedSteps = 2, StepPending = false },
            "pending-clear" => fixture.Initial,
            "reboot-without-intent" => fixture.Initial with { RebootRequired = true },
            _ => throw new InvalidOperationException()
        };
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await store.WriteAsync(changed));
        Assert.Equal(pending, await store.ReadAsync());
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("duplicate")]
    [InlineData("unknown")]
    [InlineData("version")]
    [InlineData("type")]
    [InlineData("malformed")]
    public async Task MalformedOrAmbiguousPersistedDocumentsFailClosed(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture();
        using (var store = fixture.Open()) { await store.WriteAsync(fixture.Initial); }
        var path = Directory.EnumerateFiles(fixture.Root, "*.object").Single();
        var document = await File.ReadAllTextAsync(path);
        document = mutation switch
        {
            "missing" => document.Replace("\"completedSteps\":0,", "", StringComparison.Ordinal),
            "duplicate" => document.Replace("\"completedSteps\":0", "\"completedSteps\":0,\"completedSteps\":0", StringComparison.Ordinal),
            "unknown" => document.Replace("\"completedSteps\":0", "\"completedSteps\":0,\"arbitrary\":true", StringComparison.Ordinal),
            "version" => document.Replace("\"schemaVersion\":1", "\"schemaVersion\":2", StringComparison.Ordinal),
            "type" => document.Replace("\"stepPending\":false", "\"stepPending\":\"false\"", StringComparison.Ordinal),
            "malformed" => "not-json",
            _ => throw new InvalidOperationException()
        };
        await File.WriteAllTextAsync(path, document, new UTF8Encoding(false));
        using var reopened = fixture.Open();
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await reopened.ReadAsync());
        Assert.Equal(document, await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task CorruptOrForeignExistingJournalIsNeverReplacedByANewOperation()
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture();
        using (var store = fixture.Open()) { await store.WriteAsync(fixture.Initial); }
        var foreign = fixture.Request with { OperationId = Guid.NewGuid() };
        using var other = new WindowsNativeInstallationJournal(fixture.Root, fixture.Sid, foreign);
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await other.WriteAsync(
            fixture.Initial with { OperationId = foreign.OperationId }));
    }

    [Fact]
    public async Task CancelledWriteAndDisposedStoreDoNotChangeThePersistedCheckpoint()
    {
        if (!OperatingSystem.IsWindows()) { PlatformGuard(); return; }
        using var fixture = new Fixture(); var store = fixture.Open();
        await store.WriteAsync(fixture.Initial);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await store.WriteAsync(
            fixture.Initial with { StepPending = true }, new CancellationToken(true)));
        Assert.Equal(fixture.Initial, await store.ReadAsync()); store.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(async () => await store.ReadAsync());
    }

    private static void PlatformGuard() => Assert.Throws<PlatformNotSupportedException>(() =>
        new WindowsNativeInstallationJournal("/unused", "unused", new(Guid.NewGuid(), Guid.NewGuid(), new string('A', 64))));

    private sealed class Fixture : IDisposable
    {
        public string Root { get; }
        public string Sid { get; }
        public NativeInstallationRequest Request { get; } = new(Guid.NewGuid(), Guid.NewGuid(), new string('A', 64));
        public NativeInstallationJournal Initial => new(Request.InstallationId, Request.OperationId, Request.ApprovedPlanSha256, 0, false, false);
        public Fixture()
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(repository.FullName, "FinancialAssistant.Backend.sln")))
            { repository = repository.Parent ?? throw new DirectoryNotFoundException(); }
            Root = Path.Combine(repository.FullName, ".codex-runtime", "installer-journal", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Root);
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw new InvalidOperationException(); Sid = owner.Value;
            var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false); acl.SetOwner(owner);
            foreach (var sid in new[] { Sid, "S-1-5-18", "S-1-5-32-544" }.Distinct(StringComparer.Ordinal))
            {
                acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid), FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
            }
            new DirectoryInfo(Root).SetAccessControl(acl);
        }
        public WindowsNativeInstallationJournal Open() => new(Root, Sid, Request);
        public void Dispose()
        {
            // This fixture owns only its generated directory under the repository runtime root.
            if (Directory.Exists(Root)) { Directory.Delete(Root, recursive: true); }
        }
    }
}
