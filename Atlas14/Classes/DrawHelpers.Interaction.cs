using System.Numerics;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif
using Atlas14.Rendering;

namespace Atlas14.Classes;

public static partial class DrawHelpers {
    private static (uint Icon, uint Data) zonePress;
    private static Vector2 zonePressAt;
    private static int zonePressFrame;

    private static void ProcessZoneClick(MarkerInfo marker, global::System.Action open) {
        var key = (marker.IconId, marker.DataId ?? 0);
        var frame = ImGui.GetFrameCount();
        if (ImGui.IsItemClicked(ImGuiMouseButton.Left)) {
            zonePress = key;
            zonePressAt = ImGui.GetMousePos();
            zonePressFrame = frame;
            return;
        }

        if (zonePress != key || zonePressFrame < frame - 1)
            return;
        var tolerance = 4 * MapDrawContext.Current.GlobalScale;
        if (ImGui.IsMouseDragging(ImGuiMouseButton.Left)
            || Vector2.DistanceSquared(ImGui.GetMousePos(), zonePressAt) > tolerance * tolerance) {
            zonePress = default;
            return;
        }
        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left)) {
            zonePress = default;
            if (ImGui.IsItemHovered())
                open();
        }
        else if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
            zonePressFrame = frame;
        else
            zonePress = default;
    }

    private static void ProcessInteractions(MarkerInfo marker, bool clickOnRelease = false) {
        if (MapDrawContext.Current.Config is { IsAtlas: true, AtlasContextMenu: true }) {
            MapDrawContext.Current.ContextMenu.Observe(marker);
            if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
                return;
        }
        if (marker.Override is { AllowClick: false })
            return; // Icon settings: clicks off for this icon (the right-click menu above still works)
        if (marker is { OnRightClicked: { } rightClickAction } && ImGui.IsItemClicked(ImGuiMouseButton.Right)) {
            rightClickAction.Invoke();
        }

        if (marker is { OnLeftClicked: { } leftClickAction }) {
            if (clickOnRelease)
                ProcessZoneClick(marker, leftClickAction);
            else if (ImGui.IsItemClicked(ImGuiMouseButton.Left))
                leftClickAction.Invoke();
        }
    }

    private static string hoverTextKey = "", hoverTextTitle = "", hoverTextBody = "";
    private static double hoverTextAt;

    private static unsafe void DrawTooltip(MarkerInfo marker) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.MarkerTooltip);
        if (MapDrawContext.Current.ReportCapture || marker.Override is { AllowTooltip: false } && !DebugMode)
            return;
        var isActivatedViaRadius = false;

        if (marker is { Radius: { } sameRadius and > 1.0f }) {
            var center = marker.Position + marker.Offset + ImGui.GetWindowPos();
            var radius = sameRadius * marker.Scale * MapDrawContext.Current.MapSizeFactor;

            if (MapDrawContext.Current.IsRadiusHovered(center, radius)
                && (MapShape.FeatherWidth <= 0
                    || MapShape.ContainsSymbol(center, new Vector2(radius + MapDrawContext.Current.GlobalScale))
                        && MapShape.Contains(ImGui.GetMousePos()))) {
                isActivatedViaRadius = true;
            }
        }

        if (isActivatedViaRadius || ImGui.IsItemHovered()) {
            using var textFont = MapDrawContext.Current.Config.IsAtlas
                ? MapDrawContext.Current.GetChromeFont(AtlasTheme.TextSize * MapDrawContext.Current.GlobalScale, ChromeFontRole.Body)?.Push()
                : null;
            if (MapDrawContext.Current.Config.IsAtlas && MapDrawContext.Current.Config.HoverCardStyle == 0) {
                string key, title, body;
                using (BenchmarkProbe.Measure(BenchmarkSection.HoverText)) {
                    key = FlatMarkerDrawing.Key(marker);
                    var now = ImGui.GetTime();
                    var cacheX = (int)global::System.MathF.Round(marker.Position.X);
                    var cacheY = (int)global::System.MathF.Round(marker.Position.Y);
                    var cacheKey = $"{key}@{cacheX},{cacheY}";
                    if (marker.Source != Rendering.MapMarkerSource.ObjectTable && cacheKey == hoverTextKey
                        && now - hoverTextAt < .25) {
                        title = hoverTextTitle;
                        body = hoverTextBody;
                    }
                    else {
                        title = marker.PrimaryText?.Invoke() ?? "";
                        var label = FlatMarkerDrawing.Label(marker);
                        var secondary = marker.FateProgress?.Text ?? marker.SecondaryText?.Invoke();
                        body = PlayerDrawing.IsPlayerMarker(marker) ? secondary ?? ""
                            : string.IsNullOrWhiteSpace(secondary) ? label
                            : NamesCategory(secondary, label) ? secondary : $"{label}\n{secondary}";
                        hoverTextKey = cacheKey;
                        hoverTextAt = now;
                        hoverTextTitle = title;
                        hoverTextBody = body;
                    }
                }
                if (title.Length > 0)
                    using (BenchmarkProbe.Measure(BenchmarkSection.HoverQueue))
                        HoverCardDrawing.Draw(key, title, body, FlatMarkerDrawing.Category(marker), marker);
                return;
            }
            if (marker.PrimaryText?.Invoke() is { Length: > 0 } primaryText) {
                using var popupStyle = MapDrawContext.Current.Config.IsAtlas ? PopupSurface.Push(PopupFaces.Chrome) : (PopupSurface.Scope?)null;
                ImGui.SetNextWindowViewport(ImGui.GetWindowViewport().ID);
                ImGui.BeginTooltip();
                if (MapDrawContext.Current.Config.IsAtlas) {
                    UiMotion.DrawPopupEdge(AtlasTheme.ChromeScale);
                    PopupDiagnostics.Capture("marker-tooltip", AtlasTheme.Radius.Popup * AtlasTheme.ChromeScale);
                }

                ImGui.Image(MapDrawContext.Current.GetIcon(marker.IconId).Handle,
                    new Vector2(32.0f) * MapDrawContext.Current.GlobalScale);

                ImGui.SameLine();
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 7.5f * MapDrawContext.Current.GlobalScale);
                var cursorPosition = ImGui.GetCursorPos();
                ImGui.Text(primaryText);

                if ((MapDrawContext.Current.Config.IsAtlas ? marker.FateProgress?.Text ?? marker.SecondaryText?.Invoke()
                    : marker.SecondaryText?.Invoke()) is { Length: > 0 } secondaryText) {
                    ImGui.SameLine();
                    ImGui.SetCursorPos(cursorPosition);
                    ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(128 / 255.0f, 128 / 255.0f, 128 / 255.0f, 1));
                    ImGui.TextUnformatted($"\n{secondaryText}");
                    ImGui.PopStyleColor();
                }
                ImGui.EndTooltip();
            }
        }
    }

    private static bool NamesCategory(string secondary, string label) {
        foreach (var part in label.Split(" / "))
            if (secondary.Contains(part, global::System.StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }
}
