using System.Text.Json;

namespace Ss552.Tests;

[Trait("K", "K3.6")]
public class K3_06_Bledy
{
    private static Dictionary<string, string?> Pola(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString());
    }

    private static Dictionary<string, string?> Alert(string context) =>
        new() { ["event"] = "showAlert", ["context"] = context };

    [Fact]
    public async Task KodBledu_ShowAlertNaTejAkcji()
    {
        await using var run = await PluginRun.StartAsync(_ => App.Error);

        await run.SendAsync(Probki.Key("vs", context: "ctx-vs"));

        Assert.Equal(Alert("ctx-vs"), Pola(run.Server.Next(PluginRun.Timeout)));
    }

    [Fact]
    public async Task KodUsage_TezShowAlert()
    {
        await using var run = await PluginRun.StartAsync(_ => App.Usage);

        await run.SendAsync(Probki.Rotate("spotify", 1));

        Assert.Equal(Alert("ctx-spotify"), Pola(run.Server.Next(PluginRun.Timeout)));
    }

    [Fact]
    public async Task Wyjatek_ShowAlert_KolejneZdarzeniaObsluzone()
    {
        await using var run = await PluginRun.StartAsync(args =>
            args[0] == "github" ? throw new InvalidOperationException("bum") : App.Ok);

        await run.SendAsync(Probki.Key("github", context: "ctx-gh"));
        Assert.Equal(Alert("ctx-gh"), Pola(run.Server.Next(PluginRun.Timeout)));
        await run.SendAsync(Probki.Key("desktop"));
        run.WaitForCalls(2);

        Assert.Equal([["github"], ["desktop"]], run.Commands);
    }

    [Fact]
    public async Task Sukces_NicNieWyslane()
    {
        await using var run = await PluginRun.StartAsync();

        await run.SendAsync(Probki.Key("desktop"));
        await run.SendAsync(Probki.Dial("master"));
        run.WaitForCalls(2);
        Assert.Equal(App.Ok, await run.CloseAsync());

        Assert.Equal([run.Registration], run.Server.All);
    }
}
