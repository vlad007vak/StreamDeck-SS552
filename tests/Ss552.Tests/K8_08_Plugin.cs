using System.Text.Json;
using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Bateria w pluginie: setImage SVG, keyDown bez run, odpornosc na bledy; manifest i profil System 8 (D58, D69).</summary>
[Trait("K", "K8.8")]
public sealed class K8_08_Plugin
{
    private static readonly TimeSpan Cisza = TimeSpan.FromMilliseconds(400);

    private static async Task<StanRun> Start(Func<BatteryDevice, BatteryReading> read) =>
        await StanRun.StartAsync(r => r.BatteryRead = read);

    private static string Obraz(StanRun run, string ctx) => (string)run.NextImage(ctx)["payload"]!["image"]!;

    [Fact]
    public async Task WillAppear_SetImageArctis()
    {
        await using var run = await Start(_ => new BatteryReading(61));

        await run.SendAsync(Gest.Appear("bateria", "b1"));

        Assert.Equal(Svg(BatteryDevice.Arctis, new(61)), Obraz(run, "b1"));
    }

    [Fact]
    public async Task KeyDown_ObrazMyszy_BezRun_KeyUpNic()
    {
        await using var run = await Start(d => new BatteryReading(d == BatteryDevice.Arctis ? 61 : 64));
        await run.SendAsync(Gest.Appear("bateria", "b1"));
        Obraz(run, "b1");

        await run.SendAsync(Probki.Key("bateria", "b1"));
        Assert.Equal(Svg(BatteryDevice.Razer, new(64)), Obraz(run, "b1"));

        await run.SendAsync(Probki.Key("bateria", "b1", Probki.KeyUp));
        run.None("setImage", "b1", Cisza);
        Assert.Empty(run.Commands);
        Assert.DoesNotContain("nieznana akcja", run.LogText);
    }

    [Fact]
    public async Task WyjatekOdczytu_InnePrzyciskiDzialaja()
    {
        await using var run = await Start(_ => throw new InvalidOperationException("awaria HID"));

        await run.SendAsync(Gest.Appear("bateria", "b1"));
        await run.SendAsync(Probki.Key("bateria", "b1"));
        await run.SendAsync(Probki.Key("app-claude", "c1"));

        run.WaitForCalls(1);
        Assert.Equal(["app", "claude"], run.Commands[0]);
    }

    [Fact]
    public void Manifest_BateriaKeypad()
    {
        using var env = new TestEnv();
        var folder = Path.Combine(env.Dir, "plugin");
        PluginManifest.Write(folder);
        var akcje = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, PluginManifest.FileName))).RootElement.GetProperty("Actions").EnumerateArray();

        var bateria = Assert.Single(akcje, a => a.GetProperty("UUID").GetString() == Akcja);
        Assert.Equal(["Keypad"], bateria.GetProperty("Controllers").EnumerateArray().Select(c => c.GetString()));
    }

    [Fact]
    public void BezWpisuKatalogu_BezSkrotu()
    {
        Assert.DoesNotContain(ShortcutCatalog.Entries, e => e.Name == "bateria");
        Assert.DoesNotContain(ShortcutCatalog.Build(TestEnv.ExePath, Path.GetTempPath()), s => Path.GetFileName(s.Path) == "bateria.lnk");
    }

    [Fact]
    public void Profil_System8_BateriaZIkona()
    {
        using var f = new SdFixture();
        Assert.Equal(App.Ok, f.Run());

        var a = f.Actions("system")["2,1"];

        Assert.Equal(Akcja, a.GetProperty("UUID").GetString());
        Assert.Equal("bateria.png", a.GetProperty("States")[0].GetProperty("Image").GetString());
        Assert.Equal((126, 126), SdFixture.PngSize(Path.Combine(f.PageDir("system"), "Images", "bateria.png")));
    }
}
