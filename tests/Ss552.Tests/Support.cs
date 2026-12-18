using System.Text.Json;

namespace Ss552.Tests;

/// <summary>Falszywa platforma: zapisuje kazde wywolanie, nic nie robi w Windows.</summary>
internal sealed class FakePlatform : IPlatform
{
    public List<string> Calls { get; } = [];
    public List<StartSpec> Starts { get; } = [];
    public List<WindowInfo> Windows { get; } = [];
    public List<WindowInfo> Activated { get; } = [];
    public List<WindowInfo> Minimized { get; } = [];
    public List<(string Match, byte[] Request, TimeSpan Wait)> HidRequests { get; } = [];
    /// <summary>Odpowiedz HID (czesc 8): (match, zadanie) -> odpowiedz albo null; domyslnie brak urzadzenia.</summary>
    public Func<string, byte[], byte[]?> HidHandler { get; set; } = (_, _) => null;
    public List<string> Opened { get; } = [];
    public List<ShortcutSpec> Shortcuts { get; } = [];
    public List<TimeSpan> Waits { get; } = [];
    public List<(string File, string Arguments, string? WorkingDirectory)> Hidden { get; } = [];
    public List<TimeSpan> HiddenTimeouts { get; } = [];
    public List<ProcInfo> Processes { get; } = [];
    public int ForegroundPid { get; set; }
    public Exception? StartThrows { get; set; }
    public Func<string, string, ProcessResult> RunHiddenHandler { get; set; } = (_, _) => new ProcessResult(1, "");

    public void Start(StartSpec spec)
    {
        Calls.Add($"Start:{spec.File} {spec.Arguments}");
        if (StartThrows is not null) throw StartThrows;
        Starts.Add(spec);
    }

    public ProcessResult RunHidden(string file, string arguments, string? workingDirectory, TimeSpan timeout)
    {
        Calls.Add($"RunHidden:{file} {arguments}");
        Hidden.Add((file, arguments, workingDirectory));
        HiddenTimeouts.Add(timeout);
        return RunHiddenHandler(file, arguments);
    }

    public int GetForegroundProcessId() => ForegroundPid;
    public IReadOnlyList<ProcInfo> GetProcesses() => Processes;
    public IReadOnlyList<WindowInfo> GetVisibleWindows() => Windows;

    public void Activate(WindowInfo window)
    {
        Calls.Add($"Activate:{window.Title}");
        Activated.Add(window);
    }

    public void Minimize(WindowInfo window)
    {
        Calls.Add($"Minimize:{window.Title}");
        Minimized.Add(window);
    }

    public byte[]? HidFeature(string match, byte[] request, TimeSpan wait)
    {
        Calls.Add($"Hid:{match} {request[7]:X2}/{request[8]:X2}");
        HidRequests.Add((match, (byte[])request.Clone(), wait));
        return HidHandler(match, request);
    }

    public void ShellOpen(string target)
    {
        Calls.Add($"ShellOpen:{target}");
        Opened.Add(target);
    }

    public void ToggleDesktop() => Calls.Add("ToggleDesktop");
    public void LockWorkStation() => Calls.Add("LockWorkStation");
    public void Suspend(bool hibernate) => Calls.Add($"Suspend:{hibernate}");
    public void MonitorsOff() => Calls.Add("MonitorsOff");

    public void Wait(TimeSpan time)
    {
        Calls.Add($"Wait:{time}");
        Waits.Add(time);
    }

    public void CreateShortcut(ShortcutSpec spec)
    {
        Calls.Add($"CreateShortcut:{spec.Path}");
        Shortcuts.Add(spec);
    }
}

/// <summary>Falszywe Core Audio: stan w pamieci, kazdy zapis w Writes.</summary>
internal sealed class FakeAudio : IAudio
{
    public List<AudioDevice> Render { get; } = [];
    public List<AudioDevice> Capture { get; } = [];
    public Dictionary<(Flow, Role), string> Defaults { get; } = [];
    public Dictionary<string, float> Volume { get; } = [];
    public Dictionary<string, bool> Mute { get; } = [];
    public List<AudioSession> Sessions { get; } = [];
    public List<string> Writes { get; } = [];
    public List<(string Id, Role Role)> DefaultSets { get; } = [];

    public FakeAudio AddRender(string id, string name) { Render.Add(new AudioDevice(id, name)); return this; }
    public FakeAudio AddCapture(string id, string name) { Capture.Add(new AudioDevice(id, name)); return this; }

    public FakeAudio AddSession(string key, int pid, string deviceId, float volume, bool muted = false)
    {
        Sessions.Add(new AudioSession(key, pid, deviceId, volume, muted));
        return this;
    }

