using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>Przyciski bez gestow dzialaja jak w czesci 3; blad komendy gestu -> showAlert (K3.4, K3.6).</summary>
[Trait("K", "K6.4")]
public class K6_04_InnePrzyciski
{
    [Fact]
    public void PluginActionsCommand_BezZmian()
    {
        Assert.Equal(["git-status"], PluginActions.Command(Down(Git)));
        Assert.Null(PluginActions.Command(Down(Power))); // power nie jest komenda CLI (D44)
    }

    [Fact]
    public async Task Host_KazdaInnaAkcjaKatalogu_KomendaOdRazuNaKeyDown()
    {
        await using var run = await StanRun.StartAsync();
        var inne = ShortcutCatalog.Entries.Where(e => e.Name != Git).ToList();

        foreach (var e in inne) await run.SendAsync(Probki.Key(e.Name, "k-" + e.Name));
        run.WaitForCalls(inne.Count);

        Assert.Equal(inne.Select(e => e.Arguments), run.Commands.Select(c => string.Join(' ', c)));
    }

    [Fact]
    public async Task Host_GitStatusKeyDown_BezKomendyOdRazu()
    {
        await using var run = await StanRun.StartAsync();

        await run.SendAsync(Probki.Key(Git, "kod2"));

        run.CallsStay(0, TimeSpan.FromMilliseconds(300));
    }

    [Fact]
    public async Task Host_BladKomendyGestu_ShowAlertNaKontekscie()
    {
        await using var run = await StanRun.StartAsync();
        run.Handler = a => a[0] == "git-status" ? App.Error : App.Ok;

        await run.SendAsync(Probki.Key(Git, "kod2"));
        await run.SendAsync(Probki.Key(Git, "kod2", Probki.KeyUp));

        Assert.Equal("kod2", (string?)run.Next("showAlert", "kod2")["context"]);
    }
}
