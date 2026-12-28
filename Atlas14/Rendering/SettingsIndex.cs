using System;
using System.Numerics;

namespace Atlas14.Rendering;

internal readonly record struct SettingsIndex(float Width, bool Compact) {
    public static readonly Vector4 Paper = Vector4.Lerp(AtlasPalette.Surface, Vector4.Zero, .28f) with { W = 1 };
    public static readonly Vector4 Active = Vector4.Lerp(Paper, AtlasPalette.WarmAccent, .13f);
    public static readonly Vector4 Band = Vector4.Lerp(AtlasPalette.Surface, AtlasPalette.Text, .055f) with { W = 1 };

    public static SettingsIndex Measure(float width, float scale, float label) {
        var full = MathF.Max(176 * scale, label + 78 * scale);
        return width < MathF.Max(640 * scale, full + 452 * scale)
            ? new(56 * scale, true) : new(full, false);
    }
}
