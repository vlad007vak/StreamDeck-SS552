using System.Text.Json;

namespace Ss552.Tests;

/// <summary>app-* i vs: okno na pierwszym planie -> zwin; w tle -> na wierzch; brak -> start (D67).</summary>
[Trait("K", "K8.9")]
public class K8_09_Zwijanie
{
    // nazwa w konfigu -> proces z szablonu
    public static TheoryData<string, string> Aplikacje() => new()
    {
        { "claude", "claude" },
        { "telegram", "Telegram" },
        { "steam", "steamwebhelper" },
        { "epic", "EpicGamesLauncher" },
        { "discord", "Discord" },
        { "ssms", "Ssms" },
        { "taskmgr", "Taskmgr" },
    };

    [Theory]
    [MemberData(nameof(Aplikacje))]
    public void NaPierwszymPlanie_Minimize_BezActivateIStart(string nazwa, string proces)
    {
        using var env = new TestEnv();
        var okno = new WindowInfo(7, nazwa + " okno", proces, 4321);
        env.P.Windows.Add(okno);
        env.P.ForegroundPid = 4321;

        Assert.Equal(App.Ok, env.Run("app", nazwa));

        Assert.Equal([okno], env.P.Minimized);
        Assert.Empty(env.P.Activated);
        Assert.Empty(env.P.Starts);
    }

    [Theory]
    [MemberData(nameof(Aplikacje))]
    public void WTle_Activate_BezMinimize(string nazwa, string proces)
    {
        using var env = new TestEnv();
        var okno = new WindowInfo(7, nazwa + " okno", proces, 4321);
        env.P.Windows.Add(okno);
        env.P.ForegroundPid = 999;

        Assert.Equal(App.Ok, env.Run("app", nazwa));

        Assert.Equal([okno], env.P.Activated);
        Assert.Empty(env.P.Minimized);
        Assert.Empty(env.P.Starts);
    }

    [Theory]
    [MemberData(nameof(Aplikacje))]
    public void BrakOkna_Start_NawetGdyPidSieZgadza(string nazwa, string proces)
    {
        using var env = new TestEnv();
        env.P.ForegroundPid = 4321;
        env.P.Processes.Add(new ProcInfo(4321, 1, proces));

        Assert.Equal(App.Ok, env.Run("app", nazwa));

        Assert.Single(env.P.Starts);
        Assert.Empty(env.P.Minimized);
        Assert.Empty(env.P.Activated);
    }

    private static (TestEnv Env, WindowInfo Okno) Vs()
    {
        var env = new TestEnv();
        var projekt = env.MakeDir("ChestTally");
        env.WriteConfig(JsonSerializer.Serialize(new { project = projekt, visualStudio = "devenv.exe" }));
        env.MakeFile(projekt, "ChestTally.slnx");
        var okno = new WindowInfo(5, "ChestTally - Microsoft Visual Studio", "devenv", 50);
        env.P.Windows.Add(new WindowInfo(6, "Inne - Microsoft Visual Studio", "devenv", 60));
        env.P.Windows.Add(okno);
        return (env, okno);
    }

    [Fact]
    public void Vs_NaPierwszymPlanie_Minimize()
    {
        var (env, okno) = Vs();
        using var _ = env;
        env.P.ForegroundPid = 50;

        Assert.Equal(App.Ok, env.Run("vs"));

        Assert.Equal([okno], env.P.Minimized);
        Assert.Empty(env.P.Activated);
        Assert.Empty(env.P.Starts);
    }

    [Fact]
    public void Vs_InneDevenvNaPierwszymPlanie_ActivateWlasciwego()
    {
        var (env, okno) = Vs();
        using var _ = env;
        env.P.ForegroundPid = 60;

        Assert.Equal(App.Ok, env.Run("vs"));

        Assert.Equal([okno], env.P.Activated);
        Assert.Empty(env.P.Minimized);
        Assert.Empty(env.P.Starts);
    }
}
