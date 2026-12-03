namespace Ss552.Tests;

[Trait("K", "K3.5")]
public class K3_05_Pokretla
{
    private static PluginEvent Zdarzenie(string json) => PluginEvent.Parse(json)!;

    public static TheoryData<string> Cele => ["master", "spotify", "discord", "foreground"];

    [Fact]
    public void CzteryCele()
    {
        Assert.Equal(["master", "spotify", "discord", "foreground"], PluginActions.KnobTargets);
    }

    [Theory]
    [MemberData(nameof(Cele))]
    public void Obrot_Volume(string cel)
    {
        Assert.Equal(["volume", cel, "1"], PluginActions.Command(Zdarzenie(Probki.Rotate(cel, 1))) ?? []);
        Assert.Equal(["volume", cel, "-1"], PluginActions.Command(Zdarzenie(Probki.Rotate(cel, -1))) ?? []);
    }

    [Theory]
    [MemberData(nameof(Cele))]
    public void Nacisniecie_Mute_PuszczenieNic(string cel)
    {
        Assert.Equal(["mute", cel], PluginActions.Command(Zdarzenie(Probki.Dial(cel))) ?? []);
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.Dial(cel, Probki.DialUp))));
    }

    [Fact]
    public void ObrotZeroTickow_Nic()
    {
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.Rotate("master", 0))));
    }

    [Fact]
    public void NieznanyCel_Nic()
    {
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.Rotate("mikrofon", 1))));
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.Dial("mikrofon"))));
    }

    [Fact]
    public void ObrotNaAkcjiPrzycisku_Nic()
    {
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.With(Probki.RotatePlus, PluginActions.Prefix + "desktop", "k1"))));
    }

    /// <summary>Pierwsza komenda blokuje watek, az test wysle obroty; potem kolejka sie oproznia.</summary>
    private static async Task<PluginRun> ZBlokada(ManualResetEventSlim zwolnij)
    {
        var run = await PluginRun.StartAsync(args =>
        {
            if (args[0] == "lock") zwolnij.Wait(PluginRun.Timeout);
            return App.Ok;
        });
        await run.SendAsync(Probki.Key("lock"));
        run.WaitForCalls(1);
        return run;
    }

    [Fact]
    public async Task Kolejka_ObrotyTegoSamegoPokretla_Zsumowane_InnePokretlaOsobno()
    {
        using var zwolnij = new ManualResetEventSlim();
        await using var run = await ZBlokada(zwolnij);

        foreach (var t in new[] { 1, 1, 1 }) await run.SendAsync(Probki.Rotate("master", t));
        foreach (var t in new[] { -1, -1 }) await run.SendAsync(Probki.Rotate("spotify", t));
        await Task.Delay(500); // dotarly do pluginu i czekaja w kolejce
        zwolnij.Set();
        run.WaitForCalls(3);
        Assert.Equal(App.Ok, await run.CloseAsync());

        Assert.Equal([["lock"], ["volume", "master", "3"], ["volume", "spotify", "-2"]], run.Commands);
    }

    [Fact]
    public async Task Kolejka_SumaZero_BrakWywolania()
    {
        using var zwolnij = new ManualResetEventSlim();
        await using var run = await ZBlokada(zwolnij);

        foreach (var t in new[] { 1, -1, 1, -1 }) await run.SendAsync(Probki.Rotate("discord", t));
        await run.SendAsync(Probki.Dial("discord"));
        await Task.Delay(500);
        zwolnij.Set();
        run.WaitForCalls(2);
        Assert.Equal(App.Ok, await run.CloseAsync());

        Assert.Equal([["lock"], ["mute", "discord"]], run.Commands);
    }

    [Fact]
    public async Task BezKolejki_KazdyObrotOsobno()
    {
        await using var run = await PluginRun.StartAsync();

        await run.SendAsync(Probki.Rotate("master", 1));
        run.WaitForCalls(1);
        await run.SendAsync(Probki.Rotate("master", -1));
        run.WaitForCalls(2);

        Assert.Equal([["volume", "master", "1"], ["volume", "master", "-1"]], run.Commands);
    }
}
