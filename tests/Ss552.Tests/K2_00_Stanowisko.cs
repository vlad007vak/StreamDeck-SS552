namespace Ss552.Tests;

/// <summary>Urzadzenia jak na PC Wlada (Get-PnpDevice 2026-12-02); config = szablon.</summary>
internal static class Stanowisko
{
    public const string Arctis = "r-arctis";
    public const string Gs3 = "r-gs3";
    public const string FifineOut = "r-fifine";
    public const string Monitor = "r-xv272u";
    public const string MicArctis = "c-arctis";
    public const string MicFifine = "c-fifine";

    public static TestEnv Env(string domyslneWyjscie = Gs3)
    {
        var env = new TestEnv();
        env.A.AddRender(Arctis, "Headphones (Arctis Nova 7 Gen 2)")
            .AddRender(Gs3, "Speakers (Sound Blaster GS3)")
            .AddRender(FifineOut, "Speakers (fifine Microphone)")
            .AddRender(Monitor, "XV272U V3 (NVIDIA High Definition Audio)")
            .AddCapture(MicArctis, "Microphone (Arctis Nova 7 Gen 2)")
            .AddCapture(MicFifine, "Microphone (fifine Microphone)")
            .DefaultRender(domyslneWyjscie);
        foreach (var r in Enum.GetValues<Role>()) env.A.Defaults[(Flow.Capture, r)] = MicArctis;
        return env;
    }

    public static void Proces(this TestEnv env, int pid, string name, int parent = 1) =>
        env.P.Processes.Add(new ProcInfo(pid, parent, name));
}
