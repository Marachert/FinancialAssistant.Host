using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

public sealed class WindowsNativeInstallationJournal : IDisposable
{
    private const int MaximumBytes = 8192;
    private static readonly string FileName = Convert.ToHexString(SHA256.HashData("native-installation-journal-v1"u8)) + ".object";
    private static readonly JsonSerializerOptions Json = new()
    { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 4 };
    private readonly ProtectedDirectory files;
    private readonly NativeInstallationRequest request;

    // The elevated adapter supplies a pre-created, protected, owned local root, never a UI-supplied arbitrary path.
    public WindowsNativeInstallationJournal(string root, string operatorSid, NativeInstallationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request); NativeInstallationEngine.ValidateRequest(request);
        this.request = request with { };
        files = new ProtectedDirectory(root, operatorSid, maximumFiles: 64, maximumFileBytes: MaximumBytes);
        try
        {
            foreach (var name in files.ListFiles().Where(name => name.EndsWith(".tmp", StringComparison.Ordinal)))
            { files.DeleteTemporary(name); }
        }
        catch { files.Dispose(); throw Invalid(); }
    }

    public async ValueTask<NativeInstallationJournal?> ReadAsync(CancellationToken token = default)
    {
        var bytes = await files.ReadAsync(FileName, MaximumBytes, token);
        if (bytes is null) { return null; }
        try
        {
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 4 });
            var root = document.RootElement;
            Shape(root, ["schemaVersion", "journal"]);
            if (!root.GetProperty("schemaVersion").TryGetInt32(out var version) || version != 1) { throw Invalid(); }
            var body = root.GetProperty("journal");
            Shape(body, ["installationId", "operationId", "approvedPlanSha256", "completedSteps", "stepPending", "rebootRequired"]);
            var value = body.Deserialize<NativeInstallationJournal>(Json) ?? throw Invalid();
            NativeInstallationEngine.ValidateJournal(value, request);
            return value;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch { throw Invalid(); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    public async ValueTask WriteAsync(NativeInstallationJournal journal, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(journal); NativeInstallationEngine.ValidateJournal(journal, request);
        var previous = await ReadAsync(token);
        if (previous is null)
        {
            if (journal.CompletedSteps != 0 || journal.StepPending || journal.RebootRequired) { throw Invalid(); }
        }
        else if (journal.CompletedSteps < previous.CompletedSteps || journal.CompletedSteps > previous.CompletedSteps + 1 ||
            journal.CompletedSteps == previous.CompletedSteps && previous.StepPending && !journal.StepPending ||
            journal.CompletedSteps > previous.CompletedSteps && (journal.StepPending || journal.RebootRequired))
        { throw Invalid(); }
        var bytes = JsonSerializer.SerializeToUtf8Bytes(new { SchemaVersion = 1, Journal = journal }, Json);
        try
        {
            await files.WriteAsync(FileName, bytes, replace: previous is not null, token);
            if (await ReadAsync(token) != journal) { throw Invalid(); }
        }
        finally { CryptographicOperations.ZeroMemory(bytes); }
    }

    private static void Shape(JsonElement value, string[] expected)
    {
        if (value.ValueKind != JsonValueKind.Object) { throw Invalid(); }
        var names = value.EnumerateObject().Select(property => property.Name).ToArray();
        if (names.Length != expected.Length || names.Distinct(StringComparer.Ordinal).Count() != expected.Length ||
            !names.ToHashSet(StringComparer.Ordinal).SetEquals(expected)) { throw Invalid(); }
    }

    public void Dispose() => files.Dispose();
    public override string ToString() => "Protected native installation journal (operator paths omitted).";
    private static InvalidOperationException Invalid() => new("Native installation journal is unavailable or invalid.");
}
