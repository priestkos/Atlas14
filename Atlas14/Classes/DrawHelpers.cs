using System;
using System.Linq;
using System.Numerics;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif
using Atlas14.Rendering;

namespace Atlas14.Classes;

public static partial class DrawHelpers {
    private static bool DebugMode => MapDrawContext.Current.Config.DebugMode;

    public const uint QuestionMarkIcon = 60071;

    public static void DrawMapMarker(MarkerInfo marker) {
        if (marker.IconId is 0)
            return;

        var context = MapDrawContext.Current;
        // Icon settings apply in both looks, as they did in Mappy
        IconOverridesSeen.Note(marker.IconId);
        marker.Override = IconOverrides.Find(context.Config.IconOverrides, marker.IconId);
        if (IconOverrides.Hides(marker.Override, marker.IsFlag || marker.IsTarget))
            return;
        context.SynchronizePvp();
        context.Pvp.BeginFrame(context.IsPvP, ImGui.GetFrameCount());
        if (!context.Pvp.Consider(marker))
            return;
        if (context.Config.IsAtlas) {
            marker.IconId = RemapIcon(marker);
            marker.IsSpotlighted = context.Spotlight?.Matches(marker) == true;
            context.Visibility.BeginFrame(context);
            if (!context.PrepareMarker(marker) && context.Spotlight?.Matches(marker) != true)
                return;
            context.Visibility.Count(marker);
            if (!context.IsPvP || !PvpMapPolicy.IsPlayer(marker)) {
                context.EdgePointers.Observe(marker);
                context.MarkerTargets.Observe(marker);
            }
        }

        if ((!context.Config.IsAtlas || !ZoneAreaStyle.IsZoneArea(marker))
            && !MapShape.Contains(marker.Position + marker.Offset + ImGui.GetWindowPos()))
            return;

        if (marker.Position.X < 0.0f || marker.Position.X > 2048.0f * marker.Scale || marker.Position.Y < 0.0f
            || marker.Position.Y > 2048.0f * marker.Scale)
            return;

        marker.IconId = RemapIcon(marker, includeClassic: true);

        if (DebugMode)
            PrepareDebugMarker(marker);

        if (!context.Config.IsAtlas && !context.PrepareMarker(marker))
            return;
        if (context.Config.IsAtlas) {
            var center = marker.Position + marker.Offset + ImGui.GetWindowPos();
            var half = ZoneAreaStyle.IsZoneArea(marker) ? ZoneAreaStyle.TargetHalf(context) : MarkerVisual.HalfSize(marker);
            marker.IsHovered = !context.QuestLog.InputActive
                && ImGui.IsMouseHoveringRect(center - half, center + half, false) && ImGui.IsWindowHovered();
        }
        context.Motion.Observe(marker);

        if (context.Config.IsAtlas && context.Visibility.Visual(marker).X <= .001f)
            return;

        if (context.Markers.Enqueue(marker))
            return;
        DrawPreparedMarker(marker);
    }

    private static void PrepareDebugMarker(MarkerInfo marker) {
        marker.SecondaryText = marker.PrimaryText;
        marker.PrimaryText = () => $"[Debug] IconId: {marker.IconId}";
    }

    internal static uint RemapIcon(MarkerInfo marker, bool includeClassic = false) => marker.IconId switch {
        >= 60483 and <= 60494 when includeClassic && !MapDrawContext.Current.Config.IsAtlas || marker.IsObjective
            || marker.ObjectiveId is > 0 || marker.MarkerType is MarkerType.Fate or MarkerType.Stellar => QuestionMarkIcon,
        60091 => 61731,
        _ => marker.IconId,
    };

