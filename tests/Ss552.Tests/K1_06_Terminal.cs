namespace Ss552.Tests;

[Trait("K", "K1.6")]
public class K1_06_Terminal
{
    private static (TestEnv Env, string D) Przygotuj(string claudeCode = @"C:\Tools\claude.exe")
    {
        var env = new TestEnv();
        var projekt = env.MakeDir("Semestr 5");
        env.WriteConfig(System.Text.Json.JsonSerializer.Serialize(new { project = projekt, terminal = "wt.exe", claudeCode }));
        return (env, "-d \"" + projekt + "\"");
    }

    private static StartSpec Uruchom(string komenda, out TestEnv env, out string d, string claudeCode = @"C:\Tools\claude.exe")
    {
        (env, d) = Przygotuj(claudeCode);
        Assert.Equal(App.Ok, env.Run(komenda));
        var start = Assert.Single(env.P.Starts);
        Assert.Equal("wt.exe", start.File);
        return start;
    }

    [Fact]
    public void Terminal()
    {
        var s = Uruchom("terminal", out var env, out var d);
        using var _ = env;
        Assert.Equal(d, s.Arguments);
    }

    [Fact]
    public void GitStatus_FetchIStatus()
    {
        var s = Uruchom("git-status", out var env, out var d);
        using var _ = env;
        Assert.Equal(d + " cmd /k \"git fetch && git status\"", s.Arguments);
    }

    [Fact]
    public void GitPull_TylkoFfOnly()
    {
        var s = Uruchom("git-pull", out var env, out var d);
        using var _ = env;
        Assert.Equal(d + " cmd /k \"git pull --ff-only\"", s.Arguments);
    }

    [Fact]
    public void BuildTest()
    {
        var s = Uruchom("build-test", out var env, out var d);
        using var _ = env;
        Assert.Equal(d + " cmd /k \"dotnet build && dotnet test\"", s.Arguments);
    }

    [Fact]
    public void ClaudeCode_SciezkaZKonfigu()
    {
        var s = Uruchom("claude-code", out var env, out var d);
        using var _ = env;
        Assert.Equal(d + @" C:\Tools\claude.exe", s.Arguments);
    }

    [Fact]
    public void ClaudeCode_SciezkaZeSpacja_WCudzyslowie()
    {
        var s = Uruchom("claude-code", out var env, out var d, @"C:\Program Files\Claude\claude.exe");
        using var _ = env;
        Assert.Equal(d + " \"C:\\Program Files\\Claude\\claude.exe\"", s.Arguments);
    }

    [Theory]
    [InlineData(@"C:\X", @"C:\X")]
    [InlineData(@"C:\Studia\Semestr 5", "\"C:\\Studia\\Semestr 5\"")]
    [InlineData(@"C:\A B\", "\"C:\\A B\\\\\"")]
    [InlineData("", "\"\"")]
    [InlineData("a\"b c", "\"a\\\"b c\"")]
    public void Quote_ZasadyCommandLineToArgvW(string arg, string oczekiwane)
    {
        Assert.Equal(oczekiwane, Cmd.Quote(arg));
    }
}
