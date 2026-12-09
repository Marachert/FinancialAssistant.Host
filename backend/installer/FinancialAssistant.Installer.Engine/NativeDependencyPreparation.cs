namespace FinancialAssistant.Installer.Engine;

internal sealed class NativeDependencyPreparation(
    Func<CancellationToken, ValueTask<NativeInstallationObservation>> inspectRuntime,
    Func<CancellationToken, ValueTask<NativeInstallationObservation>> applyRuntime,
    Func<CancellationToken, ValueTask<NativeInstallationObservation>> inspectRemaining,
    Func<CancellationToken, ValueTask> applyRemaining,
    Func<CancellationToken, ValueTask> verify)
{
    internal async ValueTask<NativeInstallationObservation> InspectAsync(CancellationToken token) => (await ReadAsync(token)).Result;

    internal async ValueTask ApplyAsync(CancellationToken token)
    {
        await VerifyAsync(token);
        var current = await ReadAsync(token);
        if (current.Result is NativeInstallationObservation.Applied or NativeInstallationObservation.RebootRequired) { return; }
        if (current.Result == NativeInstallationObservation.Unknown) { throw Invalid(); }
        if (current.Runtime == NativeInstallationObservation.NotApplied)
        {
            await VerifyAsync(token);
            var result = await applyRuntime(token);
            token.ThrowIfCancellationRequested();
            if (result == NativeInstallationObservation.RebootRequired) { return; }
            if (result != NativeInstallationObservation.Applied) { throw Invalid(); }
        }

        // The remaining adapter may only mutate after a fresh, independently observed .NET success.
        await VerifyAsync(token);
        current = await ReadAsync(token);
        if (current.Result == NativeInstallationObservation.RebootRequired) { return; }
        if (current.Runtime != NativeInstallationObservation.Applied || current.Result == NativeInstallationObservation.Unknown)
        { throw Invalid(); }
        if (current.Result == NativeInstallationObservation.NotApplied)
        {
            await VerifyAsync(token);
            await applyRemaining(token);
            token.ThrowIfCancellationRequested();
        }
    }

    private async ValueTask<(NativeInstallationObservation Runtime, NativeInstallationObservation Result)> ReadAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var runtime = await inspectRuntime(token);
        token.ThrowIfCancellationRequested();
        if (runtime == NativeInstallationObservation.RebootRequired) { return (runtime, runtime); }
        if (runtime is not (NativeInstallationObservation.Applied or NativeInstallationObservation.NotApplied))
        { return (runtime, NativeInstallationObservation.Unknown); }
        var remaining = await inspectRemaining(token);
        token.ThrowIfCancellationRequested();
        return (runtime, remaining switch
        {
            NativeInstallationObservation.Applied => runtime,
            NativeInstallationObservation.NotApplied => remaining,
            NativeInstallationObservation.RebootRequired => remaining,
            _ => NativeInstallationObservation.Unknown
        });
    }

    private async ValueTask VerifyAsync(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        await verify(token);
        token.ThrowIfCancellationRequested();
    }

    private static InvalidOperationException Invalid() => new("Native dependencies require operator recovery or verification.");
}
