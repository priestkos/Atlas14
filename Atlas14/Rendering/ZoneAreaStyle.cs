using System;
using System.Numerics;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif
using Atlas14.Classes;

namespace Atlas14.Rendering;

public static class ZoneAreaStyle {
    public const float IconScale = .42f;
    private static readonly Vector4 LightMapTint = new(1, 1, 1, .94f);
    private static readonly Vector4 DarkMapTint = new(.78f, .84f, .92f, .3f);
    private static readonly Vector4 HoverGlow = new(1, 1, 1, .45f);
    private static readonly Vector3 Parchment = new(.66f, .59f, .42f);
    private static MapColourParameters? sampled;
    private static bool sampledDark;

    public static bool IsZoneArea(MarkerInfo marker) => DrawHelpers.IsRegionIcon(marker.IconId);

    public const float TargetSize = 22f;
    public static Vector2 TargetHalf(MapDrawContext context) => new(TargetSize * context.GlobalScale / 2);

    public static bool DarkMap(MapColourParameters parameters) {
        if (sampled is { } known && known == parameters)
            return sampledDark;
        var colour = MapColour.Sample(parameters, Parchment);
        sampledDark = Vector3.Dot(colour, new Vector3(.2126f, .7152f, .0722f)) < .4f;
        sampled = parameters;
        return sampledDark;
    }

    public static Vector4 Tint(MapColourParameters parameters) => DarkMap(parameters) ? DarkMapTint : LightMapTint;

    public static Vector2 Size(MapDrawContext context, MarkerInfo marker) =>
        Size(context, marker, context.GetIcon(marker.IconId));

    private static Vector2 Size(MapDrawContext context, MarkerInfo marker, DrawTexture texture) {
        var size = texture.Size * marker.Scale * IconScale;
        if (!context.Config.IsAtlas || context.RegionIconPath(marker.IconId) is not { } path)
            return size;
        return path.EndsWith(".tex", StringComparison.OrdinalIgnoreCase)
            && !path.EndsWith("_hr1.tex", StringComparison.OrdinalIgnoreCase) ? size * 2 : size;
    }

    public static bool TryDraw(MarkerInfo marker) => TryDraw(marker, out _);

