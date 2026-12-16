using System;
using System.Globalization;
using System.Numerics;
using System.Text;
using Atlas14.Pins;

namespace Atlas14.Rendering;

// Atlas14's pin record, saved one file per pin under pluginConfigs\Atlas14\pins\ (Pins/PinFiles.cs).
// Pure: no Dalamud or ImGui types, so Atlas14.Tests compiles this file.
public sealed record UserPin {
    public Guid Id { get; set; } = Guid.NewGuid();
    public uint MapId { get; set; }
    /// <summary>Map position as game world X and Z, in yalms.</summary>
    public float X { get; set; }
    public float Y { get; set; }
    public string Title { get; set; } = "New pin";
    public string Note { get; set; } = "";
    /// <summary>Index into the 8-colour pin palette.</summary>
    public int Colour { get; set; }
    public bool Pointer { get; set; }
    public int Version { get; set; } = 1;

    // World and character scope (2026-12-17). The defaults are how a pin behaved before: every world, every character.
    public PinWorldScope WorldScope { get; set; } = PinWorldScope.AllWorlds;
    /// <summary>The world the pin was made on (0 = not known). A This world pin shows only there.</summary>
    public uint WorldId { get; set; }
    public PinOwner Owner { get; set; } = PinOwner.Everyone;
    /// <summary><see cref="CharacterHash.Of"/> of the character a Mine pin belongs to; never a raw content id.</summary>
    public string? OwnerHash { get; set; }
    /// <summary>Territory, needed only for ward pins (0 = not known).</summary>
    public uint TerritoryId { get; set; }
    /// <summary>Housing ward, or -1 when the pin is not for one ward.</summary>
    public sbyte WardId { get; set; } = -1;
    /// <summary>Own colour as 0xRRGGBBAA (an imported pin keeps its colour); 0 = use <see cref="Colour"/>.</summary>
    public uint Tint { get; set; }
    /// <summary>Where the pin was made: "atlas", "settings" (moved out of the settings file), "wuklamark" or "gratis".</summary>
    public string Source { get; set; } = "atlas";

    [global::System.Text.Json.Serialization.JsonIgnore]
    public Vector2 World => new(X, Y);
}

public static class PinRecords {
    public const int TitleLimit = 80, NoteLimit = 280;

    public static bool Valid(UserPin? pin) => pin != null && pin.Id != Guid.Empty && pin.Version == 1
        && pin.MapId is > 0 and <= 100000 && float.IsFinite(pin.X) && float.IsFinite(pin.Y)
        && MathF.Abs(pin.X) <= 100000 && MathF.Abs(pin.Y) <= 100000 && pin.Colour is >= 0 and < 8
        && pin.Title is { Length: > 0 and <= TitleLimit } && pin.Note is { Length: <= NoteLimit }
        && Enum.IsDefined(pin.WorldScope) && Enum.IsDefined(pin.Owner) && pin.WardId >= -1
        && (pin.Owner == PinOwner.Everyone || IsHash(pin.OwnerHash))
        && pin.Source is { Length: > 0 and <= 16 };

    public static UserPin Sanitize(UserPin pin) => pin with {
        Id = pin.Id == Guid.Empty ? Guid.NewGuid() : pin.Id,
        Title = Text(pin.Title, TitleLimit, false) is { Length: > 0 } title ? title : "Untitled pin",
        Note = Text(pin.Note, NoteLimit, true),
        OwnerHash = pin.Owner == PinOwner.Everyone ? null : pin.OwnerHash,
        Source = string.IsNullOrEmpty(pin.Source) ? "atlas" : pin.Source,
    };

    private static bool IsHash(string? hash) {
        if (hash is not { Length: 16 })
            return false;
        foreach (var c in hash)
            if (!Uri.IsHexDigit(c))
                return false;
        return true;
    }

    public static string Text(string? value, int limit, bool lines) {
        if (string.IsNullOrEmpty(value))
            return "";
        var result = new StringBuilder(Math.Min(value.Length, limit));
        foreach (var rune in value.EnumerateRunes()) {
            var category = Rune.GetUnicodeCategory(rune);
            if (category is UnicodeCategory.Control or UnicodeCategory.Format) {
                if (lines && rune.Value == '\n' && result.Length < limit)
                    result.Append('\n');
                continue;
            }
            if (result.Length + rune.Utf16SequenceLength > limit)
                break;
            result.Append(rune.ToString());
        }
        return result.ToString().Trim();
    }
}
