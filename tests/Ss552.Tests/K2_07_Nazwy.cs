namespace Ss552.Tests;

[Trait("K", "K2.7")]
public class K2_07_Nazwy
{
    private static readonly AudioDevice Gs3 = new("1", "Speakers (Sound Blaster GS3)");
    private static readonly AudioDevice Realtek = new("2", "Speakers (2- Realtek(R) Audio)");
    private static readonly AudioDevice Arctis = new("3", "Headphones (Arctis Nova 7 Gen 2)");

    [Theory]
    [InlineData("Sound Blaster GS3")]
    [InlineData("sound blaster gs3")]
    [InlineData("GS3")]
    public void Fragment_BezWielkosciLiter(string fragment)
    {
        Assert.Equal(Gs3, AudioDevices.Find([Realtek, Gs3, Arctis], fragment));
    }

    [Fact]
    public void BrakDopasowania_Null()
    {
        Assert.Null(AudioDevices.Find([Realtek, Arctis], "Sound Blaster GS3"));
    }

    [Fact]
    public void PustyFragment_Null()
    {
        Assert.Null(AudioDevices.Find([Realtek, Gs3], " "));
    }

    [Fact]
    public void DwaPasujace_BladZNazwami()
    {
        var e = Assert.ThrowsAny<Exception>(() => AudioDevices.Find([Realtek, Gs3, Arctis], "Speakers"));

        Assert.Contains("Sound Blaster GS3", e.Message);
        Assert.Contains("Realtek", e.Message);
    }

    [Fact]
    public void Niejednoznacznosc_WKomendzie_BladILog_NicNieZmienione()
    {
        using var env = Stanowisko.Env(Stanowisko.Arctis);
        env.WriteConfig("""{ "audio": { "speakers": "Speakers" } }""");

        Assert.Equal(App.Error, env.Run("output"));

        Assert.Empty(env.A.Writes);
        Assert.Contains("fifine", env.Log);
        Assert.Contains("Sound Blaster", env.Log);
    }

    [Fact]
    public void Diag_UrzadzeniaRoleISesje()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.Proces(700, "Spotify");
        env.A.AddSession("s", 700, Stanowisko.Gs3, 0.42f);

        Assert.Equal(App.Ok, env.Run("diag"));

        var diag = File.ReadAllText(env.Paths.DiagFile);
        Assert.Contains("Headphones (Arctis Nova 7 Gen 2)", diag);
        Assert.Contains("Microphone (fifine Microphone)", diag);
        Assert.Contains("Spotify", diag);
        Assert.Contains("42", diag);
    }
}
