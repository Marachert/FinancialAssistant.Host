using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FinancialAssistant.Shared.Hosting;
using FinancialAssistant.Shared.NativeFiles;

namespace FinancialAssistant.Installer.Engine;

internal sealed class DisabledNativeService
{
    internal const uint OwnProcess = 0x10, Disabled = 4, NormalError = 1, Stopped = 1;
    private DisabledNativeService(NativeServicePlan source, Guid operationId)
    {
        Name = source.ServiceName;
        Account = source.ServiceAccount;
        Command = "\"" + source.ExecutablePath + "\" " + source.Arguments;
        DisplayName = $"{Name} [{operationId:N}]";
        ReceiptName = Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes("native-service-registration-v1:" + Name))) + ".object";
    }
    internal string Name { get; }
    internal string Account { get; }
    internal string Command { get; }
    internal string DisplayName { get; }
    internal string ReceiptName { get; }

    internal static DisabledNativeService Create(NativeApprovedInstallationPlan plan, string serviceId)
    {
        var service = NativeServiceCatalog.Get(serviceId);
        return new(NativeServicePlan.Create(service.Id, plan.Release.ReleaseId, plan.Request.InstallationId.ToString("D"),
            service.ExecutableName, []), plan.Request.OperationId);
    }

    internal bool MatchesConfiguration(NativeServiceReadFacts? facts) => facts is not null &&
        facts.ServiceType == OwnProcess && facts.StartType == Disabled && facts.ErrorControl == NormalError &&
        facts.BinaryCommand.Equals(Command, StringComparison.OrdinalIgnoreCase) &&
        facts.Account.Equals(Account, StringComparison.OrdinalIgnoreCase) && !facts.HasDependencies && !facts.HasLoadGroup;

    internal bool MatchesStoppedRegistration(NativeServiceReadFacts? facts) => facts is not null &&
        facts.State == Stopped && facts.DisplayName == DisplayName && facts.BinaryCommand == Command && MatchesConfiguration(facts);
}

internal interface INativeServiceRegistration : INativeServiceReader
{
    NativeServiceReadFacts CreateDisabled(DisabledNativeService service);
}

internal static class WindowsNativeServiceRegistration
{
    private const int MaxReceiptBytes = 2048;

    internal static async Task<NativeInstallationObservation> InspectAsync(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts,
        TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native registration requires Windows."); }
        NativeBundleArchive.Check(plan.Release, clock, token);
        using var reader = new WindowsNativeServiceReader();
        return await InspectCoreAsync(plan, receipts, reader, clock, token);
    }

    internal static async Task<NativeInstallationObservation> InspectCoreAsync(NativeApprovedInstallationPlan plan,
        ProtectedDirectory receipts, INativeServiceReader scm, TimeProvider? clock = null, CancellationToken token = default)
    {
        try
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            var roster = ReadRoster(plan, receipts);
            var complete = true;
            foreach (var service in roster.Services)
            {
                if (await ReadReceiptAsync(plan, receipts, scm, service, clock, token) != Receipt.Complete) { complete = false; }
            }
            NativeBundleArchive.Check(plan.Release, clock, token);
            return complete ? NativeInstallationObservation.Applied : NativeInstallationObservation.NotApplied;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { return NativeInstallationObservation.Unknown; }
    }

    // The trusted session must own the dedicated receipt directory lease and keep verified application files pinned.
    // The gate rechecks operator consent, exact plan, ownership and file trust, not just elevation.
    internal static async Task RegisterAsync(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts, NativeApplicationPublication publication,
        Func<CancellationToken, ValueTask> verifyAuthorizedTarget, TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native registration requires Windows."); }
        publication.CheckRegistrationBinding(plan, clock, token);
        using var scm = new WindowsRegistration();
        await RegisterCoreAsync(plan, receipts, scm, async cancellation =>
        {
            await verifyAuthorizedTarget(cancellation);
            publication.CheckRegistrationBinding(plan, clock, cancellation);
        }, clock, token);
    }

    internal static async Task RegisterCoreAsync(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts,
        INativeServiceRegistration scm, Func<CancellationToken, ValueTask> verifyAuthorizedTarget,
        TimeProvider? clock = null, CancellationToken token = default)
    {
        try
        {
            await Verify();
            var (entries, files) = ReadRoster(plan, receipts);

            // A conflict anywhere in the roster blocks all new registrations.
            foreach (var service in entries) { _ = await Inspect(service, token); }
            foreach (var name in files.Where(name => name.EndsWith(".tmp", StringComparison.Ordinal)))
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                receipts.DeleteTemporary(name);
            }
            foreach (var service in entries)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                var receipt = await Inspect(service, token);
                if (receipt == Receipt.Complete) { continue; }
                if (receipt == Receipt.None) { await Save(service, Receipt.Intent, replace: false, token); }

                await Verify();
                if (await Inspect(service, token) != Receipt.Intent) { throw Invalid(); }
                NativeBundleArchive.Check(plan.Release, clock, token);
                var created = scm.CreateDisabled(service);
                if (!service.MatchesStoppedRegistration(created)) { throw Invalid(); }

                // Finish recording a successful native effect even if cancellation arrived during the Win32 call.
                await Save(service, Receipt.Complete, replace: true, CancellationToken.None);
                NativeBundleArchive.Check(plan.Release, clock, token);
            }
            await Verify();
            foreach (var service in entries)
            {
                if (await Inspect(service, token) != Receipt.Complete) { throw Invalid(); }
            }
            NativeBundleArchive.Check(plan.Release, clock, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw Invalid(); }

