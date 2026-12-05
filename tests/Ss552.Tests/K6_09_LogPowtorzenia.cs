namespace Ss552.Tests;

/// <summary>Kolejne identyczne wpisy logu sklejane, licznik przed nastepnym innym wpisem (D47).</summary>
[Trait("K", "K6.9")]
public sealed class K6_09_LogPowtorzenia : IDisposable
{
    private readonly string dir = Path.Combine(Path.GetTempPath(), "ss552-log-" + Guid.NewGuid().ToString("N"));
    private readonly FileLog log;

    public K6_09_LogPowtorzenia() => log = new FileLog(Path.Combine(dir, "log.txt"));

    public void Dispose()
    {
        try { Directory.Delete(dir, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    // linie bez znacznika czasu
    private string[] Linie() => File.ReadAllLines(log.Path).Select(l => l[20..]).ToArray();

    [Fact]
    public void DziesiecIdentycznych_JednaLiniaILicznikPrzedNastepnym()
    {
        for (var i = 0; i < 10; i++) log.Error("volume discord 1: brak dzwieku: Discord");
        log.Info("inny");

        Assert.Equal(
            ["[ERR] volume discord 1: brak dzwieku: Discord", "[INF] poprzedni wpis powtorzony 9 razy", "[INF] inny"],
            Linie());
    }

    [Fact]
    public void Powtorzenia_BezNastepnegoWpisu_TylkoPierwszaLinia()
    {
        for (var i = 0; i < 3; i++) log.Error("x");

        Assert.Equal(["[ERR] x"], Linie());
    }

    [Fact]
    public void InnaTrescAlboPoziom_OsobneLinie()
    {
        log.Error("x");
        log.Warn("x");
        log.Warn("y");
        log.Warn("x");

        Assert.Equal(["[ERR] x", "[WRN] x", "[WRN] y", "[WRN] x"], Linie());
    }

    [Fact]
    public void PoLiczniku_TenSamWpisZnowuZapisany()
    {
        log.Error("x");
        log.Error("x");
        log.Info("y");
        log.Error("x");

        Assert.Equal(["[ERR] x", "[INF] poprzedni wpis powtorzony 1 razy", "[INF] y", "[ERR] x"], Linie());
    }

    [Fact]
    public void VolumeBezDzwieku_RozneKroki_JednaLiniaBezKroku()
    {
        // R6.8: obroty daja rozne kroki (1, 4, -3) - wpis bledu bez kroku, zeby sie sklejal
        using var env = Stanowisko.Env();
        var app = new App(env.P, env.Paths, TestEnv.ExePath, env.A);

        foreach (var n in new[] { "1", "4", "-3", "1" }) Assert.Equal(App.Error, app.Run(["volume", "discord", n]));
        Assert.Equal(App.Usage, app.Run(["volume"]));

        var linie = File.ReadAllLines(env.Paths.LogFile).Select(l => l[20..]).ToArray();
        Assert.Equal(3, linie.Length);
        Assert.StartsWith("[ERR] volume discord: InvalidOperationException: brak dzwieku", linie[0]);
        Assert.Equal("[INF] poprzedni wpis powtorzony 3 razy", linie[1]);
    }

    [Fact]
    public void DwaWatki_BezWyjatku_WszystkieRozneWpisy()
    {
        var a = Task.Run(() => { for (var i = 0; i < 300; i++) log.Info("a" + i); });
        var b = Task.Run(() => { for (var i = 0; i < 300; i++) log.Info("b" + i); });

        Task.WaitAll(a, b);

        var linie = Linie();
        Assert.Equal(600, linie.Length);
        Assert.All(linie, l => Assert.Matches(@"^\[INF\] [ab]\d+$", l));
    }
}
