using static Ss552.Tests.Gest;

namespace Ss552.Tests;

/// <summary>Powiadomienia Core Audio z obcych watkow -> odczyt i wysylka na watku pluginu; Watch raz na start (D41).</summary>
[Trait("K", "K6.7")]
public class K6_07_Watki
{
    [Fact]
    public async Task PowiadomienieZObcegoWatku_OdczytNaWatkuPluginu()
    {
        await using var run = await StanRun.StartAsync();
        await run.SendAsync(Appear("mic", "ctx-mic"));
        run.NextImage("ctx-mic");

        run.State["mic"] = "mic-off";
        await Task.Run(run.Audio.Notify);
        run.NextImage("ctx-mic");

        Assert.NotEmpty(run.ReadThreads);
        Assert.All(run.ReadThreads, n => Assert.Equal("ss552-plugin", n));
    }

    [Fact]
    public async Task StoPowiadomien_GdyWatekZajety_MaloOdczytow_JedenObraz()
    {
        await using var run = await StanRun.StartAsync();
        using var zwolnij = new ManualResetEventSlim();
        run.Handler = a =>
        {
            if (a[0] == "app") zwolnij.Wait(TimeSpan.FromSeconds(5));
            return App.Ok;
        };
        await run.SendAsync(Appear("mic", "ctx-mic"));
        run.NextImage("ctx-mic");

        await run.SendAsync(Probki.Key("app-claude", "k-app"));
        run.WaitForCalls(1);
        var przed = run.Reads;
        run.State["mic"] = "mic-off";
        await Task.Run(() =>
        {
            for (var i = 0; i < 100; i++) run.Audio.Notify();
        });
        zwolnij.Set();

        run.NextImage("ctx-mic");
        run.None("setImage", "ctx-mic", TimeSpan.FromMilliseconds(400));
        Assert.InRange(run.Reads - przed, 1, 3);
    }

    [Fact]
    public async Task Watch_RazPoStarcie_ZwolnionePrzyKoncu()
    {
        await using var run = await StanRun.StartAsync();
        StanRun.WaitUntil(() => run.Audio.WatchCalls == 1, "brak Watch");

        await run.Server.CloseAsync();
        Assert.Equal(App.Ok, await run.Result.WaitAsync(TimeSpan.FromSeconds(3)));

        Assert.Equal(1, run.Audio.WatchCalls);
        Assert.Equal(1, run.Audio.WatchDisposals);
    }

    [Fact]
    public async Task WatchRzuca_ErrWLogu_PluginDzialaDalej()
    {
        await using var run = await StanRun.StartAsync(r => r.Audio.WatchError = new InvalidOperationException("brak COM"));

        await run.SendAsync(Probki.Key("app-claude", "k-app"));
        run.WaitForCalls(1);

        Assert.Contains("[ERR]", run.LogText);
        Assert.Contains("brak COM", run.LogText);
    }

    [Fact]
    public async Task App_TrybPluginu_WatchIIkonaStanu()
    {
        using var env = Stanowisko.Env();
        await using var server = new FakeStreamStation();
        var app = new App(env.P, env.Paths, TestEnv.ExePath, env.A);
        var wynik = Task.Run(() => app.Run(Probki.Args(server.Port)));
        await server.AcceptAsync(StanRun.Timeout);
        server.Next(StanRun.Timeout); // rejestracja
        StanRun.WaitUntil(() => env.A.WatchCalls == 1, "brak Watch w trybie pluginu");

        await server.SendAsync(Appear("mic", "ctx-mic"));
        Assert.Equal(PngUri("mic-on"), Obraz(server, "ctx-mic"));

        env.A.Mute[Stanowisko.MicFifine] = true;
        env.A.Notify();
        Assert.Equal(PngUri("mic-off"), Obraz(server, "ctx-mic"));

        await server.CloseAsync();
        Assert.Equal(App.Ok, await wynik.WaitAsync(TimeSpan.FromSeconds(3)));
        Assert.Equal(1, env.A.WatchDisposals);
    }

    [Fact]
    public void Cli_BezWatch()
    {
        using var env = Stanowisko.Env();

        Assert.Equal(App.Ok, env.Run("mic"));
        Assert.Equal(0, env.A.WatchCalls);
    }

    private static string? Obraz(FakeStreamStation server, string context)
    {
        while (true)
        {
            var m = System.Text.Json.Nodes.JsonNode.Parse(server.Next(StanRun.Timeout))!.AsObject();
            if ((string?)m["event"] == "setImage" && (string?)m["context"] == context) return (string?)m["payload"]!["image"];
        }
    }
}
