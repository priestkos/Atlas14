using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Atlas14.Rendering;

namespace Atlas14.Pins;

// One-time import of other plugins' pins, converted to Atlas14's own WorldPin format. Their files are only read,
// never written, and nothing outside this file knows their format. Pure: takes the file texts, so Atlas14.Tests runs
// it on fixtures and the probe runs it on the real files.

public sealed record ImportScan(IReadOnlyList<WorldPin> Pins, IReadOnlyList<string> Skipped) {
    public int AllWorlds => Pins.Count(p => p.WorldScope == PinWorldScope.AllWorlds);
    public int ThisWorld => Pins.Count(p => p.WorldScope == PinWorldScope.ThisWorld);
    public int Everyone => Pins.Count(p => p.Owner == PinOwner.Everyone);
    public int Mine => Pins.Count(p => p.Owner == PinOwner.Mine);
}

// A random id for an old marker with no id would bypass the import ledger on every scan.
internal static class LegacyPinId {
    public static Guid From(string key) => new(SHA256.HashData(Encoding.UTF8.GetBytes(key)).AsSpan(0, 16));
}

public static class WukLamarkImport {
    /// <summary>Larger files are skipped: a WukLamark marker file is well under 2 KB.</summary>
    public const int MaxFileBytes = 256 * 1024;

    private sealed record Template(bool AllWorlds, bool Shared, Icon Icon);
    private sealed record Icon(int SourceType, uint? GameIconId, int Shape, Vector4 Colour, float Size, float VisibilityRadius);

    /// <summary>
    /// Converts WukLamark marker files (<c>markers\*.json</c>) into pins, resolving each marker's template the way
    /// WukLamark's <c>GetEffective*</c> methods do: no template id = the marker's own values, <c>Guid.Empty</c> = the
    /// Default template (from <paramref name="defaultTemplateJson"/>, WukLamark's built-in default when that is null),
    /// any other id = that template file, and an id with no file = the marker's own values.
    /// </summary>
    /// <remarks>
    /// Ownership: a shared marker becomes an Everyone pin. A personal marker becomes a Mine pin of
    /// <paramref name="contentId"/>'s character when WukLamark's hash of that id matches the marker; a personal marker
    /// of any other character is skipped (and listed), since it cannot be re-keyed without that character logged in.
    /// </remarks>
    public static ImportScan Scan(IEnumerable<(string Name, string Json)> markers, IEnumerable<(string Name, string Json)> templates,
        ulong contentId, string? defaultTemplateJson = null) {
        var theirs = contentId == 0 ? null : WukLamarkHash(contentId);
        var ours = CharacterHash.Of(contentId);
        var skipped = new List<string>();
        var byId = new Dictionary<Guid, Template>();
        foreach (var (name, json) in templates) {
            if (TryTemplate(json, out var id, out var template))
                byId[id] = template;
            else
                skipped.Add($"template {name}: unreadable");
        }
        // WukLamark Configuration.DefaultTemplate: Id = Guid.Empty, DefaultScope = Shared, all worlds false,
        // icon = MarkerTemplate's default (shape circle, size 0, UseShapeColor) in MarkerIcon's default gold.
        byId[global::System.Guid.Empty] = defaultTemplateJson != null && TryTemplate(defaultTemplateJson, out _, out var custom) ? custom
            : new Template(false, true, new Icon(0, null, 0, new Vector4(1, .8f, 0, 1), 0, 0));

        var pins = new List<WorldPin>();
        foreach (var (name, json) in markers) {
            if (json.Length > MaxFileBytes) {
                skipped.Add($"marker {name}: larger than {MaxFileBytes} bytes");
                continue;
            }
            try {
                using var doc = JsonDocument.Parse(json);
                var m = doc.RootElement;
                if (m.ValueKind != JsonValueKind.Object || !m.TryGetProperty("TerritoryId", out _)) {
                    skipped.Add($"marker {name}: not a WukLamark marker");
                    continue;
                }
                var own = new Template(Bool(m, "AppliesToAllWorlds"), Int(m, "Scope") == 1, ReadIcon(m, "Icon"));
                var effective = GuidOf(m, "TemplateId") is { } tid && byId.TryGetValue(tid, out var t) ? t : own;
                var icon = effective.Icon;
                if (!effective.Shared && (theirs == null || !string.Equals(Str(m, "CharacterHash"), theirs, StringComparison.OrdinalIgnoreCase))) {
                    skipped.Add($"marker {name}: personal to another character");
                    continue;
                }
                if (!m.TryGetProperty("Position", out var pos) || pos.ValueKind != JsonValueKind.Object
                    || !float.IsFinite(Float(pos, "X", float.NaN)) || !float.IsFinite(Float(pos, "Z", float.NaN))) {
                    skipped.Add($"marker {name}: invalid coordinates");
                    continue;
                }
                var id = GuidOf(m, "Id").GetValueOrDefault();
                pins.Add(new WorldPin {
                    Id = id != Guid.Empty ? id : LegacyPinId.From("wuklamark:" + name),
                    Name = Str(m, "Name") is { Length: > 0 } n ? n : "Imported pin",
                    Note = Str(m, "Notes") ?? "",
                    TerritoryId = UInt(m, "TerritoryId"),
                    MapId = UInt(m, "MapId"),
                    WorldId = UInt(m, "WorldId"),
                    WardId = (sbyte)Math.Clamp(Int(m, "WardId", -1), sbyte.MinValue, sbyte.MaxValue),
                    Position = new Vector3(Float(pos, "X"), Float(pos, "Y"), Float(pos, "Z")),
                    WorldScope = effective.AllWorlds ? PinWorldScope.AllWorlds : PinWorldScope.ThisWorld,
                    Owner = effective.Shared ? PinOwner.Everyone : PinOwner.Mine,
                    OwnerHash = effective.Shared ? null : ours,
                    Colour = icon.Colour,
                    Shape = Enum.IsDefined((PinShape)icon.Shape) ? (PinShape)icon.Shape : PinShape.Circle,
                    // WukLamark source types: 0 shape, 1 game icon, 2 custom image (not carried over: drawn as the shape).
                    GameIconId = icon.SourceType == 1 ? icon.GameIconId ?? 0 : 0,
                    Size = icon.Size,
                    ShowWithin = icon.VisibilityRadius,
                    CreatedAt = m.TryGetProperty("CreatedAt", out var c) && c.ValueKind == JsonValueKind.String
                        && c.TryGetDateTime(out var at) ? at.ToUniversalTime() : DateTime.UtcNow,
                    Source = "wuklamark",
                });
            }
            catch (JsonException) {
                skipped.Add($"marker {name}: unreadable");
            }
        }
        return new ImportScan(pins, skipped);
    }

