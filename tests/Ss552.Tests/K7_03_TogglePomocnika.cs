namespace Ss552.Tests;

/// <summary>"toggle": odczyt -> jeden Set_Data [0x98, b XOR 0x80] -> ponowny odczyt; tylko bit 7, bez ponowien (D48, §5.9).</summary>
[Trait("K", "K7.3")]
public sealed class K7_03_TogglePomocnika : IDisposable
{
    private readonly CoolerDir d = new();

    public void Dispose() => d.Dispose();

    [Fact]
    public void Wszystkie256Bajtow_JedenZapis_TylkoBit7_StanZPonownegoOdczytu()
    {
        var bledy = new List<string>();
        for (var b = 0; b < 256; b++)
        {
            var ec = new FakeEc { Value = (byte)b };
            var nowy = (byte)(b ^ 0x80);

            var kod = CoolerHelper.Run(["toggle"], ec, d.File);

            if (kod != 0) bledy.Add($"0x{b:X2}: kod {kod}");
            if (ec.Trace != "Get_Data Set_Data Get_Data")
            {
                bledy.Add($"0x{b:X2}: wywolania {ec.Trace}");
                continue;
            }
            if (!ec.Calls[0].Packet.SequenceEqual(Chlodzenie.Pakiet(0x98))) bledy.Add($"0x{b:X2}: pakiet odczytu");
            if (!ec.Calls[1].Packet.SequenceEqual(Chlodzenie.Pakiet(0x98, nowy))) bledy.Add($"0x{b:X2}: pakiet zapisu {Convert.ToHexString(ec.Calls[1].Packet)}");
            if ((ec.Calls[1].Packet[1] ^ b) != 0x80) bledy.Add($"0x{b:X2}: zapis zmienia inne bity niz 7");
            if (!ec.Calls[2].Packet.SequenceEqual(Chlodzenie.Pakiet(0x98))) bledy.Add($"0x{b:X2}: pakiet ponownego odczytu");
            var plik = Chlodzenie.Czytaj(d.File);
            var stan = (nowy & 0x80) != 0 ? "on" : "off";
            if (plik.GetProperty("stan").GetString() != stan) bledy.Add($"0x{b:X2}: stan {plik.GetProperty("stan")}");
            if (plik.GetProperty("bajt").GetString() != $"0x{nowy:X2}") bledy.Add($"0x{b:X2}: bajt {plik.GetProperty("bajt")}");
        }
        Assert.Empty(bledy);
    }

    [Theory]
    [MemberData(nameof(Chlodzenie.Awarie), MemberType = typeof(Chlodzenie))]
    public void NieudanyPierwszyOdczyt_ZeroZapisow_Blad(string jaka)
    {
        var ec = new FakeEc { Value = 0x06, Get = Chlodzenie.Awaria(jaka) };

        Assert.NotEqual(0, CoolerHelper.Run(["toggle"], ec, d.File));

        Assert.Empty(ec.Sets);
        Assert.Equal("blad", Chlodzenie.Czytaj(d.File).GetProperty("stan").GetString());
    }

    [Theory]
    [InlineData("wyjatek")]
    [InlineData("flaga0")]
    public void NieudanyZapis_Blad_BezPonowienia(string jaka)
    {
        var ec = new FakeEc
        {
            Value = 0x06,
            Set = jaka == "wyjatek" ? _ => throw new InvalidOperationException("Set_Data odrzucony") : _ => Chlodzenie.Pakiet(0x00),
        };

        Assert.NotEqual(0, CoolerHelper.Run(["toggle"], ec, d.File));

        Assert.Single(ec.Sets);
        var plik = Chlodzenie.Czytaj(d.File);
        Assert.Equal("blad", plik.GetProperty("stan").GetString());
        Assert.False(string.IsNullOrWhiteSpace(plik.GetProperty("blad").GetString()));
    }

    [Fact]
    public void PonownyOdczytInnyNizOczekiwany_BladZOdczytanymBajtem()
    {
        // EC przyjmuje zapis, ale bajt sie nie zmienia (np. firmware cofa bit)
        var ec = new FakeEc { Value = 0x06, Set = _ => Chlodzenie.Pakiet(0x01) };

        Assert.NotEqual(0, CoolerHelper.Run(["toggle"], ec, d.File));

        Assert.Single(ec.Sets);
        var plik = Chlodzenie.Czytaj(d.File);
        Assert.Equal("blad", plik.GetProperty("stan").GetString());
        Assert.Equal("0x06", plik.GetProperty("bajt").GetString());
        Assert.False(string.IsNullOrWhiteSpace(plik.GetProperty("blad").GetString()));
    }

    [Fact]
    public void NieudanyPonownyOdczyt_Blad_BezDrugiegoZapisu()
    {
        var odczyty = 0;
        var ec = new FakeEc { Value = 0x06 };
        ec.Get = _ => ++odczyty == 1 ? Chlodzenie.Pakiet(0x01, ec.Value) : throw new InvalidOperationException("WMI przerwane");

        Assert.NotEqual(0, CoolerHelper.Run(["toggle"], ec, d.File));

        Assert.Single(ec.Sets);
        Assert.Equal("blad", Chlodzenie.Czytaj(d.File).GetProperty("stan").GetString());
    }
}
