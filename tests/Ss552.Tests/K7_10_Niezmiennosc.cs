using System.Text;

namespace Ss552.Tests;

/// <summary>CLI bez admina: ss552 nie wola MSI_ACPI, nie podnosi uprawnien, nie laduje pomocnika; jedyna droga = schtasks /run (D50, D52).</summary>
[Trait("K", "K7.10")]
public class K7_10_Niezmiennosc
{
    [Theory]
    [InlineData("ss552.dll")]
    [InlineData("Ss552.Core.dll")]
    public void Cli_BezMsiAcpi_BezSystemManagement_BezRunas(string dll)
    {
        var b = File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(K1_10_Artefakt.ExePath())!, dll));

        Assert.True(b.AsSpan().IndexOf(Encoding.Unicode.GetBytes("MSI_ACPI")) < 0, "MSI_ACPI w " + dll);
        Assert.True(b.AsSpan().IndexOf(Encoding.Unicode.GetBytes("root\\WMI")) < 0, "root\\WMI w " + dll);
        Assert.True(b.AsSpan().IndexOf(Encoding.UTF8.GetBytes("System.Management")) < 0, "System.Management w " + dll);
        Assert.True(b.AsSpan().IndexOf(Encoding.Unicode.GetBytes("runas")) < 0, "runas w " + dll);
        Assert.True(b.AsSpan().IndexOf(Encoding.UTF8.GetBytes("ss552-cooler")) < 0, "referencja pomocnika w " + dll);
    }

    [Fact]
    public void KomendaCooler_TylkoSchtasksZadanToggle()
    {
        using var env = new TestEnv();
        env.P.RunHiddenHandler = (_, _) =>
        {
            Chlodzenie.Swiezy(env.Paths.CoolerStateFile, "on");
            return new ProcessResult(0, "");
        };

        Assert.Equal(App.Ok, env.Run("cooler"));

        Assert.All(env.P.Calls, c => Assert.True(
            c == "RunHidden:schtasks.exe " + Chlodzenie.Toggle || c.StartsWith("Wait:", StringComparison.Ordinal), c));
        Assert.Empty(env.P.Starts);
        Assert.Empty(env.P.Opened);
    }
}
