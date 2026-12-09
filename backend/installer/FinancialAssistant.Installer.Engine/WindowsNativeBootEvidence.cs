using System.Buffers.Binary;
using System.Diagnostics.Eventing.Reader;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace FinancialAssistant.Installer.Engine;

internal static class WindowsNativeBootEvidence
{
    private static readonly Guid StartupProvider = new("a68ca8b7-004f-d7b6-a698-07e2de0f1f5d");
    private static readonly Guid BootTypeProvider = new("15ca44ff-4d7a-4baa-bba5-0998955e531e");
    private static readonly TimeSpan Skew = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan PairSkew = TimeSpan.FromSeconds(2);

    internal static Guid Read(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Boot evidence requires Windows."); }
        if (RuntimeInformation.OSArchitecture != Architecture.X64 || RuntimeInformation.ProcessArchitecture != Architecture.X64)
        { throw Invalid(); }
        try
        {
            using var start = ReadKernelRecord("Microsoft-Windows-Kernel-General", StartupProvider, 12, token);
            if (start.Version != 0 || start.Properties is not { Count: 7 } startFields ||
                startFields[5].Value is not uint bootMode || startFields[6].Value is not DateTime kernelStart) { throw Invalid(); }
            using var boot = ReadKernelRecord("Microsoft-Windows-Kernel-Boot", BootTypeProvider, 27, token);
            var bootFields = boot.Properties;
            if ((boot.Version, bootFields.Count) is not ((0, 1) or (1, 2)) ||
                bootFields[0].Value is not uint bootType) { throw Invalid(); }
            var now = DateTimeOffset.UtcNow;
            var uptime = checked((long)GetTickCount64());
            token.ThrowIfCancellationRequested();
            return Identify(AsUtc(kernelStart), AsUtc(start.TimeCreated), AsUtc(boot.TimeCreated), bootMode, bootType, now, uptime);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }

    internal static Guid Identify(DateTimeOffset kernelStart, DateTimeOffset startupRecord, DateTimeOffset bootTypeRecord,
        uint bootMode, uint bootType, DateTimeOffset now, long uptimeMilliseconds)
    {
        if (bootMode != 0 || bootType != 0 || uptimeMilliseconds < 0 ||
            kernelStart.Offset != TimeSpan.Zero || startupRecord.Offset != TimeSpan.Zero || bootTypeRecord.Offset != TimeSpan.Zero ||
            now.Offset != TimeSpan.Zero || kernelStart <= DateTimeOffset.UnixEpoch || kernelStart > now ||
            startupRecord > now || bootTypeRecord > now ||
            (startupRecord - kernelStart).Duration() > Skew || (bootTypeRecord - startupRecord).Duration() > PairSkew ||
            Math.Abs((now - kernelStart).TotalMilliseconds - uptimeMilliseconds) > Skew.TotalMilliseconds)
        { throw Invalid(); }

        // Use the recorded kernel start, not the clock estimate or record sequence, as the stable identity.
        Span<byte> stamp = stackalloc byte[8];
        BinaryPrimitives.WriteInt64LittleEndian(stamp, kernelStart.UtcTicks);
        return new Guid(SHA256.HashData(stamp).AsSpan(0, 16));
    }

    [SupportedOSPlatform("windows")]
    private static EventRecord ReadKernelRecord(string provider, Guid providerId, int eventId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        // Only fixed local System channel queries. Do not look for a convenient older match.
        var query = new EventLogQuery("System", PathType.LogName,
            $"*[System[Provider[@Name='{provider}'] and EventID={eventId}]]")
        {
            ReverseDirection = true
        };
        using var reader = new EventLogReader(query) { BatchSize = 1 };
        var record = reader.ReadEvent(TimeSpan.FromSeconds(2)) ?? throw Invalid();
        try
        {
            token.ThrowIfCancellationRequested();
            if (record.ProviderId != providerId || record.Id != eventId || record.LogName != "System" ||
                record.ProcessId != 4 || record.RecordId is not > 0) { throw Invalid(); }
            return record;
        }
        catch { record.Dispose(); throw; }
    }

    private static DateTimeOffset AsUtc(DateTime? time) =>
        time is { Kind: DateTimeKind.Utc or DateTimeKind.Local } value ? value.ToUniversalTime() : throw Invalid();

    private static InvalidOperationException Invalid() => new("A full Windows boot could not be verified.");

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern ulong GetTickCount64();
}
