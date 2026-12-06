namespace Ss552.Tests;

/// <summary>3 PNG stanu cooler w assets/ikony, osadzone w Core; lista stanow = 7 z czesci 6 + 3 cooler (D53, D56).</summary>
[Trait("K", "K7.8")]
public sealed class K7_08_Zasoby
{
    private static readonly string[] Cooler = ["cooler-on", "cooler-off", "cooler-brak"];

    [Fact]
    public void ListaStanow_SiedemCzesci6IPotemTrzyCooler()
    {
        Assert.Equal(
            ["mic-on", "mic-off", "mic-brak", "output-sluchawki", "output-glosniki", "output-bez-arctis", "output-inne", .. Cooler],
            StateIcons.States);
    }

    [Fact]
    public void KazdyStanCooler_Png126WAssets_OsadzonyBajtWBajt_W_Ikony_Csv()
    {
        var csv = File.ReadAllLines(Path.Combine(Pasek.RepoRoot(), "tools", "ikony", "ikony.csv")).Select(l => l.Split(';')[0]).ToHashSet();
        foreach (var s in Cooler)
        {
            var plik = Path.Combine(Pasek.RepoRoot(), "assets", "ikony", s + ".png");
            Assert.Equal((126, 126), SdFixture.PngSize(plik));
            using var zasob = typeof(App).Assembly.GetManifestResourceStream("Ss552.Core.ikony." + s + ".png");
            Assert.NotNull(zasob);
            using var ms = new MemoryStream();
            zasob.CopyTo(ms);
            Assert.Equal(File.ReadAllBytes(plik), ms.ToArray());
            Assert.Contains(s, csv);
        }
    }

    [Fact]
    public void Image_DataUriPngZPliku()
    {
        foreach (var s in Cooler) Assert.Equal(Gest.PngUri(s), StateIcons.Image(s));
    }
}
