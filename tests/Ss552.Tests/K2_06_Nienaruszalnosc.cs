namespace Ss552.Tests;

[Trait("K", "K2.6")]
public class K2_06_Nienaruszalnosc
{
    [Theory]
    [InlineData(Stanowisko.Arctis)]
    [InlineData(Stanowisko.Gs3)]
    [InlineData(Stanowisko.Monitor)]
    public void ZadnaKomenda_NieUstawiaRoliCommunications(string domyslne)
    {
        using var env = Stanowisko.Env(domyslne);
        env.Proces(600, "Discord");
        env.Proces(700, "Spotify");
        env.P.ForegroundPid = 700;
        env.A.AddSession("d", 600, Stanowisko.Arctis, 0.5f).AddSession("s", 700, Stanowisko.Gs3, 0.5f);

        string[][] komendy =
        [
            ["output"], ["output"], ["mic"], ["volume", "master", "+1"], ["volume", "spotify", "-1"],
            ["volume", "discord", "+1"], ["volume", "foreground", "+1"], ["mute", "master"], ["mute", "discord"],
            ["mute", "foreground"], ["mute", "spotify"],
        ];
        foreach (var k in komendy) env.Run(k);

        Assert.NotEmpty(env.A.Writes);
        Assert.DoesNotContain(env.A.DefaultSets, s => s.Role == Role.Communications);
        Assert.Equal(domyslne, env.A.GetDefaultId(Flow.Render, Role.Communications));
    }
}
