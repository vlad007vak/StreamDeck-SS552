using System.Runtime.InteropServices;
using Ss552.Core;

namespace Ss552;

/// <summary>Core Audio przez COM (bez modulow PowerShell). Poziomy 0..1.</summary>
// Kazdy obiekt COM zwalniany od razu: w trybie pluginu proces zyje godzinami (D15)
internal sealed class WindowsAudio : IAudio
{
    private IMMDeviceEnumerator? enumerator; // jeden na proces, nie zwalniany
    private readonly Dictionary<string, ISimpleAudioVolume> sessionVolumes = []; // zyja do nastepnego GetSessions

    // leniwie: komendy bez dzwieku nie tworza COM
    private IMMDeviceEnumerator Enumerator => enumerator ??= (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();

    public IReadOnlyList<AudioDevice> GetDevices(Flow flow)
    {
        Check(Enumerator.EnumAudioEndpoints((int)flow, DEVICE_STATE_ACTIVE, out var collection));
        try
        {
            Check(collection.GetCount(out var count));
            var list = new List<AudioDevice>();
            for (uint i = 0; i < count; i++)
            {
                Check(collection.Item(i, out var device));
                try { list.Add(new AudioDevice(Id(device), FriendlyName(device))); }
                finally { Release(device); }
            }
            return list;
        }
        finally { Release(collection); }
    }

    public string? GetDefaultId(Flow flow, Role role)
    {
        var hr = Enumerator.GetDefaultAudioEndpoint((int)flow, (int)role, out var device);
        try
        {
            if (hr == E_NOTFOUND) return null;
            Check(hr);
            return Id(device);
        }
        finally { Release(device); }
    }

    public void SetDefault(string deviceId, Role role)
    {
        // druga linia obrony SPEC §5: urzadzenie komunikacji (Discord) nigdy nie jest zmieniane
        if (role == Role.Communications) throw new InvalidOperationException("rola Communications jest nienaruszalna");
        var policy = (IPolicyConfig)new PolicyConfigClass();
        try { Check(policy.SetDefaultEndpoint(deviceId, (int)role)); }
        finally { Release(policy); }
    }

    public bool GetMute(string deviceId)
    {
        var mute = false;
        WithEndpoint(deviceId, e => e.GetMute(out mute));
        return mute;
    }

    public void SetMute(string deviceId, bool mute) => WithEndpoint(deviceId, e => e.SetMute(mute, 0));

    public float GetVolume(string deviceId)
    {
        var level = 0f;
        WithEndpoint(deviceId, e => e.GetMasterVolumeLevelScalar(out level));
        return level;
    }

    public void SetVolume(string deviceId, float level) =>
        WithEndpoint(deviceId, e => e.SetMasterVolumeLevelScalar(Math.Clamp(level, 0f, 1f), 0));

    public IReadOnlyList<AudioSession> GetSessions()
    {
        // najpierw zwolnic stare: inaczej ten sam obiekt sesji wrocilby w starym RCW
        foreach (var old in sessionVolumes.Values) Release(old);
        sessionVolumes.Clear();
        var list = new List<AudioSession>();
        foreach (var device in GetDevices(Flow.Render))
        {
            var manager = (IAudioSessionManager2)Activate(device.Id, typeof(IAudioSessionManager2).GUID);
            IAudioSessionEnumerator? sessions = null;
            try
            {
                Check(manager.GetSessionEnumerator(out sessions));
                Check(sessions.GetCount(out var count));
                for (var i = 0; i < count; i++)
                {
                    Check(sessions.GetSession(i, out var session));
                    var kept = false; // session, control i volume to jeden RCW -> jedno Release
                    try
                    {
                        var control = (IAudioSessionControl2)session;
                        if (control.GetState(out var state) < 0 || state == AudioSessionStateExpired) continue;
                        if (control.IsSystemSoundsSession() == S_OK) continue;
                        control.GetProcessId(out var pid); // AUDCLNT_S_NO_SINGLE_PROCESS to tez sukces
                        Check(control.GetSessionInstanceIdentifier(out var instance));

                        var volume = (ISimpleAudioVolume)session;
                        Check(volume.GetMasterVolume(out var level));
                        Check(volume.GetMute(out var muted));
                        var key = device.Id + "|" + instance;
                        if (sessionVolumes.Remove(key, out var duplicate)) Release(duplicate);
                        sessionVolumes[key] = volume;
                        kept = true;
                        list.Add(new AudioSession(key, (int)pid, device.Id, level, muted));
                    }
                    finally { if (!kept) Release(session); }
                }
            }
            finally
            {
                Release(sessions);
                Release(manager);
            }
        }
        return list;
    }

    public void SetSessionVolume(string key, float level) =>
        Check(Session(key).SetMasterVolume(Math.Clamp(level, 0f, 1f), 0));

    public void SetSessionMute(string key, bool mute) => Check(Session(key).SetMute(mute, 0));

    public IDisposable Watch(Action changed) => new Watcher(changed);

    /// <summary>Zdarzenia Core Audio (D41): zmiany urzadzen + mute / glosnosc kazdego aktywnego mikrofonu.
    /// Callbacki przychodza na watkach MTA; wlasny enumerator (nie dzielony z watkiem STA komend).</summary>
    private sealed class Watcher : IMMNotificationClient, IDisposable
    {
        private readonly Action changed;
        private readonly IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorClass();
        private readonly List<(IAudioEndpointVolume Endpoint, VolumeCallback Callback)> microphones = [];
        private readonly object gate = new();
        private bool disposed;

        public Watcher(Action changed)
        {
            this.changed = changed;
            Check(enumerator.RegisterEndpointNotificationCallback(this));
            try { Refresh(); }
            catch { Dispose(); throw; } // bez wiszacej rejestracji
        }

        // Nowa lista mikrofonow; nigdy w callbacku IMMNotificationClient (dokumentacja zabrania rejestracji tam)
        private void Refresh()
        {
            lock (gate)
            {
                if (disposed) return;
                UnregisterMicrophones();
                Check(enumerator.EnumAudioEndpoints((int)Flow.Capture, DEVICE_STATE_ACTIVE, out var collection));
                try
                {
                    Check(collection.GetCount(out var count));
                    for (uint i = 0; i < count; i++)
                    {
                        Check(collection.Item(i, out var device));
                        try
                        {
                            var iid = typeof(IAudioEndpointVolume).GUID;
                            if (device.Activate(ref iid, CLSCTX_ALL, 0, out var obj) < 0) continue;
                            var endpoint = (IAudioEndpointVolume)obj;
                            var callback = new VolumeCallback(changed);
                            if (endpoint.RegisterControlChangeNotify(callback) < 0) { Release(endpoint); continue; }
                            microphones.Add((endpoint, callback)); // zyje do Unregister - inaczej brak zdarzen
                        }
                        finally { Release(device); }
                    }
                }
                finally { Release(collection); }
            }
        }

        private void UnregisterMicrophones()
        {
            foreach (var (endpoint, callback) in microphones)
            {
                endpoint.UnregisterControlChangeNotify(callback);
                Release(endpoint);
            }
            microphones.Clear();
        }

        private void DevicesChanged()
        {
            changed();
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { Refresh(); }
                catch (Exception) { } // urzadzenie znika w trakcie - nastepne zdarzenie odswiezy
            });
        }

