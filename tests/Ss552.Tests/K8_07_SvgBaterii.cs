using System.Xml.Linq;
using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Ikona System 8: SVG Tiny 126x126 wariantu 1, kolory progu, blyskawica, znak urzadzenia (D66).</summary>
[Trait("K", "K8.7")]
public class K8_07_SvgBaterii
{
    // Elementy, ktore Qt5Svg (SVG Tiny) rysuje na pasku od czesci 5
    private static readonly HashSet<string> Tiny = ["svg", "defs", "radialGradient", "stop", "rect", "circle", "g", "path", "text", "polygon", "line"];

    private const string Glif = "fluent/headphones_24_filled";

    public static TheoryData<string, BatteryDevice, BatteryReading> Stany() => new()
    {
        { "arctis 61", BatteryDevice.Arctis, new(61) },
        { "arctis ladowanie", BatteryDevice.Arctis, new(61, Charging: true) },
        { "arctis 5", BatteryDevice.Arctis, new(5) },
        { "arctis —", BatteryDevice.Arctis, BatteryReading.None },
        { "arctis нет HC", BatteryDevice.Arctis, new(null, NoProgram: true) },
        { "razer 99", BatteryDevice.Razer, new(99) },
        { "razer ladowanie", BatteryDevice.Razer, new(64, Charging: true) },
        { "razer —", BatteryDevice.Razer, BatteryReading.None },
    };

    private static List<XElement> Elementy(string svg) => [.. XDocument.Parse(svg).Root!.DescendantsAndSelf()];

    private static List<string> Wypelnienia(string svg) =>
        [.. Elementy(svg).Select(e => (string?)e.Attribute("fill") ?? (string?)e.Attribute("stop-color")).OfType<string>()];

    private static bool Blyskawica(string svg) => Elementy(svg).Any(e => e.Name.LocalName == "polygon");

    [Theory]
    [MemberData(nameof(Stany))]
    public void Rozmiar126_TylkoTiny(string opis, BatteryDevice d, BatteryReading r)
    {
        var svg = BatterySvg.Render(d, r);
        var root = XDocument.Parse(svg).Root!;

        Assert.Equal("126", (string?)root.Attribute("width"));
        Assert.Equal("126", (string?)root.Attribute("height"));
        Assert.Equal("0 0 126 126", (string?)root.Attribute("viewBox"));
        Assert.All(Elementy(svg), e => Assert.True(Tiny.Contains(e.Name.LocalName), opis + ": " + e.Name.LocalName));
        Assert.Single(Elementy(svg), e => e.Name.LocalName == "svg");
        Assert.DoesNotContain("filter", svg, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Procent21_Niebieski_20_Czerwony()
    {
        var niebieski = BatterySvg.Render(BatteryDevice.Arctis, new(21));
        var czerwony = BatterySvg.Render(BatteryDevice.Arctis, new(20));

        // bez spacji - jak w podgladzie wariantu 1 (tools/ikony/podglad-bateria.png) i na pasku
        Assert.Equal(["21%"], Pasek.Texts(niebieski));
        Assert.Equal(["20%"], Pasek.Texts(czerwony));
        Assert.Contains("#3B82F6", Wypelnienia(niebieski));
        Assert.DoesNotContain("#EF4444", Wypelnienia(niebieski));
        Assert.Contains("#EF4444", Wypelnienia(czerwony));
        Assert.DoesNotContain("#3B82F6", Wypelnienia(czerwony));
    }

    [Theory]
    [InlineData(BatteryDevice.Arctis)]
    [InlineData(BatteryDevice.Razer)]
    public void Blyskawica_TylkoPrzyLadowaniu(BatteryDevice d)
    {
        Assert.True(Blyskawica(BatterySvg.Render(d, new(64, Charging: true))));
        Assert.False(Blyskawica(BatterySvg.Render(d, new(64))));
        Assert.Equal(["64%"], Pasek.Texts(BatterySvg.Render(d, new(64, Charging: true))));
    }

    [Theory]
    [InlineData("—", false)]
    [InlineData("нет HC", true)]
    public void Niedostepne_Szare_BezProcentu(string tekst, bool brakProgramu)
    {
        var svg = BatterySvg.Render(BatteryDevice.Arctis, new(null, NoProgram: brakProgramu));

        Assert.Equal([tekst], Pasek.Texts(svg));
        Assert.DoesNotContain("%", svg, StringComparison.Ordinal);
        Assert.Contains("#6B7280", Wypelnienia(svg));
        Assert.DoesNotContain("#3B82F6", Wypelnienia(svg));
        Assert.DoesNotContain("#EF4444", Wypelnienia(svg));
        Assert.False(Blyskawica(svg));
    }

    [Fact]
    public void Arctis_GlifSluchawek_Mysz_InnyZnak()
    {
        var arctis = BatterySvg.Render(BatteryDevice.Arctis, new(61));
        var mysz = BatterySvg.Render(BatteryDevice.Razer, new(61));

        Assert.True(Pasek.HasGlyph(arctis, Glif));
        Assert.False(Pasek.HasGlyph(mysz, Glif));
        Assert.NotEqual(arctis, mysz);
    }

    [Fact]
    public void DataUri_Svg()
    {
        Assert.StartsWith(SvgPrefix, Svg(BatteryDevice.Arctis, new(61)));
    }

    [Fact]
    public void Deterministyczny()
    {
        Assert.Equal(BatterySvg.Render(BatteryDevice.Razer, new(64)), BatterySvg.Render(BatteryDevice.Razer, new(64)));
    }
}
