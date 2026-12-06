using System.Globalization;
using System.Text;

namespace Ss552.Tests;

/// <summary>Plik stanu D51: UTF-8 bez BOM, czas UTC, zapis atomowy; CoolerState.Read bez wyjatkow.</summary>
[Trait("K", "K7.4")]
public sealed class K7_04_PlikStanu : IDisposable
{
    private readonly CoolerDir d = new();

    public void Dispose() => d.Dispose();

    [Fact]
    public void Ok_Utf8BezBom_PolaStanBajtCzas_CzasUtc()
    {
        var przed = DateTime.UtcNow;
        Assert.Equal(0, CoolerHelper.Run(["stan"], new FakeEc { Value = 0x86 }, d.File));
        var po = DateTime.UtcNow;

        var bajty = File.ReadAllBytes(d.File);
        Assert.Equal((byte)'{', bajty[0]); // bez BOM
        var plik = Chlodzenie.Czytaj(d.File);
        Assert.Equal(["stan", "bajt", "czas"], plik.EnumerateObject().Select(p => p.Name));
        Assert.Equal("on", plik.GetProperty("stan").GetString());
        Assert.Equal("0x86", plik.GetProperty("bajt").GetString());
        var czas = plik.GetProperty("czas").GetString()!;
        Assert.EndsWith("Z", czas);
        var t = DateTime.Parse(czas, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        Assert.Equal(DateTimeKind.Utc, t.Kind);
        Assert.InRange(t, przed, po);
    }

    [Fact]
    public void Blad_PolaStanCzasBlad_BezBajtu()
    {
        Assert.NotEqual(0, CoolerHelper.Run(["stan"], new FakeEc { Get = Chlodzenie.Awaria("flaga0") }, d.File));

        var plik = Chlodzenie.Czytaj(d.File);
        Assert.Equal(["stan", "czas", "blad"], plik.EnumerateObject().Select(p => p.Name));
        Assert.Equal("blad", plik.GetProperty("stan").GetString());
    }

    [Fact]
    public void Zapis_ZastepujeStaryPlik_BezPlikowTymczasowych()
    {
        Chlodzenie.Stary(d.File, "off");

        Assert.Equal(0, CoolerHelper.Run(["stan"], new FakeEc { Value = 0x86 }, d.File));

        Assert.Equal("on", Chlodzenie.Czytaj(d.File).GetProperty("stan").GetString());
        Assert.Equal([d.File], Directory.GetFileSystemEntries(d.Dir));
    }

    [Fact]
    public void BrakFolderu_KodNiezero_FolderNiePowstaje()
    {
        // folder z ACL tworzy instalator (D51); pomocnik z prawami admina nie tworzy go z domyslnym ACL
        var plik = Path.Combine(d.Dir, "nie-ma", "cooler.json");

        Assert.NotEqual(0, CoolerHelper.Run(["stan"], new FakeEc { Value = 0x06 }, plik));

        Assert.False(Directory.Exists(Path.GetDirectoryName(plik)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("""{"stan":"xyz","czas":"2026-12-06T12:00:00.0000000Z"}""")]
    [InlineData("""{"stan":5,"czas":"2026-12-06T12:00:00.0000000Z"}""")]
    [InlineData("""{"stan":"on","czas":"wczoraj"}""")]
    [InlineData("""{"czas":"2026-12-06T12:00:00.0000000Z"}""")]
    public void Read_BrakPustyUszkodzonyNieznany_Brak(string? tresc)
    {
        if (tresc is not null) File.WriteAllText(d.File, tresc, new UTF8Encoding(false));

        Assert.Equal("brak", CoolerState.Read(d.File).Stan);
    }

    [Fact]
    public void Read_PlikPomocnika_PolaICzasUtc()
    {
        var czas = new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
        Chlodzenie.Zapisz(d.File, "off", czas, "0x06");

        var s = CoolerState.Read(d.File);

        Assert.Equal(new CoolerState("off", "0x06", czas, null), s);
        Assert.Equal(DateTimeKind.Utc, s.Czas!.Value.Kind);
    }

    [Fact]
    public void WriteRead_TenSamStan()
    {
        var s = new CoolerState("blad", "0x06", new DateTime(2026, 12, 6, 12, 0, 0, 123, DateTimeKind.Utc), "Set_Data(0x98, 0x86) nieudany");

        CoolerState.Write(d.File, s);

        Assert.Equal(s, CoolerState.Read(d.File));
        Assert.Equal([d.File], Directory.GetFileSystemEntries(d.Dir));
    }
}
