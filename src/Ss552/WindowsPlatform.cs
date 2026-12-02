using Ss552.Core;

namespace Ss552;

/// <summary>Prawdziwa implementacja IPlatform (P/Invoke, COM).</summary>
internal sealed class WindowsPlatform : IPlatform
{
    public void Start(StartSpec spec) => throw new NotImplementedException();
    public ProcessResult RunHidden(string file, string arguments, string? workingDirectory, TimeSpan timeout) => throw new NotImplementedException();
    public int GetForegroundProcessId() => throw new NotImplementedException();
    public IReadOnlyList<ProcInfo> GetProcesses() => throw new NotImplementedException();
    public IReadOnlyList<WindowInfo> GetVisibleWindows() => throw new NotImplementedException();
    public void Activate(WindowInfo window) => throw new NotImplementedException();
    public void ShellOpen(string target) => throw new NotImplementedException();
    public void ToggleDesktop() => throw new NotImplementedException();
    public void LockWorkStation() => throw new NotImplementedException();
    public void Suspend(bool hibernate) => throw new NotImplementedException();
    public void MonitorsOff() => throw new NotImplementedException();
    public void Wait(TimeSpan time) => throw new NotImplementedException();
    public void CreateShortcut(ShortcutSpec spec) => throw new NotImplementedException();
}
