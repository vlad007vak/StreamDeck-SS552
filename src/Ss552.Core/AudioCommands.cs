using System.Globalization;

namespace Ss552.Core;

/// <summary>Komendy dzwieku (SPEC czesc 2): mic, output, volume, mute.</summary>
internal sealed class AudioCommands(IPlatform platform, IAudio audio, AudioConfig cfg, FileLog log)
{
    private const string Targets = "master, spotify, discord, foreground";

    public void Mic()
    {
        // urzadzenie z konfigu, nie domyslne (K2.1)
        var mic = AudioDevices.Find(audio.GetDevices(Flow.Capture), cfg.Microphone)
            ?? throw new InvalidOperationException("brak mikrofonu: " + cfg.Microphone);
        audio.SetMute(mic.Id, !audio.GetMute(mic.Id));
    }

    public void Output()
    {
        var devices = audio.GetDevices(Flow.Render);
        var headphones = AudioDevices.Find(devices, cfg.Headphones);
        var speakers = AudioDevices.Find(devices, cfg.Speakers);
        var current = audio.GetDefaultId(Flow.Render, Role.Console);

        AudioDevice target;
        if (headphones is not null && headphones.Id == current)
            target = speakers ?? throw new InvalidOperationException("brak glosnikow: " + cfg.Speakers);
        else if (headphones is not null)
            target = headphones;
        else
        {
            target = speakers ?? throw new InvalidOperationException($"brak urzadzen: {cfg.Headphones}, {cfg.Speakers}");
            log.Warn($"{cfg.Headphones} niedostepne - wyjscie: {speakers.Name}");
        }

        // tylko Console i Multimedia; Communications (Discord) zostaje bez zmian (SPEC §5)
        audio.SetDefault(target.Id, Role.Console);
        audio.SetDefault(target.Id, Role.Multimedia);
    }

    public void Volume(string target, string steps)
    {
        CheckTarget(target);
        if (!int.TryParse(steps, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n))
            throw new UsageException("zla liczba krokow: " + steps);
        var delta = n * cfg.StepPercent;

        if (target == "master")
        {
            var id = DefaultOutput();
            audio.SetVolume(id, Step(audio.GetVolume(id), delta));
            return;
        }
        var sessions = Sessions(target);
        // wszystkie sesje celu na jeden poziom - od najglosniejszej
        var level = Step(sessions.Max(s => s.Volume), delta);
        foreach (var s in sessions) audio.SetSessionVolume(s.Key, level);
    }

    public void Mute(string target)
    {
        CheckTarget(target);
        if (target == "master")
        {
            var id = DefaultOutput();
            audio.SetMute(id, !audio.GetMute(id));
            return;
        }
        var sessions = Sessions(target);
        var mute = sessions.Any(s => !s.Muted); // stan mieszany -> wycisz wszystko
        foreach (var s in sessions) audio.SetSessionMute(s.Key, mute);
    }

    /// <summary>Poziom celu do OSD (D30): te same sesje co volume, tylko odczyt.</summary>
    public KnobLevel Level(string target)
    {
        CheckTarget(target);
        if (target == "master")
        {
            var id = audio.GetDefaultId(Flow.Render, Role.Console);
            return id is null
                ? new KnobLevel(StripSvg.Label(target), null, false)
                : new KnobLevel(StripSvg.Label(target), Percent(audio.GetVolume(id)), audio.GetMute(id));
        }
        var (found, fg) = Find(target);
        var label = target != "foreground" ? StripSvg.Label(target)
            : fg is { Name.Length: > 0 } ? char.ToUpperInvariant(fg.Name[0]) + fg.Name[1..]
            : StripSvg.Label(target);
        return found.Count == 0
            ? new KnobLevel(label, null, false)
            : new KnobLevel(label, Percent(found.Max(s => s.Volume)), found.All(s => s.Muted));
    }

    /// <summary>Stan ikony przycisku (D39): mic -> mic-on|mic-off|mic-brak, output -> output-sluchawki|-glosniki|-bez-arctis|-inne. Tylko odczyt.</summary>
    public string State(string action)
    {
        // niejednoznaczna nazwa (Find rzuca) -> stan "nie wiadomo", ikona nigdy nie rzuca
        try
        {
            if (action == "mic")
            {
                var mic = AudioDevices.Find(audio.GetDevices(Flow.Capture), cfg.Microphone);
                return mic is null ? "mic-brak" : audio.GetMute(mic.Id) ? "mic-off" : "mic-on";
            }
            if (action != "output") throw new UsageException("nieznany stan przycisku: " + action);
            var devices = audio.GetDevices(Flow.Render);
            var headphones = AudioDevices.Find(devices, cfg.Headphones);
            var speakers = AudioDevices.Find(devices, cfg.Speakers);
            var current = audio.GetDefaultId(Flow.Render, Role.Console);
            if (current is null) return "output-inne";
            if (current == headphones?.Id) return "output-sluchawki";
            if (current == speakers?.Id) return headphones is null ? "output-bez-arctis" : "output-glosniki";
            return "output-inne";
        }
        catch (InvalidOperationException)
        {
            return action == "mic" ? "mic-brak" : "output-inne";
        }
    }

