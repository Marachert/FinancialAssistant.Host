using System.Buffers.Binary;

namespace FinancialAssistant.Installer.Engine;

internal static class NativeZip32Directory
{
    // Bound actual central-directory records before ZipArchive allocates entry objects.
    internal static async Task VerifyAsync(Stream source, int minimumEntries, int maximumEntries, int maximumDirectoryBytes,
        int maximumNameBytes, CancellationToken token)
    {
        const int endSize = 22, headerSize = 46;
        var end = source.Length - endSize;
        if (end < 0) { throw Invalid(); }
        var record = new byte[headerSize];
        source.Position = end;
        await source.ReadExactlyAsync(record.AsMemory(0, endSize), token);
        var expected = UInt16(10);
        var bytes = UInt32(12);
        var directory = (long)UInt32(16);
        if (UInt32(0) != 0x06054B50 || UInt16(4) != 0 || UInt16(6) != 0 || UInt16(20) != 0 ||
            UInt16(8) != expected || expected < minimumEntries || expected > maximumEntries ||
            bytes > maximumDirectoryBytes || end - directory != bytes) { throw Invalid(); }
        var actual = 0;
        for (var position = directory; position < end;)
        {
            token.ThrowIfCancellationRequested();
            if (++actual > expected || end - position < headerSize) { throw Invalid(); }
            source.Position = position;
            await source.ReadExactlyAsync(record, token);
            if (UInt32(0) != 0x02014B50 || UInt16(28) < 1 || UInt16(28) > maximumNameBytes || UInt16(34) != 0 ||
                UInt32(20) == uint.MaxValue || UInt32(24) == uint.MaxValue || UInt32(42) >= directory ||
                (UInt16(8) & 1) != 0) { throw Invalid(); }
            position += headerSize + UInt16(28) + UInt16(30) + UInt16(32);
            if (position > end) { throw Invalid(); }
        }
        if (actual != expected) { throw Invalid(); }

        ushort UInt16(int offset) => BinaryPrimitives.ReadUInt16LittleEndian(record.AsSpan(offset));
        uint UInt32(int offset) => BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(offset));
    }

    private static IOException Invalid() => new("Native ZIP32 directory is invalid.");
}
