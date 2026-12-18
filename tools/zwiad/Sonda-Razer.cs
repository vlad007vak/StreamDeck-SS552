#:property TargetFramework=net10.0-windows
#:property PublishAot=false
// Sonda E8.0 czesci 8 (tylko odczyt): bateria Razer Viper V4 Pro przez odbiornik USB (VID_1532&PID_00E6).
// Protokol jak OpenRazer: raport feature 90 B (+ ID 0), transaction_id 0x1F, interfejs MI_03,
// polecenia odczytu 07/80 (poziom 0-255 w arg[1]) i 07/84 (ladowanie 0/1 w arg[1]). Zadnego zapisu ustawien.
// Uzycie: dotnet run tools/zwiad/Sonda-Razer.cs [petla <minuty>]
// "petla": co 2 s mysz (00E6 odbiornik i 00E5 kabel, MI_03) + Arctis (headsetcontrol -b -o json); w logu tylko zmiany.
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Microsoft.Win32.SafeHandles;

const string Vid = "vid_1532&pid_00e6";
HidD_GetHidGuid(out var hidGuid);

if (args.Length > 1 && args[0] == "petla")
{
    var end = DateTime.Now.AddMinutes(double.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture));
    var last = "";
    while (DateTime.Now < end)
    {
        var mouse = Hid.Paths(hidGuid)
            .Where(p => p.Contains("vid_1532&pid_00e", StringComparison.OrdinalIgnoreCase) && p.Contains("&mi_03", StringComparison.OrdinalIgnoreCase))
            .Select(p =>
            {
                using var h = CreateFileW(p, 0, 3, 0, 3, 0, 0);
                var pid = p.Contains("pid_00e5", StringComparison.OrdinalIgnoreCase) ? "kabel 00E5" : "odbiornik 00E6";
                return h.IsInvalid ? $"{pid}: CreateFile blad" : $"{pid}: bat {Razer.Ask(h, 0x1F, 0x07, 0x80)} / lad {Razer.Ask(h, 0x1F, 0x07, 0x84)}";
            });
        var line = $"mysz [{string.Join(" ; ", mouse)}]\n    arctis [{Arctis()}]";
        if (line != last) Console.WriteLine($"{DateTime.Now:HH:mm:ss} {line}");
        last = line;
        Thread.Sleep(2000);
    }
    return;
}

