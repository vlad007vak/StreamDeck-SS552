namespace Ss552.Tests;

/// <summary>Pomocnicy czesci 8: odpowiedzi HeadsetControl i Razer (Z2, Z3, Z7), czytnik na falszywej platformie.</summary>
internal static class Bat
{
    public const string Akcja = PluginActions.Prefix + "bateria";
    public const string SvgPrefix = "data:image/svg+xml;base64,";

    // Skrocone prawdziwe odpowiedzi "headsetcontrol -b -o json" 4.3.0 (Z7; equalizer / capabilities pominiete)
    public static string Hc(string status, int level, string deviceStatus = "success") => $$"""
        {
          "name": "HeadsetControl",
          "version": "4.3.0",
          "api_version": "1.9",
          "hidapi_version": "0.15.0",
          "device_count": 1,
          "devices": [
            {
              "status": "{{deviceStatus}}",
              "device": "SteelSeries Arctis Nova 7",
              "vendor": "SteelSeries",
              "product": "Arctis Nova 7 Gen 2",
              "id_vendor": "0x1038",
              "id_product": "0x227e",
              "capabilities": ["CAP_SIDETONE", "CAP_BATTERY_STATUS"],
              "battery": {
                "status": "{{status}}",
                "level": {{level}}
              },
              "chatmix": 0
            }
          ]
        }
        """;

    public static readonly string HcDostepne = Hc("BATTERY_AVAILABLE", 61);
    public static readonly string HcLadowanie = Hc("BATTERY_CHARGING", 61);
    public static readonly string HcWylaczone = Hc("BATTERY_UNAVAILABLE", -1, "partial");
    public const string HcBezUrzadzen = """{"name": "HeadsetControl", "version": "4.3.0", "api_version": "1.9", "hidapi_version": "0.15.0", "device_count": 0, "devices": []}""";

    /// <summary>Odpowiedz Razer jak z HidD_GetFeature (91 B, [0] = ID raportu 0): status, tid 0x1F, rozmiar 2, polecenie, arg[0] = 0, arg[1].</summary>
    public static byte[] Razer(byte arg1, byte status = 0x02, byte cls = 0x07, byte id = 0x80, bool zlaCrc = false)
    {
        var b = new byte[91];
        b[1] = status; b[2] = 0x1F; b[6] = 2; b[7] = cls; b[8] = id; b[10] = arg1;
        byte crc = 0;
        for (var i = 3; i < 89; i++) crc ^= b[i];
        b[89] = zlaCrc ? (byte)(crc ^ 0xFF) : crc;
        return b;
    }

    /// <summary>Odbiornik odpowiada poziomem i ladowaniem (inne interfejsy - brak).</summary>
    public static Func<string, byte[], byte[]?> Odbiornik(byte poziom, byte ladowanie = 0, byte status = 0x02) => (match, req) =>
        match.Contains("pid_00e6", StringComparison.Ordinal) ? Razer(req[8] == 0x80 ? poziom : ladowanie, status, req[7], req[8]) : null;

    public static string Svg(BatteryDevice d, BatteryReading r) => StripSvg.DataUri(BatterySvg.Render(d, r));
}

/// <summary>BatteryReader na falszywej platformie; HeadsetControl = pusty plik w katalogu testu.</summary>
internal sealed class CzytnikEnv : IDisposable
{
    public TestEnv Env { get; } = new();
    public FakePlatform P => Env.P;
    public string HcPath { get; set; }
    public FileLog Log { get; }
    public BatteryReader Reader { get; }

    public CzytnikEnv()
    {
        HcPath = Env.MakeFile(Env.Dir, "headsetcontrol.exe");
        Log = new FileLog(Path.Combine(Env.Dir, "log.txt"));
        Reader = new BatteryReader(P, () => HcPath, Log);
    }

    public string LogText => File.Exists(Log.Path) ? File.ReadAllText(Log.Path) : "";

    public void Dispose() => Env.Dispose();
}
