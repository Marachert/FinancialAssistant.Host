using System.Security.Cryptography;
using System.Text.Json;

namespace FinancialAssistant.Installer.Engine;

public sealed class NativeApprovedInstallationPlan
{
    private NativeApprovedInstallationPlan(NativeVerifiedRelease release, NativeInstallationRequest request, string settingsSha256)
    { Release = release; Request = request; SettingsSha256 = settingsSha256; }
    public NativeVerifiedRelease Release { get; }
    public NativeInstallationRequest Request { get; }
    public string SettingsSha256 { get; }
    public bool ExecutionAuthorized => false;
    public bool Installed => false;

    // Binding is not consent/elevation: the trusted target must independently authenticate the operator and exact settings.
    public static NativeApprovedInstallationPlan Create(NativeVerifiedRelease release, Guid installationId, Guid operationId,
        string approvedSettingsSha256, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(release);
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        if (installationId == Guid.Empty || operationId == Guid.Empty || !NativeQualifiedReleaseVerifier.Digest(approvedSettingsSha256) ||
            now.Offset != TimeSpan.Zero || now < release.ValidFromUtc || now >= release.ValidUntilUtc || now >= release.RuntimeSupportUntilUtc)
        { throw new InvalidOperationException("Native installation plan binding is unavailable or invalid."); }
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { SchemaVersion = 1, installationId, operationId, release.TokenSha256, approvedSettingsSha256 });
        var digest = Convert.ToHexString(SHA256.HashData(bytes));
        return new(release, new(installationId, operationId, digest), approvedSettingsSha256);
    }
    public override string ToString() => "Bound native installation plan; consent, payload and execution remain separate.";
}
