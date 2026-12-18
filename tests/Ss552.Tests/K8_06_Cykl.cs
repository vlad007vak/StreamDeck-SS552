using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Cykl Arctis -> Razer -> Arctis, odczyt przy pokazaniu / nacisnieciu / co 5 min, tylko widoczny, obraz przy zmianie (D59, D60).</summary>
[Trait("K", "K8.6")]
public sealed class K8_06_Cykl : IDisposable
{
    private readonly Przycisk p = new();

    public void Dispose() => p.Dispose();

    [Theory]
    [InlineData("local.ss552.bateria", true)]
    [InlineData("local.ss552.power", false)]
    [InlineData("local.ss552.mic", false)]
    [InlineData(null, false)]
    public void Handles_TylkoBateria(string? akcja, bool tak)
    {
        Assert.Equal(tak, BatteryButton.Handles(akcja));
    }

    [Fact]
    public void Appear_OdczytArctis_Obraz()
    {
        p.B.Appear(Akcja, "c1");

        var obraz = Assert.Single(p.B.Tick());

        Assert.Equal("c1", obraz.Context);
        Assert.Equal(Svg(BatteryDevice.Arctis, new(61)), obraz.Image);
        Assert.Equal([BatteryDevice.Arctis], p.Odczyty);
        Assert.Equal(BatteryDevice.Arctis, p.B.Device);
    }

    [Fact]
    public void Press_Razer_PotemArctis()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();

        p.Stale = new BatteryReading(64);
        p.B.Press();
        Assert.Equal(BatteryDevice.Razer, p.B.Device);
        Assert.Equal(Svg(BatteryDevice.Razer, new(64)), Assert.Single(p.B.Tick()).Image);

        p.Stale = new BatteryReading(29);
        p.B.Press();
        Assert.Equal(BatteryDevice.Arctis, p.B.Device);
        Assert.Equal(Svg(BatteryDevice.Arctis, new(29)), Assert.Single(p.B.Tick()).Image);

        Assert.Equal([BatteryDevice.Arctis, BatteryDevice.Razer, BatteryDevice.Arctis], p.Odczyty);
    }

    [Fact]
    public void NiedostepneZostajeWCyklu()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();
        p.Stale = BatteryReading.None;

        p.B.Press();

        Assert.Equal(Svg(BatteryDevice.Razer, BatteryReading.None), Assert.Single(p.B.Tick()).Image);
        p.B.Press();
        Assert.Equal(BatteryDevice.Arctis, p.B.Device);
    }

    [Fact]
    public void Odczyt_Co5Min_NieCzesciej()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();
        Assert.Equal(Przycisk.T0 + BatteryButton.Interval, p.B.Next());

        p.Time.Advance(BatteryButton.Interval - TimeSpan.FromSeconds(1));
        p.B.Tick();
        Assert.Single(p.Odczyty);

        p.Time.Advance(TimeSpan.FromSeconds(1));
        p.B.Tick();
        Assert.Equal(2, p.Odczyty.Count);
        Assert.Equal(p.Time.Now + BatteryButton.Interval, p.B.Next());
    }

    [Fact]
    public void Press_LiczyOdNowa5Min()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();
        p.Time.Advance(TimeSpan.FromMinutes(4));

        p.B.Press();
        p.B.Tick();

        Assert.Equal(p.Time.Now + BatteryButton.Interval, p.B.Next());
    }

    [Fact]
    public void TenSamWynik_ObrazNieWysylanyPonownie_ZmianaWysylana()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();

        p.Time.Advance(BatteryButton.Interval);
        Assert.Empty(p.B.Tick());

        p.Stale = new BatteryReading(60);
        p.Time.Advance(BatteryButton.Interval);
        Assert.Equal(Svg(BatteryDevice.Arctis, new(60)), Assert.Single(p.B.Tick()).Image);
        Assert.Equal(3, p.Odczyty.Count);
    }

    [Fact]
    public void Niewidoczny_ZeroOdczytow()
    {
        Assert.Empty(p.B.Tick());
        Assert.Null(p.B.Next());

        p.B.Press();
        Assert.Empty(p.B.Tick());

        p.B.Appear(Akcja, "c1");
        p.B.Tick();
        p.B.Disappear("c1");
        p.Time.Advance(TimeSpan.FromHours(1));

        Assert.Empty(p.B.Tick());
        Assert.Null(p.B.Next());
        Assert.Single(p.Odczyty);
    }

    [Fact]
    public void InnaAkcja_Pomijana()
    {
        p.B.Appear(PluginActions.Prefix + "mic", "c1");

        Assert.Empty(p.B.Tick());
        Assert.Empty(p.Odczyty);
    }

    [Fact]
    public void PonownePokazanie_SwiezyOdczyt_ObrazOdNowa()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Tick();
        p.B.Disappear("c1");

        p.B.Appear(Akcja, "c1");

        Assert.Equal(Svg(BatteryDevice.Arctis, new(61)), Assert.Single(p.B.Tick()).Image);
        Assert.Equal(2, p.Odczyty.Count);
    }

    [Fact]
    public void DwaKonteksty_ObaDostajaObraz_JedenOdczyt()
    {
        p.B.Appear(Akcja, "c1");
        p.B.Appear(Akcja, "c2");

        var obrazy = p.B.Tick();

        Assert.Equal(["c1", "c2"], obrazy.Select(o => o.Context).Order());
        Assert.Single(p.Odczyty);
    }

    [Fact]
    public void WyjatekOdczytu_Kreska_WpisWLogu()
    {
        p.Blad = new InvalidOperationException("awaria");
        p.B.Appear(Akcja, "c1");

        Assert.Equal(Svg(BatteryDevice.Arctis, BatteryReading.None), Assert.Single(p.B.Tick()).Image);
        Assert.Contains("[WRN]", p.LogText);
    }
}
