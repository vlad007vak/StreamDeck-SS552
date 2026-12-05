using System.Collections.Concurrent;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Ss552.Tests;

/// <summary>Falszywy zegar: czas ustawiany recznie, strefa UTC (Clock pokazuje czas z offsetem).</summary>
internal sealed class FakeTime(DateTimeOffset start) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = start;
    public override DateTimeOffset GetUtcNow() => Now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public void Advance(TimeSpan by) => Now += by;
}

/// <summary>Falszywe czujniki: wartosci ustawiane w tescie, kazde wywolanie liczone.</summary>
internal sealed class FakeSensors : ISensors
{
    private int cpuCalls, gpuCalls;

    public int? Cpu { get; set; } = 12;
    public GpuReading? GpuValue { get; set; } = new(30, 54);
    public Func<string, Task<string>> Get { get; set; } = _ => Task.FromResult(Pasek.Probka);
    public ConcurrentQueue<string> Urls { get; } = new();
    public ConcurrentQueue<string?> Threads { get; } = new();

    public int CpuCalls => cpuCalls;
    public int GpuCalls => gpuCalls;

    public int? CpuPercent()
    {
        Interlocked.Increment(ref cpuCalls);
        Threads.Enqueue(Thread.CurrentThread.Name);
        return Cpu;
    }

    public GpuReading? Gpu()
    {
        Interlocked.Increment(ref gpuCalls);
        Threads.Enqueue(Thread.CurrentThread.Name);
        return GpuValue;
    }

    public Task<string> GetAsync(string url, CancellationToken cancel)
    {
        Urls.Enqueue(url);
        return Get(url);
    }
}

/// <summary>Pomocnicy: dekodowanie obrazow, teksty, pasek, glify; Strip na falszywkach.</summary>
internal static class Pasek
{
    /// <summary>Prawdziwa odpowiedz Open-Meteo dla Koszalina (2026-12-05 01:30 UTC).</summary>
    public const string Probka = """{"latitude":54.197758,"longitude":16.181063,"generationtime_ms":0.0661611557006836,"utc_offset_seconds":0,"timezone":"GMT","timezone_abbreviation":"GMT","elevation":38.0,"current_units":{"time":"iso8601","interval":"seconds","temperature_2m":"°C","weather_code":"wmo code","is_day":""},"current":{"time":"2026-12-05T01:30","interval":900,"temperature_2m":3.3,"weather_code":51,"is_day":0}}""";

    public const string DataPrefix = "data:image/svg+xml;base64,";

    /// <summary>Piatek 2026-12-04 21:47:30 UTC.</summary>
    public static readonly DateTimeOffset Start = new(2026, 12, 4, 21, 47, 30, TimeSpan.Zero);

    public static string Knob(string target) => PluginActions.Prefix + "knob-" + target;

    public static string Decode(string image)
    {
        Assert.StartsWith(DataPrefix, image);
        return Encoding.UTF8.GetString(Convert.FromBase64String(image[DataPrefix.Length..]));
    }

    /// <summary>SVG albo data URI -> teksty wszystkich elementow &lt;text&gt;.</summary>
    public static List<string> Texts(string svgOrUri)
    {
        var svg = svgOrUri.StartsWith(DataPrefix, StringComparison.Ordinal) ? Decode(svgOrUri) : svgOrUri;
        return XDocument.Parse(svg).Descendants().Where(e => e.Name.LocalName == "text").Select(e => e.Value.Trim()).ToList();
    }

