namespace Ss552.Tests;

/// <summary>Pomocnik przyjmuje tylko "toggle" / "stan"; reszta -> kod 2, zero wywolan EC, plik stanu nietkniety (D49).</summary>
[Trait("K", "K7.1")]
public sealed class K7_01_ArgumentyPomocnika : IDisposable
{
    private readonly CoolerDir d = new();

    public void Dispose() => d.Dispose();

    public static TheoryData<string[]> Zle =>
    [
        [], ["TOGGLE"], ["Toggle"], ["STAN"], ["Stan"], ["set"], ["on"], [""], [" toggle"], ["toggle "], ["/run"],
        ["toggle", "x"], ["stan", "stan"], ["toggle", "toggle"], ["stan", "toggle"],
    ];

    [Theory]
    [MemberData(nameof(Zle))]
    public void ZleArgumenty_Kod2_ZeroEc_PlikNiePowstaje(string[] args)
    {
        var ec = new FakeEc { Value = 0x06 };

        Assert.Equal(2, CoolerHelper.Run(args, ec, d.File));

        Assert.Empty(ec.Calls);
        Assert.Empty(Directory.GetFileSystemEntries(d.Dir));
    }

    [Theory]
    [MemberData(nameof(Zle))]
    public void ZleArgumenty_IstniejacyPlikBezZmian(string[] args)
    {
        Chlodzenie.Zapisz(d.File, "on", new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc), "0x86");
        var przed = File.ReadAllBytes(d.File);
        var zapis = File.GetLastWriteTimeUtc(d.File);
        var ec = new FakeEc { Value = 0x06 };

        Assert.Equal(2, CoolerHelper.Run(args, ec, d.File));

        Assert.Empty(ec.Calls);
        Assert.Equal(przed, File.ReadAllBytes(d.File));
        Assert.Equal(zapis, File.GetLastWriteTimeUtc(d.File));
        Assert.Equal([d.File], Directory.GetFileSystemEntries(d.Dir));
    }

    [Theory]
    [InlineData("toggle")]
    [InlineData("stan")]
    public void PoprawneArgumenty_Kod0_SaWywolaniaEc(string arg)
    {
        var ec = new FakeEc { Value = 0x06 };

        Assert.Equal(0, CoolerHelper.Run([arg], ec, d.File));

        Assert.NotEmpty(ec.Calls);
        Assert.True(File.Exists(d.File));
    }
}
