using System.Text;
using System.Text.Json;

namespace Ss552.Tests;

/// <summary>
/// Falszywy folder %APPDATA%\HotSpot\StreamDock jak u Wlada po E4.0 (2026-12-04): StreamDockConfig.ini,
/// aktywny profil N4V25 z obcymi akcjami, kopie .bak, stara strona 2, profil SS-551, pluginy.
/// </summary>
internal sealed class SdFixture : IDisposable
{
    public const string ProfileId = "U4DQQ02X-Y323-7DGM-MUO6-53SH21BW3C43.sdProfile";
    public const string OtherId = "Y0RP2978-278T-2R3B-L19N-IC1G3K13V234.sdProfile";
    public const string OldPageId = "VDYS22M5-Q387-D3FI-5ILW-72C4ES89KY5P.sdProfile";
    public const string Serial = "4250D2783A4B";
    public const string Model = "20GBA9901";

    public TestEnv Env { get; } = new();
    public string Sd => Path.Combine(Env.Dir, "StreamDock");
    public string Ini => Path.Combine(Sd, "config", "StreamDockConfig.ini");
    public string Profile => Path.Combine(Sd, "profiles", ProfileId);
    public string Other => Path.Combine(Sd, "profiles", OtherId);

    public SdFixture()
    {
        WriteIni(N4Section(Profile));
        Write(Path.Combine(Profile, "manifest.json"), OldManifest("N4V25"));
        Write(Path.Combine(Profile, "manifest.json.A.bak"), "kopia A");
        Write(Path.Combine(Profile, "manifest.json.B.bak"), "kopia B");
        Write(Path.Combine(Profile, "Images", "YQ2M7PO1L24E9W308K61I9CG063.mbg"), "mbg89a stary obraz");
        Write(Path.Combine(Profile, "profiles", OldPageId, "manifest.json"),
            """{"Actions":{},"DeviceModel":"20GBA9901","DeviceUUID":"N4V25","Name":"","Version":"1.0"}""");
        Write(Path.Combine(Other, "manifest.json"), OldManifest("SS-551"));
        Write(Path.Combine(Sd, "plugins", "local.ss552.sdPlugin", "manifest.json"), "{}");
        Write(Path.Combine(Sd, "plugins", "com.obcy.sdPlugin", "manifest.json"), "{}");
    }

    public void Dispose() => Env.Dispose();

    public int Run() => Env.Run("profile", Sd);

    public static void Write(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);
    }

    /// <summary>Sekcja jak w prawdziwym pliku (Qt: podwojne \\ w sciezce).</summary>
    public static string N4Section(string profilePath) => $"""
        [N4V25{Serial}DeviceConfig]
        DeviceUUID=N4V25
        sdProfileName={Path.GetFileName(profilePath)}
        sdProfilePath={profilePath.Replace(@"\", @"\\")}

        """;

    public void WriteIni(string n4Section) => Write(Ini, $"""
        [DefaultProfileCopyState]
        N4V25=true

        [SS-551DeviceConfig]
        DeviceUUID=SS-551
        sdProfilePath={Other.Replace(@"\", @"\\")}

        [StreamDockCurrentDevice]
        N4V25\SerialNumber={Serial}

        [MBoxN4%2B{Serial}%2B]
        SlideSwitchMode=1

        {n4Section}
        [OpenFilePath]
        path=C:/Users
        """);

    /// <summary>Profil przed generatorem: obce akcje, druga strona, pole z cyrylica.</summary>
    public static string OldManifest(string device) => $$"""
        {
            "Actions": {
                "0,1": {"ActionID": "g405975a-002p-ck5l-0195-bmipqa0wtt9d", "Controller": "", "Name": "Website",
                        "Settings": {"openInBrowser": true, "path": "https://rezka-ua.tv"}, "State": 0,
                        "States": [{"Image": "Images/btn_custom_open_website", "Title": ""}], "UUID": "com.hotspot.streamdock.system.website"},
                "1,0": {"ActionID": "1s71e3cr-q4v1-1t7d-2uej-v48k51158ra4", "Controller": "", "Name": "Hotkey",
                        "Settings": {"Coalesce": true, "Hotkeys": [{"KeyCtrl": true, "VKeyCode": 35}], "hotkeyRadioButtonIndex": -1},
                        "State": 0, "States": [{"Image": ""}], "UUID": "com.hotspot.streamdock.system.hotkey"}
            },
            "AppIdentifier": "",
            "DeviceModel": "{{Model}}",
            "DeviceSerialNumber": "{{Serial}}",
            "DeviceUUID": "{{device}}",
            "Name": "Пользовательские сайты",
            "Notatka": "Пользовательские сайты — pole spoza generatora",
            "Pages": {"Current": "{{OldPageId}}", "Pages": ["{{ProfileId}}", "{{OldPageId}}"]},
            "Version": "1.0"
        }
        """;

    // --- odczyt wyniku ---

    public JsonElement Main => Read(Path.Combine(Profile, "manifest.json"));

    /// <summary>Folder strony: glowna = profil, reszta = podprofil wskazany przez openchild.</summary>
    public string PageDir(string page) => page switch
    {
        "glowna" => Profile,
        "gry" => ChildDir(Profile, "2,1"),
        "system" => ChildDir(Profile, "3,1"),
        "nauka" => ChildDir(Profile, "4,1"),
        "kod" => ChildDir(PageDir("nauka"), "3,1"),
        _ => throw new ArgumentException(page),
    };

    public JsonElement Page(string page) => Read(Path.Combine(PageDir(page), "manifest.json"));

    public Dictionary<string, JsonElement> Actions(string page) =>
        Page(page).GetProperty("Actions").EnumerateObject().ToDictionary(p => p.Name, p => p.Value);

    private string ChildDir(string pageDir, string key)
    {
        var a = Read(Path.Combine(pageDir, "manifest.json")).GetProperty("Actions").GetProperty(key);
        Assert.Equal(ProfileLayoutExpect.OpenChild, a.GetProperty("UUID").GetString());
        // podprofile folderow leza plasko w profiles\ profilu glownego (E4.0)
        return Path.Combine(Profile, "profiles", a.GetProperty("Settings").GetProperty("ProfileUUID").GetString()!);
    }

    public static JsonElement Read(string path) => JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8)).RootElement.Clone();

    /// <summary>Wszystkie pliki pod folderem: sciezka wzgledna -> bajty.</summary>
    public static Dictionary<string, byte[]> Snapshot(string dir, string? skip = null) =>
        Directory.Exists(dir)
            ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                .Where(f => skip is null || !f.StartsWith(skip + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(f => Path.GetRelativePath(dir, f), File.ReadAllBytes)
            : [];

    public static void AssertSame(Dictionary<string, byte[]> before, Dictionary<string, byte[]> after)
    {
        Assert.Equal(before.Keys.Order(), after.Keys.Order());
        foreach (var (k, v) in before) Assert.True(v.AsSpan().SequenceEqual(after[k]), "zmieniony plik: " + k);
    }

    /// <summary>Szerokosc i wysokosc z naglowka PNG (IHDR).</summary>
    public static (int W, int H) PngSize(string path)
    {
        var b = File.ReadAllBytes(path);
        Assert.True(b.Length > 24 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G', "to nie PNG: " + path);
        return (b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19], b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23]);
    }
}

