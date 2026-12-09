using Xunit;

namespace FinancialAssistant.Installer.Engine.Tests;

public sealed class NativeDependencyPreparationTests
{
    [Fact]
    public async Task BothPartsMustBeVerifiedAndApplyInDependencyOrder()
    {
        var fixture = new Fixture();
        var step = fixture.Create();
        Assert.Equal(NativeInstallationObservation.NotApplied, await step.InspectAsync(default));
        Assert.Empty(fixture.Actions);
        await step.ApplyAsync(default);
        Assert.Equal(new[] { "runtime", "remaining" }, fixture.Actions);
        Assert.Equal(NativeInstallationObservation.Applied, await step.InspectAsync(default));
        await step.ApplyAsync(default);
        Assert.Equal(2, fixture.Actions.Count);
    }

    [Theory]
    [InlineData(NativeInstallationObservation.Unknown, NativeInstallationObservation.NotApplied, NativeInstallationObservation.Unknown)]
    [InlineData(NativeInstallationObservation.NotApplied, NativeInstallationObservation.Unknown, NativeInstallationObservation.Unknown)]
    [InlineData(NativeInstallationObservation.NotApplied, NativeInstallationObservation.RebootRequired, NativeInstallationObservation.RebootRequired)]
    [InlineData(NativeInstallationObservation.RebootRequired, NativeInstallationObservation.Unknown, NativeInstallationObservation.RebootRequired)]
    [InlineData((NativeInstallationObservation)99, NativeInstallationObservation.Applied, NativeInstallationObservation.Unknown)]
    public async Task UnknownAndRebootStatesNeverApplyEitherPart(NativeInstallationObservation runtime, NativeInstallationObservation remaining,
        NativeInstallationObservation expected)
    {
        var fixture = new Fixture { Runtime = runtime, Remaining = remaining };
        var step = fixture.Create();
        Assert.Equal(expected, await step.InspectAsync(default));
        if (expected == NativeInstallationObservation.Unknown)
        { await Assert.ThrowsAsync<InvalidOperationException>(() => step.ApplyAsync(default).AsTask()); }
        else { await step.ApplyAsync(default); }
        Assert.Empty(fixture.Actions);
    }

    [Fact]
    public async Task RuntimeRebootPausesRemainingWorkAndResumeDoesNotRepeatRuntime()
    {
        var fixture = new Fixture { RuntimeAfterApply = NativeInstallationObservation.RebootRequired };
        var step = fixture.Create();
        await step.ApplyAsync(default);
        Assert.Equal("runtime", Assert.Single(fixture.Actions));
        Assert.Equal(NativeInstallationObservation.RebootRequired, await step.InspectAsync(default));
        await step.ApplyAsync(default);
        Assert.Single(fixture.Actions);
        fixture.Runtime = NativeInstallationObservation.Applied;
        await step.ApplyAsync(default);
        Assert.Equal(new[] { "runtime", "remaining" }, fixture.Actions);
        Assert.Equal(NativeInstallationObservation.Applied, await step.InspectAsync(default));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DoesNotTrustReportedRuntimeSuccessOrAStaleRemainingObservation(bool runtimeLost)
    {
        var fixture = new Fixture
        {
            OnRuntime = f =>
            {
                if (runtimeLost) { f.Runtime = NativeInstallationObservation.NotApplied; }
                else { f.Remaining = NativeInstallationObservation.Unknown; }
            }
        };
        var step = fixture.Create();
        await Assert.ThrowsAsync<InvalidOperationException>(() => step.ApplyAsync(default).AsTask());
        Assert.Equal("runtime", Assert.Single(fixture.Actions));
    }

    [Fact]
    public async Task CancellationDuringRuntimeIsNotPermissionToApplyOtherDependencies()
    {
        using var cancellation = new CancellationTokenSource();
        var fixture = new Fixture { OnRuntime = _ => cancellation.Cancel() };
        var step = fixture.Create();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => step.ApplyAsync(cancellation.Token).AsTask());
        Assert.Equal("runtime", Assert.Single(fixture.Actions));
        await step.ApplyAsync(default);
        Assert.Equal(new[] { "runtime", "remaining" }, fixture.Actions);
    }

    [Fact]
    public async Task ConsentIsRecheckedBeforeRemainingMutation()
    {
        var fixture = new Fixture { Runtime = NativeInstallationObservation.Applied };
        var verifications = 0;
        var step = fixture.Create(_ =>
        {
            if (++verifications == 3) { throw new InvalidOperationException(); }
            return ValueTask.CompletedTask;
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => step.ApplyAsync(default).AsTask());
        Assert.Empty(fixture.Actions);
    }

    private sealed class Fixture
    {
        internal NativeInstallationObservation Runtime { get; set; } = NativeInstallationObservation.NotApplied;
        internal NativeInstallationObservation Remaining { get; set; } = NativeInstallationObservation.NotApplied;
        internal NativeInstallationObservation RuntimeAfterApply { get; init; } = NativeInstallationObservation.Applied;
        internal Action<Fixture>? OnRuntime { get; init; }
        internal List<string> Actions { get; } = [];

        internal NativeDependencyPreparation Create(Func<CancellationToken, ValueTask>? verify = null) => new(
            _ => ValueTask.FromResult(Runtime),
            _ =>
            {
                Actions.Add("runtime");
                Runtime = RuntimeAfterApply;
                OnRuntime?.Invoke(this);
                return ValueTask.FromResult(RuntimeAfterApply);
            },
            _ => ValueTask.FromResult(Remaining),
            _ => { Actions.Add("remaining"); Remaining = NativeInstallationObservation.Applied; return ValueTask.CompletedTask; },
            verify ?? (_ => ValueTask.CompletedTask));
    }
}
