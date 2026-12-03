using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace Ss552.Tests;

/// <summary>Prawdziwe komunikaty Stream Station 3.10 z sondy E3.0 (sonda.log, 2026-12-03).</summary>
internal static class Probki
{
    public const string KeyDown = """{"action":"local.ss552.sonda.key","context":"53q98j5ubgj9zq5h4ec40fqm4u33t5v5","device":"d989f776a29e75444d431afea1e3f096","event":"keyDown","payload":{"controller":"Keypad","coordinates":{"column":0,"row":2},"isInMultiAction":false,"settings":{},"state":0,"userDesiredState":1}}""";
    public const string KeyUp = """{"action":"local.ss552.sonda.key","context":"53q98j5ubgj9zq5h4ec40fqm4u33t5v5","device":"d989f776a29e75444d431afea1e3f096","event":"keyUp","payload":{"controller":"Keypad","coordinates":{"column":0,"row":2},"isInMultiAction":false,"settings":{},"state":0,"userDesiredState":1}}""";
    public const string RotatePlus = """{"action":"local.ss552.sonda.knob","context":"640k4t25l90vbt44s9ft7zqtvya72z09","device":"d989f776a29e75444d431afea1e3f096","event":"dialRotate","payload":{"coordinates":{"column":0,"row":0},"pressed":false,"settings":{},"ticks":1}}""";
    public const string RotateMinus = """{"action":"local.ss552.sonda.knob","context":"640k4t25l90vbt44s9ft7zqtvya72z09","device":"d989f776a29e75444d431afea1e3f096","event":"dialRotate","payload":{"coordinates":{"column":0,"row":0},"pressed":false,"settings":{},"ticks":-1}}""";
    public const string DialDown = """{"action":"local.ss552.sonda.knob","context":"640k4t25l90vbt44s9ft7zqtvya72z09","device":"d989f776a29e75444d431afea1e3f096","event":"dialDown","payload":{"controller":"Knob","coordinates":{"column":0,"row":0},"settings":{}}}""";
    public const string DialUp = """{"action":"local.ss552.sonda.knob","context":"640k4t25l90vbt44s9ft7zqtvya72z09","device":"d989f776a29e75444d431afea1e3f096","event":"dialUp","payload":{"controller":"Knob","coordinates":{"column":0,"row":0},"settings":{}}}""";
    public const string WillAppear = """{"action":"local.ss552.sonda.key","context":"53q98j5ubgj9zq5h4ec40fqm4u33t5v5","device":"d989f776a29e75444d431afea1e3f096","event":"willAppear","payload":{"controller":"Keypad","coordinates":{"column":0,"row":2},"isInMultiAction":false,"settings":{},"state":0}}""";
    public const string WillDisappear = """{"action":"local.ss552.sonda.knob","context":"640k4t25l90vbt44s9ft7zqtvya72z09","device":"d989f776a29e75444d431afea1e3f096","event":"willDisappear","payload":{"controller":"Knob","coordinates":{"column":0,"row":0},"isInMultiAction":false,"settings":{},"state":0}}""";
    public const string TitleParameters = """{"action":"local.ss552.sonda.key","context":"53q98j5ubgj9zq5h4ec40fqm4u33t5v5","device":"d989f776a29e75444d431afea1e3f096","event":"titleParametersDidChange","payload":{"controller":"Keypad","coordinates":{"column":0,"row":2},"settings":{},"state":0,"title":"","titleParameters":{"fontFamily":"HarmonyOS Sans","fontSize":13,"fontStyle":"Regular","fontUnderline":false,"showTitle":true,"titleAlignment":"bottom","titleColor":"#ffffff"}}}""";
    public const string DeviceDidConnect = """{"device":"d989f776a29e75444d431afea1e3f096","deviceInfo":{"name":"N4V254250D2783A4B","size":{"columns":1,"rows":1},"type":0},"event":"deviceDidConnect"}""";

    public const string KeyContext = "53q98j5ubgj9zq5h4ec40fqm4u33t5v5";
    public const string KnobContext = "640k4t25l90vbt44s9ft7zqtvya72z09";

    /// <summary>Argumenty startu z sondy (-info skrocone).</summary>
    public static string[] Args(int port) =>
    [
        "-port", port.ToString(), "-pluginUUID", "2U3P7LIHB2YS3F8MO78RJ70N390026YP",
        "-registerEvent", "registerPlugin",
        "-info", """{"application":{"language":"ru","platform":"windows","version":"2.9"},"devices":[{"name":"N4V25","size":{"columns":5,"rows":3},"type":0}]}""",
    ];

    /// <summary>Probka z podmieniona akcja i kontekstem.</summary>
    public static string With(string probka, string action, string context)
    {
        var o = Obj(probka);
        o["action"] = action;
        o["context"] = context;
        return o.ToJsonString();
    }

    public static string Key(string name, string context = "k1", string probka = KeyDown) =>
        With(probka, PluginActions.Prefix + name, context);

    public static string Rotate(string target, int ticks, string? context = null)
    {
        var o = Obj(RotatePlus);
        o["action"] = PluginActions.Prefix + "knob-" + target;
        o["context"] = context ?? "ctx-" + target;
        o["payload"]!["ticks"] = ticks;
        return o.ToJsonString();
    }

    public static string Dial(string target, string probka = DialDown) =>
        With(probka, PluginActions.Prefix + "knob-" + target, "ctx-" + target);

    private static System.Text.Json.Nodes.JsonObject Obj(string json) =>
        System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
}

