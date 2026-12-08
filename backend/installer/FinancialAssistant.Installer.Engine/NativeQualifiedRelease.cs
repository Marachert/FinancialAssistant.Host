using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using FinancialAssistant.Shared.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FinancialAssistant.Installer.Engine;

public sealed record NativeQualifiedReleasePolicy
{
    public required bool CompleteOfflineBundle { get; init; }
    public required bool AutomaticDownloadsAllowed { get; init; }
    public required bool AutomaticSpendingAllowed { get; init; }
    public required bool ExternalProvidersEnabled { get; init; }
    public required bool UninstallRetainsData { get; init; }
    public required bool SharedDependencyRemovalAllowed { get; init; }
}

public sealed record NativeQualifiedReleaseDocument
{
    public required int SchemaVersion { get; init; }
    public required string Kind { get; init; }
    public required Guid QualificationId { get; init; }
    public required string ReleaseId { get; init; }
    public required string ApplicationVersion { get; init; }
    public required string RuntimeTarget { get; init; }
    public required string RuntimeIdentifier { get; init; }
    public required string PackagingEngine { get; init; }
    public required string BundleFileName { get; init; }
    public required long BundleBytes { get; init; }
    public required string BundleSha256 { get; init; }
    public required string[] Targets { get; init; }
    public required string[] Components { get; init; }
    public required NativeQualifiedReleasePolicy Policy { get; init; }
}

public sealed class NativeVerifiedRelease
{
    internal NativeVerifiedRelease(NativeQualifiedReleaseDocument document, string tokenSha256,
        DateTimeOffset validFromUtc, DateTimeOffset validUntilUtc, DateTimeOffset runtimeSupportUntilUtc)
    {
        QualificationId = document.QualificationId; ReleaseId = document.ReleaseId;
        ApplicationVersion = document.ApplicationVersion; RuntimeTarget = document.RuntimeTarget;
        BundleFileName = document.BundleFileName; BundleBytes = document.BundleBytes; BundleSha256 = document.BundleSha256;
        Components = Array.AsReadOnly(document.Components.ToArray()); Targets = Array.AsReadOnly(document.Targets.ToArray());
        TokenSha256 = tokenSha256; ValidFromUtc = validFromUtc; ValidUntilUtc = validUntilUtc; RuntimeSupportUntilUtc = runtimeSupportUntilUtc;
    }
    public Guid QualificationId { get; }
    public string ReleaseId { get; }
    public string ApplicationVersion { get; }
    public string RuntimeTarget { get; }
    public string BundleFileName { get; }
    public long BundleBytes { get; }
    public string BundleSha256 { get; }
    public IReadOnlyList<string> Components { get; }
    public IReadOnlyList<string> Targets { get; }
    public string TokenSha256 { get; }
    public DateTimeOffset ValidFromUtc { get; }
    public DateTimeOffset ValidUntilUtc { get; }
    public DateTimeOffset RuntimeSupportUntilUtc { get; }
    public bool PayloadVerified => false;
    public bool ExecutionAuthorized => false;
    public bool Installed => false;
    public bool ReleaseReady => false;
    internal void EnsureCurrent(TimeProvider? clock)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        if (now.Offset != TimeSpan.Zero || now < ValidFromUtc || now >= ValidUntilUtc || now >= RuntimeSupportUntilUtc)
        { throw new InvalidOperationException("Native release approval is unavailable or expired."); }
    }
    public override string ToString() => "Verified native release metadata; payload and installation authorization are separate.";
}

public sealed class NativeQualifiedReleaseVerifier
{
    public const string Issuer = "FinancialAssistant.ReleaseQualification";
    public const string Audience = "FinancialAssistant.NativeInstaller";
    public const string TokenType = "fa-native-release+jwt";
    public const int MaximumTokenBytes = 128 * 1024;
    public static IReadOnlyList<string> RequiredComponents { get; } = Array.AsReadOnly(
        NativeServiceCatalog.Services.Select(service => "service-" + service.Id).Concat(new[]
        {
            "package-dotnet-runtime", "package-aspnet-runtime", "package-desktop-runtime", "package-postgresql",
            "package-erlang", "package-rabbitmq", "package-elasticsearch", "package-prometheus", "package-alertmanager",
            "package-jaeger", "package-jaeger-tools", "package-grafana", "asset-admin-web", "asset-wpf-wizard", "asset-installation-engine"
        }).OrderBy(value => value, StringComparer.Ordinal).ToArray());
    private static readonly string[] Targets = ["windows-11", "windows-server-2022", "windows-server-2025"];
    private static readonly JsonSerializerOptions Json = new()
    { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 8 };
    private readonly byte[] publicKey;
    private readonly string fingerprint;
    private readonly TimeProvider clock;

