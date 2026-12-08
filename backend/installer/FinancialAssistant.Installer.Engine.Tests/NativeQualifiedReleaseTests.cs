using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class NativeQualifiedReleaseTests(NativeReleaseSigningFixture root) : IClassFixture<NativeReleaseSigningFixture>
{
    private readonly Clock clock = new();
    private NativeQualifiedReleaseVerifier Reader() => new(root.PublicKey(), root.Fingerprint, clock);

    [Fact]
    public async Task ValidPinnedOfflineReleaseIsImmutableMetadataAndNeverExecutionAuthority()
    {
        var document = Document(); var signed = Sign(document);
        var verified = await Reader().VerifyAsync(signed);
        Assert.Equal(document.QualificationId, verified.QualificationId); Assert.Equal(document.BundleSha256, verified.BundleSha256);
        Assert.Equal(30, verified.Components.Count); Assert.Equal(3, verified.Targets.Count);
        Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(signed))), verified.TokenSha256);
        Assert.False(verified.PayloadVerified); Assert.False(verified.ExecutionAuthorized); Assert.False(verified.Installed); Assert.False(verified.ReleaseReady);
        Assert.Throws<NotSupportedException>(() => ((IList<string>)verified.Components)[0] = "foreign");
        Assert.Throws<NotSupportedException>(() => ((IList<string>)verified.Targets)[0] = "foreign");
        Assert.DoesNotContain(signed, verified.ToString());
    }

    [Theory]
    [InlineData("schema")]
    [InlineData("design")]
    [InlineData("qualification")]
    [InlineData("release-path")]
    [InlineData("reserved")]
    [InlineData("version")]
    [InlineData("version-control")]
    [InlineData("version-spaces")]
    [InlineData("runtime")]
    [InlineData("expired-runtime")]
    [InlineData("rid")]
    [InlineData("packaging")]
    [InlineData("filename")]
    [InlineData("file-path")]
    [InlineData("zero-bytes")]
    [InlineData("negative-bytes")]
    [InlineData("large-bytes")]
    [InlineData("digest")]
    [InlineData("lower-digest")]
    [InlineData("null-targets")]
    [InlineData("missing-target")]
    [InlineData("duplicate-target")]
    [InlineData("foreign-target")]
    [InlineData("null-components")]
    [InlineData("missing-component")]
    [InlineData("duplicate-component")]
    [InlineData("foreign-component")]
    [InlineData("null-policy")]
    [InlineData("offline")]
    [InlineData("downloads")]
    [InlineData("spending")]
    [InlineData("providers")]
    [InlineData("retain")]
    [InlineData("shared-removal")]
    public async Task EvenATrustedSignatureCannotQualifyAnUnsafeIncompleteOrUnsupportedManifest(string mutation)
    {
        var value = Document();
        value = mutation switch
        {
            "schema" => value with { SchemaVersion = 2 },
            "design" => value with { Kind = "component-design" },
            "qualification" => value with { QualificationId = Guid.Empty },
            "release-path" => value with { ReleaseId = "../foreign" },
            "reserved" => value with { ReleaseId = "con", BundleFileName = "FinancialAssistant-con-win-x64.zip" },
            "version" => value with { ApplicationVersion = "1.0.0-preview" },
            "version-control" => value with { ApplicationVersion = "1.0.0\n" },
            "version-spaces" => value with { ApplicationVersion = " 1.0.0 " },
            "runtime" => value with { RuntimeTarget = "net9.0" },
            "expired-runtime" => value with { RuntimeTarget = "net8.0" },
            "rid" => value with { RuntimeIdentifier = "linux-x64" },
            "packaging" => value with { PackagingEngine = "arbitrary-shell" },
            "filename" => value with { BundleFileName = "foreign.zip" },
            "file-path" => value with { BundleFileName = "../FinancialAssistant-poc-test-win-x64.zip" },
            "zero-bytes" => value with { BundleBytes = 0 },
            "negative-bytes" => value with { BundleBytes = -1 },
            "large-bytes" => value with { BundleBytes = 8589934593 },
            "digest" => value with { BundleSha256 = "invalid" },
            "lower-digest" => value with { BundleSha256 = new string('a', 64) },
            "null-targets" => value with { Targets = null! },
            "missing-target" => value with { Targets = value.Targets.Skip(1).ToArray() },
            "duplicate-target" => value with { Targets = value.Targets.Skip(1).Append(value.Targets[1]).ToArray() },
            "foreign-target" => value with { Targets = value.Targets.Skip(1).Append("windows-server-core").ToArray() },
            "null-components" => value with { Components = null! },
            "missing-component" => value with { Components = value.Components.Skip(1).ToArray() },
            "duplicate-component" => value with { Components = value.Components.Skip(1).Append(value.Components[1]).ToArray() },
            "foreign-component" => value with { Components = value.Components.Skip(1).Append("paid-provider").ToArray() },
            "null-policy" => value with { Policy = null! },
            "offline" => value with { Policy = value.Policy with { CompleteOfflineBundle = false } },
            "downloads" => value with { Policy = value.Policy with { AutomaticDownloadsAllowed = true } },
            "spending" => value with { Policy = value.Policy with { AutomaticSpendingAllowed = true } },
            "providers" => value with { Policy = value.Policy with { ExternalProvidersEnabled = true } },
            "retain" => value with { Policy = value.Policy with { UninstallRetainsData = false } },
            "shared-removal" => value with { Policy = value.Policy with { SharedDependencyRemovalAllowed = true } },
            _ => throw new InvalidOperationException()
        };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(Sign(value)));
        Assert.Null(error.InnerException);
    }

    [Theory]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("array-audience")]
    [InlineData("expired")]
    [InlineData("exact-expiry")]
    [InlineData("future")]
    [InlineData("inverted")]
    [InlineData("too-long")]
    [InlineData("issued-future")]
    [InlineData("issued-before")]
    [InlineData("missing-issued")]
    [InlineData("missing-exp")]
    [InlineData("missing-nbf")]
    [InlineData("extra")]
    [InlineData("floating-exp")]
    public async Task StrictPurposeAndBoundedUtcLifetimeCannotBeOverriddenByPayloadClaims(string mutation)
    {
        var payload = Payload(Document()); var now = clock.Now.ToUnixTimeSeconds();
        switch (mutation)
        {
            case "issuer": payload["iss"] = "FinancialAssistant.Identity"; break;
            case "audience": payload["aud"] = "financial-user"; break;
            case "array-audience": payload["aud"] = new[] { NativeQualifiedReleaseVerifier.Audience, "foreign" }; break;
            case "expired": payload["exp"] = now - 1; break;
            case "exact-expiry": payload["exp"] = now; break;
            case "future": payload["nbf"] = now + 1; break;
            case "inverted": payload["exp"] = now - 120; break;
            case "too-long": payload["exp"] = now + 31 * 86400L; break;
            case "issued-future": payload["iat"] = now + 1; break;
            case "issued-before": payload["iat"] = now - 61; break;
            case "missing-issued": payload.Remove("iat"); break;
            case "missing-exp": payload.Remove("exp"); break;
            case "missing-nbf": payload.Remove("nbf"); break;
            case "extra": payload["unexpected"] = true; break;
            case "floating-exp": payload["exp"] = now + 0.5; break;
        }
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(root.Sign(Serialize(payload))));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("unknown")]
    [InlineData("duplicate")]
    [InlineData("case")]
    [InlineData("nested-duplicate")]
    [InlineData("fake-support-end")]
    public async Task MissingUnknownOrAmbiguousManifestPropertiesAreRejected(string mutation)
    {
        var json = Serialize(Payload(Document())); var parsed = JsonNode.Parse(json)!.AsObject();
        var manifest = parsed["manifest"]!.AsObject();
        switch (mutation)
        {
            case "missing": manifest.Remove("bundleBytes"); break;
            case "unknown": manifest["arbitrary"] = true; break;
            case "case": manifest["BundleBytes"] = manifest["bundleBytes"]!.DeepClone(); manifest.Remove("bundleBytes"); break;
            case "fake-support-end": manifest["runtimeSupportUntilUtc"] = "2099-01-01T00:00:00Z"; manifest["runtimeTarget"] = "net8.0"; break;
        }
        json = mutation switch
        {
            "duplicate" => json.Replace("\"schemaVersion\":1", "\"schemaVersion\":1,\"schemaVersion\":1", StringComparison.Ordinal),
            "nested-duplicate" => json.Replace("\"completeOfflineBundle\":true", "\"completeOfflineBundle\":true,\"completeOfflineBundle\":true", StringComparison.Ordinal),
            _ => parsed.ToJsonString()
        };
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(root.Sign(json)));
    }

    [Fact]
    public async Task SignatureTamperingForeignRootsAndAlgorithmConfusionAreRejected()
    {
        var reader = Reader(); var json = Serialize(Payload(Document())); var signed = root.Sign(json);
        var parts = signed.Split('.');
        var signature = Base64UrlEncoder.DecodeBytes(parts[2]); signature[0] ^= 1;
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.VerifyAsync(parts[0] + "." + parts[1] + "." + Base64UrlEncoder.Encode(signature)));
        using var foreign = RSA.Create(3072);
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.VerifyAsync(root.Sign(json, foreignKey: foreign)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.VerifyAsync(root.Sign(json, algorithm: SecurityAlgorithms.RsaSha512)));
        var hmac = new SigningCredentials(new SymmetricSecurityKey(SHA512.HashData(root.PublicKey())) { KeyId = root.Fingerprint }, SecurityAlgorithms.HmacSha256);
        var confused = new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(json, hmac,
            new Dictionary<string, object> { ["typ"] = NativeQualifiedReleaseVerifier.TokenType });
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.VerifyAsync(confused));
        await Assert.ThrowsAsync<InvalidOperationException>(() => reader.VerifyAsync(new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(json)));
    }

    [Fact]
    public async Task HeaderKeyTypeAndRemoteKeyReferencesCannotReplacePinnedBootstrapTrust()
    {
        var json = Serialize(Payload(Document()));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(root.Sign(json, keyId: new string('F', 64))));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(root.Sign(json, type: "JWT")));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(root.Sign(json,
            additional: new Dictionary<string, object> { ["jku"] = "https://invalid.example/untrusted-keys" })));
    }

    [Fact]
    public async Task BootstrapKeyMustBePinnedBoundedPublicMaterialAndIsDefensivelyCopied()
    {
        var publicKey = root.PublicKey(); var reader = new NativeQualifiedReleaseVerifier(publicKey, root.Fingerprint, clock);
        publicKey.AsSpan().Clear(); await reader.VerifyAsync(Sign(Document()));
        Assert.Throws<InvalidOperationException>(() => new NativeQualifiedReleaseVerifier(root.PublicKey(), new string('F', 64)));
        Assert.Throws<InvalidOperationException>(() => new NativeQualifiedReleaseVerifier([], root.Fingerprint));
        Assert.Throws<InvalidOperationException>(() => new NativeQualifiedReleaseVerifier(new byte[2049], root.Fingerprint));
        using var weak = RSA.Create(2048); var weakKey = weak.ExportSubjectPublicKeyInfo();
        Assert.Throws<InvalidOperationException>(() => new NativeQualifiedReleaseVerifier(weakKey, Convert.ToHexString(SHA256.HashData(weakKey))));
        var trailing = root.PublicKey().Concat(new byte[] { 0 }).ToArray();
        Assert.Throws<InvalidOperationException>(() => new NativeQualifiedReleaseVerifier(trailing, Convert.ToHexString(SHA256.HashData(trailing))));
    }

    [Fact]
    public async Task ExpiredRuntimeIsAnIndependentCutoffNotAnArchiveClaim()
    {
        clock.Now = DateTimeOffset.Parse("2026-10-08T00:00:00Z");
        var previous = await Reader().VerifyAsync(Sign(Document() with { RuntimeTarget = "net8.0" }));
        Assert.Equal("net8.0", previous.RuntimeTarget);
        clock.Now = DateTimeOffset.Parse("2026-11-10T00:00:00Z");
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(Sign(Document() with { RuntimeTarget = "net8.0" })));
        clock.Now = DateTimeOffset.Parse("2028-11-13T00:00:00Z");
        var payload = Payload(Document()); payload["exp"] = clock.Now.AddDays(2).ToUnixTimeSeconds();
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(root.Sign(Serialize(payload))));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not-a-token")]
    [InlineData("a.b.c.d")]
    [InlineData("a.b.c=")]
    [InlineData("a.b.\u00e9")]
    public async Task InvalidInputIsSanitizedWithoutEchoingTheToken(string? value)
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(value!)); Assert.Null(error.InnerException);
        if (!string.IsNullOrEmpty(value)) { Assert.DoesNotContain(value, error.ToString()); }
    }

    [Fact]
    public async Task SizeBoundsCancellationAndNonUtcClockFailClosed()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(new string('a', NativeQualifiedReleaseVerifier.MaximumTokenBytes + 1)));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Reader().VerifyAsync(Sign(Document()), new CancellationToken(true)));
        var signed = Sign(Document()); clock.Now = clock.Now.ToOffset(TimeSpan.FromHours(1));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Reader().VerifyAsync(signed));
    }

    [Fact]
    public async Task PlanBindsExactReleaseInstallationOperationAndSettingsButCannotExecute()
    {
        var verified = await Reader().VerifyAsync(Sign(Document()));
        var installation = Guid.NewGuid(); var operation = Guid.NewGuid(); var settings = new string('B', 64);
        var plan = NativeApprovedInstallationPlan.Create(verified, installation, operation, settings, clock);
        Assert.Equal(plan.Request, NativeApprovedInstallationPlan.Create(verified, installation, operation, settings, clock).Request);
        Assert.NotEqual(plan.Request.ApprovedPlanSha256, NativeApprovedInstallationPlan.Create(verified, Guid.NewGuid(), operation, settings, clock).Request.ApprovedPlanSha256);
        Assert.NotEqual(plan.Request.ApprovedPlanSha256, NativeApprovedInstallationPlan.Create(verified, installation, Guid.NewGuid(), settings, clock).Request.ApprovedPlanSha256);
        Assert.NotEqual(plan.Request.ApprovedPlanSha256, NativeApprovedInstallationPlan.Create(verified, installation, operation, new string('C', 64), clock).Request.ApprovedPlanSha256);
        var changed = await Reader().VerifyAsync(Sign(Document()));
        Assert.NotEqual(plan.Request.ApprovedPlanSha256, NativeApprovedInstallationPlan.Create(changed, installation, operation, settings, clock).Request.ApprovedPlanSha256);
        Assert.False(plan.ExecutionAuthorized); Assert.False(plan.Installed);
        Assert.DoesNotContain(verified.BundleFileName, plan.ToString());
    }

    [Fact]
    public async Task PlanCannotUseInvalidIdsSettingsExpiredApprovalOrRolledBackTime()
    {
        var verified = await Reader().VerifyAsync(Sign(Document())); var id = Guid.NewGuid(); var settings = new string('B', 64);
        Assert.Throws<InvalidOperationException>(() => NativeApprovedInstallationPlan.Create(verified, Guid.Empty, id, settings, clock));
        Assert.Throws<InvalidOperationException>(() => NativeApprovedInstallationPlan.Create(verified, id, Guid.Empty, settings, clock));
        Assert.Throws<InvalidOperationException>(() => NativeApprovedInstallationPlan.Create(verified, id, id, "invalid", clock));
        clock.Now = verified.ValidFromUtc.AddTicks(-1);
        Assert.Throws<InvalidOperationException>(() => NativeApprovedInstallationPlan.Create(verified, id, id, settings, clock));
        clock.Now = verified.ValidUntilUtc;
        Assert.Throws<InvalidOperationException>(() => NativeApprovedInstallationPlan.Create(verified, id, id, settings, clock));
    }

    private NativeQualifiedReleaseDocument Document() => new()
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
        BundleBytes = 4096,
        BundleSha256 = new string('A', 64),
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
    private Dictionary<string, object> Payload(NativeQualifiedReleaseDocument document) => new()
    {
        ["iss"] = NativeQualifiedReleaseVerifier.Issuer,
        ["aud"] = NativeQualifiedReleaseVerifier.Audience,
        ["nbf"] = clock.Now.AddMinutes(-1).ToUnixTimeSeconds(),
        ["iat"] = clock.Now.ToUnixTimeSeconds(),
        ["exp"] = clock.Now.AddMinutes(15).ToUnixTimeSeconds(),
        ["manifest"] = document
    };
    private string Sign(NativeQualifiedReleaseDocument document) => root.Sign(Serialize(Payload(document)));
    private static string Serialize(object value) => JsonSerializer.Serialize(value, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2026-12-08T00:00:00Z");
        public override DateTimeOffset GetUtcNow() => Now;
    }
}

public sealed class NativeReleaseSigningFixture : IDisposable
{
    private readonly RSA key = RSA.Create(3072);
    private readonly object gate = new();
    public string Fingerprint => Convert.ToHexString(SHA256.HashData(PublicKey()));
    public byte[] PublicKey() => key.ExportSubjectPublicKeyInfo();
    public string Sign(string json, RSA? foreignKey = null, string algorithm = SecurityAlgorithms.RsaSha256,
        string? keyId = null, string type = NativeQualifiedReleaseVerifier.TokenType, Dictionary<string, object>? additional = null)
    {
        lock (gate)
        {
            var signing = new RsaSecurityKey(foreignKey ?? key)
            {
                KeyId = keyId ?? Fingerprint,
                CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false }
            };
            var headers = additional is null ? new Dictionary<string, object>() : new(additional);
            headers["typ"] = type;
            return new JsonWebTokenHandler { SetDefaultTimesOnTokenCreation = false }.CreateToken(json, new SigningCredentials(signing, algorithm), headers);
        }
    }
    public void Dispose() => key.Dispose();
}
