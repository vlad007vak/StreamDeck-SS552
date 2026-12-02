namespace Ss552.Tests;

[Trait("K", "K1.3")]
public class K1_03_Cli
{
    public static TheoryData<string[]> WszystkieKomendy =>
    [
        ["app", "telegram"], ["open", "gmail"], ["vs"], ["vscode"], ["terminal"], ["claude-code"],
        ["git-status"], ["git-pull"], ["github"], ["build-test"],
        ["lock"], ["desktop"], ["screens-off"], ["sleep"], ["restart"], ["shortcuts"], ["diag"],
    ];

    private static TestEnv EnvZProjektem()
    {
        var env = new TestEnv();
        var projekt = env.MakeDir("projekt");
        env.WriteConfig(System.Text.Json.JsonSerializer.Serialize(new { project = projekt }));
        return env;
    }

    [Theory]
    [MemberData(nameof(WszystkieKomendy))]
    public void KazdaKomendaRozpoznana(string[] args)
    {
        using var env = EnvZProjektem();

        Assert.Equal(App.Ok, env.Run(args));
    }

    [Fact]
    public void WielkoscLiterBezZnaczenia()
    {
        using var env = EnvZProjektem();

        Assert.Equal(App.Ok, env.Run("TERMINAL"));
        Assert.Equal(App.Ok, env.Run("App", "TELEGRAM"));
    }

    [Fact]
    public void BrakKomendy_Usage()
    {
        using var env = EnvZProjektem();

        Assert.Equal(App.Usage, env.Run());
        Assert.Contains("[ERR]", env.Log);
    }

    [Fact]
    public void NieznanaKomenda_UsageILog()
    {
        using var env = EnvZProjektem();

        Assert.Equal(App.Usage, env.Run("teleport"));
        Assert.Contains("teleport", env.Log);
    }

    [Theory]
    [InlineData("app")]
    [InlineData("open")]
    public void BrakArgumentu_Usage(string komenda)
    {
        using var env = EnvZProjektem();

        Assert.Equal(App.Usage, env.Run(komenda));
        Assert.Empty(env.P.Starts);
        Assert.Empty(env.P.Opened);
    }

    [Theory]
    [InlineData("app", "nieistniejaca")]
    [InlineData("open", "nieistniejacy")]
    public void NieznanaNazwa_UsageILog(string komenda, string nazwa)
    {
        using var env = EnvZProjektem();

        Assert.Equal(App.Usage, env.Run(komenda, nazwa));
        Assert.Contains(nazwa, env.Log);
    }

    [Fact]
    public void WyjatekPlatformy_NieWychodzi_KodErrorILog()
    {
        using var env = EnvZProjektem();
        env.P.StartThrows = new InvalidOperationException("bum-platformy");

        var kod = env.Run("terminal");

        Assert.Equal(App.Error, kod);
        Assert.Contains("bum-platformy", env.Log);
    }
}