    internal static void DrawPreparedMarker(MarkerInfo marker) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.MarkerDraw);
        if (!PvpMapPolicy.Allows(MapDrawContext.Current.IsPvP, marker))
            return;
        if (ZoneAreaStyle.TryDraw(marker, out var zoneDrawn)) {
            if (zoneDrawn && !MapDrawContext.Current.WindowMoveInputBlocked) {
                ProcessInteractions(marker, clickOnRelease: true);
                DrawTooltip(marker);
            }
            return;
        }
        var alpha = MarkerVisual.Alpha(marker);
        if (marker.IsFlag)
            alpha *= MapDrawContext.Current.FlagArrival.FlagAlpha;
        alpha *= MapDrawContext.Current.Spotlight?.MarkerAlpha(marker) ?? 1;
        if (MapDrawContext.Current.Config.IsAtlas && !marker.IsHovered)
            alpha *= MarkerVisual.Opacity;
        if (alpha <= .001f)
            return;
        SpotlightDrawing.DrawMarkerGlow(marker);
        MapDrawContext.Current.QuestLog.DrawMarkerHover(marker);
        if (alpha < 1)
            ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * alpha);
        try {
            DrawPreparedContents(marker);
        }
        finally { if (alpha < 1) ImGui.PopStyleVar(); }
    }

    private static void DrawPreparedContents(MarkerInfo marker) {
        var context = MapDrawContext.Current;

        var attunementAlpha = AetheryteAttunementDrawing.Opacity(marker);
        using (var attunement = FrameScopes.PushStyle(ImGuiStyleVar.Alpha,
            attunementAlpha < 1 ? ImGui.GetStyle().Alpha * attunementAlpha : 1, attunementAlpha < 1)) {
            if (MarkerVisual.UseFlatMarker(marker)) {
                if (MapShape.FeatherWidth > 0 && !FlatMarkerDrawing.FitsFeather(marker)) {
                    DrawRadiusUnderlay(marker);
                    return;
                }
                DrawRadiusUnderlay(marker);
                if (!FlatMarkerDrawing.Draw(marker))
                    return;
            }
            else if (!DrawIcon(marker))
                return;
        }
        AetheryteAttunementDrawing.Ring(marker);
        FateProgress.Draw(marker);
        if (context.Config.IsAtlas && !MarkerVisual.UseFlatMarker(marker))
            ElevationArrow.DrawOnIcon(marker);
        if (context.Config.IsAtlas && MarkerOrder.Tier(marker) > 0) {
            var center = marker.Position + marker.Offset + ImGui.GetWindowPos();
            var half = MarkerVisual.HalfSize(marker) + new Vector2(context.GlobalScale);
            LabelLayout.Reserve(center - half, center + half);
        }
        context.Pvp.RecordDrawn(marker);
        context.Trace?.DrawnMarkers.Add(marker);
        if (!context.WindowMoveInputBlocked) {
            ProcessInteractions(marker);
            DrawTooltip(marker);
        }
    }

    private static unsafe void DrawRadiusUnderlay(MarkerInfo marker) {
        if (marker is not { Radius: { } markerRadius and > 1.0f })
            return;

        var center = marker.Position + marker.Offset + ImGui.GetWindowPos();
        var radius = markerRadius * marker.Scale * MapDrawContext.Current.MapSizeFactor;
        var clipped = !MapShape.ContainsSymbol(center, new Vector2(radius + MapDrawContext.Current.GlobalScale));
        var list = ImGui.GetWindowDrawList();
        if (clipped) {
            var (min, max) = MapShape.Bounds(ImGui.GetWindowPos(), ImGui.GetWindowSize());
            var inset = new Vector2(MapShape.FeatherWidth);
            list.PushClipRect(min + inset, max - inset, true);
        }
        try {
            DrawRadiusCircle(marker, center, radius);
        }
        finally {
            if (clipped)
                list.PopClipRect();
        }
    }

    private static void DrawRadiusCircle(MarkerInfo marker, Vector2 center, float radius) {
        var fillColor = ImGui.GetColorU32(marker.RadiusColor with { W = MapDrawContext.Current.Config.AreaColor.W });
        var radiusColor = ImGui.GetColorU32(
            marker.RadiusOutlineColor with { W = MapDrawContext.Current.Config.AreaOutlineColor.W });

        if (MapDrawContext.Current.Config.IsAtlas) {
            var (fill, outline) = AreaCircleColours.Flat(marker, MapDrawContext.Current.Config);
            fillColor = ImGui.GetColorU32(fill);
            radiusColor = ImGui.GetColorU32(outline);
            var list = ImGui.GetWindowDrawList();
            var scale = MapDrawContext.Current.GlobalScale;
            list.AddCircleFilled(center, radius, fillColor);
            if (AreaCircleColours.IsQuest(marker)) {
                list.AddCircle(center, radius, ImGui.GetColorU32(AreaCircleColours.Halo(outline)), 0,
                    (AreaCircleColours.QuestOutlineWidth + 2 * AreaCircleColours.HaloExtra) * scale);
                list.AddCircle(center, radius, radiusColor, 0, AreaCircleColours.QuestOutlineWidth * scale);
            }
            else
                list.AddCircle(center, radius, radiusColor, 0, scale);
            return;
        }

        ImGui.GetWindowDrawList().AddCircleFilled(center, radius, fillColor);
        ImGui.GetWindowDrawList().AddCircle(center, radius, radiusColor, 0, 3.0f);
    }

    private static bool DrawIcon(MarkerInfo marker) {
        var texture = MapDrawContext.Current.GetIcon(marker.IconId);
        var scale = MarkerVisual.Scale(marker);

        var iconScale = MapDrawContext.Current.Config.IconScale;

        if (marker.IconId is 60401 or 60402) {
            scale *= 2.0f;
        }

        if (IsRegionIcon(marker.IconId)) {
            if (!MapDrawContext.Current.Config.IsAtlas)
                scale = marker.Scale;
            else
                scale = ViewportMath.SymbolScale(scale);
            iconScale = 0.42f;
        }

        ImGui.SetCursorPos(marker.Position + marker.Offset
            - texture.Size * iconScale / 2.0f * scale);
        var cursorScreenPos = ImGui.GetCursorScreenPos();
        var iconSize = texture.Size * scale * iconScale;
        if (!MapShape.ContainsSymbol(cursorScreenPos + iconSize / 2, iconSize / 2)) {
            DrawRadiusUnderlay(marker);
            return false;
        }

        DrawRadiusUnderlay(marker);
        if (MapDrawContext.Current.Config.IsAtlas && !MapDrawContext.Current.IconPlated(marker.IconId)) {
            var list = ImGui.GetWindowDrawList();
            var step = MapDrawContext.Current.GlobalScale;
            var ink = ImGui.GetColorU32(new Vector4(0, 0, 0, .8f));
            foreach (var direction in IconContourDirections) {
                var offset = direction * step;
                list.AddImage(texture.Handle, cursorScreenPos + offset, cursorScreenPos + iconSize + offset,
                    Vector2.Zero, Vector2.One, ink);
            }
        }
        ImGui.Image(texture.Handle, iconSize, Vector2.Zero, Vector2.One, IconOverrides.Unpack(marker.Override?.Tint ?? 0));
        MapDrawContext.Current.MarkerRendering.Record(MarkerDrawPath.GameIcon, marker);

        if (DebugMode) {
            foreach (var x in Enumerable.Range(-1, 3)) {
                foreach (var y in Enumerable.Range(-1, 3)) {
                    ImGui.GetWindowDrawList().AddRect(cursorScreenPos + new Vector2(x, y), cursorScreenPos + iconSize,
                        ImGui.GetColorU32(Vector4.One), 3.0f);
                }
            }

            ImGui.GetWindowDrawList().AddRect(cursorScreenPos, cursorScreenPos + iconSize,
                ImGui.GetColorU32(new Vector4(1, 0, 0, 1)), 3.0f);
        }
        return true;
    }

    private static readonly Vector2[] IconContourDirections = [new(-1, 0), new(1, 0), new(0, -1), new(0, 1)];

    public static bool IsDisallowedIcon(uint iconId) => iconId switch {
        60091 => true,
        _ when IsRegionIcon(iconId) => true,
        _ => false,
    };

    public static bool IsRegionIcon(uint iconId) => iconId switch {
        >= 63200 and < 63900 => true,
        >= 62620 and < 62800 => true,
        _ => false,
    };
}
