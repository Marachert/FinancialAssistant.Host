using System.IO.Compression;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

internal sealed record NativeApplicationFile(string RelativePath, long Bytes, string Sha256);

// Owns its authenticated seekable source. A session serializes reads and disposal.
internal sealed class NativeServicePayloadArchive : IDisposable
{
    internal const int MaximumFiles = 1024;
    internal const long MaximumArchiveBytes = 256L * 1024 * 1024;
    internal const long MaximumExpandedBytes = 512L * 1024 * 1024;
    private const int MaximumDirectoryBytes = 1024 * 1024;
    private readonly ZipArchive archive;
    private readonly IReadOnlyDictionary<string, NativeApplicationFile> files;

    private NativeServicePayloadArchive(ZipArchive archive, Dictionary<string, NativeApplicationFile> files, long bytes)
    {
        this.archive = archive;
        this.files = files;
        Files = Array.AsReadOnly(files.Values.OrderBy(file => file.RelativePath, StringComparer.Ordinal).ToArray());
        ExpandedBytes = bytes;
    }

    internal IReadOnlyList<NativeApplicationFile> Files { get; }
    internal long ExpandedBytes { get; }

    internal static async Task<NativeServicePayloadArchive> OpenAsync(Stream source, NativeBundlePayload payload,
        NativeApprovedInstallationPlan plan, string serviceId, TimeProvider? clock, CancellationToken token)
    {
        ZipArchive? archive = null;
        try
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            var service = NativeServiceCatalog.Get(serviceId);
            if (payload.ComponentId != "service-" + service.Id || payload.Format != "zip" ||
                payload.Bytes is < 1 or > MaximumArchiveBytes || !source.CanRead || !source.CanSeek || source.CanWrite ||
                source.Length != payload.Bytes || !NativeQualifiedReleaseVerifier.Digest(payload.Sha256)) { throw Invalid(); }
            source.Position = 0;
            await NativeStreamIntegrity.VerifyAsync(source, payload.Bytes, Convert.FromHexString(payload.Sha256), token: token);
            NativeBundleArchive.Check(plan.Release, clock, token);
            await NativeZip32Directory.VerifyAsync(source, 4, MaximumFiles, MaximumDirectoryBytes, 112, token);
            source.Position = 0;
            archive = new ZipArchive(source, ZipArchiveMode.Read);
            if (archive.Entries.Count is < 4 or > MaximumFiles) { throw Invalid(); }

            var fileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var directories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            long total = 0;
            foreach (var entry in archive.Entries)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                var name = entry.FullName;
                ValidatePath(name);
                var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
                if (!fileNames.Add(name) || (entry.ExternalAttributes & (0x10 | 0x400)) != 0 ||
                    unixType is not (0 or 0x8000) || entry.Length is < 1 or > MaximumArchiveBytes ||
                    name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && name != service.ExecutableName) { throw Invalid(); }
                total += entry.Length;
                if (total > MaximumExpandedBytes) { throw Invalid(); }
                for (var slash = name.IndexOf('/'); slash >= 0; slash = name.IndexOf('/', slash + 1))
                {
                    var directory = name[..slash];
                    if (directories.TryGetValue(directory, out var original) && original != directory) { throw Invalid(); }
                    directories[directory] = directory;
                }
            }

            var assembly = service.ExecutableName[..^4];
            if (fileNames.Overlaps(directories.Keys) ||
                new[] { service.ExecutableName, assembly + ".dll", assembly + ".deps.json", assembly + ".runtimeconfig.json" }
                    .Any(required => archive.GetEntry(required) is null)) { throw Invalid(); }

            var files = new Dictionary<string, NativeApplicationFile>(StringComparer.Ordinal);
            foreach (var entry in archive.Entries)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                using var input = entry.Open();
                var digest = await NativeStreamIntegrity.ComputeSha256Async(input, entry.Length, token);
                files.Add(entry.FullName, new(entry.FullName, entry.Length, Convert.ToHexString(digest)));
            }
            NativeBundleArchive.Check(plan.Release, clock, token);
            return new(archive, files, total);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            Release();
            throw new OperationCanceledException(token);
        }
        catch { Release(); throw Invalid(); }

        void Release()
        {
            if (archive is null) { source.Dispose(); } else { archive.Dispose(); }
        }
    }

    internal async Task CopyAsync(string relativePath, Stream destination, CancellationToken token)
    {
        if (!files.TryGetValue(relativePath, out var file)) { throw Invalid(); }
        using var input = archive.GetEntry(file.RelativePath)!.Open();
        await NativeStreamIntegrity.VerifyAsync(input, file.Bytes, Convert.FromHexString(file.Sha256), destination, token);
    }

    private static void ValidatePath(string path)
    {
        if (path.Length is < 1 or > 112) { throw Invalid(); }
        var segments = path.Split('/');
        if (segments.Length > 8) { throw Invalid(); }
        foreach (var segment in segments)
        {
            if (segment.Length == 0 || segment[0] == '.' || segment[^1] == '.' ||
                segment.Any(c => c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' or '.')))
            { throw Invalid(); }
            var stem = segment.Split('.', 2)[0].ToUpperInvariant();
            if (stem is "CON" or "PRN" or "AUX" or "NUL" ||
                stem.Length == 4 && stem[3] is >= '0' and <= '9' && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)))
            { throw Invalid(); }
        }
    }

    public void Dispose() => archive.Dispose();
    private static InvalidOperationException Invalid() => new("Native service application payload is invalid.");
}
