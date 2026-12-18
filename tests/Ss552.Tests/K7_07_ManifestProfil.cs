using System.Text.Json;

namespace Ss552.Tests;

/// <summary>cooler w katalogu (akcja + .lnk), manifest ze wzoru, profil: Gry 4 = cooler z cooler.png (D52, D56).</summary>
[Trait("K", "K7.7")]
public sealed class K7_07_ManifestProfil : IDisposable
{
    private const string Cooler = PluginActions.Prefix + "cooler";

    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Fact]
    public void Katalog_Cooler_SkrotLnk()
    {
        var wpis = Assert.Single(ShortcutCatalog.Entries, e => e.Name == "cooler");
        Assert.Equal("cooler", wpis.Arguments);

        var lnk = Assert.Single(ShortcutCatalog.Build(TestEnv.ExePath, f.Env.Dir), s => Path.GetFileName(s.Path) == "cooler.lnk");
        Assert.Equal(TestEnv.ExePath, lnk.Target);
        Assert.Equal("cooler", lnk.Arguments);
    }

    [Fact]
    public void KeyDown_KomendaCooler()
    {
        Assert.Equal(["cooler"], PluginActions.Command(Gest.Down("cooler")));
    }

    [Fact]
    public void Manifest_AkcjaCoolerKeypad_LiczbaZeWzoru()
    {
        var folder = Path.Combine(f.Env.Dir, "plugin");
        PluginManifest.Write(folder);
        var akcje = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, PluginManifest.FileName))).RootElement
            .GetProperty("Actions").EnumerateArray().ToList();

        Assert.Equal(ShortcutCatalog.Entries.Count + 6, akcje.Count); // + bateria (czesc 8)
        var cooler = Assert.Single(akcje, a => a.GetProperty("UUID").GetString() == Cooler);
        Assert.Equal(["Keypad"], cooler.GetProperty("Controllers").EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public void Gry4_CoolerZIkonaCoolerPng()
    {
        Assert.Equal(App.Ok, f.Run());
        var a = f.Actions("gry")["3,2"];

        Assert.Equal(Cooler, a.GetProperty("UUID").GetString());
        Assert.Equal("cooler.png", a.GetProperty("States")[0].GetProperty("Image").GetString());
        Assert.Equal((126, 126), SdFixture.PngSize(Path.Combine(f.PageDir("gry"), "Images", "cooler.png")));
    }
}
