using System.Diagnostics;
using System.Text;

namespace Ss552.Tests;

/// <summary>ss552-cooler.exe: WinExe bez zadania admina; zle argumenty -> kod 2 szybko (D49). Nigdy nie uruchamiac z toggle / stan.</summary>
[Trait("K", "K7.9")]
public class K7_09_ArtefaktPomocnika
{
    // Zbudowany pomocnik tej samej konfiguracji (Debug/Release) co testy
    internal static string HelperPath()
    {
        var bin = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var konfiguracja = bin.Parent!.Name;
        var root = bin;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Ss552.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        var exe = Path.Combine(root!.FullName, "src", "Ss552.Cooler", "bin", konfiguracja, "net10.0-windows", "ss552-cooler.exe");
        Assert.True(File.Exists(exe), "brak " + exe);
        return exe;
    }

    [Fact]
    public void Exe_PodsystemGui_BezKonsoli()
    {
        var b = File.ReadAllBytes(HelperPath());
        var pe = BitConverter.ToInt32(b, 0x3C);

        Assert.Equal("PE\0\0", Encoding.ASCII.GetString(b, pe, 4));
        Assert.Equal(2, BitConverter.ToUInt16(b, pe + 24 + 68)); // IMAGE_SUBSYSTEM_WINDOWS_GUI
    }

    [Fact]
    public void Exe_BezZadaniaAdmina_UprawnieniaDajeZadanie()
    {
        var tekst = Encoding.UTF8.GetString(File.ReadAllBytes(HelperPath()));

        Assert.DoesNotContain("requireAdministrator", tekst);
        Assert.DoesNotContain("highestAvailable", tekst);
    }

    public static TheoryData<string[]> Zle => [[], ["TOGGLE"], ["toggle", "x"], ["set"]];

    [Theory]
    [MemberData(nameof(Zle))]
    public void ZleArgumenty_BezAdmina_Kod2_Ponizej5s(string[] args)
    {
        var psi = new ProcessStartInfo(HelperPath()) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var proc = Process.Start(psi)!;
        try
        {
            Assert.True(proc.WaitForExit(5000), "pomocnik nie zakonczyl sie w 5 s");
            Assert.Equal(2, proc.ExitCode);
        }
        finally
        {
            if (!proc.HasExited) proc.Kill();
        }
    }
}
