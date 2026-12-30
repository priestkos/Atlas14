using System;
using System.Linq;
using System.Numerics;
using Atlas14.Classes;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public static class PlayerDrawing {
    public static bool IsPlayerMarker(MarkerInfo marker) => MarkerIcon.Family(marker) is
        MarkerIconFamily.Party or MarkerIconFamily.Alliance or MarkerIconFamily.Player;

    public static void DrawDot(ImDrawListPtr list, Vector2 center, float radius, MarkerIconFamily family, Vector4 tint,
        float alpha = 1) {
        var context = MapDrawContext.Current;
        var scale = context.GlobalScale;
        var party = family == MarkerIconFamily.Party;
        var color = MarkerColors.Player(context.Config, family, tint);
        var diameter = party ? 9f : family == MarkerIconFamily.Alliance ? 8f : 6f;
        radius = MathF.Max(2.5f * scale, radius * diameter / 14);
        list.AddCircleFilled(center, radius, ImGui.GetColorU32(color with { W = color.W * alpha }), 24);
        var outline = family == MarkerIconFamily.Player ? AtlasTheme.Outline : Vector4.One;
        list.AddCircle(center, radius + .75f * scale,
            ImGui.GetColorU32(outline with { W = outline.W * tint.W * alpha }), 24, 1.5f * scale);
    }

    public static void DrawLookLine(Vector2 position, float scale, float angle) {
        var config = MapDrawContext.Current.Config;
        var (min, max) = MapShape.Bounds(ImGui.GetWindowPos(), ImGui.GetWindowSize());
        var radius = MapShape.Rounding(max - min);
        var feather = MapShape.FeatherWidth;
        Span<Vector2> rays = stackalloc Vector2[ConeStride];
        var length = BuildCone(config, position, angle, scale, MapDrawContext.Current.GlobalScale, min, max,
            radius, feather, rays);
        if (length <= 0)
            return;
        var list = ImGui.GetWindowDrawList();
        var fill = config.FlatPlayer ? config.AccentColor with { W = Math.Clamp(config.SoftConeOpacity, 0, 1) }
            : config.PlayerConeColor;
        DrawConeFill(list, position, rays, length, ImGui.GetColorU32(fill), config.FlatPlayer);
        if (config.FlatPlayer)
            return;

        // Stroke only the original sides and arc, never the cut across the map edge.
        var outline = ImGui.GetColorU32(config.PlayerConeOutlineColor);
        var inset = feather + 2;
        if (FeatheredMapDrawing.Depth(position, min, max, radius) < inset)
            return;
        for (var side = -1; side <= 1; side += 2) {
            var offset = ConeRay(position, angle + side * MathF.PI / 4, length, min, max, radius, inset);
            list.AddLine(position, position + offset, outline, 3);
        }
        var count = 0;
        foreach (var ray in rays) {
            if (FeatheredMapDrawing.Depth(position + ray, min, max, radius) >= inset) {
                list.PathLineTo(position + ray);
                count++;
            }
            else if (count > 0) {
                list.PathStroke(outline, ImDrawFlags.None, 3);
                count = 0;
            }
        }
        if (count > 0)
            list.PathStroke(outline, ImDrawFlags.None, 3);
    }

    private static float BuildCone(MapDrawingConfig config, Vector2 position, float angle, float scale,
        float globalScale, Vector2 min, Vector2 max, float radius, float feather, Span<Vector2> rays) {
        var length = (config.FlatPlayer ? config.SoftConeLength * globalScale : config.ConeSize)
            * (config.ScalePlayerCone ? 1 : ViewportMath.SymbolScale(scale));
        if (!float.IsFinite(length) || length <= 0 || !float.IsFinite(angle)
            || !float.IsFinite(position.X) || !float.IsFinite(position.Y)
            || FeatheredMapDrawing.Depth(position, min, max, radius) < feather)
            return 0;
        for (var sector = 0; sector <= ConeSectors; sector++) {
            var theta = angle + (sector / (float)ConeSectors - .5f) * MathF.PI / 2;
            rays[sector] = ConeRay(position, theta, length, min, max, radius, feather);
        }
        return length;
    }

    private static Vector2 ConeRay(Vector2 center, float angle, float length, Vector2 min, Vector2 max,
        float radius, float feather) {
        var direction = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var lo = min + new Vector2(feather) - center;
        var hi = max - new Vector2(feather) - center;
        if (direction.X != 0)
            length = MathF.Min(length, (direction.X > 0 ? hi.X : lo.X) / direction.X);
        if (direction.Y != 0)
            length = MathF.Min(length, (direction.Y > 0 ? hi.Y : lo.Y) / direction.Y);
        if (radius <= feather || FeatheredMapDrawing.Depth(center + direction * length, min, max, radius) >= feather)
            return direction * length;

        // The solid rounded rectangle is convex, so each ray exits it only once.
        var inside = 0f;
        for (var i = 0; i < 16; i++) {
            var mid = (inside + length) / 2;
            if (FeatheredMapDrawing.Depth(center + direction * mid, min, max, radius) >= feather)
                inside = mid;
            else
                length = mid;
        }
        return direction * inside;
    }

    public static void DrawPlayerIcon(Vector2 position, DrawTexture texture, float angle, float mapScale) {
        var scale = MapDrawContext.Current.Config.ScaleWithZoom ? mapScale : 1.0f;
        scale = ViewportMath.SymbolScale(scale);
        scale *= MapDrawContext.Current.Config.PlayerIconScale;

        if (MapDrawContext.Current.Config is { FlatPlayer: true } config) {
            if (!float.IsFinite(scale) || scale <= 0)
                return;
            scale *= MapDrawContext.Current.GlobalScale;
            if (!MapShape.ContainsSymbol(position, new Vector2(13 * scale)))
                return;
            LabelLayout.Reserve(position - new Vector2(13 * scale), position + new Vector2(13 * scale));
            var forward = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var side = new Vector2(-forward.Y, forward.X);
            var tip = position + forward * 11 * scale;
            var left = position - forward * 7 * scale - side * 7 * scale;
            var right = position - forward * 7 * scale + side * 7 * scale;
            var notch = position - forward * 2 * scale;
            var list = ImGui.GetWindowDrawList();
            var color = ImGui.GetColorU32(config.AccentColor);
            list.AddTriangleFilled(tip, left, notch, color);
            list.AddTriangleFilled(tip, notch, right, color);
            var outline = ImGui.GetColorU32(Vector4.One);
            var stroke = 1.5f * MapDrawContext.Current.GlobalScale * MathF.Min(1, MathF.Max(0, config.PlayerIconScale));
            list.AddLine(tip, left, outline, stroke);
            list.AddLine(left, notch, outline, stroke);
            list.AddLine(notch, right, outline, stroke);
            list.AddLine(right, tip, outline, stroke);
            return;
        }

        Span<Vector2> vectors = stackalloc Vector2[4];
        GetRotationVectors(vectors, angle, position, texture.Size / 2.0f * scale);
        foreach (var point in vectors)
            if (!MapShape.ContainsSymbol(point, Vector2.Zero))
                return;

        {
            var min = vectors[0];
            var max = min;
            foreach (var point in vectors) {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            LabelLayout.Reserve(min - Vector2.One, max + Vector2.One);
        }
        ImGui.GetWindowDrawList().AddImageQuad(texture.Handle, vectors[0], vectors[1], vectors[2], vectors[3]);
    }

    private static void GetRotationVectors(Span<Vector2> vectors, float angle, Vector2 center, Vector2 size) {
        var cosA = MathF.Cos(angle + 0.5f * MathF.PI);
        var sinA = MathF.Sin(angle + 0.5f * MathF.PI);

        vectors[0] = center + ImRotate(new Vector2(-size.X * 0.5f, -size.Y * 0.5f), cosA, sinA);
        vectors[1] = center + ImRotate(new Vector2(+size.X * 0.5f, -size.Y * 0.5f), cosA, sinA);
        vectors[2] = center + ImRotate(new Vector2(+size.X * 0.5f, +size.Y * 0.5f), cosA, sinA);
        vectors[3] = center + ImRotate(new Vector2(-size.X * 0.5f, +size.Y * 0.5f), cosA, sinA);
    }

    private static Vector2 ImRotate(Vector2 v, float cosA, float sinA) =>
        new(v.X * cosA - v.Y * sinA, v.X * sinA + v.Y * cosA);

    private const int ConeSectors = 32, ConeStride = ConeSectors + 1;
    private static readonly float[] ConeSine = Enumerable.Range(0, ConeStride)
        .Select(i => MathF.Max(0, MathF.Sin(i * MathF.PI / ConeSectors))).ToArray();

    private static uint ConeColor(uint color, float distance, int sector) {
        var fade = 1 - distance * distance * (3 - 2 * distance);
        var alpha = (uint)((color >> 24) * fade * ConeSine[sector] + .5f);
        return (color & 0xffffff) | (alpha << 24);
    }

    private static void DrawConeFill(ImDrawListPtr list, Vector2 center, ReadOnlySpan<Vector2> rays,
        float length, uint fill, bool soft) {
        if ((fill >> 24) == 0)
            return;
        var rings = soft ? 32 : 1;
        var uv = ImGui.GetFontTexUvWhitePixel();
        list.PrimReserve(rings * ConeSectors * 6, ConeStride * (rings + 1));
        var first = (int)DrawBinding.VertexIndex(list);
        for (var sector = 0; sector < ConeStride; sector++) {
            var reach = MathF.Min(1, rays[sector].Length() / length);
            for (var ring = 0; ring <= rings; ring++) {
                var t = ring / (float)rings;
                var color = soft ? ConeColor(fill, t * reach, sector) : fill;
                list.PrimWriteVtx(center + t * rays[sector], uv, color);
            }
        }
        for (var sector = 0; sector < ConeSectors; sector++) {
            for (var ring = 0; ring < rings; ring++) {
                var a = first + sector * (rings + 1) + ring;
                var b = a + rings + 1;
                list.PrimWriteIdx((ushort)a);
                list.PrimWriteIdx((ushort)(a + 1));
                list.PrimWriteIdx((ushort)(b + 1));
                list.PrimWriteIdx((ushort)a);
                list.PrimWriteIdx((ushort)(b + 1));
                list.PrimWriteIdx((ushort)b);
            }
        }
    }
}