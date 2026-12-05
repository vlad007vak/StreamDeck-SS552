using System.Globalization;

namespace Ss552.Tests;

[Trait("K", "K5.8")]
public class K5_08_Pogoda
{
    [Fact]
    public void PrawdziwaProbka_OpenMeteo()
    {
        Assert.Equal(new WeatherNow(3.3, 51, false), Weather.Parse(Pasek.Probka));
    }

    [Fact]
    public void IsDay1_Dzien()
    {
        var json = Pasek.Probka.Replace("\"is_day\":0}", "\"is_day\":1}");

        Assert.Equal(new WeatherNow(3.3, 51, true), Weather.Parse(json));
    }

    [Theory]
    [InlineData("{")]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("""{"current":{"temperature_2m":3.3,"is_day":0}}""")]
    [InlineData("""{"current":{"weather_code":51,"is_day":0}}""")]
    [InlineData("""{"current":{"temperature_2m":"x","weather_code":51,"is_day":0}}""")]
    [InlineData("""{"current":null}""")]
    public void ZepsutyJson_BrakDanych_BezWyjatku(string json)
    {
        Assert.Null(Weather.Parse(json));
    }

    [Fact]
    public void Adres_WspolrzedneZKropka_TylkoPolaCurrent()
    {
        var old = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("pl-PL");

            Assert.Equal("https://api.open-meteo.com/v1/forecast?latitude=54.19&longitude=16.17&current=temperature_2m,weather_code,is_day",
                Weather.Url(54.19, 16.17));
        }
        finally
        {
            CultureInfo.CurrentCulture = old;
        }
    }

    [Fact]
    public void Strip_PytaOAdresZeWspolrzednychZFunkcji()
    {
        var time = new FakeTime(Pasek.Start);
        var sensors = new FakeSensors();
        var log = new FileLog(Path.Combine(Path.GetTempPath(), "ss552-pasek-" + Guid.NewGuid().ToString("N"), "log.txt"));
        var strip = new Strip(sensors, time, () => (52.41, 16.93), log);
        strip.Appear(Pasek.Knob("spotify"), "c2");

        strip.Tick();

        Assert.Equal(Weather.Url(52.41, 16.93), Assert.Single(sensors.Urls));
    }

    [Fact]
    public void Strip_BladFunkcjiWspolrzednych_JakBladPogody()
    {
        var time = new FakeTime(Pasek.Start);
        var sensors = new FakeSensors();
        var log = new FileLog(Path.Combine(Path.GetTempPath(), "ss552-pasek-" + Guid.NewGuid().ToString("N"), "log.txt"));
        var strip = new Strip(sensors, time, () => throw new ConfigException("config.json zepsuty"), log);
        strip.Appear(Pasek.Knob("spotify"), "c2");

        var img = strip.Tick().ToList();
        time.Advance(TimeSpan.FromMilliseconds(200));
        img.AddRange(strip.Tick());

        Assert.Empty(sensors.Urls);
        Assert.Contains("нет данных", Pasek.Texts(Pasek.Last(img, "c2")!));
        Assert.Contains("[WRN]", File.ReadAllText(log.Path));
    }
}
