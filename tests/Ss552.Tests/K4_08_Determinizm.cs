using System.Text.RegularExpressions;

namespace Ss552.Tests;

[Trait("K", "K4.8")]
public sealed class K4_08_Determinizm : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Fact]
    public void DwaUruchomienia_IdentycznePliki()
    {
        Assert.Equal(App.Ok, f.Run());
        var pierwszy = SdFixture.Snapshot(f.Profile);

        Assert.Equal(App.Ok, f.Run());

        SdFixture.AssertSame(pierwszy, SdFixture.Snapshot(f.Profile));
    }

    [Fact]
    public void InnyKatalog_TeSameAkcjeIId()
    {
        using var drugi = new SdFixture();
        Assert.Equal(App.Ok, f.Run());
        Assert.Equal(App.Ok, drugi.Run());

        foreach (var s in ProfileLayoutExpect.PageNames)
            Assert.Equal(f.Page(s).GetProperty("Actions").GetRawText(), drugi.Page(s).GetProperty("Actions").GetRawText());
    }

    [Fact]
    public void IdAkcji_UnikalneWFormacieStreamStation()
    {
        Assert.Equal(App.Ok, f.Run());

        var id = ProfileLayoutExpect.PageNames.SelectMany(s => f.Actions(s).Values)
            .Select(a => a.GetProperty("ActionID").GetString()!).ToList();
        Assert.Equal(id.Count, id.Distinct().Count());
        Assert.All(id, x => Assert.Matches(new Regex(@"^[a-z0-9]{8}-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{4}-[a-z0-9]{12}$"), x));
    }
}
