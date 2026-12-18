namespace Ss552.Core;

/// <summary>Swiat zewnetrzny (Windows). W testach - falszywka zapisujaca wywolania.</summary>
public interface IPlatform
{
    // Procesy
    void Start(StartSpec spec);
    ProcessResult RunHidden(string file, string arguments, string? workingDirectory, TimeSpan timeout);
    int GetForegroundProcessId();
    IReadOnlyList<ProcInfo> GetProcesses();

    // Okna
    IReadOnlyList<WindowInfo> GetVisibleWindows();
    void Activate(WindowInfo window);
    void Minimize(WindowInfo window);

    // HID (czesc 8, D63): raport feature do pierwszego obecnego interfejsu, ktorego sciezka zawiera match;
    // null = brak takiego interfejsu z raportem feature dlugosci request
    byte[]? HidFeature(string match, byte[] request, TimeSpan wait);

    // Powloka i system
    void ShellOpen(string target);
    void ToggleDesktop();
    void LockWorkStation();
    void Suspend(bool hibernate);
    void MonitorsOff();
    void Wait(TimeSpan time);
    void CreateShortcut(ShortcutSpec spec);
}

/// <param name="UseShell">ShellExecute (URI, shell:, aplikacje MSIX) zamiast CreateProcess.</param>
/// <param name="Hidden">Proces w tle bez okna (git, shutdown).</param>
public sealed record StartSpec(string File, string Arguments = "", string? WorkingDirectory = null, bool UseShell = false, bool Hidden = false);

public sealed record ProcessResult(int ExitCode, string Output);

public sealed record WindowInfo(nint Handle, string Title, string ProcessName, int ProcessId);

public sealed record ProcInfo(int Id, int ParentId, string Name);

public sealed record ShortcutSpec(string Path, string Target, string Arguments, string Description);
