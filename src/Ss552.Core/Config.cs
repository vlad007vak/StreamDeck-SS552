namespace Ss552.Core;

public sealed class Ss552Config
{
    public string Project { get; set; } = "";
    public string VisualStudio { get; set; } = "";
    public string VsCode { get; set; } = "";
    public string Terminal { get; set; } = "";
    public string ClaudeCode { get; set; } = "";
    public Dictionary<string, AppEntry> Apps { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Links { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public AudioConfig Audio { get; set; } = new();
}

public sealed class AppEntry
{
    public string Path { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string Process { get; set; } = "";
}

public sealed class AudioConfig
{
    public string Microphone { get; set; } = "";
    public string Headphones { get; set; } = "";
    public string Speakers { get; set; } = "";
    public int StepPercent { get; set; } = 2;
    public string Spotify { get; set; } = "";
    public string Discord { get; set; } = "";
}

public sealed class ConfigException(string message) : Exception(message);

public static class ConfigLoader
{
    /// <summary>Szablon config.json - jedyne zrodlo wartosci domyslnych (SPEC D4).</summary>
    public const string Template = """
        {
          // Konfiguracja StreamDeck SS-552 (ss552.exe). Komentarze // sa dozwolone.
          // Plik: %APPDATA%\StreamDeckSS552\config.json. W sciezkach mozna uzywac %APPDATA%, %LOCALAPPDATA%, %USERPROFILE%.
          // Brakujacy klucz = wartosc z tego szablonu. W JSON backslash pisze sie podwojnie: C:\\Folder.

          // Biezacy projekt (vs, vscode, terminal, claude-code, git, build-test). Zmieniasz recznie.
          "project": "C:\\Projects\\Fortnite-ChestCounter",

          // Programy dla komend vs / vscode / terminal / claude-code
          "visualStudio": "C:\\Program Files\\Microsoft Visual Studio\\18\\Professional\\Common7\\IDE\\devenv.exe",
          "vsCode": "%LOCALAPPDATA%\\Programs\\Microsoft VS Code\\Code.exe",
          "terminal": "wt.exe",
          "claudeCode": "%USERPROFILE%\\.local\\bin\\claude.exe",

          // "app <nazwa>": jest widoczne okno procesu "process" -> na wierzch; nie ma -> uruchom "path" z "arguments"
          "apps": {
            "claude":   { "path": "shell:AppsFolder\\Claude_pzs8sxrjxfjjc!Claude", "process": "claude" },
            "telegram": { "path": "%APPDATA%\\Telegram Desktop\\Telegram.exe", "process": "Telegram" },
            "steam":    { "path": "C:\\Program Files (x86)\\Steam\\steam.exe", "process": "steamwebhelper" },
            "epic":     { "path": "C:\\Program Files\\Epic Games\\Launcher\\Portal\\Binaries\\Win64\\EpicGamesLauncher.exe", "process": "EpicGamesLauncher" },
            "discord":  { "path": "%LOCALAPPDATA%\\Discord\\Update.exe", "arguments": "--processStart Discord.exe", "process": "Discord" },
            "ssms":     { "path": "C:\\Program Files\\Microsoft SQL Server Management Studio 22\\Release\\Common7\\IDE\\SSMS.exe", "process": "Ssms" },
            "taskmgr":  { "path": "taskmgr.exe", "process": "Taskmgr" }
          },

          // "open <klucz>": folder, adres WWW albo URI
          "links": {
            "semestr":    "C:\\Studia\\Semestr 5",
            "projekty":   "C:\\Projects",
            "pobrane":    "shell:Downloads",
            "mikser":     "ms-settings:apps-volume",
            "ustawienia": "ms-settings:",
            "poczta":     "https://poczta.s.tu.koszalin.pl/?_task=mail&_mbox=INBOX",
            "usos":       "https://usosweb.tu.koszalin.pl/kontroler.php?_action=news/default",
            "gmail":      "https://mail.google.com",
            "cs2":        "steam://rungameid/730",
            "fortnite":   "com.epicgames.launcher://apps/fn%3A4fe75bbc5a674f4f9b356b5c90567da5%3AFortnite?action=launch&silent=true"
          },

          // Dzwiek (czesc 2). Nazwy urzadzen = fragment nazwy z Panelu dzwieku.
          "audio": {
            "microphone": "fifine Microphone",
            "headphones": "Arctis Nova 7 Gen 2",
            "speakers":   "Sound Blaster GS3",
            "stepPercent": 2,
            "spotify": "Spotify",
            "discord": "Discord"
          }
        }
        """;

    /// <summary>Wczytuje plik; brak pliku -> tworzy go z szablonu. Istniejacego pliku nigdy nie zmienia.</summary>
    public static Ss552Config Load(string path) => throw new NotImplementedException();

    /// <summary>Szablon + JSON uzytkownika (klucze uzytkownika wygrywaja).</summary>
    public static Ss552Config Parse(string userJson) => throw new NotImplementedException();
}
