using System;
using System.Collections.Generic;
using System.Numerics;

namespace Atlas14.Rendering;

// Per-icon settings: hide one kind of map icon, resize or tint it, and turn its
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
    public const float MinScale = .05f, MaxScale = 20;
    public const int MaxEntries = 4096;

    public static IconOverride? Find(IReadOnlyDictionary<uint, IconOverride>? map, uint icon) =>
        map != null && map.TryGetValue(icon, out var found) && found != null ? found : null;

    public static float ScaleOf(IconOverride? entry) =>
        entry is { Scale: var s } && float.IsFinite(s) ? Math.Clamp(s, MinScale, MaxScale) : 1;

    /// <summary>Hidden, unless it is your flag or your target, which a per-icon setting never hides.</summary>
    public static bool Hides(IconOverride? entry, bool flagOrTarget) => entry is { Hide: true } && !flagOrTarget;

    public static uint Pack(Vector4 colour) {
        static uint Channel(float v) => (uint)MathF.Round(Math.Clamp(float.IsFinite(v) ? v : 1, 0, 1) * 255);
        return Channel(colour.X) << 24 | Channel(colour.Y) << 16 | Channel(colour.Z) << 8 | Math.Max(1u, Channel(colour.W));
    }

    public static Vector4 Unpack(uint packed) => packed == 0 ? Vector4.One : new((packed >> 24 & 255) / 255f,
        (packed >> 16 & 255) / 255f, (packed >> 8 & 255) / 255f, (packed & 255) / 255f);
}
