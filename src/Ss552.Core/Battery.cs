namespace Ss552.Core;

/// <summary>Urzadzenia przycisku System 8 w kolejnosci cyklu (D59).</summary>
public enum BatteryDevice { Arctis, Razer }

/// <summary>Odczyt baterii (D61, D64): Percent null = niedostepne ("—"); NoProgram = brak HeadsetControl ("нет HC");
/// Unsure = Razer odpowiedzial 255, do sprawdzenia po 3 s (D65).</summary>
public sealed record BatteryReading(int? Percent, bool Charging = false, bool NoProgram = false, bool Unsure = false)
{
    public static BatteryReading None { get; } = new((int?)null);

    /// <summary>Tekst do logu (D58): "61 %", "61 % ladowanie", "—", "нет HC".</summary>
    public string Describe() => throw new NotImplementedException();
}

/// <summary>Wynik HeadsetControl 4.3.0 "-b -o json" (D61, Z7).</summary>
public static class HeadsetControl
{
    public const string Arguments = "-b -o json";
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    public static BatteryReading Parse(string? output) => throw new NotImplementedException();
}

/// <summary>Raporty feature Razer Viper V4 Pro (D63, D64, Z1): tylko odczyt poziomu 07/80 i ladowania 07/84.</summary>
public static class RazerProtocol
{
    public const int Length = 91; // ID raportu 0 + 90 B raportu Razer
    public const byte TransactionId = 0x1F;
    public const byte BatteryClass = 0x07;
    public const byte LevelId = 0x80;
    public const byte ChargingId = 0x84;
    public static readonly TimeSpan Wait = TimeSpan.FromMilliseconds(60);

    /// <summary>Interfejsy po kolei: odbiornik, przewod (D64).</summary>
    public static IReadOnlyList<string> Interfaces { get; } = ["vid_1532&pid_00e6&mi_03", "vid_1532&pid_00e5&mi_03"];

    public static byte[] Request(byte commandClass, byte commandId) => throw new NotImplementedException();

    /// <summary>arg[1] poprawnej odpowiedzi na to polecenie; null = brak odpowiedzi albo blad.</summary>
    public static int? Value(byte[]? response, byte commandClass, byte commandId) => throw new NotImplementedException();
}

/// <summary>Odczyt baterii urzadzen - tylko odczyt (D61-D64).</summary>
public sealed class BatteryReader(IPlatform platform, Func<string> headsetControlPath, FileLog log)
{
    public BatteryReading Read(BatteryDevice device) => device == BatteryDevice.Arctis ? Arctis() : Razer();

    public BatteryReading Arctis() => throw new NotImplementedException();

    public BatteryReading Razer() => throw new NotImplementedException();
}

/// <summary>Ikona System 8 jako SVG Tiny 126x126, wariant 1 (D66).</summary>
public static class BatterySvg
{
    public const int Size = 126;

    public static string Render(BatteryDevice device, BatteryReading reading) => throw new NotImplementedException();
}

/// <summary>Przycisk System 8 w pluginie (D59, D60, D65, D69). Tylko watek STA.</summary>
/// <param name="read">Odczyt urzadzenia (BatteryReader.Read).</param>
public sealed class BatteryButton(Func<BatteryDevice, BatteryReading> read, TimeProvider time, FileLog log)
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);
    public static readonly TimeSpan Recheck = TimeSpan.FromSeconds(3);

    public static bool Handles(string? action) => false;

    public BatteryDevice Device { get; private set; }

    public void Appear(string action, string context) { }

    public void Disappear(string context) { }

    /// <summary>keyDown: nastepne urzadzenie w cyklu, odczyt przy najblizszym Tick.</summary>
    public void Press() { }

    /// <summary>Obrazy do wyslania teraz (data URI SVG).</summary>
    public IReadOnlyList<StripImage> Tick() => [];

    /// <summary>Najblizszy termin odczytu; null = przycisk niewidoczny.</summary>
    public DateTimeOffset? Next() => null;
}
