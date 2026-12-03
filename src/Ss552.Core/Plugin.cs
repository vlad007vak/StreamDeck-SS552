namespace Ss552.Core;

/// <summary>Argumenty trybu pluginu od Stream Station (SPEC 3.0, K3.1).</summary>
public sealed record PluginArgs(int Port, string PluginUuid, string RegisterEvent, string? Info)
{
    /// <summary>Tryb pluginu = pierwszy argument zaczyna sie od "-" (komendy CLI nigdy).</summary>
    public static bool IsPluginMode(string[] args) => throw new NotImplementedException();

    /// <summary>Brak -port / -pluginUUID / -registerEvent albo zly port -> UsageException.</summary>
    public static PluginArgs Parse(string[] args) => throw new NotImplementedException();
}

/// <summary>Komunikat od Stream Station; Ticks tylko dla dialRotate (K3.3).</summary>
public sealed record PluginEvent(string Event, string? Action, string? Context, int Ticks)
{
    /// <summary>Zepsuty JSON albo brak "event" -> null.</summary>
    public static PluginEvent? Parse(string json) => throw new NotImplementedException();
}

/// <summary>Akcje pluginu: przyciski = ShortcutCatalog (D13), pokretla = knob-&lt;cel&gt; (D14).</summary>
public static class PluginActions
{
    public const string Prefix = "local.ss552.";

    public static IReadOnlyList<string> KnobTargets { get; } = ["master", "spotify", "discord", "foreground"];

    /// <summary>Komenda CLI dla zdarzenia; null = nic do zrobienia (keyUp, willAppear, nieznana akcja...).</summary>
    public static string[]? Command(PluginEvent e) => throw new NotImplementedException();
}

/// <summary>Tryb pluginu: WebSocket do Stream Station, komendy po kolei na jednym watku STA (D12, D15).</summary>
public sealed class PluginHost(Func<string[], int> run, FileLog log)
{
    /// <summary>0 = host zamknal polaczenie; inny kod = brak polaczenia albo zerwane.</summary>
    public Task<int> RunAsync(PluginArgs args) => throw new NotImplementedException();
}

/// <summary>Folder pluginu: manifest.json + ikona (D13, K3.9).</summary>
public static class PluginManifest
{
    public const string FileName = "manifest.json";
    public const string Icon = "icon.png";

    public static void Write(string folder) => throw new NotImplementedException();
}
