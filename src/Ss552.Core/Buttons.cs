namespace Ss552.Core;

/// <summary>Komenda gestu do wykonania na kontekscie (D43).</summary>
public sealed record GestureCommand(string Context, string[] Command);

/// <summary>Gesty przyciskow power (x2 sen, 2 s restart) i git-status (krotko status, 2 s pull) - D43.
/// Czasy = chwile odbioru zdarzen; bez wlasnego zegara. Tylko watek STA.</summary>
public sealed class Gestures
{
    public static readonly TimeSpan Hold = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan DoubleWindow = TimeSpan.FromMilliseconds(400);

    /// <summary>Czy akcja ma gesty (power, git-status).</summary>
    public static bool Handles(string? action) => throw new NotImplementedException("E6.3");

    /// <summary>keyDown / keyUp / willDisappear akcji z gestem odebrane w chwili at; najpierw przytrzymania z terminem &lt;= at.</summary>
    public IReadOnlyList<GestureCommand> Handle(PluginEvent e, DateTimeOffset at) => throw new NotImplementedException("E6.3");

    /// <summary>Przytrzymania, ktorych termin minal do now (kazde raz).</summary>
    public IReadOnlyList<GestureCommand> Due(DateTimeOffset now) => throw new NotImplementedException("E6.3");

    /// <summary>Najblizszy termin przytrzymania; null = nic nie czeka.</summary>
    public DateTimeOffset? Next() => throw new NotImplementedException("E6.3");
}

/// <summary>Ikony stanu mic / output (D39-D42): widoczne konteksty, odczyt tylko po zmianie, obraz tylko przy nowym stanie. Tylko watek STA.</summary>
/// <param name="read">"mic" / "output" -> nazwa stanu (App.ButtonState).</param>
public sealed class StateIcons(Func<string, string> read, FileLog log)
{
    public static IReadOnlyList<string> States { get; } =
        ["mic-on", "mic-off", "mic-brak", "output-sluchawki", "output-glosniki", "output-bez-arctis", "output-inne"];

    /// <summary>Czy akcja ma ikone stanu (local.ss552.mic, local.ss552.output).</summary>
    public static bool Handles(string? action) => throw new NotImplementedException("E6.3");

    /// <summary>PNG stanu z zasobow jako data:image/png;base64.</summary>
    public static string Image(string state) => throw new NotImplementedException("E6.3");

    /// <summary>willAppear; akcje bez ikony stanu sa pomijane.</summary>
    public void Appear(string action, string context) => throw new NotImplementedException("E6.3");

    public void Disappear(string context) => throw new NotImplementedException("E6.3");

    /// <summary>Stan mogl sie zmienic (powiadomienie, komenda mic / output) - nowy odczyt przy Tick.</summary>
    public void Changed() => throw new NotImplementedException("E6.3");

    /// <summary>Obrazy do wyslania teraz (odczyt tylko, gdy cos sie zmienilo).</summary>
    public IReadOnlyList<StripImage> Tick() => throw new NotImplementedException("E6.3");
}
