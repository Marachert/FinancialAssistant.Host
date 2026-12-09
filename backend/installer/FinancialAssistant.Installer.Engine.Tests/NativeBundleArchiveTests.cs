using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using FinancialAssistant.Shared.NativeFiles;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class NativeBundleArchiveTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    [Fact]
    public async Task ReadsTheQualifiedRuntimeVersionFromTheHashBoundBundle()
    {
        var data = new SyntheticNativeBundle(signer);
        data.RuntimeVersions["package-dotnet-runtime"] = "10.0.15";
        var bytes = data.Build();
        using var source = new MemoryStream(bytes, writable: false);
        var result = await NativeBundleArchive.InspectAsync(source, await data.Release(bytes), data.Clock);
        Assert.Equal("10.0.15", Assert.Single(result.Payloads, x => x.ComponentId == "package-dotnet-runtime").RuntimeVersion);
        Assert.Null(Assert.Single(result.Payloads, x => x.ComponentId == "package-aspnet-runtime").RuntimeVersion);
    }

    [Theory]
    [InlineData("package-dotnet-runtime", "8.0.20")]
    [InlineData("package-aspnet-runtime", "10.1.1")]
    [InlineData("package-desktop-runtime", "10.0.001")]
    [InlineData("package-desktop-runtime", "10.0.5-preview")]
    [InlineData("package-dotnet-runtime", "10.0.10.0")]
    [InlineData("package-rabbitmq", "10.0.15")]
    public async Task RejectsWrongPlatformAliasesAndNonRuntimeRoles(string component, string version)
    {
        var data = new SyntheticNativeBundle(signer);
        data.RuntimeVersions[component] = version;
        var bytes = data.Build();
        var qualified = await data.Release(bytes);
        using var source = new MemoryStream(bytes, writable: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => NativeBundleArchive.InspectAsync(source, qualified, data.Clock));
    }

    [Fact]
    public async Task CompleteBundleChecksEveryPayloadButCannotAuthorizeInstallation()
    {
        var data = new SyntheticNativeBundle(signer); var bytes = data.Build(); var release = await data.Release(bytes);
        using var input = new MemoryStream(bytes, writable: false);
        var result = await NativeBundleArchive.InspectAsync(input, release, data.Clock);
        Assert.Equal(30, result.Payloads.Count); Assert.True(result.ContainerVerified); Assert.True(result.PayloadHashesVerified);
        Assert.False(result.SourcePinned); Assert.False(result.NestedPayloadContentsVerified); Assert.False(result.ExecutionAuthorized); Assert.False(result.Installed);
        Assert.Throws<NotSupportedException>(() => ((IList<NativeBundlePayload>)result.Payloads).Clear());
        Assert.True(input.CanRead);
    }

    [Theory]
    [InlineData("schema")]
    [InlineData("qualification")]
    [InlineData("release")]
    [InlineData("version")]
    [InlineData("runtime")]
    [InlineData("unknown")]
    [InlineData("unknown-payload")]
    [InlineData("duplicate-payload-json")]
    [InlineData("missing")]
    [InlineData("duplicate-json")]
    [InlineData("missing-component")]
    [InlineData("duplicate-component")]
    [InlineData("null-payload")]
    [InlineData("foreign-component")]
    [InlineData("format")]
    [InlineData("digest")]
    [InlineData("lower-digest")]
    [InlineData("zero-size")]
    [InlineData("large-size")]
    [InlineData("wrong-size")]
    [InlineData("changed-payload")]
    [InlineData("missing-entry")]
    [InlineData("extra-entry")]
    [InlineData("duplicate-entry")]
    [InlineData("case-entry")]
    [InlineData("traversal")]
    [InlineData("backslash")]
    [InlineData("ads")]
    [InlineData("directory")]
    [InlineData("directory-attribute")]
    [InlineData("reparse-attribute")]
    [InlineData("symlink")]
    [InlineData("device")]
    [InlineData("manifest-large")]
    public async Task TrustedWholeContainerSignatureDoesNotExcuseUnsafeOrIncompleteContents(string mutation)
    {
        var data = new SyntheticNativeBundle(signer); var bytes = data.Build(mutation); var release = await data.Release(bytes);
        using var input = new MemoryStream(bytes, writable: false);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => NativeBundleArchive.InspectAsync(input, release, data.Clock));
        Assert.Null(error.InnerException); Assert.DoesNotContain("payloads/", error.ToString());
    }

    [Theory]
    [InlineData("hash")]
    [InlineData("length")]
    [InlineData("writable")]
    [InlineData("expired")]
    public async Task ContainerIntegrityAndCurrentApprovalAreRequired(string mutation)
    {
        var data = new SyntheticNativeBundle(signer); var bytes = data.Build(); var release = await data.Release(bytes);
        if (mutation == "hash") { bytes[10] ^= 1; }
        if (mutation == "length") { bytes = bytes[..^1]; }
        if (mutation == "expired") { data.Clock.Now = release.ValidUntilUtc; }
        using var input = new MemoryStream(bytes, writable: mutation == "writable");
        await Assert.ThrowsAsync<InvalidOperationException>(() => NativeBundleArchive.InspectAsync(input, release, data.Clock));
    }

    [Fact]
    public async Task MalformedZipCancellationAndExpiryDuringInspectionFailClosed()
    {
        var data = new SyntheticNativeBundle(signer); byte[] malformed = [1, 2, 3];
        var release = await data.Release(malformed);
        using var bad = new MemoryStream(malformed, writable: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() => NativeBundleArchive.InspectAsync(bad, release, data.Clock));
        var bytes = data.Build(); release = await data.Release(bytes);
        using var input = new MemoryStream(bytes, writable: false);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NativeBundleArchive.InspectAsync(input, release, data.Clock, new CancellationToken(true)));
        var clock = new SyntheticNativeBundle.CallbackClock(data.Clock.Now, read => { if (read == 3) { data.Clock.Now = release.ValidUntilUtc; } }, () => data.Clock.Now);
        await Assert.ThrowsAsync<InvalidOperationException>(() => NativeBundleArchive.InspectAsync(input, release, clock));
    }

    [Theory]
    [InlineData("short")]
    [InlineData("long")]
    [InlineData("hash")]
    public async Task BoundedStreamVerifierRejectsActualLengthOrDigestMismatch(string mutation)
    {
        byte[] bytes = [1, 2, 3]; var hash = SHA256.HashData(bytes);
        using var input = new MemoryStream(mutation == "hash" ? [4, 5, 6] : bytes);
        await Assert.ThrowsAsync<IOException>(() => NativeStreamIntegrity.VerifyAsync(input, mutation == "short" ? 4 : mutation == "long" ? 2 : 3, hash));
    }

    [Fact]
    public async Task BoundedStreamVerifierCopiesOnlyVerifiedSizeAndHonorsCancellation()
    {
        byte[] bytes = [1, 2, 3]; using var input = new MemoryStream(bytes); using var output = new MemoryStream();
        await NativeStreamIntegrity.VerifyAsync(input, bytes.Length, SHA256.HashData(bytes), output);
        Assert.Equal(bytes, output.ToArray()); input.Position = 0;
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => NativeStreamIntegrity.VerifyAsync(input, bytes.Length, SHA256.HashData(bytes), token: new CancellationToken(true)));
        await Assert.ThrowsAsync<ArgumentException>(() => NativeStreamIntegrity.VerifyAsync(input, 0, SHA256.HashData(bytes)));
        await Assert.ThrowsAsync<ArgumentException>(() => NativeStreamIntegrity.VerifyAsync(input, NativeStreamIntegrity.MaximumBytes + 1, SHA256.HashData(bytes)));
        await Assert.ThrowsAsync<ArgumentException>(() => NativeStreamIntegrity.VerifyAsync(input, 3, new byte[31]));
    }
}

