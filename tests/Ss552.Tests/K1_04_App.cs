namespace Ss552.Tests;

[Trait("K", "K1.4")]
public class K1_04_App
{
    [Fact]
    public void WidoczneOkno_Aktywacja_BezUruchamiania()
    {
        using var env = new TestEnv();
        env.P.Windows.Add(new WindowInfo(1, "Telegram", "Telegram", 10));

        Assert.Equal(App.Ok, env.Run("app", "telegram"));

        Assert.Single(env.P.Activated);
        Assert.Empty(env.P.Starts);
    }

    [Fact]
    public void NazwaProcesuBezWielkosciLiter()
    {
        using var env = new TestEnv();
        env.P.Windows.Add(new WindowInfo(1, "Telegram", "telegram", 10));

        env.Run("app", "telegram");

        Assert.Single(env.P.Activated);
    }

    [Fact]
    public void BrakOkna_UruchamiaCelZArgumentami()
    {
        using var env = new TestEnv();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(App.Ok, env.Run("app", "discord"));

        var start = Assert.Single(env.P.Starts);
        Assert.Equal(Path.Combine(local, @"Discord\Update.exe"), start.File);
        Assert.Equal("--processStart Discord.exe", start.Arguments);
        Assert.True(start.UseShell);
        Assert.Empty(env.P.Activated);
    }

    [Fact]
    public void OknoInnegoProcesu_Uruchomienie()
    {
        using var env = new TestEnv();
        env.P.Windows.Add(new WindowInfo(1, "#ogolne - Discord", "Discord", 11));

        env.Run("app", "telegram");

        Assert.Empty(env.P.Activated);
        Assert.Single(env.P.Starts);
    }

    [Fact]
    public void AplikacjaMsix_PrzezShell()
    {
        using var env = new TestEnv();

        env.Run("app", "claude");

        var start = Assert.Single(env.P.Starts);
        Assert.Equal(@"shell:AppsFolder\Claude_pzs8sxrjxfjjc!Claude", start.File);
        Assert.True(start.UseShell);
    }

    [Fact]
    public void BladUruchomienia_KodErrorILog()
    {
        using var env = new TestEnv();
        env.P.StartThrows = new System.ComponentModel.Win32Exception("nie ma pliku");

        Assert.Equal(App.Error, env.Run("app", "ssms"));
        Assert.Contains("nie ma pliku", env.Log);
    }
}
