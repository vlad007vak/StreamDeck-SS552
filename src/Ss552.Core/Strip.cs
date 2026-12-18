using System.Collections.Concurrent;
using System.Globalization;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ss552.Core;

/// <summary>Poziom celu pokretla do OSD (D29, D30); Percent null = brak sesji.</summary>
public sealed record KnobLevel(string Label, int? Percent, bool Muted);

/// <summary>Odczyt karty graficznej (NVML); null w polu = brak danych.</summary>
public sealed record GpuReading(int? Percent, int? TemperatureC);

/// <summary>Biezaca pogoda z Open-Meteo (D36).</summary>
public sealed record WeatherNow(double TemperatureC, int Code, bool IsDay);

/// <summary>Zrodla danych paska (D35); implementacja Windows w Ss552.</summary>
public interface ISensors
{
    /// <summary>CPU % od poprzedniego wywolania; pierwszy odczyt albo blad -> null.</summary>
    int? CpuPercent();

    /// <summary>null = brak NVML albo blad.</summary>
    GpuReading? Gpu();

    /// <summary>HTTP GET (pogoda); blad -> wyjatek.</summary>
    Task<string> GetAsync(string url, CancellationToken cancel);
}

/// <summary>Pogoda: adres, parsowanie odpowiedzi Open-Meteo, kod WMO -> glif + opis (D36).</summary>
public static class Weather
{
    public static string Url(double latitude, double longitude) => FormattableString.Invariant(
        $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,weather_code,is_day");

    /// <summary>Zepsuty JSON / brak pol -> null.</summary>
    public static WeatherNow? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("current", out var c) || c.ValueKind != JsonValueKind.Object
                || !c.TryGetProperty("temperature_2m", out var t) || t.ValueKind != JsonValueKind.Number
                || !c.TryGetProperty("weather_code", out var w) || w.ValueKind != JsonValueKind.Number || !w.TryGetInt32(out var code))
                return null;
            var day = c.TryGetProperty("is_day", out var d) && d.ValueKind == JsonValueKind.Number && d.TryGetInt32(out var n) && n == 1;
            return new WeatherNow(t.GetDouble(), code, day);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Glif = nazwa pliku Fluent bez .svg (np. weather_rain_24_filled), opis po rosyjsku.</summary>
    public static (string Glyph, string Text) Describe(int code, bool isDay)
    {
        var (glyph, text) = code switch
        {
            0 => (isDay ? "weather_sunny" : "weather_moon", "ясно"),
            1 or 2 => (isDay ? "weather_partly_cloudy_day" : "weather_partly_cloudy_night", "прояснения"),
            3 => ("weather_cloudy", "пасмурно"),
            45 or 48 => ("weather_fog", "туман"),
            >= 51 and <= 57 => ("weather_drizzle", "морось"),
            (>= 61 and <= 67) or (>= 80 and <= 82) => ("weather_rain", "дождь"),
            (>= 71 and <= 77) or 85 or 86 => ("weather_snow", "снег"),
            >= 95 and <= 99 => ("weather_thunderstorm", "гроза"),
            _ => ("weather_cloudy", "—"),
        };
        return (glyph + "_24_filled", text);
    }
}

/// <summary>Segmenty paska 176x112 jako SVG (D27-D29); tylko SVG Tiny (Qt5Svg): bez filtrow i zagniezdzonych svg.</summary>
public static class StripSvg
{
    public const int Width = 176;
    public const int Height = 112;
    public const int BarWidth = 148;
    public const int MaxLabel = 12;

    // wariant 2 (E5.1): liczby w akcencie, podpisy biale
    private const string Accent = "#8B5CF6";
    private const string LabelColor = "#E6E7EB";
    private const string Grey = "#9AA0AA";

    private static readonly string[] Days = ["вс", "пн", "вт", "ср", "чт", "пт", "сб"];
    private static readonly ConcurrentDictionary<string, (string ViewBox, string Paths)> Glyphs = new();

