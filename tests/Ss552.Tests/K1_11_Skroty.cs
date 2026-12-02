using System.Text.RegularExpressions;

namespace Ss552.Tests;

[Trait("K", "K1.11")]
public class K1_11_Skroty
{
    // Komendy czesci 1 z SPEC §4 (nazwa skrotu -> argumenty)
    public static TheoryData<string, string> Czesc1 => new()
    {
        { "app-claude", "app claude" }, { "app-telegram", "app telegram" }, { "app-steam", "app steam" },
        { "app-epic", "app epic" }, { "app-discord", "app discord" }, { "app-ssms", "app ssms" },
        { "app-taskmgr", "app taskmgr" },
        { "open-semestr", "open semestr" }, { "open-projekty", "open projekty" }, { "open-pobrane", "open pobrane" },
        { "open-mikser", "open mikser" }, { "open-ustawienia", "open ustawienia" }, { "open-poczta", "open poczta" },
        { "open-usos", "open usos" }, { "open-gmail", "open gmail" }, { "open-cs2", "open cs2" },
        { "open-fortnite", "open fortnite" },
        { "vs", "vs" }, { "vscode", "vscode" }, { "terminal", "terminal" }, { "claude-code", "claude-code" },
        { "git-status", "git-status" }, { "git-pull", "git-pull" }, { "github", "github" }, { "build-test", "build-test" },
        { "lock", "lock" }, { "desktop", "desktop" }, { "screens-off", "screens-off" }, { "sleep", "sleep" },
        { "restart", "restart" },
    };

    [Theory]
    [MemberData(nameof(Czesc1))]
    public void KatalogZawieraKomendeCzesci1(string nazwa, string argumenty)
    {
        var wpis = Assert.Single(ShortcutCatalog.Entries, e => e.Name == nazwa);
        Assert.Equal(argumenty, wpis.Arguments);
    }

    [Fact]
    public void NazwyLacinskieBezSpacji_Unikalne()
    {
        var nazwy = ShortcutCatalog.Entries.Select(e => e.Name).ToList();

        Assert.All(nazwy, n => Assert.Matches(new Regex("^[a-z0-9-]+$"), n));
        Assert.Equal(nazwy.Count, nazwy.Distinct().Count());
    }

    [Fact]
    public void KazdySkrotToDzialajacaKomenda()
    {
        using var env = new TestEnv();
        env.WriteConfig(System.Text.Json.JsonSerializer.Serialize(new
        {
            project = env.MakeDir("projekt"),
            links = new Dictionary<string, string> { ["semestr"] = env.MakeDir("sem"), ["projekty"] = env.MakeDir("proj") },
        }));

        foreach (var e in ShortcutCatalog.Entries)
            Assert.True(env.Run(e.Arguments.Split(' ')) != App.Usage, "skrot " + e.Name);
    }

    [Fact]
    public void Komenda_SkrotDlaKazdegoWpisu_CelToExe()
    {
        using var env = new TestEnv();

        Assert.Equal(App.Ok, env.Run("shortcuts"));

        Assert.Equal(ShortcutCatalog.Entries.Count, env.P.Shortcuts.Count);
        Assert.All(env.P.Shortcuts, s =>
        {
            Assert.Equal(TestEnv.ExePath, s.Target);
            Assert.Equal(env.Paths.ShortcutsDir, Path.GetDirectoryName(s.Path));
            Assert.EndsWith(".lnk", s.Path);
        });
        var telegram = Assert.Single(env.P.Shortcuts, s => Path.GetFileName(s.Path) == "app-telegram.lnk");
        Assert.Equal("app telegram", telegram.Arguments);
    }

    [Fact]
    public void ObcePlikiWFolderzeSkrotow_Nietkniete()
    {
        using var env = new TestEnv();
        Directory.CreateDirectory(env.Paths.ShortcutsDir);
        var obcy = Path.Combine(env.Paths.ShortcutsDir, "obcy.lnk");
        File.WriteAllText(obcy, "moje");

        env.Run("shortcuts");

        Assert.Equal("moje", File.ReadAllText(obcy));
    }
}
