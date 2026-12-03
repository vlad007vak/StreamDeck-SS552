namespace Ss552.Tests;

[Trait("K", "K3.7")]
public class K3_07_Kolejka
{
    [Fact]
    public async Task KomendyNaJednymWatkuSta_PoKolei()
    {
        await using var run = await PluginRun.StartAsync();

        foreach (var n in new[] { "desktop", "lock", "vs" }) await run.SendAsync(Probki.Key(n));
        await run.SendAsync(Probki.Rotate("master", 1));
        run.WaitForCalls(4);

        Assert.Equal([["desktop"], ["lock"], ["vs"], ["volume", "master", "1"]], run.Commands);
        Assert.All(run.Calls, c => Assert.Equal(ApartmentState.STA, c.Apartment));
        Assert.Single(run.Calls.Select(c => c.ThreadId).Distinct());
        Assert.NotEqual(Environment.CurrentManagedThreadId, run.Calls[0].ThreadId);
    }

    [Fact]
    public async Task KomendaBlokujacaSekunde_NieWstrzymujeOdbioru()
    {
        var start = System.Diagnostics.Stopwatch.StartNew();
        await using var run = await PluginRun.StartAsync(args =>
        {
            if (args[0] == "github") Thread.Sleep(1000);
            return App.Ok;
        });

        await run.SendAsync(Probki.Key("github"));
        run.WaitForCalls(1);
        var wyslanoPo = start.Elapsed;
        foreach (var _ in Enumerable.Range(0, 3)) await run.SendAsync(Probki.Rotate("master", 1));
        run.WaitForCalls(2);

        // obroty dotarly w trakcie blokady: jedno wywolanie z suma, zaraz po jej koncu
        Assert.Equal([["github"], ["volume", "master", "3"]], run.Commands);
        Assert.True(wyslanoPo < TimeSpan.FromSeconds(1), "test wyslal obroty po zakonczeniu blokady");
    }
}
