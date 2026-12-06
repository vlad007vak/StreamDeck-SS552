using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ss552.Core;

/// <summary>Metody EC pomocnika (WMI MSI_ACPI, D48): pakiet 32 B na wejsciu, bajty wyniku ([0] = powodzenie).</summary>
public interface ICoolerEc
{
    byte[] GetData(byte[] packet);
    byte[] SetData(byte[] packet);
}

/// <summary>Blad komendy cooler: do logu sam komunikat, bez typu wyjatku (D52, D54).</summary>
public sealed class CoolerException(string message) : Exception(message);

/// <summary>Plik stanu pomocnika (D51): stan on / off / blad; brak = nie ma pliku albo jest nieczytelny.</summary>
public sealed record CoolerState(string Stan, string? Bajt = null, DateTime? Czas = null, string? Blad = null)
{
    public const string On = "on";
    public const string Off = "off";
    public const string Error = "blad";
    public const string None = "brak";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, // bajt tylko gdy odczytany, blad tylko przy bledzie
    };

    /// <summary>Odczyt bez wyjatku: brak pliku, pusty, uszkodzony, nieznany stan -> Stan = brak.</summary>
    public static CoolerState Read(string path)
    {
        try
        {
            // FileShare.Delete: odczyt nie blokuje zamiany pliku przez pomocnika (File.Move z nadpisaniem)
            using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var s = JsonSerializer.Deserialize<CoolerState>(f, Json);
            return s is { Stan: On or Off or Error, Czas: not null } ? s : new CoolerState(None);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new CoolerState(None);
        }
    }

    /// <summary>Zapis atomowy: plik tymczasowy w tym samym folderze -> zamiana. Folderu nie tworzy (ACL instalatora, D51).</summary>
    public static void Write(string path, CoolerState state)
    {
        var tmp = Path.Combine(Path.GetDirectoryName(path) ?? "", $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(tmp, JsonSerializer.SerializeToUtf8Bytes(state, Json)); // UTF-8 bez BOM
            File.Move(tmp, path, overwrite: true);
        }
        catch
        {
            try { File.Delete(tmp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            throw;
        }
    }
}

/// <summary>Logika ss552-cooler.exe (D49): tylko "toggle" / "stan"; zmienia wylacznie bit 7 bajtu EC 0x98.</summary>
public static class CoolerHelper
{
    private const byte Address = 0x98; // bajt EC z Cooler Boost (SPEC 7.0, Z2)
    private const byte Bit = 0x80;     // bit 7 - jedyny zmieniany (§5.9)

    /// <summary>Kod: 0 = ok, 1 = blad (w pliku stanu), 2 = zle argumenty (bez EC i bez pliku).</summary>
    public static int Run(string[] args, ICoolerEc ec, string stateFile)
    {
        if (args is not (["toggle"] or ["stan"])) return App.Usage;

        byte? value = null;
        CoolerState state;
        try
        {
            value = ReadByte(ec);
            if (args[0] == "toggle")
            {
                // XOR: inne bity z konstrukcji bez zmian; jeden zapis, bez ponowien
                var target = (byte)(value.Value ^ Bit);
                WriteByte(ec, target);
                value = ReadByte(ec);
                if (value != target) throw new InvalidOperationException($"po zapisie 0x{value:X2} zamiast 0x{target:X2}");
            }
            state = new CoolerState((value & Bit) != 0 ? CoolerState.On : CoolerState.Off, Hex(value.Value), DateTime.UtcNow);
        }
        catch (Exception e)
        {
            state = new CoolerState(CoolerState.Error, value is { } b ? Hex(b) : null, DateTime.UtcNow, e.Message);
        }

        try { CoolerState.Write(stateFile, state); }
        catch (Exception) { return App.Error; } // bez logu (D49): ss552 zobaczy brak odpowiedzi
        return state.Stan == CoolerState.Error ? App.Error : App.Ok;
    }

    private static byte ReadByte(ICoolerEc ec)
    {
        var r = ec.GetData(Packet(Address));
        if (r is not { Length: >= 2 } || r[0] == 0) throw new InvalidOperationException($"Get_Data(0x98) nieudany: {Dump(r)}");
        return r[1];
    }

    private static void WriteByte(ICoolerEc ec, byte value)
    {
        var r = ec.SetData(Packet(Address, value));
        if (r is not { Length: >= 1 } || r[0] == 0) throw new InvalidOperationException($"Set_Data(0x98, {Hex(value)}) nieudany: {Dump(r)}");
    }

    // Pakiet 32 B jak w MSI Center: [0] = adres, [1] = wartosc przy zapisie, reszta 0 (SPEC 7.0, Z5)
    private static byte[] Packet(params byte[] start)
    {
        var p = new byte[32];
        start.CopyTo(p, 0);
        return p;
    }

    private static string Hex(byte b) => $"0x{b:X2}";

    private static string Dump(byte[]? r) => r is null ? "(null)" : r.Length == 0 ? "(pusty)" : Convert.ToHexString(r, 0, Math.Min(r.Length, 4));
}

/// <summary>Strona ss552 (bez admina): uruchamia zadania pomocnika i czyta plik stanu (D52, D53).</summary>
public sealed class CoolerCommand(IPlatform platform, string stateFile)
{
    public const string ToggleTask = @"\StreamDeckSS552\Cooler toggle";
    public const string StateTask = @"\StreamDeckSS552\Cooler stan";

    private static readonly TimeSpan Fresh = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Poll = TimeSpan.FromMilliseconds(100);
    private const int Polls = 50; // 50 x 100 ms = 5 s

    /// <summary>Komenda cooler: przelacza i czeka na swiezy plik; blad -> CoolerException.</summary>
    public void Toggle()
    {
        var s = RunTask(ToggleTask) ?? throw new CoolerException($"brak pomocnika (zadanie {ToggleTask})");
        if (s.Stan == CoolerState.None) throw new CoolerException("brak odpowiedzi pomocnika w 5 s");
        if (s.Stan == CoolerState.Error) throw new CoolerException(s.Blad ?? "blad pomocnika");
    }

    /// <summary>Stan ikony: cooler-on / cooler-off / cooler-brak; swiezy plik -> bez uruchamiania pomocnika.</summary>
    public string Icon()
    {
        var s = CoolerState.Read(stateFile);
        if (s.Czas is not { } czas || (DateTime.UtcNow - czas).Duration() > Fresh)
            s = RunTask(StateTask) ?? new CoolerState(CoolerState.None);
        return s.Stan switch
        {
            CoolerState.On => "cooler-on",
            CoolerState.Off => "cooler-off",
            _ => "cooler-brak",
        };
    }

    // null = zadanie nie ruszylo (brak pomocnika); Stan brak = brak swiezego pliku w 5 s
    private CoolerState? RunTask(string task)
    {
        var start = DateTime.UtcNow;
        if (platform.RunHidden("schtasks.exe", $"/run /tn \"{task}\"", null, TimeSpan.FromSeconds(5)).ExitCode != 0) return null;
        for (var i = 0; ; i++)
        {
            var s = CoolerState.Read(stateFile);
            if (s.Stan != CoolerState.None && s.Czas >= start) return s;
            if (i == Polls) return new CoolerState(CoolerState.None);
            platform.Wait(Poll);
        }
    }
}
