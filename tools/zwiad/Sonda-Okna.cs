#:property TargetFramework=net10.0-windows
#:property PublishAot=false
// Sonda E8.0 czesci 8: czy zwykly proces (jak plugin) zwinie okno programu, ktore jest na pierwszym planie,
// takze okno z podwyzszonymi prawami (Menedzer zadan). Trzy "nacisniecia": na wierzch -> zwin -> na wierzch.
// Uzycie: dotnet run tools/zwiad/Sonda-Okna.cs -- <nazwa procesu bez .exe> [post]
// "post" = tylko WM_SYSCOMMAND (SC_MINIMIZE/SC_RESTORE), bez ShowWindow
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

var name = args.Length > 0 ? args[0] : "Notepad";
W.PostOnly = args.Length > 1 && args[1] == "post";
Console.WriteLine($"ja: podwyzszony = {Environment.IsPrivilegedProcess}");
var h = W.FindTaskbarWindow(name);
if (h == 0) { Console.WriteLine($"brak okna procesu {name}"); return; }
Console.WriteLine($"okno 0x{h:X} '{W.Title(h)}' proces {name}");
W.Show("przed");

W.Activate(h); Thread.Sleep(400); W.Show("1. na wierzch", h);

if (!W.PostOnly)
{
    var ok = W.ShowWindow(h, 6); // SW_MINIMIZE - jak przycisk "_"
    Thread.Sleep(400);
    Console.WriteLine($"ShowWindow(SW_MINIMIZE) = {ok}, IsIconic = {W.IsIconic(h)}");
}
if (!W.IsIconic(h))
{
    W.PostMessageW(h, 0x0112, 0xF020, 0); // WM_SYSCOMMAND, SC_MINIMIZE
    Thread.Sleep(400);
    Console.WriteLine($"zapas WM_SYSCOMMAND/SC_MINIMIZE: IsIconic = {W.IsIconic(h)}");
}
W.Show("2. zwin", h);

Thread.Sleep(1000);
W.Activate(h); Thread.Sleep(400); W.Show("3. na wierzch", h);

static class W
{
    public static bool PostOnly;

    public static void Show(string step, nint target = 0)
    {
        var fg = GetForegroundWindow();
        GetWindowThreadProcessId(fg, out var pid);
        string proc;
        try { proc = Process.GetProcessById((int)pid).ProcessName; } catch (ArgumentException) { proc = "?"; }
        var root = GetAncestor(fg, 3); // GA_ROOTOWNER
        Console.WriteLine($"{step}: pierwszy plan 0x{fg:X} ({proc}, pid {pid}) '{Title(fg)}' root 0x{root:X}"
            + (target != 0 ? $" | cel na pierwszym planie = {fg == target}, cel zwiniety = {IsIconic(target)}" : ""));
    }

    // Jak WindowsPlatform.Activate (czesc 1)
    public static void Activate(nint h)
    {
        if (IsIconic(h))
        {
            if (!PostOnly) ShowWindow(h, 9); // SW_RESTORE
            if (IsIconic(h)) { PostMessageW(h, 0x0112, 0xF120, 0); Console.WriteLine("  SW_RESTORE nie zadzialal -> WM_SYSCOMMAND/SC_RESTORE"); }
        }
        AllowForeground();
        if (SetForegroundWindow(h) && GetForegroundWindow() == h) return;
        var me = GetCurrentThreadId();
        var fgThread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
        var attached = fgThread != 0 && fgThread != me && AttachThreadInput(me, fgThread, true);
        try { BringWindowToTop(h); SetForegroundWindow(h); }
        finally { if (attached) AttachThreadInput(me, fgThread, false); }
    }

    private static void AllowForeground()
    {
        var input = new INPUT();
        SendInput(1, [input], Marshal.SizeOf<INPUT>());
        AllowSetForegroundWindow(unchecked((uint)-1));
    }

    // Jak WindowsPlatform.IsTaskbarWindow (czesc 1)
    public static nint FindTaskbarWindow(string process)
    {
        var ids = Process.GetProcessesByName(process).Select(p => (uint)p.Id).ToHashSet();
        nint found = 0;
        EnumWindows((h, _) =>
        {
            GetWindowThreadProcessId(h, out var pid);
            if (ids.Contains(pid) && IsWindowVisible(h) && GetWindowTextLengthW(h) > 0 && GetWindow(h, 4) == 0
                && (GetWindowLongPtrW(h, -20) & 0x80) == 0
                && (DwmGetWindowAttribute(h, 14, out var cloaked, 4) != 0 || cloaked == 0))
            { found = h; return false; }
            return true;
        }, 0);
        return found;
    }

    public static string Title(nint h)
    {
        var sb = new StringBuilder(GetWindowTextLengthW(h) + 1);
        GetWindowTextW(h, sb, sb.Capacity);
        return sb.ToString();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT { public uint type; public int dx, dy; public uint mouseData, dwFlags, time; public nint extra; private readonly long pad; }

    private delegate bool EnumProc(nint h, nint l);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc f, nint l);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] private static extern int GetWindowTextLengthW(nint h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextW(nint h, StringBuilder sb, int max);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint h, uint cmd);
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtrW(nint h, int i);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint h, int a, out int v, int size);
    [DllImport("user32.dll")] private static extern nint GetAncestor(nint h, uint flags);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint h);
    [DllImport("user32.dll")] private static extern bool BringWindowToTop(nint h);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("user32.dll")] private static extern bool AllowSetForegroundWindow(uint pid);
    [DllImport("user32.dll")] public static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(nint h, int cmd);
    [DllImport("user32.dll")] public static extern bool PostMessageW(nint h, uint msg, nint w, nint l);
}