internal sealed class SyntheticNativeBundle(NativeReleaseSigningFixture signer)
{
    public ClockValue Clock { get; } = new();
    public Guid QualificationId { get; } = Guid.NewGuid();
    public Dictionary<string, byte[]> Payloads { get; } = NativeQualifiedReleaseVerifier.RequiredComponents.ToDictionary(id => id, id => Encoding.ASCII.GetBytes("synthetic-" + id), StringComparer.Ordinal);
    public Dictionary<string, string> RuntimeVersions { get; } = new(StringComparer.Ordinal);
    public static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    public byte[] Build(string? mutation = null)
    {
        var items = Payloads.Select(pair => new NativeBundlePayload
        {
            ComponentId = pair.Key,
            Format = NativeBundleArchive.ExpectedFormat(pair.Key),
            Bytes = pair.Value.Length,
            Sha256 = Convert.ToHexString(SHA256.HashData(pair.Value)),
            RuntimeVersion = RuntimeVersions.GetValueOrDefault(pair.Key)
        }).ToArray();
        var node = JsonSerializer.SerializeToNode(new NativeBundleDocument
        {
            SchemaVersion = 1,
            QualificationId = QualificationId,
            ReleaseId = "poc-test",
            ApplicationVersion = "1.0.0",
            RuntimeTarget = "net10.0",
            Payloads = items
        }, Json)!.AsObject();
        var payloads = node["payloads"]!.AsArray(); var first = payloads[0]!.AsObject();
        switch (mutation)
        {
            case "schema": node["schemaVersion"] = 2; break;
            case "qualification": node["qualificationId"] = Guid.NewGuid(); break;
            case "release": node["releaseId"] = "foreign"; break;
            case "version": node["applicationVersion"] = "9.0"; break;
            case "runtime": node["runtimeTarget"] = "net8.0"; break;
            case "unknown": node["command"] = "untrusted"; break;
            case "unknown-payload": first["path"] = "untrusted"; break;
            case "missing": node.Remove("schemaVersion"); break;
            case "missing-component": payloads.RemoveAt(0); break;
            case "duplicate-component": payloads[1] = first.DeepClone(); break;
            case "null-payload": payloads[0] = null; break;
            case "foreign-component": first["componentId"] = "foreign"; break;
            case "format": first["format"] = "shell"; break;
            case "digest": first["sha256"] = new string('A', 64); break;
            case "lower-digest": first["sha256"] = items[0].Sha256.ToLowerInvariant(); break;
            case "zero-size": first["bytes"] = 0; break;
            case "large-size": first["bytes"] = NativeStreamIntegrity.MaximumBytes + 1; break;
            case "wrong-size": first["bytes"] = items[0].Bytes + 1; break;
        }
        var manifest = node.ToJsonString();
        if (mutation == "duplicate-json") { manifest = "{\"schemaVersion\":1," + manifest[1..]; }
        if (mutation == "duplicate-payload-json") { manifest = manifest.Replace("\"componentId\":", "\"bytes\":1,\"componentId\":", StringComparison.Ordinal); }
        if (mutation == "manifest-large") { manifest += new string(' ', NativeBundleArchive.MaximumManifestBytes); }
        using var memory = new MemoryStream();
        using (var archive = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            Add(archive, "bundle.json", Encoding.UTF8.GetBytes(manifest));
            foreach (var pair in Payloads)
            {
                var name = "payloads/" + pair.Key + ".payload";
                if (pair.Key == items[0].ComponentId)
                {
                    if (mutation == "missing-entry") { continue; }
                    name = mutation switch
                    {
                        "case-entry" => name.ToUpperInvariant(),
                        "traversal" => "../foreign",
                        "backslash" => name.Replace('/', '\\'),
                        "ads" => name + ":foreign",
                        "directory" => name + "/",
                        _ => name
                    };
                }
                var entry = Add(archive, name, mutation == "changed-payload" && pair.Key == items[0].ComponentId ? new byte[pair.Value.Length] : pair.Value);
                if (pair.Key == items[0].ComponentId && mutation is "symlink" or "device") { entry.ExternalAttributes = (mutation == "symlink" ? 0xA000 : 0x2000) << 16; }
                if (pair.Key == items[0].ComponentId && mutation is "directory-attribute" or "reparse-attribute") { entry.ExternalAttributes = mutation == "directory-attribute" ? 0x10 : 0x400; }
            }
            if (mutation == "extra-entry") { Add(archive, "foreign", [1]); }
            if (mutation == "duplicate-entry") { Add(archive, "bundle.json", [1]); }
        }
        return memory.ToArray();
    }
    private static ZipArchiveEntry Add(ZipArchive archive, string name, byte[] bytes)
    { var entry = archive.CreateEntry(name); using var output = entry.Open(); output.Write(bytes); return entry; }

