using System.Collections.Concurrent;

namespace Ss552.Core;

/// <summary>Komenda gestu do wykonania na kontekscie (D43).</summary>
public sealed record GestureCommand(string Context, string[] Command);

/// <summary>Gesty przyciskow power (x2 sen, 2 s restart) i git-status (krotko status, 2 s pull) - D43.
/// Czasy = chwile odbioru zdarzen; bez wlasnego zegara. Tylko watek STA.</summary>
public sealed class Gestures
{
    public static readonly TimeSpan Hold = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan DoubleWindow = TimeSpan.FromMilliseconds(400);

    private const string Git = PluginActions.Prefix + "git-status";

    // Down = trzymany od; Consumed = naciskniecie juz wykonane (przytrzymanie / sen); LastUp = koniec krotkiego (pierwsze z podwojnego)
    private sealed class Press(string action)
    {
        public string Action { get; } = action;
        public DateTimeOffset? Down;
        public bool Consumed;
        public DateTimeOffset? LastUp;
    }

    private readonly Dictionary<string, Press> presses = [];

    /// <summary>Czy akcja ma gesty (power, git-status).</summary>
    public static bool Handles(string? action) => action is PluginActions.Power or Git;

    /// <summary>keyDown / keyUp / willDisappear akcji z gestem odebrane w chwili at; najpierw przytrzymania z terminem &lt;= at.</summary>
    public IReadOnlyList<GestureCommand> Handle(PluginEvent e, DateTimeOffset at)
    {
        var result = Due(at).ToList();
        if (!Handles(e.Action) || e.Context is not { } ctx) return result;
        if (e.Event == "willDisappear")
        {
            presses.Remove(ctx); // zgubione keyUp nie moze zrestartowac PC
            return result;
        }
        if (!presses.TryGetValue(ctx, out var p)) presses[ctx] = p = new Press(e.Action!);

        if (e.Event == "keyDown")
        {
            var second = p.Action == PluginActions.Power && p.LastUp is { } up && at - up <= DoubleWindow;
            (p.Down, p.Consumed, p.LastUp) = (at, second, null);
            if (second) result.Add(new GestureCommand(ctx, ["sleep"]));
        }
        else if (e.Event == "keyUp" && p.Down is not null)
        {
            if (!p.Consumed && p.Action == Git) result.Add(new GestureCommand(ctx, ["git-status"]));
            p.LastUp = !p.Consumed && p.Action == PluginActions.Power ? at : null;
            p.Down = null;
        }
        return result;
    }

    /// <summary>Przytrzymania, ktorych termin minal do now (kazde raz).</summary>
    public IReadOnlyList<GestureCommand> Due(DateTimeOffset now)
    {
        var result = new List<GestureCommand>();
        foreach (var (ctx, p) in presses)
        {
            if (p.Consumed || p.Down is not { } down || now - down < Hold) continue;
            p.Consumed = true;
            result.Add(new GestureCommand(ctx, [p.Action == Git ? "git-pull" : "restart"]));
        }
        return result;
    }

    /// <summary>Najblizszy termin przytrzymania; null = nic nie czeka.</summary>
    public DateTimeOffset? Next()
    {
        DateTimeOffset? next = null;
        foreach (var p in presses.Values)
            if (!p.Consumed && p.Down is { } down && (next is null || down + Hold < next)) next = down + Hold;
        return next;
    }
}

/// <summary>Ikony stanu mic / output / cooler (D39-D42, D53): widoczne konteksty, odczyt tylko po zmianie, obraz tylko przy nowym stanie. Tylko watek STA.</summary>
/// <param name="read">"mic" / "output" / "cooler" -> nazwa stanu (App.ButtonState).</param>
public sealed class StateIcons(Func<string, string> read, FileLog log)
{
    public static IReadOnlyList<string> States { get; } =
        ["mic-on", "mic-off", "mic-brak", "output-sluchawki", "output-glosniki", "output-bez-arctis", "output-inne",
         "cooler-on", "cooler-off", "cooler-brak"];

    private static readonly string[] AudioActions = ["mic", "output"];

    private static readonly ConcurrentDictionary<string, string> Images = new();

    private readonly Dictionary<string, string> visible = [];   // kontekst -> "mic" / "output"
    private readonly Dictionary<string, string> sent = [];      // kontekst -> wyslany stan
    private readonly Dictionary<string, string> current = [];   // akcja -> ostatnio odczytany stan
    // akcje do odczytu przy Tick; osobno, bo odczyt cooler moze uruchomic pomocnika (D53)
    private readonly HashSet<string> dirty = [];

    /// <summary>Czy akcja ma ikone stanu (local.ss552.mic, local.ss552.output, local.ss552.cooler).</summary>
    public static bool Handles(string? action) =>
        action is PluginActions.Prefix + "mic" or PluginActions.Prefix + "output" or PluginActions.Prefix + "cooler";

    /// <summary>PNG stanu z zasobow jako data:image/png;base64.</summary>
    public static string Image(string state) => Images.GetOrAdd(state, s =>
    {
        using var png = typeof(StateIcons).Assembly.GetManifestResourceStream("Ss552.Core.ikony." + s + ".png")
            ?? throw new InvalidOperationException("brak ikony stanu " + s);
        using var ms = new MemoryStream();
        png.CopyTo(ms);
        return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
    });

    /// <summary>willAppear; akcje bez ikony stanu sa pomijane.</summary>
    public void Appear(string action, string context)
    {
        if (!Handles(action)) return;
        var name = action[PluginActions.Prefix.Length..];
        visible[context] = name;
        sent.Remove(context); // host pokazuje obraz z profilu - wyslac od nowa
        dirty.Add(name);      // swiezy odczyt na wypadek zgubionego zdarzenia
    }

    public void Disappear(string context)
    {
        visible.Remove(context);
        sent.Remove(context);
    }

    /// <summary>Stan audio mogl sie zmienic (powiadomienie, komenda mic / output) - nowy odczyt mic / output przy Tick.</summary>
    public void Changed() => dirty.UnionWith(AudioActions);

    /// <summary>Stan jednej akcji mogl sie zmienic (komenda cooler, D53).</summary>
    public void Changed(string action) => dirty.Add(action);

    /// <summary>Obrazy do wyslania teraz (odczyt tylko, gdy cos sie zmienilo).</summary>
    public IReadOnlyList<StripImage> Tick()
    {
        if (visible.Count == 0) return [];
        if (dirty.Count > 0)
        {
            foreach (var action in visible.Values.Distinct().Where(dirty.Contains).ToList())
            {
                try
                {
                    var state = read(action);
                    if (States.Contains(state)) current[action] = state;
                    else log.Warn($"ikona stanu: nieznany stan {state}");
                }
                catch (Exception ex) { log.Warn($"ikona stanu {action}: {ex.Message}"); }
            }
            dirty.Clear();
        }
        var images = new List<StripImage>();
        foreach (var (context, action) in visible)
        {
            if (!current.TryGetValue(action, out var state) || sent.GetValueOrDefault(context) == state) continue;
            sent[context] = state;
            images.Add(new StripImage(context, Image(state)));
        }
        return images;
    }
}
