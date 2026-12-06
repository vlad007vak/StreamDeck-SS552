namespace Ss552.Tests;

/// <summary>7 PNG stanow w assets/ikony, osadzone w Core; profil dalej ze statycznymi mic.png / output.png (D39).</summary>
[Trait("K", "K6.10")]
public sealed class K6_10_Zasoby : IDisposable
{
    private static readonly string[] Stany =
        ["mic-on", "mic-off", "mic-brak", "output-sluchawki", "output-glosniki", "output-bez-arctis", "output-inne"];

    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Fact]
    public void ListaStanow_SiedemNazwNaPoczatku()
    {
        // czesc 7 dopisuje 3 stany cooler na koncu (SPEC 7.8, K7.8)
        Assert.Equal(Stany, StateIcons.States.Take(7));
    }

    [Fact]
    public void KazdyStan_Png126WAssets_OsadzonyBajtWBajt_W_Ikony_Csv()
    {
        var csv = File.ReadAllLines(Path.Combine(Pasek.RepoRoot(), "tools", "ikony", "ikony.csv")).Select(l => l.Split(';')[0]).ToHashSet();
        foreach (var s in Stany)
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
        foreach (var s in Stany) Assert.Equal(Gest.PngUri(s), StateIcons.Image(s));
    }

    [Fact]
    public void Profil_StatyczneIkonyMicIOutput()
    {
        Assert.Equal(App.Ok, f.Run());
        var a = f.Actions("glowna");

        Assert.Equal("mic.png", a["0,2"].GetProperty("States")[0].GetProperty("Image").GetString());
        Assert.Equal("output.png", a["2,2"].GetProperty("States")[0].GetProperty("Image").GetString());
    }
}
