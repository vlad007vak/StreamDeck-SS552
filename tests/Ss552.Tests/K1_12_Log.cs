namespace Ss552.Tests;

[Trait("K", "K1.12")]
public class K1_12_Log
{
    [Fact]
    public void BladIOstrzezenie_ZCzasemIPoziomem()
    {
        using var env = new TestEnv();
        var log = new FileLog(env.Paths.LogFile);

        log.Error("cos padlo");
        log.Warn("uwaga");

        var linie = File.ReadAllLines(env.Paths.LogFile);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} \[ERR\] cos padlo$", linie[0]);
        Assert.Matches(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2} \[WRN\] uwaga$", linie[1]);
    }

    [Fact]
    public void PowyzejMegabajta_Rotacja()
    {
        using var env = new TestEnv();
        Directory.CreateDirectory(env.Paths.Directory);
        File.WriteAllText(env.Paths.LogFile, new string('x', (int)FileLog.MaxBytes + 10));
        var log = new FileLog(env.Paths.LogFile);

        log.Error("nowy");

        var stary = Path.Combine(env.Paths.Directory, "log.old.txt");
        Assert.True(new FileInfo(stary).Length > FileLog.MaxBytes);
        Assert.EndsWith("[ERR] nowy", File.ReadAllText(env.Paths.LogFile).TrimEnd());
        Assert.True(new FileInfo(env.Paths.LogFile).Length < 200);
    }

    [Fact]
    public void LogNigdyNieRzuca()
    {
        var log = new FileLog(@"Q:\nie\istnieje\<zla>|nazwa\log.txt");

        var e = Record.Exception(() => log.Error("x"));

        Assert.Null(e);
    }

    [Fact]
    public void KomendaZBledem_WpisWLogu()
    {
        using var env = new TestEnv();

        env.Run("nieznana-komenda-xyz");

        Assert.Contains("[ERR]", env.Log);
        Assert.Contains("nieznana-komenda-xyz", env.Log);
    }
}
