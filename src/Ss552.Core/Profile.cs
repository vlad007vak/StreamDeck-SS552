using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ss552.Core;

/// <summary>Akcja w slocie; Icon = nazwa z assets/ikony bez .png; Child = strona otwierana przez folder.</summary>
public sealed record DeckSlot(string Uuid, string Name, string Icon, JsonObject? Settings = null, string? Child = null);

/// <summary>Strona profilu: klucz "kolumna,wiersz" -> akcja.</summary>
public sealed record DeckPage(string Name, IReadOnlyDictionary<string, DeckSlot> Slots);

/// <summary>Uklad z SPEC 4.4 / UKLAD.md - jedno zrodlo (D20).</summary>
public static class ProfileLayout
{
    public const string Main = "glowna";
    public const string HotkeyUuid = "com.hotspot.streamdock.system.hotkey";
    public const string MediaUuid = "com.hotspot.streamdock.system.multimedia";
    public const string OpenChildUuid = "com.hotspot.streamdock.profile.openchild";
    public const string BackUuid = "com.hotspot.streamdock.profile.backtoparent";

    // przyciski 1-10 jak w UKLAD.md; null = puste miejsce (D25)
    public static IReadOnlyList<DeckPage> Pages { get; } =
    [
        Page(Main,
            P("mic"), Hotkey(true, true, true, 0x77, "deafen"), P("output"), P("app-claude"), P("app-telegram"),
            Media(1, "play-pause"), Media(2, "next"), Folder("gry"), Folder("system"), Folder("nauka")),
        Page("gry",
            P("app-steam"), P("app-epic"), P("app-discord"), P("cooler"), null,
            P("open-cs2"), P("open-fortnite"), Hotkey(false, true, false, 0x79, "clip"), Hotkey(false, true, false, 0x52, "overlay"), Back("gry")),
        Page("system",
            P("lock"), P("app-taskmgr"), P("desktop"), new DeckSlot(PluginActions.Power, "SS-552: power", "power"), P("screens-off"),
            P("open-pobrane"), P("open-mikser"), new DeckSlot(PluginActions.Battery, "SS-552: bateria", "bateria"), P("open-ustawienia"), Back("system")),
        Page("nauka",
            P("open-semestr"), P("open-poczta"), P("open-usos"), P("open-gmail"), null,
            null, null, null, Folder("kod"), Back("nauka")),
        Page("kod",
            P("vs"), P("git-status"), P("github"), P("claude-code"), P("app-ssms"),
            P("open-projekty"), P("vscode"), P("terminal"), P("build-test"), Back("kod")),
    ];

    // przycisk 1-5 -> x,2; 6-10 -> x,1; pokretla 1-4 -> x,0 na kazdej stronie (D24)
    private static DeckPage Page(string name, params DeckSlot?[] buttons)
    {
        var slots = new Dictionary<string, DeckSlot>();
        for (var i = 0; i < buttons.Length; i++)
            if (buttons[i] is { } b) slots[i < 5 ? $"{i},2" : $"{i - 5},1"] = b;
        for (var i = 0; i < PluginActions.KnobTargets.Count; i++)
        {
            var t = PluginActions.KnobTargets[i];
            slots[$"{i},0"] = new DeckSlot(PluginActions.Prefix + "knob-" + t, "SS-552: volume / mute " + t, "knob-" + t);
        }
        return new DeckPage(name, slots);
    }

    private static DeckSlot P(string name)
    {
        var e = ShortcutCatalog.Entries.SingleOrDefault(x => x.Name == name)
            ?? throw new InvalidOperationException("brak w ShortcutCatalog: " + name);
        return new DeckSlot(PluginActions.Prefix + name, "SS-552: " + e.Arguments, name);
    }

    // KeyOption = Alt; h1/h2 puste (E4.0 Z2)
    private static DeckSlot Hotkey(bool ctrl, bool alt, bool shift, int vk, string icon) =>
        new(HotkeyUuid, "Hotkey", icon, new JsonObject
        {
            ["Coalesce"] = true,
            ["Hotkeys"] = new JsonArray(Key(ctrl, alt, shift, vk), Key(false, false, false, -1), Key(false, false, false, -1)),
            ["hotkeyRadioButtonIndex"] = -1,
        });

