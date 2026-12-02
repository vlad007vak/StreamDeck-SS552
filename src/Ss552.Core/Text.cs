using System.Text;
using System.Text.RegularExpressions;

namespace Ss552.Core;

public static class Cmd
{
    /// <summary>Cytuje argument linii polecen wg zasad CommandLineToArgvW (tylko gdy trzeba).</summary>
    public static string Quote(string arg)
    {
        if (arg.Length > 0 && arg.IndexOfAny([' ', '\t', '\n', '\v', '"']) < 0) return arg;
        var sb = new StringBuilder("\"");
        var slashes = 0;
        foreach (var c in arg)
        {
            if (c == '\\') { slashes++; continue; }
            // backslashe przed cudzyslowem trzeba podwoic
            sb.Append('\\', c == '"' ? slashes * 2 + 1 : slashes).Append(c);
            slashes = 0;
        }
        return sb.Append('\\', slashes * 2).Append('"').ToString();
    }
}

public static partial class GitRemote
{
    private static readonly string[] UrlSchemes = ["http", "https", "ssh", "git", "git+ssh"];

    // scp: [user@]host:sciezka; host >= 2 znaki, zeby "C:\..." nie byl hostem
    [GeneratedRegex(@"^(?:[^@/\\\s]+@)?(?<host>[^:/\\\s]{2,}):(?<path>[^\\].*)$")]
    private static partial Regex ScpLike();

    /// <summary>Adres origin -> adres strony repozytorium (bez danych logowania); null, gdy to nie adres sieciowy.</summary>
    public static string? ToWebUrl(string? remote)
    {
        var r = remote?.Trim();
        if (string.IsNullOrEmpty(r)) return null;

        string baseUrl, path;
        if (r.Contains("://", StringComparison.Ordinal))
        {
            if (!Uri.TryCreate(r, UriKind.Absolute, out var uri) || !UrlSchemes.Contains(uri.Scheme)) return null;
            baseUrl = uri.Scheme is "http" or "https"
                ? $"{uri.Scheme}://{uri.Authority}" // Authority: host[:port] bez loginu i tokenu
                : "https://" + uri.Host; // port ssh nie dotyczy strony WWW
            path = uri.AbsolutePath;
        }
        else
        {
            var m = ScpLike().Match(r);
            if (!m.Success) return null;
            baseUrl = "https://" + m.Groups["host"].Value;
            path = m.Groups["path"].Value;
        }

        path = path.Trim('/');
        if (path.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) path = path[..^4].TrimEnd('/');
        return path.Length == 0 ? baseUrl : $"{baseUrl}/{path}";
    }
}

public static class Solutions
{
    /// <summary>Plik rozwiazania w katalogu projektu: .slnx przed .sln; kilka -> pierwszy alfabetycznie + ostrzezenie.</summary>
    public static string? Pick(string directory, out string? warning)
    {
        warning = null;
        foreach (var ext in new[] { ".slnx", ".sln" })
        {
            // dokladne rozszerzenie: wzorzec "*.sln" lapie tez .slnx
            var files = Directory.EnumerateFiles(directory, "*" + ext)
                .Where(f => string.Equals(Path.GetExtension(f), ext, StringComparison.OrdinalIgnoreCase))
                .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (files.Count == 0) continue;
            if (files.Count > 1)
                warning = $"kilka plikow {ext} w {directory}; wybrany {Path.GetFileName(files[0])}";
            return files[0];
        }
        return null;
    }
}
