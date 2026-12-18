using System.Text.Json;

namespace Ss552.Tests;

/// <summary>Akcja power w manifescie; profil: Glowna 5-7 i System 4 (D44, D45).</summary>
[Trait("K", "K6.8")]
public sealed class K6_08_ManifestProfil : IDisposable
{
    private const string Power = PluginActions.Prefix + "power";

    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    private List<JsonElement> Akcje()
    {
        var folder = Path.Combine(f.Env.Dir, "plugin");
        PluginManifest.Write(folder);
        return [.. JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, PluginManifest.FileName))).RootElement.GetProperty("Actions").EnumerateArray()];
    }

    [Fact]
    public void Manifest_KatalogPokretlaIPower()
    {
        var akcje = Akcje();
        var uuid = akcje.Select(a => a.GetProperty("UUID").GetString()).ToList();

        Assert.Equal(ShortcutCatalog.Entries.Count + 6, uuid.Count); // + bateria (czesc 8)
        Assert.Equal(uuid.Count, uuid.Distinct().Count());
        var power = Assert.Single(akcje, a => a.GetProperty("UUID").GetString() == Power);
        Assert.Equal(["Keypad"], power.GetProperty("Controllers").EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public void Power_NieJestWpisemKatalogu_BezSkrotu()
    {
        Assert.DoesNotContain(ShortcutCatalog.Entries, e => e.Name == "power");
        Assert.DoesNotContain(ShortcutCatalog.Build(TestEnv.ExePath, f.Env.Dir), s => Path.GetFileName(s.Path) == "power.lnk");
    }

    [Fact]
    public void Glowna_5Telegram_6PlayPause_7Nastepny()
    {
        Assert.Equal(App.Ok, f.Run());
        var a = f.Actions("glowna");

        Assert.Equal(PluginActions.Prefix + "app-telegram", a["4,2"].GetProperty("UUID").GetString());
        Assert.Equal(ProfileLayoutExpect.Media, a["0,1"].GetProperty("UUID").GetString());
        Assert.Equal(1, a["0,1"].GetProperty("Settings").GetProperty("actionIdx").GetInt32());
        Assert.Equal(ProfileLayoutExpect.Media, a["1,1"].GetProperty("UUID").GetString());
        Assert.Equal(2, a["1,1"].GetProperty("Settings").GetProperty("actionIdx").GetInt32());
    }

    [Fact]
    public void System4_PowerZIkonaPower()
    {
        Assert.Equal(App.Ok, f.Run());
        var a = f.Actions("system")["3,2"];

        Assert.Equal(Power, a.GetProperty("UUID").GetString());
        Assert.Equal("power.png", a.GetProperty("States")[0].GetProperty("Image").GetString());
        Assert.Equal((126, 126), SdFixture.PngSize(Path.Combine(f.PageDir("system"), "Images", "power.png")));
    }
}