    private static int Percent(float level) => (int)Math.Round(level * 100);

    private static void CheckTarget(string target)
    {
        if (target is not ("master" or "spotify" or "discord" or "foreground"))
            throw new UsageException($"nieznany cel: {target} ({Targets})");
    }

    private static float Step(float current, int deltaPercent) =>
        Math.Clamp((int)Math.Round(current * 100) + deltaPercent, 0, 100) / 100f;

    private string DefaultOutput() =>
        audio.GetDefaultId(Flow.Render, Role.Console) ?? throw new InvalidOperationException("brak domyslnego wyjscia");

    private List<AudioSession> Sessions(string target)
    {
        var (found, fg) = Find(target);
        if (found.Count > 0) return found;
        var label = target switch
        {
            "spotify" => cfg.Spotify,
            "discord" => cfg.Discord,
            _ => fg is null ? "brak okna na wierzchu" : $"{fg.Name} (pid {fg.Id})",
        };
        throw new InvalidOperationException("brak dzwieku: " + label);
    }

    // Sesje celu + proces z przodu (tylko dla foreground)
    private (List<AudioSession> Found, ProcInfo? Foreground) Find(string target)
    {
        var all = audio.GetSessions();
        var procs = platform.GetProcesses();
        return target switch
        {
            "spotify" => (ByName(all, procs, cfg.Spotify), null),
            "discord" => (ByName(all, procs, cfg.Discord), null),
            _ => Foreground(all, procs),
        };
    }

    private static List<AudioSession> Of(IReadOnlyList<AudioSession> all, IEnumerable<int> pids)
    {
        var set = pids.ToHashSet();
        return all.Where(s => set.Contains(s.ProcessId)).ToList();
    }

    private static List<AudioSession> ByName(IReadOnlyList<AudioSession> all, IReadOnlyList<ProcInfo> procs, string name) =>
        Of(all, procs.Where(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)).Select(p => p.Id));

    // K2.4: wlasne sesje -> potomkowie -> przodkowie (bez explorera) -> ta sama nazwa exe
    private (List<AudioSession>, ProcInfo?) Foreground(IReadOnlyList<AudioSession> all, IReadOnlyList<ProcInfo> procs)
    {
        var fg = platform.GetForegroundProcessId();
        var byId = procs.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First());
        if (!byId.TryGetValue(fg, out var me) || fg <= 4) return ([], null);

        var own = Of(all, [fg]);
        if (own.Count > 0 || IsExplorer(me)) return (own, me); // pulpit: nie ruszac potomkow explorera

        // shortcut: PID moze byc uzyty ponownie (dziecko martwego rodzica o tym samym PID); bez czasow startu, rzadkie
        foreach (var pids in new[] { Descendants(fg, procs), Ancestors(fg, byId) })
        {
            var hit = Of(all, pids);
            if (hit.Count > 0) return (hit, me);
        }
        return (ByName(all, procs, me.Name), me);
    }

    private static bool IsExplorer(ProcInfo p) => string.Equals(p.Name, "explorer", StringComparison.OrdinalIgnoreCase);

    private static List<int> Descendants(int root, IReadOnlyList<ProcInfo> procs)
    {
        var children = procs.ToLookup(p => p.ParentId, p => p.Id);
        var seen = new HashSet<int> { root };
        var queue = new Queue<int>([root]);
        var result = new List<int>();
        while (queue.TryDequeue(out var pid))
            foreach (var child in children[pid])
                if (seen.Add(child))
                {
                    result.Add(child);
                    queue.Enqueue(child);
                }
        return result;
    }

    private static List<int> Ancestors(int pid, Dictionary<int, ProcInfo> byId)
    {
        var seen = new HashSet<int> { pid };
        var result = new List<int>();
        while (byId.TryGetValue(pid, out var p) && byId.TryGetValue(p.ParentId, out var parent)
               && seen.Add(parent.Id) && !IsExplorer(parent) && parent.Id > 4)
        {
            result.Add(parent.Id);
            pid = parent.Id;
        }
        return result;
    }
}
