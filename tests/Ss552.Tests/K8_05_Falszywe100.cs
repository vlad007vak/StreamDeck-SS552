using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Przycisk System 8 na falszywym zegarze: odczyty zapisywane, wynik ustawiany w tescie.</summary>
internal sealed class Przycisk : IDisposable
{
    public static readonly DateTimeOffset T0 = new(2026, 12, 18, 21, 0, 0, TimeSpan.Zero);

    private readonly string dir = Path.Combine(Path.GetTempPath(), "ss552-bateria-" + Guid.NewGuid().ToString("N"));

    public FakeTime Time { get; } = new(T0);
    public List<BatteryDevice> Odczyty { get; } = [];
    public Queue<BatteryReading> Kolejka { get; } = new();
    public BatteryReading Stale { get; set; } = new(61);
    public Exception? Blad { get; set; }
    public FileLog Log { get; }
    public BatteryButton B { get; }

    public Przycisk()
    {
        Directory.CreateDirectory(dir);
        Log = new FileLog(Path.Combine(dir, "log.txt"));
        B = new BatteryButton(d =>
        {
            Odczyty.Add(d);
            if (Blad is { } e) throw e;
            return Kolejka.Count > 0 ? Kolejka.Dequeue() : Stale;
        }, Time, Log);
    }

    public string LogText => File.Exists(Log.Path) ? File.ReadAllText(Log.Path) : "";

    public void Dispose()
    {
        try { Directory.Delete(dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}

/// <summary>Razer 255 = mozliwe falszywe 100 % po wlaczeniu: obraz bez zmian, ponowny odczyt po 3 s (D65, Z3).</summary>
[Trait("K", "K8.5")]
public sealed class K8_05_Falszywe100 : IDisposable
{
    private readonly Przycisk p = new();

    public void Dispose() => p.Dispose();

    // Przycisk widoczny, wybrana mysz, obraz myszy 64 % juz wyslany
    private void MyszWidoczna()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();
        p.Stale = new BatteryReading(64);
        p.B.Press();
        Assert.Equal(Svg(BatteryDevice.Razer, new(64)), Assert.Single(p.B.Tick()).Image);
        p.Odczyty.Clear();
    }

    [Fact]
    public void Pierwsze255_BezObrazu_Termin3s_PotemPrawdziwy()
    {
        MyszWidoczna();
        p.Time.Advance(BatteryButton.Interval);
        p.Kolejka.Enqueue(new BatteryReading(100, Unsure: true));
        p.Kolejka.Enqueue(new BatteryReading(63));

        Assert.Empty(p.B.Tick());
        Assert.Equal(p.Time.Now + TimeSpan.FromSeconds(3), p.B.Next());

        p.Time.Advance(TimeSpan.FromSeconds(2.9));
        Assert.Empty(p.B.Tick());
        Assert.Single(p.Odczyty);

        p.Time.Advance(TimeSpan.FromSeconds(0.1));
        Assert.Equal(Svg(BatteryDevice.Razer, new(63)), Assert.Single(p.B.Tick()).Image);
        Assert.Equal(2, p.Odczyty.Count);
    }

    [Fact]
    public void DwaRazy255_Sto()
    {
        MyszWidoczna();
        p.Time.Advance(BatteryButton.Interval);
        p.Kolejka.Enqueue(new BatteryReading(100, Unsure: true));
        p.Kolejka.Enqueue(new BatteryReading(100, Unsure: true));

        Assert.Empty(p.B.Tick());
        p.Time.Advance(BatteryButton.Recheck);

        Assert.Equal(Svg(BatteryDevice.Razer, new(100)), Assert.Single(p.B.Tick()).Image);
        Assert.Equal(p.Time.Now + BatteryButton.Interval, p.B.Next());
    }

    [Fact]
    public void Najpierw255_PotemWylaczona_Kreska()
    {
        MyszWidoczna();
        p.Time.Advance(BatteryButton.Interval);
        p.Kolejka.Enqueue(new BatteryReading(100, Unsure: true));
        p.Kolejka.Enqueue(BatteryReading.None);

        p.B.Tick();
        p.Time.Advance(BatteryButton.Recheck);

        Assert.Equal(Svg(BatteryDevice.Razer, BatteryReading.None), Assert.Single(p.B.Tick()).Image);
    }

    [Fact]
    public void Stale_3s_I_5min()
    {
        Assert.Equal(TimeSpan.FromSeconds(3), BatteryButton.Recheck);
        Assert.Equal(TimeSpan.FromMinutes(5), BatteryButton.Interval);
    }
}