    /// <summary>WukLamark's character key (MarkerStorageService.SetCharacterHash): used only to match at import time.</summary>
    internal static string WukLamarkHash(ulong contentId) =>
        Convert.ToHexString(global::System.Security.Cryptography.SHA256.HashData(global::System.Text.Encoding.UTF8.GetBytes(contentId.ToString())))[..16];

    private static bool TryTemplate(string json, out Guid id, out Template template) {
        id = global::System.Guid.Empty;
        template = null!;
        if (json.Length > MaxFileBytes)
            return false;
        try {
            using var doc = JsonDocument.Parse(json);
            var t = doc.RootElement;
            if (t.ValueKind != JsonValueKind.Object)
                return false;
            id = GuidOf(t, "Id") ?? global::System.Guid.Empty;
            template = new Template(Bool(t, "DefaultAppliesToAllWorlds"), Int(t, "DefaultScope") == 1, ReadIcon(t, "DefaultIcon"));
            return true;
        }
        catch (JsonException) {
            return false;
        }
    }

    private static Icon ReadIcon(JsonElement owner, string name) {
        if (!owner.TryGetProperty(name, out var i) || i.ValueKind != JsonValueKind.Object)
            return new Icon(0, null, 0, new Vector4(1, .8f, 0, 1), 0, 0);
        uint? game = i.TryGetProperty("GameIconId", out var g) && g.ValueKind == JsonValueKind.Number && g.TryGetUInt32(out var gv) ? gv : null;
        var colour = i.TryGetProperty("Color", out var col) && col.ValueKind == JsonValueKind.Object
            ? new Vector4(Float(col, "X", 1), Float(col, "Y", .8f), Float(col, "Z", 0), Float(col, "W", 1)) : new Vector4(1, .8f, 0, 1);
        return new Icon(Int(i, "SourceType"), game, Int(i, "Shape"), Vector4.Clamp(colour, Vector4.Zero, Vector4.One),
            Math.Max(0, Float(i, "Size")), Math.Max(0, Float(i, "VisibilityRadius")));
    }