    /// <summary>Szerokosc wypelnienia paska (rect id="pasek"); brak -> 0.</summary>
    public static int Bar(string svg)
    {
        var rect = XDocument.Parse(svg).Descendants().FirstOrDefault(e => e.Name.LocalName == "rect" && (string?)e.Attribute("id") == "pasek");
        return rect is null ? 0 : (int)Math.Round(double.Parse((string)rect.Attribute("width")!, System.Globalization.CultureInfo.InvariantCulture));
    }

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Ss552.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("brak Ss552.slnx");
    }

    /// <summary>Czy SVG zawiera sciezke glifu (np. "fluent/weather_rain_24_filled", "simple/spotify").</summary>
    public static bool HasGlyph(string svg, string glyph)
    {
        var file = File.ReadAllText(Path.Combine(RepoRoot(), "tools", "ikony", "glify", glyph + ".svg"));
        var d = Regex.Match(file, "<path[^>]*\\sd=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(d);
        return svg.Contains(d, StringComparison.Ordinal);
    }

    public sealed record Env(Strip Strip, FakeTime Time, FakeSensors Sensors, FileLog Log)
    {
        public string LogText => File.Exists(Log.Path) ? File.ReadAllText(Log.Path) : "";
    }

    public static Env Strip(DateTimeOffset? start = null)
    {
        var time = new FakeTime(start ?? Start);
        var sensors = new FakeSensors();
        var log = new FileLog(Path.Combine(Path.GetTempPath(), "ss552-pasek-" + Guid.NewGuid().ToString("N"), "log.txt"));
        return new Env(new Strip(sensors, time, () => (54.19, 16.17), log), time, sensors, log);
    }

    /// <summary>Ostatni obraz dla kontekstu z listy (null = brak).</summary>
    public static string? Last(IEnumerable<StripImage> images, string context) =>
        images.LastOrDefault(i => i.Context == context)?.Image;
}

/// <summary>PluginHost z paskiem polaczony z falszywa Stream Station (K5.9).</summary>
internal sealed class PasekRun : IAsyncDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<string[]> calls = new();

    public FakeStreamStation Server { get; } = new();
    public FakeSensors Sensors { get; } = new();
    public string Dir { get; } = Path.Combine(Path.GetTempPath(), "ss552-pasek-" + Guid.NewGuid().ToString("N"));
    public FileLog Log { get; }
    public Task<int> Result { get; private set; } = Task.FromResult(-1);
    public Func<string[], int> Handler { get; set; } = _ => App.Ok;
    public IReadOnlyList<string[]> Commands => [.. calls];
    public string LogText => File.Exists(Log.Path) ? File.ReadAllText(Log.Path) : "";

    private PasekRun()
    {
        Directory.CreateDirectory(Dir);
        Log = new FileLog(Path.Combine(Dir, "log.txt"));
    }

    public static async Task<PasekRun> StartAsync(Func<string, KnobLevel>? level = null)
    {
        var run = new PasekRun();
        var strip = new Strip(run.Sensors, TimeProvider.System, () => (54.19, 16.17), run.Log);
        var host = new PluginHost(args =>
        {
            run.calls.Enqueue(args);
            return run.Handler(args);
        }, run.Log, strip, level ?? (t => new KnobLevel(StripSvg.Label(t), 45, false)));
        run.Result = host.RunAsync(new PluginArgs(run.Server.Port, "TOKEN", "registerPlugin", null));
        await run.Server.AcceptAsync(Timeout);
        run.Server.Next(Timeout); // rejestracja
        return run;
    }

    public Task SendAsync(string json) => Server.SendAsync(json);

    public static string Appear(string target, string? context = null) =>
        Probki.With(Probki.WillAppear, Pasek.Knob(target), context ?? "ctx-" + target);

    public static string Disappear(string target, string? context = null) =>
        Probki.With(Probki.WillDisappear, Pasek.Knob(target), context ?? "ctx-" + target);

    /// <summary>Nastepny setImage dla kontekstu (inne komunikaty pomijane).</summary>
    public JsonObject NextImage(string context)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            var left = Timeout - sw.Elapsed;
            if (left <= TimeSpan.Zero) throw new TimeoutException("brak setImage dla " + context);
            var m = JsonNode.Parse(Server.Next(left))!.AsObject();
            if ((string?)m["event"] == "setImage" && (string?)m["context"] == context) return m;
        }
    }

    public void WaitForCalls(int n)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (calls.Count < n)
        {
            if (sw.Elapsed > Timeout) throw new TimeoutException($"wywolan {calls.Count}, oczekiwano {n}");
            Thread.Sleep(10);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await Server.DisposeAsync();
        try { await Result.WaitAsync(TimeSpan.FromSeconds(2)); } catch (Exception) { }
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
