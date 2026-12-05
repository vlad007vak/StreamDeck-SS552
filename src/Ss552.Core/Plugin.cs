using System.Globalization;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ss552.Core;

/// <summary>Argumenty trybu pluginu od Stream Station (SPEC 3.0, K3.1).</summary>
public sealed record PluginArgs(int Port, string PluginUuid, string RegisterEvent, string? Info)
{
    /// <summary>Tryb pluginu = pierwszy argument zaczyna sie od "-" (komendy CLI nigdy).</summary>
    public static bool IsPluginMode(string[] args) => args.Length > 0 && args[0].StartsWith('-');

    /// <summary>Brak -port / -pluginUUID / -registerEvent albo zly port -> UsageException.</summary>
    public static PluginArgs Parse(string[] args)
    {
        string? Value(string name)
        {
            var i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        var port = Value("-port");
        if (!int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out var p) || p is < 1 or > 65535)
            throw new UsageException($"plugin: zly -port \"{port}\"");
        return new PluginArgs(p,
            Value("-pluginUUID") ?? throw new UsageException("plugin: brak -pluginUUID"),
            Value("-registerEvent") ?? throw new UsageException("plugin: brak -registerEvent"),
            Value("-info"));
    }
}

/// <summary>Komunikat od Stream Station; Ticks tylko dla dialRotate (K3.3).</summary>
public sealed record PluginEvent(string Event, string? Action, string? Context, int Ticks)
{
    /// <summary>Zepsuty JSON albo brak "event" -> null.</summary>
    public static PluginEvent? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;
            if (r.ValueKind != JsonValueKind.Object || Text(r, "event") is not { } ev) return null;
            var ticks = r.TryGetProperty("payload", out var p) && p.ValueKind == JsonValueKind.Object
                && p.TryGetProperty("ticks", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var n) ? n : 0;
            return new PluginEvent(ev, Text(r, "action"), Text(r, "context"), ticks);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonElement o, string name) =>
        o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}

/// <summary>Akcje pluginu: przyciski = ShortcutCatalog (D13), pokretla = knob-&lt;cel&gt; (D14).</summary>
public static class PluginActions
{
    public const string Prefix = "local.ss552.";
    private const string KnobPrefix = Prefix + "knob-";

    public static IReadOnlyList<string> KnobTargets { get; } = ["master", "spotify", "discord", "foreground"];

    private static readonly Dictionary<string, string> Keys =
        ShortcutCatalog.Entries.ToDictionary(e => Prefix + e.Name, e => e.Arguments);

    /// <summary>Komenda CLI dla zdarzenia; null = nic do zrobienia (keyUp, willAppear, nieznana akcja...).</summary>
    public static string[]? Command(PluginEvent e)
    {
        if (e.Action is null) return null;
        if (e.Event == "keyDown") return Keys.TryGetValue(e.Action, out var a) ? a.Split(' ') : null;
        if (!e.Action.StartsWith(KnobPrefix, StringComparison.Ordinal)) return null;
        var target = e.Action[KnobPrefix.Length..];
        if (!KnobTargets.Contains(target)) return null;
        return e.Event switch
        {
            "dialRotate" when e.Ticks != 0 => ["volume", target, e.Ticks.ToString(CultureInfo.InvariantCulture)],
            "dialDown" => ["mute", target],
            _ => null,
        };
    }
}

/// <summary>Tryb pluginu: WebSocket do Stream Station, komendy po kolei na jednym watku STA (D12, D15).</summary>
/// <param name="strip">Pasek (czesc 5); null = bez obrazow (jak w czesci 3).</param>
/// <param name="level">Poziom celu pokretla po komendzie (OSD).</param>
public sealed class PluginHost(Func<string[], int> run, FileLog log, Strip? strip = null, Func<string, KnobLevel>? level = null)
{
    private readonly Queue<PluginEvent> queue = new();
    private bool closed;
    private ClientWebSocket? ws;

    /// <summary>0 = host zamknal polaczenie; inny kod = brak polaczenia albo zerwane.</summary>
    public async Task<int> RunAsync(PluginArgs args)
    {
        using var socket = new ClientWebSocket();
        ws = socket;
        var worker = new Thread(Worker) { IsBackground = true, Name = "ss552-plugin" };
        if (OperatingSystem.IsWindows()) worker.SetApartmentState(ApartmentState.STA); // COM: Shell, Core Audio
        try
        {
            log.Info($"plugin: start, port {args.Port}");
            await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{args.Port}"), CancellationToken.None);
            await SendAsync(new JsonObject { ["event"] = args.RegisterEvent, ["uuid"] = args.PluginUuid });
            log.Info("plugin: zarejestrowany");
            worker.Start();
            await ReceiveLoop(socket);
            log.Info("plugin: koniec, Stream Station zamknela polaczenie");
            return App.Ok;
        }
        catch (Exception e) when (e is WebSocketException or IOException or OperationCanceledException)
        {
            log.Error($"plugin: polaczenie z 127.0.0.1:{args.Port}: {e.Message}");
            return App.Error;
        }
        finally
        {
            lock (queue)
            {
                closed = true;
                Monitor.PulseAll(queue);
            }
            if (worker.IsAlive) worker.Join(TimeSpan.FromSeconds(1)); // biezaca komenda moze dokonczyc
        }
    }

