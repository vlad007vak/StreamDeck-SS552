using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ss552.Core;

/// <summary>Urzadzenia przycisku System 8 w kolejnosci cyklu (D59).</summary>
public enum BatteryDevice { Arctis, Razer }

/// <summary>Odczyt baterii (D61, D64): Percent null = niedostepne ("—"); NoProgram = brak HeadsetControl ("нет HC");
/// Unsure = Razer odpowiedzial 255, do sprawdzenia po 3 s (D65).</summary>
public sealed record BatteryReading(int? Percent, bool Charging = false, bool NoProgram = false, bool Unsure = false)
{
    public static BatteryReading None { get; } = new((int?)null);

    /// <summary>Tekst do logu (D58): "61 %", "61 % ladowanie", "—", "нет HC".</summary>
    public string Describe() =>
        NoProgram ? "нет HC" : Percent is { } p ? p + " %" + (Charging ? " ladowanie" : "") : "—";
}

/// <summary>Wynik HeadsetControl 4.3.0 "-b -o json" (D61, Z7).</summary>
public static class HeadsetControl
{
    public const string Arguments = "-b -o json";
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public static BatteryReading Parse(string? output)
    {
        try
        {
            if (JsonNode.Parse(output ?? "") is not JsonObject root
                || root["devices"] is not JsonArray { Count: > 0 } devices
                || devices[0]?["battery"] is not JsonObject battery
                || battery["status"] is not JsonValue status || !status.TryGetValue<string>(out var s)
                || battery["level"] is not JsonValue level || !level.TryGetValue<int>(out var l)
                || l is < 0 or > 100)
                return BatteryReading.None;
            return s switch
            {
                "BATTERY_AVAILABLE" => new BatteryReading(l),
                "BATTERY_CHARGING" => new BatteryReading(l, Charging: true),
                _ => BatteryReading.None, // UNAVAILABLE (sluchawki wylaczone, Z7), TIMEOUT i inne
            };
        }
        catch (JsonException) { return BatteryReading.None; }
    }
}

/// <summary>Raporty feature Razer Viper V4 Pro (D63, D64, Z1): tylko odczyt poziomu 07/80 i ladowania 07/84.</summary>
public static class RazerProtocol
{
    public const int Length = 91; // ID raportu 0 + 90 B raportu Razer
    public const byte TransactionId = 0x1F;
    public const byte BatteryClass = 0x07;
    public const byte LevelId = 0x80;
    public const byte ChargingId = 0x84;
    public static readonly TimeSpan Wait = TimeSpan.FromMilliseconds(60);

    private const byte StatusOk = 0x02;

    /// <summary>Interfejsy po kolei: odbiornik, przewod (D64).</summary>
    public static IReadOnlyList<string> Interfaces { get; } = ["vid_1532&pid_00e6&mi_03", "vid_1532&pid_00e5&mi_03"];

    public static byte[] Request(byte commandClass, byte commandId)
    {
        var b = new byte[Length];
        b[2] = TransactionId;
        b[6] = 2; // data_size: arg[0], arg[1]
        b[7] = commandClass;
        b[8] = commandId;
        b[89] = Crc(b);
        return b;
    }

    /// <summary>arg[1] poprawnej odpowiedzi na to polecenie; null = brak odpowiedzi albo blad.</summary>
    public static int? Value(byte[]? response, byte commandClass, byte commandId) =>
        response is { Length: Length } r && r[1] == StatusOk && r[7] == commandClass && r[8] == commandId && r[89] == Crc(r)
            ? r[10]
            : null;

    // XOR bajtow 2..87 raportu ([0] bufora = ID raportu)
    private static byte Crc(byte[] b)
    {
        byte c = 0;
        for (var i = 3; i < 89; i++) c ^= b[i];
        return c;
    }
}

/// <summary>Odczyt baterii urzadzen - tylko odczyt (D61-D64).</summary>
/// <param name="headsetControlPath">Sciezka z konfigu, czytana przy kazdym odczycie (D62).</param>
public sealed class BatteryReader(IPlatform platform, Func<string> headsetControlPath, FileLog log)
{
    public BatteryReading Read(BatteryDevice device) => device == BatteryDevice.Arctis ? Arctis() : Razer();

