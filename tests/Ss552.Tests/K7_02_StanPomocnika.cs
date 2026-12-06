namespace Ss552.Tests;

/// <summary>"stan": jeden Get_Data z [0] = 0x98, bit 7 -> on / off, zero zapisow; nieudany odczyt -> blad (D48, D49).</summary>
[Trait("K", "K7.2")]
public sealed class K7_02_StanPomocnika : IDisposable
{
    private readonly CoolerDir d = new();

    public void Dispose() => d.Dispose();

    [Theory]
    [InlineData(0x06, "off")]
    [InlineData(0x86, "on")]
    [InlineData(0x00, "off")]
    [InlineData(0x80, "on")]
    [InlineData(0x7F, "off")]
    [InlineData(0xFF, "on")]
    public void Stan_JedenOdczyt98_ZeroZapisow_PlikZBajtem(int bajt, string stan)
    {
        var ec = new FakeEc { Value = (byte)bajt };

        Assert.Equal(0, CoolerHelper.Run(["stan"], ec, d.File));

        var c = Assert.Single(ec.Calls);
        Assert.Equal("Get_Data", c.Method);
        Assert.Equal(Chlodzenie.Pakiet(0x98), c.Packet);
        Assert.Equal((byte)bajt, ec.Value);
        var plik = Chlodzenie.Czytaj(d.File);
        Assert.Equal(stan, plik.GetProperty("stan").GetString());
        Assert.Equal($"0x{bajt:X2}", plik.GetProperty("bajt").GetString());
        Assert.False(plik.TryGetProperty("blad", out _));
    }

    [Theory]
    [MemberData(nameof(Chlodzenie.Awarie), MemberType = typeof(Chlodzenie))]
    public void NieudanyOdczyt_Blad_KodNiezero_ZeroZapisow(string jaka)
    {
        var ec = new FakeEc { Value = 0x86, Get = Chlodzenie.Awaria(jaka) };

        Assert.NotEqual(0, CoolerHelper.Run(["stan"], ec, d.File));

        Assert.Equal("Get_Data", ec.Trace);
        var plik = Chlodzenie.Czytaj(d.File);
        Assert.Equal("blad", plik.GetProperty("stan").GetString());
        Assert.False(string.IsNullOrWhiteSpace(plik.GetProperty("blad").GetString()));
        Assert.False(plik.TryGetProperty("bajt", out _));
    }

    [Fact]
    public void WyjatekEc_KomunikatWPoluBlad()
    {
        var ec = new FakeEc { Get = Chlodzenie.Awaria("wyjatek") };

        CoolerHelper.Run(["stan"], ec, d.File);

        Assert.Contains("Odmowa dostepu", Chlodzenie.Czytaj(d.File).GetProperty("blad").GetString());
    }
}
