using System.Diagnostics;

namespace Ss552.Tests;

/// <summary>Komenda cooler: schtasks /run zadania toggle raz, czekanie na swiezy plik stanu &lt;= 5 s (D52, D54).</summary>
[Trait("K", "K7.5")]
public sealed class K7_05_KomendaCooler : IDisposable
{
    private readonly TestEnv env = new();

    public void Dispose() => env.Dispose();

    private string Plik => env.Paths.CoolerStateFile;

    /// <summary>Pomocnik: zapisuje plik (albo nie) i zwraca kod schtasks.</summary>
    private void Pomocnik(Action? zapis, int kod = 0) => env.P.RunHiddenHandler = (_, _) =>
    {
        zapis?.Invoke();
        return new ProcessResult(kod, "");
    };

    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    public void SwiezyPlik_Kod0_SchtasksToggleRaz(string stan)
    {
        Pomocnik(() => Chlodzenie.Swiezy(Plik, stan));

        Assert.Equal(App.Ok, env.Run("cooler"));

        var h = Assert.Single(env.P.Hidden);
        Assert.Equal("schtasks.exe", h.File);
        Assert.Equal(Chlodzenie.Toggle, h.Arguments);
        Assert.DoesNotContain("[ERR]", env.Log);
    }

    [Fact]
    public void Blad_KodBledu_KomunikatPomocnikaWLogu()
    {
        Pomocnik(() => Chlodzenie.Swiezy(Plik, "blad", "Set_Data(0x98, 0x86) nieudany: 00"));

        Assert.Equal(App.Error, env.Run("cooler"));

        Assert.Contains("[ERR] cooler: Set_Data(0x98, 0x86) nieudany: 00", env.Log);
        Assert.Single(env.P.Hidden);
    }

    [Fact]
    public void SchtasksNiezero_BrakPomocnika_BezCzekania()
    {
        Pomocnik(null, kod: 1);

        Assert.Equal(App.Error, env.Run("cooler"));

        Assert.Contains(Chlodzenie.BrakPomocnika, env.Log);
        Assert.Empty(env.P.Waits);
        Assert.Single(env.P.Hidden);
    }

    [Theory]
    [InlineData("stary")]
    [InlineData("brak")]
    [InlineData("przed-komenda")]
    public void BrakSwiezegoPliku_BladPoNajwyzej5s(string plik)
    {
        if (plik == "stary") Chlodzenie.Stary(Plik, "on");
        // swiezy w sensie ikony (<= 5 s), ale sprzed komendy - to nie odpowiedz na toggle
        if (plik == "przed-komenda") Chlodzenie.Zapisz(Plik, "on", DateTime.UtcNow.AddSeconds(-1), "0x86");
        Pomocnik(null);
        var sw = Stopwatch.StartNew();

        Assert.Equal(App.Error, env.Run("cooler"));

        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(3), "czekanie przez platforme (falszywe Wait), nie Thread.Sleep");
        Assert.InRange(Chlodzenie.Suma(env.P.Waits), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(5));
        Assert.All(env.P.Waits, w => Assert.Equal(TimeSpan.FromMilliseconds(100), w));
        Assert.Single(env.P.Hidden);
        Assert.Contains("[ERR] cooler: ", env.Log);
    }
}
