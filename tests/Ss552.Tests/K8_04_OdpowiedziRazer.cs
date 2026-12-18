using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Odpowiedzi Razer: poziom z arg[1], bledy -> "—", przewod, ladowanie (D64, Z2, Z3).</summary>
[Trait("K", "K8.4")]
public sealed class K8_04_OdpowiedziRazer : IDisposable
{
    private readonly CzytnikEnv c = new();

    public void Dispose() => c.Dispose();

    [Fact]
    public void Value_PoprawnaOdpowiedz_Arg1()
    {
        Assert.Equal(0xFD, RazerProtocol.Value(Razer(0xFD), 0x07, 0x80));
    }

    public static TheoryData<string, byte[]?> ZleOdpowiedzi() => new()
    {
        { "null", null },
        { "status 0x04 (mysz wylaczona)", Razer(0, status: 0x04) },
        { "status 0x01 (zajety)", Razer(0xA4, status: 0x01) },
        { "zla CRC", Razer(0xA4, zlaCrc: true) },
        { "inna klasa", Razer(0xA4, cls: 0x00) },
        { "inne id", Razer(0xA4, id: 0x84) },
        { "za krotka", Razer(0xA4)[..90] },
        { "pusta", [] },
    };

    [Theory]
    [MemberData(nameof(ZleOdpowiedzi))]
    public void Value_ZlaOdpowiedz_Null(string opis, byte[]? odpowiedz)
    {
        Assert.True(RazerProtocol.Value(odpowiedz, 0x07, 0x80) is null, opis);
    }

    [Theory]
    [InlineData(0xFD, 99)] // 06.12
    [InlineData(0xA4, 64)] // 18.12
    [InlineData(0xA0, 63)]
    [InlineData(0x00, 0)]
    [InlineData(0x80, 50)] // 128 * 100 / 255 = 50,2
    public void Poziom_ZaokraglonyProcent(byte arg, int procent)
    {
        c.P.HidHandler = Odbiornik(arg);

        Assert.Equal(new BatteryReading(procent), c.Reader.Razer());
    }

    [Fact]
    public void MyszWylaczona_0x04_Niedostepne()
    {
        c.P.HidHandler = Odbiornik(0, 0, 0x04);

        Assert.Equal(BatteryReading.None, c.Reader.Razer());
    }

    [Fact]
    public void BrakInterfejsow_Niedostepne()
    {
        Assert.Equal(BatteryReading.None, c.Reader.Razer());
    }

    [Fact]
    public void Wyjatek_Niedostepne_WpisWLogu()
    {
        c.P.HidHandler = (_, _) => throw new IOException("urzadzenie odlaczone");

        Assert.Equal(BatteryReading.None, c.Reader.Razer());
        Assert.Contains("[WRN]", c.LogText);
        Assert.Contains("razer", c.LogText, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void OdbiornikNieOdpowiada_PrzewodOdpowiada_PoziomZPrzewodu()
    {
        c.P.HidHandler = (m, req) => m.Contains("00e6", StringComparison.Ordinal)
            ? Razer(0, status: 0x04, cls: req[7], id: req[8])
            : Razer(0xA4, cls: req[7], id: req[8]);

        Assert.Equal(new BatteryReading(64), c.Reader.Razer());
    }

    [Fact]
    public void Ladowanie_Arg1Jeden_Blyskawica()
    {
        c.P.HidHandler = Odbiornik(0xA4, 1);

        Assert.Equal(new BatteryReading(64, Charging: true), c.Reader.Razer());
    }

    [Fact]
    public void LadowanieBezOdpowiedzi_PoziomBezBlyskawicy()
    {
        c.P.HidHandler = (m, req) => req[8] == 0x80 && m.Contains("00e6", StringComparison.Ordinal) ? Razer(0xA4) : null;

        Assert.Equal(new BatteryReading(64), c.Reader.Razer());
    }

    [Fact]
    public void Arg255_Sto_Niepewne()
    {
        c.P.HidHandler = Odbiornik(0xFF);

        Assert.Equal(new BatteryReading(100, Unsure: true), c.Reader.Razer());
    }
}
