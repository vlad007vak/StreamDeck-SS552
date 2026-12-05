using System.Diagnostics;
using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>Kod 2 (git-status): krotko = status przy puszczeniu, 2 s = pull od razu (D43).</summary>
[Trait("K", "K6.1")]
public class K6_01_KodDwa
{
    private readonly Gestures g = new();

    [Fact]
    public void KrotkieNacisniecie_StatusRazWChwiliPuszczenia()
    {
        Assert.Empty(g.Handle(Down(Git), At(0)));
        Assert.Empty(g.Due(At(0.5)));

        Assert.Equal("k1:git-status", Cmd(g.Handle(Up(Git), At(1.999))));

        Assert.Empty(g.Due(At(10)));
        Assert.Null(g.Next());
    }

    [Fact]
    public void Przytrzymanie2s_PullWChwili2s_BezCzekaniaNaPuszczenie()
    {
        Assert.Empty(g.Handle(Down(Git), At(0)));
        Assert.Equal(At(2), g.Next());
        Assert.Empty(g.Due(At(1.999)));

        Assert.Equal("k1:git-pull", Cmd(g.Due(At(2))));

        Assert.Empty(g.Due(At(3)));
        Assert.Empty(g.Handle(Up(Git), At(3.5)));
        Assert.Null(g.Next());
    }

    [Fact]
    public void PuszczeniePoTerminie_BezDueWczesniej_TylkoPull()
    {
        g.Handle(Down(Git), At(0));

        Assert.Equal("k1:git-pull", Cmd(g.Handle(Up(Git), At(2.5))));
        Assert.Empty(g.Due(At(5)));
    }

    [Fact]
    public void SamKeyDown_PrzedTerminem_Nic()
    {
        Assert.Empty(g.Handle(Down(Git), At(0)));
        Assert.Empty(g.Due(At(1.9)));
    }

    [Fact]
    public void DwaKrotkie_DwaStatusy()
    {
        Assert.Empty(g.Handle(Down(Git), At(0)));
        Assert.Equal("k1:git-status", Cmd(g.Handle(Up(Git), At(0.1))));
        Assert.Empty(g.Handle(Down(Git), At(0.2)));
        Assert.Equal("k1:git-status", Cmd(g.Handle(Up(Git), At(0.3))));
    }

    [Theory]
    [InlineData("local.ss552.power", true)]
    [InlineData("local.ss552.git-status", true)]
    [InlineData("local.ss552.git-pull", false)]
    [InlineData("local.ss552.sleep", false)]
    [InlineData("local.ss552.app-claude", false)]
    [InlineData("local.ss552.mic", false)]
    [InlineData("local.ss552.knob-master", false)]
    [InlineData(null, false)]
    public void Handles_TylkoPowerIGitStatus(string? akcja, bool tak)
    {
        Assert.Equal(tak, Gestures.Handles(akcja));
    }

    [Fact]
    public async Task Host_Przytrzymanie_PullPoOkolo2s_BezKeyUp()
    {
        await using var run = await StanRun.StartAsync();
        var sw = Stopwatch.StartNew();

        await run.SendAsync(Probki.Key(Git, "kod2"));
        run.WaitForCalls(1, TimeSpan.FromSeconds(4));

        Assert.InRange(sw.Elapsed, TimeSpan.FromSeconds(1.9), TimeSpan.FromSeconds(3));
        Assert.Equal(["git-pull"], run.Commands[0]);
        await run.SendAsync(Probki.Key(Git, "kod2", Probki.KeyUp));
        run.CallsStay(1, TimeSpan.FromMilliseconds(400));
    }

    [Fact]
    public async Task Host_Krotkie_StatusDopieroPoPuszczeniu()
    {
        await using var run = await StanRun.StartAsync();

        await run.SendAsync(Probki.Key(Git, "kod2"));
        run.CallsStay(0, TimeSpan.FromMilliseconds(300));
        await run.SendAsync(Probki.Key(Git, "kod2", Probki.KeyUp));
        run.WaitForCalls(1);

        Assert.Equal(["git-status"], run.Commands[0]);
        run.CallsStay(1, TimeSpan.FromSeconds(2.2)); // przytrzymanie juz nie przyjdzie
    }
}
