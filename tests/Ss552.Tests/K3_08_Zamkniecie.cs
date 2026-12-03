namespace Ss552.Tests;

[Trait("K", "K3.8")]
public class K3_08_Zamkniecie
{
    [Fact]
    public async Task HostZamykaPolaczenie_Kod0W2s()
    {
        await using var run = await PluginRun.StartAsync();

        Assert.Equal(App.Ok, await run.CloseAsync());
    }

    [Fact]
    public async Task HostZrywaPolaczenie_KodBleduILog()
    {
        await using var run = await PluginRun.StartAsync();

        run.Server.Abort();
        var kod = await run.Result.WaitAsync(TimeSpan.FromSeconds(2));

        Assert.NotEqual(App.Ok, kod);
        Assert.Contains("[ERR]", run.LogText);
    }

    [Fact]
    public async Task BrakSerwera_KodBleduILog()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ss552-plugin-" + Guid.NewGuid().ToString("N"));
        var log = new FileLog(Path.Combine(dir, "log.txt"));
        var wolnyPort = FakeStreamStation.FreePort();
        try
        {
            var kod = await new PluginHost(_ => App.Ok, log)
                .RunAsync(new PluginArgs(wolnyPort, "TOKEN", "registerPlugin", null))
                .WaitAsync(TimeSpan.FromSeconds(10));

            Assert.NotEqual(App.Ok, kod);
            Assert.Contains("[ERR]", File.ReadAllText(log.Path));
            Assert.Contains(wolnyPort.ToString(), File.ReadAllText(log.Path));
        }
        finally
        {
            try { Directory.Delete(dir, recursive: true); } catch (IOException) { }
        }
    }

    [Fact]
    public async Task StartIZamkniecie_WLogu_D17()
    {
        await using var run = await PluginRun.StartAsync();

        await run.CloseAsync();

        Assert.Contains(run.Server.Port.ToString(), run.LogText);
        Assert.True(run.LogText.Split('\n').Count(l => l.Contains("[INF]")) >= 2, "brak wpisow startu i zamkniecia");
        Assert.DoesNotContain("[ERR]", run.LogText);
    }
}
