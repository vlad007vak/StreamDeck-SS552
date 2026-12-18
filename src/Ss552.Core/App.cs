using System.Text;

namespace Ss552.Core;

/// <summary>Bledne uzycie (komenda, argument, nazwa) -> kod Usage.</summary>
public sealed class UsageException(string message) : Exception(message);

/// <summary>Wejscie CLI: ss552.exe &lt;komenda&gt; [argumenty] (SPEC 1.3).</summary>
public sealed class App(IPlatform platform, AppPaths paths, string? exePath = null, IAudio? audio = null, ISensors? sensors = null)
{
    public const int Ok = 0;
    public const int Error = 1;
    public const int Usage = 2;

    private readonly FileLog log = new(paths.LogFile);

    public int Run(string[] args)
    {
        try
        {
            if (args.Length == 0) throw new UsageException("brak komendy; uzycie: ss552.exe <komenda> [argumenty]");
            // tryb pluginu: kazde zdarzenie -> Run(komenda) w tym samym procesie (D12)
            if (PluginArgs.IsPluginMode(args))
            {
                var strip = sensors is null ? null : new Strip(sensors, TimeProvider.System, Location, log);
                var icons = audio is null ? null : new StateIcons(ButtonState, log);
                // sciezka HeadsetControl z konfigu przy kazdym odczycie - zmiana bez restartu (D62)
                var reader = new BatteryReader(platform, () => ConfigLoader.Load(paths.ConfigFile).HeadsetControl, log);
                var battery = new BatteryButton(reader.Read, TimeProvider.System, log);
                return new PluginHost(Run, log, strip, Level, icons, audio is null ? null : audio.Watch, battery: battery)
                    .RunAsync(PluginArgs.Parse(args)).GetAwaiter().GetResult();
            }
            var config = ConfigLoader.Load(paths.ConfigFile);
            Execute(args[0].ToLowerInvariant(), args[1..], config);
            return Ok;
        }
        catch (Exception e) when (e is UsageException or ConfigException)
        {
            log.Error(e.Message);
            return Usage;
        }
        catch (CoolerException e)
        {
            log.Error("cooler: " + e.Message); // komunikat pomocnika albo "brak pomocnika" (D52, D54)
            return Error;
        }
        catch (Exception e)
        {
            // volume bez kroku: obroty pokretla daja rozne kroki, a wpis ma sie sklejac (D47, R6.8)
            var what = args is ["volume", var target, _] ? "volume " + target : string.Join(' ', args);
            log.Error($"{what}: {e.GetType().Name}: {e.Message}");
            return Error;
        }
    }

    private void Execute(string command, string[] rest, Ss552Config c)
    {
        switch (command)
        {
            case "app": RunApp(c, Arg(rest, "app <nazwa>")); break;
            case "open": Open(c, Arg(rest, "open <klucz>")); break;
            case "vs": Vs(c); break;
            case "vscode": platform.Start(new StartSpec(c.VsCode, Cmd.Quote(ProjectDir(c)))); break;
            case "terminal": Terminal(c, ""); break;
            case "claude-code": Terminal(c, Cmd.Quote(c.ClaudeCode)); break;
            case "git-status": Terminal(c, "cmd /k \"git fetch && git status\""); break;
            case "git-pull": Terminal(c, "cmd /k \"git pull --ff-only\""); break; // nigdy bez --ff-only
            case "build-test": Terminal(c, "cmd /k \"dotnet build && dotnet test\""); break;
            case "github": Github(c); break;
            case "lock": platform.LockWorkStation(); break;
            case "desktop": platform.ToggleDesktop(); break;
            case "screens-off":
                platform.Wait(TimeSpan.FromSeconds(1)); // puszczenie klawisza nie budzi ekranow
                platform.MonitorsOff();
                break;
            case "sleep": platform.Suspend(hibernate: false); break;
            case "restart": platform.Start(new StartSpec("shutdown.exe", "/r /t 0", Hidden: true)); break;
            case "mic": Audio(c).Mic(); break;
            case "output": Audio(c).Output(); break;
            case "volume": Audio(c).Volume(Arg(rest, "volume <cel> <n>").ToLowerInvariant(), Arg(rest[1..], "volume <cel> <n>")); break;
            case "mute": Audio(c).Mute(Arg(rest, "mute <cel>").ToLowerInvariant()); break;
            case "cooler": Cooler().Toggle(); break;
            case "bateria": Battery(c, rest); break;
            case "shortcuts": Shortcuts(); break;
            case "diag": Diag(c); break;
            case "plugin-manifest": PluginManifest.Write(Arg(rest, "plugin-manifest <folder>")); break;
            case "profile": log.Info("profile: zapisano " + ProfileWriter.Write(Arg(rest, "profile <folder StreamDock>"), platform)); break;
            default: throw new UsageException("nieznana komenda: " + command);
        }
    }

