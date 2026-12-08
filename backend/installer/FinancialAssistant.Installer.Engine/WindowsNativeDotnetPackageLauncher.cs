using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using FinancialAssistant.Shared.Hosting;
using Microsoft.Win32.SafeHandles;

namespace FinancialAssistant.Installer.Engine;

internal static class WindowsNativeDotnetPackageLauncher
{
    private const uint WaitMilliseconds = 20 * 60 * 1000;
    private const uint UnicodeEnvironment = 0x00000400;
    private const uint NoWindow = 0x08000000;

    // The authenticated coordinator calls this only after persisting intent. No caller cancellation
    // after launch: return the observed exit or leave the intent uncertain on timeout/error.
    internal static async ValueTask<int> RunAsync(NativeApprovedInstallationPlan plan, NativeDotnetPackage package,
        NativeApplicationPublication publication, Func<CancellationToken, ValueTask> verifyApprovedTarget, TimeProvider? clock = null)
    {
        if (!OperatingSystem.IsWindows()) { throw new PlatformNotSupportedException("Native runtime execution requires Windows."); }
        var held = new Stack<SafeFileHandle>();
        try
        {
            if (RuntimeInformation.OSArchitecture != Architecture.X64 || RuntimeInformation.ProcessArchitecture != Architecture.X64)
            { throw Invalid(); }
            var executable = publication.GetRuntimeInstallerPath(plan, package, clock, default);
            var system = Environment.SystemDirectory;
            var windows = Path.GetDirectoryName(system) ?? throw Invalid();
            var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var scratch = Path.Combine(programData, "FinancialAssistant", "Installer", "RuntimeScratch",
                plan.Request.OperationId.ToString("N"), Path.GetFileNameWithoutExtension(executable));
            RequireScratch(scratch, held);
            var (command, environment) = BuildCommand(executable, system, windows, programData, scratch);
            await verifyApprovedTarget(CancellationToken.None);
            using var impersonation = WindowsIdentity.GetCurrent(ifImpersonating: true);
            using var identity = WindowsIdentity.GetCurrent();
            if (impersonation is not null || !new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator) ||
                Directory.EnumerateFileSystemEntries(scratch).Any() ||
                publication.GetRuntimeInstallerPath(plan, package, clock, default) != executable) { throw Invalid(); }

            // The process receives its exact image path and a clean environment, with no shell,
            // inherited handles, console, caller-supplied arguments or automatic restart.
            var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>() };
            if (!CreateProcessW(executable, new StringBuilder(command), IntPtr.Zero, IntPtr.Zero, false,
                UnicodeEnvironment | NoWindow, environment, scratch, ref startup, out var created)) { throw Invalid(); }
            using var process = new SafeWaitHandle(created.Process, ownsHandle: true);
            using var thread = new SafeWaitHandle(created.Thread, ownsHandle: true);
            return await Task.Run(() =>
            {
                if (WaitForSingleObject(process, WaitMilliseconds) != 0 || !GetExitCodeProcess(process, out var code) || code == 259)
                { throw Invalid(); }
                return unchecked((int)code);
            });
        }
        catch { throw Invalid(); }
        finally { while (held.TryPop(out var handle)) { handle.Dispose(); } }
    }

    internal static (string Command, byte[] Environment) BuildCommand(string executable, string system, string windows, string programData, string scratch)
    {
        foreach (var path in new[] { executable, system, windows, programData, scratch })
        {
            if (path.Length < 4 || !Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal) ||
                path.Any(character => char.IsControl(character) || character == '"')) { throw Invalid(); }
        }
        var entries = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["PATH"] = system,
            ["ProgramData"] = programData,
            ["SystemDrive"] = Path.GetPathRoot(windows)!.TrimEnd(Path.DirectorySeparatorChar),
            ["SystemRoot"] = windows,
            ["TEMP"] = scratch,
            ["TMP"] = scratch,
            ["windir"] = windows
        };
        var block = string.Join('\0', entries.Select(entry => $"{entry.Key}={entry.Value}")) + "\0\0";
        return ($"\"{executable}\" /install /quiet /norestart", Encoding.Unicode.GetBytes(block));
    }

    [SupportedOSPlatform("windows")]
    private static void RequireScratch(string root, Stack<SafeFileHandle> handles)
    {
        if (!Path.IsPathFullyQualified(root) || root.StartsWith(@"\\", StringComparison.Ordinal) ||
            !string.Equals(root, Path.GetFullPath(root), StringComparison.Ordinal)) { throw Invalid(); }
        var drive = new DriveInfo(Path.GetPathRoot(root)!);
        if (drive.DriveType != DriveType.Fixed || drive.DriveFormat != "NTFS") { throw Invalid(); }
        var parents = new Stack<string>();
        for (string? path = root; path is not null; path = Path.GetDirectoryName(path)) { parents.Push(path); }
        while (parents.TryPop(out var path))
        {
            var handle = NativeConfigurationFileHandles.Open(path, directory: true);
            handles.Push(handle);
            if (!string.Equals(NativeConfigurationFileHandles.FinalPath(handle), path, StringComparison.OrdinalIgnoreCase)) { throw Invalid(); }
            if (path != root) { continue; }
            var acl = NativeConfigurationFileHandles.ReadAcl(handle, directory: true);
            if (!acl.AreAccessRulesProtected ||
                !WindowsNativeDotnetPrerequisites.HasRestrictedWriters(new RawSecurityDescriptor(acl.GetSecurityDescriptorBinaryForm(), 0)) ||
                acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().Any(rule =>
                    rule.IdentityReference.Value is not ("S-1-5-18" or "S-1-5-32-544")))
            { throw Invalid(); }
        }
        if (Directory.EnumerateFileSystemEntries(root).Any()) { throw Invalid(); }
    }

    private static InvalidOperationException Invalid() => new("Native .NET installer execution is unavailable or requires operator recovery.");

    [StructLayout(LayoutKind.Sequential)]
    private struct StartupInfo
    {
        public int Size;
        public IntPtr Reserved, Desktop, Title;
        public int X, Y, XSize, YSize, XChars, YChars, Fill, Flags;
        public short ShowWindow, ReservedBytes;
        public IntPtr ReservedPointer, Input, Output, Error;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessInfo
    {
        public IntPtr Process, Thread;
        public uint ProcessId, ThreadId;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessW(string application, StringBuilder command, IntPtr processAttributes, IntPtr threadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool inheritHandles, uint flags, byte[] environment, string directory, ref StartupInfo startup, out ProcessInfo process);
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeWaitHandle handle, uint milliseconds);
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetExitCodeProcess(SafeWaitHandle process, out uint code);
}
