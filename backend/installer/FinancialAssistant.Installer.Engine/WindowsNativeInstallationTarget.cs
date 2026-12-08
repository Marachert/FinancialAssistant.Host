using System.Runtime.Versioning;
using System.Security.Principal;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

// Trusted host adapters for the four remaining steps, never commands or status supplied by the wizard.
internal interface INativeInstallationLifecycle
{
    ValueTask<NativeInstallationObservation> InspectAsync(NativeInstallationRequest request, NativeInstallationStep step, CancellationToken token);
    ValueTask ApplyAsync(NativeInstallationRequest request, NativeInstallationStep step, CancellationToken token);
}

internal sealed class WindowsNativeInstallationTarget(NativeApprovedInstallationPlan plan, WindowsNativeApplicationPayloads payloads,
    string journalRoot, string receiptsRoot, string operatorSid, Func<NativeInstallationRequest, CancellationToken, ValueTask> verifyConsentAndTarget,
    INativeInstallationLifecycle lifecycle, TimeProvider? clock = null) : INativeInstallationTarget
{
    // Only an authenticated elevated bootstrap can construct this target. It must validate these owned roots
    // and the actual host, exact operator approval, dependencies and zero-spend policy in the live gate.
    public async ValueTask<INativeInstallationSession> AcquireAsync(NativeInstallationRequest request, CancellationToken token)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native installation requires Windows."); }
        NativeInstallationEngine.ValidateRequest(request);
        if (request != plan.Request || !payloads.Matches(plan)) { throw Invalid(); }
        await VerifyAsync(token);
        WindowsNativeInstallationJournal? journal = null;
        ProtectedDirectory? receipts = null;
        try
        {
            // Keep the installation journal lease outermost and hold it until all other handles are released.
            journal = new WindowsNativeInstallationJournal(journalRoot, operatorSid, request);
            receipts = new ProtectedDirectory(receiptsRoot, operatorSid, maximumFiles: 64);
            await VerifyAsync(token);
            return new Session(this, journal, receipts);
        }
        catch
        {
            try { receipts?.Dispose(); } finally { journal?.Dispose(); }
            throw;
        }
    }

    private async ValueTask VerifyAsync(CancellationToken token)
    {
        NativeBundleArchive.Check(plan.Release, clock, token);
        EnsureElevatedIdentity(operatorSid);
        _ = WindowsNativeHostCompatibility.RequireLocalTarget(plan.Release.Targets);
        await verifyConsentAndTarget(plan.Request, token);
        NativeBundleArchive.Check(plan.Release, clock, token);
        EnsureElevatedIdentity(operatorSid);
    }

    private static void EnsureElevatedIdentity(string operatorSid)
    {
        if (!OperatingSystem.IsWindows()) { throw Invalid(); }
        using var impersonation = WindowsIdentity.GetCurrent(ifImpersonating: true);
        if (impersonation is not null) { throw Invalid(); }
        using var identity = WindowsIdentity.GetCurrent();
        if (identity.User?.Value != operatorSid || !new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) { throw Invalid(); }
    }

    private ValueTask<NativeInstallationObservation> InspectLifecycleAsync(NativeInstallationStep step, CancellationToken token) =>
        lifecycle.InspectAsync(plan.Request, step, token);

    private ValueTask ApplyLifecycleAsync(NativeInstallationStep step, CancellationToken token) =>
        lifecycle.ApplyAsync(plan.Request, step, token);

    [SupportedOSPlatform("windows")]
    private sealed class Session(WindowsNativeInstallationTarget owner, WindowsNativeInstallationJournal journal, ProtectedDirectory receipts)
        : INativeInstallationSession
    {
        private NativeApplicationPublication? publication;
        private bool disposed;

        public ValueTask VerifyAsync(CancellationToken token)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            return owner.VerifyAsync(token);
        }

        public async ValueTask<NativeInstallationJournal?> ReadJournalAsync(CancellationToken token)
        {
            await VerifyAsync(token);
            return await journal.ReadAsync(token);
        }

        public async ValueTask WriteJournalAsync(NativeInstallationJournal state, CancellationToken token)
        {
            await VerifyAsync(token);
            await journal.WriteAsync(state, token);
        }

        public async ValueTask<NativeInstallationObservation> InspectAsync(NativeInstallationStep step, CancellationToken token)
        {
            await VerifyAsync(token);
            NativeInstallationObservation result;
            switch (step)
            {
                case NativeInstallationStep.ApplicationFiles:
                    ReleasePublication();
                    publication = await WindowsNativeApplicationPublisher.InspectAsync(owner.Payloads, owner.Plan, VerifyAsync, owner.Clock, token);
                    result = publication is null ? NativeInstallationObservation.NotApplied : NativeInstallationObservation.Applied;
                    break;
                case NativeInstallationStep.ServiceRegistration:
                    CheckPublication(token);
                    result = await WindowsNativeServiceRegistration.InspectAsync(owner.Plan, receipts, owner.Clock, token);
                    break;
                case NativeInstallationStep.Dependencies:
                    result = WindowsNativeDotnetPrerequisites.Confirm(await owner.InspectLifecycleAsync(step, token), owner.Plan.Release.RuntimeTarget, token);
                    break;
                case NativeInstallationStep.ProtectedConfiguration:
                case NativeInstallationStep.OwnedMigrations:
                case NativeInstallationStep.HealthVerification:
                    result = await owner.InspectLifecycleAsync(step, token);
                    break;
                default: throw Invalid();
            }
            await VerifyAsync(token);
            return result;
        }

        public async ValueTask ApplyAsync(NativeInstallationStep step, CancellationToken token)
        {
            await VerifyAsync(token);
            var state = await journal.ReadAsync(token);
            if (state is null || !state.StepPending || state.RebootRequired || state.CompletedSteps != (int)step) { throw Invalid(); }
            if (step != NativeInstallationStep.Dependencies &&
                !WindowsNativeDotnetPrerequisites.IsPresent(owner.Plan.Release.RuntimeTarget, token)) { throw Invalid(); }
            switch (step)
            {
                case NativeInstallationStep.ApplicationFiles:
                    ReleasePublication();
                    // The engine observes the independently verified final tree immediately after apply.
                    using (await WindowsNativeApplicationPublisher.PublishAsync(owner.Payloads, owner.Plan, VerifyAsync, owner.Clock, token)) { }
                    break;
                case NativeInstallationStep.ServiceRegistration:
                    CheckPublication(token);
                    await WindowsNativeServiceRegistration.RegisterAsync(owner.Plan, receipts, publication!, VerifyAsync, owner.Clock, token);
                    break;
                case NativeInstallationStep.Dependencies:
                case NativeInstallationStep.ProtectedConfiguration:
                case NativeInstallationStep.OwnedMigrations:
                case NativeInstallationStep.HealthVerification:
                    await owner.ApplyLifecycleAsync(step, token);
                    break;
                default: throw Invalid();
            }
            await VerifyAsync(token);
        }

        private void CheckPublication(CancellationToken token) =>
            (publication ?? throw Invalid()).CheckRegistrationBinding(owner.Plan, owner.Clock, token);

        private void ReleasePublication()
        {
            var held = publication;
            publication = null;
            held?.Dispose();
        }

        public ValueTask DisposeAsync()
        {
            if (disposed) { return ValueTask.CompletedTask; }
            disposed = true;
            try { ReleasePublication(); }
            finally { try { receipts.Dispose(); } finally { journal.Dispose(); } }
            return ValueTask.CompletedTask;
        }
    }

    private NativeApprovedInstallationPlan Plan => plan;
    private WindowsNativeApplicationPayloads Payloads => payloads;
    private TimeProvider? Clock => clock;
    private static InvalidOperationException Invalid() => new("Native installation session is unavailable or requires operator recovery.");
}
