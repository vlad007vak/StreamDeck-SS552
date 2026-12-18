using System.ComponentModel;
using System.Text.Json;
using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Odczyt Arctis przez HeadsetControl: RunHidden, limit 2 s, sciezka z konfigu, brak programu (D61, D62).</summary>
[Trait("K", "K8.2")]
public sealed class K8_02_OdczytArctis : IDisposable
{
    private readonly CzytnikEnv c = new();

    public void Dispose() => c.Dispose();

    [Fact]
    public void RunHidden_DokladneArgumenty_Limit2s()
    {
        c.P.RunHiddenHandler = (_, _) => new ProcessResult(0, HcDostepne);

        var r = c.Reader.Arctis();

        Assert.Equal(new BatteryReading(61), r);
        var h = Assert.Single(c.P.Hidden);
        Assert.Equal(c.HcPath, h.File);
        Assert.Equal("-b -o json", h.Arguments);
        Assert.Equal(TimeSpan.FromSeconds(2), Assert.Single(c.P.HiddenTimeouts));
        Assert.Empty(c.P.HidRequests);
    }

    [Fact]
    public void Read_Arctis_ToSamoCoArctis()
    {
        c.P.RunHiddenHandler = (_, _) => new ProcessResult(0, HcLadowanie);

        Assert.Equal(new BatteryReading(61, Charging: true), c.Reader.Read(BatteryDevice.Arctis));
    }

    [Fact]
    public void KodWyjsciaNieDecyduje()
    {
        c.P.RunHiddenHandler = (_, _) => new ProcessResult(1, HcDostepne);

        Assert.Equal(new BatteryReading(61), c.Reader.Arctis());
    }

    [Fact]
    public void BrakPliku_NetHc_BezUruchamiania()
    {
        c.HcPath = Path.Combine(c.Env.Dir, "brak", "headsetcontrol.exe");

        var r = c.Reader.Arctis();

        Assert.True(r.NoProgram);
        Assert.Null(r.Percent);
        Assert.Empty(c.P.Hidden);
    }

    [Theory]
    [InlineData("timeout")]
    [InlineData("win32")]
    public void Wyjatek_Niedostepne_WpisWLogu(string rodzaj)
    {
        c.P.RunHiddenHandler = (_, _) => throw (rodzaj == "timeout" ? new TimeoutException("przekroczony czas 2 s") : new Win32Exception(5));

        var r = c.Reader.Arctis();

        Assert.Equal(BatteryReading.None, r);
        Assert.False(r.NoProgram);
        Assert.Contains("[WRN]", c.LogText);
        Assert.Contains("arctis", c.LogText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SciezkaCzytanaPrzyKazdymOdczycie()
    {
        c.P.RunHiddenHandler = (_, _) => new ProcessResult(0, HcDostepne);
        c.Reader.Arctis();
        var druga = c.Env.MakeFile(c.Env.MakeDir("nowa"), "headsetcontrol.exe");
        c.HcPath = druga;

        c.Reader.Arctis();

        Assert.Equal(druga, c.P.Hidden[1].File);
    }

    [Fact]
    public void Szablon_DomyslnaSciezka430()
    {
        Assert.Equal(@"C:\Program Files\headsetcontrol 4.3.0\bin\headsetcontrol.exe", ConfigLoader.Parse("{}").HeadsetControl);
    }

    [Fact]
    public void Konfig_ZmienneRozwiniete_ZmianaBezRestartu()
    {
        var zmienna = "SS552_TEST_HC_" + Guid.NewGuid().ToString("N");
        Environment.SetEnvironmentVariable(zmienna, c.Env.Dir);
        try
        {
            c.Env.WriteConfig(JsonSerializer.Serialize(new { headsetControl = $"%{zmienna}%\\headsetcontrol.exe" }));
            c.P.RunHiddenHandler = (_, _) => new ProcessResult(0, HcDostepne);

            Assert.Equal(App.Ok, c.Env.Run("bateria"));
            Assert.Equal(Path.Combine(c.Env.Dir, "headsetcontrol.exe"), c.P.Hidden[0].File);

            var inny = c.Env.MakeFile(c.Env.MakeDir("hc2"), "hc.exe");
            c.Env.WriteConfig(JsonSerializer.Serialize(new { headsetControl = inny }));
            Assert.Equal(App.Ok, c.Env.Run("bateria"));
            Assert.Equal(inny, c.P.Hidden[1].File);
        }
        finally { Environment.SetEnvironmentVariable(zmienna, null); }
    }
}
