namespace Ss552.Tests;

[Trait("K", "K1.2")]
public class K1_02_KonfiguracjaBledy
{
    [Fact]
    public void BlednyJson_BladZLinia_KodUsage_PlikNietkniety()
    {
        using var env = new TestEnv();
        const string zly = "{\n  \"project\": \"C:\\\\X\"\n  \"terminal\": \"wt.exe\"\n}";
        env.WriteConfig(zly);
        var przed = File.ReadAllBytes(env.Paths.ConfigFile);

        var kod = env.Run("terminal");

        Assert.Equal(App.Usage, kod);
        Assert.Contains("linia 3", env.Log);
        Assert.Equal(przed, File.ReadAllBytes(env.Paths.ConfigFile));
        Assert.Empty(env.P.Starts);
    }

    [Fact]
    public void BlednyJson_WyjatekKonfiguracjiZLinia()
    {
        var e = Assert.Throws<ConfigException>(() => ConfigLoader.Parse("{\n\n  \"project\": ,\n}"));

        Assert.Contains("linia 3", e.Message);
    }

    [Fact]
    public void ZlyTyp_BladZNazwaKlucza()
    {
        var e = Assert.Throws<ConfigException>(() => ConfigLoader.Parse("""{ "audio": { "stepPercent": "dwa" } }"""));

        Assert.Contains("stepPercent", e.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void PustyPlik_Blad()
    {
        Assert.Throws<ConfigException>(() => ConfigLoader.Parse(""));
    }

    [Fact]
    public void NieObiekt_Blad()
    {
        Assert.Throws<ConfigException>(() => ConfigLoader.Parse("[1, 2]"));
    }

    [Fact]
    public void BrakKlucza_WartoscZSzablonu()
    {
        var cfg = ConfigLoader.Parse("{}");

        Assert.Equal(@"C:\Projects\Fortnite-ChestCounter", cfg.Project);
        Assert.Equal("wt.exe", cfg.Terminal);
    }

    [Fact]
    public void IstniejacyPlik_NieJestNadpisywany()
    {
        using var env = new TestEnv(new { project = @"C:\Moj" });
        var przed = File.ReadAllText(env.Paths.ConfigFile);

        var cfg = ConfigLoader.Load(env.Paths.ConfigFile);

        Assert.Equal(@"C:\Moj", cfg.Project);
        Assert.Equal(przed, File.ReadAllText(env.Paths.ConfigFile));
    }
}
