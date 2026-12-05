namespace Ss552.Tests;

[Trait("K", "K5.10")]
public class K5_10_Konfig
{
    [Fact]
    public void StaryConfigBezWeather_DomyslnieKoszalin()
    {
        var c = ConfigLoader.Parse("""{ "project": "C:\\Projects\\X" }""");

        Assert.Equal(54.19, c.Weather.Latitude, 6);
        Assert.Equal(16.17, c.Weather.Longitude, 6);
    }

    [Fact]
    public void WlasneWspolrzedne_ResztaZSzablonu()
    {
        var c = ConfigLoader.Parse("""{ "weather": { "latitude": 52.41 } }""");

        Assert.Equal(52.41, c.Weather.Latitude, 6);
        Assert.Equal(16.17, c.Weather.Longitude, 6);
    }

    [Fact]
    public void ZlyTyp_BladZNazwaKlucza()
    {
        var e = Assert.Throws<ConfigException>(() => ConfigLoader.Parse("""{ "weather": { "latitude": "abc" } }"""));

        Assert.Contains("latitude", e.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Szablon_MaSekcjeWeatherZKomentarzem()
    {
        Assert.Contains("\"weather\"", ConfigLoader.Template);
        Assert.Contains("\"latitude\": 54.19", ConfigLoader.Template);
        Assert.Contains("\"longitude\": 16.17", ConfigLoader.Template);
    }

    [Fact]
    public void NowyPlikZSzablonu_ZawieraWeather()
    {
        using var env = new TestEnv();

        var c = ConfigLoader.Load(env.Paths.ConfigFile);

        Assert.Equal(54.19, c.Weather.Latitude, 6);
        Assert.Contains("\"weather\"", File.ReadAllText(env.Paths.ConfigFile));
    }
}
