namespace Ss552.Core;

/// <summary>Log do pliku; powyzej 1 MB -> log.old.txt (SPEC D5). Nigdy nie rzuca wyjatku.</summary>
public sealed class FileLog(string path)
{
    public const long MaxBytes = 1024 * 1024;

    public string Path { get; } = path;

    public void Info(string message) => Write("INF", message);
    public void Warn(string message) => Write("WRN", message);
    public void Error(string message) => Write("ERR", message);

    private void Write(string level, string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{level}] {message.ReplaceLineEndings(" | ")}{Environment.NewLine}";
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
