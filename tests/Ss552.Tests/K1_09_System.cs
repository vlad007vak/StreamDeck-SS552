namespace Ss552.Tests;

[Trait("K", "K1.9")]
public class K1_09_System
{
    [Fact]
    public void Lock_LockWorkStation()
    {
        using var env = new TestEnv();

        Assert.Equal(App.Ok, env.Run("lock"));

        Assert.Equal(["LockWorkStation"], env.P.Calls);
    }

    [Fact]
    public void Desktop_ToggleDesktop()
    {
        using var env = new TestEnv();

        env.Run("desktop");

        Assert.Equal(["ToggleDesktop"], env.P.Calls);
    }

    [Fact]
    public void ScreensOff_NajpierwCoNajmniejSekunda_PotemEkrany()
    {
        using var env = new TestEnv();

        env.Run("screens-off");

        Assert.Equal(2, env.P.Calls.Count);
        Assert.StartsWith("Wait:", env.P.Calls[0]);
        Assert.Equal("MonitorsOff", env.P.Calls[1]);
        Assert.True(env.P.Waits[0] >= TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Sleep_BezHibernacji()
    {
        using var env = new TestEnv();

        env.Run("sleep");

        Assert.Equal(["Suspend:False"], env.P.Calls);
    }

    [Fact]
    public void Restart_ShutdownWTle()
    {
        using var env = new TestEnv();

        env.Run("restart");

        var start = Assert.Single(env.P.Starts);
        Assert.Equal("shutdown.exe", start.File);
        Assert.Equal("/r /t 0", start.Arguments);
        Assert.True(start.Hidden);
    }

    [Fact]
    public void ZadnaKomendaNieUzywaRundll32()
    {
        using var env = new TestEnv();
        foreach (var k in new[] { "lock", "desktop", "screens-off", "sleep", "restart" })
            env.Run(k);

        Assert.DoesNotContain(env.P.Calls, c => c.Contains("rundll32", StringComparison.OrdinalIgnoreCase));
    }
}
