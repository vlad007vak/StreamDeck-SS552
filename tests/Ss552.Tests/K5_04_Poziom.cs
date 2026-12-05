namespace Ss552.Tests;

[Trait("K", "K5.4")]
public class K5_04_Poziom
{
    private static KnobLevel Level(TestEnv env, string target) => new App(env.P, env.Paths, TestEnv.ExePath, env.A).Level(target);

    [Fact]
    public void Master_GlosnoscIWyciszenieDomyslnegoWyjscia()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.A.Volume[Stanowisko.Gs3] = 0.45f;
        env.A.Volume[Stanowisko.Arctis] = 0.90f;

        Assert.Equal(new KnobLevel("Общая", 45, false), Level(env, "master"));

        env.A.Mute[Stanowisko.Gs3] = true;
        Assert.Equal(new KnobLevel("Общая", 45, true), Level(env, "master"));
        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void Spotify_NajglosniejszaSesja_WyciszonyGdyWszystkie()
    {
        using var env = Stanowisko.Env();
        env.Proces(500, "Spotify");
        env.Proces(501, "Spotify", parent: 500);
        env.A.AddSession("s1", 500, Stanowisko.Gs3, 0.30f, muted: true)
            .AddSession("s2", 501, Stanowisko.Gs3, 0.20f, muted: true);

        Assert.Equal(new KnobLevel("Spotify", 30, true), Level(env, "spotify"));

        env.A.SetSessionMute("s2", false);
        env.A.Writes.Clear();
        Assert.Equal(new KnobLevel("Spotify", 30, false), Level(env, "spotify"));
        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void Discord_SesjeNaWszystkichWyjsciach()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.Proces(600, "Discord");
        env.A.AddSession("d1", 600, Stanowisko.Arctis, 0.40f)
            .AddSession("d2", 600, Stanowisko.Gs3, 0.30f);

        Assert.Equal(new KnobLevel("Discord", 40, false), Level(env, "discord"));
    }

    [Fact]
    public void BrakSesji_BezProcentu_BezWyjatku()
    {
        using var env = Stanowisko.Env();

        Assert.Equal(new KnobLevel("Spotify", null, false), Level(env, "spotify"));
        Assert.Equal(new KnobLevel("Discord", null, false), Level(env, "discord"));
        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void Foreground_NazwaProcesuZDuzejLitery()
    {
        using var env = Stanowisko.Env();
        env.Proces(700, "opera");
        env.P.ForegroundPid = 700;
        env.A.AddSession("o1", 700, Stanowisko.Gs3, 0.60f);

        Assert.Equal(new KnobLevel("Opera", 60, false), Level(env, "foreground"));
    }

    [Fact]
    public void Foreground_SesjaPotomka_NazwaProcesuZPrzodu()
    {
        using var env = Stanowisko.Env();
        env.Proces(800, "FortniteLauncher");
        env.Proces(801, "FortniteClient-Win64-Shipping", parent: 800);
        env.P.ForegroundPid = 800;
        env.A.AddSession("f1", 801, Stanowisko.Gs3, 0.70f);

        Assert.Equal(new KnobLevel("FortniteLauncher", 70, false), Level(env, "foreground"));
    }

    [Fact]
    public void Foreground_ProgramBezDzwieku_NazwaBezProcentu()
    {
        using var env = Stanowisko.Env();
        env.Proces(900, "notepad");
        env.P.ForegroundPid = 900;

        Assert.Equal(new KnobLevel("Notepad", null, false), Level(env, "foreground"));
    }

    [Fact]
    public void Foreground_BrakOknaZPrzodu_Igra()
    {
        using var env = Stanowisko.Env();

        Assert.Equal(new KnobLevel("Игра", null, false), Level(env, "foreground"));
        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void NieznanyCel_Wyjatek()
    {
        using var env = Stanowisko.Env();

        Assert.Throws<UsageException>(() => Level(env, "glosnik"));
    }
}
