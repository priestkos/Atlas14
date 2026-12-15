using System;
using System.Numerics;
using System.Text;
using Gratis.Classes;
#if GRATIS_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Gratis.Rendering;

public enum MarkerDrawPath {
    GlyphPlate, PlateFallback, Shape, GameIcon, Dot, VectorPlate
}

public sealed class MarkerRendering {
    private readonly int[] counts = new int[6];
    private readonly Sample[] samples = new Sample[4];
    private readonly Area[] areas = new Area[12];
    private readonly record struct Area(uint Icon, Vector2 Texture, Vector2 Size, float Zoom);
    private uint areaMap;
    private int areaCount;
    private readonly record struct Sample(uint Icon, MarkerIconFamily Family, char Glyph, float Pixels, bool Handle);
    private int frame = -1, sampleCount;
    private bool glyphs, checkedFont;
    private char missingGlyph;
    public int Count(MarkerDrawPath path) => counts[(int)path];
    internal void BeginMap(uint map) {
        areaMap = map;
        areaCount = 0;
        ResetCounts();
    }

    internal void RecordArea(MarkerInfo marker, Vector2 texture, Vector2 size) {
        if (areaCount < areas.Length)
            areas[areaCount] = new(marker.IconId, texture, size, marker.Scale);
        areaCount++;
    }
    public bool UseGlyphs {
        get {
            BeginFrame();
            return glyphs;
        }
    }

    private void ResetCounts() {
        frame = ImGui.GetFrameCount();
        Array.Clear(counts);
        sampleCount = 0;
        missingGlyph = '\0';
        glyphs = checkedFont = false;
    }

    public void BeginFrame() {
        if (frame != ImGui.GetFrameCount())
            ResetCounts();
        if (checkedFont)
            return;
        checkedFont = true;
        var context = MapDrawContext.Current;
        if (!context.Config.IsGratis || context.Config.Markers.IconStyle != MarkerIconStyle.Icons)
            return;
        var handle = context.GetIconFont(14 * context.GlobalScale);
        if (handle is null)
            return;
        using var font = handle.Push();
        var ranges = GratisIcons.GlyphRanges;
        for (var i = 0; i + 1 < ranges.Length; i += 2)
            if (!context.TryIconGlyphBounds((char)ranges[i], out _)) {
                missingGlyph = (char)ranges[i];
                return;
            }
        glyphs = true;
    }

    public void Record(MarkerDrawPath path, MarkerInfo marker, float pixels = 0) {
        BeginFrame();
        counts[(int)path]++;
        if (path != MarkerDrawPath.PlateFallback || sampleCount == samples.Length)
            return;
        var family = MarkerIcon.Family(marker);
        samples[sampleCount++] = new(marker.IconId, family, MarkerIcon.Glyph(family), pixels,
            MapDrawContext.Current.GetIconFont(pixels) is not null);
    }

    public string Diagnostics() {
        var context = MapDrawContext.Current;
        var message = new StringBuilder($"markers style={context.Config.Markers.IconStyle} "
            + $"visualStyle={context.Config.VisualStyle} frame={frame} glyph+plate={Count(MarkerDrawPath.GlyphPlate)} "
            + $"plate-fallback={Count(MarkerDrawPath.PlateFallback)} "
            + $"shape={Count(MarkerDrawPath.Shape)} game-icon={Count(MarkerDrawPath.GameIcon)} "
            + $"dot={Count(MarkerDrawPath.Dot)} vector-plate={Count(MarkerDrawPath.VectorPlate)} "
            + $"frameGlyphs={glyphs} missingGlyph=U+{(int)missingGlyph:X4}; {context.IconFontDiagnostics()}");
        for (var i = 0; i < sampleCount; i++) {
            var sample = samples[i];
            message.Append($"; fallback icon={sample.Icon} family={sample.Family} glyph=U+{(int)sample.Glyph:X4} "
                + $"pixels={sample.Pixels:0.##}->{TextDrawing.PixelSize(sample.Pixels)} "
                + $"handle={(sample.Handle ? "ready" : "unavailable/pending")}");
        }
        if (context.Config.IsGratis) {
            message.Append($" areas map={areaMap} drawn={areaCount}");
            for (var i = 0; i < Math.Min(areaCount, areas.Length); i++) {
                var a = areas[i];
                message.Append($" {a.Icon}={a.Texture.X}x{a.Texture.Y}→{a.Size.X:0.#}x{a.Size.Y:0.#}@{a.Zoom:0.####}");
            }
        }
        return message.ToString();
    }
}
