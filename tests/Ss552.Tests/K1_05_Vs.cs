namespace Ss552.Tests;

[Trait("K", "K1.5")]
public class K1_05_Vs
{
    private const string Devenv = "devenv.exe";

    // Katalog projektu ze spacja - przy okazji sprawdza cytowanie
    private static (TestEnv Env, string Projekt) Przygotuj()
    {
        var env = new TestEnv();
        var projekt = env.MakeDir("Moj Projekt");
        env.WriteConfig(System.Text.Json.JsonSerializer.Serialize(new { project = projekt, visualStudio = Devenv }));
        return (env, projekt);
    }

    private static string Q(string path) => "\"" + path + "\"";

    [Fact]
    public void SlnxPrzedSln()
    {
        var (env, p) = Przygotuj();
        using var _ = env;
        env.MakeFile(p, "A.sln");
        var slnx = env.MakeFile(p, "B.slnx");

        Assert.Equal(App.Ok, env.Run("vs"));

        var start = Assert.Single(env.P.Starts);
        Assert.Equal(Devenv, start.File);
        Assert.Equal(Q(slnx), start.Arguments);
    }

    [Fact]
    public void TylkoSln()
    {
        var (env, p) = Przygotuj();
        using var _ = env;
        var sln = env.MakeFile(p, "X.sln");

        env.Run("vs");

        Assert.Equal(Q(sln), Assert.Single(env.P.Starts).Arguments);
    }

    [Fact]
    public void KilkaSlnx_PierwszyAlfabetycznie_Ostrzezenie()
    {
        var (env, p) = Przygotuj();
        using var _ = env;
        env.MakeFile(p, "b.slnx");
        var a = env.MakeFile(p, "A.slnx");

        env.Run("vs");

        Assert.Equal(Q(a), Assert.Single(env.P.Starts).Arguments);
        Assert.Contains("[WRN]", env.Log);
    }

    [Fact]
    public void BrakRozwiazania_OtwieraFolder()
    {
        var (env, p) = Przygotuj();
        using var _ = env;
        env.MakeFile(p, "notatki.txt");

        env.Run("vs");

        Assert.Equal(Q(p), Assert.Single(env.P.Starts).Arguments);
    }

    [Fact]
    public void OknoZTymRozwiazaniem_Aktywacja()
    {
        var (env, p) = Przygotuj();
        using var _ = env;
        env.MakeFile(p, "ChestTally.slnx");
        env.P.Windows.Add(new WindowInfo(5, "ChestTally - Microsoft Visual Studio", "devenv", 50));

        env.Run("vs");

        Assert.Single(env.P.Activated);
        Assert.Empty(env.P.Starts);
    }

    [Fact]
    public void OknoRozwiazaniaOPodobnejNazwie_NieJestAktywowane()
    {
        var (env, p) = Przygotuj();
        using var _ = env;
        env.MakeFile(p, "ChestTally.slnx");
        env.P.Windows.Add(new WindowInfo(5, "ChestTally.Probki - Microsoft Visual Studio", "devenv", 50));

        env.Run("vs");

        Assert.Empty(env.P.Activated);
        Assert.Single(env.P.Starts);
    }

    [Fact]
    public void ProjektNieIstnieje_Error()
    {
        using var env = new TestEnv(new { project = @"C:\nie\ma\takiego\projektu-ss552" });

        Assert.Equal(App.Error, env.Run("vs"));
        Assert.Empty(env.P.Starts);
    }
}
