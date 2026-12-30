using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

internal static class FrameMaterialDrawing {
    private static readonly List<Vector2> outline = [];

    internal static int ArcSegments(float radius, float sweep, float maxStep = .04f) =>
        Math.Clamp((int)MathF.Ceiling(MathF.Abs(sweep)
            / MathF.Min(maxStep, 2 * MathF.Acos(Math.Clamp(1 - .05f / MathF.Max(radius, .05f), -1, 1)))),
            1, 2048);

    private static void Outline(Vector2 min, Vector2 max, float radius) {
        outline.Clear();
        radius = Math.Clamp(radius, 0, MathF.Min(max.X - min.X, max.Y - min.Y) / 2);
        var segments = ArcSegments(radius, MathF.PI / 2, .12f);
        for (var corner = 0; corner < 4; corner++) {
            var center = new Vector2(corner is 0 or 3 ? min.X + radius : max.X - radius,
                corner < 2 ? min.Y + radius : max.Y - radius);
            for (var step = 0; step <= segments; step++) {
                var angle = MathF.PI + corner * MathF.PI / 2 + step * MathF.PI / 2 / segments;
                var point = center + radius * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
                if (outline.Count > 0) {
                    var previous = outline[^1];
                    if (Vector2.DistanceSquared(previous, point) < .0001f)
                        continue;
                }
                outline.Add(point);
            }
        }
        var first = outline[0];
        if (Vector2.DistanceSquared(outline[^1], first) < .0001f)
            outline.RemoveAt(outline.Count - 1);
    }

    private readonly record struct StrokeKey(Vector2 Size, float Radius, float Width);
    private sealed record StrokeShape(Vector2[] Points, Vector2[] Normals);
    private static readonly Dictionary<StrokeKey, StrokeShape> strokeShapes = [];

    private static StrokeShape StrokeShapeFor(Vector2 min, Vector2 max, float radius, float width, float inset) {
        var size = max - min;
        var key = new StrokeKey(size, radius, width);
        if (strokeShapes.TryGetValue(key, out var cached))
            return cached;
        Outline(new Vector2(inset), size - new Vector2(inset), MathF.Max(0, radius - inset));
        var count = outline.Count;
        var points = new Vector2[count];
        var normals = new Vector2[count];
        for (var index = 0; index < count; index++) {
            var point = outline[index];
            var before = Vector2.Normalize(point - outline[(index + count - 1) % count]);
            var after = Vector2.Normalize(outline[(index + 1) % count] - point);
            var normal = new Vector2(before.Y + after.Y, -before.X - after.X);
            normal /= MathF.Max(Vector2.Dot(normal, new Vector2(after.Y, -after.X)), .01f);
            points[index] = point;
            normals[index] = normal;
        }
        if (strokeShapes.Count >= 48)
            strokeShapes.Clear();
        return strokeShapes[key] = new(points, normals);
    }

    internal static void DrawStroke(ImDrawListPtr list, Vector2 min, Vector2 max, float radius, float width,
        Vector4 color) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.Stroke);
        var shortSide = MathF.Min(max.X - min.X, max.Y - min.Y);
        if (shortSide <= 2 || width <= 0)
            return;
        width = Math.Clamp(width, .1f, shortSide / 4);
        var inset = (width + 1) / 2;
        if (max.X - min.X <= inset * 2 || max.Y - min.Y <= inset * 2)
            return;
        var shape = StrokeShapeFor(min, max, radius, width, inset);
        var count = shape.Points.Length;
        var uv = ImGui.GetFontTexUvWhitePixel();
        color.W *= MathF.Min(width, 1);
        var packed = ImGui.GetColorU32(color);
        var clear = packed & 0x00FFFFFFu;
        var half = MathF.Max(0, width - 1) / 2;
        list.PrimReserve(count * 18, count * 4);
        var firstIndex = DrawBinding.VertexIndex(list);
        for (var index = 0; index < count; index++) {
            var point = min + shape.Points[index];
            var normal = shape.Normals[index];
            list.PrimWriteVtx(point + normal * (half + 1), uv, clear);
            list.PrimWriteVtx(point + normal * half, uv, packed);
            list.PrimWriteVtx(point - normal * half, uv, packed);
            list.PrimWriteVtx(point - normal * (half + 1), uv, clear);
        }
        for (var index = 0; index < count; index++) {
            var next = (index + 1) % count;
            for (var band = 0; band < 3; band++) {
                var a = (ushort)(firstIndex + index * 4 + band);
                var b = (ushort)(firstIndex + next * 4 + band);
                list.PrimWriteIdx(a);
                list.PrimWriteIdx(b);
                list.PrimWriteIdx((ushort)(b + 1));
                list.PrimWriteIdx(a);
                list.PrimWriteIdx((ushort)(b + 1));
                list.PrimWriteIdx((ushort)(a + 1));
            }
        }
    }
}