    public static bool TryDraw(MarkerInfo marker, out bool drawn) {
        drawn = false;
        var context = MapDrawContext.Current;
        if (!context.Config.IsAtlas || !IsZoneArea(marker))
            return false;
        var texture = context.GetIcon(marker.IconId);
        if (texture.Handle == default || texture.Size.X <= 0 || texture.Size.Y <= 0)
            return true;
        var size = Size(context, marker, texture);
        if (!float.IsFinite(size.X) || !float.IsFinite(size.Y) || size.X < 1 || size.Y < 1)
            return true;
        var center = marker.Position + marker.Offset + ImGui.GetWindowPos();
        var (min, max) = MapShape.Bounds(ImGui.GetWindowPos(), ImGui.GetWindowSize());
        var half = size / 2;
        if (center.X + half.X <= min.X || center.X - half.X >= max.X || center.Y + half.Y <= min.Y
            || center.Y - half.Y >= max.Y)
            return true;
        // Only zones that link to a map (DataType 1) take part; shapes with no link (Cosmic Exploration overlays) never
        // light up or swallow a click meant for a real zone
        var mask = marker is { IconFamily: MarkerIconFamily.Exit, DataId: > 0 } ? context.ZoneMask(marker.IconId) : null;
        var hovered = false;
        if (mask is not null) {
            var mouse = ImGui.GetMousePos();
            context.ZoneHover.BeginFrame(ImGui.GetFrameCount(), mouse);
            context.ZoneHover.Observe(new ZoneHover.Candidate(marker.IconId, marker.DataId ?? 0, center - half, size, mask));
            hovered = context.ZoneHover.IsWinner(marker.IconId, marker.DataId ?? 0)
                && mask.Contains(ZoneShapeMask.Uv(mouse, center - half, size)) && MapShape.Contains(mouse)
                && ImGui.IsWindowHovered();
        }
        var clip = !context.Config.MapCircle && MapShape.FeatherWidth > 0 && !MapShape.ContainsSymbol(center, half);
        var list = ImGui.GetWindowDrawList();
        if (clip) {
            var inset = new Vector2(MapShape.FeatherWidth);
            list.PushClipRect(min + inset, max - inset, true);
        }
        try {
            var tint = ImGui.GetColorU32(Tint(context.ActiveColourParameters));
            if (context.Config.MapCircle)
                DrawInCircle(list, texture, center - half, size, min, max, tint);
            else
                list.AddImage(texture.Handle, center - half, center + half, Vector2.Zero, Vector2.One, tint);
            if (hovered) {
                // The zone under the mouse lights up, as on the game's own region map
                var glow = ImGui.GetColorU32(HoverGlow);
                if (context.Config.MapCircle)
                    DrawInCircle(list, texture, center - half, size, min, max, glow);
                else
                    list.AddImage(texture.Handle, center - half, center + half, Vector2.Zero, Vector2.One, glow);
            }
            context.MarkerRendering.Record(MarkerDrawPath.GameIcon, marker);
            context.MarkerRendering.RecordArea(marker, texture.Size, size);
            if (mask is not null) {
                // Clickable over its painted shape only: the item covers the texture, but exists only while the
                // mouse is on this zone's shape and no smaller zone's shape (ZoneHover)
                if (hovered) {
                    ImGui.SetCursorPos(marker.Position + marker.Offset - half);
                    ImGui.Dummy(size);
                    ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
                    drawn = true;
                }
            }
            else if (MapShape.Contains(center)) {
                var target = TargetHalf(context);
                ImGui.SetCursorPos(marker.Position + marker.Offset - target);
                ImGui.Dummy(target * 2);
                drawn = true;
            }
        }
        finally {
            if (clip)
                list.PopClipRect();
        }
        return true;
    }

    private static void DrawInCircle(ImDrawListPtr list, DrawTexture texture, Vector2 shapeMin, Vector2 shapeSize,
        Vector2 min, Vector2 max, uint tint) {
        var center = (min + max) / 2;
        var radius = MathF.Min(max.X - min.X, max.Y - min.Y) / 2;
        var feather = MapShape.FeatherWidth;
        var innerRadius = MathF.Max(0, radius - (feather > 0 ? feather : .5f));
        var outerRadius = feather > 0 ? radius : radius + .5f;
        var segments = FrameMaterialDrawing.ArcSegments(radius, MathF.Tau);
        var clear = tint & 0x00FFFFFFu;
        list.PushClipRect(shapeMin, shapeMin + shapeSize, true);
        DrawBinding.PushTexture(list, texture);
        list.PrimReserve(segments * 9, 1 + segments * 2);
        var first = DrawBinding.VertexIndex(list);
        list.PrimWriteVtx(center, (center - shapeMin) / shapeSize, tint);
        for (var index = 0; index < segments; index++) {
            var angle = index * MathF.Tau / segments;
            var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var inner = center + direction * innerRadius;
            var outer = center + direction * outerRadius;
            list.PrimWriteVtx(inner, (inner - shapeMin) / shapeSize, tint);
            list.PrimWriteVtx(outer, (outer - shapeMin) / shapeSize, clear);
        }
        for (var index = 0; index < segments; index++) {
            var a = (ushort)(first + 1 + index * 2);
            var b = (ushort)(first + 1 + (index + 1) % segments * 2);
            list.PrimWriteIdx((ushort)first);
            list.PrimWriteIdx(a);
            list.PrimWriteIdx(b);
            list.PrimWriteIdx(a);
            list.PrimWriteIdx((ushort)(a + 1));
            list.PrimWriteIdx((ushort)(b + 1));
            list.PrimWriteIdx(a);
            list.PrimWriteIdx((ushort)(b + 1));
            list.PrimWriteIdx(b);
        }
        DrawBinding.PopTexture(list);
        list.PopClipRect();
    }
}