    /// <summary>Poziom celu pokretla do OSD (D30); tylko odczyt.</summary>
    public KnobLevel Level(string target) => Audio(ConfigLoader.Load(paths.ConfigFile)).Level(target.ToLowerInvariant());

    /// <summary>Stan ikony przycisku mic / output (D39, D40) albo cooler (D53); EC tylko przez zadanie "Cooler stan".</summary>
    public string ButtonState(string action) => action.ToLowerInvariant() == "cooler"
        ? Cooler().Icon()
        : Audio(ConfigLoader.Load(paths.ConfigFile)).State(action.ToLowerInvariant());

    private CoolerCommand Cooler() => new(platform, paths.CoolerStateFile);

    // Wspolrzedne pogody czytane przy kazdym zapytaniu (zmiana w config.json bez restartu, D15)
    private (double, double) Location()
    {
        var w = ConfigLoader.Load(paths.ConfigFile).Weather;
        return (w.Latitude, w.Longitude);
    }

    private AudioCommands Audio(Ss552Config c) =>
        new(platform, audio ?? throw new InvalidOperationException("audio niedostepne"), c.Audio, log);

    private static string Arg(string[] rest, string usage) =>
        rest.Length > 0 && rest[0].Length > 0 ? rest[0] : throw new UsageException("brak argumentu; uzycie: " + usage);

    private static string ProjectDir(Ss552Config c) =>
        Directory.Exists(c.Project) ? c.Project : throw new DirectoryNotFoundException("folder projektu nie istnieje: " + c.Project);

    private static string ProcessName(AppEntry e) =>
        e.Process.Length > 0 ? e.Process : Path.GetFileNameWithoutExtension(e.Path);

    private void RunApp(Ss552Config c, string name)
    {
        if (!c.Apps.TryGetValue(name, out var app)) throw new UsageException("nieznana aplikacja: " + name);
        var process = ProcessName(app);
        var window = platform.GetVisibleWindows()
            .FirstOrDefault(w => string.Equals(w.ProcessName, process, StringComparison.OrdinalIgnoreCase));
        if (window is not null)
            Show(window);
        else
            platform.Start(new StartSpec(app.Path, app.Arguments, UseShell: true)); // z zasobnika: druga instancja pokazuje okno
    }

    // Okno juz na pierwszym planie -> zwin do paska zadan, inaczej na wierzch (D67)
    private void Show(WindowInfo window)
    {
        if (platform.GetForegroundProcessId() == window.ProcessId) platform.Minimize(window);
        else platform.Activate(window);
    }

    private void Battery(Ss552Config c, string[] rest)
    {
        if (rest.Length > 0) throw new UsageException("bateria nie ma argumentow");
        var reader = new BatteryReader(platform, () => c.HeadsetControl, log);
        log.Info($"bateria: arctis {reader.Arctis().Describe()} | razer {reader.Razer().Describe()}");
    }

    private void Open(Ss552Config c, string key)
    {
        if (!c.Links.TryGetValue(key, out var target)) throw new UsageException("nieznany klucz open: " + key);
        if (Path.IsPathFullyQualified(target) && !Directory.Exists(target) && !File.Exists(target))
            throw new DirectoryNotFoundException("nie istnieje: " + target);
        platform.ShellOpen(target);
    }