/// <summary>Falszywa Stream Station: serwer WebSocket na 127.0.0.1, zbiera komunikaty od pluginu.</summary>
internal sealed class FakeStreamStation : IAsyncDisposable
{
    private readonly HttpListener listener = new();
    private readonly BlockingCollection<string> inbox = [];
    private readonly ConcurrentQueue<string> all = new();
    private WebSocket? ws;
    private Task? receiving;

    public int Port { get; }

    public FakeStreamStation()
    {
        Port = FreePort();
        listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
        listener.Start();
    }

    public static int FreePort()
    {
        var l = new TcpListener(IPAddress.Loopback, 0);
        l.Start();
        var port = ((IPEndPoint)l.LocalEndpoint).Port;
        l.Stop();
        return port;
    }

    /// <summary>Wszystkie komunikaty od pluginu (lacznie z rejestracja).</summary>
    public IReadOnlyList<string> All => [.. all];

    public async Task AcceptAsync(TimeSpan timeout)
    {
        var context = await listener.GetContextAsync().WaitAsync(timeout);
        ws = (await context.AcceptWebSocketAsync(null)).WebSocket;
        receiving = Task.Run(ReceiveLoop);
    }

    private async Task ReceiveLoop()
    {
        var buf = new byte[64 * 1024];
        try
        {
            while (ws!.State == WebSocketState.Open)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult r;
                do { r = await ws.ReceiveAsync(buf, CancellationToken.None); ms.Write(buf, 0, r.Count); } while (!r.EndOfMessage);
                if (r.MessageType == WebSocketMessageType.Close) break;
                var text = Encoding.UTF8.GetString(ms.ToArray());
                all.Enqueue(text);
                inbox.Add(text);
            }
        }
        catch (Exception) { } // plugin zerwal polaczenie
    }

    /// <summary>Nastepny komunikat od pluginu albo wyjatek po czasie.</summary>
    public string Next(TimeSpan timeout) =>
        inbox.TryTake(out var m, timeout) ? m : throw new TimeoutException("brak komunikatu od pluginu");

    public Task SendAsync(string json) =>
        ws!.SendAsync(Encoding.UTF8.GetBytes(json), WebSocketMessageType.Text, true, CancellationToken.None);

    public async Task CloseAsync()
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try { await ws!.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "koniec", cts.Token); }
        catch (Exception) { }
    }

    public void Abort() => ws?.Abort();

    public async ValueTask DisposeAsync()
    {
        ws?.Abort();
        if (receiving is not null) await Task.WhenAny(receiving, Task.Delay(1000));
        listener.Close();
    }
}

/// <summary>PluginHost polaczony z falszywa Stream Station; kazde wywolanie komendy zapisane.</summary>
internal sealed class PluginRun : IAsyncDisposable
{
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<Call> calls = new();

    public sealed record Call(string[] Args, int ThreadId, ApartmentState Apartment);

    public FakeStreamStation Server { get; } = new();
    public string Dir { get; } = Path.Combine(Path.GetTempPath(), "ss552-plugin-" + Guid.NewGuid().ToString("N"));
    public FileLog Log { get; }
    public Task<int> Result { get; private set; } = Task.FromResult(-1);

    /// <summary>Komenda: domyslnie sukces (0).</summary>
    public Func<string[], int> Handler { get; set; } = _ => App.Ok;

    public IReadOnlyList<Call> Calls => [.. calls];
    public IReadOnlyList<string[]> Commands => [.. calls.Select(c => c.Args)];
    public string LogText => File.Exists(Log.Path) ? File.ReadAllText(Log.Path) : "";

    private PluginRun()
    {
        Directory.CreateDirectory(Dir);
        Log = new FileLog(Path.Combine(Dir, "log.txt"));
    }

    /// <summary>Start hosta, przyjecie polaczenia i odczyt rejestracji.</summary>
    public static async Task<PluginRun> StartAsync(Func<string[], int>? handler = null, string registerEvent = "registerPlugin")
    {
        var run = new PluginRun();
        if (handler is not null) run.Handler = handler;
        var host = new PluginHost(args =>
        {
            run.calls.Enqueue(new Call(args, Environment.CurrentManagedThreadId, Thread.CurrentThread.GetApartmentState()));
            return run.Handler(args);
        }, run.Log);
        run.Result = host.RunAsync(new PluginArgs(run.Server.Port, "TOKEN", registerEvent, null));
        await run.Server.AcceptAsync(Timeout);
        run.Registration = run.Server.Next(Timeout);
        return run;
    }

    public string Registration { get; private set; } = "";

    public Task SendAsync(string json) => Server.SendAsync(json);

    /// <summary>Czeka, az liczba wywolan komend osiagnie n.</summary>
    public void WaitForCalls(int n)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (calls.Count < n)
        {
            if (sw.Elapsed > Timeout) throw new TimeoutException($"wywolan {calls.Count}, oczekiwano {n}");
            Thread.Sleep(10);
        }
    }

    /// <summary>Zamyka polaczenie po stronie hosta i zwraca kod pluginu (limit 2 s, K3.8).</summary>
    public async Task<int> CloseAsync()
    {
        await Server.CloseAsync();
        return await Result.WaitAsync(TimeSpan.FromSeconds(2));
    }

    public async ValueTask DisposeAsync()
    {
        await Server.DisposeAsync();
        try { await Result.WaitAsync(TimeSpan.FromSeconds(2)); } catch (Exception) { }
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
