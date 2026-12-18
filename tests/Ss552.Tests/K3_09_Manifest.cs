using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ss552.Tests;

[Trait("K", "K3.9")]
public sealed class K3_09_Manifest : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "ss552-manifest-" + Guid.NewGuid().ToString("N"));
    private string Folder => Path.Combine(root, "local.ss552.sdPlugin");

    public void Dispose()
    {
        try { Directory.Delete(root, recursive: true); } catch (IOException) { }
    }

    private JsonElement Manifest()
    {
        Directory.CreateDirectory(root);
        PluginManifest.Write(Folder);
        return JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, PluginManifest.FileName))).RootElement;
    }

    private static List<JsonElement> Akcje(JsonElement m) => [.. m.GetProperty("Actions").EnumerateArray()];

    private static string Uuid(JsonElement a) => a.GetProperty("UUID").GetString()!;

    private static string[] Kontrolery(JsonElement a) =>
        [.. a.GetProperty("Controllers").EnumerateArray().Select(c => c.GetString()!)];

    [Fact]
    public void Naglowek_ExeISdk()
    {
        var m = Manifest();

        Assert.Equal("ss552.exe", m.GetProperty("CodePathWin").GetString());
        Assert.Equal("ss552.exe", m.GetProperty("CodePath").GetString());
        Assert.Equal(1, m.GetProperty("SDKVersion").GetInt32());
        Assert.Equal("SS-552", m.GetProperty("Category").GetString());
    }

    [Fact]
    public void KazdyWpisKatalogu_AkcjaKeypad()
    {
        var akcje = Akcje(Manifest()).ToDictionary(Uuid);

        foreach (var e in ShortcutCatalog.Entries)
        {
            var a = akcje[PluginActions.Prefix + e.Name];
            Assert.Equal(["Keypad"], Kontrolery(a));
            Assert.Equal("SS-552: " + e.Arguments, a.GetProperty("Name").GetString());
        }
    }

    [Fact]
    public void CzteryPokretla_AkcjeKnob()
    {
        var akcje = Akcje(Manifest()).ToDictionary(Uuid);

        foreach (var cel in PluginActions.KnobTargets)
            Assert.Equal(["Knob"], Kontrolery(akcje[PluginActions.Prefix + "knob-" + cel]));
    }

    [Fact]
    public void UuidUnikalne_TylkoKatalogIPokretla_PoprawnyFormat()
    {
        var uuid = Akcje(Manifest()).Select(Uuid).ToList();

        Assert.Equal(uuid.Count, uuid.Distinct().Count());
        Assert.Equal(ShortcutCatalog.Entries.Count + 6, uuid.Count); // + power (czesc 6, SPEC 6.8), bateria (czesc 8, SPEC 8.8)
        Assert.All(uuid, u => Assert.Matches(new Regex(@"^local\.ss552\.[a-z0-9-]+$"), u));
    }

    [Fact]
    public void WszystkieIkonyIstnieja()
    {
        var m = Manifest();
        var sciezki = new List<string> { m.GetProperty("Icon").GetString()!, m.GetProperty("CategoryIcon").GetString()! };
        foreach (var a in Akcje(m))
        {
            sciezki.Add(a.GetProperty("Icon").GetString()!);
            sciezki.AddRange(a.GetProperty("States").EnumerateArray().Select(s => s.GetProperty("Image").GetString()!));
        }

        Assert.All(sciezki.Distinct(), s => Assert.True(File.Exists(Path.Combine(Folder, s)), "brak " + s));
    }

    [Fact]
    public void TylkoFolderDocelowy_DrugiZapisNadpisuje()
    {
        Manifest();
        PluginManifest.Write(Folder);

        Assert.Equal([Folder], Directory.GetFileSystemEntries(root));
        Assert.Equal(
            new[] { PluginManifest.Icon, PluginManifest.FileName }.Order(),
            Directory.GetFiles(Folder).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void Cli_PluginManifest()
    {
        using var env = new TestEnv();
        var folder = Path.Combine(env.Dir, "plugin");

        Assert.Equal(App.Ok, env.Run("plugin-manifest", folder));
        Assert.True(File.Exists(Path.Combine(folder, PluginManifest.FileName)));
        Assert.Equal(App.Usage, env.Run("plugin-manifest"));
    }
}
