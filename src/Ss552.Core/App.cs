namespace Ss552.Core;

/// <summary>Wejscie CLI: ss552.exe &lt;komenda&gt; [argumenty] (SPEC 1.3).</summary>
public sealed class App(IPlatform platform, AppPaths paths, string? exePath = null)
{
    public const int Ok = 0;
    public const int Error = 1;
    public const int Usage = 2;

    public int Run(string[] args) => throw new NotImplementedException();
}
