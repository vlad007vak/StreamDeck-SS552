namespace Ss552.Tests;

[Trait("K", "K3.3")]
public class K3_03_Zdarzenia
{
    public static TheoryData<string, string> WszystkieProbki => new()
    {
        { Probki.KeyDown, "keyDown" }, { Probki.KeyUp, "keyUp" },
        { Probki.RotatePlus, "dialRotate" }, { Probki.RotateMinus, "dialRotate" },
        { Probki.DialDown, "dialDown" }, { Probki.DialUp, "dialUp" },
        { Probki.WillAppear, "willAppear" }, { Probki.WillDisappear, "willDisappear" },
        { Probki.TitleParameters, "titleParametersDidChange" }, { Probki.DeviceDidConnect, "deviceDidConnect" },
    };

    [Theory]
    [MemberData(nameof(WszystkieProbki))]
    public void KazdaProbka_NazwaZdarzenia(string json, string zdarzenie)
    {
        Assert.Equal(zdarzenie, PluginEvent.Parse(json)?.Event);
    }

    [Fact]
    public void KeyDown_AkcjaIKontekst()
    {
        Assert.Equal(new PluginEvent("keyDown", "local.ss552.sonda.key", Probki.KeyContext, 0), PluginEvent.Parse(Probki.KeyDown));
    }

    [Fact]
    public void DialRotate_Ticks()
    {
        Assert.Equal(new PluginEvent("dialRotate", "local.ss552.sonda.knob", Probki.KnobContext, 1), PluginEvent.Parse(Probki.RotatePlus));
        Assert.Equal(-1, PluginEvent.Parse(Probki.RotateMinus)!.Ticks);
    }

    [Fact]
    public void ZdarzenieBezAkcji_DeviceDidConnect()
    {
        Assert.Equal(new PluginEvent("deviceDidConnect", null, null, 0), PluginEvent.Parse(Probki.DeviceDidConnect));
    }

    [Fact]
    public void NieznaneZdarzenieIPola_Odczytane()
    {
        var e = PluginEvent.Parse("""{"event":"systemDidWakeUp","nowePole":[1,2],"payload":{"cos":true}}""");

        Assert.Equal(new PluginEvent("systemDidWakeUp", null, null, 0), e);
    }

    [Theory]
    [InlineData("nie-json")]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"payload":{}}""")]
    [InlineData("""{"event":42}""")]
    public void ZepsutyKomunikat_Null(string json)
    {
        Assert.Null(PluginEvent.Parse(json));
    }

    [Fact]
    public async Task Host_ZepsutyINieznany_PominieteILog_PetlaDziala()
    {
        await using var run = await PluginRun.StartAsync();

        await run.SendAsync("nie-json");
        await run.SendAsync("""{"event":"systemDidWakeUp"}""");
        await run.SendAsync(Probki.DeviceDidConnect);
        await run.SendAsync(Probki.Key("desktop"));
        run.WaitForCalls(1);

        Assert.Equal(["desktop"], Assert.Single(run.Commands));
        Assert.Contains("nie-json", run.LogText);
    }
}
