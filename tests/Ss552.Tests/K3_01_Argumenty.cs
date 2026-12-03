namespace Ss552.Tests;

[Trait("K", "K3.1")]
public class K3_01_Argumenty
{
    [Fact]
    public void ArgumentyZSondy_Odczytane()
    {
        var a = PluginArgs.Parse(Probki.Args(18618));

        Assert.Equal(18618, a.Port);
        Assert.Equal("2U3P7LIHB2YS3F8MO78RJ70N390026YP", a.PluginUuid);
        Assert.Equal("registerPlugin", a.RegisterEvent);
        Assert.Contains("N4V25", a.Info);
    }

    [Fact]
    public void DowolnaKolejnosc_BezInfo()
    {
        var a = PluginArgs.Parse(["-registerEvent", "registerX", "-pluginUUID", "U1", "-port", "40000"]);

        Assert.Equal(new PluginArgs(40000, "U1", "registerX", null), a);
    }

    [Theory]
    [InlineData("-port")]
    [InlineData("-pluginUUID")]
    [InlineData("-registerEvent")]
    public void BrakWymaganego_Usage(string brak)
    {
        var args = Probki.Args(18618).ToList();
        var i = args.IndexOf(brak);
        args.RemoveRange(i, 2);

        Assert.Throws<UsageException>(() => PluginArgs.Parse([.. args]));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("65536")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("")]
    public void ZlyPort_Usage(string port)
    {
        Assert.Throws<UsageException>(() =>
            PluginArgs.Parse(["-port", port, "-pluginUUID", "U1", "-registerEvent", "registerPlugin"]));
    }

    [Fact]
    public void BrakWartosciNaKoncu_Usage()
    {
        Assert.Throws<UsageException>(() => PluginArgs.Parse(["-pluginUUID", "U1", "-registerEvent", "r", "-port"]));
    }

    [Fact]
    public void TrybPluginu_TylkoGdyPierwszyArgumentZMyslnikiem()
    {
        Assert.True(PluginArgs.IsPluginMode(Probki.Args(1)));
        Assert.True(PluginArgs.IsPluginMode(["-pluginUUID", "U1"]));
        Assert.False(PluginArgs.IsPluginMode(["app", "claude"]));
        Assert.False(PluginArgs.IsPluginMode(["volume", "master", "-1"]));
        Assert.False(PluginArgs.IsPluginMode([]));
    }

    [Fact]
    public void App_ZlyPort_UsageILog_BezPolaczenia()
    {
        using var env = new TestEnv();

        var kod = env.Run("-port", "abc", "-pluginUUID", "U1", "-registerEvent", "registerPlugin");

        Assert.Equal(App.Usage, kod);
        Assert.Contains("abc", env.Log);
    }

    [Fact]
    public void App_KomendyCliBezZmian()
    {
        using var env = new TestEnv();

        Assert.Equal(App.Ok, env.Run("desktop"));
        Assert.Contains("ToggleDesktop", env.P.Calls);
    }
}
