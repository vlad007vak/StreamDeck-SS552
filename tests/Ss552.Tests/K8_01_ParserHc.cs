using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>Parser wyniku HeadsetControl "-b -o json" (D61, Z7).</summary>
[Trait("K", "K8.1")]
public class K8_01_ParserHc
{
    [Fact]
    public void Dostepne_Poziom()
    {
        Assert.Equal(new BatteryReading(61), HeadsetControl.Parse(HcDostepne));
    }

    [Fact]
    public void Ladowanie_PoziomIBlyskawica()
    {
        Assert.Equal(new BatteryReading(61, Charging: true), HeadsetControl.Parse(HcLadowanie));
    }

    [Fact]
    public void Wylaczone_Partial_Niedostepne()
    {
        Assert.Equal(BatteryReading.None, HeadsetControl.Parse(HcWylaczone));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Granice_0_100(int poziom)
    {
        Assert.Equal(new BatteryReading(poziom), HeadsetControl.Parse(Hc("BATTERY_AVAILABLE", poziom)));
    }

    public static TheoryData<string, string?> Niedostepne() => new()
    {
        { "brak urzadzen", HcBezUrzadzen },
        { "zly JSON", "Error: hid_open failed" },
        { "pusty", "" },
        { "null", null },
        { "poziom 101", Hc("BATTERY_AVAILABLE", 101) },
        { "poziom -1 przy AVAILABLE", Hc("BATTERY_AVAILABLE", -1) },
        { "ladowanie z -1", Hc("BATTERY_CHARGING", -1) },
        { "inny status", Hc("BATTERY_TIMEOUT", 50) },
        { "bez battery", """{"device_count": 1, "devices": [{"status": "success", "product": "Arctis Nova 7 Gen 2"}]}""" },
        { "battery nie obiekt", """{"device_count": 1, "devices": [{"status": "success", "battery": 61}]}""" },
        { "tablica zamiast obiektu", "[1, 2, 3]" },
    };

    [Theory]
    [MemberData(nameof(Niedostepne))]
    public void Inne_Niedostepne(string opis, string? wynik)
    {
        var r = HeadsetControl.Parse(wynik);

        Assert.Equal(BatteryReading.None, r);
        Assert.False(r.NoProgram, opis);
    }
}
