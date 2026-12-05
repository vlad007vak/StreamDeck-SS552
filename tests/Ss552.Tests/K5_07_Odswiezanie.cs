using System.Diagnostics;

namespace Ss552.Tests;

[Trait("K", "K5.7")]
public class K5_07_Odswiezanie
{
    [Fact]
    public void Zegar_NowyObrazPrzyZmianieMinuty_NieCzesciej()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();
        Assert.True(e.Strip.Wait() <= TimeSpan.FromSeconds(30));

        e.Time.Now = Pasek.Start.AddSeconds(29.9); // 21:47:59.9
        Assert.Empty(e.Strip.Tick());

        e.Time.Now = Pasek.Start.AddSeconds(30); // 21:48:00
        Assert.Equal(["21:48", "пт 04.12"], Pasek.Texts(Pasek.Last(e.Strip.Tick(), "c1")!));
    }

    [Fact]
    public void CpuGpu_Co2s()
    {
        var e = Pasek.Strip();
        e.Sensors.Get = _ => new TaskCompletionSource<string>().Task;
        e.Strip.Appear(Pasek.Knob("discord"), "c3");
        e.Strip.Appear(Pasek.Knob("foreground"), "c4");

        for (var s = 0; s <= 4; s++)
        {
            e.Strip.Tick();
            e.Time.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.Equal(3, e.Sensors.CpuCalls); // 0 s, 2 s, 4 s
        Assert.Equal(3, e.Sensors.GpuCalls);
    }

    [Fact]
    public void CpuGpu_NowaWartosc_NowyObraz()
    {
        var e = Pasek.Strip();
        e.Sensors.Get = _ => new TaskCompletionSource<string>().Task;
        e.Strip.Appear(Pasek.Knob("discord"), "c3");
        e.Strip.Appear(Pasek.Knob("foreground"), "c4");
        e.Strip.Tick();

        e.Sensors.Cpu = 50;
        e.Sensors.GpuValue = new GpuReading(80, 70);
        e.Time.Advance(TimeSpan.FromSeconds(2));
        var img = e.Strip.Tick();

        Assert.Contains("50%", Pasek.Texts(Pasek.Last(img, "c3")!));
        Assert.Contains("80%", Pasek.Texts(Pasek.Last(img, "c4")!));
        Assert.Contains("70°", Pasek.Texts(Pasek.Last(img, "c4")!));
    }

    [Fact]
    public void BezWidocznychSegmentow_ZadnychOdczytowIZapytan()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(PluginActions.Prefix + "app-claude", "k1");

        for (var s = 0; s < 20; s++)
        {
            e.Strip.Tick();
            e.Time.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.Equal(0, e.Sensors.CpuCalls);
        Assert.Equal(0, e.Sensors.GpuCalls);
        Assert.Empty(e.Sensors.Urls);
    }

    [Fact]
    public void Pogoda_PrzyPierwszymWidocznym_PotemCo15Min()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("spotify"), "c2");
        var img = e.Strip.Tick().ToList();
        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        img.AddRange(e.Strip.Tick());

        Assert.Single(e.Sensors.Urls);
        var t = Pasek.Texts(Pasek.Last(img, "c2")!);
        Assert.Contains("3°", t);
        Assert.Contains("морось", t);

        e.Time.Advance(TimeSpan.FromMinutes(14));
        e.Strip.Tick();
        Assert.Single(e.Sensors.Urls);

        e.Time.Advance(TimeSpan.FromMinutes(1));
        e.Strip.Tick();
        Assert.Equal(2, e.Sensors.Urls.Count);
    }

    [Fact]
    public void Pogoda_Blad_OstatniaWartosc_IWpisWLogu()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("spotify"), "c2");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        e.Strip.Tick();

        e.Sensors.Get = _ => Task.FromException<string>(new HttpRequestException("brak sieci"));
        e.Time.Advance(TimeSpan.FromMinutes(15));
        var img = e.Strip.Tick().ToList();
        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        img.AddRange(e.Strip.Tick());

        Assert.Equal(2, e.Sensors.Urls.Count);
        Assert.Null(Pasek.Last(img, "c2")); // obraz bez zmian: dalej 3°
        Assert.Contains("[WRN]", e.LogText);
        Assert.Contains("pogoda", e.LogText);
    }

    [Fact]
    public void Pogoda_StarszaNiz1h_Kreska()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("spotify"), "c2");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        e.Strip.Tick();
        e.Sensors.Get = _ => Task.FromException<string>(new HttpRequestException("brak sieci"));

        e.Time.Advance(TimeSpan.FromMinutes(59));
        var img = e.Strip.Tick().ToList();
        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        img.AddRange(e.Strip.Tick());
        Assert.Null(Pasek.Last(img, "c2"));

        e.Time.Advance(TimeSpan.FromMinutes(2));
        img = e.Strip.Tick().ToList();
        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        img.AddRange(e.Strip.Tick());
        var t = Pasek.Texts(Pasek.Last(img, "c2")!);
        Assert.Contains("—", t);
        Assert.Contains("нет данных", t);
    }

    [Fact]
    public void Pogoda_ZawieszoneZapytanie_NieBlokujePokretel()
    {
        var e = Pasek.Strip();
        e.Sensors.Get = _ => new TaskCompletionSource<string>().Task; // nigdy nie wroci
        e.Strip.Appear(Pasek.Knob("spotify"), "c2");
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromSeconds(1));

        var sw = Stopwatch.StartNew();
        e.Strip.Knob("master", new KnobLevel("Общая", 45, false));
        var img = e.Strip.Tick();
        sw.Stop();

        Assert.Contains("45%", Pasek.Texts(Pasek.Last(img, "c1")!));
        Assert.True(sw.ElapsedMilliseconds < 500, $"Tick {sw.ElapsedMilliseconds} ms");
        Assert.Single(e.Sensors.Urls);
    }
}
