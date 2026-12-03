using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Net.WebSockets;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

// Sonda E3.0 (jednorazowa): loguje wszystko, co Stream Station wysyla do pluginu, i testuje wyswietlanie na SS-552.
// Wynik idzie do SPEC czesci 3; wlasciwy plugin powstaje od nowa w ss552.exe (testy K3.x przed kodem).

var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "StreamDeckSS552", "sonda.log");
Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
var json = new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

if (args is ["--ikony", var dir])
{
    File.WriteAllBytes(Path.Combine(dir, "icon.png"), Png(72, 72, "S", Color.DarkSlateBlue));
    File.WriteAllBytes(Path.Combine(dir, "key.png"), Png(126, 126, "stan 0", Color.DarkSlateBlue));
    File.WriteAllBytes(Path.Combine(dir, "key2.png"), Png(126, 126, "stan 1", Color.DarkRed));
    return 0;
}

Log("ARGS " + JsonSerializer.Serialize(args, json));
if (Arg("-port") is not { } port || Arg("-pluginUUID") is not { } uuid || Arg("-registerEvent") is not { } reg)
{
    Log("BLAD: brak -port / -pluginUUID / -registerEvent");
    return 1;
}

using var ws = new ClientWebSocket();
var steps = new Dictionary<string, int>(); // context -> ostatni numer testu
var ticks = new Dictionary<string, int>(); // context -> suma tickow pokretla
try
{
    await ws.ConnectAsync(new Uri($"ws://127.0.0.1:{port}"), CancellationToken.None);
    await Send(new() { ["event"] = reg, ["uuid"] = uuid });
    var buf = new byte[64 * 1024];
    while (ws.State == WebSocketState.Open)
    {
        using var ms = new MemoryStream();
        WebSocketReceiveResult r;
        do { r = await ws.ReceiveAsync(buf, CancellationToken.None); ms.Write(buf, 0, r.Count); } while (!r.EndOfMessage);
        if (r.MessageType == WebSocketMessageType.Close) break;
        var text = Encoding.UTF8.GetString(ms.ToArray());
        Log("IN  " + text);
        try { await Handle(JsonNode.Parse(text)!); }
        catch (Exception e) { Log("BLAD obslugi: " + e.Message); }
    }
    Log($"KONIEC {ws.CloseStatus} {ws.CloseStatusDescription}");
    return 0;
}
catch (Exception e)
{
    Log("BLAD polaczenia: " + e);
    return 2;
}

async Task Handle(JsonNode m)
{
    if ((string?)m["context"] is not { } c) return;
    var action = (string?)m["action"] ?? "";
    var p = m["payload"];
    switch ((string?)m["event"])
    {
        case "willAppear":
            var (w, h) = action.EndsWith(".key") ? (126, 126) : action.EndsWith(".knob") ? (200, 100) : (800, 100);
            await Image(c, PngUrl(w, h, (string?)p?["controller"] ?? "?", Color.DarkSlateBlue));
            await Title(c, action[(action.LastIndexOf('.') + 1)..]);
            break;
        case "keyDown":
        case "dialDown":
            await Test(c, steps[c] = steps.GetValueOrDefault(c) % 9 + 1);
            break;
        case "dialRotate":
            ticks[c] = ticks.GetValueOrDefault(c) + ((int?)p?["ticks"] ?? 0);
            await Title(c, $"Σ{ticks[c]}");
            break;
        case "touchTap":
            await Title(c, $"tap {p?["tapPos"]?.ToJsonString()} {p?["hold"]?.ToJsonString()}");
            break;
    }
}

// Kolejne nacisniecie = kolejny test; numer widac w tytule i na obrazku
async Task Test(string c, int n)
{
    switch (n)
    {
        case 1: await SetState(c, 0); await Image(c, PngUrl(126, 126, "", Color.Black)); await Title(c, "1 Привет"); break;
        case 2: await Image(c, PngUrl(126, 126, "2", Color.DarkGreen)); await Title(c, ""); break;
        case 3: await Image(c, PngUrl(200, 100, "3", Color.DarkOrange)); await Title(c, ""); break;
        case 4: await Image(c, PngUrl(800, 100, "4", Color.Teal)); await Title(c, ""); break;
        case 5: await Image(c, SvgUrl()); await Title(c, ""); break;
        case 6: await Title(c, "6"); await Send(new() { ["event"] = "setFeedback", ["context"] = c, ["payload"] = new JsonObject { ["title"] = "FB", ["value"] = "42%" } }); break;
        case 7: await SetState(c, 1); await Title(c, "7 stan1"); break;
        case 8: await Title(c, "8 ok"); await Send(new() { ["event"] = "showOk", ["context"] = c }); break;
        case 9: await Title(c, "9 alert"); await Send(new() { ["event"] = "showAlert", ["context"] = c }); break;
    }
}

Task Title(string c, string t) => Send(new() { ["event"] = "setTitle", ["context"] = c, ["payload"] = new JsonObject { ["title"] = t, ["target"] = 0 } });
Task Image(string c, string url) => Send(new() { ["event"] = "setImage", ["context"] = c, ["payload"] = new JsonObject { ["image"] = url, ["target"] = 0 } });
Task SetState(string c, int s) => Send(new() { ["event"] = "setState", ["context"] = c, ["payload"] = new JsonObject { ["state"] = s } });

async Task Send(JsonObject o)
{
    var s = o.ToJsonString(json);
    Log("OUT " + (s.Length > 300 ? s[..300] + $"...(+{s.Length - 300})" : s));
    await ws.SendAsync(Encoding.UTF8.GetBytes(s), WebSocketMessageType.Text, true, CancellationToken.None);
}

string? Arg(string name)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

void Log(string s) => File.AppendAllText(logPath, $"{DateTime.Now:HH:mm:ss.fff} {s}{Environment.NewLine}");

static string PngUrl(int w, int h, string label, Color bg) => "data:image/png;base64," + Convert.ToBase64String(Png(w, h, label, bg));

// Ramka + kolo + rozmiar: kolo jako elipsa = zle proporcje, brak ramki = przyciecie
static byte[] Png(int w, int h, string label, Color bg)
{
    using var bmp = new Bitmap(w, h);
    using (var g = Graphics.FromImage(bmp))
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(bg);
        using var pen = new Pen(Color.White, 3);
        g.DrawRectangle(pen, 1, 1, w - 3, h - 3);
        int d = Math.Min(w, h) - 14;
        g.DrawEllipse(pen, (w - d) / 2, (h - d) / 2, d, d);
        using var font = new Font("Segoe UI", Math.Max(9, Math.Min(w, h) / 6f), FontStyle.Bold, GraphicsUnit.Pixel);
        var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        g.DrawString($"{label}\n{w}x{h}", font, Brushes.White, new RectangleF(0, 0, w, h), center);
    }
    using var ms = new MemoryStream();
    bmp.Save(ms, ImageFormat.Png);
    return ms.ToArray();
}

static string SvgUrl() => "data:image/svg+xml;base64," + Convert.ToBase64String(Encoding.UTF8.GetBytes(
    "<svg xmlns='http://www.w3.org/2000/svg' width='126' height='126'><rect width='126' height='126' fill='#552288'/>" +
    "<circle cx='63' cy='63' r='50' fill='none' stroke='white' stroke-width='4'/>" +
    "<text x='63' y='72' font-size='26' font-family='Segoe UI' fill='white' text-anchor='middle'>5 SVG</text></svg>"));
