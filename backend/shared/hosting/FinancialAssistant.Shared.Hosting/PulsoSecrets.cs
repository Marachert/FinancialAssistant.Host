namespace FinancialAssistant.Shared.Hosting;

public static class PulsoSecrets
{
    public const string EnvironmentName = "Pulso";

    // Fixed container mount; no generated defaults, environment fallback or logging.
    public static string Read(string name)
    {
        if (string.IsNullOrEmpty(name) || !name.All(c => char.IsAsciiLetterLower(c) || c == '_'))
        {
            throw new ArgumentException("Invalid secret name.", nameof(name));
        }

        var value = File.ReadAllText("/run/secrets/" + name).TrimEnd('\n', '\r');
        if (value.Length != 64 || !value.All(char.IsAsciiHexDigitLower))
        {
            throw new InvalidOperationException("Pulso requires 32-byte lowercase hex secrets.");
        }

        return value;
    }
}
