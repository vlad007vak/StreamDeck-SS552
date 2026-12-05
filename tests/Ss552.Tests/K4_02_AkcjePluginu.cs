using System.Text.Json;

namespace Ss552.Tests;

[Trait("K", "K4.2")]
public sealed class K4_02_AkcjePluginu : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    private IEnumerable<string> UuidWProfilu() =>
        ProfileLayoutExpect.PageNames.SelectMany(s => f.Actions(s).Values).Select(a => a.GetProperty("UUID").GetString()!);

    [Fact]
    public void KazdaAkcjaPluginu_IstniejeWManifesciePluginu()
    {
        var folder = Path.Combine(f.Env.Dir, "plugin");
        PluginManifest.Write(folder);
        var wManifescie = JsonDocument.Parse(File.ReadAllText(Path.Combine(folder, PluginManifest.FileName))).RootElement
            .GetProperty("Actions").EnumerateArray().Select(a => a.GetProperty("UUID").GetString()).ToHashSet();

        Assert.Equal(App.Ok, f.Run());

        var pluginu = UuidWProfilu().Where(u => u.StartsWith(PluginActions.Prefix, StringComparison.Ordinal)).ToList();
        Assert.NotEmpty(pluginu);
        Assert.All(pluginu, u => Assert.Contains(u, wManifescie));
    }

    [Theory]
    [InlineData("sleep")]
    [InlineData("restart")]
    [InlineData("git-pull")]
    public void NiebezpieczneKomendy_NieWProfilu(string nazwa)
    {
        Assert.Equal(App.Ok, f.Run());

        Assert.DoesNotContain(PluginActions.Prefix + nazwa, UuidWProfilu());
    }
}
