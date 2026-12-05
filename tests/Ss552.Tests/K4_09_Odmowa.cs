namespace Ss552.Tests;

[Trait("K", "K4.9")]
public sealed class K4_09_Odmowa : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    // kod != 0, przyczyna w logu, w StreamDock nic nie zmienione
    private void Odmowa(string wLogu)
    {
        var przed = SdFixture.Snapshot(f.Sd);

        Assert.NotEqual(App.Ok, f.Run());

        SdFixture.AssertSame(przed, SdFixture.Snapshot(f.Sd));
        Assert.Contains(wLogu, f.Env.Log);
    }

    [Fact]
    public void DzialaStreamStation()
    {
        f.Env.P.Processes.Add(new ProcInfo(4242, 1, "Redragon Stream Station"));

        Odmowa("Stream Station");
    }

    [Fact]
    public void BrakIni()
    {
        File.Delete(f.Ini);

        Odmowa("StreamDockConfig.ini");
    }

    [Fact]
    public void BrakWpisuN4V25()
    {
        f.WriteIni("");

        Odmowa("N4V25");
    }

    [Fact]
    public void ProfilInnegoUrzadzenia()
    {
        f.WriteIni(SdFixture.N4Section(f.Other)); // wpis N4V25 wskazuje profil SS-551

        Odmowa("SS-551");
    }

    [Fact]
    public void ZepsutyManifest()
    {
        File.WriteAllText(Path.Combine(f.Profile, "manifest.json"), "{ \"Actions\": zepsuty");

        Odmowa("manifest.json");
    }

    [Fact]
    public void BrakFolderuProfilu()
    {
        f.WriteIni(SdFixture.N4Section(Path.Combine(f.Sd, "profiles", "BRAK0000-0000-0000-0000-000000000000.sdProfile")));

        Odmowa("manifest.json");
    }

    [Fact]
    public void ProfilPozaFolderemProfiles()
    {
        var obcy = Path.Combine(f.Env.Dir, "gdzie-indziej", SdFixture.ProfileId);
        SdFixture.Write(Path.Combine(obcy, "manifest.json"), SdFixture.OldManifest("N4V25"));
        f.WriteIni(SdFixture.N4Section(obcy));
        var obcyPrzed = SdFixture.Snapshot(obcy);

        Odmowa("poza");
        SdFixture.AssertSame(obcyPrzed, SdFixture.Snapshot(obcy));
    }
}
