using System.Diagnostics;
using System.Text.Json;

namespace Ss552.Tests;

[Trait("K", "K3.10")]
public class K3_10_Artefakt
{
    [Fact]
    public async Task Exe_TrybPluginu_RejestracjaIZamkniecie()
    {
        var dane = Path.Combine(Path.GetTempPath(), "ss552-exe-" + Guid.NewGuid().ToString("N"));
        await using var server = new FakeStreamStation();
        var psi = new ProcessStartInfo(K1_10_Artefakt.ExePath()) { UseShellExecute = false };
        foreach (var a in Probki.Args(server.Port)) psi.ArgumentList.Add(a);
        psi.Environment["SS552_DATA"] = dane; // log testu, nie prawdziwy %APPDATA%
        using var proc = Process.Start(psi)!;
        try
        {
            await server.AcceptAsync(TimeSpan.FromSeconds(10));
            using var rejestracja = JsonDocument.Parse(server.Next(TimeSpan.FromSeconds(5)));
            Assert.Equal("registerPlugin", rejestracja.RootElement.GetProperty("event").GetString());
            Assert.Equal("2U3P7LIHB2YS3F8MO78RJ70N390026YP", rejestracja.RootElement.GetProperty("uuid").GetString());

            await server.CloseAsync();

            Assert.True(proc.WaitForExit(5000), "proces nie zakonczyl sie po zamknieciu polaczenia");
            Assert.Equal(App.Ok, proc.ExitCode);
        }
        finally
        {
            if (!proc.HasExited) proc.Kill();
            try { Directory.Delete(dane, recursive: true); } catch (IOException) { }
        }
    }
}