        async ValueTask Verify()
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            await verifyAuthorizedTarget(token);
            NativeBundleArchive.Check(plan.Release, clock, token);
        }

        ValueTask<Receipt> Inspect(DisabledNativeService service, CancellationToken cancellation) =>
            ReadReceiptAsync(plan, receipts, scm, service, clock, cancellation);

        async ValueTask Save(DisabledNativeService service, Receipt state, bool replace, CancellationToken cancellation)
        {
            var bytes = Encode(plan, service, state);
            await receipts.WriteAsync(service.ReceiptName, bytes, replace, cancellation);
            var actual = await receipts.ReadAsync(service.ReceiptName, MaxReceiptBytes, cancellation);
            if (actual is null || !actual.AsSpan().SequenceEqual(bytes)) { throw Invalid(); }
        }
    }

    private static (DisabledNativeService[] Services, IReadOnlyList<string> Files) ReadRoster(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts)
    {
        var entries = NativeServiceCatalog.Services.Select(service => DisabledNativeService.Create(plan, service.Id)).ToArray();
        var allowed = entries.Select(service => service.ReceiptName).ToHashSet(StringComparer.Ordinal);
        var files = receipts.ListFiles();
        if (files.Any(name => !allowed.Contains(name) && !name.EndsWith(".tmp", StringComparison.Ordinal))) { throw Invalid(); }
        return (entries, files);
    }

    private static async ValueTask<Receipt> ReadReceiptAsync(NativeApprovedInstallationPlan plan, ProtectedDirectory receipts,
        INativeServiceReader scm, DisabledNativeService service, TimeProvider? clock, CancellationToken token)
    {
        NativeBundleArchive.Check(plan.Release, clock, token);
        var bytes = await receipts.ReadAsync(service.ReceiptName, MaxReceiptBytes, token);
        var state = bytes is null ? Receipt.None :
            bytes.AsSpan().SequenceEqual(Encode(plan, service, Receipt.Intent)) ? Receipt.Intent :
            bytes.AsSpan().SequenceEqual(Encode(plan, service, Receipt.Complete)) ? Receipt.Complete : throw Invalid();
        var facts = scm.Read(service.Name);
        NativeBundleArchive.Check(plan.Release, clock, token);
        if (state == Receipt.Complete ? !service.MatchesStoppedRegistration(facts) : facts is not null) { throw Invalid(); }
        return state;
    }

    private static byte[] Encode(NativeApprovedInstallationPlan plan, DisabledNativeService service, Receipt state) => JsonSerializer.SerializeToUtf8Bytes(new
    {
        SchemaVersion = 1,
        plan.Request.InstallationId,
        plan.Request.OperationId,
        plan.Request.ApprovedPlanSha256,
        plan.Release.TokenSha256,
        ServiceName = service.Name,
        Complete = state == Receipt.Complete
    });

    private enum Receipt { None, Intent, Complete }
    private static InvalidOperationException Invalid() => new("Native service registration is unavailable or requires operator recovery.");

    private sealed class WindowsRegistration : INativeServiceRegistration, IDisposable
    {
        private readonly WindowsNativeServiceReader reader = new();
        public NativeServiceReadFacts? Read(string serviceName) => reader.Read(serviceName);

        public NativeServiceReadFacts CreateDisabled(DisabledNativeService service)
        {
            const uint createService = 0x0002;
            using var manager = WindowsNativeServiceReader.OpenManager(createService);
            using var created = CreateServiceW(manager, service.Name, service.DisplayName, WindowsNativeServiceReader.ServiceAccess,
                DisabledNativeService.OwnProcess, DisabledNativeService.Disabled, DisabledNativeService.NormalError,
                service.Command, null, IntPtr.Zero, null, service.Account, null);
            if (created.IsInvalid) { throw Invalid(); }
            return WindowsNativeServiceReader.ReadHandle(created);
        }

        public void Dispose() => reader.Dispose();

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
        private static extern WindowsNativeServiceReader.ServiceHandle CreateServiceW(WindowsNativeServiceReader.ServiceHandle manager,
            string name, string displayName, uint desiredAccess, uint serviceType, uint startType, uint errorControl,
            string binaryPath, string? loadGroup, IntPtr tagId, string? dependencies, string account, string? password);
    }
}
