namespace FinancialAssistant.Installer.Engine;

public enum NativeInstallationStep { Dependencies = 0, ApplicationFiles = 1, ServiceRegistration = 2, ProtectedConfiguration = 3, OwnedMigrations = 4, HealthVerification = 5 }
public enum NativeInstallationObservation { NotApplied, Applied, RebootRequired, Unknown }
public enum NativeInstallationOutcome { Prepared, RebootRequired }

// The digest binds the separately qualified release lock AND the exact operator-approved change plan.
public sealed record NativeInstallationRequest(Guid InstallationId, Guid OperationId, string ApprovedPlanSha256);
public sealed record NativeInstallationJournal(Guid InstallationId, Guid OperationId, string ApprovedPlanSha256,
    int CompletedSteps, bool StepPending, bool RebootRequired);

public interface INativeInstallationTarget
{
    // Authenticate elevation/caller, approve the qualified release and reserve only this owned installation.
    // Own a single exclusive installation lock until the session is disposed. Never accept arbitrary commands.
    ValueTask<INativeInstallationSession> AcquireAsync(NativeInstallationRequest request, CancellationToken token);
}

public interface INativeInstallationSession : IAsyncDisposable
{
    // Revalidate approval, ownership, supported host/resources, zero spend and the no-activation barrier.
    ValueTask VerifyAsync(CancellationToken token);
    ValueTask<NativeInstallationJournal?> ReadJournalAsync(CancellationToken token);
    // Atomic, protected, durable replacement and readback; only these non-secret fields may be persisted.
    ValueTask WriteJournalAsync(NativeInstallationJournal journal, CancellationToken token);
    // Inspect actual owned resources, not a cached/echoed journal. NotApplied means safe to apply;
    // an uncertain partial effect is Unknown, never permission to rerun a destructive action.
    ValueTask<NativeInstallationObservation> InspectAsync(NativeInstallationStep step, CancellationToken token);
    // Register application services disabled/stopped before assigning their configuration ACLs; never start them here.
    ValueTask ApplyAsync(NativeInstallationStep step, CancellationToken token);
}

public sealed class NativeInstallationEngine
{
    private static readonly NativeInstallationStep[] Steps = Enum.GetValues<NativeInstallationStep>();

    public async Task<NativeInstallationOutcome> PrepareAsync(NativeInstallationRequest request,
        INativeInstallationTarget target, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(request); ArgumentNullException.ThrowIfNull(target);
        ValidateRequest(request);
        try
        {
            token.ThrowIfCancellationRequested();
            await using var session = await target.AcquireAsync(request with { }, token) ?? throw Invalid();
            token.ThrowIfCancellationRequested(); await session.VerifyAsync(token);
            var journal = await session.ReadJournalAsync(token);
            if (journal is null)
            {
                journal = new(request.InstallationId, request.OperationId, request.ApprovedPlanSha256, 0, false, false);
                await Save(session, journal, token);
            }
            ValidateJournal(journal, request);
            // Recheck every completed step; a durable checkpoint does not prove resources remain intact.
            for (var index = 0; index < journal.CompletedSteps; index++)
            {
                token.ThrowIfCancellationRequested(); await session.VerifyAsync(token);
                if (await session.InspectAsync(Steps[index], token) != NativeInstallationObservation.Applied) { throw Invalid(); }
            }
            while (journal.CompletedSteps < Steps.Length)
            {
                token.ThrowIfCancellationRequested(); await session.VerifyAsync(token);
                var step = Steps[journal.CompletedSteps];
                var observed = await session.InspectAsync(step, token);
                if (observed == NativeInstallationObservation.RebootRequired)
                {
                    journal = journal with { StepPending = true, RebootRequired = true };
                    await Save(session, journal, token); return NativeInstallationOutcome.RebootRequired;
                }
                if (observed == NativeInstallationObservation.NotApplied)
                {
                    journal = journal with { StepPending = true, RebootRequired = false };
                    await Save(session, journal, token);
                    token.ThrowIfCancellationRequested(); await session.VerifyAsync(token);
                    token.ThrowIfCancellationRequested();
                    await session.ApplyAsync(step, token);
                    token.ThrowIfCancellationRequested();
                    observed = await session.InspectAsync(step, token);
                    if (observed == NativeInstallationObservation.RebootRequired)
                    {
                        journal = journal with { RebootRequired = true };
                        await Save(session, journal, token); return NativeInstallationOutcome.RebootRequired;
                    }
                }
                if (observed != NativeInstallationObservation.Applied) { throw Invalid(); }
                journal = journal with { CompletedSteps = journal.CompletedSteps + 1, StepPending = false, RebootRequired = false };
                await Save(session, journal, token);
            }
            token.ThrowIfCancellationRequested(); await session.VerifyAsync(token);
            token.ThrowIfCancellationRequested();
            return NativeInstallationOutcome.Prepared;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }
    }

    private static async ValueTask Save(INativeInstallationSession session, NativeInstallationJournal journal, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        await session.WriteJournalAsync(journal, token);
        token.ThrowIfCancellationRequested();
        var persisted = await session.ReadJournalAsync(token);
        token.ThrowIfCancellationRequested();
        if (persisted != journal) { throw Invalid(); }
    }

    internal static void ValidateRequest(NativeInstallationRequest request)
    {
        if (request.InstallationId == Guid.Empty || request.OperationId == Guid.Empty ||
            request.ApprovedPlanSha256 is not { Length: 64 } ||
            !request.ApprovedPlanSha256.All(value => value is >= 'A' and <= 'F' or >= '0' and <= '9'))
        { throw Invalid(); }
    }

    internal static void ValidateJournal(NativeInstallationJournal journal, NativeInstallationRequest request)
    {
        if (journal.InstallationId != request.InstallationId || journal.OperationId != request.OperationId ||
            journal.ApprovedPlanSha256 != request.ApprovedPlanSha256 || journal.CompletedSteps < 0 || journal.CompletedSteps > Steps.Length ||
            journal.RebootRequired && !journal.StepPending || journal.CompletedSteps == Steps.Length && (journal.StepPending || journal.RebootRequired))
        { throw Invalid(); }
    }

    private static InvalidOperationException Invalid() => new("Native installation preparation is unavailable or requires operator recovery.");
}