/// <summary>Oczekiwany uklad z SPEC 4.4 - niezalezny od kodu generatora.</summary>
internal static class ProfileLayoutExpect
{
    public const string Hotkey = "com.hotspot.streamdock.system.hotkey";
    public const string Media = "com.hotspot.streamdock.system.multimedia";
    public const string OpenChild = "com.hotspot.streamdock.profile.openchild";
    public const string Back = "com.hotspot.streamdock.profile.backtoparent";
    private const string P = "local.ss552.";

    public static readonly string[] PageNames = ["glowna", "gry", "system", "nauka", "kod"];

    public static readonly Dictionary<string, string> Knobs = new()
    {
        ["0,0"] = P + "knob-master", ["1,0"] = P + "knob-spotify", ["2,0"] = P + "knob-discord", ["3,0"] = P + "knob-foreground",
    };

    /// <summary>Strona -> klucz "kolumna,wiersz" -> UUID akcji (bez pokretel). Brak klucza = puste miejsce.</summary>
    public static readonly Dictionary<string, Dictionary<string, string>> Buttons = new()
    {
        ["glowna"] = new()
        {
            // Glowna 5-7 = Telegram, play/pause, nastepny (czesc 6, D45)
            ["0,2"] = P + "mic", ["1,2"] = Hotkey, ["2,2"] = P + "output", ["3,2"] = P + "app-claude", ["4,2"] = P + "app-telegram",
            ["0,1"] = Media, ["1,1"] = Media, ["2,1"] = OpenChild, ["3,1"] = OpenChild, ["4,1"] = OpenChild,
        },
        ["gry"] = new()
        {
            // Gry 4 = Cooler Boost (czesc 7, SPEC 7.8: D25 "puste do swojej czesci")
            ["0,2"] = P + "app-steam", ["1,2"] = P + "app-epic", ["2,2"] = P + "app-discord", ["3,2"] = P + "cooler",
            ["0,1"] = P + "open-cs2", ["1,1"] = P + "open-fortnite", ["2,1"] = Hotkey, ["3,1"] = Hotkey, ["4,1"] = Back,
        },
        ["system"] = new()
        {
            ["0,2"] = P + "lock", ["1,2"] = P + "app-taskmgr", ["2,2"] = P + "desktop", ["3,2"] = P + "power", ["4,2"] = P + "screens-off",
            ["0,1"] = P + "open-pobrane", ["1,1"] = P + "open-mikser", ["2,1"] = P + "bateria", ["3,1"] = P + "open-ustawienia", ["4,1"] = Back,
        },
        ["nauka"] = new()
        {
            ["0,2"] = P + "open-semestr", ["1,2"] = P + "open-poczta", ["2,2"] = P + "open-usos", ["3,2"] = P + "open-gmail",
            ["3,1"] = OpenChild, ["4,1"] = Back,
        },
        ["kod"] = new()
        {
            ["0,2"] = P + "vs", ["1,2"] = P + "git-status", ["2,2"] = P + "github", ["3,2"] = P + "claude-code", ["4,2"] = P + "app-ssms",
            ["0,1"] = P + "open-projekty", ["1,1"] = P + "vscode", ["2,1"] = P + "terminal", ["3,1"] = P + "build-test", ["4,1"] = Back,
        },
    };
}
