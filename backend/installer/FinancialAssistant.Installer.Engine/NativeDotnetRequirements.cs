namespace FinancialAssistant.Installer.Engine;

internal static class NativeDotnetRequirements
{
    internal static int Major(string runtimeTarget) => runtimeTarget switch { "net8.0" => 8, "net10.0" => 10, _ => 0 };

    internal static string Component(NativeDotnetPackage package) => package switch
    {
        NativeDotnetPackage.Runtime => "package-dotnet-runtime",
        NativeDotnetPackage.AspNetCore => "package-aspnet-runtime",
        NativeDotnetPackage.WindowsDesktop => "package-desktop-runtime",
        _ => throw new ArgumentOutOfRangeException(nameof(package))
    };

    internal static bool IsRuntimeComponent(string id) =>
        id is "package-dotnet-runtime" or "package-aspnet-runtime" or "package-desktop-runtime";

    internal static Version? Parse(string? value, string runtimeTarget)
    {
        var major = Major(runtimeTarget);
        return major != 0 && value is { Length: > 0 and <= 20 } && Version.TryParse(value, out var parsed) &&
            parsed.Major == major && parsed.Minor == 0 && parsed.Build >= 0 && parsed.Revision == -1 &&
            string.Equals(value, parsed.ToString(3), StringComparison.Ordinal) ? parsed : null;
    }
}