    private void Vs(Ss552Config c)
    {
        var dir = ProjectDir(c);
        var solution = Solutions.Pick(dir, out var warning);
        if (warning is not null) log.Warn(warning);
        if (solution is not null)
        {
            var name = Path.GetFileNameWithoutExtension(solution);
            var window = platform.GetVisibleWindows().FirstOrDefault(w =>
                string.Equals(w.ProcessName, "devenv", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(w.Title, name, StringComparison.OrdinalIgnoreCase)
                    || w.Title.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase)));
            if (window is not null)
            {
                Show(window);
                return;
            }
        }
        platform.Start(new StartSpec(c.VisualStudio, Cmd.Quote(solution ?? dir)));
    }

    private void Terminal(Ss552Config c, string command)
    {
        var args = "-d " + Cmd.Quote(ProjectDir(c));
        platform.Start(new StartSpec(c.Terminal, command.Length > 0 ? args + " " + command : args));
    }

    private void Github(Ss552Config c)
    {
        string? url = null;
        try
        {
            var r = platform.RunHidden("git", "remote get-url origin", ProjectDir(c), TimeSpan.FromSeconds(5));
            if (r.ExitCode == 0) url = GitRemote.ToWebUrl(r.Output);
            else log.Warn("github: brak origin, otwieram github.com");
        }
        catch (Exception e)
        {
            log.Warn($"github: {e.Message}; otwieram github.com");
        }
        platform.ShellOpen(url ?? "https://github.com");
    }

    private void Shortcuts()
    {
        var exe = exePath ?? throw new InvalidOperationException("nieznana sciezka ss552.exe");
        Directory.CreateDirectory(paths.ShortcutsDir);
        // tylko wlasne nazwy z katalogu; obce pliki w folderze zostaja
        foreach (var s in ShortcutCatalog.Build(exe, paths.ShortcutsDir)) platform.CreateShortcut(s);
    }

    private void Diag(Ss552Config c)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"SS-552 diag {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        sb.AppendLine($"exe:    {exePath}");
        sb.AppendLine($"config: {paths.ConfigFile}");
        sb.AppendLine($"log:    {paths.LogFile}");
        sb.AppendLine();
        sb.AppendLine($"project      {State(c.Project)}  {c.Project}");
        sb.AppendLine($"visualStudio {State(c.VisualStudio)}  {c.VisualStudio}");
        sb.AppendLine($"vsCode       {State(c.VsCode)}  {c.VsCode}");
        sb.AppendLine($"terminal     {State(c.Terminal)}  {c.Terminal}");
        sb.AppendLine($"claudeCode   {State(c.ClaudeCode)}  {c.ClaudeCode}");

        var windows = platform.GetVisibleWindows();
        sb.AppendLine().AppendLine("apps (stan sciezki, widoczne okno procesu):");
        foreach (var (name, app) in c.Apps.OrderBy(a => a.Key))
        {
            var process = ProcessName(app);
            var hasWindow = windows.Any(w => string.Equals(w.ProcessName, process, StringComparison.OrdinalIgnoreCase));
            sb.AppendLine($"  {name,-10} {State(app.Path)}  okno:{(hasWindow ? "tak" : "nie")}  [{process}]  {app.Path} {app.Arguments}");
        }

        sb.AppendLine().AppendLine("links:");
        foreach (var (key, target) in c.Links.OrderBy(l => l.Key))
            sb.AppendLine($"  {key,-10} {State(target)}  {target}");

        if (audio is not null) DiagAudio(sb, windows);

        sb.AppendLine().AppendLine("widoczne okna:");
        foreach (var w in windows) sb.AppendLine($"  {w.ProcessName,-20} pid {w.ProcessId,-6} {w.Title}");

        Directory.CreateDirectory(paths.Directory);
        File.WriteAllText(paths.DiagFile, sb.ToString());
        platform.ShellOpen(paths.DiagFile);
    }

    private void DiagAudio(StringBuilder sb, IReadOnlyList<WindowInfo> windows)
    {
        try
        {
            foreach (var flow in new[] { Flow.Render, Flow.Capture })
            {
                var defaults = Enum.GetValues<Role>().ToDictionary(r => r, r => audio!.GetDefaultId(flow, r));
                sb.AppendLine().AppendLine(flow == Flow.Render
                    ? "audio - wyjscia (C = Console, M = Multimedia, K = Communications):"
                    : "audio - nagrywanie (C = Console, M = Multimedia, K = Communications):");
                foreach (var d in audio!.GetDevices(flow))
                {
                    var roles = string.Concat(Enum.GetValues<Role>().Select(r =>
                        defaults[r] != d.Id ? '-' : r switch { Role.Console => 'C', Role.Multimedia => 'M', _ => 'K' }));
                    sb.AppendLine($"  [{roles}] {audio.GetVolume(d.Id) * 100,3:0}%  wycisz:{(audio.GetMute(d.Id) ? "tak" : "nie")}  {d.Name}");
                }
            }

            var names = platform.GetProcesses().GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First().Name);
            var devices = audio!.GetDevices(Flow.Render).ToDictionary(d => d.Id, d => d.Name);
            sb.AppendLine().AppendLine("sesje audio:");
            foreach (var s in audio.GetSessions())
                sb.AppendLine($"  {names.GetValueOrDefault(s.ProcessId, "?"),-30} pid {s.ProcessId,-6} {s.Volume * 100,3:0}%  wycisz:{(s.Muted ? "tak" : "nie")}  {devices.GetValueOrDefault(s.DeviceId, s.DeviceId)}");
        }
        catch (Exception e)
        {
            sb.AppendLine("audio: blad " + e.Message);
        }
    }

    // OK / BRAK dla sciezek; adresy, URI i nazwy z PATH bez sprawdzania
    private static string State(string target) =>
        !Path.IsPathFullyQualified(target) ? "--  "
        : File.Exists(target) || Directory.Exists(target) ? "OK  " : "BRAK";
}
