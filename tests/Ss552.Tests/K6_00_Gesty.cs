using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Ss552.Tests;

/// <summary>Pomocnicy czesci 6: zdarzenia przyciskow, czasy gestow, oczekiwane PNG stanow.</summary>
internal static class Gest
{
    public const string Power = "power";
    public const string Git = "git-status";
    public const string PngPrefix = "data:image/png;base64,";

    public static readonly DateTimeOffset T0 = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset At(double seconds) => T0 + TimeSpan.FromSeconds(seconds);

    public static PluginEvent Down(string name, string ctx = "k1") => PluginEvent.Parse(Probki.Key(name, ctx))!;
    public static PluginEvent Up(string name, string ctx = "k1") => PluginEvent.Parse(Probki.Key(name, ctx, Probki.KeyUp))!;
    public static PluginEvent Gone(string name, string ctx = "k1") => PluginEvent.Parse(Probki.Key(name, ctx, Probki.WillDisappear))!;

    /// <summary>Lista komend gestow jako tekst "kontekst:komenda | ..." (pusta = "").</summary>
    public static string Cmd(IReadOnlyList<GestureCommand> list) =>
        string.Join(" | ", list.Select(c => c.Context + ":" + string.Join(' ', c.Command)));

    public static string Appear(string name, string ctx) => Probki.Key(name, ctx, Probki.WillAppear);
    public static string Disappear(string name, string ctx) => Probki.Key(name, ctx, Probki.WillDisappear);

    public static byte[] Png(string state) => File.ReadAllBytes(Path.Combine(Pasek.RepoRoot(), "assets", "ikony", state + ".png"));
    public static string PngUri(string state) => PngPrefix + Convert.ToBase64String(Png(state));
}

/// <summary>PluginHost z ikonami stanu i gestami (zegar systemowy) polaczony z falszywa Stream Station (K6.1, K6.3, K6.4, K6.6, K6.7).</summary>
internal sealed class StanRun : IAsyncDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(6);

    private readonly ConcurrentQueue<string[]> calls = new();
    private readonly ConcurrentQueue<string?> readThreads = new();
    private int reads;

    public FakeStreamStation Server { get; } = new();
    public FakeAudio Audio { get; } = new();
    public ConcurrentDictionary<string, string> State { get; } = new() { ["mic"] = "mic-on", ["output"] = "output-glosniki" };
    public Func<string[], int> Handler { get; set; } = _ => App.Ok;
    /// <summary>Odczyt baterii (czesc 8); null = PluginHost bez przycisku baterii.</summary>
    public Func<BatteryDevice, BatteryReading>? BatteryRead { get; set; }
    public string Dir { get; } = Path.Combine(Path.GetTempPath(), "ss552-stan-" + Guid.NewGuid().ToString("N"));
    public FileLog Log { get; }
    public Task<int> Result { get; private set; } = Task.FromResult(-1);
    public IReadOnlyList<string[]> Commands => [.. calls];
    public int Reads => Volatile.Read(ref reads);
    public IReadOnlyList<string?> ReadThreads => [.. readThreads];
    public string LogText => File.Exists(Log.Path) ? File.ReadAllText(Log.Path) : "";

    private StanRun()
    {
        Directory.CreateDirectory(Dir);
        Log = new FileLog(Path.Combine(Dir, "log.txt"));
    }

    /// <param name="configure">Przygotowanie przed startem (np. Audio.WatchError).</param>
    public static async Task<StanRun> StartAsync(Action<StanRun>? configure = null)
    {
        var run = new StanRun();
        configure?.Invoke(run);
        var icons = new StateIcons(action =>
        {
            Interlocked.Increment(ref run.reads);
            run.readThreads.Enqueue(Thread.CurrentThread.Name);
            return run.State[action];
        }, run.Log);
        var host = new PluginHost(args =>
        {
            run.calls.Enqueue(args);
            return run.Handler(args);
        }, run.Log, icons: icons, watch: run.Audio.Watch,
            battery: run.BatteryRead is { } read ? new BatteryButton(read, TimeProvider.System, run.Log) : null);
        run.Result = host.RunAsync(new PluginArgs(run.Server.Port, "TOKEN", "registerPlugin", null));
        await run.Server.AcceptAsync(Timeout);
        run.Server.Next(Timeout); // rejestracja
        return run;
    }

    public Task SendAsync(string json) => Server.SendAsync(json);

    /// <summary>Nastepny komunikat danego zdarzenia dla kontekstu (inne pomijane).</summary>
    public JsonObject Next(string ev, string context)
    {
        var sw = Stopwatch.StartNew();
        while (true)
        {
            var left = Timeout - sw.Elapsed;
            if (left <= TimeSpan.Zero) throw new TimeoutException($"brak {ev} dla {context}");
            var m = JsonNode.Parse(Server.Next(left))!.AsObject();
            if ((string?)m["event"] == ev && (string?)m["context"] == context) return m;
        }
    }

    public JsonObject NextImage(string context) => Next("setImage", context);

    /// <summary>Przez caly czas within zaden komunikat ev dla kontekstu (null = dla zadnego).</summary>
    public void None(string ev, string? context, TimeSpan within)
    {
        var sw = Stopwatch.StartNew();
        while (true)
        {
            var left = within - sw.Elapsed;
            if (left <= TimeSpan.Zero) return;
            string text;
            try { text = Server.Next(left); }
            catch (TimeoutException) { return; }
            var m = JsonNode.Parse(text)!.AsObject();
            if ((string?)m["event"] == ev && (context is null || (string?)m["context"] == context))
                Assert.Fail($"nieoczekiwany {ev}: {text}");
        }
    }

    public void WaitForCalls(int n, TimeSpan? timeout = null)
    {
        var sw = Stopwatch.StartNew();
        while (calls.Count < n)
        {
            if (sw.Elapsed > (timeout ?? Timeout)) throw new TimeoutException($"wywolan {calls.Count}, oczekiwano {n}");
            Thread.Sleep(10);
        }
    }

    /// <summary>Przez within liczba wywolan zostaje n.</summary>
    public void CallsStay(int n, TimeSpan within)
    {
        Thread.Sleep(within);
        Assert.Equal(n, calls.Count);
    }

    public static void WaitUntil(Func<bool> condition, string what)
    {
        var sw = Stopwatch.StartNew();
        while (!condition())
        {
            if (sw.Elapsed > Timeout) throw new TimeoutException(what);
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
