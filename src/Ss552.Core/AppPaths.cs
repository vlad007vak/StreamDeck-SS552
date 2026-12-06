namespace Ss552.Core;

/// <summary>Pliki narzedzia: domyslnie %APPDATA%\StreamDeckSS552 (SPEC D4, D5).</summary>
public sealed record AppPaths(string Directory)
{
    public string ConfigFile => Path.Combine(Directory, "config.json");
    public string LogFile => Path.Combine(Directory, "log.txt");
    public string ShortcutsDir => Path.Combine(Directory, "skroty");
    public string DiagFile => Path.Combine(Directory, "diag.txt");

    /// <summary>Plik stanu pomocnika Cooler Boost (D51, D52); w testach - katalog tymczasowy.</summary>
    public string CoolerStateFile { get; init; } = DefaultCoolerStateFile;

    public static string DefaultCoolerStateFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "StreamDeckSS552", "cooler.json");

    // SS552_DATA: tylko test artefaktu (K3.10), zeby exe nie pisal do prawdziwego logu
    public static AppPaths Default => new(Environment.GetEnvironmentVariable("SS552_DATA") is { Length: > 0 } dir
        ? dir
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StreamDeckSS552"));
}
