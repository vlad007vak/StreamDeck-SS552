namespace Ss552.Tests;

[Trait("K", "K2.2")]
public class K2_02_Output
{
    [Fact]
    public void ZeSluchawek_NaGlosniki_TylkoConsoleIMultimedia()
    {
        using var env = Stanowisko.Env(Stanowisko.Arctis);

        Assert.Equal(App.Ok, env.Run("output"));

        Assert.Equal([(Stanowisko.Gs3, Role.Console), (Stanowisko.Gs3, Role.Multimedia)], env.A.DefaultSets);
    }

    [Fact]
    public void ZGlosnikow_NaSluchawki()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);

        env.Run("output");

        Assert.Equal([(Stanowisko.Arctis, Role.Console), (Stanowisko.Arctis, Role.Multimedia)], env.A.DefaultSets);
    }

    [Fact]
    public void ZInnegoUrzadzenia_NaSluchawki()
    {
        using var env = Stanowisko.Env(Stanowisko.Monitor);

        Assert.Equal(App.Ok, env.Run("output"));

        Assert.Equal([(Stanowisko.Arctis, Role.Console), (Stanowisko.Arctis, Role.Multimedia)], env.A.DefaultSets);
    }

    [Fact]
    public void DwaRazy_Powrot()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);

        env.Run("output");
        Assert.Equal(Stanowisko.Arctis, env.A.GetDefaultId(Flow.Render, Role.Console));
        env.Run("output");

        Assert.Equal(4, env.A.DefaultSets.Count);
        Assert.Equal(Stanowisko.Gs3, env.A.GetDefaultId(Flow.Render, Role.Console));
        Assert.Equal(Stanowisko.Gs3, env.A.GetDefaultId(Flow.Render, Role.Multimedia));
    }

    [Fact]
    public void SluchawkiNieaktywne_Glosniki_IKomunikat()
    {
        using var env = Stanowisko.Env(Stanowisko.Monitor);
        env.A.Render.RemoveAll(d => d.Id == Stanowisko.Arctis);

        Assert.Equal(App.Ok, env.Run("output"));

        Assert.Equal([(Stanowisko.Gs3, Role.Console), (Stanowisko.Gs3, Role.Multimedia)], env.A.DefaultSets);
        Assert.Contains("Arctis", env.Log);
        Assert.Contains("niedostepne", env.Log);
    }

    [Fact]
    public void BrakObuUrzadzen_Blad()
    {
        using var env = Stanowisko.Env(Stanowisko.Monitor);
        env.A.Render.RemoveAll(d => d.Id is Stanowisko.Arctis or Stanowisko.Gs3);

        Assert.Equal(App.Error, env.Run("output"));
        Assert.Empty(env.A.DefaultSets);
    }

    [Fact]
    public void SkrotOutput()
    {
        Assert.Contains(new ShortcutEntry("output", "output"), ShortcutCatalog.Entries);
    }
}
