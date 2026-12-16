using System;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Atlas14.Pins;

// World pins (plan P1): custom map pins that are either for the world they were placed on or for every world.
// This is Atlas14's own format. Other plugins' pins come in once through Pins/PinImport.cs and are converted to it;
// nothing here follows WukLamark's or Gratis's format (user decision 2026-12-17).
// Pure: no Dalamud or ImGui types, so Atlas14.Tests compiles this file.

/// <summary>Which worlds a pin shows on. Values are saved as numbers: append only.</summary>
public enum PinWorldScope { ThisWorld = 0, AllWorlds = 1 }

/// <summary>Which characters see a pin. Values are saved as numbers: append only.</summary>
public enum PinOwner { Mine = 0, Everyone = 1 }

/// <summary>A pin's shape when it has no game icon. Saved as a number: append only.</summary>
public enum PinShape { Circle = 0, Square = 1, Triangle = 2, Diamond = 3, Star = 4 }

public sealed record WorldPin {
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "New pin";
    public string Note { get; init; } = "";
    public uint TerritoryId { get; init; }
    public uint MapId { get; init; }
    /// <summary>The world the pin was placed on. Kept for All worlds pins too, as a record of where it came from.</summary>
    public uint WorldId { get; init; }
    /// <summary>Housing ward, or -1 when the pin is not ward-specific.</summary>
    public sbyte WardId { get; init; } = -1;
    /// <summary>World position in yalms (game X, Y, Z).</summary>
    public Vector3 Position { get; init; }
    public PinWorldScope WorldScope { get; init; } = PinWorldScope.ThisWorld;
    public PinOwner Owner { get; init; } = PinOwner.Mine;
    /// <summary><see cref="CharacterHash.Of"/> of the character that placed it; never the raw content id.</summary>
    public string? OwnerHash { get; init; }
    public Vector4 Colour { get; init; } = new(1, .8f, 0, 1);
    public PinShape Shape { get; init; } = PinShape.Circle;
    /// <summary>Game icon id, or 0 to draw <see cref="Shape"/>.</summary>
    public uint GameIconId { get; init; }
    /// <summary>Icon size multiplier; 0 means the default size.</summary>
    public float Size { get; init; }
    /// <summary>Only show within this many yalms of the player; 0 means always.</summary>
    public float ShowWithin { get; init; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    /// <summary>Where the pin was first made: "atlas", or "wuklamark" / "gratis" for a one-time import. Information only.</summary>
    public string Source { get; init; } = "atlas";
}

/// <summary>Where the player is now, as the visibility rule needs it.</summary>
public readonly record struct PinPlace(uint TerritoryId, uint WorldId, sbyte WardId, string? CharacterHash);

public static class PinVisibility {
    /// <summary>
    /// True when <paramref name="pin"/> belongs on the map of <paramref name="place"/>: same territory, the world
    /// matches unless the pin is for all worlds, the ward matches unless the pin has none, and the pin is the
    /// current character's or everyone's. Same rules as WukLamark's map service.
    /// </summary>
    public static bool Shows(WorldPin pin, PinPlace place) {
        if (pin.TerritoryId != place.TerritoryId)
            return false;
        if (pin.WorldScope == PinWorldScope.ThisWorld && pin.WorldId != place.WorldId)
            return false;
        if (pin.WardId >= 0 && pin.WardId != place.WardId)
            return false;
        return pin.Owner == PinOwner.Everyone
            || (place.CharacterHash is { Length: > 0 } hash && string.Equals(pin.OwnerHash, hash, StringComparison.Ordinal));
    }
}

public static class CharacterHash {
    /// <summary>
    /// Atlas14's own owner key for "Mine" pins: the first 16 hex digits of SHA-256 over <c>"Atlas14:" + content id</c>.
    /// The raw content id is never stored. Null for 0 (not logged in).
    /// </summary>
    public static string? Of(ulong contentId) => contentId == 0 ? null
        : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("Atlas14:" + contentId)))[..16];
}
