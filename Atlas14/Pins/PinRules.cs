using System;
using System.Numerics;
using Atlas14.Rendering;

namespace Atlas14.Pins;

// Pin visibility and scope.
// Pure: no Dalamud or ImGui types, so Atlas14.Tests compiles this file.
public static class PinRules {
    /// <summary>World and character match: the pin belongs to the player's world (or all worlds) and character.</summary>
    public static bool ShowsHere(UserPin pin, PinPlace place) {
        if (pin.WorldScope == PinWorldScope.ThisWorld && (pin.WorldId == 0 || pin.WorldId != place.WorldId))
            return false;
        return pin.Owner == PinOwner.Everyone
            || place.CharacterHash is { Length: > 0 } hash && string.Equals(pin.OwnerHash, hash, StringComparison.Ordinal);
    }

    /// <summary>
    /// The pin is drawn on <paramref name="viewedMap"/>: same map, <see cref="ShowsHere"/>, and a ward pin only while
    /// the player is in that ward of that territory.
    /// </summary>
    public static bool ShowsOnMap(UserPin pin, uint viewedMap, PinPlace place) => pin.MapId == viewedMap
        && ShowsHere(pin, place)
        && (pin.WardId < 0 || pin.TerritoryId == place.TerritoryId && pin.WardId == place.WardId);

    /// <summary>
    /// The pin with the scope picked in the editor. A This world pin keeps the world it was made on, or takes the
    /// current one when it has none. A Mine pin needs a logged-in character; without one it stays for everyone.
    /// </summary>
    public static UserPin Scoped(UserPin pin, PinPlace place, bool thisWorld, bool mine) {
        var world = pin.WorldId != 0 ? pin.WorldId : place.WorldId;
        // an existing Mine pin keeps its character; a pin made Mine now takes the logged-in character
        var hash = pin.Owner == PinOwner.Mine && pin.OwnerHash is { Length: 16 } ? pin.OwnerHash : place.CharacterHash;
        var owner = mine && hash is { Length: 16 } ? PinOwner.Mine : PinOwner.Everyone;
        return pin with {
            WorldId = world,
            WorldScope = thisWorld && world != 0 ? PinWorldScope.ThisWorld : PinWorldScope.AllWorlds,
            Owner = owner,
            OwnerHash = owner == PinOwner.Mine ? hash : null,
        };
    }

    public static Vector4 Unpack(uint packed) => new((packed >> 24 & 255) / 255f, (packed >> 16 & 255) / 255f,
        (packed >> 8 & 255) / 255f, (packed & 255) / 255f);
}
