using System.Diagnostics;
using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>System 4 (power): x2 w 400 ms = sen, 2 s = restart, pojedyncze = nic (D43).</summary>
[Trait("K", "K6.2")]
public class K6_02_Zasilanie
{
    private readonly Gestures g = new();

    [Fact]
    public void DwaKrotkie_W400ms_SenRazNaDrugimKeyDown()
    {
        Assert.Empty(g.Handle(Down(Power), At(0)));
        Assert.Empty(g.Handle(Up(Power), At(0.1)));

        Assert.Equal("k1:sleep", Cmd(g.Handle(Down(Power), At(0.5)))); // dokladnie 400 ms po keyUp

        Assert.Empty(g.Handle(Up(Power), At(0.6)));
        Assert.Empty(g.Due(At(10)));
    }

    [Fact]
    public void Pojedyncze_Nic()
    {
        Assert.Empty(g.Handle(Down(Power), At(0)));
        Assert.Empty(g.Handle(Up(Power), At(0.1)));

        Assert.Empty(g.Due(At(0.6)));
        Assert.Empty(g.Due(At(5)));
        Assert.Null(g.Next());
    }

    [Fact]
    public void DrugiePoOknie_Nic_ToNowePierwsze()
    {
        g.Handle(Down(Power), At(0));
        g.Handle(Up(Power), At(0.1));

        Assert.Empty(g.Handle(Down(Power), At(0.501)));
        Assert.Empty(g.Handle(Up(Power), At(0.55)));

        Assert.Equal("k1:sleep", Cmd(g.Handle(Down(Power), At(0.9))));
    }

    [Fact]
    public void Przytrzymanie2s_RestartRazWChwili2s()
    {
        Assert.Empty(g.Handle(Down(Power), At(0)));
        Assert.Equal(At(2), g.Next());
        Assert.Empty(g.Due(At(1.999)));

        Assert.Equal("k1:restart", Cmd(g.Due(At(2))));

        Assert.Empty(g.Due(At(3)));
        Assert.Empty(g.Handle(Up(Power), At(3)));
        Assert.Empty(g.Handle(Down(Power), At(3.1))); // puszczenie po restarcie to nie pierwsze z podwojnego
        Assert.Empty(g.Handle(Up(Power), At(3.2)));
    }

    [Fact]
    public void TrzecieSzybkie_PoSnie_Nic()
    {
        g.Handle(Down(Power), At(0));
        g.Handle(Up(Power), At(0.1));
        Assert.Equal("k1:sleep", Cmd(g.Handle(Down(Power), At(0.2))));
        Assert.Empty(g.Handle(Up(Power), At(0.3)));

        Assert.Empty(g.Handle(Down(Power), At(0.4)));
        Assert.Empty(g.Handle(Up(Power), At(0.5)));
    }

    [Fact]
    public void DrugieTrzymane2s_PoSnie_BezRestartu()
    {
        g.Handle(Down(Power), At(0));
        g.Handle(Up(Power), At(0.1));
        Assert.Equal("k1:sleep", Cmd(g.Handle(Down(Power), At(0.2))));

        Assert.Empty(g.Due(At(5)));
        Assert.Empty(g.Handle(Up(Power), At(5)));
    }

    [Fact]
    public async Task Host_Podwojne_SenRaz()
    {
        await using var run = await StanRun.StartAsync();

        await run.SendAsync(Probki.Key(Power, "sys4"));
        await run.SendAsync(Probki.Key(Power, "sys4", Probki.KeyUp));
        await Task.Delay(90); // odstep z sondy
        await run.SendAsync(Probki.Key(Power, "sys4"));
        await run.SendAsync(Probki.Key(Power, "sys4", Probki.KeyUp));
        run.WaitForCalls(1);

        Assert.Equal(["sleep"], run.Commands[0]);
        run.CallsStay(1, TimeSpan.FromMilliseconds(600));
    }

    [Fact]
    public async Task Host_Przytrzymanie_RestartPoOkolo2s()
    {
        await using var run = await StanRun.StartAsync();
        var sw = Stopwatch.StartNew();

        await run.SendAsync(Probki.Key(Power, "sys4"));
        run.WaitForCalls(1, TimeSpan.FromSeconds(4));

        Assert.InRange(sw.Elapsed, TimeSpan.FromSeconds(1.9), TimeSpan.FromSeconds(3));
        Assert.Equal(["restart"], run.Commands[0]);
    }
}
