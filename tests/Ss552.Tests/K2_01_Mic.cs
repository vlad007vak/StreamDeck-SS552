namespace Ss552.Tests;

[Trait("K", "K2.1")]
public class K2_01_Mic
{
    [Fact]
    public void Fifine_NieDomyslny_Wyciszony()
    {
        using var env = Stanowisko.Env(); // domyslny mikrofon = Arctis

        Assert.Equal(App.Ok, env.Run("mic"));

        Assert.Equal(["SetMute:c-fifine:True"], env.A.Writes);
    }

    [Fact]
    public void Przelacznik_OdwracaStan()
    {
        using var env = Stanowisko.Env();

        env.Run("mic");
        env.Run("mic");

        Assert.Equal(["SetMute:c-fifine:True", "SetMute:c-fifine:False"], env.A.Writes);
    }

    [Fact]
    public void BrakUrzadzenia_BladINicNieWyciszone()
    {
        using var env = Stanowisko.Env();
        env.A.Capture.RemoveAll(d => d.Id == Stanowisko.MicFifine);

        Assert.Equal(App.Error, env.Run("mic"));

        Assert.Empty(env.A.Writes);
        Assert.Contains("fifine", env.Log, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void WyjscieFifine_NieJestMikrofonem()
    {
        // "Speakers (fifine Microphone)" tez zawiera fragment, ale to wyjscie
        using var env = Stanowisko.Env();

        Assert.Equal(App.Ok, env.Run("mic"));

        Assert.NotEmpty(env.A.Writes);
        Assert.DoesNotContain(env.A.Writes, w => w.Contains(Stanowisko.FifineOut));
    }

    [Fact]
    public void SkrotMic()
    {
        Assert.Contains(new ShortcutEntry("mic", "mic"), ShortcutCatalog.Entries);
    }
}
