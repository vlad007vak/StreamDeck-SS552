using Ss552.Core;

namespace Ss552;

internal static class Program
{
    [STAThread] // COM: Shell.Application, WScript.Shell
    private static int Main(string[] args) =>
        new App(new WindowsPlatform(), AppPaths.Default, Environment.ProcessPath, new WindowsAudio(), new WindowsSensors()).Run(args);
}
