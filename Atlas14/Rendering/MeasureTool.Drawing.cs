using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using Atlas14.Classes;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public sealed partial class MeasureTool {
    private string labelText = "";
    private Vector2 labelPos, labelSize;
    private bool labelCompact;
    private (Vector2 Size, float Scale, bool Circle)? labelRoom;
    private readonly List<(float From, float To)> covered = [];
    private Vector2 hintFirst = new(float.NaN), hintSecond;
    private readonly HintRow[] hintRows = [new("From", ""), new("To", ""), new("Copy", "Right-click", true)];
    private void DrawLabelExit() {
        var alpha = UiMotion.Visibility(ImGui.GetID("##measure-label"), false);
        ChipMin = ChipMax = Vector2.Zero;
        if (alpha <= .001f || labelText.Length == 0)
            return;
        var list = ImGui.GetWindowDrawList();
        using var motion = new UiMotion.VisualScope(list, labelPos, alpha,
            UiMotion.Full ? new Vector2(0, (1 - alpha) * 6 * AtlasTheme.ChromeScale) : Vector2.Zero);
        DrawDistance(list);
    }

    private void DrawDistance(ImDrawListPtr list, bool hovered = false) {
        var s = AtlasTheme.ChromeScale;
        using var font = MapDrawContext.Current.GetChromeFont(
            (labelCompact ? AtlasTheme.SmallTextSize : AtlasTheme.TextSize) * s, ChromeFontRole.Chip)?.Push();
        var copied = ImGui.GetTime() < copiedUntil;
        MapWindowDrawing.DrawSurface(list, labelPos, labelPos + labelSize, AtlasTheme.Radius.Card * s,
            surfaceOpacity: 1);
        if (hovered || copied)
            list.AddRect(labelPos, labelPos + labelSize, ImGui.GetColorU32(AtlasTheme.Crystal),
                AtlasTheme.Radius.Card * s, ImDrawFlags.None, (copied ? 1.5f : 1) * s);
        if (copied && labelCompact) {
            var textSize = TextDrawing.Measure("Copied");
            if (textSize.X <= labelSize.X - 4 * s)
                TextDrawing.Draw(list, labelPos + (labelSize - textSize) / 2, ImGui.GetColorU32(AtlasTheme.Primary), "Copied");
            else
                AtlasIcons.Draw(list, labelPos + labelSize / 2, AtlasIcons.Check, AtlasTheme.Crystal, AtlasTheme.IconSize * s);
            return;
        }
        if (!labelCompact)
            AtlasIcons.Draw(list, labelPos + new Vector2(18 * s, labelSize.Y / 2),
                copied ? AtlasIcons.Check : hovered ? AtlasIcons.Copy : AtlasIcons.Crosshair,
                AtlasTheme.Crystal, AtlasTheme.IconSize * s);
        TextDrawing.Draw(list, labelPos + new Vector2((labelCompact ? 4 : 36) * s, (labelSize.Y - ImGui.GetFontSize()) / 2),
            ImGui.GetColorU32(AtlasTheme.Primary), labelText);
    }

    internal void ReserveDistance(IMapWindowHost host) {
        if (labelRoom is not { } room || !Active || !host.Config.IsAtlas || !host.Config.MeasureTool
            || !host.Renderer.ViewportReady || MapId != host.Renderer.ViewedMapId
            || LocationMenuDrawing.IsOpen || host.Palette?.IsOpen == true)
            return;
        if (room != (ImGui.GetWindowSize(), AtlasTheme.ChromeScale, host.Config.MapCircle)) {
            labelRoom = null;
            return;
        }
        var origin = ImGui.GetWindowPos();
        var (min, max) = MapShape.Bounds(origin, ImGui.GetWindowSize());
        var a = host.Renderer.WorldToScreen(Start, origin);
        var b = host.Renderer.WorldToScreen(End, origin);
        var rounding = MapShape.Rounding(max - min);
        if (!MeasureToolMath.Clip(a, b, min, max, rounding, MathF.Max(3 * AtlasTheme.ChromeScale, MapShape.FeatherWidth),
            out var first, out var last))
            return;
        ChromeLayout.CollectEdgeObstacles(chrome, 0, default, default);
        PlaceDistance(first, last, min, max, rounding, true, reserve: true);
        chrome.Clear();
    }

    private bool PlaceDistance(Vector2 a, Vector2 b, Vector2 min, Vector2 max, float rounding, bool compact,
        bool reserve = false) {
        var s = AtlasTheme.ChromeScale;
        using var font = MapDrawContext.Current.GetChromeFont(
            (compact ? AtlasTheme.SmallTextSize : AtlasTheme.TextSize) * s, ChromeFontRole.Chip)?.Push();
        var text = compact ? string.Create(CultureInfo.InvariantCulture, $"{Distance:0.0}y")
            : string.Create(CultureInfo.InvariantCulture, $"{Distance:0.0} yalms");
        var size = new Vector2(TextDrawing.Measure(text).X + (compact ? 8 : 48) * s,
            (compact ? 24 : AtlasTheme.ControlHeight) * s);
        var inset = MathF.Max(MapShape.FeatherWidth, (compact ? AtlasTheme.Grid : AtlasTheme.Inset) * s);
        if (MeasureToolMath.LabelPosition(a, b, size, min, max, rounding, inset, s, compact, chrome) is not { } pos)
            return false;
        if (reserve) {
            ChromeLayout.ReserveOverlay("measure-space", pos, pos + size);
            return true;
        }
        labelCompact = compact;
        labelText = text;
        labelPos = ChipMin = pos;
        labelSize = size;
        ChipMax = pos + size;
        ChromeLayout.ReserveOverlay("measure", ChipMin, ChipMax);
        return true;
    }

    private void DrawLine(ImDrawListPtr list, Vector2 a, Vector2 b, uint outline, uint colour, float s) {
        covered.Clear();
        foreach (var box in chrome)
            if (MeasureToolMath.Covered(a, b, box, 2.5f * s, out var range))
                covered.Add(range);
        covered.Sort();
        var from = 0f;
        void Segment(float to) {
            if (to <= from)
                return;
            var first = Vector2.Lerp(a, b, from);
            var last = Vector2.Lerp(a, b, to);
            list.AddLine(first, last, outline, 5 * s);
            list.AddLine(first, last, colour, 2 * s);
        }
        foreach (var gap in covered) {
            Segment(gap.From);
            from = MathF.Max(from, gap.To);
        }
        Segment(1);
    }

    private void DrawRuler(IMapWindowHost host) {
        var s = AtlasTheme.ChromeScale;
        var origin = ImGui.GetWindowPos();
        var (min, max) = MapShape.Bounds(origin, ImGui.GetWindowSize());
        var a = host.Renderer.WorldToScreen(Start, origin);
        var b = host.Renderer.WorldToScreen(End, origin);
        var rounding = MapShape.Rounding(max - min);
        var list = ImGui.GetWindowDrawList();
        ChipMin = ChipMax = Vector2.Zero;
        if (!MeasureToolMath.Clip(a, b, min, max, rounding, MathF.Max(3 * s, MapShape.FeatherWidth), out var clippedA,
            out var clippedB))
            return;
        var colour = ImGui.GetColorU32(AtlasTheme.Transport);
        var outline = ImGui.GetColorU32(AtlasTheme.Outline with { W = .65f });
        DrawLine(list, clippedA, clippedB, outline, colour, s);
        foreach (var endpoint in (ReadOnlySpan<Vector2>)[a, b])
            if (MeasureToolMath.Depth(endpoint, min, max, rounding) >= 5 * s && !OverControl(endpoint, 5 * s)) {
                list.AddCircleFilled(endpoint, 5 * s, outline, 16);
                list.AddCircleFilled(endpoint, 3 * s, colour, 16);
            }
        if (!PlaceDistance(clippedA, clippedB, min, max, rounding, false)
            && !PlaceDistance(clippedA, clippedB, min, max, rounding, true)) {
            if (!Dragging && !awaitingEnd)
                labelRoom = (ImGui.GetWindowSize(), s, host.Config.MapCircle);
            return;
        }
        using var motion = UiMotion.Surface("##measure-label", labelPos);
        var hovered = ImGui.IsMouseHoveringRect(ChipMin, ChipMax, false)
            && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
        DrawDistance(list, hovered);
        if (!hovered || ImGui.GetTime() < copiedUntil || Dragging || awaitingEnd)
            return;
        var first = host.Renderer.WorldToMapCoordinates(Start);
        var second = host.Renderer.WorldToMapCoordinates(End);
        if (hintFirst != first || hintSecond != second) {
            hintFirst = first;
            hintSecond = second;
            hintRows[0] = hintRows[0] with { Value = string.Create(CultureInfo.InvariantCulture, $"({first.X:0.0}, {first.Y:0.0})") };
            hintRows[1] = hintRows[1] with { Value = string.Create(CultureInfo.InvariantCulture, $"({second.X:0.0}, {second.Y:0.0})") };
        }
        UiMotion.TooltipCard("Measured line", null, hintRows);
    }
}
