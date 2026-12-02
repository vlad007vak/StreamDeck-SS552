using System.Text.Json;

namespace Ss552.Tests;

/// <summary>Falszywa platforma: zapisuje kazde wywolanie, nic nie robi w Windows.</summary>
internal sealed class FakePlatform : IPlatform
{
    public List<string> Calls { get; } = [];
    public List<StartSpec> Starts { get; } = [];
    public List<WindowInfo> Windows { get; } = [];
    public List<WindowInfo> Activated { get; } = [];
    public List<string> Opened { get; } = [];
    public List<ShortcutSpec> Shortcuts { get; } = [];
    public List<TimeSpan> Waits { get; } = [];
    public List<(string File, string Arguments, string? WorkingDirectory)> Hidden { get; } = [];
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

/// <summary>Katalog tymczasowy z config.json + falszywa platforma + App.</summary>
internal sealed class TestEnv : IDisposable
{
    public const string ExePath = @"C:\app\ss552.exe";

    public string Dir { get; }
    public AppPaths Paths { get; }
    public FakePlatform P { get; } = new();

    /// <param name="config">Obiekt serializowany do config.json (np. new { project = dir }); null = brak pliku.</param>
    public TestEnv(object? config = null)
    {
        Dir = Path.Combine(Path.GetTempPath(), "ss552-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Dir);
        Paths = new AppPaths(Path.Combine(Dir, "appdata"));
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

    public int Run(params string[] args) => new App(P, Paths, ExePath).Run(args);

    public string Log => File.Exists(Paths.LogFile) ? File.ReadAllText(Paths.LogFile) : "";

    public void Dispose()
    {
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
