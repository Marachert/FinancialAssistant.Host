using System.IO.Compression;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

internal sealed class NativePostgresPayloadArchive : IDisposable
{
    internal const string ComponentId = "package-postgresql";
    private const string Prefix = "pgsql/";
    private const long MaximumArchiveBytes = 512L * 1024 * 1024;
    private const long MaximumDeclaredBytes = 2L * 1024 * 1024 * 1024;
    private const long MaximumFileBytes = 64L * 1024 * 1024;
    private const long MaximumServerBytes = 256L * 1024 * 1024;
    private const int MaximumArchiveEntries = 32768;
    private const int MaximumServerEntries = 4096;
    private const int MaximumPath = 240;
    private static readonly HashSet<string> ServerRoots = new(StringComparer.OrdinalIgnoreCase) { "bin", "lib", "share" };
    private static readonly string[] Required =
    [
        "bin/postgres.exe", "bin/initdb.exe", "bin/pg_ctl.exe", "bin/psql.exe", "bin/libpq.dll",
        "lib/plpgsql.dll", "share/postgres.bki", "share/postgresql.conf.sample", "share/pg_hba.conf.sample"
    ];
    private readonly ZipArchive archive;
    private readonly Dictionary<string, NativeApplicationFile> files;

    private NativePostgresPayloadArchive(ZipArchive archive, Dictionary<string, NativeApplicationFile> files)
    {
        this.archive = archive;
        this.files = files;
        Files = Array.AsReadOnly(files.Values.OrderBy(file => file.RelativePath, StringComparer.Ordinal).ToArray());
    }

    internal IReadOnlyList<NativeApplicationFile> Files { get; }

    // The caller supplies the already qualified, plan-bound staged object. Own the read handle until disposal.
    internal static async Task<NativePostgresPayloadArchive> OpenAsync(Stream source, NativeBundlePayload payload,
        NativeApprovedInstallationPlan plan, TimeProvider? clock, CancellationToken token)
    {
        ZipArchive? archive = null;
        try
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            if (payload.ComponentId != ComponentId || payload.Format != "zip" || payload.Bytes is < 1 or > MaximumArchiveBytes ||
                !source.CanRead || !source.CanSeek || source.CanWrite || source.Length != payload.Bytes ||
                !NativeQualifiedReleaseVerifier.Digest(payload.Sha256)) { throw Invalid(); }
            source.Position = 0;
            await NativeStreamIntegrity.VerifyAsync(source, payload.Bytes, Convert.FromHexString(payload.Sha256), token: token);
            NativeBundleArchive.Check(plan.Release, clock, token);
            await NativeZip32Directory.VerifyAsync(source, Required.Length, MaximumArchiveEntries, 6 * 1024 * 1024, MaximumPath, token);
            source.Position = 0;
            archive = new ZipArchive(source, ZipArchiveMode.Read);
            var candidates = ReadLayout(archive, plan, clock, token);
            var verified = new Dictionary<string, NativeApplicationFile>(StringComparer.Ordinal);
            foreach (var (path, entry) in candidates)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                using var input = entry.Open();
                var digest = await NativeStreamIntegrity.ComputeSha256Async(input, entry.Length, token);
                verified.Add(path, new(path, entry.Length, Convert.ToHexString(digest)));
            }
            NativeBundleArchive.Check(plan.Release, clock, token);
            return new(archive, verified);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { Release(); throw new OperationCanceledException(token); }
        catch { Release(); throw Invalid(); }

