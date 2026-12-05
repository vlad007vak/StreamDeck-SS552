namespace Ss552.Tests;

[Trait("K", "K4.10")]
public sealed class K4_10_Cli
{
    [Fact]
    public void Profile_WielkoscLiterBezZnaczenia()
    {
        using var f = new SdFixture();

        Assert.Equal(App.Ok, f.Env.Run("PROFILE", f.Sd));
        Assert.Equal(App.Ok, f.Env.Run("Profile", f.Sd));
    }

    [Fact]
    public void Profile_BezFolderu_Usage()
    {
        using var env = new TestEnv();

        Assert.Equal(App.Usage, env.Run("profile"));
        Assert.Contains("profile <folder StreamDock>", env.Log);
    }
}
