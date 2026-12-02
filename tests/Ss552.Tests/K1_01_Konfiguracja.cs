namespace Ss552.Tests;

[Trait("K", "K1.1")]
public class K1_01_Konfiguracja
{
    [Fact]
    public void BrakPliku_TworzyPlikZSzablonuZKomentarzami()
    {
        using var env = new TestEnv();

        var cfg = ConfigLoader.Load(env.Paths.ConfigFile);

        Assert.True(File.Exists(env.Paths.ConfigFile));
        Assert.Contains("//", File.ReadAllText(env.Paths.ConfigFile));
        Assert.Equal(@"C:\Projects\Fortnite-ChestCounter", cfg.Project);
        Assert.Equal(@"C:\Studia\Semestr 5", cfg.Links["semestr"]);
        Assert.Equal("Telegram", cfg.Apps["telegram"].Process);
        Assert.Equal("--processStart Discord.exe", cfg.Apps["discord"].Arguments);
        Assert.Equal(2, cfg.Audio.StepPercent);
        Assert.Equal("Arctis Nova 7 Gen 2", cfg.Audio.Headphones);
    }

    [Fact]
    public void PoprawnyPlik_KomentarzeIPrzecinkiKoncowe()
    {
        var cfg = ConfigLoader.Parse("""
            {
              // komentarz liniowy
              "project": "D:\\Kod\\X", /* komentarz blokowy */
              "audio": { "stepPercent": 5, },
            }
            """);

        Assert.Equal(@"D:\Kod\X", cfg.Project);
        Assert.Equal(5, cfg.Audio.StepPercent);
    }

    [Fact]
    public void ZmienneSrodowiskoweRozwiniete_ResztaWpisuZSzablonu()
    {
        var cfg = ConfigLoader.Parse("""
            { "project": "%APPDATA%\\X", "apps": { "telegram": { "path": "%APPDATA%\\T.exe" } } }
            """);
        var appdata = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        Assert.Equal(Path.Combine(appdata, "X"), cfg.Project);
        Assert.Equal(Path.Combine(appdata, "T.exe"), cfg.Apps["telegram"].Path);
        Assert.Equal("Telegram", cfg.Apps["telegram"].Process);
    }

    [Fact]
    public void SzablonowaSciezkaZeZmienna_Rozwinieta()
    {
        var cfg = ConfigLoader.Parse("{}");
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        Assert.Equal(Path.Combine(local, @"Discord\Update.exe"), cfg.Apps["discord"].Path);
        Assert.DoesNotContain('%', cfg.ClaudeCode);
    }

    [Fact]
    public void AdresZProcentami_BezZmian()
    {
        var cfg = ConfigLoader.Parse("{}");

        Assert.Equal(
            "com.epicgames.launcher://apps/fn%3A4fe75bbc5a674f4f9b356b5c90567da5%3AFortnite?action=launch&silent=true",
            cfg.Links["fortnite"]);
    }

    [Fact]
    public void CzesciowyPlik_ResztaZSzablonu()
    {
        var cfg = ConfigLoader.Parse("""{ "project": "C:\\Y" }""");

        Assert.Equal(@"C:\Y", cfg.Project);
        Assert.Equal("https://mail.google.com", cfg.Links["gmail"]);
        Assert.True(cfg.Apps.ContainsKey("ssms"));
        Assert.Equal("Sound Blaster GS3", cfg.Audio.Speakers);
    }

    [Fact]
    public void KluczeBezWielkosciLiter_BezDuplikatow()
    {
        var template = ConfigLoader.Parse("{}");
        var cfg = ConfigLoader.Parse("""{ "Project": "C:\\Z", "links": { "GMAIL": "https://x.pl" } }""");

        Assert.Equal(@"C:\Z", cfg.Project);
        Assert.Equal("https://x.pl", cfg.Links["gmail"]);
        Assert.Equal(template.Links.Count, cfg.Links.Count);
    }

    [Fact]
    public void NowyWpisUzytkownika_Dodany()
    {
        var cfg = ConfigLoader.Parse("""{ "links": { "moje": "https://moje.pl" } }""");

        Assert.Equal("https://moje.pl", cfg.Links["moje"]);
        Assert.Equal("https://mail.google.com", cfg.Links["gmail"]);
    }
}
