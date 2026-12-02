namespace Ss552.Tests;

[Trait("K", "K1.7")]
public class K1_07_Github
{
    [Theory]
    [InlineData("git@github.com:LED-N/Fortnite-ChestCounter.git", "https://github.com/LED-N/Fortnite-ChestCounter")]
    [InlineData("ssh://git@github.com/u/r.git", "https://github.com/u/r")]
    [InlineData("ssh://git@github.com:2222/u/r.git", "https://github.com/u/r")]
    [InlineData("https://github.com/u/r.git", "https://github.com/u/r")]
    [InlineData("https://github.com/u/r", "https://github.com/u/r")]
    [InlineData("https://user@github.com/u/r/", "https://github.com/u/r")]
    [InlineData("https://user:tok3n@github.com/u/r.git", "https://github.com/u/r")]
    [InlineData("https://gitlab.example.com/grupa/projekt.git", "https://gitlab.example.com/grupa/projekt")]
    [InlineData("http://192.168.1.5:3000/u/r.git", "http://192.168.1.5:3000/u/r")]
    [InlineData("  git@github.com:u/r.git\r\n", "https://github.com/u/r")]
    public void Normalizacja(string remote, string oczekiwane)
    {
        Assert.Equal(oczekiwane, GitRemote.ToWebUrl(remote));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(@"C:\repos\x")]
    [InlineData(@"\\serwer\repo")]
    [InlineData("/home/u/repo")]
    [InlineData("../inne")]
    [InlineData("file:///C:/repos/x")]
    public void NieAdresSieciowy_Null(string? remote)
    {
        Assert.Null(GitRemote.ToWebUrl(remote));
    }

    private static TestEnv Env()
    {
        var env = new TestEnv();
        env.WriteConfig(System.Text.Json.JsonSerializer.Serialize(new { project = env.MakeDir("repo") }));
        return env;
    }

    [Fact]
    public void Komenda_OtwieraAdresZOrigin_GitWTle()
    {
        using var env = Env();
        env.P.RunHiddenHandler = (_, _) => new ProcessResult(0, "git@github.com:u/r.git\n");

        Assert.Equal(App.Ok, env.Run("github"));

        Assert.Equal(["https://github.com/u/r"], env.P.Opened);
        var (file, args, _) = Assert.Single(env.P.Hidden);
        Assert.Equal("git", file);
        Assert.Contains("remote get-url origin", args);
        Assert.Empty(env.P.Starts);
    }

    [Fact]
    public void BrakOrigin_GithubCom()
    {
        using var env = Env();
        env.P.RunHiddenHandler = (_, _) => new ProcessResult(2, "error: No such remote 'origin'");

        Assert.Equal(App.Ok, env.Run("github"));

        Assert.Equal(["https://github.com"], env.P.Opened);
    }

    [Fact]
    public void GitNieDziala_GithubCom()
    {
        using var env = Env();
        env.P.RunHiddenHandler = (_, _) => throw new System.ComponentModel.Win32Exception("brak git");

        Assert.Equal(App.Ok, env.Run("github"));

        Assert.Equal(["https://github.com"], env.P.Opened);
    }
}
