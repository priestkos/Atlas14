using System;
using System.Numerics;
using Atlas14.Classes;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public readonly record struct FateBonusLayout(Vector2 Center, float Radius, float Arm);

public static class FateBonusBadge {
    public static bool Shows(MarkerInfo marker) => marker.FateProgress is { HasBonus: true };

    public const float OutlineWidth = 2f;

    public static FateBonusLayout Layout(Vector2 center, float radius, float scale) {
        var disc = MathF.Max(3.8f * scale, radius * .45f);
        var offset = MathF.Max(radius * .72f + disc * .3f, (disc + (OutlineWidth + .25f) * scale) / 1.41421356f);
        return new(center + new Vector2(offset, -offset), disc, disc >= 5 * scale ? disc * .5f : 0);
    }

    public static void Draw(ImDrawListPtr list, Vector2 center, float radius, MarkerInfo marker) {
        if (!Shows(marker)) return;
        var scale = MapDrawContext.Current.GlobalScale;
        var badge = Layout(center, radius, scale);
        var dark = ImGui.GetColorU32(new Vector4(.025f, .03f, .045f, .95f));
        list.AddCircleFilled(badge.Center, badge.Radius + OutlineWidth * scale, dark, 20);
        list.AddCircleFilled(badge.Center, badge.Radius, ImGui.GetColorU32(AtlasTheme.WarmAccent), 20);
        if (badge.Arm <= 0) return;
        var width = MathF.Max(1, 1.4f * scale);
        list.AddLine(badge.Center - new Vector2(badge.Arm, 0), badge.Center + new Vector2(badge.Arm, 0), dark, width);
        list.AddLine(badge.Center - new Vector2(0, badge.Arm), badge.Center + new Vector2(0, badge.Arm), dark, width);
    }

    public static void DrawOnIcon(MarkerInfo marker) {
        if (!Shows(marker)) return;
        var scale = MapDrawContext.Current.GlobalScale;
        var half = MarkerVisual.HalfSize(marker);
        var center = marker.Position + marker.Offset + ImGui.GetWindowPos();
        if (!MapShape.ContainsSymbol(center, half)) return;
        Draw(ImGui.GetWindowDrawList(), center, MathF.Max(half.X - 2 * scale, 4 * scale), marker);
    }
}
