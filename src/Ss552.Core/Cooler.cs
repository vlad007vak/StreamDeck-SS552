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

    /// <summary>Odczyt bez wyjatku: brak pliku, pusty, uszkodzony, nieznany stan -> Stan = brak.</summary>
    public static CoolerState Read(string path) => throw new NotImplementedException();

    /// <summary>Zapis atomowy: plik tymczasowy w tym samym folderze -> zamiana. Folderu nie tworzy (ACL instalatora, D51).</summary>
    public static void Write(string path, CoolerState state) => throw new NotImplementedException();
}

/// <summary>Logika ss552-cooler.exe (D49): tylko "toggle" / "stan"; zmienia wylacznie bit 7 bajtu EC 0x98.</summary>
public static class CoolerHelper
{
    /// <summary>Kod: 0 = ok, 1 = blad (w pliku stanu), 2 = zle argumenty (bez EC i bez pliku).</summary>
    public static int Run(string[] args, ICoolerEc ec, string stateFile) => throw new NotImplementedException();
}

/// <summary>Strona ss552 (bez admina): uruchamia zadania pomocnika i czyta plik stanu (D52, D53).</summary>
public sealed class CoolerCommand(IPlatform platform, string stateFile)
{
    /// <summary>Komenda cooler: przelacza i czeka na swiezy plik; blad -> CoolerException.</summary>
    public void Toggle() => throw new NotImplementedException();

    /// <summary>Stan ikony: cooler-on / cooler-off / cooler-brak.</summary>
    public string Icon() => throw new NotImplementedException();
}
