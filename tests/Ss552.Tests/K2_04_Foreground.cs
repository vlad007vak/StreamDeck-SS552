namespace Ss552.Tests;

[Trait("K", "K2.4")]
public class K2_04_Foreground
{
    // explorer(10) -> opera(100) -> opera(101, gra dzwiek); launcher(200) -> gra(300)
    private static TestEnv Drzewo()
    {
        var env = Stanowisko.Env();
        env.Proces(10, "explorer", parent: 4);
        env.Proces(100, "opera", parent: 10);
        env.Proces(101, "opera", parent: 100);
        env.Proces(200, "EpicGamesLauncher", parent: 10);
        env.Proces(300, "FortniteClient-Win64-Shipping", parent: 200);
        env.Proces(301, "FortniteClient-Win64-Shipping", parent: 4);
        return env;
    }

    [Fact]
    public void ProcesAktywnegoOkna_JegoSesja()
    {
        using var env = Drzewo();
        env.P.ForegroundPid = 300;
        env.A.AddSession("gra", 300, Stanowisko.Gs3, 0.5f).AddSession("launcher", 200, Stanowisko.Gs3, 0.5f);

        env.Run("volume", "foreground", "+1");

        Assert.Equal(["SetSessionVolume:gra:0.52"], env.A.Writes);
    }

    [Fact]
    public void BrakWlasnej_Potomek_PrzedPrzodkiem()
    {
        using var env = Drzewo();
        env.P.ForegroundPid = 100; // okno Opery, dzwiek z procesu potomnego
        env.A.AddSession("tab", 101, Stanowisko.Gs3, 0.5f).AddSession("expl", 10, Stanowisko.Gs3, 0.5f);

        env.Run("volume", "foreground", "+1");

        Assert.Equal(["SetSessionVolume:tab:0.52"], env.A.Writes);
    }

    [Fact]
    public void BrakWlasnejIPotomkow_Przodek()
    {
        using var env = Drzewo();
        env.P.ForegroundPid = 300;
        env.A.AddSession("launcher", 200, Stanowisko.Gs3, 0.5f);

        env.Run("volume", "foreground", "-1");

        Assert.Equal(["SetSessionVolume:launcher:0.48"], env.A.Writes);
    }

    [Fact]
    public void Explorer_NieJestPrzodkiem()
    {
        using var env = Drzewo();
        env.P.ForegroundPid = 200;
        env.A.AddSession("expl", 10, Stanowisko.Gs3, 0.5f);

        Assert.Equal(App.Error, env.Run("volume", "foreground", "+1"));

        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void TaSamaNazwaExe()
    {
        using var env = Drzewo();
        env.P.ForegroundPid = 300;
        env.A.AddSession("inny", 301, Stanowisko.Gs3, 0.5f);

        env.Run("volume", "foreground", "+1");

        Assert.Equal(["SetSessionVolume:inny:0.52"], env.A.Writes);
    }

    [Fact]
    public void BrakDzwieku_KomunikatINicSieNieZmienia()
    {
        using var env = Drzewo();
        env.P.ForegroundPid = 300;
        env.Proces(700, "Spotify");
        env.A.AddSession("s", 700, Stanowisko.Gs3, 0.5f);

        Assert.Equal(App.Error, env.Run("mute", "foreground"));

        Assert.Empty(env.A.Writes);
        Assert.Contains("brak dzwieku", env.Log);
    }

    [Fact]
    public void ExplorerNaWierzchu_NieRuszaPotomkow()
    {
        // pulpit / pasek zadan: "potomkowie explorera" to prawie wszystkie programy
        using var env = Drzewo();
        env.P.ForegroundPid = 10;
        env.A.AddSession("tab", 101, Stanowisko.Gs3, 0.5f);

        Assert.Equal(App.Error, env.Run("volume", "foreground", "+1"));

        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void BrakOknaNaWierzchu_Pid0_Blad()
    {
        using var env = Drzewo();
        env.Proces(4, "System", parent: 0);
        env.P.ForegroundPid = 0;
        env.A.AddSession("tab", 101, Stanowisko.Gs3, 0.5f);

        Assert.Equal(App.Error, env.Run("volume", "foreground", "+1"));

        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void CyklRodzicow_NieZawiesza()
    {
        using var env = Stanowisko.Env();
        env.Proces(1, "a", parent: 2);
        env.Proces(2, "b", parent: 1);
        env.P.ForegroundPid = 1;

        Assert.Equal(App.Error, env.Run("volume", "foreground", "+1"));
    }
}
