using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ss552.Tests;

/// <summary>Falszywe EC (D48): bajt 0x98 w pamieci, kazde wywolanie z kopia pakietu.</summary>
internal sealed class FakeEc : ICoolerEc
{
    public byte Value { get; set; }
    public List<(string Method, byte[] Packet)> Calls { get; } = [];
    /// <summary>Wlasna odpowiedz Get_Data; null = [1, Value, 0...].</summary>
    public Func<byte[], byte[]>? Get { get; set; }
    /// <summary>Wlasna odpowiedz Set_Data; null = Value = pakiet[1], wynik [1, 0...].</summary>
    public Func<byte[], byte[]>? Set { get; set; }

    public string Trace => string.Join(' ', Calls.Select(c => c.Method));
    public IReadOnlyList<byte[]> Sets => [.. Calls.Where(c => c.Method == "Set_Data").Select(c => c.Packet)];

    public byte[] GetData(byte[] packet)
    {
        Calls.Add(("Get_Data", (byte[])packet.Clone()));
        return Get is not null ? Get(packet) : Chlodzenie.Pakiet(0x01, Value);
    }

    public byte[] SetData(byte[] packet)
    {
        Calls.Add(("Set_Data", (byte[])packet.Clone()));
        if (Set is not null) return Set(packet);
        Value = packet[1];
        return Chlodzenie.Pakiet(0x01);
    }
}

/// <summary>Folder jak %ProgramData%\StreamDeckSS552 (istnieje - tworzy go instalator, D51).</summary>
internal sealed class CoolerDir : IDisposable
{
    public string Dir { get; } = Path.Combine(Path.GetTempPath(), "ss552-cooler-" + Guid.NewGuid().ToString("N"));
    public string File => Path.Combine(Dir, "cooler.json");

    public CoolerDir() => Directory.CreateDirectory(Dir);

    public void Dispose()
    {
        try { Directory.Delete(Dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

/// <summary>Pomocnicy czesci 7: pakiety EC, plik stanu jak od pomocnika, argumenty schtasks (D50-D52).</summary>
internal static class Chlodzenie
{
    public const string Toggle = "/run /tn \"\\StreamDeckSS552\\Cooler toggle\"";
    public const string Stan = "/run /tn \"\\StreamDeckSS552\\Cooler stan\"";
    public const string BrakPomocnika = @"[ERR] cooler: brak pomocnika (zadanie \StreamDeckSS552\Cooler toggle)";

    /// <summary>Pakiet 32 B: podane bajty na poczatku, reszta 0.</summary>
    public static byte[] Pakiet(params byte[] poczatek)
    {
        var p = new byte[32];
        poczatek.CopyTo(p, 0);
        return p;
    }

    /// <summary>Plik stanu zapisany recznie (niezaleznie od CoolerState.Write), UTF-8 bez BOM.</summary>
    public static void Zapisz(string path, string stan, DateTime czasUtc, string? bajt = "0x06", string? blad = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = new JsonObject { ["stan"] = stan };
        if (bajt is not null) json["bajt"] = bajt;
        json["czas"] = czasUtc.ToString("O");
        if (blad is not null) json["blad"] = blad;
        File.WriteAllText(path, json.ToJsonString(), new UTF8Encoding(false));
    }

    public static void Swiezy(string path, string stan, string? blad = null) =>
        Zapisz(path, stan, DateTime.UtcNow, stan == "on" ? "0x86" : "0x06", blad);

    public static void Stary(string path, string stan) => Zapisz(path, stan, DateTime.UtcNow.AddMinutes(-1));

    public static JsonElement Czytaj(string path) => JsonDocument.Parse(File.ReadAllBytes(path)).RootElement.Clone();

    public static TimeSpan Suma(IEnumerable<TimeSpan> czasy) => czasy.Aggregate(TimeSpan.Zero, (a, t) => a + t);

    /// <summary>Odpowiedz Get_Data przy nieudanym odczycie (K7.2, K7.3).</summary>
    public static Func<byte[], byte[]> Awaria(string jaka) => jaka switch
    {
        "wyjatek" => _ => throw new InvalidOperationException("Odmowa dostepu"),
        "flaga0" => _ => Pakiet(0x00, 0x86),
        "krotki" => _ => [0x01],
        "pusty" => _ => [],
        _ => throw new ArgumentException(jaka),
    };

    public static TheoryData<string> Awarie => ["wyjatek", "flaga0", "krotki", "pusty"];
}

/// <summary>App w trybie pluginu (falszywa platforma i Stream Station); pomocnik = Helper(argumenty schtasks) -> kod (K7.6).</summary>
internal sealed class CoolerRun : IAsyncDisposable
{
    public TestEnv Env { get; } = new();
    public FakeStreamStation Server { get; } = new();
    /// <summary>Argumenty kazdego uruchomienia schtasks.exe (watek STA).</summary>
    public ConcurrentQueue<string> Tasks { get; } = new();
    public Func<string, int> Helper { get; set; } = _ => 0;
    public Task<int> Result { get; private set; } = Task.FromResult(-1);
    public string StateFile => Env.Paths.CoolerStateFile;

    public static async Task<CoolerRun> StartAsync(Action<CoolerRun>? configure = null)
    {
        var run = new CoolerRun();
        configure?.Invoke(run);
        run.Env.P.RunHiddenHandler = (file, args) =>
        {
            run.Tasks.Enqueue(file + " " + args);
            return new ProcessResult(run.Helper(args), "");
        };
        var app = new App(run.Env.P, run.Env.Paths, TestEnv.ExePath, run.Env.A);
        run.Result = Task.Run(() => app.Run(Probki.Args(run.Server.Port)));
        await run.Server.AcceptAsync(StanRun.Timeout);
        run.Server.Next(StanRun.Timeout); // rejestracja
        return run;
    }

    public Task SendAsync(string json) => Server.SendAsync(json);

    public JsonObject Next(string ev, string context)
    {
        var sw = Stopwatch.StartNew();
        while (true)
        {
            var left = StanRun.Timeout - sw.Elapsed;
            if (left <= TimeSpan.Zero) throw new TimeoutException($"brak {ev} dla {context}");
            var m = JsonNode.Parse(Server.Next(left))!.AsObject();
            if ((string?)m["event"] == ev && (string?)m["context"] == context) return m;
        }
    }

    public string NextImage(string context) => (string)Next("setImage", context)["payload"]!["image"]!;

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

    public async ValueTask DisposeAsync()
    {
        await Server.DisposeAsync();
        try { await Result.WaitAsync(TimeSpan.FromSeconds(2)); } catch (Exception) { }
        Env.Dispose();
    }
}
