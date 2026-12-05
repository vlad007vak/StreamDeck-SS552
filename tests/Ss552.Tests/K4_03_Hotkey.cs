using System.Text.Json;

namespace Ss552.Tests;

[Trait("K", "K4.3")]
public sealed class K4_03_Hotkey : IDisposable
{
    private readonly SdFixture f = new();

    public void Dispose() => f.Dispose();

    // Ctrl / Alt (KeyOption) / Shift + kod VK Windows; reszta pol jak zapisuje Stream Station (E4.0 Z2)
    [Theory]
    [InlineData("glowna", "1,2", true, true, true, 119)] // Ctrl+Alt+Shift+F8 - Discord deafen
    [InlineData("gry", "2,1", false, true, false, 121)]  // Alt+F10 - klip NVIDIA
    [InlineData("gry", "3,1", false, true, false, 82)]   // Alt+R - nakladka NVIDIA
    public void Hotkey_PolaJakStreamStation(string strona, string klucz, bool ctrl, bool alt, bool shift, int vk)
    {
        Assert.Equal(App.Ok, f.Run());

        var a = f.Actions(strona)[klucz];
        Assert.Equal(ProfileLayoutExpect.Hotkey, a.GetProperty("UUID").GetString());
        var s = a.GetProperty("Settings");
        Assert.True(s.GetProperty("Coalesce").GetBoolean());
        Assert.Equal(-1, s.GetProperty("hotkeyRadioButtonIndex").GetInt32());

        var h = s.GetProperty("Hotkeys").EnumerateArray().ToList();
        Assert.Equal(3, h.Count);
        Assert.Equal(ctrl, h[0].GetProperty("KeyCtrl").GetBoolean());
        Assert.Equal(alt, h[0].GetProperty("KeyOption").GetBoolean());
        Assert.Equal(shift, h[0].GetProperty("KeyShift").GetBoolean());
        Assert.False(h[0].GetProperty("KeyCmd").GetBoolean());
        Assert.Equal(vk, h[0].GetProperty("VKeyCode").GetInt32());
        foreach (var x in h)
        {
            Assert.Equal(65536, x.GetProperty("KeyModifiers").GetInt32());
            Assert.Equal(-1, x.GetProperty("NativeCode").GetInt32());
            Assert.Equal(-1, x.GetProperty("QTKeyCode").GetInt32());
            foreach (var r in new[] { "RKeyCtrl", "RKeyOption", "RKeyShift", "RKeyCmd" }) Assert.False(x.GetProperty(r).GetBoolean());
        }
        Assert.Equal(-1, h[1].GetProperty("VKeyCode").GetInt32());
        Assert.Equal(-1, h[2].GetProperty("VKeyCode").GetInt32());
    }

    [Fact]
    public void TylkoTrzyHotkeye_NigdzieEnd()
    {
        Assert.Equal(App.Ok, f.Run());

        var hotkeye = ProfileLayoutExpect.PageNames.SelectMany(s => f.Actions(s).Values)
            .Where(a => a.GetProperty("UUID").GetString() == ProfileLayoutExpect.Hotkey).ToList();
        Assert.Equal(3, hotkeye.Count);

        var kody = hotkeye.SelectMany(a => a.GetProperty("Settings").GetProperty("Hotkeys").EnumerateArray())
            .Select(h => h.GetProperty("VKeyCode").GetInt32());
        Assert.DoesNotContain(35, kody); // End - zakaz (SPEC 5)
    }
}
