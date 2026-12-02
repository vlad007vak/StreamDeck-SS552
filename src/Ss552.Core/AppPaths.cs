namespace Ss552.Core;

/// <summary>Pliki narzedzia: domyslnie %APPDATA%\StreamDeckSS552 (SPEC D4, D5).</summary>
public sealed record AppPaths(string Directory)
{
    public string ConfigFile => Path.Combine(Directory, "config.json");
    public string LogFile => Path.Combine(Directory, "log.txt");
    public string ShortcutsDir => Path.Combine(Directory, "skroty");
    public string DiagFile => Path.Combine(Directory, "diag.txt");

    public static AppPaths Default => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StreamDeckSS552"));
}
