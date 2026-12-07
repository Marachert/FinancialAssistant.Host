using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class NativeInstallationEngineTests
{
    [Fact]
    public async Task DisabledServiceRegistrationPrecedesProtectedConfigurationAndMigrations()
    {
        var target = new Target(); await target.Run();
        Assert.Equal(new[] { NativeInstallationStep.Dependencies, NativeInstallationStep.ApplicationFiles,
            NativeInstallationStep.ServiceRegistration, NativeInstallationStep.ProtectedConfiguration,
            NativeInstallationStep.OwnedMigrations, NativeInstallationStep.HealthVerification }, target.Applied);
    }

    [Fact]
    public async Task PreparationExecutesFixedStepsWithDurableIntentAndNeverActivatesServices()
    {
        var target = new Target();
        Assert.Equal(NativeInstallationOutcome.Prepared, await target.Run());
        Assert.Equal(Enum.GetValues<NativeInstallationStep>(), target.Applied);
        Assert.Equal(6, target.Journal!.CompletedSteps); Assert.False(target.Journal.StepPending);
        Assert.Equal(1, target.Disposals);
        Assert.DoesNotContain(typeof(INativeInstallationSession).GetMethods(), method => method.Name.Contains("Activate", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task CrashAfterMutationResumesByInspectingWithoutRepeatingTheAppliedStep(int index)
    {
        var target = new Target { FailAfterStep = index };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        Assert.Null(error.InnerException); Assert.DoesNotContain("private-diagnostic", error.ToString());
        Assert.True(target.Journal!.StepPending); Assert.Equal(index, target.Journal.CompletedSteps);
        target.FailAfterStep = null;
        Assert.Equal(NativeInstallationOutcome.Prepared, await target.Run());
        Assert.Equal(Enum.GetValues<NativeInstallationStep>(), target.Applied); Assert.Equal(2, target.Disposals);
    }

    [Fact]
    public async Task UnknownPendingOutcomeIsPreservedAndNeverRetried()
    {
        var target = new Target { FailAfterStep = 1 };
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        var journal = target.Journal; target.Unknown = true; target.FailAfterStep = null;
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        Assert.Equal(journal, target.Journal); Assert.Equal(2, target.Applied.Count);
    }

    [Fact]
    public async Task RebootPausesAndResumesOnlyAfterActualResourcesReportApplied()
    {
        var target = new Target { Reboot = true };
        Assert.Equal(NativeInstallationOutcome.RebootRequired, await target.Run());
        Assert.True(target.Journal!.RebootRequired); Assert.Single(target.Applied);
        Assert.Equal(NativeInstallationOutcome.RebootRequired, await target.Run()); Assert.Single(target.Applied);
        target.Reboot = false;
        Assert.Equal(NativeInstallationOutcome.Prepared, await target.Run()); Assert.Equal(6, target.Applied.Count);
    }

    [Fact]
    public async Task ForeignJournalCannotBeAdoptedOrOverwritten()
    {
        var target = new Target();
        target.Journal = new(Guid.NewGuid(), target.Request.OperationId, target.Request.ApprovedPlanSha256, 0, false, false);
        var original = target.Journal; await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        Assert.Equal(original, target.Journal); Assert.Empty(target.Applied); Assert.Equal(0, target.Writes);
    }

    [Fact]
    public async Task InvalidRequestAndPreCancellationCannotAcquireTheTarget()
    {
        var target = new Target(); var engine = new NativeInstallationEngine();
        await Assert.ThrowsAsync<InvalidOperationException>(() => engine.PrepareAsync(target.Request with { ApprovedPlanSha256 = "invalid" }, target));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => engine.PrepareAsync(target.Request, target, new CancellationToken(true)));
        Assert.Equal(0, target.Acquisitions);
    }

    [Fact]
    public async Task FailedJournalReadbackPreventsAnyMachineStep()
    {
        var target = new Target { IgnoreWrites = true };
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run); Assert.Empty(target.Applied);
    }

    [Fact]
    public async Task MissingApprovalPreventsJournalAndMachineMutation()
    {
        var target = new Target { Approved = false };
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run); Assert.Equal(0, target.Writes); Assert.Empty(target.Applied);
    }

    [Theory]
    [InlineData("operation")]
    [InlineData("digest")]
    [InlineData("negative")]
    [InlineData("overflow")]
    [InlineData("complete-pending")]
    [InlineData("reboot-without-intent")]
    public async Task InvalidExistingJournalIsRefusedBeforeAnyWrite(string mutation)
    {
        var target = new Target(); var request = target.Request;
        var initial = new NativeInstallationJournal(request.InstallationId, request.OperationId, request.ApprovedPlanSha256, 0, false, false);
        target.Journal = mutation switch
        {
            "operation" => initial with { OperationId = Guid.NewGuid() },
            "digest" => initial with { ApprovedPlanSha256 = new string('B', 64) },
            "negative" => initial with { CompletedSteps = -1 },
            "overflow" => initial with { CompletedSteps = 7 },
            "complete-pending" => initial with { CompletedSteps = 6, StepPending = true },
            "reboot-without-intent" => initial with { RebootRequired = true },
            _ => throw new InvalidOperationException()
        };
        var before = target.Journal; await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        Assert.Equal(before, target.Journal); Assert.Equal(0, target.Writes); Assert.Empty(target.Applied);
    }

    [Fact]
    public async Task CompletedOperationRevalidatesResourcesWithoutRepeatingMachineChanges()
    {
        var target = new Target(); await target.Run(); var writes = target.Writes;
        Assert.Equal(NativeInstallationOutcome.Prepared, await target.Run());
        Assert.Equal(6, target.Applied.Count); Assert.Equal(writes, target.Writes);
        target.MissingStep = NativeInstallationStep.ApplicationFiles;
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        Assert.Equal(6, target.Applied.Count); Assert.Equal(writes, target.Writes);
    }

    [Theory]
    [InlineData("write:2")]
    [InlineData("applied")]
    [InlineData("verify:3")]
    public async Task CancellationPreservesIntentAndResumeDoesNotRepeatAnAppliedChange(string phase)
    {
        using var cancelled = new CancellationTokenSource();
        var target = new Target { Token = cancelled.Token };
        target.Hook = value => { if (value == phase) { cancelled.Cancel(); } };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(target.Run);
        Assert.True(target.Journal!.StepPending); Assert.Equal(0, target.Journal.CompletedSteps);
        Assert.Equal(phase == "applied" ? 1 : 0, target.Applied.Count); Assert.Equal(1, target.Disposals);
        target.Token = default; target.Hook = null;
        Assert.Equal(NativeInstallationOutcome.Prepared, await target.Run()); Assert.Equal(6, target.Applied.Count);
    }

    [Fact]
    public async Task FailedIntentWritePreventsTheMachineChange()
    {
        var target = new Target { Hook = phase => { if (phase == "write:2") { throw new IOException("private-diagnostic"); } } };
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run); Assert.Empty(target.Applied); Assert.Equal(1, target.Disposals);
    }

    [Fact]
    public async Task CancellationDuringFinalVerificationCannotReturnPrepared()
    {
        using var cancellation = new CancellationTokenSource();
        var target = new Target { Token = cancellation.Token };
        target.Hook = phase => { if (phase == "verify:14") { cancellation.Cancel(); } };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(target.Run);
        Assert.Equal(6, target.Journal!.CompletedSteps); Assert.Equal(1, target.Disposals);
    }

    [Fact]
    public async Task UnconfirmedMachineEffectCannotBecomeACompletedCheckpoint()
    {
        var target = new Target { UnconfirmedStep = NativeInstallationStep.Dependencies };
        await Assert.ThrowsAsync<InvalidOperationException>(target.Run);
        Assert.Single(target.Applied); Assert.True(target.Journal!.StepPending); Assert.Equal(0, target.Journal.CompletedSteps);
    }

    [Fact]
    public async Task ForeignCancellationIsNotReportedAsTheCallersCancellation()
    {
        var target = new Target { Hook = _ => throw new OperationCanceledException(new CancellationToken(true)) };
        var error = await Assert.ThrowsAsync<InvalidOperationException>(target.Run); Assert.Null(error.InnerException);
    }

    private sealed class Target : INativeInstallationTarget, INativeInstallationSession
    {
        public NativeInstallationRequest Request { get; } = new(Guid.NewGuid(), Guid.NewGuid(), new string('A', 64));
        public NativeInstallationJournal? Journal { get; set; }
        public List<NativeInstallationStep> Applied { get; } = [];
        public int? FailAfterStep { get; set; }
        public bool Unknown { get; set; }
        public bool Reboot { get; set; }
        public bool IgnoreWrites { get; init; }
        public bool Approved { get; init; } = true;
        public CancellationToken Token { get; set; }
        public Action<string>? Hook { get; set; }
        public NativeInstallationStep? MissingStep { get; set; }
        public NativeInstallationStep? UnconfirmedStep { get; init; }
        public int Writes { get; private set; }
        public int Acquisitions { get; private set; }
        public int Disposals { get; private set; }
        private int verifications;
        public Task<NativeInstallationOutcome> Run() => new NativeInstallationEngine().PrepareAsync(Request, this, Token);
        public ValueTask<INativeInstallationSession> AcquireAsync(NativeInstallationRequest request, CancellationToken token)
        { Acquisitions++; return ValueTask.FromResult<INativeInstallationSession>(this); }
        public ValueTask VerifyAsync(CancellationToken token)
        { Hook?.Invoke("verify:" + ++verifications); if (!Approved) { throw new InvalidOperationException("private-diagnostic"); } return ValueTask.CompletedTask; }
        public ValueTask<NativeInstallationJournal?> ReadJournalAsync(CancellationToken token) => ValueTask.FromResult(Journal);
        public ValueTask WriteJournalAsync(NativeInstallationJournal journal, CancellationToken token)
        { Writes++; if (!IgnoreWrites) { Journal = journal; } Hook?.Invoke("write:" + Writes); return ValueTask.CompletedTask; }
        public ValueTask<NativeInstallationObservation> InspectAsync(NativeInstallationStep step, CancellationToken token) => ValueTask.FromResult(
            Unknown || step == UnconfirmedStep && Applied.Contains(step) ? NativeInstallationObservation.Unknown : Applied.Contains(step) && step != MissingStep
                ? Reboot && step == NativeInstallationStep.Dependencies ? NativeInstallationObservation.RebootRequired : NativeInstallationObservation.Applied
                : NativeInstallationObservation.NotApplied);
        public ValueTask ApplyAsync(NativeInstallationStep step, CancellationToken token)
        {
            Assert.True(Journal!.StepPending); Assert.Equal((int)step, Journal.CompletedSteps); Applied.Add(step);
            Hook?.Invoke("applied");
            if ((int)step == FailAfterStep) { throw new IOException("private-diagnostic"); }
            return ValueTask.CompletedTask;
        }
        public ValueTask DisposeAsync() { Disposals++; return ValueTask.CompletedTask; }
    }
}
