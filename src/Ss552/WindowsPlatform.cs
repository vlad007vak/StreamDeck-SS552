using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Ss552.Core;

namespace Ss552;

/// <summary>Prawdziwa implementacja IPlatform (P/Invoke, COM).</summary>
internal sealed class WindowsPlatform : IPlatform
{
    public void Start(StartSpec spec)
    {
        var psi = new ProcessStartInfo(spec.File, spec.Arguments)
        {
            UseShellExecute = spec.UseShell,
            WorkingDirectory = spec.WorkingDirectory ?? "",
            CreateNoWindow = spec.Hidden,
            WindowStyle = spec.Hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal,
        };
        AllowForeground();
        using var _ = Process.Start(psi);
    }

    public ProcessResult RunHidden(string file, string arguments, string? workingDirectory, TimeSpan timeout)
    {
        var psi = new ProcessStartInfo(file, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true, // bez migniecia konsoli
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = workingDirectory ?? "",
        };
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("nie uruchomiono " + file);
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(timeout))
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            throw new TimeoutException($"{file} {arguments}: przekroczony czas {timeout.TotalSeconds:0} s");
        }
        p.WaitForExit(); // dopelnienie odczytu strumieni
        return new ProcessResult(p.ExitCode, p.ExitCode == 0 ? stdout.Result : stdout.Result + stderr.Result);
    }

    public int GetForegroundProcessId()
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        return (int)pid;
    }

    public IReadOnlyList<ProcInfo> GetProcesses()
    {
        var list = new List<ProcInfo>();
        var snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snap == INVALID_HANDLE_VALUE) throw new Win32Exception();
        try
        {
            var e = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32W>() };
            for (var ok = Process32FirstW(snap, ref e); ok; ok = Process32NextW(snap, ref e))
                list.Add(new ProcInfo((int)e.th32ProcessID, (int)e.th32ParentProcessID, StripExe(e.szExeFile)));
        }
        finally { CloseHandle(snap); }
        return list;
    }

    // Nazwa jak Process.ProcessName (bez .exe) - tak jest w config.json
    private static string StripExe(string name) =>
        name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? name[..^4] : name;

    public IReadOnlyList<WindowInfo> GetVisibleWindows()
    {
        var names = GetProcesses().ToDictionary(p => p.Id, p => p.Name);
        var list = new List<WindowInfo>();
        EnumWindows((h, _) =>
        {
            if (IsTaskbarWindow(h))
            {
                GetWindowThreadProcessId(h, out var pid);
                list.Add(new WindowInfo(h, GetTitle(h), names.GetValueOrDefault((int)pid, ""), (int)pid));
            }
            return true;
        }, 0);
        return list;
    }

    // Okno jak na pasku zadan: widoczne, z tytulem, bez wlasciciela, nie narzedziowe, nie ukryte przez DWM
    private static bool IsTaskbarWindow(nint h)
    {
        if (!IsWindowVisible(h) || GetWindowTextLengthW(h) == 0 || GetWindow(h, GW_OWNER) != 0) return false;
        if ((GetWindowLongPtrW(h, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) != 0) return false;
        return DwmGetWindowAttribute(h, DWMWA_CLOAKED, out var cloaked, sizeof(int)) != 0 || cloaked == 0;
    }

    private static string GetTitle(nint h)
    {
        var sb = new StringBuilder(GetWindowTextLengthW(h) + 1);
        GetWindowTextW(h, sb, sb.Capacity);
        return sb.ToString();
    }

    public void Activate(WindowInfo window)
    {
        var h = window.Handle;
        if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
        AllowForeground();
        if (SetForegroundWindow(h) && GetForegroundWindow() == h) return;

        // Zapas: dolaczenie do kolejki wejscia watku okna, ktore jest teraz na wierzchu
        var me = GetCurrentThreadId();
        var fgThread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var attached = fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true);
        try
        {
            BringWindowToTop(h);
            SetForegroundWindow(h);
        }
        finally
        {
            if (attached) AttachThreadInput(me, fgThread, false);
        }
    }

    public void Minimize(WindowInfo window) => throw new NotImplementedException();

    public byte[]? HidFeature(string match, byte[] request, TimeSpan wait) => throw new NotImplementedException();

    public void ShellOpen(string target)
    {
        AllowForeground();
        using var _ = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
    }

    public void ToggleDesktop() => WithCom("Shell.Application", shell => Invoke(shell, "ToggleDesktop"));

    public void LockWorkStation()
    {
        if (!NativeLockWorkStation()) throw new Win32Exception();
    }

    public void Suspend(bool hibernate)
    {
        // Prawdziwe API, nie rundll32 (rundll32 zle przekazuje argumenty i potrafi zahibernowac)
        if (!SetSuspendState(hibernate, false, false)) throw new Win32Exception();
    }

    public void MonitorsOff() =>
        // PostMessage: nie czeka na zawieszone okna
        PostMessageW(HWND_BROADCAST, WM_SYSCOMMAND, SC_MONITORPOWER, 2);

    public void Wait(TimeSpan time) => Thread.Sleep(time);

    public void CreateShortcut(ShortcutSpec spec) => WithCom("WScript.Shell", shell =>
    {
        var lnk = Invoke(shell, "CreateShortcut", spec.Path)!;
        try
        {
            Set(lnk, "TargetPath", spec.Target);
            Set(lnk, "Arguments", spec.Arguments);
            Set(lnk, "Description", spec.Description);
            Set(lnk, "WorkingDirectory", Path.GetDirectoryName(spec.Target) ?? "");
            Invoke(lnk, "Save");
        }
        finally { Marshal.ReleaseComObject(lnk); }
    });

    // --- COM (late binding przez IDispatch) ---

    private static void WithCom(string progId, Action<object> action)
    {
        var type = Type.GetTypeFromProgID(progId) ?? throw new InvalidOperationException("brak COM " + progId);
        var obj = Activator.CreateInstance(type) ?? throw new InvalidOperationException("brak COM " + progId);
        try { action(obj); }
        finally { Marshal.ReleaseComObject(obj); }
    }

    private static object? Invoke(object target, string method, params object[] args) =>
        target.GetType().InvokeMember(method, BindingFlags.InvokeMethod, null, target, args);

    private static void Set(object target, string property, object value) =>
        target.GetType().InvokeMember(property, BindingFlags.SetProperty, null, target, [value]);

    // Proces z ostatnim zdarzeniem wejscia moze ustawic okno na wierzchu (jak w PowerToys);
    // pusty ruch myszy nic nie przesuwa. Potem pozwalamy uruchamianym procesom przejac fokus.
    private static void AllowForeground()
    {
        var input = new INPUT { type = INPUT_MOUSE };
        SendInput(1, [input], Marshal.SizeOf<INPUT>());
        AllowSetForegroundWindow(ASFW_ANY);
    }

    // --- P/Invoke ---

    private const uint TH32CS_SNAPPROCESS = 0x2;
    private static readonly nint INVALID_HANDLE_VALUE = -1;
    private const int GW_OWNER = 4;
    private const int GWL_EXSTYLE = -20;
    private const nint WS_EX_TOOLWINDOW = 0x80;
    private const int DWMWA_CLOAKED = 14;
    private const int SW_RESTORE = 9;
    private const uint INPUT_MOUSE = 0;
    private const uint ASFW_ANY = unchecked((uint)-1);
    private static readonly nint HWND_BROADCAST = 0xFFFF;
    private const uint WM_SYSCOMMAND = 0x0112;
    private static readonly nint SC_MONITORPOWER = 0xF170;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PROCESSENTRY32W
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public nint th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx, dy;
        public uint mouseData, dwFlags, time;
        public nint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public MOUSEINPUT mi; // najwieksza czesc unii - rozmiar jak w Windows (40 B na x64)
    }

    private delegate bool EnumWindowsProc(nint hWnd, nint lParam);

    [DllImport("kernel32.dll", SetLastError = true)] private static extern nint CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool Process32FirstW(nint snap, ref PROCESSENTRY32W e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool Process32NextW(nint snap, ref PROCESSENTRY32W e);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(nint h);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc proc, nint lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint h, int cmd);
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtrW(nint h, int index);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLengthW(nint h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextW(nint h, StringBuilder sb, int max);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(nint h);
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint h, int cmd);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool PostMessageW(nint h, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll", EntryPoint = "LockWorkStation", SetLastError = true)] private static extern bool NativeLockWorkStation();

    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint h, int attr, out int value, int size);
    [DllImport("powrprof.dll", SetLastError = true)] private static extern bool SetSuspendState(bool hibernate, bool force, bool wakeupEventsDisabled);
}
