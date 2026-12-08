using System.Buffers;
using System.Security.Cryptography;

namespace FinancialAssistant.Shared.NativeFiles;

public static class NativeStreamIntegrity
{
    public const long MaximumBytes = 8L * 1024 * 1024 * 1024;

    public static async Task VerifyAsync(Stream source, long expectedBytes, ReadOnlyMemory<byte> sha256,
        Stream? destination = null, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!source.CanRead || expectedBytes is < 1 or > MaximumBytes || sha256.Length != 32 || destination is { CanWrite: false })
        { throw new ArgumentException("Invalid bounded native stream request."); }
        var expected = sha256.ToArray();
        var buffer = ArrayPool<byte>.Shared.Rent(65536);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        try
        {
            long total = 0;
            while (true)
            {
                token.ThrowIfCancellationRequested();
                var count = await source.ReadAsync(buffer.AsMemory(0, (int)Math.Min(65536, expectedBytes - total + 1)), token);
                if (count == 0) { break; }
                total += count;
                if (total > expectedBytes) { throw new IOException("Native stream integrity is invalid."); }
                hash.AppendData(buffer, 0, count);
                if (destination is not null) { await destination.WriteAsync(buffer.AsMemory(0, count), token); }
            }
            token.ThrowIfCancellationRequested();
            if (total != expectedBytes || !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), expected))
            { throw new IOException("Native stream integrity is invalid."); }
        }
        finally { ArrayPool<byte>.Shared.Return(buffer, clearArray: true); }
    }
}
