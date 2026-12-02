namespace Ss552.Tests;

[Trait("K", "K1.8")]
public class K1_08_Open
{
    private static (TestEnv Env, string Folder) Przygotuj()
    {
        var env = new TestEnv();
        var folder = env.MakeDir("Semestr 5");
        env.WriteConfig(System.Text.Json.JsonSerializer.Serialize(new
        {
            links = new Dictionary<string, string>
            {
                ["folder"] = folder,
                ["brak"] = Path.Combine(folder, "nie-ma"),
                ["www"] = "https://x.pl/a?b=1&c=2",
                ["ms"] = "ms-settings:apps-volume",
                ["shell"] = "shell:Downloads",
            },
        }));
        return (env, folder);
    }

    [Fact]
    public void FolderIstnieje_Otwarty()
    {
        var (env, folder) = Przygotuj();
        using var _ = env;

        Assert.Equal(App.Ok, env.Run("open", "folder"));

        Assert.Equal([folder], env.P.Opened);
    }

    [Fact]
    public void FolderNieIstnieje_ErrorINicNieOtwarte()
    {
        var (env, _) = Przygotuj();
        using var __ = env;

        Assert.Equal(App.Error, env.Run("open", "brak"));

        Assert.Empty(env.P.Opened);
        Assert.Contains("nie-ma", env.Log);
    }

    [Theory]
    [InlineData("www", "https://x.pl/a?b=1&c=2")]
    [InlineData("ms", "ms-settings:apps-volume")]
    [InlineData("shell", "shell:Downloads")]
    public void AdresyIUri_PrzezShell(string klucz, string cel)
    {
        var (env, _) = Przygotuj();
        using var __ = env;

        Assert.Equal(App.Ok, env.Run("open", klucz));

        Assert.Equal([cel], env.P.Opened);
    }

    [Fact]
    public void Fortnite_UriZSzablonu()
    {
        using var env = new TestEnv();

        env.Run("open", "fortnite");

        Assert.Equal(
            ["com.epicgames.launcher://apps/fn%3A4fe75bbc5a674f4f9b356b5c90567da5%3AFortnite?action=launch&silent=true"],
            env.P.Opened);
    }

    [Fact]
    public void NieznanyKlucz_Usage()
    {
        var (env, _) = Przygotuj();
        using var __ = env;

        Assert.Equal(App.Usage, env.Run("open", "xyz"));
        Assert.Empty(env.P.Opened);
    }
}
