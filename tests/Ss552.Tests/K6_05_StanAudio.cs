namespace Ss552.Tests;

/// <summary>Stan ikon mic / output z Core Audio, tylko odczyt (D39, D40).</summary>
[Trait("K", "K6.5")]
public class K6_05_StanAudio
{
    private static string Stan(TestEnv env, string akcja) => new App(env.P, env.Paths, TestEnv.ExePath, env.A).ButtonState(akcja);

    [Fact]
    public void Mic_WlaczonyWyciszonyBrak()
    {
        using var env = Stanowisko.Env();

        Assert.Equal("mic-on", Stan(env, "mic"));
        env.A.Mute[Stanowisko.MicFifine] = true;
        Assert.Equal("mic-off", Stan(env, "mic"));
        env.A.Capture.RemoveAll(d => d.Id == Stanowisko.MicFifine);
        Assert.Equal("mic-brak", Stan(env, "mic"));

        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void Mic_UrzadzenieZKonfigu_NieDomyslne()
    {
        using var env = Stanowisko.Env(); // domyslny mikrofon = Arctis
        env.A.Mute[Stanowisko.MicArctis] = true;

        Assert.Equal("mic-on", Stan(env, "mic"));
    }

    [Theory]
    [InlineData(Stanowisko.Arctis, "output-sluchawki")]
    [InlineData(Stanowisko.Gs3, "output-glosniki")]
    [InlineData(Stanowisko.Monitor, "output-inne")]
    [InlineData(Stanowisko.FifineOut, "output-inne")]
    public void Output_WgDomyslnegoWyjscia(string domyslne, string stan)
    {
        using var env = Stanowisko.Env(domyslne);

        Assert.Equal(stan, Stan(env, "output"));
        Assert.Empty(env.A.Writes);
    }

    [Fact]
    public void Output_Gs3BezArctis_BezArctis()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.A.Render.RemoveAll(d => d.Id == Stanowisko.Arctis);

        Assert.Equal("output-bez-arctis", Stan(env, "output"));
    }

    [Fact]
    public void Output_BrakDomyslnego_Inne()
    {
        using var env = Stanowisko.Env();
        env.A.Defaults.Clear();

        Assert.Equal("output-inne", Stan(env, "output"));
    }

    [Fact]
    public void Output_TylkoRolaConsole()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.A.Defaults[(Flow.Render, Role.Console)] = Stanowisko.Arctis;
        Assert.Equal("output-sluchawki", Stan(env, "output"));

        env.A.DefaultRender(Stanowisko.Arctis);
        env.A.Defaults[(Flow.Render, Role.Console)] = Stanowisko.Gs3;
        Assert.Equal("output-glosniki", Stan(env, "output"));
    }

    [Fact]
    public void NiejednoznacznaNazwa_BezWyjatku()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.A.AddCapture("c-fifine-2", "Microphone (2- fifine Microphone)");
        env.A.AddRender("r-arctis-2", "Headphones (2- Arctis Nova 7 Gen 2)");

        Assert.Equal("mic-brak", Stan(env, "mic"));
        Assert.Equal("output-inne", Stan(env, "output"));
    }

    [Fact]
    public void Odczyt_BezWatch()
    {
        using var env = Stanowisko.Env();

        Stan(env, "mic");
        Stan(env, "output");

        Assert.Equal(0, env.A.WatchCalls);
    }
}
