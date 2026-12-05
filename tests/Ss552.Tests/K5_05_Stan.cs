namespace Ss552.Tests;

[Trait("K", "K5.5")]
public class K5_05_Stan
{
    private static readonly KnobLevel Ogolna45 = new("Общая", 45, false);

    [Fact]
    public void WillAppear_OdRazuObrazInformacji()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");

        var img = e.Strip.Tick();

        var obraz = Assert.Single(img);
        Assert.Equal("c1", obraz.Context);
        Assert.Equal(["21:47", "пт 04.12"], Pasek.Texts(obraz.Image));
    }

    [Theory]
    [InlineData("spotify", "нет данных")]
    [InlineData("discord", "CPU")]
    [InlineData("foreground", "GPU")]
    public void SegmentInformacjiWgPokretla(string target, string tekst)
    {
        var e = Pasek.Strip();
        e.Sensors.Get = _ => new TaskCompletionSource<string>().Task; // pogoda jeszcze nie przyszla
        e.Strip.Appear(Pasek.Knob(target), "c1");

        var obraz = Pasek.Last(e.Strip.Tick(), "c1");

        Assert.NotNull(obraz);
        Assert.Contains(tekst, Pasek.Texts(obraz));
    }

    [Fact]
    public void AkcjePrzyciskow_NigdyBezObrazu()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(PluginActions.Prefix + "app-claude", "k1");
        e.Strip.Appear("com.hotspot.streamdock.system.hotkey", "k2");

        Assert.Empty(e.Strip.Tick());
        e.Time.Advance(TimeSpan.FromMinutes(1));
        Assert.Empty(e.Strip.Tick());
    }

    [Fact]
    public void WillDisappear_KoniecObrazowDlaKontekstu()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();

        e.Strip.Disappear("c1");
        e.Time.Advance(TimeSpan.FromMinutes(1));
        e.Strip.Knob("master", Ogolna45);

        Assert.Empty(e.Strip.Tick());
    }

    [Fact]
    public void ZdarzeniePokretla_Osd_Po3sInformacja()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromSeconds(1));

        e.Strip.Knob("master", Ogolna45);
        var osd = Pasek.Last(e.Strip.Tick(), "c1");
        Assert.NotNull(osd);
        Assert.Contains("45%", Pasek.Texts(osd));

        e.Time.Advance(TimeSpan.FromMilliseconds(2900));
        Assert.Null(Pasek.Last(e.Strip.Tick(), "c1"));

        e.Time.Advance(TimeSpan.FromMilliseconds(100));
        var info = Pasek.Last(e.Strip.Tick(), "c1");
        Assert.NotNull(info);
        Assert.Contains("21:47", Pasek.Texts(info));
    }

    [Fact]
    public void KolejneZdarzenie_PrzedluzaOsd()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromSeconds(1));
        e.Strip.Knob("master", Ogolna45);
        e.Strip.Tick();

        e.Time.Advance(TimeSpan.FromSeconds(2));
        e.Strip.Knob("master", Ogolna45 with { Percent = 47 });
        Assert.Contains("47%", Pasek.Texts(Pasek.Last(e.Strip.Tick(), "c1")!));

        e.Time.Advance(TimeSpan.FromSeconds(2)); // 4 s od pierwszego, 2 s od ostatniego
        Assert.Null(Pasek.Last(e.Strip.Tick(), "c1"));

        e.Time.Advance(TimeSpan.FromSeconds(1));
        Assert.Contains("21:47", Pasek.Texts(Pasek.Last(e.Strip.Tick(), "c1")!));
    }

    [Fact]
    public void InnePokretla_BezZmian()
    {
        var e = Pasek.Strip();
        e.Sensors.Get = _ => new TaskCompletionSource<string>().Task;
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Appear(Pasek.Knob("discord"), "c3");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromSeconds(1));

        e.Strip.Knob("master", Ogolna45);
        var img = e.Strip.Tick();

        Assert.NotNull(Pasek.Last(img, "c1"));
        Assert.Null(Pasek.Last(img, "c3"));
    }

    [Fact]
    public void DwaWidoczneKontekstyTegoSamegoPokretla_ObaOsd()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Appear(Pasek.Knob("master"), "c1b");
        e.Strip.Tick();
        e.Time.Advance(TimeSpan.FromSeconds(1));

        e.Strip.Knob("master", Ogolna45);
        var img = e.Strip.Tick();

        Assert.Contains("45%", Pasek.Texts(Pasek.Last(img, "c1")!));
        Assert.Contains("45%", Pasek.Texts(Pasek.Last(img, "c1b")!));
    }

    [Fact]
    public void PokretloBezWidocznegoKontekstu_Nic()
    {
        var e = Pasek.Strip();

        e.Strip.Knob("spotify", new KnobLevel("Spotify", 30, false));

        Assert.Empty(e.Strip.Tick());
    }

    [Fact]
    public void PonownyWillAppear_PoPowrocieZFolderu_OdRazuObraz()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();
        e.Strip.Disappear("c1");
        e.Time.Advance(TimeSpan.FromSeconds(5));

        e.Strip.Appear(Pasek.Knob("master"), "c1");

        Assert.NotNull(Pasek.Last(e.Strip.Tick(), "c1"));
    }
}
