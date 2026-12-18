using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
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
        // WM_SYSCOMMAND zamiast ShowWindow: dziala tez dla okien podwyzszonych (Taskmgr), ShowWindow blokuje UIPI (Z6)
        if (IsIconic(h)) PostMessageW(h, WM_SYSCOMMAND, SC_RESTORE, 0);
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

    // Jak przycisk "_" okna: do paska zadan, tez dla okien podwyzszonych (Z6, D68)
    public void Minimize(WindowInfo window) => PostMessageW(window.Handle, WM_SYSCOMMAND, SC_MINIMIZE, 0);

    public byte[]? HidFeature(string match, byte[] request, TimeSpan wait)
    {
        foreach (var path in HidPaths().Where(p => p.Contains(match, StringComparison.OrdinalIgnoreCase)))
        {
            // dostep 0: mysz jest zajeta przez system, a raporty feature przechodza (Z1); uchwyt od razu zamykany
            using var h = CreateFileW(path, 0, FILE_SHARE_READ | FILE_SHARE_WRITE, 0, OPEN_EXISTING, 0, 0);
            if (h.IsInvalid) throw new Win32Exception();
            if (FeatureLength(h) != request.Length) continue; // inna kolekcja tego interfejsu
            if (!HidD_SetFeature(h, (byte[])request.Clone(), request.Length)) throw new Win32Exception();
            Thread.Sleep(wait);
            var response = new byte[request.Length]; // [0] = ID raportu 0
            if (!HidD_GetFeature(h, response, response.Length)) throw new Win32Exception();
            return response;
        }
        return null;
    }

    private static int FeatureLength(SafeFileHandle h)
    {
        if (!HidD_GetPreparsedData(h, out var pp)) throw new Win32Exception();
        try
        {
            var caps = new ushort[32]; // HIDP_CAPS: Usage, UsagePage, Input-, Output-, FeatureReportByteLength, ...
            HidP_GetCaps(pp, caps);
            return caps[4];
        }
        finally { HidD_FreePreparsedData(pp); }
    }

    // Sciezki obecnych interfejsow HID, wyliczane przy kazdym odczycie (odbiornik moze sie przelaczyc, Z4)
    private static List<string> HidPaths()
    {
        HidD_GetHidGuid(out var guid);
        var list = new List<string>();
        var set = SetupDiGetClassDevsW(ref guid, 0, 0, DIGCF_PRESENT | DIGCF_DEVICEINTERFACE);
        if (set == INVALID_HANDLE_VALUE) throw new Win32Exception();
        try
        {
            var d = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, 0, ref guid, i, ref d); i++)
            {
                SetupDiGetDeviceInterfaceDetailW(set, ref d, 0, 0, out var size, 0);
                var buf = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6); // cbSize SP_DEVICE_INTERFACE_DETAIL_DATA_W
                    if (SetupDiGetDeviceInterfaceDetailW(set, ref d, buf, size, out _, 0))
                        list.Add(Marshal.PtrToStringUni(buf + 4)!);
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
        return list;
    }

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
    private const uint INPUT_MOUSE = 0;
    private const uint ASFW_ANY = unchecked((uint)-1);
    private static readonly nint HWND_BROADCAST = 0xFFFF;
    private const uint WM_SYSCOMMAND = 0x0112;
    private static readonly nint SC_MONITORPOWER = 0xF170;
    private static readonly nint SC_MINIMIZE = 0xF020;
    private static readonly nint SC_RESTORE = 0xF120;
    private const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3;
    private const uint DIGCF_PRESENT = 0x2, DIGCF_DEVICEINTERFACE = 0x10;

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA
    {
        public int cbSize;
        public Guid InterfaceClassGuid;
        public int Flags;
        public nint Reserved;
    }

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
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool PostMessageW(nint h, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll", EntryPoint = "LockWorkStation", SetLastError = true)] private static extern bool NativeLockWorkStation();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint sa, uint disposition, uint flags, nint template);

    [DllImport("hid.dll")] private static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_GetPreparsedData(SafeFileHandle h, out nint pp);
    [DllImport("hid.dll")] private static extern bool HidD_FreePreparsedData(nint pp);
    [DllImport("hid.dll")] private static extern int HidP_GetCaps(nint pp, [Out] ushort[] caps);
    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_SetFeature(SafeFileHandle h, byte[] buf, int len);
    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_GetFeature(SafeFileHandle h, byte[] buf, int len);

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint SetupDiGetClassDevsW(ref Guid guid, nint enumerator, nint hwnd, uint flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    private static extern bool SetupDiEnumDeviceInterfaces(nint set, nint info, ref Guid guid, uint index, ref SP_DEVICE_INTERFACE_DATA data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SetupDiGetDeviceInterfaceDetailW(nint set, ref SP_DEVICE_INTERFACE_DATA data, nint detail, int size, out int required, nint info);
    [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(nint set);

    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint h, int attr, out int value, int size);
    [DllImport("powrprof.dll", SetLastError = true)] private static extern bool SetSuspendState(bool hibernate, bool force, bool wakeupEventsDisabled);
}
