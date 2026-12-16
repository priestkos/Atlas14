using System.Collections.Generic;
using System.Numerics;

namespace Atlas14.Rendering;


public sealed record AethernetEntry(int Index, uint AetheryteId, string Name, string Group, uint MapId,
    Vector2? World, bool Attuned, bool IsCurrent, bool IsUnusable);

public sealed record AethernetSnapshot(IReadOnlyList<AethernetEntry> Entries, int CurrentIndex, long Revision);

public interface IAethernetSource {
    bool Open { get; }

    AethernetSnapshot? Snapshot { get; }
}

public interface IAethernetTravel {
    string Choose(AethernetEntry entry);
}
