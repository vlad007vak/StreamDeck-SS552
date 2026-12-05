using System.Text.RegularExpressions;

namespace Ss552.Tests;

[Trait("K", "K4.1")]
public sealed class K4_01_Mapa : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Theory]
    [InlineData("glowna")]
    [InlineData("gry")]
    [InlineData("system")]
    [InlineData("nauka")]
    [InlineData("kod")]
    public void Strona_DokladnieUkladZeSpec(string strona)
    {
        Assert.Equal(App.Ok, f.Run());

        var oczekiwane = ProfileLayoutExpect.Buttons[strona].Concat(ProfileLayoutExpect.Knobs)
            .OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value}");
        var jest = f.Actions(strona).OrderBy(p => p.Key).Select(p => $"{p.Key} {p.Value.GetProperty("UUID").GetString()}");
        Assert.Equal(oczekiwane, jest);
    }

    [Theory]
    [InlineData("gry", "3,2")]    // Gry 4 - czesc 7
    [InlineData("gry", "4,2")]    // Gry 5 - czesc 9
    [InlineData("system", "3,2")] // System 4 - czesc 6
    [InlineData("system", "2,1")] // System 8 - czesc 8
    [InlineData("nauka", "4,2")]  // Nauka 5-8 - odlozone
    [InlineData("nauka", "0,1")]
    [InlineData("nauka", "1,1")]
    [InlineData("nauka", "2,1")]
    public void MiejscaPozniejszychCzesci_Puste(string strona, string klucz)
    {
        Assert.Equal(App.Ok, f.Run());

        Assert.False(f.Actions(strona).ContainsKey(klucz), $"{strona} {klucz} powinno byc puste");
    }

    [Theory]
    [InlineData("gry")]
    [InlineData("system")]
    [InlineData("nauka")]
    [InlineData("kod")]
    public void Wstecz_Na41_ZPustymProfileUuid(string strona)
    {
        Assert.Equal(App.Ok, f.Run());

        var a = f.Actions(strona)["4,1"];
        Assert.Equal(ProfileLayoutExpect.Back, a.GetProperty("UUID").GetString());
        Assert.Equal("", a.GetProperty("Settings").GetProperty("ProfileUUID").GetString());
    }

    [Fact]
    public void Foldery_WskazujaCzteryRozneIstniejacePodprofile()
    {
        Assert.Equal(App.Ok, f.Run());

        var foldery = new[] { "gry", "system", "nauka", "kod" }.Select(f.PageDir).ToList();
        Assert.Equal(4, foldery.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        Assert.All(foldery, d => Assert.True(File.Exists(Path.Combine(d, "manifest.json")), "brak podprofilu " + d));
        Assert.All(foldery, d => Assert.Matches(new Regex(@"^[A-Z0-9]{8}-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{4}-[A-Z0-9]{12}\.sdProfile$"), Path.GetFileName(d)));
    }

    [Theory]
    [InlineData("gry")]
    [InlineData("system")]
    [InlineData("nauka")]
    [InlineData("kod")]
    public void Podprofil_UrzadzenieProfiluGlownego(string strona)
    {
        Assert.Equal(App.Ok, f.Run());

        var p = f.Page(strona);
        Assert.Equal("N4V25", p.GetProperty("DeviceUUID").GetString());
        Assert.Equal(SdFixture.Model, p.GetProperty("DeviceModel").GetString());
    }
}
