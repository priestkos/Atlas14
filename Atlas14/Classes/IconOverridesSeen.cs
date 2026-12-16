using System.Collections.Generic;

namespace Atlas14.Classes;

/// <summary>Icon ids drawn on the map since the plugin loaded, for the Icon settings list (bounded).</summary>
internal static class IconOverridesSeen {
    private const int Limit = 4096;
    private static readonly HashSet<uint> seen = [];
    public static int Revision { get; private set; }
    public static IReadOnlyCollection<uint> All => seen;

    public static void Note(uint icon) {
        if (icon != 0 && seen.Count < Limit && seen.Add(icon))
            Revision++;
    }
}
