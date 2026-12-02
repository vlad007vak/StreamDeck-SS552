namespace Ss552.Tests;

[Trait("K", "K2.3")]
public class K2_03_Volume
{
    private static TestEnv EnvZeSpotify(float glosnosc)
    {
        var env = Stanowisko.Env();
        env.Proces(500, "Spotify");
        env.A.AddSession("s-spotify", 500, Stanowisko.Gs3, glosnosc);
        return env;
    }

    [Fact]
    public void Spotify_PlusJeden_KrokZKonfigu()
    {
        using var env = EnvZeSpotify(0.50f);

        Assert.Equal(App.Ok, env.Run("volume", "spotify", "+1"));

        Assert.Equal(0.52f, env.A.Session("s-spotify").Volume, 3);
    }

    [Fact]
    public void KrokZKonfigu_Piec()
    {
        using var env = EnvZeSpotify(0.50f);
        env.WriteConfig("""{ "audio": { "stepPercent": 5 } }""");

        env.Run("volume", "spotify", "2");

        Assert.Equal(0.60f, env.A.Session("s-spotify").Volume, 3);
    }

    [Fact]
    public void Discord_WszystkieSesjeNaWszystkichWyjsciach_JednaWartosc()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.Proces(600, "Discord");
        env.Proces(601, "Discord", parent: 600);
        env.Proces(700, "Spotify");
        env.A.AddSession("d1", 600, Stanowisko.Arctis, 0.40f)
            .AddSession("d2", 601, Stanowisko.Gs3, 0.30f)
            .AddSession("s1", 700, Stanowisko.Gs3, 0.80f);

        env.Run("volume", "discord", "-3");

        Assert.Equal(0.34f, env.A.Session("d1").Volume, 3);
        Assert.Equal(0.34f, env.A.Session("d2").Volume, 3);
        Assert.Equal(0.80f, env.A.Session("s1").Volume, 3);
    }

    [Theory]
    [InlineData(0.99f, "+5", 1.00f)]
    [InlineData(0.03f, "-5", 0.00f)]
    public void ObciecieDo0_100(float start, string n, float wynik)
    {
        using var env = EnvZeSpotify(start);

        env.Run("volume", "spotify", n);

        Assert.Equal(wynik, env.A.Session("s-spotify").Volume, 3);
    }

    [Fact]
    public void Master_DomyslneWyjscie()
    {
        using var env = Stanowisko.Env(Stanowisko.Arctis);
        env.A.Volume[Stanowisko.Arctis] = 0.30f;

        Assert.Equal(App.Ok, env.Run("volume", "master", "-1"));

        Assert.Equal(["SetVolume:r-arctis:0.28"], env.A.Writes);
    }

    [Fact]
    public void BrakSesji_BladINicNieZmienione()
    {
        using var env = Stanowisko.Env();

        Assert.Equal(App.Error, env.Run("volume", "spotify", "+1"));

        Assert.Empty(env.A.Writes);
        Assert.Contains("brak dzwieku", env.Log);
    }

    [Theory]
    [InlineData("volume")]
    [InlineData("volume", "spotify")]
    [InlineData("volume", "spotify", "abc")]
    [InlineData("volume", "chrome", "+1")]
    public void ZleUzycie_Usage(params string[] args)
    {
        using var env = EnvZeSpotify(0.5f);

        Assert.Equal(App.Usage, env.Run(args));
        Assert.Empty(env.A.Writes);
    }
}