        void Release()
        {
            if (archive is null) { source.Dispose(); } else { archive.Dispose(); }
        }
    }

    private static Dictionary<string, ZipArchiveEntry> ReadLayout(ZipArchive archive, NativeApprovedInstallationPlan plan,
        TimeProvider? clock, CancellationToken token)
    {
        if (archive.Entries.Count is < 1 or > MaximumArchiveEntries) { throw Invalid(); }
        var entries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var serverFiles = new Dictionary<string, ZipArchiveEntry>(StringComparer.Ordinal);
        var directories = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        long declared = 0, retained = 0;
        var serverEntries = 0;
        foreach (var entry in archive.Entries)
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            var name = entry.FullName;
            var directory = name.EndsWith('/');
            var unixType = (entry.ExternalAttributes >> 16) & 0xF000;
            if (!name.StartsWith(Prefix, StringComparison.Ordinal) || !entries.Add(name) || name.Contains('\\') ||
                name.Contains(':') || name.Any(char.IsControl) || name.Contains("//", StringComparison.Ordinal) ||
                name.Contains("/../", StringComparison.Ordinal) || name.Contains("/./", StringComparison.Ordinal) ||
                name.EndsWith("/..", StringComparison.Ordinal) || name.EndsWith("/.", StringComparison.Ordinal) ||
                (entry.ExternalAttributes & 0x400) != 0 ||
                (directory ? entry.Length != 0 || unixType is not (0 or 0x4000) :
                    (entry.ExternalAttributes & 0x10) != 0 || unixType is not (0 or 0x8000))) { throw Invalid(); }
            declared += entry.Length;
            if (declared > MaximumDeclaredBytes) { throw Invalid(); }
            var relative = name.AsSpan(Prefix.Length);
            var slash = relative.IndexOf('/');
            var area = (slash < 0 ? relative : relative[..slash]).ToString();
            if (!ServerRoots.Contains(area)) { continue; }
            if (area is not ("bin" or "lib" or "share") || slash < 0 || ++serverEntries > MaximumServerEntries) { throw Invalid(); }
            var path = (directory ? relative[..^1] : relative).ToString();
            ValidateServerPath(path);
            for (var index = path.IndexOf('/'); index >= 0; index = path.IndexOf('/', index + 1))
            { AddDirectory(path[..index]); }
            if (directory) { AddDirectory(path); }
            else
            {
                if (entry.Length is < 1 or > MaximumFileBytes) { throw Invalid(); }
                retained += entry.Length;
                if (retained > MaximumServerBytes) { throw Invalid(); }
                serverFiles.Add(path, entry);
            }
        }
        if (serverFiles.Keys.Any(directories.ContainsKey) || Required.Any(path => !serverFiles.ContainsKey(path))) { throw Invalid(); }
        return serverFiles;

        void AddDirectory(string path)
        {
            if (directories.TryGetValue(path, out var original) && original != path) { throw Invalid(); }
            directories[path] = path;
        }
    }

    private static void ValidateServerPath(string path)
    {
        if (path.Length is < 1 or > MaximumPath) { throw Invalid(); }
        var segments = path.Split('/');
        if (segments.Length > 12) { throw Invalid(); }
        foreach (var segment in segments)
        {
            if (segment.Length == 0 || segment[0] == '.' || segment[^1] == '.' ||
                segment.Any(c => c is not (>= 'A' and <= 'Z' or >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' or '.' or '+')))
            { throw Invalid(); }
            var stem = segment.Split('.', 2)[0].ToUpperInvariant();
            if (stem is "CON" or "PRN" or "AUX" or "NUL" ||
                stem.Length == 4 && stem[3] is >= '0' and <= '9' && (stem.StartsWith("COM", StringComparison.Ordinal) || stem.StartsWith("LPT", StringComparison.Ordinal)))
            { throw Invalid(); }
        }
    }

    internal async Task CopyAsync(string relativePath, Stream destination, CancellationToken token)
    {
        if (!files.TryGetValue(relativePath, out var file)) { throw Invalid(); }
        using var input = archive.GetEntry(Prefix + file.RelativePath)!.Open();
        await NativeStreamIntegrity.VerifyAsync(input, file.Bytes, Convert.FromHexString(file.Sha256), destination, token);
    }

    public void Dispose() => archive.Dispose();
    private static InvalidOperationException Invalid() => new("Native PostgreSQL server payload is invalid.");
}
