using System.Runtime.InteropServices;
using FinancialAssistant.Shared.Hosting;
using Microsoft.Win32.SafeHandles;

namespace FinancialAssistant.Installer.Engine;

public sealed record NativeServiceRegistrationPreviewItem(string ServiceId, string ServiceName, string ServiceAccount,
    string QuotedBinaryCommand, string StartMode, bool ExistingRegistration, bool ExistingDisabledConfigurationMatches, bool ExistingStopped)
{
    public bool OwnershipVerified => false;
    public override string ToString() => "Native service registration preview; existing configuration is not ownership evidence.";
}

public sealed class NativeServiceRegistrationPreview
{
    internal NativeServiceRegistrationPreview(NativeApprovedInstallationPlan plan, IEnumerable<NativeServiceRegistrationPreviewItem> items)
    { ApprovedPlanSha256 = plan.Request.ApprovedPlanSha256; ReleaseTokenSha256 = plan.Release.TokenSha256; Services = Array.AsReadOnly(items.ToArray()); }
    public string ApprovedPlanSha256 { get; }
    public string ReleaseTokenSha256 { get; }
    public IReadOnlyList<NativeServiceRegistrationPreviewItem> Services { get; }
    public bool HasConflictingRegistrations => Services.Any(service => service.ExistingRegistration);
    public bool RequiresFreshReadBeforeMutation => true;
    public bool ExecutionAuthorized => false;
    public bool Installed => false;
    public override string ToString() => "Read-only native service preview; no installation or service ownership authorization.";
}

public static class WindowsNativeServicePreflight
{
    public static NativeServiceRegistrationPreview Inspect(NativeApprovedInstallationPlan plan,
        TimeProvider? clock = null, CancellationToken token = default)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native service inspection requires Windows."); }
        ArgumentNullException.ThrowIfNull(plan);
        NativeBundleArchive.Check(plan.Release, clock, token);
        using var reader = new WindowsNativeServiceReader();
        return InspectCore(plan, reader, clock, token);
    }

    internal static NativeServiceRegistrationPreview InspectCore(NativeApprovedInstallationPlan plan,
        INativeServiceReader reader, TimeProvider? clock = null, CancellationToken token = default)
    {
        try
        {
            NativeBundleArchive.Check(plan.Release, clock, token);
            var items = new List<NativeServiceRegistrationPreviewItem>();
            foreach (var service in NativeServiceCatalog.Services)
            {
                NativeBundleArchive.Check(plan.Release, clock, token);
                var proposed = NativeServicePlan.Create(service.Id, plan.Release.ReleaseId,
                    plan.Request.InstallationId.ToString("D"), service.ExecutableName, []);
                var command = "\"" + proposed.ExecutablePath + "\" " + proposed.Arguments;
                var actual = reader.Read(service.ServiceName);
                NativeBundleArchive.Check(plan.Release, clock, token);
                var matches = actual is not null && actual.ServiceType == 0x10 && actual.StartType == 4 && actual.ErrorControl == 1 &&
                    actual.BinaryCommand.Equals(command, StringComparison.OrdinalIgnoreCase) &&
                    actual.Account.Equals(service.ServiceAccount, StringComparison.OrdinalIgnoreCase) && !actual.HasDependencies && !actual.HasLoadGroup;
                items.Add(new(service.Id, service.ServiceName, service.ServiceAccount, command, "Disabled", actual is not null, matches, actual?.State == 1));
            }
            NativeBundleArchive.Check(plan.Release, clock, token);
            return new(plan, items);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw new OperationCanceledException(token); }
        catch { throw new InvalidOperationException("Native service inspection is unavailable or requires operator recovery."); }
    }
}

internal interface INativeServiceReader
{
    NativeServiceReadFacts? Read(string serviceName);
}

internal sealed record NativeServiceReadFacts(uint ServiceType, uint StartType, uint ErrorControl, string BinaryCommand,
    string Account, bool HasDependencies, bool HasLoadGroup, uint State)
{
    public override string ToString() => "Native service observations; raw configuration is not diagnostic data.";
}

