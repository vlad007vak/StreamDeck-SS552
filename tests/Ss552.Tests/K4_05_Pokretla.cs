namespace Ss552.Tests;

[Trait("K", "K4.5")]
public sealed class K4_05_Pokretla : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Theory]
    [InlineData("glowna")]
    [InlineData("gry")]
    [InlineData("system")]
    [InlineData("nauka")]
    [InlineData("kod")]
    public void CzteryPokretla_NaKazdejStronie(string strona)
    {
        Assert.Equal(App.Ok, f.Run());

        var akcje = f.Actions(strona);
        foreach (var (klucz, uuid) in ProfileLayoutExpect.Knobs)
            Assert.Equal(uuid, akcje[klucz].GetProperty("UUID").GetString());
    }
}
