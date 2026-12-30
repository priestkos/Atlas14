using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Atlas14.Classes;

namespace Atlas14.Rendering;

public static class MapWindowDrawing {
    private static int boundsFrame;
    private static MapDrawContext? boundsContext;
    private static Vector4 titleBounds, coordinateBounds;
    public static Vector4 TitleBounds => boundsFrame == ImGui.GetFrameCount()
        && ReferenceEquals(boundsContext, MapDrawContext.Current)
        ? titleBounds : Vector4.Zero;
    public static Vector4 CoordinateBounds => boundsFrame == ImGui.GetFrameCount()
        && ReferenceEquals(boundsContext, MapDrawContext.Current)
        ? coordinateBounds : Vector4.Zero;
    internal static void RecordBounds(Vector2 min, Vector2 max, bool title) {
        if (boundsFrame != ImGui.GetFrameCount() || !ReferenceEquals(boundsContext, MapDrawContext.Current)) {
            titleBounds = coordinateBounds = Vector4.Zero;
            boundsFrame = ImGui.GetFrameCount();
            boundsContext = MapDrawContext.Current;
        }
        if (title)
            titleBounds = new(min.X, min.Y, max.X, max.Y);
        else
            coordinateBounds = new(min.X, min.Y, max.X, max.Y);
    }
    public static void DrawSurface(ImDrawListPtr list, Vector2 min, Vector2 max, float radius, float alpha = 1,
        float? surfaceOpacity = null, string? chromeId = null) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.Surface);
        var context = MapDrawContext.Current;
        if (chromeId != null)
            context.Trace?.Chrome(chromeId);
        var effectiveAlpha = alpha * ImGui.GetStyle().Alpha * UiMotion.BackdropAlpha;
        if (!float.IsFinite(effectiveAlpha) || effectiveAlpha < 1 / 255f)
            return;
        var opacity = surfaceOpacity ?? AtlasTheme.Surface.W;
        list.AddRectFilled(min, max, ImGui.GetColorU32(AtlasTheme.Surface with { W = opacity * alpha }), radius);
        var stroke = context.GlobalScale;
        list.AddRect(min + new Vector2(.5f * stroke), max - new Vector2(.5f * stroke),
            ImGui.GetColorU32(AtlasTheme.Border with { W = AtlasTheme.Border.W * alpha }),
            AtlasTheme.Radius.Inner(radius, .5f * stroke), ImDrawFlags.None, stroke);
    }

    private static uint WithAlpha(Vector4 color, float alphaScale) {
        color.W *= alphaScale;
        return ImGui.ColorConvertFloat4ToU32(color);
    }

    public static void DrawFrameEffects() {
        var config = MapDrawContext.Current.Config;
        var scale = MapDrawContext.Current.GlobalScale;
        var (min, max) = MapShape.Bounds(ImGui.GetWindowPos(), ImGui.GetWindowSize());
        var rounding = MapShape.Current;
        var shortSide = MathF.Min(max.X - min.X, max.Y - min.Y);
        if (shortSide <= 4)
            return;
        var drawList = ImGui.GetWindowDrawList();
        var unit = MathF.Min(scale, shortSide / 64);
        var (stroke, glow) = FrameColors(config, MapShape.FeatherWidth);
        if (glow.W > 0)
            DrawGradientRing(drawList, min, max, rounding, 10 * unit, glow, 2);
        if (stroke.W > 0)
            FrameMaterialDrawing.DrawStroke(drawList, min, max, rounding, unit, stroke);
    }

    internal static (Vector4 Stroke, Vector4 Glow) FrameColors(MapDrawingConfig config, float feather) =>
        (feather > 0 ? Vector4.Zero : new Vector4(1, 1, 1, .14f),
            config.InsetGlow ? config.AccentColor with { W = .65f } : Vector4.Zero);

    private static readonly global::System.Collections.Generic.List<Vector2> ringOuter = [];
    private static readonly global::System.Collections.Generic.List<Vector2> ringInner = [];

    private static void RoundedRectPoints(Vector2 min, Vector2 max, float radius,
        global::System.Collections.Generic.List<Vector2> points) {
        points.Clear();
        radius = MathF.Max(0.0f, MathF.Min(radius, MathF.Min(max.X - min.X, max.Y - min.Y) * 0.5f));
        var segments = FrameMaterialDrawing.ArcSegments(MapShape.Current, MathF.PI / 2);
        var centers = new[] {
            new Vector2(min.X + radius, min.Y + radius),
            new Vector2(max.X - radius, min.Y + radius),
            new Vector2(max.X - radius, max.Y - radius),
            new Vector2(min.X + radius, max.Y - radius) };
        for (var corner = 0; corner < 4; corner++) {
            var startAngle = MathF.PI * (1.0f + corner * 0.5f);
            for (var step = 0; step <= segments; step++) {
                var angle = startAngle + MathF.PI * 0.5f * step / segments;
                points.Add(centers[corner] + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
            }
        }
    }

    internal static void DrawGradientRing(ImDrawListPtr drawList, Vector2 min, Vector2 max, float rounding, float depth,
        Vector4 color, float power) {
        const int bands = 8;
        var white = ImGui.GetFontTexUvWhitePixel();
        for (var band = 0; band < bands; band++) {
            var t0 = band / (float)bands;
            var t1 = (band + 1) / (float)bands;
            RoundedRectPoints(min + new Vector2(depth * t0), max - new Vector2(depth * t0), rounding - depth * t0,
                ringOuter);
            RoundedRectPoints(min + new Vector2(depth * t1), max - new Vector2(depth * t1), rounding - depth * t1,
                ringInner);
            var count = ringOuter.Count;
            var outerColor = WithAlpha(color, MathF.Pow(1.0f - t0, power));
            var innerColor = WithAlpha(color, MathF.Pow(1.0f - t1, power));

            drawList.PrimReserve(count * 6, count * 2);
            var baseIndex = (ushort)DrawBinding.VertexIndex(drawList);
            for (var index = 0; index < count; index++)
                drawList.PrimWriteVtx(ringOuter[index], white, outerColor);
            for (var index = 0; index < count; index++)
                drawList.PrimWriteVtx(ringInner[index], white, innerColor);
            for (var index = 0; index < count; index++) {
                var next = (index + 1) % count;
                drawList.PrimWriteIdx((ushort)(baseIndex + index));
                drawList.PrimWriteIdx((ushort)(baseIndex + next));
                drawList.PrimWriteIdx((ushort)(baseIndex + count + next));
                drawList.PrimWriteIdx((ushort)(baseIndex + index));
                drawList.PrimWriteIdx((ushort)(baseIndex + count + next));
                drawList.PrimWriteIdx((ushort)(baseIndex + count + index));
            }
        }
    }

    private static string? titleSource, titleTrimmed;

    public static void DrawTitleOnMap(string title) {
        var config = MapDrawContext.Current.Config;
        if (!config.ShowTitleOnMap)
            return;

        using var chromeAlpha = new ChromeVisibility.AlphaScope(true, MapDrawContext.Current.Chrome.TitleAlpha(config));
        if (!chromeAlpha.Visible)
            return;
        if (!string.Equals(title, titleSource)) {
            var idIndex = title.IndexOf("###");
            titleSource = title;
            titleTrimmed = idIndex >= 0 ? title[..idIndex] : title;
        }
        title = titleTrimmed!;
        if (string.IsNullOrWhiteSpace(title))
            return;
        BottomCardsDrawing.DrawLocation(title);
    }

    public static void DrawCoordinates(Vector2? character, Vector2? cursor) =>
        BottomCardsDrawing.DrawCoordinates(character, cursor);
}
