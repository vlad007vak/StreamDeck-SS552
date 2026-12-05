using System.Net.Http;
using System.Runtime.InteropServices;
using Ss552.Core;

namespace Ss552;

/// <summary>Czujniki paska (D35): CPU z GetSystemTimes, GPU z NVML, HTTP dla pogody. Bez admina. Tylko watek STA pluginu.</summary>
internal sealed class WindowsSensors : ISensors
{
    private static HttpClient? http;
    private long lastIdle, lastTotal;
    private bool haveLast, nvmlTried, nvmlOk;
    private nint device;

    public int? CpuPercent()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return null;
        var total = kernel + user; // czas jadra zawiera bezczynnosc
        int? result = haveLast && total > lastTotal
            ? Math.Clamp((int)Math.Round(100.0 * (1 - (double)(idle - lastIdle) / (total - lastTotal))), 0, 100)
            : null;
        (lastIdle, lastTotal, haveLast) = (idle, total, true);
        return result;
    }

    public GpuReading? Gpu()
    {
        if (!nvmlTried)
        {
            nvmlTried = true;
            try { nvmlOk = nvmlInit_v2() == 0 && nvmlDeviceGetHandleByIndex_v2(0, out device) == 0; }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { nvmlOk = false; }
        }
        if (!nvmlOk) return null;
        int? percent = nvmlDeviceGetUtilizationRates(device, out var u) == 0 ? (int)u.Gpu : null;
        int? temp = nvmlDeviceGetTemperature(device, 0, out var t) == 0 ? (int)t : null; // 0 = NVML_TEMPERATURE_GPU
        return percent is null && temp is null ? null : new GpuReading(percent, temp);
    }

    public Task<string> GetAsync(string url, CancellationToken cancel) =>
        (http ??= new HttpClient { Timeout = Strip.WeatherTimeout }).GetStringAsync(url, cancel);

    [StructLayout(LayoutKind.Sequential)]
    private struct NvmlUtilization
    {
        public uint Gpu;
        public uint Memory;
    }

    [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("nvml.dll")] private static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out nint device);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetUtilizationRates(nint device, out NvmlUtilization utilization);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetTemperature(nint device, int sensor, out uint temperature);
}
