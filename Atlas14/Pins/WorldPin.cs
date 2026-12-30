using System;
using System.Security.Cryptography;
using System.Text;

namespace Atlas14.Pins;

// World pins (plan P1): custom map pins that are either for the world they were placed on or for every world.
// Pure: no Dalamud or ImGui types, so Atlas14.Tests compiles this file.

/// <summary>Which worlds a pin shows on. Values are saved as numbers: append only.</summary>
public enum PinWorldScope { ThisWorld = 0, AllWorlds = 1 }

/// <summary>Which characters see a pin. Values are saved as numbers: append only.</summary>
public enum PinOwner { Mine = 0, Everyone = 1 }

/// <summary>Where the player is now, as the visibility rule needs it.</summary>
public readonly record struct PinPlace(uint TerritoryId, uint WorldId, sbyte WardId, string? CharacterHash);

public static class CharacterHash {
    /// <summary>
    /// Atlas14's own owner key for "Mine" pins: the first 16 hex digits of SHA-256 over <c>"Atlas14:" + content id</c>.
    /// The raw content id is never stored. Null for 0 (not logged in).
    /// </summary>
    public static string? Of(ulong contentId) => contentId == 0 ? null
        : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("Atlas14:" + contentId)))[..16];
}
