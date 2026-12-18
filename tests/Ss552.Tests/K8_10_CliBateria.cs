using System.Text.Json;
using static Ss552.Tests.Bat;

namespace Ss552.Tests;

/// <summary>CLI "ss552 bateria": jeden wpis [INF] z obu urzadzen, kod 0 (D58).</summary>
[Trait("K", "K8.10")]
public sealed class K8_10_CliBateria : IDisposable
{
    private readonly TestEnv env = new();

    public void Dispose() => env.Dispose();

    // HeadsetControl w katalogu testu (nigdy prawdziwy z Program Files)
    private void Hc(string? wynik)
    {
        var path = wynik is null ? Path.Combine(env.Dir, "brak", "hc.exe") : env.MakeFile(env.Dir, "hc.exe");
        env.WriteConfig(JsonSerializer.Serialize(new { headsetControl = path }));
        env.P.RunHiddenHandler = (_, _) => new ProcessResult(0, wynik ?? "");
    }

    private string[] Wpisy() => [.. env.Log.Split('\n').Where(l => l.Contains("bateria", StringComparison.Ordinal))];

    [Theory]
    [InlineData("dostepne", "arctis 61 % | razer 64 %")]
    [InlineData("ladowanie", "arctis 61 % ladowanie | razer 64 % ladowanie")]
    [InlineData("niedostepne", "arctis — | razer —")]
    [InlineData("brak HC", "arctis нет HC | razer —")]
    public void JedenWpisInf_Kod0(string stan, string tekst)
    {
        switch (stan)
        {
            case "dostepne": Hc(HcDostepne); env.P.HidHandler = Odbiornik(0xA4); break;
            case "ladowanie": Hc(HcLadowanie); env.P.HidHandler = Odbiornik(0xA4, 1); break;
            case "niedostepne": Hc(HcWylaczone); env.P.HidHandler = Odbiornik(0, 0, 0x04); break;
            default: Hc(null); break;
        }

        Assert.Equal(App.Ok, env.Run("bateria"));

        var wpis = Assert.Single(Wpisy());
        Assert.Contains("[INF]", wpis);
        Assert.EndsWith("bateria: " + tekst, wpis.TrimEnd('\r'));
        Assert.Empty(env.P.Starts);
    }

    [Fact]
    public void NieznanyArgument_Kod2_BezOdczytu()
    {
        Hc(HcDostepne);

        Assert.Equal(App.Usage, env.Run("bateria", "mysz"));

        Assert.Empty(env.P.Hidden);
        Assert.Empty(env.P.HidRequests);
    }
}
