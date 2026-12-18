using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Zadania HID do Razer: bajty raportu, kolejnosc interfejsow, tylko 07/80 i 07/84 (D63, D64, Z1).</summary>
[Trait("K", "K8.3")]
public sealed class K8_03_ZadaniaRazer : IDisposable
{
    private readonly CzytnikEnv c = new();

    public void Dispose() => c.Dispose();

    [Theory]
    [InlineData(0x80, 0x85)] // CRC = 02 ^ 07 ^ 80
    [InlineData(0x84, 0x81)] // CRC = 02 ^ 07 ^ 84
    public void Request_BajtyRaportu(byte id, byte crc)
    {
        var r = RazerProtocol.Request(0x07, id);

        var oczekiwane = new byte[91];
        oczekiwane[2] = 0x1F; oczekiwane[6] = 2; oczekiwane[7] = 0x07; oczekiwane[8] = id; oczekiwane[89] = crc;
        Assert.Equal(oczekiwane, r);
    }

    [Fact]
    public void Odbiornik_NajpierwPoziomPotemLadowanie_60ms()
    {
        c.P.HidHandler = Odbiornik(0xA4);

        c.Reader.Razer();

        Assert.Equal(["Hid:vid_1532&pid_00e6&mi_03 07/80", "Hid:vid_1532&pid_00e6&mi_03 07/84"], c.P.Calls);
        Assert.All(c.P.HidRequests, h => Assert.Equal(TimeSpan.FromMilliseconds(60), h.Wait));
        Assert.All(c.P.HidRequests, h => Assert.Equal(RazerProtocol.Request(0x07, h.Request[8]), h.Request));
    }

    [Fact]
    public void BrakOdbiornika_PotemPrzewod()
    {
        c.Reader.Razer();

        Assert.Equal(["Hid:vid_1532&pid_00e6&mi_03 07/80", "Hid:vid_1532&pid_00e5&mi_03 07/80"], c.P.Calls);
    }

    [Fact]
    public void Read_Razer_TylkoHid_BezHeadsetControl()
    {
        c.P.HidHandler = Odbiornik(0xA4);

        c.Reader.Read(BatteryDevice.Razer);

        Assert.Empty(c.P.Hidden);
        Assert.NotEmpty(c.P.HidRequests);
    }

    public static TheoryData<string> Scenariusze() => ["ok", "ladowanie", "brak", "0x04", "255", "zla crc", "wyjatek", "przewod"];

    [Theory]
    [MemberData(nameof(Scenariusze))]
    public void ZadneInnePolecenieNiz0780I0784(string scenariusz)
    {
        c.P.HidHandler = scenariusz switch
        {
            "ok" => Odbiornik(0xA4),
            "ladowanie" => Odbiornik(0xA4, 1),
            "0x04" => Odbiornik(0, 0, 0x04),
            "255" => Odbiornik(0xFF),
            "zla crc" => (_, req) => Razer(0xA4, cls: req[7], id: req[8], zlaCrc: true),
            "wyjatek" => (_, _) => throw new IOException("urzadzenie odlaczone"),
            "przewod" => (m, req) => m.Contains("00e5", StringComparison.Ordinal) ? Razer(0xA4, cls: req[7], id: req[8]) : null,
            _ => (_, _) => null,
        };

        c.Reader.Razer();

        Assert.NotEmpty(c.P.HidRequests);
        Assert.All(c.P.HidRequests, h =>
        {
            Assert.Equal(91, h.Request.Length);
            Assert.Equal(0x07, h.Request[7]);
            Assert.Contains(h.Request[8], new byte[] { 0x80, 0x84 });
            Assert.Contains(h.Match, RazerProtocol.Interfaces);
        });
    }
}
