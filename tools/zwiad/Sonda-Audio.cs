#:property TargetFramework=net10.0-windows
#:property PublishAot=false
// Sonda E6.0 czesci 6 (tylko odczyt, nic nie zmienia): czy Core Audio zglasza zdarzeniami
// mute z przycisku AM8, wlasne `mic` i wylaczenie Arctis. Kontrola: odczyt stanu co 500 ms (POLL).
// Uzycie: dotnet run tools/zwiad/Sonda-Audio.cs -- <plik logu> <plik stop>   (koniec: plik stop albo 10 min)
using System.Runtime.InteropServices;
using System.Text;

var logPath = args.Length > 0 ? args[0] : "sonda-audio.log";
var stopPath = args.Length > 1 ? args[1] : "sonda-audio.stop";
var t = new Thread(() => Sonda.Run(logPath, stopPath));
t.SetApartmentState(ApartmentState.STA); // jak watek pluginu
t.Start();
t.Join();

static class Sonda
{
    private static readonly object Gate = new();
    private static readonly Dictionary<string, string> Names = [];
    private static StreamWriter? writer;

    public static void Log(string kind, string text)
    {
        var line = $"{DateTime.Now:HH:mm:ss.fff} [{Environment.CurrentManagedThreadId,2}] {kind,-6} {text}";
        lock (Gate)
        {
            Console.WriteLine(line);
            writer!.WriteLine(line);
            writer.Flush();
        }
    }

    public static string Name(string? id)
    {
        if (id is null) return "(brak)";
        lock (Gate) return Names.TryGetValue(id, out var n) ? n : id;
    }

    public static string State(uint s) => s switch
    {
        1 => "ACTIVE",
        2 => "DISABLED",
        4 => "NOTPRESENT",
        8 => "UNPLUGGED",
        _ => "0x" + s.ToString("X"),
    };

    public static void Run(string logPath, string stopPath)
    {
        writer = new StreamWriter(logPath, false, new UTF8Encoding(false));
        var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
        Log("START", $"watek {Thread.CurrentThread.GetApartmentState()}, stop = {stopPath}");
        var last = Snapshot(en);
        foreach (var l in last) Log("STAN", l);

        var client = new Client();
        Check(en.RegisterEndpointNotificationCallback(client));
        var volumes = new List<(IAudioEndpointVolume Volume, VolumeCallback Callback)>();
        foreach (var (id, name) in Devices(en, 1, 1))
        {
            Check(en.GetDevice(id, out var device));
            var iid = typeof(IAudioEndpointVolume).GUID;
            Check(device.Activate(ref iid, 0x17, 0, out var obj));
            var v = (IAudioEndpointVolume)obj;
            var cb = new VolumeCallback(name);
            Check(v.RegisterControlChangeNotify(cb));
            volumes.Add((v, cb));
            Log("REJ", "callback glosnosci/mute: " + name);
        }

        var end = DateTime.Now.AddMinutes(10);
        while (!File.Exists(stopPath) && DateTime.Now < end)
        {
            Thread.Sleep(500);
            var now = Snapshot(en);
            foreach (var l in now.Except(last)) Log("POLL+", l);
            foreach (var l in last.Except(now)) Log("POLL-", l);
            last = now;
        }

        foreach (var (v, cb) in volumes) v.UnregisterControlChangeNotify(cb);
        en.UnregisterEndpointNotificationCallback(client);
        Log("KONIEC", "");
        writer.Dispose();
    }

    // Stan do porownania: wszystkie urzadzenia (kazdy stan), mute / glosnosc aktywnych mikrofonow, domyslne
    private static List<string> Snapshot(IMMDeviceEnumerator en)
    {
        var list = new List<string>();
        foreach (var flow in new[] { 0, 1 })
        {
            var f = flow == 0 ? "render " : "capture";
            foreach (var (id, name, state) in DevicesWithState(en, flow, 0xF))
            {
                var line = $"{f} {State(state),-10} {name}";
                if (flow == 1 && state == 1)
                {
                    Check(en.GetDevice(id, out var device));
                    var iid = typeof(IAudioEndpointVolume).GUID;
                    Check(device.Activate(ref iid, 0x17, 0, out var obj));
                    var v = (IAudioEndpointVolume)obj;
                    v.GetMute(out var mute);
                    v.GetMasterVolumeLevelScalar(out var level);
                    line += $"  mute={mute} vol={level * 100:0}";
                }
                list.Add(line);
            }
            foreach (var role in new[] { 0, 1, 2 })
            {
                var hr = en.GetDefaultAudioEndpoint(flow, role, out var d);
                string? id = null;
                if (hr >= 0) d.GetId(out id);
                list.Add($"{f} domyslne {(role == 0 ? "Console" : role == 1 ? "Multimedia" : "Communications")} = {Name(id)}");
            }
        }
        return list;
    }

    private static IEnumerable<(string Id, string Name)> Devices(IMMDeviceEnumerator en, int flow, uint mask) =>
        DevicesWithState(en, flow, mask).Select(d => (d.Id, d.Name));

