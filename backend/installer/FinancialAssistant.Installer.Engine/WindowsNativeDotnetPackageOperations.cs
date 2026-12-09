namespace FinancialAssistant.Installer.Engine;

// The authenticated bootstrap must provision operation-owned roots and supply the live authorization gate.
// This adapter only handles the three .NET packages, not the complete native Dependencies step.
internal sealed class WindowsNativeDotnetPackageOperations : INativeDotnetPackageOperations
{
    private readonly NativeApprovedInstallationPlan plan;
    private readonly WindowsNativeApplicationPayloads payloads;
    private readonly Func<CancellationToken, ValueTask> verifyApprovedTarget;
    private readonly TimeProvider? clock;
    private readonly Dictionary<NativeDotnetPackage, Version> minimums;

    internal WindowsNativeDotnetPackageOperations(NativeApprovedInstallationPlan plan, WindowsNativeApplicationPayloads payloads,
        Func<CancellationToken, ValueTask> verifyApprovedTarget, TimeProvider? clock = null)
    {
        ArgumentNullException.ThrowIfNull(verifyApprovedTarget);
        NativeBundleArchive.Check(plan.Release, clock, default);
        minimums = Enum.GetValues<NativeDotnetPackage>().ToDictionary(package => package, package =>
            NativeDotnetRequirements.Parse(payloads.DescribeRuntimePackage(package, plan).RuntimeVersion, plan.Release.RuntimeTarget) ?? throw Invalid());
        this.plan = plan;
        this.payloads = payloads;
        this.verifyApprovedTarget = verifyApprovedTarget;
        this.clock = clock;
    }

    public ValueTask<Guid> ReadBootIdAsync(CancellationToken token) => ValueTask.FromResult(WindowsNativeBootEvidence.Read(token));

    public ValueTask<NativeDotnetPackagePresence> InspectAsync(NativeApprovedInstallationPlan expected, NativeDotnetPackage package, CancellationToken token)
    {
        var minimum = Require(expected, package, token);
        return ValueTask.FromResult(WindowsNativeDotnetPrerequisites.InspectPackage(package, plan.Release.RuntimeTarget, minimum, token));
    }

    public async ValueTask<int> InstallOfflineAsync(NativeApprovedInstallationPlan expected, NativeDotnetPackage package)
    {
        if (await InspectAsync(expected, package, default) != NativeDotnetPackagePresence.Absent) { throw Invalid(); }
        using var publication = await WindowsNativeApplicationPublisher.PublishRuntimePackagesAsync(payloads, plan, verifyApprovedTarget, clock);
        return await WindowsNativeDotnetPackageLauncher.RunAsync(plan, package, publication, async token =>
        {
            await verifyApprovedTarget(token);
            if (await InspectAsync(expected, package, token) != NativeDotnetPackagePresence.Absent) { throw Invalid(); }
        }, clock);
    }

    private Version Require(NativeApprovedInstallationPlan expected, NativeDotnetPackage package, CancellationToken token)
    {
        NativeBundleArchive.Check(plan.Release, clock, token);
        if (expected.Request != plan.Request || expected.Release.TokenSha256 != plan.Release.TokenSha256 ||
            !minimums.TryGetValue(package, out var minimum)) { throw Invalid(); }
        return minimum;
    }

    private static InvalidOperationException Invalid() => new("Qualified .NET package requirements are unavailable or require operator recovery.");
}