    public async Task<NativeVerifiedRelease> Release(byte[] bytes)
    {
        var document = new NativeQualifiedReleaseDocument
        {
            SchemaVersion = 1,
            Kind = "qualified-native-release",
            QualificationId = QualificationId,
            ReleaseId = "poc-test",
            ApplicationVersion = "1.0.0",
            RuntimeTarget = "net10.0",
            RuntimeIdentifier = "win-x64",
            PackagingEngine = "nsis",
            BundleFileName = "FinancialAssistant-poc-test-win-x64.zip",
            BundleBytes = bytes.Length,
            BundleSha256 = Convert.ToHexString(SHA256.HashData(bytes)),
            Targets = ["windows-11", "windows-server-2022", "windows-server-2025"],
            Components = NativeQualifiedReleaseVerifier.RequiredComponents.ToArray(),
            Policy = new() { CompleteOfflineBundle = true, AutomaticDownloadsAllowed = false, AutomaticSpendingAllowed = false, ExternalProvidersEnabled = false, UninstallRetainsData = true, SharedDependencyRemovalAllowed = false }
        };
        var payload = JsonSerializer.Serialize(new Dictionary<string, object>
        {
            ["iss"] = NativeQualifiedReleaseVerifier.Issuer,
            ["aud"] = NativeQualifiedReleaseVerifier.Audience,
            ["nbf"] = Clock.Now.AddMinutes(-1).ToUnixTimeSeconds(),
            ["iat"] = Clock.Now.ToUnixTimeSeconds(),
            ["exp"] = Clock.Now.AddMinutes(15).ToUnixTimeSeconds(),
            ["manifest"] = document
        }, Json);
        return await new NativeQualifiedReleaseVerifier(signer.PublicKey(), signer.Fingerprint, Clock).VerifyAsync(signer.Sign(payload));
    }
    public sealed class ClockValue : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-08T00:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }
    public sealed class CallbackClock(DateTimeOffset now, Action<int> callback, Func<DateTimeOffset>? value = null) : TimeProvider
    {
        private int reads;
        public override DateTimeOffset GetUtcNow() { callback(++reads); return value?.Invoke() ?? now; }
    }
}
