namespace Ss552.Core;

/// <summary>Log do pliku; powyzej 1 MB -> log.old.txt (SPEC D5). Nigdy nie rzuca wyjatku.</summary>
public sealed class FileLog(string path)
{
    public const long MaxBytes = 1024 * 1024;

    public string Path { get; } = path;

    public void Info(string message) => Write("INF", message);
    public void Warn(string message) => Write("WRN", message);
    public void Error(string message) => Write("ERR", message);

    private readonly object gate = new();
    private string? last;
    private int repeats;

    // Kolejne identyczne wpisy -> jeden + licznik przed nastepnym innym (D47: obroty pokretla bez dzwieku)
    private void Write(string level, string message)
    {
        var text = $"[{level}] {message.ReplaceLineEndings(" | ")}";
        lock (gate)
        {
            if (text == last)
            {
                repeats++;
                return;
            }
            if (repeats > 0) Append($"[INF] poprzedni wpis powtorzony {repeats} razy");
            (last, repeats) = (text, 0);
            Append(text);
        }
    }

    private void Append(string text)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {text}{Environment.NewLine}";
        // Kilka prob: dwa szybkie nacisniecia = dwa procesy piszace naraz
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var dir = System.IO.Path.GetDirectoryName(Path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var info = new FileInfo(Path);
                if (info.Exists && info.Length > MaxBytes)
                {
                    var old = System.IO.Path.Combine(dir ?? "",
                        System.IO.Path.GetFileNameWithoutExtension(Path) + ".old" + System.IO.Path.GetExtension(Path));
                    File.Move(Path, old, overwrite: true);
                }
                File.AppendAllText(Path, line);
                return;
            }
            catch (IOException) { Thread.Sleep(30); }
            catch (Exception) { return; } // log nie moze przerwac komendy
        }
    }
}
