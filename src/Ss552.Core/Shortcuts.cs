namespace Ss552.Core;

public sealed record ShortcutEntry(string Name, string Arguments);

/// <summary>Skroty .lnk dla wbudowanej akcji "Open" Stream Station (SPEC D8).</summary>
public static class ShortcutCatalog
{
    public static IReadOnlyList<ShortcutEntry> Entries => throw new NotImplementedException();

    public static IReadOnlyList<ShortcutSpec> Build(string exePath, string directory) => throw new NotImplementedException();
}
