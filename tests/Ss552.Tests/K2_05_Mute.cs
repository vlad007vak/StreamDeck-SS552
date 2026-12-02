namespace Ss552.Tests;

[Trait("K", "K2.5")]
public class K2_05_Mute
{
    private static TestEnv Env(bool m1, bool m2)
    {
        var env = Stanowisko.Env();
        env.Proces(600, "Discord");
        env.Proces(601, "Discord");
        env.A.AddSession("d1", 600, Stanowisko.Arctis, 0.5f, m1).AddSession("d2", 601, Stanowisko.Gs3, 0.5f, m2);
        return env;
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, true)]  // mieszany stan -> wycisz wszystko
    [InlineData(true, true, false)]
    public void Sesje_PrzelaczanieWszystkich(bool m1, bool m2, bool wynik)
    {
        using var env = Env(m1, m2);

        Assert.Equal(App.Ok, env.Run("mute", "discord"));

        Assert.Equal(wynik, env.A.Session("d1").Muted);
        Assert.Equal(wynik, env.A.Session("d2").Muted);
    }

    [Fact]
    public void Master_DomyslneWyjscie()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);

        env.Run("mute", "master");
        env.Run("mute", "master");

        Assert.Equal(["SetMute:r-gs3:True", "SetMute:r-gs3:False"], env.A.Writes);
    }

    [Theory]
    [InlineData("mute")]
    [InlineData("mute", "chrome")]
    public void ZleUzycie_Usage(params string[] args)
    {
        using var env = Env(false, false);

        Assert.Equal(App.Usage, env.Run(args));
        Assert.Empty(env.A.Writes);
    }
}
