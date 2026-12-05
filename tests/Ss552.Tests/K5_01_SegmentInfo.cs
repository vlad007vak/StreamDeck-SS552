namespace Ss552.Tests;

[Trait("K", "K5.1")]
public class K5_01_SegmentInfo
{
    [Fact]
    public void Zegar_GodzinaIDataPoRosyjsku()
    {
        var t = Pasek.Texts(StripSvg.Clock(Pasek.Start));

        Assert.Equal(["21:47", "пт 04.12"], t);
    }

    [Theory]
    [InlineData(2026, 11, 30, "пн 30.11")]
    [InlineData(2026, 12, 1, "вт 01.12")]
    [InlineData(2026, 12, 2, "ср 02.12")]
    [InlineData(2026, 12, 3, "чт 03.12")]
    [InlineData(2026, 12, 5, "сб 05.12")]
    [InlineData(2026, 12, 6, "вс 06.12")]
    public void Zegar_DniTygodnia(int y, int m, int d, string data)
    {
        var t = Pasek.Texts(StripSvg.Clock(new DateTimeOffset(y, m, d, 7, 5, 0, TimeSpan.Zero)));

        Assert.Equal(["07:05", data], t);
    }

    [Fact]
    public void Zegar_CzasZOffsetem_NieUtc()
    {
        var warszawa = new DateTimeOffset(2026, 12, 4, 22, 47, 0, TimeSpan.FromHours(1));

        Assert.Contains("22:47", Pasek.Texts(StripSvg.Clock(warszawa)));
    }

    [Theory]
    [InlineData(3.3, "3°")]
    [InlineData(-2.4, "-2°")]
    [InlineData(-0.4, "0°")]
    [InlineData(12.0, "12°")]
    public void Pogoda_TemperaturaZaokraglona(double temp, string tekst)
    {
        var t = Pasek.Texts(StripSvg.Weather(new WeatherNow(temp, 3, true)));

        Assert.Contains(tekst, t);
        Assert.Contains("пасмурно", t);
    }

    [Theory]
    [InlineData(0, true, "weather_sunny_24_filled", "ясно")]
    [InlineData(0, false, "weather_moon_24_filled", "ясно")]
    [InlineData(1, true, "weather_partly_cloudy_day_24_filled", "прояснения")]
    [InlineData(2, false, "weather_partly_cloudy_night_24_filled", "прояснения")]
    [InlineData(3, true, "weather_cloudy_24_filled", "пасмурно")]
    [InlineData(45, true, "weather_fog_24_filled", "туман")]
    [InlineData(48, false, "weather_fog_24_filled", "туман")]
    [InlineData(51, false, "weather_drizzle_24_filled", "морось")]
    [InlineData(57, true, "weather_drizzle_24_filled", "морось")]
    [InlineData(61, true, "weather_rain_24_filled", "дождь")]
    [InlineData(67, true, "weather_rain_24_filled", "дождь")]
    [InlineData(80, true, "weather_rain_24_filled", "дождь")]
    [InlineData(82, false, "weather_rain_24_filled", "дождь")]
    [InlineData(71, true, "weather_snow_24_filled", "снег")]
    [InlineData(77, true, "weather_snow_24_filled", "снег")]
    [InlineData(85, true, "weather_snow_24_filled", "снег")]
    [InlineData(86, false, "weather_snow_24_filled", "снег")]
    [InlineData(95, true, "weather_thunderstorm_24_filled", "гроза")]
    [InlineData(99, false, "weather_thunderstorm_24_filled", "гроза")]
    [InlineData(4, true, "weather_cloudy_24_filled", "—")]
    [InlineData(100, true, "weather_cloudy_24_filled", "—")]
    public void Pogoda_KodWmo_GlifIOpis(int code, bool day, string glif, string opis)
    {
        Assert.Equal((glif, opis), Weather.Describe(code, day));

        var svg = StripSvg.Weather(new WeatherNow(5, code, day));
        Assert.Contains(opis, Pasek.Texts(svg));
        Assert.True(Pasek.HasGlyph(svg, "fluent/" + glif), "brak glifu " + glif);
    }

    [Fact]
    public void Pogoda_BrakDanych()
    {
        var svg = StripSvg.Weather(null);

        var t = Pasek.Texts(svg);
        Assert.Contains("—", t);
        Assert.Contains("нет данных", t);
        Assert.DoesNotContain(t, s => s.Contains('°'));
        Assert.True(Pasek.HasGlyph(svg, "fluent/weather_cloudy_24_filled"));
    }

    [Theory]
    [InlineData(12, "12%", 18)]
    [InlineData(0, "0%", 0)]
    [InlineData(100, "100%", 148)]
    [InlineData(50, "50%", 74)]
    public void Cpu_ProcentIPasek(int pct, string tekst, int pasek)
    {
        var svg = StripSvg.Cpu(pct);

        var t = Pasek.Texts(svg);
        Assert.Contains("CPU", t);
        Assert.Contains(tekst, t);
        Assert.Equal(pasek, Pasek.Bar(svg));
    }

    [Fact]
    public void Cpu_BrakDanych()
    {
        var svg = StripSvg.Cpu(null);

        Assert.Equal(["CPU", "—"], Pasek.Texts(svg));
        Assert.Equal(0, Pasek.Bar(svg));
    }

    [Fact]
    public void Gpu_ProcentTemperaturaPasek()
    {
        var svg = StripSvg.Gpu(new GpuReading(30, 54));

        var t = Pasek.Texts(svg);
        Assert.Contains("GPU", t);
        Assert.Contains("30%", t);
        Assert.Contains("54°", t);
        Assert.Equal(44, Pasek.Bar(svg));
    }

    [Fact]
    public void Gpu_BezTemperatury()
    {
        var t = Pasek.Texts(StripSvg.Gpu(new GpuReading(30, null)));

        Assert.Contains("30%", t);
        Assert.DoesNotContain(t, s => s.Contains('°'));
    }

    [Fact]
    public void Gpu_BrakDanych()
    {
        var svg = StripSvg.Gpu(null);

        Assert.Equal(["GPU", "—"], Pasek.Texts(svg));
        Assert.Equal(0, Pasek.Bar(svg));
    }
}
