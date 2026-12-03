using System.Text.Json;

namespace Ss552.Tests;

[Trait("K", "K3.2")]
public class K3_02_Rejestracja
{
    [Theory]
    [InlineData("registerPlugin")]
    [InlineData("registerX")]
    public async Task PierwszyKomunikat_DokladnieRejestracja(string registerEvent)
    {
        await using var run = await PluginRun.StartAsync(registerEvent: registerEvent);

        using var doc = JsonDocument.Parse(run.Registration);
        var props = doc.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetString());
        Assert.Equal(new Dictionary<string, string?> { ["event"] = registerEvent, ["uuid"] = "TOKEN" }, props);
    }

    [Fact]
    public async Task PoRejestracji_CiszaBezZdarzen()
    {
        await using var run = await PluginRun.StartAsync();

        Assert.Equal(App.Ok, await run.CloseAsync());
        Assert.Single(run.Server.All);
    }
}
