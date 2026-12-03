namespace Ss552.Tests;

[Trait("K", "K3.4")]
public class K3_04_Przyciski
{
    public static TheoryData<string, string> Katalog()
    {
        var data = new TheoryData<string, string>();
        foreach (var e in ShortcutCatalog.Entries) data.Add(e.Name, e.Arguments);
        return data;
    }

    private static PluginEvent Zdarzenie(string json) => PluginEvent.Parse(json)!;

    [Theory]
    [MemberData(nameof(Katalog))]
    public void KeyDown_KazdyWpisKatalogu_JegoArgumenty(string nazwa, string argumenty)
    {
        Assert.Equal(argumenty.Split(' '), PluginActions.Command(Zdarzenie(Probki.Key(nazwa))));
    }

    [Theory]
    [InlineData(Probki.KeyUp)]
    [InlineData(Probki.WillAppear)]
    [InlineData(Probki.WillDisappear)]
    [InlineData(Probki.TitleParameters)]
    public void InneZdarzeniaPrzycisku_Nic(string probka)
    {
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.Key("app-claude", probka: probka))));
    }

    [Theory]
    [InlineData("local.ss552.sonda.key")]
    [InlineData("local.ss552.nieistnieje")]
    [InlineData("com.hotspot.streamdock.discord.mute")]
    [InlineData("local.ss552.")]
    public void NieznanaAkcja_Nic(string akcja)
    {
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.With(Probki.KeyDown, akcja, "k1"))));
    }

    [Fact]
    public void ZdarzenieBezAkcji_Nic()
    {
        Assert.Null(PluginActions.Command(Zdarzenie(Probki.DeviceDidConnect)));
    }

    [Fact]
    public async Task Host_KeyDownRazJednaKomenda_KeyUpNic()
    {
        await using var run = await PluginRun.StartAsync();

        await run.SendAsync(Probki.Key("app-claude"));
        await run.SendAsync(Probki.Key("app-claude", probka: Probki.KeyUp));
        await run.SendAsync(Probki.Key("lock"));
        run.WaitForCalls(2);
        Assert.Equal(App.Ok, await run.CloseAsync());

        Assert.Equal([["app", "claude"], ["lock"]], run.Commands);
    }

    [Fact]
    public async Task Host_NieznanaAkcja_BrakKomendyILog()
    {
        await using var run = await PluginRun.StartAsync();

        await run.SendAsync(Probki.KeyDown); // akcja sondy
        await run.SendAsync(Probki.Key("desktop"));
        run.WaitForCalls(1);

        Assert.Equal(["desktop"], Assert.Single(run.Commands));
        Assert.Contains("local.ss552.sonda.key", run.LogText);
    }

    [Fact]
    public async Task App_TrybPluginu_KomendaWProcesie()
    {
        using var env = new TestEnv();
        await using var server = new FakeStreamStation();
        var app = Task.Run(() => env.Run(Probki.Args(server.Port)));
        await server.AcceptAsync(PluginRun.Timeout);
        server.Next(PluginRun.Timeout); // rejestracja

        await server.SendAsync(Probki.Key("desktop"));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!env.P.Calls.ToArray().Contains("ToggleDesktop") && sw.Elapsed < PluginRun.Timeout) Thread.Sleep(10);
        await server.CloseAsync();

        Assert.Equal(App.Ok, await app.WaitAsync(TimeSpan.FromSeconds(2)));
        Assert.Contains("ToggleDesktop", env.P.Calls);
    }
}