    private static JsonObject Key(bool ctrl, bool alt, bool shift, int vk) => new()
    {
        ["KeyCmd"] = false, ["KeyCtrl"] = ctrl, ["KeyModifiers"] = 65536, ["KeyOption"] = alt, ["KeyShift"] = shift,
        ["NativeCode"] = -1, ["QTKeyCode"] = -1,
        ["RKeyCmd"] = false, ["RKeyCtrl"] = false, ["RKeyOption"] = false, ["RKeyShift"] = false,
        ["VKeyCode"] = vk,
    };

    private static DeckSlot Media(int actionIdx, string icon) =>
        new(MediaUuid, "Multimedia", icon, new JsonObject { ["actionIdx"] = actionIdx });

    private static DeckSlot Folder(string child) => new(OpenChildUuid, "Create Folder", "folder-" + child, Child: child);

    private static DeckSlot Back(string page) =>
        new(BackUuid, "Open Folder", "wstecz-" + page, new JsonObject { ["ProfileUUID"] = "" });
}

/// <summary>Generator aktywnego profilu SS-552 w Stream Station (SPEC czesc 4, D19-D26).</summary>
public static class ProfileWriter
{
    public const string Device = "N4V25";
    public const string StreamStationProcess = "Redragon Stream Station";
    private const string Manifest = "manifest.json";
    private const string IconPrefix = "Ss552.Core.ikony.";

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        IndentSize = 4,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // cyrylica bez \uXXXX
    };

    /// <summary>Nadpisuje profil N4V25 ze StreamDockConfig.ini; zwraca jego folder. Odmowa -> wyjatek, nic nie zapisane.</summary>
    public static string Write(string streamDockDir, IPlatform platform)
    {
        // wszystkie sprawdzenia przed pierwszym zapisem (K4.9)
        if (platform.GetProcesses().Any(p => string.Equals(p.Name, StreamStationProcess, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("profile: dziala Stream Station - zamknij ja z zasobnika (zapisuje profil na biezaco)");

        var profileDir = FindProfile(streamDockDir);
        var root = ReadManifest(Path.Combine(profileDir, Manifest));
        var device = root["DeviceUUID"]?.ToString();
        if (device != Device)
            throw new InvalidOperationException($"profile: {profileDir} nalezy do urzadzenia {device}, nie {Device}");

        var icons = typeof(ProfileWriter).Assembly.GetManifestResourceNames().ToHashSet();
        var missing = ProfileLayout.Pages.SelectMany(p => p.Slots.Values)
            .Select(s => IconPrefix + s.Icon + ".png").FirstOrDefault(n => !icons.Contains(n));
        if (missing is not null) throw new InvalidOperationException("profile: brak zasobu " + missing);

        var folder = Path.GetFileName(profileDir);
        var ids = ProfileLayout.Pages.Where(p => p.Name != ProfileLayout.Main)
            .ToDictionary(p => p.Name, p => Id("strona/" + p.Name, upper: true) + ".sdProfile");

        // podprofile plasko w profiles\ profilu glownego (E4.0); glowny manifest na koncu
        foreach (var page in ProfileLayout.Pages.Where(p => p.Name != ProfileLayout.Main))
        {
            var dir = Path.Combine(profileDir, "profiles", ids[page.Name]);
            WritePage(dir, page, ids, new JsonObject
            {
                ["DeviceModel"] = root["DeviceModel"]?.DeepClone(),
                ["DeviceUUID"] = Device,
                ["Name"] = "",
                ["Version"] = "1.0",
            });
        }

        // pola spoza generatora (AppIdentifier, numer seryjny...) zostaja jak byly (D19)
        root["Name"] = "SS-552";
        root["Pages"] = new JsonObject { ["Current"] = folder, ["Pages"] = new JsonArray(folder) };
        WritePage(profileDir, ProfileLayout.Pages.Single(p => p.Name == ProfileLayout.Main), ids, root);
        return profileDir;
    }

    private static void WritePage(string dir, DeckPage page, Dictionary<string, string> ids, JsonObject manifest)
    {
        var actions = new JsonObject();
        foreach (var (key, slot) in page.Slots.OrderBy(s => s.Key, StringComparer.Ordinal))
            actions[key] = new JsonObject
            {
                ["ActionID"] = Id("akcja/" + page.Name + "/" + key, upper: false),
                ["Controller"] = "",
                ["Name"] = slot.Name,
                ["Settings"] = slot.Child is { } c ? new JsonObject { ["ProfileUUID"] = ids[c] } : slot.Settings?.DeepClone() ?? new JsonObject(),
                ["State"] = 0,
                ["States"] = new JsonArray(new JsonObject { ["Image"] = slot.Icon + ".png" }),
                ["UUID"] = slot.Uuid,
            };
        manifest["Actions"] = actions;

        // obrazy w Images\ tej samej strony (Z4, D21); stare pliki zostaja
        var images = Path.Combine(dir, "Images");
        Directory.CreateDirectory(images);
        foreach (var icon in page.Slots.Values.Select(s => s.Icon).Distinct())
        {
            using var src = typeof(ProfileWriter).Assembly.GetManifestResourceStream(IconPrefix + icon + ".png")!;
            using var dst = File.Create(Path.Combine(images, icon + ".png"));
            src.CopyTo(dst);
        }
        File.WriteAllText(Path.Combine(dir, Manifest), manifest.ToJsonString(Json)); // UTF-8 bez BOM
    }

    private static string FindProfile(string streamDockDir)
    {
        var ini = Path.Combine(streamDockDir, "config", "StreamDockConfig.ini");
        if (!File.Exists(ini)) throw new InvalidOperationException("profile: brak " + ini);

        var hits = IniSections(ini)
            .Where(s => s.GetValueOrDefault("DeviceUUID") == Device && s.ContainsKey("sdProfilePath")).ToList();
        if (hits.Count != 1)
            throw new InvalidOperationException($"profile: w StreamDockConfig.ini {hits.Count} wpisow {Device} z sdProfilePath (oczekiwano 1)");

        // shortcut: tylko \\ i cudzyslowy z formatu Qt; ucieczki \xNNNN (nie-ASCII w sciezce) - dodac, gdy sie pojawia
        var path = Path.GetFullPath(hits[0]["sdProfilePath"].Trim('"').Replace(@"\\", @"\"));
        var profiles = Path.GetFullPath(Path.Combine(streamDockDir, "profiles"));
        if (!string.Equals(Path.GetDirectoryName(path.TrimEnd('\\')), profiles.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"profile: profil {path} poza folderem {profiles}");
        return path;
    }

    private static List<Dictionary<string, string>> IniSections(string file)
    {
        var sections = new List<Dictionary<string, string>>();
        foreach (var raw in File.ReadLines(file))
        {
            var line = raw.Trim();
            if (line.StartsWith('[')) sections.Add(new(StringComparer.OrdinalIgnoreCase));
            else if (sections.Count > 0 && line.IndexOf('=') is > 0 and var i) sections[^1][line[..i]] = line[(i + 1)..];
        }
        return sections;
    }

    private static JsonObject ReadManifest(string path)
    {
        try
        {
            return JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("to nie obiekt JSON");
        }
        catch (Exception e) when (e is JsonException or IOException)
        {
            throw new InvalidOperationException($"profile: nie moge odczytac {path} ({Manifest}): {e.Message}");
        }
    }

    // ID w formacie Stream Station z hasha nazwy -> te same pliki przy kazdym wdrozeniu (D20, K4.8)
    private static string Id(string seed, bool upper)
    {
        const string alnum = "abcdefghijklmnopqrstuvwxyz0123456789";
        var h = SHA256.HashData(Encoding.UTF8.GetBytes("ss552/" + seed));
        var s = new string(h.Select(b => alnum[b % alnum.Length]).ToArray());
        s = $"{s[..8]}-{s[8..12]}-{s[12..16]}-{s[16..20]}-{s[20..32]}";
        return upper ? s.ToUpperInvariant() : s;
    }
}
