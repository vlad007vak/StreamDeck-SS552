using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>Ikony stanu: konteksty, odczyt po zmianie, obraz przy nowym stanie; w pluginie setImage PNG (D39, D42).</summary>
[Trait("K", "K6.6")]
public sealed class K6_06_IkonyStanu : IDisposable
{
    private const string P = PluginActions.Prefix;

    private readonly Dictionary<string, string> stan = new() { ["mic"] = "mic-on", ["output"] = "output-glosniki" };
    private readonly string dir = Path.Combine(Path.GetTempPath(), "ss552-ikony-" + Guid.NewGuid().ToString("N"));
    private int odczyty;

    public void Dispose()
    {
        try { Directory.Delete(dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    private StateIcons Ikony() => new(a =>
    {
        odczyty++;
        return stan[a];
    }, new FileLog(Path.Combine(dir, "log.txt")));

    private static string Obrazy(IReadOnlyList<StripImage> lista) =>
        string.Join(" | ", lista.Select(i => i.Context + ":" + StateIcons.States.Single(s => StateIcons.Image(s) == i.Image)));

    [Theory]
    [InlineData("local.ss552.mic", true)]
    [InlineData("local.ss552.output", true)]
    [InlineData("local.ss552.app-claude", false)]
    [InlineData("local.ss552.knob-master", false)]
    [InlineData("local.ss552.power", false)]
    [InlineData(null, false)]
    public void Handles_TylkoMicIOutput(string? akcja, bool tak)
    {
        Assert.Equal(tak, StateIcons.Handles(akcja));
    }

    [Fact]
    public void Appear_OdRazuObrazStanu_TenSamStanNic()
    {
        var ikony = Ikony();

        ikony.Appear(P + "mic", "c1");
        Assert.Equal("c1:mic-on", Obrazy(ikony.Tick()));

        Assert.Empty(ikony.Tick());
        ikony.Changed();
        Assert.Empty(ikony.Tick());
    }

    [Fact]
    public void Zmiana_ObrazTylkoKontekstomTejAkcji()
    {
        var ikony = Ikony();
        ikony.Appear(P + "mic", "c1");
        ikony.Appear(P + "output", "c2");
        ikony.Appear(P + "mic", "c3");
        ikony.Tick();

        stan["mic"] = "mic-off";
        ikony.Changed();

        Assert.Equal("c1:mic-off | c3:mic-off", Obrazy(ikony.Tick().OrderBy(i => i.Context).ToList()));
    }

    [Fact]
    public void Disappear_KoniecObrazow_PonownyAppear_ObrazPonownie()
    {
        var ikony = Ikony();
        ikony.Appear(P + "mic", "c1");
        ikony.Tick();

        ikony.Disappear("c1");
        stan["mic"] = "mic-off";
        ikony.Changed();
        Assert.Empty(ikony.Tick());

        stan["mic"] = "mic-on";
        ikony.Appear(P + "mic", "c1"); // host pokazal obraz z profilu - wyslac od nowa
        Assert.Equal("c1:mic-on", Obrazy(ikony.Tick()));
    }

    [Fact]
    public void InneAkcje_Pomijane_ZeroOdczytow()
    {
        var ikony = Ikony();

        ikony.Appear(P + "app-claude", "c9");
        ikony.Appear(P + "knob-master", "c10");
        ikony.Changed();

        Assert.Empty(ikony.Tick());
        Assert.Equal(0, odczyty);
    }

    [Fact]
    public void Odczyt_TylkoPoZmianie_RazNaAkcje()
    {
        var ikony = Ikony();
        ikony.Appear(P + "mic", "c1");
        ikony.Appear(P + "mic", "c2");
        ikony.Tick();
        var po = odczyty;

        ikony.Tick();
        ikony.Tick();
        Assert.Equal(po, odczyty);

        ikony.Changed();
        ikony.Tick();
        Assert.Equal(po + 1, odczyty);
    }

    [Fact]
    public async Task Host_WillAppear_SetImagePngZZasobu()
    {
        await using var run = await StanRun.StartAsync();

        await run.SendAsync(Appear("mic", "ctx-mic"));
        var m = run.NextImage("ctx-mic");

        Assert.Equal(PngUri("mic-on"), (string?)m["payload"]!["image"]);
        Assert.Equal(0, (int)m["payload"]!["target"]!);
    }

    [Fact]
    public async Task Host_Powiadomienie_NowyObraz_TenSamStanNic()
    {
        await using var run = await StanRun.StartAsync();
        await run.SendAsync(Appear("output", "ctx-out"));
        run.NextImage("ctx-out");

        run.Audio.Notify();
        run.None("setImage", "ctx-out", TimeSpan.FromMilliseconds(400));

        run.State["output"] = "output-sluchawki";
        run.Audio.Notify();
        Assert.Equal(PngUri("output-sluchawki"), (string?)run.NextImage("ctx-out")["payload"]!["image"]);
    }

    [Fact]
    public async Task Host_KomendaMic_ObrazBezPowiadomienia()
    {
        await using var run = await StanRun.StartAsync();
        run.Handler = a =>
        {
            if (a[0] == "mic") run.State["mic"] = "mic-off";
            return App.Ok;
        };
        await run.SendAsync(Appear("mic", "ctx-mic"));
        run.NextImage("ctx-mic");

        await run.SendAsync(Probki.Key("mic", "ctx-mic"));

        // Notify nie wolane - obraz z odczytu po komendzie
        Assert.Equal(PngUri("mic-off"), (string?)run.NextImage("ctx-mic")["payload"]!["image"]);
    }

    [Fact]
    public async Task Host_WillDisappear_KoniecObrazow()
    {
        await using var run = await StanRun.StartAsync();
        await run.SendAsync(Appear("mic", "ctx-mic"));
        run.NextImage("ctx-mic");

        await run.SendAsync(Disappear("mic", "ctx-mic"));
        await Task.Delay(100);
        run.State["mic"] = "mic-off";
        run.Audio.Notify();

        run.None("setImage", "ctx-mic", TimeSpan.FromMilliseconds(400));
    }

    [Fact]
    public async Task Host_InnePrzyciski_BezSetImage()
    {
        await using var run = await StanRun.StartAsync();

        await run.SendAsync(Appear("app-claude", "ctx-a"));
        await run.SendAsync(Probki.Key("app-claude", "ctx-a"));
        await run.SendAsync(Appear("power", "ctx-p"));

        run.None("setImage", null, TimeSpan.FromMilliseconds(400));
    }
}
