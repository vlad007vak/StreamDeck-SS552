using System.Text.Json.Nodes;

namespace Ss552.Tests;

[Trait("K", "K5.9")]
public class K5_09_Plugin
{
    [Fact]
    public async Task WillAppearPokretla_SetImageSvg()
    {
        await using var run = await PasekRun.StartAsync();

        await run.SendAsync(PasekRun.Appear("master"));
        var m = run.NextImage("ctx-master");

        var payload = m["payload"]!.AsObject();
        Assert.Equal(0, (int)payload["target"]!);
        Assert.StartsWith(Pasek.DataPrefix, (string)payload["image"]!);
        var t = Pasek.Texts((string)payload["image"]!); // zegar: godzina (prawdziwa) + data
        Assert.Equal(2, t.Count);
        Assert.Matches(@"^\d\d:\d\d$", t[0]);
    }

    [Fact]
    public async Task Obrot_KomendaVolume_PotemOsd()
    {
        await using var run = await PasekRun.StartAsync(t => new KnobLevel(StripSvg.Label(t), 46, false));
        await run.SendAsync(PasekRun.Appear("master"));
        run.NextImage("ctx-master");

        await run.SendAsync(Probki.Rotate("master", 1));
        run.WaitForCalls(1);
        var m = run.NextImage("ctx-master");

        Assert.Equal(["volume", "master", "1"], run.Commands[0]);
        var t = Pasek.Texts((string)m["payload"]!["image"]!);
        Assert.Contains("Общая", t);
        Assert.Contains("46%", t);
    }

    [Fact]
    public async Task Nacisniecie_KomendaMute_PotemOsdWyciszony()
    {
        await using var run = await PasekRun.StartAsync(t => new KnobLevel(StripSvg.Label(t), 30, true));
        await run.SendAsync(PasekRun.Appear("spotify"));
        run.NextImage("ctx-spotify");

        await run.SendAsync(Probki.Dial("spotify"));
        run.WaitForCalls(1);
        var m = run.NextImage("ctx-spotify");

        Assert.Equal(["mute", "spotify"], run.Commands[0]);
        Assert.Contains("выкл", Pasek.Texts((string)m["payload"]!["image"]!));
    }

    [Fact]
    public async Task PrzyciskKeyDown_BezSetImage()
    {
        await using var run = await PasekRun.StartAsync();

        await run.SendAsync(Probki.Key("app-claude"));
        run.WaitForCalls(1);

        Assert.Throws<TimeoutException>(() => run.Server.Next(TimeSpan.FromMilliseconds(500)));
        Assert.Equal(["app", "claude"], run.Commands[0]);
    }

    [Fact]
    public async Task WillDisappear_KoniecObrazow()
    {
        await using var run = await PasekRun.StartAsync();
        await run.SendAsync(PasekRun.Appear("master"));
        run.NextImage("ctx-master");

        await run.SendAsync(PasekRun.Disappear("master"));
        await run.SendAsync(Probki.Rotate("master", 1));
        run.WaitForCalls(1);

        Assert.Throws<TimeoutException>(() => run.Server.Next(TimeSpan.FromMilliseconds(500)));
    }

    // Zmiana 2026-12-05 (R5.2, Wlad): trojkat showAlert zaslania segment paska - pokretla tylko OSD
    [Fact]
    public async Task BladKomendyPokretla_OsdBezShowAlert()
    {
        await using var run = await PasekRun.StartAsync(t => new KnobLevel(StripSvg.Label(t), null, false));
        run.Handler = _ => App.Error;
        await run.SendAsync(PasekRun.Appear("discord"));
        run.NextImage("ctx-discord");

        await run.SendAsync(Probki.Rotate("discord", 1));
        var m = JsonNode.Parse(run.Server.Next(PasekRun.Timeout))!.AsObject();

        Assert.Equal("setImage", (string?)m["event"]);
        Assert.Contains("нет звука", Pasek.Texts((string)m["payload"]!["image"]!));
        await run.SendAsync(Probki.Dial("discord"));
        run.WaitForCalls(2);
        Assert.DoesNotContain(run.Server.All, s => s.Contains("showAlert"));
    }

    [Fact]
    public async Task BladKomendyPrzycisku_ShowAlertJakDotad()
    {
        await using var run = await PasekRun.StartAsync();
        run.Handler = _ => App.Error;

        await run.SendAsync(Probki.Key("vs", "k-vs"));
        var m = JsonNode.Parse(run.Server.Next(PasekRun.Timeout))!.AsObject();

        Assert.Equal("showAlert", (string?)m["event"]);
        Assert.Equal("k-vs", (string?)m["context"]);
    }

    [Fact]
    public async Task WszystkoZJednegoWatku_BezBledowPrzySerii()
    {
        await using var run = await PasekRun.StartAsync();
        foreach (var t in PluginActions.KnobTargets) await run.SendAsync(PasekRun.Appear(t));
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (run.Server.All.Count(m => m.Contains("\"setImage\"")) < 4)
        {
            Assert.True(sw.Elapsed < PasekRun.Timeout, "brak 4 obrazow po willAppear");
            Thread.Sleep(20);
        }

        for (var i = 0; i < 100; i++)
            await run.SendAsync(Probki.Rotate(PluginActions.KnobTargets[i % 4], i % 2 == 0 ? 1 : -1));
        Thread.Sleep(2500); // takze odswiezenie CPU / GPU po 2 s

        Assert.NotEmpty(run.Sensors.Threads);
        Assert.All(run.Sensors.Threads, name => Assert.Equal("ss552-plugin", name));
        Assert.DoesNotContain("[ERR]", run.LogText);
        Assert.All(run.Server.All, m => JsonNode.Parse(m));
    }

    [Fact]
    public async Task App_TrybPluginuZCzujnikami_PasekIPoziomZAudio()
    {
        using var env = Stanowisko.Env(Stanowisko.Gs3);
        env.A.Volume[Stanowisko.Gs3] = 0.50f;
        var sensors = new FakeSensors();
        await using var server = new FakeStreamStation();
        var app = new App(env.P, env.Paths, TestEnv.ExePath, env.A, sensors);
        var result = Task.Run(() => app.Run(Probki.Args(server.Port)));
        await server.AcceptAsync(PasekRun.Timeout);
        server.Next(PasekRun.Timeout); // rejestracja

        await server.SendAsync(PasekRun.Appear("master"));
        await server.SendAsync(Probki.Rotate("master", 1));

        var texts = new List<string>();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!texts.Contains("52%"))
        {
            var left = PasekRun.Timeout - sw.Elapsed;
            if (left <= TimeSpan.Zero) throw new TimeoutException("brak OSD 52%: " + string.Join(" | ", texts));
            var m = JsonNode.Parse(server.Next(left))!.AsObject();
            if ((string?)m["event"] == "setImage") texts = Pasek.Texts((string)m["payload"]!["image"]!);
        }

        Assert.Contains("Общая", texts);
        Assert.Equal(0.52f, env.A.GetVolume(Stanowisko.Gs3), 3);
        await server.CloseAsync();
        Assert.Equal(App.Ok, await result.WaitAsync(TimeSpan.FromSeconds(2)));
    }
}
