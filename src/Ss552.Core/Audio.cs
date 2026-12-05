namespace Ss552.Core;

public enum Flow { Render, Capture }

public enum Role { Console, Multimedia, Communications }

public sealed record AudioDevice(string Id, string Name);

/// <summary>Sesja audio procesu na jednym urzadzeniu; Key identyfikuje ja przy zapisie.</summary>
public sealed record AudioSession(string Key, int ProcessId, string DeviceId, float Volume, bool Muted);

/// <summary>Core Audio (SPEC D3, czesc 2). Poziomy 0..1. Brak metod dla roli urzadzenia aplikacji - celowo (K2.6).</summary>
public interface IAudio
{
    /// <summary>Tylko aktywne urzadzenia.</summary>
    IReadOnlyList<AudioDevice> GetDevices(Flow flow);
    string? GetDefaultId(Flow flow, Role role);
    void SetDefault(string deviceId, Role role);
    bool GetMute(string deviceId);
    void SetMute(string deviceId, bool mute);
    float GetVolume(string deviceId);
    void SetVolume(string deviceId, float level);

    /// <summary>Sesje ze wszystkich aktywnych wyjsc (Discord gra na Arctis, gdy domyslne jest GS3).</summary>
    IReadOnlyList<AudioSession> GetSessions();
    void SetSessionVolume(string key, float level);
    void SetSessionMute(string key, bool mute);

    /// <summary>Powiadomienia o zmianach (domyslne urzadzenie, lista / stan urzadzen, mute i glosnosc mikrofonow; D41).
    /// changed wolane z dowolnego watku; Dispose konczy powiadomienia.</summary>
    IDisposable Watch(Action changed);
}

public static class AudioDevices
{
    /// <summary>Urzadzenie, ktorego nazwa zawiera fragment (bez wielkosci liter); brak -> null; kilka -> wyjatek.</summary>
    public static AudioDevice? Find(IReadOnlyList<AudioDevice> devices, string fragment)
    {
        if (string.IsNullOrWhiteSpace(fragment)) return null;
        var hits = devices.Where(d => d.Name.Contains(fragment.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        return hits.Count switch
        {
            0 => null,
            1 => hits[0],
            _ => throw new InvalidOperationException(
                $"niejednoznaczna nazwa \"{fragment}\": {string.Join(" | ", hits.Select(h => h.Name))}"),
        };
    }
}
