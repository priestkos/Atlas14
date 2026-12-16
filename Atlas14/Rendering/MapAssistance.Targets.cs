using System.Numerics;
using Atlas14.Controllers;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public sealed partial class MapAssistance {
    private readonly record struct MarkerTarget(Vector2 World, PlaceEntry? Place, uint Icon, uint? DataId, uint Quest,
        string? Title = null, int? Revision = null);

    private MarkerTarget? pressedMarker;
    private Vector2 pressPosition;

    private MarkerTarget? TargetAtPointer(IMapWindowHost host, MarkerTarget? held = null) {
        var context = MapDrawContext.Current;
        if (InputActive || context.WindowMoveInputBlocked || context.Measure.InputActive
            || context.Measure.WantsGesture(host.Config) || context.Measure.HitTest(host, ImGui.GetMousePos())
            || !ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            return null;
        foreach (var (marker, world) in context.MarkerTargets.Targets) {
            if (!marker.IsHovered)
                continue;
            var family = MarkerIcon.Family(marker);
            if (family is MarkerIconFamily.Aetheryte or MarkerIconFamily.Aethernet) {
                var title = marker.PrimaryText?.Invoke() ?? "";
                var revision = places.Revision;
                var place = held is { Place: { } prior, Revision: { } version } previous
                    && previous.Title == title && previous.DataId == marker.DataId && version == revision
                    ? prior : FindTransport(marker, title);
                if (place != null && CanOffer(place))
                    return new(world, place, marker.IconId, marker.DataId, 0, title, revision);
            }
            if (host.Config.AetheryteChips && (marker.IsObjective || family is MarkerIconFamily.Quest or MarkerIconFamily.Leve)) {
                var quest = family == MarkerIconFamily.Quest && marker.ObjectiveId is > 0
                    ? marker.ObjectiveId.Value + 65536u : 0;
                return new(world, null, marker.IconId, marker.DataId, quest);
            }
        }
        return null;
    }

    private void OfferClickedObjective(IMapWindowHost host) {
        if (!TravelReady || !host.Config.TravelActions) {
            hovered = pending = null;
            pressedMarker = null;
            return;
        }
        if (ImGui.IsKeyPressed(ImGuiKey.Escape)) {
            pressedMarker = null;
            return;
        }
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left)) {
            pressPosition = ImGui.GetMousePos();
            pressedMarker = TargetAtPointer(host);
            return;
        }
        if (pressedMarker is not { } pressed)
            return;
        var threshold = ImGui.GetIO().MouseDragThreshold;
        var released = ImGui.IsMouseReleased(ImGuiMouseButton.Left);
        if (ImGui.IsMouseDragging(ImGuiMouseButton.Left)
            || Vector2.DistanceSquared(pressPosition, ImGui.GetMousePos()) >= threshold * threshold
            || TargetAtPointer(host, released ? null : pressed) is not { } current
            || current.Place != pressed.Place || current.Icon != pressed.Icon || current.DataId != pressed.DataId
            || current.Quest != pressed.Quest || Vector2.DistanceSquared(current.World, pressed.World) > .001f) {
            pressedMarker = null;
            return;
        }
        if (!released)
            return;
        pressedMarker = null;
        if (current.Place is { } place) {
            HoverPlace(place, pressPosition);
            anchorWorld = current.World;
            return;
        }
        hovered = null;
        if (current.Quest == 0 || !MapDrawContext.Current.QuestLog.OpenQuest(current.Quest))
            OfferContextTarget(new(current.World, host.Renderer.ViewedMapId, SpotlightSource.Quest,
                Icon: current.Icon), host.Now);
    }
}
