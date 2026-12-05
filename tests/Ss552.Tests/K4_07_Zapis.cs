namespace Ss552.Tests;

[Trait("K", "K4.7")]
public sealed class K4_07_Zapis : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Fact]
    public void ProfilZIni_NazwaSs552_UrzadzenieBezZmian()
    {
        Assert.Equal(App.Ok, f.Run());

        var m = f.Main;
        Assert.Equal("SS-552", m.GetProperty("Name").GetString());
        Assert.Equal("N4V25", m.GetProperty("DeviceUUID").GetString());
        Assert.Equal(SdFixture.Model, m.GetProperty("DeviceModel").GetString());
        Assert.Equal(SdFixture.Serial, m.GetProperty("DeviceSerialNumber").GetString());
        // ten sam folder profilu, zadnych nowych profili obok
        Assert.Equal(new[] { SdFixture.OtherId, SdFixture.ProfileId }.Order(),
            Directory.GetDirectories(Path.Combine(f.Sd, "profiles")).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void Pages_TylkoStronaGlowna()
    {
        Assert.Equal(App.Ok, f.Run());

        var p = f.Main.GetProperty("Pages");
        Assert.Equal([SdFixture.ProfileId], p.GetProperty("Pages").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(SdFixture.ProfileId, p.GetProperty("Current").GetString());
    }

    [Fact]
    public void Utf8BezBom_PolaSpozaGeneratoraZostaja()
    {
        Assert.Equal(App.Ok, f.Run());

        var bajty = File.ReadAllBytes(Path.Combine(f.Profile, "manifest.json"));
        Assert.False(bajty is [0xEF, 0xBB, 0xBF, ..], "BOM w manifest.json");
        Assert.Equal("Пользовательские сайты — pole spoza generatora", f.Main.GetProperty("Notatka").GetString());
        Assert.Equal("", f.Main.GetProperty("AppIdentifier").GetString());
        Assert.Equal("1.0", f.Main.GetProperty("Version").GetString());
    }

    [Fact]
    public void PozaFolderemProfilu_BajtWBajt()
    {
        var przed = SdFixture.Snapshot(f.Sd, skip: f.Profile);

        Assert.Equal(App.Ok, f.Run());

        SdFixture.AssertSame(przed, SdFixture.Snapshot(f.Sd, skip: f.Profile)); // ini, SS-551, pluginy
    }

    [Fact]
    public void Bak_StaraStronaIStareObrazy_Nietkniete()
    {
        string[] pliki =
        [
            "manifest.json.A.bak", "manifest.json.B.bak",
            Path.Combine("Images", "YQ2M7PO1L24E9W308K61I9CG063.mbg"),
            Path.Combine("profiles", SdFixture.OldPageId, "manifest.json"),
        ];
        var przed = pliki.ToDictionary(p => p, p => File.ReadAllBytes(Path.Combine(f.Profile, p)));

        Assert.Equal(App.Ok, f.Run());

        SdFixture.AssertSame(przed, pliki.ToDictionary(p => p, p => File.ReadAllBytes(Path.Combine(f.Profile, p))));
    }
}
