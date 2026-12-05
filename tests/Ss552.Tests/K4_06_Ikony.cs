using System.Text.RegularExpressions;

namespace Ss552.Tests;

[Trait("K", "K4.6")]
public sealed class K4_06_Ikony : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Theory]
    [InlineData("glowna")]
    [InlineData("gry")]
    [InlineData("system")]
    [InlineData("nauka")]
    [InlineData("kod")]
    public void KazdaAkcja_PngWImagesSwojejStrony(string strona)
    {
        Assert.Equal(App.Ok, f.Run());

        foreach (var (klucz, a) in f.Actions(strona))
        {
            var obraz = a.GetProperty("States")[0].GetProperty("Image").GetString()!;
            Assert.Matches(new Regex(@"^[a-z0-9-]+\.png$"), obraz); // sama nazwa: lacinska, bez spacji i "Images/"
            var plik = Path.Combine(f.PageDir(strona), "Images", obraz);
            Assert.True(File.Exists(plik), $"{strona} {klucz}: brak {plik}");
            Assert.Equal(klucz.EndsWith(",0", StringComparison.Ordinal) ? (176, 112) : (126, 126), SdFixture.PngSize(plik));
        }
    }

    [Theory]
    [InlineData("glowna")]
    [InlineData("gry")]
    [InlineData("system")]
    [InlineData("nauka")]
    [InlineData("kod")]
    public void Przyciski_KazdyMaWlasnaIkone(string strona)
    {
        Assert.Equal(App.Ok, f.Run());

        var obrazy = f.Actions(strona).Values.Select(a => a.GetProperty("States")[0].GetProperty("Image").GetString()).ToList();
        Assert.Equal(obrazy.Count, obrazy.Distinct().Count());
    }

    [Fact]
    public void FolderPluginu_BezZmian()
    {
        var przed = SdFixture.Snapshot(Path.Combine(f.Sd, "plugins"));

        Assert.Equal(App.Ok, f.Run());

        SdFixture.AssertSame(przed, SdFixture.Snapshot(Path.Combine(f.Sd, "plugins")));
    }
}
