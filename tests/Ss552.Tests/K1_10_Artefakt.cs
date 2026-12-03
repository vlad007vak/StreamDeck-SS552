using System.Text;

namespace Ss552.Tests;

[Trait("K", "K1.10")]
public class K1_10_Artefakt
{
    // Zbudowany ss552.exe tej samej konfiguracji (Debug/Release) co testy
    internal static string ExePath()
    {
        var bin = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var konfiguracja = bin.Parent!.Name;
        var root = bin;
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Ss552.slnx")))
            root = root.Parent;
        Assert.NotNull(root);
        var exe = Path.Combine(root!.FullName, "src", "Ss552", "bin", konfiguracja, "net10.0-windows", "ss552.exe");
        Assert.True(File.Exists(exe), "brak " + exe);
        return exe;
    }

    [Fact]
    public void Exe_PodsystemGui_BezKonsoli()
    {
        var b = File.ReadAllBytes(ExePath());
        var pe = BitConverter.ToInt32(b, 0x3C);

        Assert.Equal("PE\0\0", Encoding.ASCII.GetString(b, pe, 4));
        var optional = pe + 24;
        Assert.Equal(2, BitConverter.ToUInt16(b, optional + 68)); // IMAGE_SUBSYSTEM_WINDOWS_GUI
    }

    [Fact]
    public void Exe_ManifestAsInvoker_BezAdmina()
    {
        var tekst = Encoding.UTF8.GetString(File.ReadAllBytes(ExePath()));

        Assert.Contains("asInvoker", tekst);
        Assert.DoesNotContain("requireAdministrator", tekst);
        Assert.DoesNotContain("highestAvailable", tekst);
    }
}
