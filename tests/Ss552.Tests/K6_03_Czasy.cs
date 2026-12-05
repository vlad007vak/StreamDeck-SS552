using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>Czas zdarzenia = odbior; anulowanie przy willDisappear; konteksty niezalezne (D43).</summary>
[Trait("K", "K6.3")]
public class K6_03_Czasy
{
    private readonly Gestures g = new();

    [Theory]
    [InlineData(Power)]
    [InlineData(Git)]
    public void WillDisappear_WTrakcieTrzymania_GestAnulowany(string akcja)
    {
        Assert.Empty(g.Handle(Down(akcja), At(0)));
        Assert.Empty(g.Handle(Gone(akcja), At(1)));

        Assert.Empty(g.Due(At(5)));
        Assert.Null(g.Next());
        Assert.Empty(g.Handle(Up(akcja), At(6)));
    }

    [Theory]
    [InlineData(Power)]
    [InlineData(Git)]
    public void KeyUpBezKeyDown_Nic(string akcja)
    {
        Assert.Empty(g.Handle(Up(akcja), At(0)));
        Assert.Empty(g.Due(At(5)));
    }

    [Fact]
    public void KontekstyNiezalezne_Przytrzymanie()
    {
        Assert.Empty(g.Handle(Down(Power, "a"), At(0)));
        Assert.Empty(g.Handle(Down(Power, "b"), At(0.1)));
        Assert.Empty(g.Handle(Up(Power, "b"), At(0.2)));

        Assert.Equal("a:restart", Cmd(g.Due(At(2))));
        Assert.Empty(g.Due(At(5)));
    }

    [Fact]
    public void KontekstyNiezalezne_PodwojneTylkoNaTymSamym()
    {
        g.Handle(Down(Power, "a"), At(0));
        g.Handle(Up(Power, "a"), At(0.1));

        Assert.Empty(g.Handle(Down(Power, "b"), At(0.2)));
        Assert.Empty(g.Handle(Up(Power, "b"), At(0.3)));
    }

    [Fact]
    public async Task Host_KomendaBlokujaca_KrotkieNieStajeSiePrzytrzymaniem()
    {
        await using var run = await StanRun.StartAsync();
        run.Handler = a =>
        {
            if (a[0] == "app") Thread.Sleep(2500); // dluzej niz przytrzymanie
            return App.Ok;
        };

        await run.SendAsync(Probki.Key("app-claude", "k-app"));
        await Task.Delay(100);
        await run.SendAsync(Probki.Key(Git, "kod2"));
        await Task.Delay(100);
        await run.SendAsync(Probki.Key(Git, "kod2", Probki.KeyUp));
        run.WaitForCalls(2);
        run.CallsStay(2, TimeSpan.FromMilliseconds(500));

        Assert.Equal(["git-status"], run.Commands[1]);
    }

    [Fact]
    public async Task Host_KomendaBlokujaca_PrzytrzymanieZostajePrzytrzymaniem()
    {
        await using var run = await StanRun.StartAsync();
        run.Handler = a =>
        {
            if (a[0] == "app") Thread.Sleep(3500); // keyDown i keyUp czekaja w kolejce
            return App.Ok;
        };

        await run.SendAsync(Probki.Key("app-claude", "k-app"));
        await Task.Delay(100);
        await run.SendAsync(Probki.Key(Git, "kod2"));
        await Task.Delay(2300);
        await run.SendAsync(Probki.Key(Git, "kod2", Probki.KeyUp));
        run.WaitForCalls(2);
        run.CallsStay(2, TimeSpan.FromMilliseconds(500));

        Assert.Equal(["git-pull"], run.Commands[1]);
    }
}