static string Arctis()
{
    var psi = new ProcessStartInfo(@"C:\Program Files\headsetcontrol 4.3.0\bin\headsetcontrol.exe", "-b -o json")
        { RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
    using var p = Process.Start(psi)!;
    var output = p.StandardOutput.ReadToEnd();
    if (!p.WaitForExit(5000)) { p.Kill(); return "limit czasu"; }
    try
    {
        var j = JsonNode.Parse(output)!;
        if ((int)j["device_count"]! == 0) return $"brak urzadzenia (kod {p.ExitCode})";
        var d = j["devices"]![0]!;
        return $"kod {p.ExitCode} status {d["status"]} bateria {d["battery"]?.ToJsonString()} {d["error"]?.ToJsonString()}";
    }
    catch (Exception e) { return $"zly JSON ({e.Message}) kod {p.ExitCode}: {output.Trim()[..Math.Min(200, output.Trim().Length)]}"; }
}
var paths = Hid.Paths(hidGuid).Where(p => p.Contains(Vid, StringComparison.OrdinalIgnoreCase)).ToList();
Console.WriteLine($"interfejsow HID {Vid}: {paths.Count}");

foreach (var path in paths)
{
    // Dostep 0: mysz/klawiatura sa zajete przez system, ale raporty feature przechodza
    using var h = CreateFileW(path, 0, 3, 0, 3, 0, 0);
    if (h.IsInvalid) { Console.WriteLine($"{path}\n  CreateFile blad {Marshal.GetLastWin32Error()}"); continue; }
    var caps = new ushort[32];
    if (!HidD_GetPreparsedData(h, out var pp)) { Console.WriteLine($"{path}\n  brak preparsed"); continue; }
    HidP_GetCaps(pp, caps);
    HidD_FreePreparsedData(pp);
    Console.WriteLine($"{path}\n  usage page 0x{caps[1]:X4} usage 0x{caps[0]:X4}  in {caps[2]} out {caps[3]} feature {caps[4]}");
    if (caps[4] != 91) continue;

    foreach (var (cls, id, name) in new[] { ((byte)0x07, (byte)0x80, "bateria"), ((byte)0x07, (byte)0x84, "ladowanie") })
        for (var proba = 1; proba <= 3; proba++)
        {
            var r = Razer.Ask(h, 0x1F, cls, id);
            Console.WriteLine($"  {name} proba {proba}: {r}");
            if (r.StartsWith("OK")) break;
            Thread.Sleep(200);
        }
}

[DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid g);
[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
static extern SafeFileHandle CreateFileW(string name, uint access, uint share, nint sa, uint disposition, uint flags, nint template);
[DllImport("hid.dll")] static extern bool HidD_GetPreparsedData(SafeFileHandle h, out nint pp);
[DllImport("hid.dll")] static extern bool HidD_FreePreparsedData(nint pp);
[DllImport("hid.dll")] static extern int HidP_GetCaps(nint pp, [Out] ushort[] caps);

static class Razer
{
    // Zapytanie -> 60 ms (RAZER_VIPER_MOUSE_RECEIVER_WAIT_US) -> odpowiedz; zwraca opis do logu
    public static string Ask(SafeFileHandle h, byte tid, byte cls, byte id)
    {
        var req = new byte[91]; // [0] = ID raportu 0, dalej 90 B raportu Razer
        req[2] = tid; req[6] = 0x02; req[7] = cls; req[8] = id;
        req[89] = Crc(req);
        if (!HidD_SetFeature(h, req, req.Length)) return $"SetFeature blad {Marshal.GetLastWin32Error()}";
        Thread.Sleep(60);
        var res = new byte[91];
        if (!HidD_GetFeature(h, res, res.Length)) return $"GetFeature blad {Marshal.GetLastWin32Error()}";
        var head = $"status 0x{res[1]:X2} cmd {res[7]:X2}/{res[8]:X2} arg {res[9]:X2} {res[10]:X2} crc {(Crc(res) == res[89] ? "ok" : "ZLE")}";
        if (res[1] != 0x02 || res[7] != cls || res[8] != id) return "NIE " + head;
        return $"OK {head} -> arg[1] = {res[10]}" + (id == 0x80 ? $" = {Math.Round(res[10] * 100 / 255.0)} %" : "");
    }

    // XOR bajtow 2..87 raportu (bez ID raportu na poczatku bufora)
    private static byte Crc(byte[] b)
    {
        byte c = 0;
        for (var i = 3; i < 89; i++) c ^= b[i];
        return c;
    }

    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_SetFeature(SafeFileHandle h, byte[] buf, int len);
    [DllImport("hid.dll", SetLastError = true)] private static extern bool HidD_GetFeature(SafeFileHandle h, byte[] buf, int len);
}

static class Hid
{
    public static List<string> Paths(Guid g)
    {
        var list = new List<string>();
        var set = SetupDiGetClassDevsW(ref g, 0, 0, 0x12); // DIGCF_PRESENT | DIGCF_DEVICEINTERFACE
        try
        {
            var d = new SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; SetupDiEnumDeviceInterfaces(set, 0, ref g, i, ref d); i++)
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

    [StructLayout(LayoutKind.Sequential)]
    private struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid Guid; public int Flags; public nint Reserved; }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] private static extern nint SetupDiGetClassDevsW(ref Guid g, nint e, nint hwnd, uint flags);
    [DllImport("setupapi.dll")] private static extern bool SetupDiEnumDeviceInterfaces(nint set, nint info, ref Guid g, uint i, ref SP_DEVICE_INTERFACE_DATA d);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] private static extern bool SetupDiGetDeviceInterfaceDetailW(nint set, ref SP_DEVICE_INTERFACE_DATA d, nint detail, int size, out int required, nint info);
    [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(nint set);
}