    private async Task ReceiveLoop(ClientWebSocket socket)
    {
        var buf = new byte[16 * 1024];
        while (socket.State == WebSocketState.Open)
        {
            using var ms = new MemoryStream();
            WebSocketReceiveResult r;
            do
            {
                r = await socket.ReceiveAsync(buf, CancellationToken.None);
                ms.Write(buf, 0, r.Count);
            } while (!r.EndOfMessage);

            if (r.MessageType == WebSocketMessageType.Close)
            {
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "", CancellationToken.None);
                return;
            }
            var text = Encoding.UTF8.GetString(ms.ToArray());
            var e = PluginEvent.Parse(text);
            if (e is null)
                log.Warn("plugin: zly komunikat: " + (text.Length > 200 ? text[..200] : text));
            else if (e.Event is "keyDown" or "dialRotate" or "dialDown")
                lock (queue)
                {
                    queue.Enqueue(e);
                    Monitor.Pulse(queue);
                }
        }
    }

    // Watek STA: komendy po kolei; obroty tego samego pokretla czekajace w kolejce -> jedna suma (D14)
    private void Worker()
    {
        while (true)
        {
            PluginEvent e;
            lock (queue)
            {
                while (queue.Count == 0 && !closed) Monitor.Wait(queue);
                if (closed) return;
                e = queue.Dequeue();
                if (e.Event == "dialRotate")
                {
                    var ticks = e.Ticks;
                    while (queue.TryPeek(out var next) && next.Event == "dialRotate"
                        && next.Context == e.Context && next.Action == e.Action)
                        ticks += queue.Dequeue().Ticks;
                    e = e with { Ticks = ticks };
                }
            }

            var command = PluginActions.Command(e);
            if (command is null)
            {
                if (e.Event != "dialRotate" || e.Ticks != 0) log.Warn($"plugin: nieznana akcja {e.Event}: {e.Action}");
                continue;
            }

            int code;
            try { code = run(command); }
            catch (Exception ex)
            {
                log.Error($"plugin: {string.Join(' ', command)}: {ex.GetType().Name}: {ex.Message}");
                code = App.Error;
            }
            if (code != App.Ok && e.Context is not null) Alert(e.Context);
        }
    }

    private void Alert(string context)
    {
        try { SendAsync(new JsonObject { ["event"] = "showAlert", ["context"] = context }).GetAwaiter().GetResult(); }
        catch (Exception ex) { log.Warn("plugin: showAlert: " + ex.Message); }
    }

    // shortcut: jedyny nadawca po rejestracji to watek STA; przy kolejnych nadawcach (czesc 5-6) dodac blokade
    private Task SendAsync(JsonObject message) =>
        ws!.SendAsync(Encoding.UTF8.GetBytes(message.ToJsonString()), WebSocketMessageType.Text, true, CancellationToken.None);
}

/// <summary>Folder pluginu: manifest.json + ikona (D13, K3.9).</summary>
public static class PluginManifest
{
    public const string FileName = "manifest.json";
    public const string Icon = "icon.png";

    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder);
        var actions = new JsonArray();
        foreach (var e in ShortcutCatalog.Entries)
            actions.Add(Action(PluginActions.Prefix + e.Name, "SS-552: " + e.Arguments, "Keypad"));
        foreach (var t in PluginActions.KnobTargets)
            actions.Add(Action(PluginActions.Prefix + "knob-" + t, "SS-552: volume / mute " + t, "Knob"));

        var manifest = new JsonObject
        {
            ["Actions"] = actions,
            ["Author"] = "local",
            ["Category"] = "SS-552",
            ["CategoryIcon"] = Icon,
            ["CodePath"] = "ss552.exe",
            ["CodePathWin"] = "ss552.exe",
            ["Description"] = "ss552.exe w trybie pluginu (SPEC czesc 3)",
            ["Icon"] = Icon,
            ["Name"] = "SS-552",
            ["SDKVersion"] = 1,
            ["Version"] = "3.0",
            ["OS"] = new JsonArray(new JsonObject { ["Platform"] = "windows", ["MinimumVersion"] = "10" }),
            ["Software"] = new JsonObject { ["MinimumVersion"] = "2.9" },
        };
        File.WriteAllText(Path.Combine(folder, FileName),
            manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));

        using var icon = typeof(PluginManifest).Assembly.GetManifestResourceStream("Ss552.Core.icon.png")
            ?? throw new InvalidOperationException("brak zasobu icon.png");
        using var file = File.Create(Path.Combine(folder, Icon));
        icon.CopyTo(file);
    }

    private static JsonObject Action(string uuid, string name, string controller) => new()
    {
        ["Icon"] = Icon,
        ["Name"] = name,
        ["States"] = new JsonArray(new JsonObject { ["Image"] = Icon }),
        ["Controllers"] = new JsonArray(controller),
        ["SupportedInMultiActions"] = false,
        ["Tooltip"] = name,
        ["UUID"] = uuid,
    };
}
