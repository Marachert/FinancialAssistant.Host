using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

public sealed record NativeBundlePayload
{
    public required string ComponentId { get; init; }
    public required string Format { get; init; }
    public required long Bytes { get; init; }
    public required string Sha256 { get; init; }
    public string? RuntimeVersion { get; init; }
}

public sealed record NativeBundleDocument
{
    public required int SchemaVersion { get; init; }
    public required Guid QualificationId { get; init; }
    public required string ReleaseId { get; init; }
    public required string ApplicationVersion { get; init; }
    public required string RuntimeTarget { get; init; }
    public required NativeBundlePayload[] Payloads { get; init; }
}

public sealed class NativeBundleInspection
{
    internal NativeBundleInspection(IEnumerable<NativeBundlePayload> payloads) => Payloads = Array.AsReadOnly(payloads.ToArray());
    public IReadOnlyList<NativeBundlePayload> Payloads { get; }
    public bool ContainerVerified => true;
    public bool PayloadHashesVerified => true;
    public bool SourcePinned => false;
    public bool NestedPayloadContentsVerified => false;
    public bool ExecutionAuthorized => false;
    public bool Installed => false;
    public override string ToString() => "Inspected outer bundle; no execution or nested archive authorization.";
}

public static class NativeBundleArchive
{
    public const int MaximumManifestBytes = 256 * 1024;
    public const long MaximumExpandedBytes = 16L * 1024 * 1024 * 1024;
    private static readonly JsonSerializerOptions Json = new()
    { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 8 };

    // This portable, caller-stream inspection is not an approval that a privileged adapter may reuse.
    public static async Task<NativeBundleInspection> InspectAsync(Stream source, NativeVerifiedRelease release,
        TimeProvider? clock = null, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(source); ArgumentNullException.ThrowIfNull(release);
        try
        {
            Check(release, clock, token);
            if (!source.CanRead || !source.CanSeek || source.CanWrite || source.Length != release.BundleBytes) { throw Invalid(); }
            source.Position = 0;
            await NativeStreamIntegrity.VerifyAsync(source, release.BundleBytes, Convert.FromHexString(release.BundleSha256), token: token);
            Check(release, clock, token); source.Position = 0;
            using var archive = new ZipArchive(source, ZipArchiveMode.Read, leaveOpen: true);
            var names = NativeQualifiedReleaseVerifier.RequiredComponents.Select(EntryName).Append("bundle.json").ToHashSet(StringComparer.Ordinal);
            if (archive.Entries.Count != names.Count) { throw Invalid(); }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in archive.Entries)
            {
                Check(release, clock, token);
                var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
                if (!names.Contains(entry.FullName) || !seen.Add(entry.FullName) || entry.Length < 1 ||
                    (entry.ExternalAttributes & (0x10 | 0x400)) != 0 || unixType is not (0 or 0x8000)) { throw Invalid(); }
            }
            var manifest = archive.GetEntry("bundle.json")!;
            if (manifest.Length > MaximumManifestBytes) { throw Invalid(); }
            var bytes = new byte[checked((int)manifest.Length)];
            using (var input = manifest.Open())
            {
                await input.ReadExactlyAsync(bytes, token);
                if (input.ReadByte() != -1) { throw Invalid(); }
            }
            using var parsed = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 8 });
            NativeQualifiedReleaseVerifier.Unique(parsed.RootElement);
            var document = parsed.RootElement.Deserialize<NativeBundleDocument>(Json) ?? throw Invalid();
            if (document.SchemaVersion != 1 || document.QualificationId != release.QualificationId || document.ReleaseId != release.ReleaseId ||
                document.ApplicationVersion != release.ApplicationVersion || document.RuntimeTarget != release.RuntimeTarget ||
                document.Payloads is null || document.Payloads.Length != release.Components.Count) { throw Invalid(); }
            var components = new HashSet<string>(StringComparer.Ordinal);
            long total = 0;
            foreach (var payload in document.Payloads)
            {
                Check(release, clock, token);
                if (payload is null || !release.Components.Contains(payload.ComponentId, StringComparer.Ordinal) || !components.Add(payload.ComponentId) ||
                    payload.Format != ExpectedFormat(payload.ComponentId) || payload.Bytes is < 1 or > NativeStreamIntegrity.MaximumBytes ||
                    !NativeQualifiedReleaseVerifier.Digest(payload.Sha256)) { throw Invalid(); }
                if (payload.RuntimeVersion is not null && (!NativeDotnetRequirements.IsRuntimeComponent(payload.ComponentId) ||
                    NativeDotnetRequirements.Parse(payload.RuntimeVersion, release.RuntimeTarget) is null)) { throw Invalid(); }
                total = checked(total + payload.Bytes);
                if (total > MaximumExpandedBytes) { throw Invalid(); }
                var entry = archive.GetEntry(EntryName(payload.ComponentId))!;
                if (entry.Length != payload.Bytes) { throw Invalid(); }
            }
            // Authenticate every payload before the Windows stager acquires or writes its destination.
            foreach (var payload in document.Payloads)
            {
                Check(release, clock, token);
                using var input = archive.GetEntry(EntryName(payload.ComponentId))!.Open();
                await NativeStreamIntegrity.VerifyAsync(input, payload.Bytes, Convert.FromHexString(payload.Sha256), token: token);
            }
            Check(release, clock, token);
            return new(document.Payloads.OrderBy(payload => payload.ComponentId, StringComparer.Ordinal));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }

    internal static string EntryName(string componentId) => "payloads/" + componentId + ".payload";
    public static string ExpectedFormat(string componentId) => componentId switch
    {
        "package-dotnet-runtime" or "package-aspnet-runtime" or "package-desktop-runtime" or "package-erlang" or "package-rabbitmq" => "exe",
        "package-grafana" => "msi",
        _ when NativeQualifiedReleaseVerifier.RequiredComponents.Contains(componentId, StringComparer.Ordinal) => "zip",
        _ => throw Invalid()
    };
    internal static void Check(NativeVerifiedRelease release, TimeProvider? clock, CancellationToken token)
    { token.ThrowIfCancellationRequested(); release.EnsureCurrent(clock); token.ThrowIfCancellationRequested(); }
    private static InvalidOperationException Invalid() => new("Native offline bundle is unavailable or invalid.");
}
