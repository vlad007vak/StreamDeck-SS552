using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>Ikona Gry 4: stan z pliku (swiezy) albo z zadania "Cooler stan"; po komendzie cooler bez drugiego uruchomienia (D53, D54).</summary>
[Trait("K", "K7.6")]
public sealed class K7_06_IkonaCooler : IDisposable
{
    private const string P = PluginActions.Prefix;

    private readonly TestEnv env = new();
    private readonly Dictionary<string, string> stan = new() { ["mic"] = "mic-on", ["cooler"] = "cooler-off" };
    private readonly List<string> odczyty = [];

    public void Dispose() => env.Dispose();

    private string Plik => env.Paths.CoolerStateFile;

    private string Stan() => new App(env.P, env.Paths, TestEnv.ExePath, env.A).ButtonState("cooler");

    private StateIcons Ikony() => new(a =>
    {
        odczyty.Add(a);
        return stan[a];
    }, new FileLog(Path.Combine(env.Dir, "ikony.txt")));

    // --- StateIcons ---

    [Fact]
    public void Handles_Cooler()
    {
        Assert.True(StateIcons.Handles(P + "cooler"));
    }

    [Fact]
    public void Appear_ObrazStanuCooler_ZmianaAudio_BezOdczytuCooler()
    {
        var ikony = Ikony();
        ikony.Appear(P + "cooler", "c1");
        ikony.Appear(P + "mic", "c2");

        Assert.Equal(PngUri("cooler-off"), Assert.Single(ikony.Tick(), i => i.Context == "c1").Image);
        Assert.Equal(1, odczyty.Count(a => a == "cooler"));

        ikony.Changed(); // powiadomienie Core Audio
        ikony.Tick();

        Assert.Equal(1, odczyty.Count(a => a == "cooler"));
        Assert.Equal(2, odczyty.Count(a => a == "mic"));
    }

    [Fact]
    public void ChangedCooler_OdczytTylkoCooler_NowyObraz()
    {
        var ikony = Ikony();
        ikony.Appear(P + "cooler", "c1");
        ikony.Appear(P + "mic", "c2");
        ikony.Tick();

        stan["cooler"] = "cooler-on";
        ikony.Changed("cooler");

        var obraz = Assert.Single(ikony.Tick());
        Assert.Equal(("c1", PngUri("cooler-on")), (obraz.Context, obraz.Image));
        Assert.Equal(1, odczyty.Count(a => a == "mic"));
    }

    // --- App.ButtonState("cooler") ---

    [Theory]
    [InlineData("on", "cooler-on")]
    [InlineData("off", "cooler-off")]
    [InlineData("blad", "cooler-brak")]
    public void SwiezyPlik_StanZPliku_BezSchtasks(string wPliku, string ikona)
    {
        Chlodzenie.Swiezy(Plik, wPliku, wPliku == "blad" ? "odmowa" : null);

        Assert.Equal(ikona, Stan());

        Assert.Empty(env.P.Hidden);
    }

