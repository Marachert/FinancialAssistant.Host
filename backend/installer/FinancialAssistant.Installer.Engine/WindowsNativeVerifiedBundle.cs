using System.Security.Cryptography;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

public sealed class WindowsNativeVerifiedBundle : IDisposable
{
    private readonly ProtectedDirectory directory;
    private readonly Stream stream;
    private bool disposed;
    private WindowsNativeVerifiedBundle(NativeVerifiedRelease release, ProtectedDirectory directory, Stream stream)
    { Release = release; this.directory = directory; this.stream = stream; }
    public NativeVerifiedRelease Release { get; }
    public bool PayloadBytesVerified => true;
    public bool ArchiveContentsVerified => false;
    public bool ExecutionAuthorized => false;
    public bool Installed => false;
    public Stream Payload { get { ObjectDisposedException.ThrowIf(disposed, this); return stream; } }

    // Only a trusted elevated adapter chooses this existing protected cache root/SID, not an untrusted UI path.
    // Keep the lease alive while consuming Payload; never reopen a filesystem path after hashing it.
    public static async Task<WindowsNativeVerifiedBundle> OpenAsync(NativeVerifiedRelease release,
        string protectedCacheRoot, string operatorSid, TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native package verification requires Windows."); }
        ArgumentNullException.ThrowIfNull(release);
        ProtectedDirectory? directory = null; Stream? stream = null;
        try
        {
            token.ThrowIfCancellationRequested(); EnsureCurrent(release, clock);
            token.ThrowIfCancellationRequested();
            directory = new ProtectedDirectory(protectedCacheRoot, operatorSid, maximumFiles: 64);
            stream = directory.OpenRead(release.BundleSha256 + ".object", release.BundleBytes);
            var digest = await SHA256.HashDataAsync(stream, token);
            token.ThrowIfCancellationRequested(); EnsureCurrent(release, clock);
            token.ThrowIfCancellationRequested();
            if (!CryptographicOperations.FixedTimeEquals(digest, Convert.FromHexString(release.BundleSha256))) { throw Invalid(); }
            stream.Position = 0;
            return new(release, directory, stream);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        { stream?.Dispose(); directory?.Dispose(); throw new OperationCanceledException(token); }
        catch { stream?.Dispose(); directory?.Dispose(); throw Invalid(); }
    }

    private static void EnsureCurrent(NativeVerifiedRelease release, TimeProvider? clock)
    {
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        if (now.Offset != TimeSpan.Zero || now < release.ValidFromUtc || now >= release.ValidUntilUtc || now >= release.RuntimeSupportUntilUtc) { throw Invalid(); }
    }
    public void Dispose()
    {
        if (disposed) { return; }
        disposed = true;
        try { stream.Dispose(); } finally { directory.Dispose(); }
    }
    public override string ToString() => "Verified native bundle bytes; extraction, consent and execution remain separate.";
    private static InvalidOperationException Invalid() => new("Native installation package is unavailable or invalid.");
}