    private static string? Str(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    private static bool Bool(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.True;
    private static int Int(JsonElement e, string n, int fallback = 0) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var x) ? x : fallback;
    private static uint UInt(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetUInt32(out var x) ? x : 0;
    private static float Float(JsonElement e, string n, float fallback = 0) {
        if (!e.TryGetProperty(n, out var v) || v.ValueKind != JsonValueKind.Number || !v.TryGetSingle(out var x) || !float.IsFinite(x))
            return fallback;
        return x;
    }
    private static Guid? GuidOf(JsonElement e, string n) => e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String && global::System.Guid.TryParse(v.GetString(), out var g) ? g : null;
}

public static class GratisPinImport {
    /// <summary>
    /// Counts the saved pins in a Gratis <c>System.config.json</c> (<c>PinData</c>: map id to a list of pins). Gratis
    /// pins carry a map and map coordinates only, no world, so an import would make them All worlds pins.
    /// Returns -1 when the text is not a readable Gratis config.
    /// </summary>
    public static int CountPins(string json) {
        try {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return -1;
            if (!doc.RootElement.TryGetProperty("PinData", out var data))
                return 0;
            if (data.ValueKind != JsonValueKind.Object)
                return -1;
            var count = 0;
            foreach (var map in data.EnumerateObject()) {
                if (map.Name == "$type")
                    continue;
                var list = map.Value;
                if (list.ValueKind == JsonValueKind.Object && list.TryGetProperty("$values", out var values))
                    list = values; // Newtonsoft TypeNameHandling wraps collections
                if (list.ValueKind == JsonValueKind.Array)
                    count += list.GetArrayLength();
            }
            return count;
        }
        catch (JsonException) {
            return -1;
        }
    }

    /// <summary>
    /// The pins in a Gratis <c>System.config.json</c>, converted to Atlas14 pins: All worlds and every character,
    /// since Gratis kept them per PC with no world. Bad entries are skipped and listed. Null when the text is not a
    /// readable Gratis config.
    /// </summary>
    public static List<UserPin>? ReadPins(string json, List<string> skipped) {
        try {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                return null;
            var pins = new List<UserPin>();
            if (!doc.RootElement.TryGetProperty("PinData", out var data))
                return pins;
            if (data.ValueKind != JsonValueKind.Object)
                return null;
            foreach (var map in data.EnumerateObject()) {
                if (map.Name == "$type")
                    continue;
                var list = map.Value;
                if (list.ValueKind == JsonValueKind.Object && list.TryGetProperty("$values", out var values))
                    list = values;
                if (list.ValueKind != JsonValueKind.Array || !uint.TryParse(map.Name, out var mapId))
                    continue;
                foreach (var item in list.EnumerateArray()) {
                    if (item.ValueKind != JsonValueKind.Object) {
                        skipped.Add($"Gratis map {map.Name}: not a pin");
                        continue;
                    }
                    var pin = PinRecords.Sanitize(new UserPin {
                        MapId = mapId,
                        X = Number(item, "X"),
                        Y = Number(item, "Y"),
                        Title = item.TryGetProperty("Title", out var title) && title.ValueKind == JsonValueKind.String
                            ? title.GetString()! : "",
                        Note = item.TryGetProperty("Note", out var note) && note.ValueKind == JsonValueKind.String
                            ? note.GetString()! : "",
                        Colour = item.TryGetProperty("Colour", out var colour) && colour.ValueKind == JsonValueKind.Number
                            && colour.TryGetInt32(out var c)
                            && c is >= 0 and < 8 ? c : 0,
                        Pointer = item.TryGetProperty("Pointer", out var pointer) && pointer.ValueKind == JsonValueKind.True,
                        WorldScope = PinWorldScope.AllWorlds,
                        Owner = PinOwner.Everyone,
                        Source = "gratis",
                    });
                    // Key id-less records by cleaned fields, not JSON order, indentation or list position.
                    pin.Id = item.TryGetProperty("Id", out var id) && id.ValueKind == JsonValueKind.String
                        && Guid.TryParse(id.GetString(), out var guid) && guid != Guid.Empty ? guid
                        : LegacyPinId.From(FormattableString.Invariant(
                            $"gratis:{mapId}:{pin.X:R}:{pin.Y:R}:{pin.Colour}:{pin.Pointer}:{pin.Title}\0{pin.Note}"));
                    if (PinRecords.Valid(pin))
                        pins.Add(pin);
                    else
                        skipped.Add($"Gratis map {map.Name}: pin \"{pin.Title}\" has bad map data");
                }
            }
            return pins;
        }
        catch (JsonException) {
            return null;
        }
    }

    private static float Number(JsonElement item, string name) =>
        item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out var number)
            ? number : float.NaN;
}