    [Theory]
    [InlineData("stary")]
    [InlineData("brak")]
    [InlineData("uszkodzony")]
    public void StaryBrakLubUszkodzonyPlik_CoolerStanRaz(string plik)
    {
        if (plik == "stary") Chlodzenie.Stary(Plik, "on");
        if (plik == "uszkodzony")
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Plik)!);
            File.WriteAllText(Plik, "{\"stan\":\"on\",");
        }
        env.P.RunHiddenHandler = (_, a) =>
        {
            if (a == Chlodzenie.Stan) Chlodzenie.Swiezy(Plik, "off");
            return new ProcessResult(0, "");
        };

        Assert.Equal("cooler-off", Stan());

        var h = Assert.Single(env.P.Hidden);
        Assert.Equal(("schtasks.exe", Chlodzenie.Stan), (h.File, h.Arguments));
    }

    [Fact]
    public void BrakZadania_CoolerBrak_BezCzekania()
    {
        env.P.RunHiddenHandler = (_, _) => new ProcessResult(1, "");

        Assert.Equal("cooler-brak", Stan());

        Assert.Empty(env.P.Waits);
    }

    [Fact]
    public void PomocnikNieOdpowiada_CoolerBrak_PoNajwyzej5s()
    {
        env.P.RunHiddenHandler = (_, _) => new ProcessResult(0, "");

        Assert.Equal("cooler-brak", Stan());

        Assert.InRange(Chlodzenie.Suma(env.P.Waits), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void PomocnikZapisujeBlad_CoolerBrak()
    {
        env.P.RunHiddenHandler = (_, _) =>
        {
            Chlodzenie.Swiezy(Plik, "blad", "Get_Data(0x98) nieudany");
            return new ProcessResult(0, "");
        };

        Assert.Equal("cooler-brak", Stan());
    }

    // --- Stream Station (App w trybie pluginu) ---

    [Fact]
    public async Task Host_WillAppear_SwiezyPlik_ObrazBezSchtasks()
    {
        await using var run = await CoolerRun.StartAsync(r => Chlodzenie.Swiezy(r.StateFile, "on"));

        await run.SendAsync(Appear("cooler", "ctx-c"));

        Assert.Equal(PngUri("cooler-on"), run.NextImage("ctx-c"));
        Assert.Empty(run.Tasks);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Host_WillAppear_StaryLubBrakPliku_CoolerStanRaz(bool staryPlik)
    {
        await using var run = await CoolerRun.StartAsync(r =>
        {
            if (staryPlik) Chlodzenie.Stary(r.StateFile, "on");
            r.Helper = a =>
            {
                if (a == Chlodzenie.Stan) Chlodzenie.Swiezy(r.StateFile, "off");
                return 0;
            };
        });

        await run.SendAsync(Appear("cooler", "ctx-c"));

        Assert.Equal(PngUri("cooler-off"), run.NextImage("ctx-c"));
        Assert.Equal(["schtasks.exe " + Chlodzenie.Stan], run.Tasks);
    }

    [Fact]
    public async Task Host_WillAppear_BrakZadania_CoolerBrak()
    {
        await using var run = await CoolerRun.StartAsync(r => r.Helper = _ => 1);

        await run.SendAsync(Appear("cooler", "ctx-c"));

        Assert.Equal(PngUri("cooler-brak"), run.NextImage("ctx-c"));
    }

    [Fact]
    public async Task Host_KeyDown_Toggle_NowyObraz_BezDrugiegoCoolerStan()
    {
        await using var run = await CoolerRun.StartAsync(r =>
        {
            Chlodzenie.Swiezy(r.StateFile, "off");
            r.Helper = a =>
            {
                if (a == Chlodzenie.Toggle) Chlodzenie.Swiezy(r.StateFile, "on");
                return 0;
            };
        });
        await run.SendAsync(Appear("cooler", "ctx-c"));
        Assert.Equal(PngUri("cooler-off"), run.NextImage("ctx-c"));

        await run.SendAsync(Probki.Key("cooler", "ctx-c"));

        Assert.Equal(PngUri("cooler-on"), run.NextImage("ctx-c"));
        Assert.Equal(["schtasks.exe " + Chlodzenie.Toggle], run.Tasks);
    }

    [Fact]
    public async Task Host_KeyDown_TenSamStan_BezObrazu()
    {
        // ikona pokazuje on, a ktos wylaczyl Cooler Boost w MSI Center; toggle wlacza -> znowu on
        await using var run = await CoolerRun.StartAsync(r =>
        {
            Chlodzenie.Swiezy(r.StateFile, "on");
            r.Helper = a =>
            {
                if (a == Chlodzenie.Toggle) Chlodzenie.Swiezy(r.StateFile, "on");
                return 0;
            };
        });
        await run.SendAsync(Appear("cooler", "ctx-c"));
        run.NextImage("ctx-c");

        await run.SendAsync(Probki.Key("cooler", "ctx-c"));

        StanRun.WaitUntil(() => !run.Tasks.IsEmpty, "brak uruchomienia toggle");
        run.None("setImage", "ctx-c", TimeSpan.FromMilliseconds(400));
    }

    [Fact]
    public async Task Host_KeyDown_BrakPomocnika_ShowAlert_IkonaBrak()
    {
        await using var run = await CoolerRun.StartAsync(r => r.Helper = _ => 1);
        await run.SendAsync(Appear("cooler", "ctx-c"));
        Assert.Equal(PngUri("cooler-brak"), run.NextImage("ctx-c"));

        await run.SendAsync(Probki.Key("cooler", "ctx-c"));

        run.Next("showAlert", "ctx-c");
        Assert.Contains("schtasks.exe " + Chlodzenie.Toggle, run.Tasks);
    }

    [Fact]
    public async Task Host_PowiadomienieAudio_BezCoolerStan()
    {
        await using var run = await CoolerRun.StartAsync(r => r.Helper = a =>
        {
            if (a == Chlodzenie.Stan) Chlodzenie.Swiezy(r.StateFile, "off");
            return 0;
        });
        await run.SendAsync(Appear("cooler", "ctx-c"));
        run.NextImage("ctx-c");
        Chlodzenie.Stary(run.StateFile, "off"); // plik juz stary: odczyt ikony uruchomilby pomocnika

        run.Env.A.Notify();
        run.Env.A.Notify();

        run.None("setImage", "ctx-c", TimeSpan.FromMilliseconds(400));
        Assert.Single(run.Tasks);
    }

    [Fact]
    public async Task Host_InnePrzyciskiIPokretla_BezObrazowIZadan()
    {
        await using var run = await CoolerRun.StartAsync(r => Chlodzenie.Swiezy(r.StateFile, "on"));

        await run.SendAsync(Appear("app-claude", "ctx-a"));
        await run.SendAsync(Appear("knob-master", "ctx-k"));
        await run.SendAsync(Appear("power", "ctx-p"));

        run.None("setImage", null, TimeSpan.FromMilliseconds(400));
        Assert.Empty(run.Tasks);
    }
}