    // Both inputs come from trusted bootstrap configuration, never the imported token/bundle.
    public NativeQualifiedReleaseVerifier(ReadOnlySpan<byte> trustedSubjectPublicKeyInfo, string trustedSha256, TimeProvider? clock = null)
    {
        if (trustedSubjectPublicKeyInfo.Length is < 1 or > 2048 || !Digest(trustedSha256)) { throw Invalid(); }
        using var key = RSA.Create();
        try
        {
            key.ImportSubjectPublicKeyInfo(trustedSubjectPublicKeyInfo, out var read);
            if (read != trustedSubjectPublicKeyInfo.Length || key.KeySize is not (3072 or 4096) ||
                Convert.ToHexString(SHA256.HashData(trustedSubjectPublicKeyInfo)) != trustedSha256) { throw Invalid(); }
            publicKey = trustedSubjectPublicKeyInfo.ToArray(); fingerprint = trustedSha256;
            this.clock = clock ?? TimeProvider.System;
        }
        catch { throw Invalid(); }
    }

    public async Task<NativeVerifiedRelease> VerifyAsync(string signedRelease, CancellationToken token = default)
    {
        try
        {
            token.ThrowIfCancellationRequested();
            if (signedRelease is null || signedRelease.Length is < 1 or > MaximumTokenBytes || signedRelease.Any(character => character > 127)) { throw Invalid(); }
            var segments = signedRelease.Split('.');
            if (segments.Length != 3 || segments.Any(segment => !Regex.IsMatch(segment, "\\A[A-Za-z0-9_-]+\\z", RegexOptions.CultureInvariant))) { throw Invalid(); }
            using var header = Parse(segments[0]); using var payload = Parse(segments[1]);
            Shape(header.RootElement, ["alg", "typ", "kid"]);
            Shape(payload.RootElement, ["iss", "aud", "nbf", "exp", "iat", "manifest"]);
            if (header.RootElement.GetProperty("alg").GetString() != SecurityAlgorithms.RsaSha256 ||
                header.RootElement.GetProperty("typ").GetString() != TokenType || header.RootElement.GetProperty("kid").GetString() != fingerprint ||
                payload.RootElement.GetProperty("aud").GetString() != Audience) { throw Invalid(); }
            using var key = RSA.Create(); key.ImportSubjectPublicKeyInfo(publicKey, out _);
            var signingKey = new RsaSecurityKey(key) { KeyId = fingerprint, CryptoProviderFactory = new CryptoProviderFactory { CacheSignatureProviders = false } };
            var handler = new JsonWebTokenHandler { MaximumTokenSizeInBytes = MaximumTokenBytes };
            var result = await handler.ValidateTokenAsync(signedRelease, new TokenValidationParameters
            {
                RequireSignedTokens = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = signingKey,
                ValidateIssuer = true,
                ValidIssuer = Issuer,
                ValidateAudience = true,
                RequireAudience = true,
                ValidAudience = Audience,
                ValidateLifetime = true,
                RequireExpirationTime = true,
                ClockSkew = TimeSpan.Zero,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ValidTypes = [TokenType],
                LifetimeValidator = (notBefore, expires, _, _) => notBefore.HasValue && expires.HasValue &&
                    notBefore.Value <= clock.GetUtcNow().UtcDateTime && expires.Value > clock.GetUtcNow().UtcDateTime &&
                    expires.Value > notBefore.Value && expires.Value - notBefore.Value <= TimeSpan.FromDays(30)
            });
            token.ThrowIfCancellationRequested();
            if (!result.IsValid || result.SecurityToken is not JsonWebToken jwt || jwt.Alg != SecurityAlgorithms.RsaSha256) { throw Invalid(); }
            var now = clock.GetUtcNow(); var root = payload.RootElement;
            var notBeforeUtc = DateTimeOffset.FromUnixTimeSeconds(root.GetProperty("nbf").GetInt64());
            var expiresUtc = DateTimeOffset.FromUnixTimeSeconds(root.GetProperty("exp").GetInt64());
            var issuedUtc = DateTimeOffset.FromUnixTimeSeconds(root.GetProperty("iat").GetInt64());
            if (now.Offset != TimeSpan.Zero || notBeforeUtc > now || issuedUtc < notBeforeUtc || issuedUtc > now ||
                issuedUtc >= expiresUtc || expiresUtc <= now || expiresUtc - notBeforeUtc > TimeSpan.FromDays(30)) { throw Invalid(); }
            var document = root.GetProperty("manifest").Deserialize<NativeQualifiedReleaseDocument>(Json) ?? throw Invalid();
            var supportUntil = SupportUntil(document.RuntimeTarget);
            if (document.SchemaVersion != 1 || document.Kind != "qualified-native-release" || document.QualificationId == Guid.Empty ||
                document.ReleaseId is null || !Regex.IsMatch(document.ReleaseId, "\\A[a-z0-9][a-z0-9-]{0,63}\\z", RegexOptions.CultureInvariant) ||
                Regex.IsMatch(document.ReleaseId, "\\A(?:con|prn|aux|nul|com[1-9]|lpt[1-9])\\z", RegexOptions.CultureInvariant) ||
                document.ApplicationVersion is not { Length: > 0 and <= 32 } ||
                !Regex.IsMatch(document.ApplicationVersion, "\\A[0-9]+(?:\\.[0-9]+){1,3}\\z", RegexOptions.CultureInvariant) || !Version.TryParse(document.ApplicationVersion, out _) ||
                document.RuntimeIdentifier != "win-x64" || document.PackagingEngine != "nsis" || now >= supportUntil || expiresUtc > supportUntil ||
                document.BundleFileName != $"FinancialAssistant-{document.ReleaseId}-win-x64.zip" || document.BundleBytes is < 1 or > 8589934592 ||
                !Digest(document.BundleSha256) || !Exact(document.Targets, Targets) || !Exact(document.Components, RequiredComponents) ||
                document.Policy is not
                {
                    CompleteOfflineBundle: true, AutomaticDownloadsAllowed: false, AutomaticSpendingAllowed: false,
                    ExternalProvidersEnabled: false, UninstallRetainsData: true, SharedDependencyRemovalAllowed: false
                }) { throw Invalid(); }
            token.ThrowIfCancellationRequested();
            return new(document, Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(signedRelease))), notBeforeUtc, expiresUtc, supportUntil);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }

    private static JsonDocument Parse(string segment)
    {
        var document = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(segment), new JsonDocumentOptions { MaxDepth = 8 });
        try { Unique(document.RootElement); return document; } catch { document.Dispose(); throw; }
    }
    internal static void Unique(JsonElement value)
    {
        if (value.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject()) { if (!names.Add(property.Name)) { throw Invalid(); } Unique(property.Value); }
        }
        else if (value.ValueKind == JsonValueKind.Array) { foreach (var item in value.EnumerateArray()) { Unique(item); } }
    }
    private static void Shape(JsonElement value, string[] names)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.EnumerateObject().Select(property => property.Name).ToHashSet(StringComparer.Ordinal).SetEquals(names)) { throw Invalid(); }
    }
    private static bool Exact(string[]? actual, IEnumerable<string> expected) => actual is not null &&
        actual.Length == expected.Count() && actual.Distinct(StringComparer.Ordinal).Count() == actual.Length && actual.ToHashSet(StringComparer.Ordinal).SetEquals(expected);
    internal static bool Digest(string? value) => value is { Length: 64 } && value.All(character => character is >= '0' and <= '9' or >= 'A' and <= 'F');
    // Conservative exclusive release cutoffs from the independently maintained Microsoft support policy.
    private static DateTimeOffset SupportUntil(string? target) => target switch
    {
        "net8.0" => new(2026, 11, 10, 0, 0, 0, TimeSpan.Zero),
        "net10.0" => new(2028, 11, 14, 0, 0, 0, TimeSpan.Zero),
        _ => throw Invalid()
    };
    private static InvalidOperationException Invalid() => new("Native release qualification is unavailable or invalid.");
}