    /// <summary>Podpis celu w OSD: Общая, Spotify, Discord, Игра.</summary>
    public static string Label(string target) => target switch
    {
        "master" => "Общая",
        "spotify" => "Spotify",
        "discord" => "Discord",
        "foreground" => "Игра",
        _ => throw new ArgumentException("nieznany cel pokretla: " + target),
    };

    public static string Clock(DateTimeOffset now) => Frame(
        Text(88, 62, now.ToString("HH:mm", CultureInfo.InvariantCulture), 46, Accent, "middle")
        + Text(88, 94, Days[(int)now.DayOfWeek] + " " + now.ToString("dd.MM", CultureInfo.InvariantCulture), 19, LabelColor, "middle"));

    public static string Weather(WeatherNow? weather)
    {
        var (glyph, text) = weather is null ? ("weather_cloudy_24_filled", "нет данных") : Core.Weather.Describe(weather.Code, weather.IsDay);
        var temp = weather is null ? "—" : (int)Math.Round(weather.TemperatureC, MidpointRounding.AwayFromZero) + "°";
        return Frame(Icon("fluent/" + glyph, 12, 14, 52, Accent) + Text(164, 58, temp, 42, Accent, "end")
            + Text(88, 98, text, 18, LabelColor, "middle"));
    }

    public static string Cpu(int? percent) => Usage("CPU", percent, null);

    public static string Gpu(GpuReading? gpu) =>
        Usage("GPU", gpu?.Percent, gpu?.TemperatureC is { } t ? t + "°" : null);

    public static string Osd(string target, KnobLevel level)
    {
        var body = Text(14, 30, Shorten(level.Label), 19, "#FFFFFF");
        var glyph = target switch
        {
            "master" => "fluent/speaker_2_24_filled",
            "spotify" => "simple/spotify",
            "discord" => "simple/discord",
            _ => "fluent/window_24_filled",
        };
        if (level.Percent is not { } pct)
            return Frame(body + Icon(glyph, 14, 44, 34, "#6B7080") + Text(162, 72, "нет звука", 20, Grey, "end"));
        if (level.Muted)
            return Frame(body + Icon("fluent/speaker_mute_24_filled", 14, 40, 40, Grey) + Text(162, 76, "выкл", 34, Grey, "end") + Bar(pct, "#4A4E58"));
        return Frame(body + Icon(glyph, 14, 40, 40, Accent) + Text(164, 78, pct + "%", 40, Accent, "end") + Bar(pct, Accent));
    }

    /// <summary>Dluzsze niz 12 znakow -> 11 + "…".</summary>
    public static string Shorten(string label) => label.Length > MaxLabel ? label[..(MaxLabel - 1)] + "…" : label;

    public static string DataUri(string svg) => "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(svg));

    private static string Usage(string label, int? percent, string? extra)
    {
        var body = Text(14, 30, label, 19, LabelColor);
        if (extra is not null) body += Text(164, 30, extra, 19, "#B8BCC6", "end");
        body += Text(164, 72, percent is { } p ? p + "%" : "—", 42, Accent, "end");
        return Frame(body + Bar(percent ?? 0, Accent));
    }

    private static string Frame(string body) =>
        $"""<svg xmlns="http://www.w3.org/2000/svg" width="{Width}" height="{Height}" viewBox="0 0 {Width} {Height}">"""
        + """<defs><radialGradient id="bg" cx="0.5" cy="0.42" r="0.7"><stop offset="0" stop-color="#3C3658"/><stop offset="1" stop-color="#15171B"/></radialGradient>"""
        + $"""<radialGradient id="glow"><stop offset="0" stop-color="{Accent}" stop-opacity="0.45"/><stop offset="1" stop-color="{Accent}" stop-opacity="0"/></radialGradient></defs>"""
        + $"""<rect width="{Width}" height="{Height}" fill="url(#bg)"/>""" + body + "</svg>";

