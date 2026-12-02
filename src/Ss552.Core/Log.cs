namespace Ss552.Core;

/// <summary>Log do pliku; powyzej 1 MB -> log.old.txt (SPEC D5). Nigdy nie rzuca wyjatku.</summary>
public sealed class FileLog(string path)
{
    public const long MaxBytes = 1024 * 1024;

    public string Path { get; } = path;

    public void Info(string message) => Write("INF", message);
    public void Warn(string message) => Write("WRN", message);
    public void Error(string message) => Write("ERR", message);

    private void Write(string level, string message) => throw new NotImplementedException();
}
