using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class NativeApplicationPayloadTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task AuthenticatesTheArchiveThenProvidesExactFileBytesAndDigests()
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data, data.Build());
        var bytes = HostZip("income");
        using var input = new MemoryStream(bytes, writable: false);
        using var archive = await NativeServicePayloadArchive.OpenAsync(input, Payload("income", bytes), plan, "income", data.Clock, default);
        var file = Assert.Single(archive.Files, value => value.RelativePath == "uk/Synthetic.resources.dll");
        using var output = new MemoryStream();
        await archive.CopyAsync(file.RelativePath, output, default);
        Assert.Equal(file.Bytes, output.Length);
        Assert.Equal(file.Sha256, Convert.ToHexString(SHA256.HashData(output.ToArray())));
        Assert.Throws<NotSupportedException>(() => ((IList<NativeApplicationFile>)archive.Files).Clear());
        await Assert.ThrowsAsync<InvalidOperationException>(() => archive.CopyAsync("UK/Synthetic.resources.dll", output, default));
    }

    [Theory]
    [InlineData("../foreign.dll")]
    [InlineData("sub/../foreign.dll")]
    [InlineData("sub\\foreign.dll")]
    [InlineData("C:/foreign.dll")]
    [InlineData("/foreign.dll")]
    [InlineData("sub//foreign.dll")]
    [InlineData("foreign.dll:alternate")]
    [InlineData("NUL.dll")]
    [InlineData("sub/COM1.dll")]
    [InlineData("sub/LPT9.dll")]
    [InlineData("sub /foreign.dll")]
    [InlineData("sub./foreign.dll")]
    [InlineData(".env")]
    [InlineData("FOREIG~1.DLL")]
    [InlineData("a/b/c/d/e/f/g/h/i.dll")]
    [InlineData("runtimes/another.exe")]
    [InlineData("Sub/")]
    public async Task RejectsWindowsAliasesTraversalAndAdditionalExecutables(string path)
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data, data.Build());
        var bytes = HostZip("income", extra: [(path, 0)]);
        await Reject(data, plan, bytes);
    }

    [Theory]
    [InlineData("missing-apphost")]
    [InlineData("missing-dll")]
    [InlineData("missing-deps")]
    [InlineData("missing-runtimeconfig")]
    [InlineData("case-apphost")]
    [InlineData("case-directory")]
    [InlineData("duplicate")]
    [InlineData("case-file")]
    [InlineData("file-as-directory")]
    [InlineData("link")]
    [InlineData("directory-bit")]
    [InlineData("reparse-bit")]
    [InlineData("unreadable")]
    [InlineData("too-many")]
    [InlineData("noncontiguous-directory")]
    [InlineData("end-comment")]
    [InlineData("understated-directory")]
    [InlineData("too-long")]
    public async Task RejectsIncompleteAmbiguousOrOversizedFileLayouts(string mutation)
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data, data.Build());
        (string, int)[] extra = mutation switch
        {
            "case-directory" => [("UK/other.dll", 0)],
            "duplicate" => [("uk/Synthetic.resources.dll", 0)],
            "case-file" => [("uk/synthetic.Resources.dll", 0)],
            "file-as-directory" => [("uk", 0)],
            "link" => [("foreign.dll", 0xA000 << 16)],
            "directory-bit" => [("foreign.dll", 0x10)],
            "reparse-bit" => [("foreign.dll", 0x400)],
            "too-many" => Enumerable.Range(0, NativeServicePayloadArchive.MaximumFiles).Select(i => ($"lib{i:D4}.dll", 0)).ToArray(),
            "too-long" => [(new string('x', 113) + ".dll", 0)],
            _ => []
        };
        var bytes = mutation == "unreadable" ? [1, 2, 3] : HostZip("income", mutation, extra);
        if (mutation == "end-comment")
        {
            bytes = [.. bytes, 65];
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(bytes.Length - 3), 1);
        }
        if (mutation is "noncontiguous-directory" or "understated-directory")
        {
            var info = bytes.AsSpan(bytes.Length - 22).ToArray();
            var size = BinaryPrimitives.ReadUInt32LittleEndian(info.AsSpan(12));
            if (mutation == "noncontiguous-directory") { BinaryPrimitives.WriteUInt32LittleEndian(info.AsSpan(12), size - 1); }
            else
            {
                BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(8), 4);
                BinaryPrimitives.WriteUInt16LittleEndian(info.AsSpan(10), 4);
            }
            info.CopyTo(bytes, bytes.Length - 22);
        }
        await Reject(data, plan, bytes);
    }

    [Theory]
    [InlineData("hash")]
    [InlineData("length")]
    [InlineData("service")]
    [InlineData("format")]
    [InlineData("writeable")]
    [InlineData("expired")]
    public async Task RejectsMisboundOrUntrustedSourceAndReleasesIt(string mutation)
    {
        var data = new SyntheticNativeBundle(signer); var plan = await Plan(data, data.Build()); var bytes = HostZip("income");
        var payload = Payload("income", bytes);
        payload = mutation switch
        {
            "hash" => payload with { Sha256 = new string('A', 64) },
            "length" => payload with { Bytes = payload.Bytes + 1 },
            "service" => payload with { ComponentId = "service-audit" },
            "format" => payload with { Format = "exe" },
            _ => payload
        };
        if (mutation == "expired") { data.Clock.Now = plan.Release.ValidUntilUtc; }
        using var input = new MemoryStream(bytes, writable: mutation == "writeable");
        await Assert.ThrowsAsync<InvalidOperationException>(() => NativeServicePayloadArchive.OpenAsync(input, payload, plan, "income", data.Clock, default));
        Assert.False(input.CanRead);
    }

    [Fact]
    public async Task HoldsAllFifteenVerifiedStagingFilesAndSupportsSerializedCopies()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bundleBytes = data.Build();
        var plan = await Plan(data, bundleBytes);
        using var bundle = await fixture.Stage(bundleBytes, plan, data.Clock);
        var verified = await fixture.Open(bundle, plan, data.Clock);
        try
        {
            Assert.Equal(15, verified.Files.Count);
            foreach (var service in NativeServiceCatalog.Services) { Assert.Equal(5, verified.Files[service.Id].Count); }
            var blob = fixture.Blob(Payload("income", data.Payloads["service-income"]));
            Assert.Throws<IOException>(() => File.OpenWrite(blob));
            var artifact = NativeServiceCatalog.Get("income").ExecutableName;
            using var first = new MemoryStream(); using var second = new MemoryStream();
            await Task.WhenAll(verified.CopyFileAsync("income", artifact, first), verified.CopyFileAsync("income", artifact, second));
            Assert.Equal(first.ToArray(), second.ToArray());
            data.Clock.Now = plan.Release.ValidUntilUtc;
            var before = first.Length;
            await Assert.ThrowsAsync<InvalidOperationException>(() => verified.CopyFileAsync("income", artifact, first));
            Assert.Equal(before, first.Length);
        }
        finally { await verified.DisposeAsync(); }
        await verified.DisposeAsync();
        using var destination = new MemoryStream();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => verified.CopyFileAsync("income", "nope", destination));
        using var reopened = new ProtectedDirectory(fixture.Staging, fixture.Sid, 64);
        Assert.NotEmpty(reopened.ListFiles());
    }

    [Theory]
    [InlineData("package-dotnet-runtime", "missing")]
    [InlineData("package-aspnet-runtime", "changed")]
    [InlineData("package-desktop-runtime", "wrong-size")]
    public async Task RejectsMissingOrMismatchedRuntimeObjectsWithoutLeakingTheLease(string component, string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        var file = RuntimeBlob(fixture, data.Payloads[component]);
        switch (mutation)
        {
            case "missing": File.Delete(file); break;
            case "changed":
                var changed = File.ReadAllBytes(file); changed[0] ^= 1; File.WriteAllBytes(file, changed); break;
            default: File.AppendAllText(file, "extra"); break;
        }
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Open(bundle, plan, data.Clock));
        Assert.Null(error.InnerException);
        Assert.DoesNotContain(fixture.Staging, error.ToString());
        using var available = new ProtectedDirectory(fixture.Staging, fixture.Sid, 64);
        Assert.NotEmpty(available.ListFiles());
    }

    [Fact]
    public async Task CopiesOnlyTheThreePlanBoundRuntimePackagesFromPinnedFiles()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        using var empty = new MemoryStream();
        await using (var verified = await fixture.Open(bundle, plan, data.Clock))
        {
            var roster = new[]
            {
                (NativeDotnetPackage.Runtime, "package-dotnet-runtime"),
                (NativeDotnetPackage.AspNetCore, "package-aspnet-runtime"),
                (NativeDotnetPackage.WindowsDesktop, "package-desktop-runtime")
            };
            await Task.WhenAll(roster.Select(async pair =>
            {
                var (package, name) = pair;
                var expected = data.Payloads[name];
                var file = RuntimeBlob(fixture, expected);
                Assert.Throws<IOException>(() => File.OpenWrite(file));
                Assert.Throws<IOException>(() => File.Delete(file));
                using var output = new MemoryStream();
                var copied = await verified.CopyRuntimePackageAsync(package, plan, output);
                Assert.Equal(name, copied.ComponentId);
                Assert.Equal("exe", copied.Format);
                Assert.Equal(expected, output.ToArray());
                Assert.Equal(Convert.ToHexString(SHA256.HashData(expected)), copied.Sha256);
            }));
            var wrong = NativeApprovedInstallationPlan.Create(plan.Release, plan.Request.InstallationId, Guid.NewGuid(),
                plan.SettingsSha256, data.Clock);
            await Assert.ThrowsAsync<InvalidOperationException>(() => verified.CopyRuntimePackageAsync(NativeDotnetPackage.Runtime, wrong, empty));
            await Assert.ThrowsAsync<InvalidOperationException>(() => verified.CopyRuntimePackageAsync((NativeDotnetPackage)99, plan, empty));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                verified.CopyRuntimePackageAsync(NativeDotnetPackage.Runtime, plan, empty, new CancellationToken(true)));
            data.Clock.Now = plan.Release.ValidUntilUtc;
            await Assert.ThrowsAsync<InvalidOperationException>(() => verified.CopyRuntimePackageAsync(NativeDotnetPackage.Runtime, plan, empty));
            Assert.Empty(empty.ToArray());
        }
        using var writer = File.OpenWrite(RuntimeBlob(fixture, data.Payloads["package-dotnet-runtime"]));
    }

    [Theory]
    [InlineData("foreign-marker")]
    [InlineData("missing-marker")]
    [InlineData("altered-last")]
    [InlineData("missing-last")]
    [InlineData("invalid-last-layout")]
    [InlineData("cancelled")]
    public async Task DoesNotReturnAPartialRosterAndReleasesLeases(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture(); var last = NativeServiceCatalog.Services[^1].Id;
        var data = PreparedBundle(); var key = "service-" + last;
        if (mutation == "invalid-last-layout") { data.Payloads[key] = HostZip(last, "missing-deps"); }
        var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        var file = fixture.Blob(Payload(last, data.Payloads[key]));
        if (mutation == "missing-last") { File.Delete(file); }
        if (mutation == "altered-last") { var changed = File.ReadAllBytes(file); changed[0] ^= 1; File.WriteAllBytes(file, changed); }
        var marker = Path.Combine(fixture.Staging, WindowsNativeBundleStager.MarkerName);
        if (mutation == "missing-marker") { File.Delete(marker); }
        if (mutation == "foreign-marker")
        { plan = NativeApprovedInstallationPlan.Create(plan.Release, plan.Request.InstallationId, Guid.NewGuid(), plan.SettingsSha256, data.Clock); }
        if (mutation == "cancelled")
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Open(bundle, plan, data.Clock, new CancellationToken(true)));
        }
        else
        {
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Open(bundle, plan, data.Clock));
            Assert.Null(error.InnerException); Assert.DoesNotContain(fixture.Staging, error.ToString());
        }
        using var target = new ProtectedDirectory(fixture.Staging, fixture.Sid, 64);
        Assert.NotEmpty(target.ListFiles());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task QualifiedOperationsRequireAllThreeSignedVersionsAndBoundPlan(bool missingOnlyLast)
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var incomplete = new Fixture();
        var old = PreparedBundle();
        if (missingOnlyLast)
        {
            old.RuntimeVersions["package-dotnet-runtime"] = "10.0.15";
            old.RuntimeVersions["package-aspnet-runtime"] = "10.0.15";
        }
        var oldBytes = old.Build();
        var oldPlan = await Plan(old, oldBytes);
        using var oldBundle = await incomplete.Stage(oldBytes, oldPlan, old.Clock);
        await using var unversioned = await incomplete.Open(oldBundle, oldPlan, old.Clock);
        Assert.Throws<InvalidOperationException>(() =>
            new WindowsNativeDotnetPackageOperations(oldPlan, unversioned, _ => throw new NotSupportedException(), old.Clock));

        using var complete = new Fixture();
        var data = PreparedBundle();
        foreach (var package in Enum.GetValues<NativeDotnetPackage>()) { data.RuntimeVersions[NativeDotnetRequirements.Component(package)] = "10.0.15"; }
        var bytes = data.Build();
        var plan = await Plan(data, bytes);
        using var bundle = await complete.Stage(bytes, plan, data.Clock);
        await using var verified = await complete.Open(bundle, plan, data.Clock);
        var operations = new WindowsNativeDotnetPackageOperations(plan, verified, _ => throw new NotSupportedException(), data.Clock);
        var wrong = NativeApprovedInstallationPlan.Create(plan.Release, plan.Request.InstallationId, Guid.NewGuid(), plan.SettingsSha256, data.Clock);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            operations.InstallOfflineAsync(wrong, NativeDotnetPackage.Runtime).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await operations.InspectAsync(wrong, NativeDotnetPackage.Runtime, default));
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await operations.InspectAsync(plan, (NativeDotnetPackage)99, default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            await operations.InspectAsync(plan, NativeDotnetPackage.Runtime, new CancellationToken(true)));
        Assert.Empty(Directory.EnumerateFileSystemEntries(complete.Releases));
    }

    [Fact]
    public async Task PublishesOnlyTheBoundPostgresServerTreeAndInspectsWithoutMutation()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture();
        var data = PreparedBundle();
        var postgres = NativePostgresPayloadArchiveTests.BuildServerZip();
        data.Payloads["package-postgresql"] = postgres;
        var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var wrong = NativeApprovedInstallationPlan.Create(plan.Release, plan.Request.InstallationId, Guid.NewGuid(),
            plan.SettingsSha256, data.Clock);
        await Assert.ThrowsAsync<InvalidOperationException>(() => payloads.DescribePostgresFilesAsync(wrong, default));
        Assert.Null(await Access(publish: false));
        Assert.Empty(Directory.EnumerateFileSystemEntries(fixture.Releases));
        var root = Path.Combine(fixture.Releases, plan.Request.OperationId.ToString("N"));
        var executable = Path.Combine(root, "bin", "postgres.exe");
        using (var prepared = (await Access(publish: true))!)
        {
            Assert.Equal("synthetic:bin/postgres.exe", await File.ReadAllTextAsync(executable));
            Assert.False(Directory.Exists(Path.Combine(root, "pgAdmin 4")));
            Assert.False(Directory.Exists(Path.Combine(root, "StackBuilder")));
            Assert.Throws<IOException>(() => File.OpenWrite(executable));
            Assert.Throws<IOException>(() => File.OpenWrite(fixture.Blob(NativePostgresPayloadArchiveTests.Manifest(postgres))));
            Assert.Throws<InvalidOperationException>(() => prepared.GetPostgresToolPath(plan, NativePostgresTool.Server, data.Clock, default));
            Assert.Throws<InvalidOperationException>(() => prepared.CheckRegistrationBinding(plan, data.Clock, default));
        }
        var written = File.GetLastWriteTimeUtc(executable);
        using (var verified = await Access(publish: false))
        {
            Assert.NotNull(verified);
            Assert.Equal(written, File.GetLastWriteTimeUtc(executable));
            Assert.Throws<IOException>(() => File.Delete(executable));
        }
        await File.WriteAllTextAsync(executable, "foreign bytes");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Access(publish: true));
        Assert.Equal("foreign bytes", await File.ReadAllTextAsync(executable));

        Task<NativeApplicationPublication?> Access(bool publish) => WindowsNativeApplicationPublisher.AccessPostgresFixtureAsync(
            payloads, plan, fixture.Releases, _ => ValueTask.CompletedTask, publish, data.Clock);
    }

    [Fact]
    public async Task RechecksStagedPostgresBytesBeforeOpeningADestinationLease()
    {
        if (!OperatingSystem.IsWindows()) { await PlatformGuard(); return; }
        using var fixture = new Fixture();
        var data = PreparedBundle();
        var postgres = NativePostgresPayloadArchiveTests.BuildServerZip();
        data.Payloads["package-postgresql"] = postgres;
        var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var changed = postgres.ToArray(); changed[0] ^= 1;
        await File.WriteAllBytesAsync(fixture.Blob(NativePostgresPayloadArchiveTests.Manifest(postgres)), changed);
        await Assert.ThrowsAsync<InvalidOperationException>(() => WindowsNativeApplicationPublisher.AccessPostgresFixtureAsync(
            payloads, plan, fixture.Releases, _ => ValueTask.CompletedTask, publish: true, data.Clock));
        Assert.Empty(Directory.EnumerateFileSystemEntries(fixture.Releases));
    }

    [Fact]
    public async Task PublishesAndPinsOnlyTheThreeOperationBoundRuntimeInstallers()
    {
        if (!OperatingSystem.IsWindows())
        {
            await Assert.ThrowsAsync<PlatformNotSupportedException>(() =>
                WindowsNativeApplicationPublisher.PublishRuntimePackagesAsync(null!, null!, null!));
            return;
        }
        using var fixture = new Fixture();
        var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var directory = Path.Combine(fixture.Releases, plan.Request.OperationId.ToString("N"));
        var path = Path.Combine(directory, "dotnet-runtime.exe");
        using (var publication = await Publish())
        {
            Assert.Equal(new[] { ".owner", "aspnetcore-runtime.exe", "dotnet-runtime.exe", "windowsdesktop-runtime.exe" },
                Directory.EnumerateFiles(directory).Select(Path.GetFileName).OrderBy(x => x, StringComparer.Ordinal));
            Assert.Equal(data.Payloads["package-dotnet-runtime"], await File.ReadAllBytesAsync(path));
            Assert.Equal(data.Payloads["package-aspnet-runtime"], await File.ReadAllBytesAsync(Path.Combine(directory, "aspnetcore-runtime.exe")));
            Assert.Equal(data.Payloads["package-desktop-runtime"], await File.ReadAllBytesAsync(Path.Combine(directory, "windowsdesktop-runtime.exe")));
            Assert.Throws<IOException>(() => File.OpenWrite(path));
            Assert.Throws<IOException>(() => File.Delete(path));
            Assert.Throws<InvalidOperationException>(() => publication.GetRuntimeInstallerPath(plan, NativeDotnetPackage.Runtime, data.Clock, default));
            Assert.Throws<InvalidOperationException>(() => publication.CheckRegistrationBinding(plan, data.Clock, default));
            await Assert.ThrowsAsync<InvalidOperationException>(() => WindowsNativeDotnetPackageLauncher.RunAsync(
                plan, NativeDotnetPackage.Runtime, publication, _ => throw new NotSupportedException(), data.Clock).AsTask());
            await Assert.ThrowsAsync<InvalidOperationException>(Publish);
        }
        var lastWrite = File.GetLastWriteTimeUtc(path);
        using var reused = await Publish();
        Assert.Equal(lastWrite, File.GetLastWriteTimeUtc(path));
        Task<NativeApplicationPublication> Publish() => WindowsNativeApplicationPublisher.PublishRuntimeFixtureAsync(
            payloads, plan, fixture.Releases, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Fact]
    public async Task RuntimePublicationResumesAfterAnUnpublishedCopy()
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        using var cancel = new CancellationTokenSource();
        var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var target = Path.Combine(fixture.Releases, plan.Request.OperationId.ToString("N"));
        var gates = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WindowsNativeApplicationPublisher.PublishRuntimeFixtureAsync(
            payloads, plan, fixture.Releases, _ =>
            {
                if (++gates == 3) { cancel.Cancel(); }
                return ValueTask.CompletedTask;
            }, data.Clock, cancel.Token));
        Assert.False(Directory.Exists(target));
        Assert.Single(Directory.GetFiles(fixture.Pending(plan), "*.tmp"));
        using var resumed = await WindowsNativeApplicationPublisher.PublishRuntimeFixtureAsync(
            payloads, plan, fixture.Releases, _ => ValueTask.CompletedTask, data.Clock);
        Assert.False(Directory.Exists(fixture.Pending(plan)));
        Assert.Equal(4, Directory.GetFiles(target).Length);
    }

    [Theory]
    [InlineData("tampered-package")]
    [InlineData("foreign-marker")]
    [InlineData("unexpected-executable")]
    public async Task RuntimePublicationNeverOverwritesConflictingFiles(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { return; }
        using var fixture = new Fixture();
        var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock);
        await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        (await Publish()).Dispose();
        var path = Path.Combine(fixture.Releases, plan.Request.OperationId.ToString("N"), mutation switch
        {
            "tampered-package" => "dotnet-runtime.exe",
            "foreign-marker" => ".owner",
            _ => "other.exe"
        });
        var altered = "synthetic conflict"u8.ToArray();
        await File.WriteAllBytesAsync(path, altered);
        await Assert.ThrowsAsync<InvalidOperationException>(Publish);
        Assert.Equal(altered, await File.ReadAllBytesAsync(path));
        Task<NativeApplicationPublication> Publish() => WindowsNativeApplicationPublisher.PublishRuntimeFixtureAsync(
            payloads, plan, fixture.Releases, _ => ValueTask.CompletedTask, data.Clock);
    }

    [Fact]
    public async Task PublishesCompleteVersionAndPinsEveryFileUntilReleased()
    {
        if (!OperatingSystem.IsWindows()) { await PublicationPlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var target = fixture.Published(plan);
        var important = Path.Combine(target, "services", "income", NativeServiceCatalog.Get("income").ExecutableName);
        using (var result = await fixture.Publish(payloads, plan, data.Clock))
        {
            Assert.Equal(76, Directory.GetFiles(target, "*", SearchOption.AllDirectories).Length);
            Assert.False(Directory.Exists(fixture.Pending(plan)));
            Assert.Throws<IOException>(() => File.OpenWrite(important));
            Assert.Throws<IOException>(() => File.Delete(important));
            await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Publish(payloads, plan, data.Clock));
            Assert.Throws<InvalidOperationException>(() => result.CheckRegistrationBinding(plan, data.Clock, default));
        }
        var written = File.GetLastWriteTimeUtc(important);
        using var resumed = await fixture.Publish(payloads, plan, data.Clock);
        Assert.Equal(written, File.GetLastWriteTimeUtc(important));
        Assert.Equal("synthetic-host-file", File.ReadAllText(important));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task InterruptedPublicationResumesBeforeOrAfterAtomicRename(bool afterRename)
    {
        if (!OperatingSystem.IsWindows()) { await PublicationPlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        using var cancellation = new CancellationTokenSource(); var calls = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Publish(payloads, plan, data.Clock, _ =>
        {
            if (++calls == (afterRename ? 4 : 3)) { cancellation.Cancel(); }
            return ValueTask.CompletedTask;
        }, cancellation.Token));
        Assert.Equal(afterRename, Directory.Exists(fixture.Published(plan)));
        Assert.Equal(!afterRename, Directory.Exists(fixture.Pending(plan)));
        if (!afterRename)
        {
            var relative = Path.Combine("services", "income", NativeServiceCatalog.Get("income").ExecutableName);
            var pendingFile = Path.Combine(fixture.Pending(plan), relative);
            File.Delete(pendingFile);
            var name = ".fa-" + Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(relative)))[..24] + ".tmp";
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(pendingFile)!, name), "interrupted");
        }
        using var resumed = await fixture.Publish(payloads, plan, data.Clock);
        Assert.Equal(76, Directory.GetFiles(fixture.Published(plan), "*", SearchOption.AllDirectories).Length);
        Assert.False(Directory.Exists(fixture.Pending(plan)));
    }

    [Theory]
    [InlineData("foreign-published")]
    [InlineData("foreign-pending")]
    [InlineData("malformed-marker")]
    [InlineData("changed-file")]
    [InlineData("extra-file")]
    [InlineData("missing-file")]
    public async Task NeverOverwritesOrAdoptsForeignOrDriftedTrees(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PublicationPlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var directory = mutation == "foreign-pending" ? fixture.Pending(plan) : fixture.Published(plan);
        var file = Path.Combine(directory, "services", "income", NativeServiceCatalog.Get("income").ExecutableName);
        if (mutation.StartsWith("foreign-", StringComparison.Ordinal)) { Directory.CreateDirectory(directory); }
        else
        {
            (await fixture.Publish(payloads, plan, data.Clock)).Dispose();
            if (mutation == "malformed-marker") { File.WriteAllText(Path.Combine(directory, ".owner"), "foreign"); }
            if (mutation == "changed-file") { File.WriteAllText(file, "unowned"); }
            if (mutation == "extra-file") { File.WriteAllText(Path.Combine(directory, "foreign.txt"), "unowned"); }
            if (mutation == "missing-file") { File.Delete(file); }
        }
        var before = Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(path => path).ToDictionary(path => path, File.ReadAllBytes);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Publish(payloads, plan, data.Clock));
        Assert.Null(error.InnerException); Assert.DoesNotContain(fixture.Releases, error.ToString());
        Assert.Equal(before.Keys, Directory.GetFiles(directory, "*", SearchOption.AllDirectories).OrderBy(path => path));
        foreach (var pair in before) { Assert.Equal(pair.Value, File.ReadAllBytes(pair.Key)); }
    }

    [Theory]
    [InlineData("different-plan")]
    [InlineData("unauthorized")]
    [InlineData("unsafe-acl")]
    [InlineData("expired")]
    public async Task RejectsUnsafeTargetsBeforeWritingAnOperation(string mutation)
    {
        if (!OperatingSystem.IsWindows()) { await PublicationPlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        if (mutation == "different-plan")
        { plan = NativeApprovedInstallationPlan.Create(plan.Release, plan.Request.InstallationId, Guid.NewGuid(), plan.SettingsSha256, data.Clock); }
        if (mutation == "unsafe-acl")
        {
            var info = new DirectoryInfo(fixture.Releases);
            var acl = info.GetAccessControl();
            acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-5-11"), FileSystemRights.Modify, AccessControlType.Allow));
            info.SetAccessControl(acl);
        }
        if (mutation == "expired") { data.Clock.Now = plan.Release.ValidUntilUtc; }
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Publish(payloads, plan, data.Clock,
            _ => mutation == "unauthorized" ? ValueTask.FromException(new InvalidOperationException("denied")) : ValueTask.CompletedTask));
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Releases));
    }

    private static Task PublicationPlatformGuard() => Assert.ThrowsAsync<PlatformNotSupportedException>(() =>
        WindowsNativeApplicationPublisher.PublishCoreAsync(null!, null!, "", null!));

    [Fact]
    public async Task ObservationDoesNotCreateLeaseAndPinsOnlyTheConfirmedVersion()
    {
        if (!OperatingSystem.IsWindows()) { await PublicationPlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        Assert.Null(await fixture.Inspect(payloads, plan, data.Clock));
        Assert.Empty(Directory.GetFileSystemEntries(fixture.Releases));
        (await fixture.Publish(payloads, plan, data.Clock)).Dispose();
        var file = Path.Combine(fixture.Published(plan), "services", "income", NativeServiceCatalog.Get("income").ExecutableName);
        var written = File.GetLastWriteTimeUtc(file);
        using (var read = await fixture.Inspect(payloads, plan, data.Clock))
        {
            Assert.NotNull(read);
            Assert.Throws<IOException>(() => File.OpenWrite(file));
            Assert.Equal(written, File.GetLastWriteTimeUtc(file));
        }
        File.Delete(file);
        await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Inspect(payloads, plan, data.Clock));
        Assert.False(File.Exists(file));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ObservationNeverPublishesOrAdoptsPendingFiles(bool damageMarker)
    {
        if (!OperatingSystem.IsWindows()) { await PublicationPlatformGuard(); return; }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        using var cancellation = new CancellationTokenSource(); var calls = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Publish(payloads, plan, data.Clock, _ =>
        {
            if (++calls == 3) { cancellation.Cancel(); }
            return ValueTask.CompletedTask;
        }, cancellation.Token));
        var marker = Path.Combine(fixture.Pending(plan), ".owner");
        if (damageMarker) { File.WriteAllText(marker, "synthetic-foreign-marker"); }
        if (damageMarker) { await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.Inspect(payloads, plan, data.Clock)); }
        else { Assert.Null(await fixture.Inspect(payloads, plan, data.Clock)); }
        Assert.True(File.Exists(marker)); Assert.False(Directory.Exists(fixture.Published(plan)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RealInstallerTargetRejectsWrongRequestOrWindowsIdentityBeforeCallingGate(bool wrongRequest)
    {
        if (!OperatingSystem.IsWindows())
        {
            var unavailable = new WindowsNativeInstallationTarget(null!, null!, "", "", "", "", null!, null!);
            await Assert.ThrowsAsync<PlatformNotSupportedException>(() => unavailable.AcquireAsync(null!, default).AsTask());
            return;
        }
        using var fixture = new Fixture(); var data = PreparedBundle(); var bytes = data.Build(); var plan = await Plan(data, bytes);
        using var bundle = await fixture.Stage(bytes, plan, data.Clock); await using var payloads = await fixture.Open(bundle, plan, data.Clock);
        var calls = 0;
        var target = new WindowsNativeInstallationTarget(plan, payloads, fixture.Releases, fixture.Releases, fixture.Releases, "S-1-5-7",
            (_, _) => { calls++; return ValueTask.CompletedTask; }, null!, data.Clock);
        var request = wrongRequest ? plan.Request with { OperationId = Guid.NewGuid() } : plan.Request;
        await Assert.ThrowsAsync<InvalidOperationException>(() => target.AcquireAsync(request, default).AsTask());
        Assert.Equal(0, calls); Assert.Empty(Directory.GetFileSystemEntries(fixture.Releases));
    }

    private SyntheticNativeBundle PreparedBundle()
    {
        var result = new SyntheticNativeBundle(signer);
        foreach (var service in NativeServiceCatalog.Services) { result.Payloads["service-" + service.Id] = HostZip(service.Id); }
        return result;
    }

    private static async Task Reject(SyntheticNativeBundle data, NativeApprovedInstallationPlan plan, byte[] bytes)
    {
        using var source = new MemoryStream(bytes, writable: false);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            NativeServicePayloadArchive.OpenAsync(source, Payload("income", bytes), plan, "income", data.Clock, default));
        Assert.Null(error.InnerException);
        Assert.False(source.CanRead);
    }

    private static NativeBundlePayload Payload(string serviceId, byte[] bytes) => new()
    { ComponentId = "service-" + serviceId, Format = "zip", Bytes = bytes.Length, Sha256 = Convert.ToHexString(SHA256.HashData(bytes)) };
    private static string RuntimeBlob(Fixture fixture, byte[] bytes) =>
        Path.Combine(fixture.Staging, Convert.ToHexString(SHA256.HashData(bytes)) + ".object");
    private static async Task<NativeApprovedInstallationPlan> Plan(SyntheticNativeBundle data, byte[] bytes) =>
        NativeApprovedInstallationPlan.Create(await data.Release(bytes), Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), data.Clock);
    private static Task PlatformGuard() => Assert.ThrowsAsync<PlatformNotSupportedException>(() =>
        WindowsNativeApplicationPayloads.OpenAsync(null!, null!, "", ""));

    private static byte[] HostZip(string id, string? mutation = null, (string Path, int Attributes)[]? extra = null)
    {
        using var output = new MemoryStream();
        var executable = NativeServiceCatalog.Get(id).ExecutableName;
        var assembly = executable[..^4];
        using (var zip = new ZipArchive(output, ZipArchiveMode.Create, leaveOpen: true))
        {
            if (mutation != "missing-apphost") { Add(mutation == "case-apphost" ? executable.ToUpperInvariant() : executable); }
            if (mutation != "missing-dll") { Add(assembly + ".dll"); }
            if (mutation != "missing-deps") { Add(assembly + ".deps.json"); }
            if (mutation != "missing-runtimeconfig") { Add(assembly + ".runtimeconfig.json"); }
            Add("uk/Synthetic.resources.dll");
            foreach (var (path, attributes) in extra ?? []) { Add(path, attributes); }
            void Add(string path, int attributes = 0)
            {
                var entry = zip.CreateEntry(path);
                entry.ExternalAttributes = attributes;
                using var stream = entry.Open(); stream.Write("synthetic-host-file"u8);
            }
        }
        return output.ToArray();
    }

    private sealed class Fixture : IDisposable
    {
        private readonly string root;
        private string Cache => Path.Combine(root, "cache");
        public string Staging => Path.Combine(root, "staging");
        public string Releases => Path.Combine(root, "releases");
        public string Sid { get; }
        public Fixture()
        {
            if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
            var repository = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(repository.FullName, "FinancialAssistant.Backend.sln")))
            { repository = repository.Parent ?? throw new DirectoryNotFoundException(); }
            root = Path.Combine(repository.FullName, ".codex-runtime", "application-payloads", Guid.NewGuid().ToString("N"));
            using var identity = WindowsIdentity.GetCurrent(); var owner = identity.User ?? throw new InvalidOperationException();
            Sid = owner.Value;
            foreach (var path in new[] { Cache, Staging, Releases })
            {
                Directory.CreateDirectory(path);
                var acl = new DirectorySecurity(); acl.SetAccessRuleProtection(true, false); acl.SetOwner(owner);
                acl.AddAccessRule(new FileSystemAccessRule(owner, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                new DirectoryInfo(path).SetAccessControl(acl);
            }
        }
        public string Blob(NativeBundlePayload payload) => Path.Combine(Staging, payload.Sha256 + ".object");
        public async Task<WindowsNativeVerifiedBundle> Stage(byte[] bytes, NativeApprovedInstallationPlan plan, TimeProvider clock)
        {
            await File.WriteAllBytesAsync(Path.Combine(Cache, plan.Release.BundleSha256 + ".object"), bytes);
            var bundle = await WindowsNativeVerifiedBundle.OpenAsync(plan.Release, Cache, Sid, clock);
            try { await WindowsNativeBundleStager.StageAsync(bundle, plan, Staging, Sid, clock); return bundle; }
            catch { bundle.Dispose(); throw; }
        }
        public Task<WindowsNativeApplicationPayloads> Open(WindowsNativeVerifiedBundle bundle, NativeApprovedInstallationPlan plan,
            TimeProvider clock, CancellationToken token = default) =>
            WindowsNativeApplicationPayloads.OpenAsync(bundle, plan, Staging, Sid, clock, token);
        public string Published(NativeApprovedInstallationPlan plan) => Path.Combine(Releases, plan.Release.ReleaseId);
        public string Pending(NativeApprovedInstallationPlan plan) => Path.Combine(Releases, ".pending-" + plan.Request.OperationId.ToString("N"));
        public Task<NativeApplicationPublication> Publish(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan,
            TimeProvider clock, Func<CancellationToken, ValueTask>? authorization = null, CancellationToken token = default) =>
            WindowsNativeApplicationPublisher.PublishCoreAsync(payloads, plan, Releases, authorization ?? (_ => ValueTask.CompletedTask), clock, token);
        public Task<NativeApplicationPublication?> Inspect(WindowsNativeApplicationPayloads payloads, NativeApprovedInstallationPlan plan, TimeProvider clock) =>
            WindowsNativeApplicationPublisher.InspectCoreAsync(payloads, plan, Releases, _ => ValueTask.CompletedTask, clock);
        public void Dispose() { Directory.Delete(root, recursive: true); }
    }
}
