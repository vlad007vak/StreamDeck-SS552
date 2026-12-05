namespace Ss552.Tests;

[Trait("K", "K4.4")]
public sealed class K4_04_Multimedia : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    [Theory]
    [InlineData("4,2", 1)] // Glowna 5 - play/pause
    [InlineData("0,1", 2)] // Glowna 6 - nastepny
    public void Glowna_Multimedia(string klucz, int actionIdx)
    {
        Assert.Equal(App.Ok, f.Run());

        var a = f.Actions("glowna")[klucz];
        Assert.Equal(ProfileLayoutExpect.Media, a.GetProperty("UUID").GetString());
        Assert.Equal(actionIdx, a.GetProperty("Settings").GetProperty("actionIdx").GetInt32());
    }
}