        public int OnDeviceStateChanged(string id, uint state) { DevicesChanged(); return S_OK; }
        public int OnDeviceAdded(string id) { DevicesChanged(); return S_OK; }
        public int OnDeviceRemoved(string id) { DevicesChanged(); return S_OK; }
        public int OnDefaultDeviceChanged(int flow, int role, string? id) { changed(); return S_OK; }
        public int OnPropertyValueChanged(string id, PROPERTYKEY key) => S_OK; // nazwy i formaty - bez wplywu na ikony

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed) return;
                disposed = true;
                UnregisterMicrophones();
                enumerator.UnregisterEndpointNotificationCallback(this);
                Release(enumerator);
            }
        }
    }

    private sealed class VolumeCallback(Action changed) : IAudioEndpointVolumeCallback
    {
        public int OnNotify(nint data)
        {
            changed();
            return S_OK;
        }
    }

    private ISimpleAudioVolume Session(string key)
    {
        if (!sessionVolumes.ContainsKey(key)) GetSessions();
        return sessionVolumes.TryGetValue(key, out var v) ? v : throw new InvalidOperationException("sesja audio zniknela: " + key);
    }

    private void WithEndpoint(string deviceId, Func<IAudioEndpointVolume, int> call)
    {
        var endpoint = (IAudioEndpointVolume)Activate(deviceId, typeof(IAudioEndpointVolume).GUID);
        try { Check(call(endpoint)); }
        finally { Release(endpoint); }
    }

    private object Activate(string deviceId, Guid iid)
    {
        Check(Enumerator.GetDevice(deviceId, out var device));
        try
        {
            Check(device.Activate(ref iid, CLSCTX_ALL, 0, out var obj));
            return obj;
        }
        finally { Release(device); }
    }

    private static string Id(IMMDevice device)
    {
        Check(device.GetId(out var id));
        return id;
    }

    private static string FriendlyName(IMMDevice device)
    {
        Check(device.OpenPropertyStore(STGM_READ, out var store));
        try
        {
            var key = PKEY_Device_FriendlyName;
            Check(store.GetValue(ref key, out var value));
            try
            {
                return value.vt == VT_LPWSTR ? Marshal.PtrToStringUni(value.pointer) ?? "" : "";
            }
            finally { PropVariantClear(ref value); }
        }
        finally { Release(store); }
    }

    private static void Check(int hr)
    {
        if (hr < 0) Marshal.ThrowExceptionForHR(hr);
    }

    // jedno Release na kazde otrzymanie obiektu (nie FinalRelease: RCW bywa wspoldzielony)
    private static void Release(object? com)
    {
        if (com is not null && Marshal.IsComObject(com)) Marshal.ReleaseComObject(com);
    }

    // --- stale i deklaracje COM ---

    private const int DEVICE_STATE_ACTIVE = 0x1;
    private const int CLSCTX_ALL = 0x17;
    private const int STGM_READ = 0;
    private const int S_OK = 0;
    private const int E_NOTFOUND = unchecked((int)0x80070490);
    private const int AudioSessionStateExpired = 2;
    private const ushort VT_LPWSTR = 31;

    private static readonly PROPERTYKEY PKEY_Device_FriendlyName =
        new() { fmtid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), pid = 14 };

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPERTYKEY
    {
        public Guid fmtid;
        public uint pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROPVARIANT
    {
        public ushort vt;
        public ushort reserved1, reserved2, reserved3;
        public nint pointer;
        public nint extra; // 24 B na x64
    }

    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PROPVARIANT value);

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumeratorClass;

    // CPolicyConfigClient - nieudokumentowany, uzywany przez Panel dzwieku (od Windows 7)
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]
    private class PolicyConfigClass;

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IMMNotificationClient client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IMMNotificationClient client);
    }

    [ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMNotificationClient
    {
        [PreserveSig] int OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string id, uint state);
        [PreserveSig] int OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int OnDefaultDeviceChanged(int flow, int role, [MarshalAs(UnmanagedType.LPWStr)] string? id);
        [PreserveSig] int OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string id, PROPERTYKEY key);
    }

    [ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolumeCallback
    {
        [PreserveSig] int OnNotify(nint data);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IMMDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int clsCtx, nint activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore store);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PROPERTYKEY key);
        [PreserveSig] int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioEndpointVolume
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

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        [PreserveSig] int GetAudioSessionControl(nint sessionGuid, uint flags, out nint control);
        [PreserveSig] int GetSimpleAudioVolume(nint sessionGuid, uint flags, out nint volume);
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int count);
        [PreserveSig] int GetSession(int index, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        // IAudioSessionControl
        [PreserveSig] int GetState(out int state);
        [PreserveSig] int GetDisplayName(out nint name);
        [PreserveSig] int SetDisplayName(nint name, nint context);
        [PreserveSig] int GetIconPath(out nint path);
        [PreserveSig] int SetIconPath(nint path, nint context);
        [PreserveSig] int GetGroupingParam(out Guid param);
        [PreserveSig] int SetGroupingParam(nint param, nint context);
        [PreserveSig] int RegisterAudioSessionNotification(nint client);
        [PreserveSig] int UnregisterAudioSessionNotification(nint client);
        // IAudioSessionControl2
        [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetProcessId(out uint pid);
        [PreserveSig] int IsSystemSoundsSession();
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISimpleAudioVolume
    {
        [PreserveSig] int SetMasterVolume(float level, nint context);
        [PreserveSig] int GetMasterVolume(out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, nint context);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    // Kolejnosc metod = vtable; uzywana tylko SetDefaultEndpoint
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPolicyConfig
    {
        [PreserveSig] int GetMixFormat();
        [PreserveSig] int GetDeviceFormat();
        [PreserveSig] int ResetDeviceFormat();
        [PreserveSig] int SetDeviceFormat();
        [PreserveSig] int GetProcessingPeriod();
        [PreserveSig] int SetProcessingPeriod();
        [PreserveSig] int GetShareMode();
        [PreserveSig] int SetShareMode();
        [PreserveSig] int GetPropertyValue();
        [PreserveSig] int SetPropertyValue();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, int role);
    }
}
