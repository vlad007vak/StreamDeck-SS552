namespace Ss552.Tests;

[Trait("K", "K5.6")]
public class K5_06_Ograniczenie
{
    [Fact]
    public void TenSamObraz_NieWysylanyPonownie()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        Assert.Single(e.Strip.Tick());

        e.Time.Advance(TimeSpan.FromMilliseconds(200));
        Assert.Empty(e.Strip.Tick());
        e.Time.Advance(TimeSpan.FromSeconds(10));
        Assert.Empty(e.Strip.Tick());
    }

    [Fact]
    public void Najwyzej1Obraz_Na100ms_PotemOstatniStan()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        Assert.Single(e.Strip.Tick());

        e.Time.Advance(TimeSpan.FromMilliseconds(10));
        e.Strip.Knob("master", new KnobLevel("Общая", 45, false));
        Assert.Empty(e.Strip.Tick());
        var wait = e.Strip.Wait();
        Assert.True(wait > TimeSpan.Zero && wait <= TimeSpan.FromMilliseconds(90), "Wait = " + wait);

        e.Time.Advance(TimeSpan.FromMilliseconds(90));
        Assert.Contains("45%", Pasek.Texts(Pasek.Last(e.Strip.Tick(), "c1")!));
    }

    [Fact]
    public void SeriaObrotow_OdstepyCo100ms_OstatniObrazToStanKoncowy()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        var wyslane = new List<(DateTimeOffset At, string Image)>();
        foreach (var i in e.Strip.Tick()) wyslane.Add((e.Time.Now, i.Image));

        for (var n = 1; n <= 30; n++)
        {
            e.Time.Advance(TimeSpan.FromMilliseconds(33));
            e.Strip.Knob("master", new KnobLevel("Общая", n, false));
            foreach (var i in e.Strip.Tick()) wyslane.Add((e.Time.Now, i.Image));
        }
        e.Time.Advance(e.Strip.Wait());
        foreach (var i in e.Strip.Tick()) wyslane.Add((e.Time.Now, i.Image));

        for (var i = 1; i < wyslane.Count; i++)
            Assert.True(wyslane[i].At - wyslane[i - 1].At >= Strip.MinInterval, $"obrazy {i - 1} i {i} za blisko");
        Assert.InRange(wyslane.Count, 5, 12);
        Assert.Contains("30%", Pasek.Texts(wyslane[^1].Image));
    }

    [Fact]
    public void Wait_BezNiczegoDoZrobienia_NieZero()
    {
        var e = Pasek.Strip();
        e.Strip.Appear(Pasek.Knob("master"), "c1");
        e.Strip.Tick();

        var wait = e.Strip.Wait();

        Assert.True(wait > TimeSpan.Zero && wait <= TimeSpan.FromSeconds(30), "Wait = " + wait); // 21:47:30 -> zmiana minuty
    }
}