internal sealed class WindowsNativeServiceReader : INativeServiceReader, IDisposable
{
    internal const uint ManagerAccess = 0x0001;
    internal const uint ServiceAccess = 0x0001 | 0x0004;
    private const int BufferBytes = 8192;
    private readonly ServiceHandle manager;

    public WindowsNativeServiceReader()
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException(); }
        manager = OpenSCManagerW(null, null, ManagerAccess);
        if (manager.IsInvalid) { manager.Dispose(); throw Invalid(); }
    }

    public NativeServiceReadFacts? Read(string serviceName)
    {
        using var service = OpenServiceW(manager, serviceName, ServiceAccess);
        if (service.IsInvalid)
        {
            var error = Marshal.GetLastWin32Error();
            if (error == 1060) { return null; }
            throw Invalid();
        }
        var buffer = Marshal.AllocHGlobal(BufferBytes);
        try
        {
            Marshal.Copy(new byte[BufferBytes], 0, buffer, BufferBytes);
            if (!QueryServiceConfigW(service, buffer, BufferBytes, out _) ||
                !QueryServiceStatusEx(service, 0, out var status, (uint)Marshal.SizeOf<ServiceStatus>(), out _) ||
                status.State is < 1 or > 7) { throw Invalid(); }
            var configuration = Marshal.PtrToStructure<ServiceConfiguration>(buffer);
            return new(configuration.ServiceType, configuration.StartType, configuration.ErrorControl,
                ReadString(buffer, BufferBytes, configuration.BinaryPath), ReadString(buffer, BufferBytes, configuration.Account),
                ReadString(buffer, BufferBytes, configuration.Dependencies).Length != 0,
                ReadString(buffer, BufferBytes, configuration.LoadGroup).Length != 0, status.State);
        }
        finally
        {
            try { Marshal.Copy(new byte[BufferBytes], 0, buffer, BufferBytes); }
            finally { Marshal.FreeHGlobal(buffer); }
        }
    }

    internal static string ReadString(IntPtr buffer, int bytes, IntPtr value)
    {
        if (value == IntPtr.Zero) { return string.Empty; }
        var offset = checked(value.ToInt64() - buffer.ToInt64());
        if (offset < Marshal.SizeOf<ServiceConfiguration>() || offset > bytes - 2 || (offset & 1) != 0) { throw Invalid(); }
        for (var length = 0; offset + length * 2 < bytes - 1; length++)
        {
            if (Marshal.ReadInt16(value, length * 2) == 0) { return Marshal.PtrToStringUni(value, length) ?? throw Invalid(); }
        }
        throw Invalid();
    }

    public void Dispose() => manager.Dispose();
    private static InvalidOperationException Invalid() => new("Read-only native service configuration is unavailable.");

    private sealed class ServiceHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public ServiceHandle() : base(ownsHandle: true) { }
        protected override bool ReleaseHandle() => CloseServiceHandle(handle);
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceConfiguration
    {
        public uint ServiceType, StartType, ErrorControl;
        public IntPtr BinaryPath, LoadGroup;
        public uint TagId;
        public IntPtr Dependencies, Account, DisplayName;
    }
    [StructLayout(LayoutKind.Sequential)]
    private struct ServiceStatus
    {
        public uint ServiceType, State, ControlsAccepted, Win32ExitCode, ServiceSpecificExitCode, CheckPoint, WaitHint, ProcessId, ServiceFlags;
    }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern ServiceHandle OpenSCManagerW(string? machine, string? database, uint access);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern ServiceHandle OpenServiceW(ServiceHandle manager, string serviceName, uint access);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceConfigW(ServiceHandle service, IntPtr buffer, uint bytes, out uint needed);
    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryServiceStatusEx(ServiceHandle service, uint level, out ServiceStatus status, uint bytes, out uint needed);
    [DllImport("advapi32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr handle);
}