    public BatteryReading Arctis()
    {
        try
        {
            var path = headsetControlPath();
            if (!File.Exists(path)) return new BatteryReading(null, NoProgram: true);
            // kod wyjscia nie decyduje: przy wylaczonych sluchawkach tez 0 (Z7)
            return HeadsetControl.Parse(platform.RunHidden(path, HeadsetControl.Arguments, null, HeadsetControl.Timeout).Output);
        }
        catch (Exception ex)
        {
            log.Warn($"bateria arctis: {ex.GetType().Name}: {ex.Message}");
            return BatteryReading.None;
        }
    }

    public BatteryReading Razer()
    {
        foreach (var match in RazerProtocol.Interfaces)
        {
            if (Ask(match, RazerProtocol.LevelId) is not { } level) continue;
            var charging = Ask(match, RazerProtocol.ChargingId) == 1;
            // 255 tuz po wlaczeniu myszy bywa falszywe (Z3) - przycisk sprawdza ponownie (D65)
            if (level == 255) return new BatteryReading(100, charging, Unsure: true);
            return new BatteryReading((int)Math.Round(level * 100 / 255.0, MidpointRounding.AwayFromZero), charging);
        }
        return BatteryReading.None;
    }

    private int? Ask(string match, byte id)
    {
        try
        {
            var response = platform.HidFeature(match, RazerProtocol.Request(RazerProtocol.BatteryClass, id), RazerProtocol.Wait);
            return RazerProtocol.Value(response, RazerProtocol.BatteryClass, id);
        }
        catch (Exception ex)
        {
            log.Warn($"bateria razer {match} 07/{id:X2}: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }
}

/// <summary>Ikona System 8 jako SVG Tiny 126x126, wariant 1 (D66, wybor Wlada 2026-12-18).</summary>
public static class BatterySvg
{
    public const int Size = 126;

    private const string Blue = "#3B82F6", BlueBg = "#2E3D58";   // System
    private const string Red = "#EF4444", RedBg = "#4E3238";     // <= 20 %
    private const string Gray = "#6B7280", GrayBg = "#363A42";   // niedostepne
    private const string GrayText = "#9AA0AA", Dark = "#15171B";
    private const int GlyphX = 37, GlyphY = 12, GlyphSize = 52;

    public static string Render(BatteryDevice device, BatteryReading reading)
    {
        var (accent, bg) = reading.Percent switch
        {
            null => (Gray, GrayBg),
            <= 20 => (Red, RedBg),
            _ => (Blue, BlueBg),
        };
        var text = reading.NoProgram ? "нет HC" : reading.Percent is { } p ? p + "%" : "—";
        var svg = $"""<svg xmlns="http://www.w3.org/2000/svg" width="{Size}" height="{Size}" viewBox="0 0 {Size} {Size}">"""
            + $"""<defs><radialGradient id="bg" cx="0.5" cy="0.42" r="0.7"><stop offset="0" stop-color="{bg}"/><stop offset="1" stop-color="{Dark}"/></radialGradient>"""
            + $"""<radialGradient id="glow"><stop offset="0" stop-color="{accent}" stop-opacity="0.45"/><stop offset="1" stop-color="{accent}" stop-opacity="0"/></radialGradient></defs>"""
            + $"""<rect width="{Size}" height="{Size}" fill="url(#bg)"/>"""
            + (device == BatteryDevice.Arctis ? StripSvg.Icon("fluent/headphones_24_filled", GlyphX, GlyphY, GlyphSize, accent) : Mouse(accent));
        if (reading.Charging && reading.Percent is not null)
            svg += """<g transform="translate(94 8)"><polygon points="13,1 4,13.5 11,13.5 10,23 20,9.5 13,9.5" fill="#E6E7EB"/></g>""";
        svg += StripSvg.Text(Size / 2, 106, text, reading.NoProgram ? 20 : 38, reading.Percent is null ? GrayText : accent, "middle");
        return svg + "</svg>";
    }

    // W Fluent nie ma myszy: korpus, podzial przyciskow i kolko na siatce 24x24, z poswiata jak glif
    private static string Mouse(string accent) =>
        FormattableString.Invariant($"""<circle cx="{GlyphX + GlyphSize / 2.0}" cy="{GlyphY + GlyphSize / 2.0}" r="{GlyphSize * 0.75}" fill="url(#glow)"/>""")
        + FormattableString.Invariant($"""<g transform="translate({GlyphX} {GlyphY}) scale({GlyphSize / 24.0:0.####})">""")
        + $"""<rect x="6" y="2" width="12" height="20" rx="6" fill="{accent}"/>"""
        + $"""<line x1="12" y1="2" x2="12" y2="9.5" stroke="{Dark}" stroke-width="1.4"/>"""
        + $"""<line x1="6" y1="9.5" x2="18" y2="9.5" stroke="{Dark}" stroke-width="1.4"/>"""
        + $"""<rect x="10.9" y="4.2" width="2.2" height="3.6" rx="1.1" fill="{Dark}"/></g>""";
}

/// <summary>Przycisk System 8 w pluginie (D59, D60, D65, D69). Tylko watek STA.</summary>
/// <param name="read">Odczyt urzadzenia (BatteryReader.Read).</param>
public sealed class BatteryButton(Func<BatteryDevice, BatteryReading> read, TimeProvider time, FileLog log)
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Recheck = TimeSpan.FromSeconds(3);

    private readonly Dictionary<string, string?> visible = []; // kontekst -> wyslany obraz
    private DateTimeOffset? due;   // nastepny odczyt
    private bool rechecking;       // poprzedni odczyt = 255, czekamy na drugi (D65)
    private string? image;         // obraz wybranego urzadzenia
    private string? described;     // ostatni wpis w logu

    public static bool Handles(string? action) => action == PluginActions.Battery;

    public BatteryDevice Device { get; private set; }

    public void Appear(string action, string context)
    {
        if (!Handles(action)) return;
        visible[context] = null; // host pokazuje obraz z profilu - wyslac od nowa
        due = time.GetUtcNow();  // swiezy odczyt przy pokazaniu (D60)
        rechecking = false;
    }

    public void Disappear(string context) => visible.Remove(context);

    /// <summary>keyDown: nastepne urzadzenie w cyklu, odczyt przy najblizszym Tick.</summary>
    public void Press()
    {
        Device = Device == BatteryDevice.Arctis ? BatteryDevice.Razer : BatteryDevice.Arctis;
        due = time.GetUtcNow();
        rechecking = false;
    }

    /// <summary>Obrazy do wyslania teraz (data URI SVG).</summary>
    public IReadOnlyList<StripImage> Tick()
    {
        if (visible.Count == 0) return [];
        var now = time.GetUtcNow();
        if (due is { } d && now >= d) Read(now);
        if (image is null) return [];
        var images = new List<StripImage>();
        foreach (var (context, sent) in visible.ToList())
        {
            if (sent == image) continue;
            visible[context] = image;
            images.Add(new StripImage(context, image));
        }
        return images;
    }

    /// <summary>Najblizszy termin odczytu; null = przycisk niewidoczny.</summary>
    public DateTimeOffset? Next() => visible.Count == 0 ? null : due;

    private void Read(DateTimeOffset now)
    {
        var name = Device == BatteryDevice.Arctis ? "arctis" : "razer";
        BatteryReading r;
        try { r = read(Device); }
        catch (Exception ex)
        {
            log.Warn($"bateria {name}: {ex.GetType().Name}: {ex.Message}");
            r = BatteryReading.None;
        }
        if (r.Unsure && !rechecking)
        {
            // obraz bez zmian, drugi odczyt za 3 s (D65)
            rechecking = true;
            due = now + Recheck;
            log.Info($"bateria: {name} 255, ponowny odczyt za {Recheck.TotalSeconds:0} s");
            return;
        }
        rechecking = false;
        due = now + Interval;
        image = StripSvg.DataUri(BatterySvg.Render(Device, r));
        var text = $"bateria: {name} {r.Describe()}";
        if (text != described) log.Info(text); // tylko zmiany: ten sam wynik co 5 min nie zasmieca logu
        described = text;
    }
}
