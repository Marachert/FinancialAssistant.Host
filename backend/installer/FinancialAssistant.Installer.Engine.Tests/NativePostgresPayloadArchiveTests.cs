using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class NativePostgresPayloadArchiveTests(NativeReleaseSigningFixture signer) : IClassFixture<NativeReleaseSigningFixture>
{
    private static readonly string[] ServerFiles =
    [
        "bin/postgres.exe", "bin/initdb.exe", "bin/pg_ctl.exe", "bin/psql.exe", "bin/libpq.dll", "lib/plpgsql.dll",
        "share/postgres.bki", "share/postgresql.conf.sample", "share/pg_hba.conf.sample", "share/timezone/Etc/GMT+1", "share/locale/test.txt"
    ];

    [Fact]
    public async Task OnlyVerifiedServerFilesCanBeDescribedAndCopied()
    {
        var data = new SyntheticNativeBundle(signer);
        var plan = await Plan(data);
        var bytes = BuildServerZip();
        using var source = new MemoryStream(bytes, writable: false);
        using var archive = await NativePostgresPayloadArchive.OpenAsync(source, Manifest(bytes), plan, data.Clock, default);
        Assert.Equal(ServerFiles.Order(StringComparer.Ordinal), archive.Files.Select(file => file.RelativePath));
        using var output = new MemoryStream();
        await archive.CopyAsync("bin/postgres.exe", output, default);
        Assert.Equal(Encoding.ASCII.GetBytes("synthetic:bin/postgres.exe"), output.ToArray());
        var verified = Assert.Single(archive.Files, file => file.RelativePath == "bin/postgres.exe");
        Assert.Equal(Convert.ToHexString(SHA256.HashData(output.ToArray())), verified.Sha256);
        await Assert.ThrowsAsync<InvalidOperationException>(() => archive.CopyAsync("pgAdmin 4/client.exe", output, default));
        await Assert.ThrowsAsync<InvalidOperationException>(() => archive.CopyAsync("BIN/postgres.exe", output, default));
    }

    [Theory]
    [InlineData("other/bin/foreign.exe", 0)]
    [InlineData("pgsql/BIN/foreign.exe", 0)]
    [InlineData("pgsql/bin/POSTGRES.EXE", 0)]
    [InlineData("pgsql/share/locale", 0)]
    [InlineData("pgsql/share/locale. ", 0)]
    [InlineData("pgsql/lib/AUX.dll", 0)]
    [InlineData("pgsql/share/../bad.dat", 0)]
    [InlineData("pgsql/bin/new.exe:stream", 0)]
    [InlineData("pgsql/lib/link.dll", 0xA0000000u)]
    [InlineData("pgsql/lib/redirect.dll", 0x400)]
    public async Task RejectsForeignAliasesAndLinkedEntries(string name, uint attrs)
    {
        var data = new SyntheticNativeBundle(signer);
        var plan = await Plan(data);
        var bytes = BuildServerZip(extra: (name, unchecked((int)attrs)));
        using var source = new MemoryStream(bytes, writable: false);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            NativePostgresPayloadArchive.OpenAsync(source, Manifest(bytes), plan, data.Clock, default));
        Assert.Null(error.InnerException);
        Assert.False(source.CanRead);
    }

    [Theory]
    [InlineData("no-control")]
    [InlineData("foreign-package")]
    [InlineData("changed-hash")]
    [InlineData("fake-zip-count")]
    public async Task RefusesIncompleteLayoutWrongBindingAndUnboundedDirectory(string mutation)
    {
        var data = new SyntheticNativeBundle(signer);
        var plan = await Plan(data);
        var bytes = BuildServerZip(omit: mutation == "no-control" ? "bin/pg_ctl.exe" : null);
        if (mutation == "fake-zip-count")
        {
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(bytes.Length - 14), ushort.MaxValue);
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(bytes.Length - 12), ushort.MaxValue);
        }
        var payload = Manifest(bytes);
        if (mutation == "foreign-package") { payload = payload with { ComponentId = "package-rabbitmq" }; }
        if (mutation == "changed-hash") { payload = payload with { Sha256 = new string('A', 64) }; }
        using var source = new MemoryStream(bytes, writable: false);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            NativePostgresPayloadArchive.OpenAsync(source, payload, plan, data.Clock, default));
        Assert.False(source.CanRead);
    }

    internal static byte[] BuildServerZip(string? omit = null, (string Path, int Attributes)? extra = null)
    {
        using var bytes = new MemoryStream();
        using (var zip = new ZipArchive(bytes, ZipArchiveMode.Create, leaveOpen: true))
        {
            _ = zip.CreateEntry("pgsql/bin/");
            Add("pgsql/pgAdmin 4/client.exe", "excluded");
            Add("pgsql/StackBuilder/client.exe", "excluded");
            foreach (var path in ServerFiles.Where(path => path != omit))
            { Add("pgsql/" + path, "synthetic:" + path); }
            if (extra is { } entry) { Add(entry.Path, "synthetic extra").ExternalAttributes = entry.Attributes; }

            ZipArchiveEntry Add(string path, string text)
            {
                var entry = zip.CreateEntry(path);
                using var stream = entry.Open();
                stream.Write(Encoding.ASCII.GetBytes(text));
                return entry;
            }
        }
        return bytes.ToArray();
    }

    internal static NativeBundlePayload Manifest(byte[] bytes) => new()
    {
        ComponentId = NativePostgresPayloadArchive.ComponentId,
        Format = "zip",
        Bytes = bytes.Length,
        Sha256 = Convert.ToHexString(SHA256.HashData(bytes))
    };

    private static async Task<NativeApprovedInstallationPlan> Plan(SyntheticNativeBundle data) =>
        NativeApprovedInstallationPlan.Create(await data.Release(data.Build()), Guid.NewGuid(), Guid.NewGuid(), new string('B', 64), data.Clock);
}