    internal static string Text(int x, int y, string text, int size, string color, string anchor = "start") =>
        $"""<text x="{x}" y="{y}" font-family="Arial" font-size="{size}" font-weight="bold" fill="{color}" text-anchor="{anchor}">{SecurityElement.Escape(text)}</text>""";

    private static string Bar(int percent, string color)
    {
        var w = (int)Math.Round(BarWidth * Math.Clamp(percent, 0, 100) / 100.0, MidpointRounding.AwayFromZero);
        var fill = w > 0 ? $"""<rect id="pasek" x="14" y="88" width="{w}" height="10" rx="5" fill="{color}"/>""" : "";
        return $"""<rect x="14" y="88" width="{BarWidth}" height="10" rx="5" fill="#2B2E35"/>""" + fill;
    }

    // Glif z poswiata (gradient - Qt5Svg nie zna filtrow); <g transform> zamiast zagniezdzonego <svg>
    internal static string Icon(string glyph, int x, int y, int size, string color)
    {
        var (viewBox, paths) = Glyphs.GetOrAdd(glyph, Load);
        var vb = viewBox.Split(' ').Select(v => double.Parse(v, CultureInfo.InvariantCulture)).ToArray();
        var scale = size / vb[2];
        return FormattableString.Invariant(
            $"""<circle cx="{x + size / 2.0}" cy="{y + size / 2.0}" r="{size * 0.75}" fill="url(#glow)"/><g transform="translate({x} {y}) scale({scale:0.####}) translate({-vb[0]} {-vb[1]})" fill="{color}">{paths}</g>""");
    }

    private static (string, string) Load(string glyph)
    {
        using var s = typeof(StripSvg).Assembly.GetManifestResourceStream("Ss552.Core.glify." + glyph.Replace('/', '.'))
            ?? throw new InvalidOperationException("brak glifu " + glyph);
        var svg = new StreamReader(s).ReadToEnd();
        var paths = string.Concat(Regex.Matches(svg, "<path[^>]*\\sd=\"([^\"]+)\"").Select(m => $"""<path d="{m.Groups[1].Value}"/>"""));
        // Simple Icons wypelniaja cale 24x24 - margines jak w ikonach czesci 4
        var viewBox = glyph.StartsWith("simple/", StringComparison.Ordinal) ? "-2 -2 28 28" : Regex.Match(svg, "viewBox=\"([^\"]+)\"").Groups[1].Value;
        return (viewBox, paths);
    }
}

/// <summary>Obraz do wyslania setImage.</summary>
public sealed record StripImage(string Context, string Image);

/// <summary>Stan paska w pluginie (D28-D34): widoczne konteksty pokretel, OSD, odswiezanie, ograniczenie. Tylko watek STA.</summary>
public sealed class Strip(ISensors sensors, TimeProvider time, Func<(double Latitude, double Longitude)> location, FileLog log)
{
    public static readonly TimeSpan OsdTime = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan MinInterval = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan SensorInterval = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan WeatherInterval = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan WeatherMaxAge = TimeSpan.FromHours(1);
    public static readonly TimeSpan WeatherTimeout = TimeSpan.FromSeconds(10);

    private const string KnobPrefix = PluginActions.Prefix + "knob-";

    private readonly Dictionary<string, string> visible = [];                                   // kontekst -> cel
    private readonly Dictionary<string, (string Svg, DateTimeOffset At)> sent = [];               // ostatni wyslany obraz
    private readonly Dictionary<string, (KnobLevel Level, DateTimeOffset Until)> osd = [];        // cel -> OSD
    private int? cpu;
    private GpuReading? gpu;
    private DateTimeOffset? sensorsAt, fetchAt, weatherAt;
    private WeatherNow? weather;
    private Task<string>? fetch;

    /// <summary>willAppear; akcje inne niz knob-* sa pomijane.</summary>
    public void Appear(string action, string context)
    {
        if (!action.StartsWith(KnobPrefix, StringComparison.Ordinal)) return;
        var target = action[KnobPrefix.Length..];
        if (!PluginActions.KnobTargets.Contains(target)) return;
        visible[context] = target;
        sent.Remove(context); // host pokazuje obraz z profilu - wyslac od nowa
    }