    /// <summary>Domyslne wyjscie we wszystkich trzech rolach (jak zwykle w Windows).</summary>
    public FakeAudio DefaultRender(string id)
    {
        foreach (var r in Enum.GetValues<Role>()) Defaults[(Flow.Render, r)] = id;
        return this;
    }

    public AudioSession Session(string key) => Sessions.Single(s => s.Key == key);

    public IReadOnlyList<AudioDevice> GetDevices(Flow flow) => flow == Flow.Render ? Render : Capture;
    public string? GetDefaultId(Flow flow, Role role) => Defaults.GetValueOrDefault((flow, role));

    public void SetDefault(string deviceId, Role role)
    {
        Writes.Add($"SetDefault:{deviceId}:{role}");
        DefaultSets.Add((deviceId, role));
        Defaults[(Render.Any(d => d.Id == deviceId) ? Flow.Render : Flow.Capture, role)] = deviceId;
    }

    public bool GetMute(string deviceId) => Mute.GetValueOrDefault(deviceId);

    public void SetMute(string deviceId, bool mute)
    {
        Writes.Add($"SetMute:{deviceId}:{mute}");
        Mute[deviceId] = mute;
    }

    public float GetVolume(string deviceId) => Volume.GetValueOrDefault(deviceId, 0.5f);

    public void SetVolume(string deviceId, float level)
    {
        Writes.Add(FormattableString.Invariant($"SetVolume:{deviceId}:{level:0.00}"));
        Volume[deviceId] = level;
    }

    public IReadOnlyList<AudioSession> GetSessions() => [.. Sessions];

    public void SetSessionVolume(string key, float level)
    {
        Writes.Add(FormattableString.Invariant($"SetSessionVolume:{key}:{level:0.00}"));
        var i = Sessions.FindIndex(s => s.Key == key);
        Sessions[i] = Sessions[i] with { Volume = level };
    }

    public void SetSessionMute(string key, bool mute)
    {
        Writes.Add($"SetSessionMute:{key}:{mute}");
        var i = Sessions.FindIndex(s => s.Key == key);
        Sessions[i] = Sessions[i] with { Muted = mute };
    }

    // --- Watch (czesc 6, D41): licznik wywolan / zwolnien, powiadomienie recznie przez Notify ---
    private int watchCalls, watchDisposals;
    private volatile Action? watcher;

    public int WatchCalls => Volatile.Read(ref watchCalls);
    public int WatchDisposals => Volatile.Read(ref watchDisposals);
    public Exception? WatchError { get; set; }

    public IDisposable Watch(Action changed)
    {
        Interlocked.Increment(ref watchCalls);
        if (WatchError is { } e) throw e;
        watcher = changed;
        return new Disposer(() =>
        {
            watcher = null;
            Interlocked.Increment(ref watchDisposals);
        });
    }

    /// <summary>Powiadomienie jak z Core Audio (z watku wywolujacego).</summary>
    public void Notify() => watcher?.Invoke();

    private sealed class Disposer(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}

/// <summary>Katalog tymczasowy z config.json + falszywa platforma + App.</summary>
internal sealed class TestEnv : IDisposable
{
    public const string ExePath = @"C:\app\ss552.exe";

    public string Dir { get; }
    public AppPaths Paths { get; }
    public FakePlatform P { get; } = new();
    public FakeAudio A { get; } = new();

    /// <param name="config">Obiekt serializowany do config.json (np. new { project = dir }); null = brak pliku.</param>
    public TestEnv(object? config = null)
    {
        Dir = Path.Combine(Path.GetTempPath(), "ss552-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dir);
        // plik stanu cooler w katalogu testu, nigdy w prawdziwym %ProgramData% (czesc 7)
        Paths = new AppPaths(Path.Combine(Dir, "appdata")) { CoolerStateFile = Path.Combine(Dir, "programdata", "cooler.json") };
        if (config is not null) WriteConfig(JsonSerializer.Serialize(config));
    }

    public void WriteConfig(string json)
    {
        Directory.CreateDirectory(Paths.Directory);
        File.WriteAllText(Paths.ConfigFile, json);
    }

    /// <summary>Tworzy podkatalog w katalogu testu (np. "Semestr 5") i zwraca pelna sciezke.</summary>
    public string MakeDir(string name)
    {
        var path = Path.Combine(Dir, name);
        Directory.CreateDirectory(path);
        return path;
    }

    public string MakeFile(string dir, string name)
    {
        var path = Path.Combine(dir, name);
        File.WriteAllText(path, "");
        return path;
    }

    public int Run(params string[] args) => new App(P, Paths, ExePath, A).Run(args);

    public string Log => File.Exists(Paths.LogFile) ? File.ReadAllText(Paths.LogFile) : "";

    public void Dispose()
    {
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
