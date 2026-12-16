using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Rendering;

namespace Atlas14.Pins;

// Which pins show, how a pin gets its scope, and how imported pins become Atlas14 pins.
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

    /// <summary>A WukLamark marker (already resolved by <see cref="WukLamarkImport"/>) as an Atlas14 pin.</summary>
    public static UserPin FromWorldPin(WorldPin source) => PinRecords.Sanitize(new UserPin {
        Id = source.Id,
        MapId = source.MapId,
        X = source.Position.X,
        Y = source.Position.Z,
        Title = string.IsNullOrWhiteSpace(source.Name) ? "Imported pin" : source.Name,
        Note = source.Note,
        Colour = 0,
        Tint = Pack(source.Colour),
        WorldScope = source.WorldScope,
        WorldId = source.WorldId,
        Owner = source.Owner,
        OwnerHash = source.OwnerHash,
        TerritoryId = source.TerritoryId,
        WardId = source.WardId,
        Source = source.Source,
    });

    /// <summary>0xRRGGBBAA; never 0 for a visible colour, so 0 can mean "use the palette".</summary>
    public static uint Pack(Vector4 colour) {
        static uint Channel(float v) => (uint)MathF.Round(Math.Clamp(float.IsFinite(v) ? v : 0, 0, 1) * 255);
        var packed = Channel(colour.X) << 24 | Channel(colour.Y) << 16 | Channel(colour.Z) << 8 | Math.Max(1u, Channel(colour.W));
        return packed;
    }

    public static Vector4 Unpack(uint packed) => new((packed >> 24 & 255) / 255f, (packed >> 16 & 255) / 255f,
        (packed >> 8 & 255) / 255f, (packed & 255) / 255f);

    /// <summary>Key in the import ledger: the source plugin and the pin's id there.</summary>
    public static string LedgerKey(UserPin pin) => pin.Source + ":" + pin.Id.ToString("N");

    /// <summary>
    /// Which imported pins are new: not already imported once (ledger), not already a saved pin (same id), and not
    /// a repeat inside the batch. A pin you deleted after importing it stays deleted.
    /// </summary>
    public static (List<UserPin> Add, int AlreadyImported) NewImports(IEnumerable<UserPin> candidates,
        ISet<string> ledger, Func<Guid, bool> saved) {
        var add = new List<UserPin>();
        var seen = new HashSet<Guid>();
        var already = 0;
        foreach (var pin in candidates) {
            if (ledger.Contains(LedgerKey(pin)) || saved(pin.Id) || !seen.Add(pin.Id)) {
                already++;
                continue;
            }
            add.Add(pin);
        }
        return (add, already);
    }
}
