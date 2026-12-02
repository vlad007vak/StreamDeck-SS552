namespace Ss552.Core;

public static class Cmd
{
    /// <summary>Cytuje argument linii polecen wg zasad CommandLineToArgvW (tylko gdy trzeba).</summary>
    public static string Quote(string arg) => throw new NotImplementedException();
}

public static class GitRemote
{
    /// <summary>Adres origin -> adres strony repozytorium (bez danych logowania); null, gdy to nie adres sieciowy.</summary>
    public static string? ToWebUrl(string? remote) => throw new NotImplementedException();
}

public static class Solutions
{
    /// <summary>Plik rozwiazania w katalogu projektu: .slnx przed .sln; kilka -> pierwszy alfabetycznie + ostrzezenie.</summary>
    public static string? Pick(string directory, out string? warning) => throw new NotImplementedException();
}
