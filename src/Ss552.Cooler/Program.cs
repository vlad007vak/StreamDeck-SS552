using System.Management;
using Ss552.Core;

// Jedyne wejscie = argument; walidacja i logika w CoolerHelper (Core, testy K7.1-K7.4)
return CoolerHelper.Run(args, new WmiCoolerEc(), AppPaths.DefaultCoolerStateFile);

/// <summary>EC przez WMI root\WMI, MSI_ACPI (D48); polaczenie dopiero przy pierwszym wywolaniu (zle argumenty - zero WMI).</summary>
internal sealed class WmiCoolerEc : ICoolerEc
{
    private ManagementObject? acpi;

    public byte[] GetData(byte[] packet) => Call("Get_Data", packet);
    public byte[] SetData(byte[] packet) => Call("Set_Data", packet);

    // Pierwsza instancja MSI_ACPI (ACPI\PNP0C14\0_0); wejscie i wyjscie - Package_32 (SPEC 7.0, jak skrypty E7.0 / E7.1)
    private byte[] Call(string method, byte[] packet)
    {
        acpi ??= First();
        using var package = new ManagementClass(@"root\WMI", "Package_32", null);
        using var data = package.CreateInstance();
        data["Bytes"] = packet;
        using var input = acpi.GetMethodParameters(method);
        input["Data"] = data;
        using var output = acpi.InvokeMethod(method, input, null);
        return output?["Data"] is ManagementBaseObject result && result["Bytes"] is byte[] bytes ? bytes : [];
    }

    private static ManagementObject First()
    {
        using var searcher = new ManagementObjectSearcher(@"root\WMI", "SELECT * FROM MSI_ACPI");
        using var all = searcher.Get();
        return all.Cast<ManagementObject>().FirstOrDefault() ?? throw new InvalidOperationException("brak instancji MSI_ACPI");
    }
}
