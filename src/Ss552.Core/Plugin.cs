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
    /// <summary>System 4: x2 sen, 2 s restart (D44) - nie komenda CLI, tylko gest.</summary>
    public const string Power = Prefix + "power";
    public const string Battery = Prefix + "bateria";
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
/// <param name="icons">Ikony stanu mic / output / cooler (czesci 6, 7); null = bez.</param>
/// <param name="watch">Powiadomienia Core Audio (IAudio.Watch, D41); null = bez.</param>
/// <param name="time">Zegar czasow odbioru zdarzen (gesty, D43); null = systemowy.</param>
/// <param name="battery">Przycisk baterii System 8 (czesc 8); null = bez.</param>
public sealed class PluginHost(Func<string[], int> run, FileLog log, Strip? strip = null, Func<string, KnobLevel>? level = null,
    StateIcons? icons = null, Func<Action, IDisposable>? watch = null, TimeProvider? time = null, BatteryButton? battery = null)
{
    private const string AudioEvent = "ss552.audio"; // wewnetrzne: powiadomienie Core Audio (D41)

    private readonly Queue<(PluginEvent E, DateTimeOffset At)> queue = new();
    private readonly TimeProvider clock = time ?? TimeProvider.System;
    private readonly Gestures gestures = new();
    private bool closed, audioQueued;
    private ClientWebSocket? ws;

    /// <summary>0 = host zamknal polaczenie; inny kod = brak polaczenia albo zerwane.</summary>
    public async Task<int> RunAsync(PluginArgs args)
    {
        using var socket = new ClientWebSocket();
        ws = socket;
        var worker = new Thread(Worker) { IsBackground = true, Name = "ss552-plugin" };
        if (OperatingSystem.IsWindows()) worker.SetApartmentState(ApartmentState.STA); // COM: Shell, Core Audio
        IDisposable? watching = null;
        try
        {
            log.Info($"plugin: start, port {args.Port}");
            await socket.ConnectAsync(new Uri($"ws://127.0.0.1:{args.Port}"), CancellationToken.None);
            await SendAsync(new JsonObject { ["event"] = args.RegisterEvent, ["uuid"] = args.PluginUuid });
            log.Info("plugin: zarejestrowany");
            worker.Start();
            watching = Watch();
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
            try { watching?.Dispose(); }
            catch (Exception ex) { log.Warn($"plugin: koniec zdarzen audio: {ex.Message}"); }
            lock (queue)
            {
                closed = true;
                Monitor.PulseAll(queue);
            }
            if (worker.IsAlive) worker.Join(TimeSpan.FromSeconds(1)); // biezaca komenda moze dokonczyc
        }
    }

    // Bez zdarzen audio plugin dziala dalej (ikony odswieza tylko po komendach i willAppear)
    private IDisposable? Watch()
    {
        if (watch is null) return null;
        try { return watch(AudioChanged); }
        catch (Exception ex)
        {
            log.Error($"plugin: zdarzenia audio niedostepne: {ex.GetType().Name}: {ex.Message}");
            return null;
        }
    }

    // Dowolny watek (Core Audio, MTA): tylko jedno czekajace zdarzenie w kolejce, stan czyta watek STA
    private void AudioChanged()
    {
        lock (queue)
        {
            if (closed || audioQueued) return;
            audioQueued = true;
            queue.Enqueue((new PluginEvent(AudioEvent, null, null, 0), clock.GetUtcNow()));
            Monitor.Pulse(queue);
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
            else if (e.Event is "keyDown" or "keyUp" or "dialRotate" or "dialDown" or "willAppear" or "willDisappear")
                lock (queue)
                {
                    queue.Enqueue((e, clock.GetUtcNow())); // czas odbioru: gesty nie zaleza od kolejki (D43)
                    Monitor.Pulse(queue);
                }
        }
    }

    // Watek STA: zdarzenia po kolei; obroty tego samego pokretla czekajace w kolejce -> jedna suma (D14).
    // Czeka najwyzej do nastepnego terminu (pasek, przytrzymanie) i jest jedynym nadawca (D34).
    private void Worker()
    {
        while (true)
        {
            (PluginEvent E, DateTimeOffset At)? item = null;
            lock (queue)
            {
                while (queue.Count == 0 && !closed)
                {
                    if (Wait() is not { } wait) Monitor.Wait(queue);
                    else if (!Monitor.Wait(queue, wait)) break;
                }
                if (closed) return;
                if (queue.Count > 0) item = Next();
            }
            if (item is { } i) Handle(i.E, i.At);
            else foreach (var g in gestures.Due(clock.GetUtcNow())) Execute(g.Command, g.Context, knob: false);
            if (strip is not null) SendImages(strip.Tick, "pasek");
            if (icons is not null) SendImages(icons.Tick, "ikony stanu");
            if (battery is not null) SendImages(battery.Tick, "bateria");
        }
    }

    // Najblizszy termin paska, przytrzymania albo odczytu baterii; null = czekac na zdarzenie
    private TimeSpan? Wait()
    {
        TimeSpan? wait = strip is null ? null : StripWait(strip);
        if (gestures.Next() is { } hold && (wait is null || hold - clock.GetUtcNow() < wait)) wait = hold - clock.GetUtcNow();
        if (battery?.Next() is { } read && (wait is null || read - clock.GetUtcNow() < wait)) wait = read - clock.GetUtcNow();
        return wait < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : wait;
    }

    // Blad paska nie moze zabic watku (przyciski przestalyby dzialac)
    private TimeSpan StripWait(Strip s)
    {
        try
        {
            var t = s.Wait();
            return t < TimeSpan.FromMilliseconds(1) ? TimeSpan.FromMilliseconds(1) : t > TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : t;
        }
        catch (Exception ex)
        {
            log.Error($"pasek: {ex.GetType().Name}: {ex.Message}");
            return TimeSpan.FromSeconds(1);
        }
    }

    // pod blokada kolejki
    private (PluginEvent, DateTimeOffset) Next()
    {
        var (e, at) = queue.Dequeue();
        if (e.Event == AudioEvent) audioQueued = false;
        if (e.Event == "dialRotate")
        {
            var ticks = e.Ticks;
            while (queue.TryPeek(out var next) && next.E.Event == "dialRotate"
                && next.E.Context == e.Context && next.E.Action == e.Action)
                ticks += queue.Dequeue().E.Ticks;
            e = e with { Ticks = ticks };
        }
        return (e, at);
    }

    private void Handle(PluginEvent e, DateTimeOffset at)
    {
        if (e.Event == AudioEvent)
        {
            icons?.Changed();
            return;
        }
        if (e.Event == "willAppear")
        {
            strip?.Appear(e.Action ?? "", e.Context ?? "");
            icons?.Appear(e.Action ?? "", e.Context ?? "");
            battery?.Appear(e.Action ?? "", e.Context ?? "");
            return;
        }
        if (e.Event == "willDisappear")
        {
            strip?.Disappear(e.Context ?? "");
            icons?.Disappear(e.Context ?? "");
            battery?.Disappear(e.Context ?? "");
        }
        if (Gestures.Handles(e.Action) || e.Event == "willDisappear")
        {
            foreach (var g in gestures.Handle(e, at)) Execute(g.Command, g.Context, knob: false);
            return;
        }
        if (e.Event == "keyUp") return;
        if (BatteryButton.Handles(e.Action))
        {
            battery?.Press(); // bez komendy: odczyt i obraz przy Tick (D59)
            return;
        }

        var command = PluginActions.Command(e);
        if (command is null)
        {
            if (e.Event != "dialRotate" || e.Ticks != 0) log.Warn($"plugin: nieznana akcja {e.Event}: {e.Action}");
            return;
        }
        var knob = strip is not null && e.Event is "dialRotate" or "dialDown";
        Execute(command, e.Context, knob);
        if (knob) strip!.Knob(command[1], Level(command[1]));
    }

    private void Execute(string[] command, string? context, bool knob)
    {
        int code;
        try { code = run(command); }
        catch (Exception ex)
        {
            log.Error($"plugin: {string.Join(' ', command)}: {ex.GetType().Name}: {ex.Message}");
            code = App.Error;
        }
        // pokretlo z paskiem: zamiast trojkata (zaslania segment) OSD "нет звука" (D29)
        if (code != App.Ok && context is not null && !knob) Send("showAlert", new JsonObject { ["event"] = "showAlert", ["context"] = context });
        if (command[0] is "mic" or "output") icons?.Changed(); // stan od razu, bez czekania na zdarzenie (D41)
        else if (command[0] == "cooler") icons?.Changed("cooler"); // plik swiezy po toggle - bez drugiego pomocnika (D53)
    }

    // Poziom do OSD; blad odczytu -> "нет звука" zamiast przerwania petli
    private KnobLevel Level(string target)
    {
        try { if (level is not null) return level(target); }
        catch (Exception ex) { log.Warn($"pasek: poziom {target}: {ex.Message}"); }
        return new KnobLevel(StripSvg.Label(target), null, false);
    }

    private void SendImages(Func<IReadOnlyList<StripImage>> tick, string what)
    {
        IReadOnlyList<StripImage> images;
        try { images = tick(); }
        catch (Exception ex)
        {
            log.Error($"{what}: {ex.GetType().Name}: {ex.Message}");
            return;
        }
        foreach (var i in images)
            Send("setImage", new JsonObject
            {
                ["event"] = "setImage",
                ["context"] = i.Context,
                ["payload"] = new JsonObject { ["image"] = i.Image, ["target"] = 0 },
            });
    }

    private void Send(string what, JsonObject message)
    {
        try { SendAsync(message).GetAwaiter().GetResult(); }
        catch (Exception ex) { log.Warn($"plugin: {what}: {ex.Message}"); }
    }

    // Jedyny nadawca po rejestracji: watek STA (D34) - blokada niepotrzebna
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
        actions.Add(Action(PluginActions.Power, "SS-552: power (×2 sen, 2 s restart)", "Keypad"));
        actions.Add(Action(PluginActions.Battery, "SS-552: bateria (Arctis / mysz)", "Keypad"));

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
