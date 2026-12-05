namespace Ss552.Tests;

[Trait("K", "K5.2")]
public class K5_02_SegmentOsd
{
    [Theory]
    [InlineData("master", "Общая")]
    [InlineData("spotify", "Spotify")]
    [InlineData("discord", "Discord")]
    [InlineData("foreground", "Игра")]
    public void Podpis_DomyslnyWgCelu(string target, string podpis)
    {
        Assert.Equal(podpis, StripSvg.Label(target));
    }

    [Theory]
    [InlineData("master", "Общая", "fluent/speaker_2_24_filled")]
    [InlineData("spotify", "Spotify", "simple/spotify")]
    [InlineData("discord", "Discord", "simple/discord")]
    [InlineData("foreground", "Opera", "fluent/window_24_filled")]
    public void Glosnosc_PodpisProcentGlifPasek(string target, string podpis, string glif)
    {
        var svg = StripSvg.Osd(target, new KnobLevel(podpis, 45, false));

        var t = Pasek.Texts(svg);
        Assert.Contains(podpis, t);
        Assert.Contains("45%", t);
        Assert.Equal(67, Pasek.Bar(svg));
        Assert.True(Pasek.HasGlyph(svg, glif), "brak glifu " + glif);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 148)]
    [InlineData(2, 3)]
    public void Pasek_Proporcjonalny(int pct, int szerokosc)
    {
        var svg = StripSvg.Osd("master", new KnobLevel("Общая", pct, false));

        Assert.Contains(pct + "%", Pasek.Texts(svg));
        Assert.Equal(szerokosc, Pasek.Bar(svg));
    }

    [Fact]
    public void Wyciszony_Wykl_GlifWyciszenia()
    {
        var svg = StripSvg.Osd("spotify", new KnobLevel("Spotify", 30, true));

        var t = Pasek.Texts(svg);
        Assert.Contains("Spotify", t);
        Assert.Contains("выкл", t);
        Assert.DoesNotContain("30%", t);
        Assert.True(Pasek.HasGlyph(svg, "fluent/speaker_mute_24_filled"));
    }

    [Fact]
    public void BrakSesji_NetZvuka()
    {
        var svg = StripSvg.Osd("discord", new KnobLevel("Discord", null, false));

        var t = Pasek.Texts(svg);
        Assert.Contains("Discord", t);
        Assert.Contains("нет звука", t);
        Assert.DoesNotContain(t, s => s.Contains('%'));
        Assert.Equal(0, Pasek.Bar(svg));
    }

    [Fact]
    public void DlugaNazwa_Skrocona()
    {
        var svg = StripSvg.Osd("foreground", new KnobLevel("FortniteClient-Win64-Shipping", 60, false));

        var t = Pasek.Texts(svg);
        Assert.Contains("FortniteCli…", t);
        Assert.DoesNotContain("FortniteClient-Win64-Shipping", t);
    }

    [Theory]
    [InlineData("Opera", "Opera")]
    [InlineData("ABCDEFGHIJKL", "ABCDEFGHIJKL")]
    [InlineData("ABCDEFGHIJKLM", "ABCDEFGHIJK…")]
    [InlineData("FortniteClient-Win64-Shipping", "FortniteCli…")]
    public void Skracanie_Do12Znakow(string nazwa, string wynik)
    {
        Assert.Equal(wynik, StripSvg.Shorten(nazwa));
        Assert.True(StripSvg.Shorten(nazwa).Length <= StripSvg.MaxLabel);
    }
}
