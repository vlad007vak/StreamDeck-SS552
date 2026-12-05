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
    public static string Url(double latitude, double longitude) => throw new NotImplementedException();

    /// <summary>Zepsuty JSON / brak pol -> null.</summary>
    public static WeatherNow? Parse(string json) => throw new NotImplementedException();

    /// <summary>Glif = nazwa pliku Fluent bez .svg (np. weather_rain_24_filled), opis po rosyjsku.</summary>
    public static (string Glyph, string Text) Describe(int code, bool isDay) => throw new NotImplementedException();
}

/// <summary>Segmenty paska 176x112 jako SVG (D27-D29); tylko SVG Tiny (Qt5Svg).</summary>
public static class StripSvg
{
    public const int Width = 176;
    public const int Height = 112;
    public const int BarWidth = 148;
    public const int MaxLabel = 12;

    /// <summary>Podpis celu w OSD: Общая, Spotify, Discord, Игра.</summary>
    public static string Label(string target) => throw new NotImplementedException();

    public static string Clock(DateTimeOffset now) => throw new NotImplementedException();
    public static string Weather(WeatherNow? weather) => throw new NotImplementedException();
    public static string Cpu(int? percent) => throw new NotImplementedException();
    public static string Gpu(GpuReading? gpu) => throw new NotImplementedException();
    public static string Osd(string target, KnobLevel level) => throw new NotImplementedException();

    /// <summary>Dluzsze niz 12 znakow -> 11 + "…".</summary>
    public static string Shorten(string label) => throw new NotImplementedException();

    public static string DataUri(string svg) => throw new NotImplementedException();
}

/// <summary>Obraz do wyslania setImage.</summary>
public sealed record StripImage(string Context, string Image);

/// <summary>Stan paska w pluginie (D28-D34): widoczne konteksty pokretel, OSD, odswiezanie, ograniczenie.</summary>
public sealed class Strip(ISensors sensors, TimeProvider time, Func<(double Latitude, double Longitude)> location, FileLog log)
{
    public static readonly TimeSpan OsdTime = TimeSpan.FromSeconds(3);
    public static readonly TimeSpan MinInterval = TimeSpan.FromMilliseconds(100);
    public static readonly TimeSpan SensorInterval = TimeSpan.FromSeconds(2);
    public static readonly TimeSpan WeatherInterval = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan WeatherMaxAge = TimeSpan.FromHours(1);
    public static readonly TimeSpan WeatherTimeout = TimeSpan.FromSeconds(10);

    /// <summary>willAppear; akcje inne niz knob-* sa pomijane.</summary>
    public void Appear(string action, string context) => throw new NotImplementedException();

    public void Disappear(string context) => throw new NotImplementedException();

    /// <summary>Po komendzie pokretla: OSD na 3 s od ostatniego zdarzenia.</summary>
    public void Knob(string target, KnobLevel level) => throw new NotImplementedException();

    /// <summary>Odczyty, gdy pora, i obrazy do wyslania teraz.</summary>
    public IReadOnlyList<StripImage> Tick() => throw new NotImplementedException();

    /// <summary>Czas do nastepnego Tick.</summary>
    public TimeSpan Wait() => throw new NotImplementedException();
}
