using System;
using System.Numerics;
using Atlas14.Classes;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public enum ElevationDirection : sbyte { Below = -1, Level = 0, Above = 1 }

public static class ElevationArrow {
    public const float Threshold = 15f;

    public static ElevationDirection Classify(float objectiveY, float playerY) {
        if (objectiveY == 0f || !float.IsFinite(objectiveY) || !float.IsFinite(playerY))
            return ElevationDirection.Level;
        var delta = objectiveY - playerY;
        return delta >= Threshold ? ElevationDirection.Above
            : delta <= -Threshold ? ElevationDirection.Below
            : ElevationDirection.Level;
    }

    public static bool Applies(uint objectiveId, uint viewedMapId, uint playerMapId, uint viewedTerritoryId,
        uint playerTerritoryId) =>
        objectiveId != 0 && viewedMapId != 0 && viewedMapId == playerMapId
        && viewedTerritoryId != 0 && viewedTerritoryId == playerTerritoryId;

    public static bool Shows(MarkerInfo marker) => marker.Elevation != ElevationDirection.Level;

    public static string Describe(float objectiveY, float playerY) {
        var direction = Classify(objectiveY, playerY);
        return $"dy={objectiveY - playerY:+0.#;-0.#;0} elev="
            + (direction == ElevationDirection.Above ? "up" : direction == ElevationDirection.Below ? "down" : "level");
    }

    public const float OutlineWidth = 1.5f;

    public static (Vector2 Center, float Radius) Layout(Vector2 center, float radius, float scale) {
        var disc = MathF.Max(4.2f * scale, radius * .5f);
        var offset = MathF.Max(radius * .72f + disc * .3f, (disc + (OutlineWidth + .25f) * scale) / 1.41421356f);
        return (center + new Vector2(offset, offset), disc);
    }

    public static (Vector2 A, Vector2 B, Vector2 C) Triangle(Vector2 center, float disc, ElevationDirection direction) {
        var sign = direction == ElevationDirection.Above ? -1f : 1f;
        var half = disc * .55f;
        var tall = disc * .5f;
        return (center + new Vector2(0, sign * tall),
            center + new Vector2(-half, -sign * tall),
            center + new Vector2(half, -sign * tall));
    }

    public static void Draw(ImDrawListPtr list, Vector2 center, float radius, MarkerInfo marker) {
        if (!Shows(marker)) return;
        var scale = MapDrawContext.Current.GlobalScale;
        var (badge, disc) = Layout(center, radius, scale);
        if (!MapShape.ContainsSymbol(badge, new Vector2(disc + OutlineWidth * scale)))
            return;
        var dark = ImGui.GetColorU32(new Vector4(.025f, .03f, .045f, .95f));
        list.AddCircleFilled(badge, disc + OutlineWidth * scale, dark, 20);
        list.AddCircleFilled(badge, disc, ImGui.GetColorU32(new Vector4(.96f, .96f, .98f, 1)), 20);
        var (a, b, c) = Triangle(badge, disc, marker.Elevation);
        list.AddTriangleFilled(a, b, c, dark);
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
