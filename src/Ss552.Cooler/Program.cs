using Ss552.Core;

// Jedyne wejscie = argument; logika i walidacja w CoolerHelper (Core, testy K7.1-K7.4)
return CoolerHelper.Run(args, new WmiCoolerEc(), AppPaths.DefaultCoolerStateFile);

/// <summary>EC przez WMI root\WMI (D48); polaczenie dopiero przy pierwszym wywolaniu.</summary>
internal sealed class WmiCoolerEc : ICoolerEc
{
    public byte[] GetData(byte[] packet) => throw new NotImplementedException();
    public byte[] SetData(byte[] packet) => throw new NotImplementedException();
}