    public void Disappear(string context)
    {
        visible.Remove(context);
        sent.Remove(context);
    }

    /// <summary>Po komendzie pokretla: OSD na 3 s od ostatniego zdarzenia.</summary>
    public void Knob(string target, KnobLevel level) => osd[target] = (level, time.GetUtcNow() + OsdTime);

    /// <summary>Odczyty, gdy pora, i obrazy do wyslania teraz.</summary>
    public IReadOnlyList<StripImage> Tick()
    {
        var now = time.GetUtcNow();
        if (visible.Count == 0) return [];
        if (sensorsAt is null || now - sensorsAt >= SensorInterval)
        {
            cpu = sensors.CpuPercent();
            gpu = sensors.Gpu();
            sensorsAt = now;
        }
        UpdateWeather(now);

        var images = new List<StripImage>();
        foreach (var (context, target) in visible)
        {
            var svg = Render(target, now);
            if (sent.TryGetValue(context, out var last) && (last.Svg == svg || now - last.At < MinInterval)) continue;
            sent[context] = (svg, now);
            images.Add(new StripImage(context, StripSvg.DataUri(svg)));
        }
        return images;
    }

    /// <summary>Czas do nastepnego Tick: zmiana minuty, odczyt czujnikow, koniec OSD, wstrzymany obraz (max 1 min).</summary>
    public TimeSpan Wait()
    {
        var now = time.GetUtcNow();
        var next = now + TimeSpan.FromMinutes(1);
        if (visible.Count == 0) return next - now;

        var local = time.GetLocalNow();
        Earlier(now + (TimeSpan.FromMinutes(1) - TimeSpan.FromTicks(local.TimeOfDay.Ticks % TimeSpan.TicksPerMinute)));
        if (sensorsAt is { } s) Earlier(s + SensorInterval);
        foreach (var (_, until) in osd.Values) if (until > now) Earlier(until);
        foreach (var (context, target) in visible)
            if (sent.TryGetValue(context, out var last) && last.Svg != Render(target, now)) Earlier(last.At + MinInterval);
        return next > now ? next - now : TimeSpan.FromMilliseconds(1);

        void Earlier(DateTimeOffset at)
        {
            if (at < next) next = at;
        }
    }

    private string Render(string target, DateTimeOffset now)
    {
        if (osd.TryGetValue(target, out var o) && now < o.Until) return StripSvg.Osd(target, o.Level);
        return target switch
        {
            "master" => StripSvg.Clock(time.GetLocalNow()),
            "spotify" => StripSvg.Weather(weatherAt is { } at && now - at <= WeatherMaxAge ? weather : null),
            "discord" => StripSvg.Cpu(cpu),
            _ => StripSvg.Gpu(gpu),
        };
    }

    // Zapytanie w tle (D33); watek STA nigdy nie czeka na siec
    private void UpdateWeather(DateTimeOffset now)
    {
        if (fetch is null && (fetchAt is null || now - fetchAt >= WeatherInterval))
        {
            fetchAt = now;
            try
            {
                var (lat, lon) = location();
                // shortcut: CancellationTokenSource bez Dispose (raz na 15 min), timer i tak gasnie po 10 s
                fetch = sensors.GetAsync(Weather.Url(lat, lon), new CancellationTokenSource(WeatherTimeout).Token);
            }
            catch (Exception e)
            {
                log.Warn("pasek: pogoda: " + e.Message);
            }
        }
        if (fetch is not { IsCompleted: true } done) return;
        fetch = null;
        if (!done.IsCompletedSuccessfully)
            log.Warn("pasek: pogoda: " + (done.Exception?.GetBaseException().Message ?? "przekroczony czas"));
        else if (Weather.Parse(done.Result) is { } w)
            (weather, weatherAt) = (w, now);
        else
            log.Warn("pasek: pogoda: zla odpowiedz Open-Meteo");
    }
}
