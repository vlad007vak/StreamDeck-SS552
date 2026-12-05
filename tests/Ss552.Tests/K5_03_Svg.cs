using System.Text;
using System.Xml.Linq;

namespace Ss552.Tests;

[Trait("K", "K5.3")]
public class K5_03_Svg
{
    public static TheoryData<string, string> Segmenty() => new()
    {
        { "zegar", StripSvg.Clock(Pasek.Start) },
        { "pogoda", StripSvg.Weather(new WeatherNow(3.3, 51, false)) },
        { "pogoda-brak", StripSvg.Weather(null) },
        { "cpu", StripSvg.Cpu(12) },
        { "cpu-brak", StripSvg.Cpu(null) },
        { "gpu", StripSvg.Gpu(new GpuReading(30, 54)) },
        { "gpu-brak", StripSvg.Gpu(null) },
        { "osd", StripSvg.Osd("master", new KnobLevel("Общая", 45, false)) },
        { "osd-wyciszony", StripSvg.Osd("spotify", new KnobLevel("Spotify", 30, true)) },
        { "osd-brak", StripSvg.Osd("discord", new KnobLevel("Discord", null, false)) },
        { "osd-program", StripSvg.Osd("foreground", new KnobLevel("FortniteClient-Win64-Shipping", 60, false)) },
    };

    [Theory]
    [MemberData(nameof(Segmenty))]
    public void PoprawnyXml_Rozmiar176x112_BezFiltrow(string nazwa, string svg)
    {
        var root = XDocument.Parse(svg).Root!;

        Assert.Equal("svg", root.Name.LocalName);
        Assert.Equal("176", (string?)root.Attribute("width"));
        Assert.Equal("112", (string?)root.Attribute("height"));
        Assert.Equal("0 0 176 112", (string?)root.Attribute("viewBox"));
        Assert.DoesNotContain(root.DescendantsAndSelf(), e => e.Name.LocalName == "filter");
        Assert.DoesNotContain("filter", svg, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(nazwa);
    }

    [Fact]
    public void ZnakiSpecjalne_ZakodowaneWTekscie()
    {
        var nazwa = "A&B<C>\"D";

        var svg = StripSvg.Osd("foreground", new KnobLevel(nazwa, 10, false));

        Assert.Contains(nazwa, Pasek.Texts(svg)); // XDocument.Parse nie rzuca = poprawnie zakodowane
    }

    [Fact]
    public void DataUri_Base64Utf8_DekodujeSieDoTegoSamego()
    {
        var svg = StripSvg.Osd("master", new KnobLevel("Общая", 45, false));

        var uri = StripSvg.DataUri(svg);

        Assert.StartsWith("data:image/svg+xml;base64,", uri);
        Assert.Equal(svg, Encoding.UTF8.GetString(Convert.FromBase64String(uri["data:image/svg+xml;base64,".Length..])));
        Assert.Contains("Общая", Pasek.Texts(uri));
    }
}