    private static List<(string Id, string Name, uint State)> DevicesWithState(IMMDeviceEnumerator en, int flow, uint mask)
    {
        Check(en.EnumAudioEndpoints(flow, mask, out var col));
        Check(col.GetCount(out var count));
        var list = new List<(string, string, uint)>();
        for (uint i = 0; i < count; i++)
        {
            Check(col.Item(i, out var d));
            d.GetId(out var id);
            d.GetState(out var state);
            var name = FriendlyName(d);
            lock (Gate) Names[id] = name;
            list.Add((id, name, state));
        }
        return list;
    }

    private static string FriendlyName(IMMDevice device)
    {
        if (device.OpenPropertyStore(0, out var store) < 0) return "?";
        var key = new PROPERTYKEY { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };
        if (store.GetValue(ref key, out var value) < 0) return "?";
        try { return value.vt == 31 ? Marshal.PtrToStringUni(value.pointer) ?? "" : "?"; }
        finally { PropVariantClear(ref value); }
    }

    private static void Check(int hr)
    {
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
    }

    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PROPVARIANT value);
}

sealed class Client : IMMNotificationClient
{
    public int OnDeviceStateChanged(string id, uint state)
    {
        Sonda.Log("EVT", $"OnDeviceStateChanged {Sonda.Name(id)} -> {Sonda.State(state)}");
        return 0;
    }

    public int OnDeviceAdded(string id)
    {
        Sonda.Log("EVT", "OnDeviceAdded " + Sonda.Name(id));
        return 0;
    }

    public int OnDeviceRemoved(string id)
    {
        Sonda.Log("EVT", "OnDeviceRemoved " + Sonda.Name(id));
        return 0;
    }

    public int OnDefaultDeviceChanged(int flow, int role, string? id)
    {
        Sonda.Log("EVT", $"OnDefaultDeviceChanged flow={flow} role={role} -> {Sonda.Name(id)}");
        return 0;
    }

    public int OnPropertyValueChanged(string id, PROPERTYKEY key)
    {
        Sonda.Log("EVTp", $"OnPropertyValueChanged {Sonda.Name(id)} {key.fmtid} {key.pid}");
        return 0;
    }
}

sealed class VolumeCallback(string name) : IAudioEndpointVolumeCallback
{
    // AUDIO_VOLUME_NOTIFICATION_DATA: Guid context, BOOL muted, float master, ...
    public int OnNotify(nint data)
    {
        var context = Marshal.PtrToStructure<Guid>(data);
        var muted = Marshal.ReadInt32(data, 16) != 0;
        var level = BitConverter.Int32BitsToSingle(Marshal.ReadInt32(data, 20));
        Sonda.Log("EVT", $"OnNotify {name}: mute={muted} vol={level * 100:0} kontekst={context}");
        return 0;
    }
}

[StructLayout(LayoutKind.Sequential)]
struct PROPERTYKEY
{
    public Guid fmtid;
    public uint pid;
}

[StructLayout(LayoutKind.Sequential)]
struct PROPVARIANT
{
    public ushort vt;
    public ushort reserved1, reserved2, reserved3;
    public nint pointer;
    public nint extra;
}

[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
class MMDeviceEnumeratorClass;

[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceEnumerator
{
    [PreserveSig] int EnumAudioEndpoints(int dataFlow, uint stateMask, out IMMDeviceCollection devices);
    [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
    [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
    [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
    [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
}

[ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDeviceCollection
{
    [PreserveSig] int GetCount(out uint count);
    [PreserveSig] int Item(uint index, out IMMDevice device);
}

[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMDevice
{
    [PreserveSig] int Activate(ref Guid iid, int clsCtx, nint activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
    [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
    [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    [PreserveSig] int GetState(out uint state);
}

[ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore
{
    [PreserveSig] int GetCount(out uint count);
    [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
    [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
}

[ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IMMNotificationClient
{
    [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, uint state);
    [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
    [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
    [PreserveSig] int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string? id);
    [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PROPERTYKEY key);
}

[ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolumeCallback
{
    [PreserveSig] int OnNotify(nint data);
}

[ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioEndpointVolume
{
    [PreserveSig] int RegisterControlChangeNotify(IAudioEndpointVolumeCallback notify);
    [PreserveSig] int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback notify);
    [PreserveSig] int GetChannelCount(out uint count);
    [PreserveSig] int SetMasterVolumeLevel(float levelDb, nint context);
    [PreserveSig] int SetMasterVolumeLevelScalar(float level, nint context);
    [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
    [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
    [PreserveSig] int SetChannelVolumeLevel(uint channel, float levelDb, nint context);
    [PreserveSig] int SetChannelVolumeLevelScalar(uint channel, float level, nint context);
    [PreserveSig] int GetChannelVolumeLevel(uint channel, out float levelDb);
    [PreserveSig] int GetChannelVolumeLevelScalar(uint channel, out float level);
    [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, nint context);
    [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
}
