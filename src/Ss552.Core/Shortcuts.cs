namespace Ss552.Core;

public sealed record ShortcutEntry(string Name, string Arguments);

/// <summary>Skroty .lnk dla wbudowanej akcji "Open" Stream Station (SPEC D8).</summary>
public static class ShortcutCatalog
{
    public static IReadOnlyList<ShortcutEntry> Entries { get; } =
    [
        .. new[] { "claude", "telegram", "steam", "epic", "discord", "ssms", "taskmgr" }
            .Select(a => new ShortcutEntry("app-" + a, "app " + a)),
        .. new[] { "semestr", "projekty", "pobrane", "mikser", "ustawienia", "poczta", "usos", "gmail", "cs2", "fortnite" }
            .Select(k => new ShortcutEntry("open-" + k, "open " + k)),
        .. new[]
        {
            "vs", "vscode", "terminal", "claude-code", "git-status", "git-pull", "github", "build-test",
            "lock", "desktop", "screens-off", "sleep", "restart",
            "mic", "output",
            "cooler",
        }.Select(c => new ShortcutEntry(c, c)),
    ];

    public static IReadOnlyList<ShortcutSpec> Build(string exePath, string directory) =>
        Entries.Select(e => new ShortcutSpec(
            Path.Combine(directory, e.Name + ".lnk"), exePath, e.Arguments, "SS-552: " + e.Arguments)).ToList();
}
