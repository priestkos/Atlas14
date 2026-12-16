using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.Json;

namespace Atlas14.Rendering;

// Per-icon settings restored from Mappy (plan M2): hide one kind of map icon, resize or tint it, and turn its
// tooltip or click off. They sit under the filters: a filter decides the group, this decides the one icon.
// Pure: no Dalamud or ImGui types, so Atlas14.Tests compiles this file.

public sealed class IconOverride {
    public bool Hide;
    public bool AllowTooltip = true;
    public bool AllowClick = true;
    public float Scale = 1;
    /// <summary>0xRRGGBBAA tint for game icons; 0 = no tint.</summary>
    public uint Tint;

    public bool IsDefault => !Hide && AllowTooltip && AllowClick && Scale == 1 && Tint == 0;
    public IconOverride Copy() => (IconOverride)MemberwiseClone();
}

public static class IconOverrides {
    /// <summary>Mappy's own range for its icon scale (DragFloat 0.05 to 20).</summary>
    public const float MinScale = .05f, MaxScale = 20;
    public const int MaxEntries = 4096;

    public static IconOverride? Find(IReadOnlyDictionary<uint, IconOverride>? map, uint icon) =>
        map != null && map.TryGetValue(icon, out var found) && found != null ? found : null;

    public static float ScaleOf(IconOverride? entry) =>
        entry is { Scale: var s } && float.IsFinite(s) ? Math.Clamp(s, MinScale, MaxScale) : 1;

    /// <summary>Hidden, unless it is your flag or your target, which a per-icon setting never hides.</summary>
    public static bool Hides(IconOverride? entry, bool flagOrTarget) => entry is { Hide: true } && !flagOrTarget;

    /// <summary>
    /// The changed icons in Mappy's <c>Icons.config.json</c> (<c>IconSettingMap</c>: icon id to its setting). Entries
    /// at Mappy's defaults (shown, tooltip and click on, scale 1, white) are left out. Null when the text is not a
    /// readable Mappy icon file. <paramref name="entries"/> counts every entry read.
    /// </summary>
    public static Dictionary<uint, IconOverride>? FromMappy(string json, out int entries) {
        entries = 0;
        try {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty("IconSettingMap", out var map) || map.ValueKind != JsonValueKind.Object)
                return null;
            var result = new Dictionary<uint, IconOverride>();
            foreach (var item in map.EnumerateObject()) {
                if (item.Name == "$type" || !uint.TryParse(item.Name, out var icon) || icon == 0
                    || item.Value.ValueKind != JsonValueKind.Object)
                    continue;
                entries++;
                var value = item.Value;
                var colour = value.TryGetProperty("Color", out var c) && c.ValueKind == JsonValueKind.Object
                    ? new Vector4(Num(c, "X", 1), Num(c, "Y", 1), Num(c, "Z", 1), Num(c, "W", 1)) : Vector4.One;
                var setting = new IconOverride {
                    Hide = Bool(value, "Hide", false),
                    AllowTooltip = Bool(value, "AllowTooltip", true),
                    AllowClick = Bool(value, "AllowClick", true),
                    Scale = Math.Clamp(Num(value, "Scale", 1), MinScale, MaxScale),
                    Tint = colour == Vector4.One ? 0 : Pack(colour),
                };
                if (!setting.IsDefault && result.Count < MaxEntries)
                    result[icon] = setting;
            }
            return result;
        }
        catch (JsonException) {
            return null;
        }
    }

    public static uint Pack(Vector4 colour) {
        static uint Channel(float v) => (uint)MathF.Round(Math.Clamp(float.IsFinite(v) ? v : 1, 0, 1) * 255);
        return Channel(colour.X) << 24 | Channel(colour.Y) << 16 | Channel(colour.Z) << 8 | Math.Max(1u, Channel(colour.W));
    }

    public static Vector4 Unpack(uint packed) => packed == 0 ? Vector4.One : new((packed >> 24 & 255) / 255f,
        (packed >> 16 & 255) / 255f, (packed >> 8 & 255) / 255f, (packed & 255) / 255f);

    private static bool Bool(JsonElement e, string name, bool fallback) => e.TryGetProperty(name, out var v)
        ? v.ValueKind == JsonValueKind.True || v.ValueKind != JsonValueKind.False && fallback : fallback;

    private static float Num(JsonElement e, string name, float fallback) => e.TryGetProperty(name, out var v)
        && v.ValueKind == JsonValueKind.Number && v.TryGetSingle(out var n) && float.IsFinite(n) ? n : fallback;
}
