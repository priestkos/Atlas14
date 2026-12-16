using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Classes;
using Atlas14.Controllers;

namespace Atlas14.Rendering;

public sealed record ContextMenuItem(string Label, char Icon, Action? Invoke = null,
    IReadOnlyList<ContextMenuItem>? Children = null, bool KeepOpen = false, UnavailableAction Unavailable = UnavailableAction.None);

internal static class LifestreamMenu {
    /// <summary>Right-click menu: change instance, or stop a Lifestream trip that is running. Button-only.</summary>
    public static void Add(List<ContextMenuItem> items) {
        if (!Controllers.LifestreamIpc.Available)
            return;
        if (Controllers.LifestreamIpc.IsBusy()) {
            items.Add(new("Stop Lifestream", AtlasIcons.X, () => Controllers.LifestreamIpc.Abort()));
            return;
        }
        if (!Controllers.LifestreamIpc.CanChangeInstance())
            return;
        var count = Controllers.LifestreamIpc.Instances();
        if (count is < 2 or > 9)
            return;
        var current = Controllers.LifestreamIpc.CurrentInstance();
        var children = new List<ContextMenuItem>(count);
        for (var i = 1; i <= count; i++) {
            var number = i;
            children.Add(number == current
                ? new($"Instance {number} (you are here)", AtlasIcons.Check)
                : new($"Instance {number}", AtlasIcons.Repeat, () => Controllers.LifestreamIpc.ChangeInstance(number)));
        }
        items.Add(new("Change instance with Lifestream", AtlasIcons.Repeat, Children: children));
    }
}

public interface IContextMenuActions {
    string MapName { get; }
    Vector2 Coordinates(Vector2 world);
    bool TrySetFlag(uint mapId, Vector2 world);
    ArrivalFlag? CurrentFlag { get; }
    void RemoveFlag();
    string MapLink(Vector2 world);
    IReadOnlyList<ContextMenuItem> RecentFlags { get; }
    IReadOnlyList<ContextMenuItem> Layers { get; }
    void CaptureKeys();
}

public interface IContextMenuMeasure {
    void Begin(uint mapId, Vector2 world);
}

public sealed partial class ContextMenu {
    public IContextMenuActions? Actions { get; set; }
    public IContextMenuMeasure? Measure { get; set; }
    public string LastAction { get; private set; } = "none";
    public Vector2 World { get; private set; }
    public MarkerInfo? Marker { get; private set; }
    private readonly List<ContextMenuItem> items = [];
    private IReadOnlyList<ContextMenuItem> current = [];

    internal static bool VerifyFlag(ArrivalFlag expected, ArrivalFlag? actual, ArrivalFlag? previous, Action<ArrivalFlag> restore) {
        if (actual is { } placed)
            return placed.Territory == expected.Territory && placed.Map == expected.Map
                && MathF.Abs(placed.World.X - expected.World.X) <= .01f && MathF.Abs(placed.World.Y - expected.World.Y) <= .01f;
        if (previous is { } original)
            restore(original);
        return false;
    }

    private void Build(IMapWindowHost host) {
        items.Clear();
        var actions = Actions;
        var flag = actions?.CurrentFlag;
        var matchesMarker = Marker is not { IsFlag: true } || flag is { } currentFlag && currentFlag.Map == map
            && Vector2.DistanceSquared(host.Renderer.WorldToScreen(currentFlag.World, Vector2.Zero),
                Marker.Position + Marker.Offset) <= .01f;
        void Add(string label, char icon, Action invoke) => items.Add(new(label, icon, invoke));
        bool FlagUnchanged() {
            if (actions?.CurrentFlag == flag && matchesMarker)
                return true;
            Notify("Flag changed. Try again.");
            return false;
        }
        void PlaceFlag(bool share) {
            if (!FlagUnchanged()) return;
            if (actions?.TrySetFlag(map, World) != true)
                Notify("Flag not placed");
            else if (share)
                CopyFlagLink();
        }
        void UseFlag(bool share) {
            if (!FlagUnchanged() || actions == null || flag == null) return;
            if (share)
                CopyFlagLink();
            else
                actions.RemoveFlag();
        }
        void CopyCoordinates() =>
            Copy(CoordinateShare.Text(actions?.Coordinates(World) ?? World, ImGuiShift() ? actions?.MapName : null));
        void Spotlight() => host.Renderer.BeginSpotlight(new(World, host.Renderer.ViewedMapId, SpotlightSource.Search,
            IncludePlayer: true));
        if (Marker is { } marker) {
            Add("Spotlight", AtlasIcons.Sparkles, Spotlight);
            if (host.Config.TravelActions && MapDrawContext.Current.Assistance is { } objectiveTravel
                && (marker.IsObjective || MarkerIcon.Family(marker) is MarkerIconFamily.Quest or MarkerIconFamily.Leve))
                Add("Show nearest aetheryte", AtlasIcons.Compass,
                    () => objectiveTravel.OfferContextTarget(new(World, host.Renderer.ViewedMapId,
                        SpotlightSource.Quest, Icon: marker.IconId),
                        host.Now));
            if (actions != null && marker.IsFlag)
                Add("Remove flag", AtlasIcons.Flag, () => UseFlag(false));
            else if (actions != null)
                Add("Set flag here", AtlasIcons.Flag, () => PlaceFlag(false));
            if (actions != null && marker.IsFlag)
                Add("Copy flag link", AtlasIcons.MessageSquare, () => UseFlag(true));
            else {
                Add("Copy name", AtlasIcons.Copy,
                    () => Copy(marker.PrimaryText?.Invoke() ?? FlatMarkerDrawing.Label(marker)));
                Add("Copy coordinates", AtlasIcons.Copy, CopyCoordinates);
            }
            var group = MarkerVisibility.Group(marker);
            void Hide() => MapDrawContext.Current.Visibility.Toggle(group);
            var hideLabel = "Hide all " + MarkerGroups.ShortNames[(int)group];
            if (!MarkerVisibility.IsPriority(marker))
                Add(hideLabel, AtlasIcons.EyeOff, Hide);
            else {
                var index = items.Count;
                items.Add(new(hideLabel, AtlasIcons.EyeOff, () => {
                    items[index] = new("Click again to hide them", AtlasIcons.EyeOff, Hide);
                }, KeepOpen: true));
            }
        }
        else {
            if (actions != null)
                Add("Set flag here", AtlasIcons.Flag, () => PlaceFlag(false));
            if (flag != null)
                Add("Remove flag", AtlasIcons.Flag, () => UseFlag(false));
            if (host.Config.Pins && MapDrawContext.Current.Assistance?.PinLayer is { } pins)
                Add("Add pin here", AtlasIcons.MapPin, () => pins.Edit(host.Renderer.ViewedMapId, World));
            Add("Copy coordinates", AtlasIcons.Copy, CopyCoordinates);
            if (actions != null)
                Add("Flag here and copy link", AtlasIcons.MessageSquare, () => PlaceFlag(true));
            if (host.Config.TravelActions && MapDrawContext.Current.Assistance is { } assistance) {
                Add("Show nearest aetheryte", AtlasIcons.Compass, () => {
                    Spotlight();
                    assistance.OfferContextTarget(new(World, host.Renderer.ViewedMapId, SpotlightSource.Search),
                        host.Now);
                });
            }
            if (Measure != null)
                Add("Measure from here", AtlasIcons.Crosshair, () => Measure.Begin(host.Renderer.ViewedMapId, World));
            if (actions?.RecentFlags is { Count: > 0 } flags) {
                var recent = new List<ContextMenuItem>(flags.Count);
                foreach (var item in flags)
                    recent.Add(item.Invoke is { } invoke ? item with { Invoke = () => {
                        if (FlagUnchanged()) invoke();
                    } } : item);
                items.Add(new("Recent flags", AtlasIcons.Flag, Children: recent));
            }
            if (actions?.Layers is { Count: > 0 } layers)
                items.Add(new("Layers", AtlasIcons.Layers, Children: layers));
            LifestreamMenu.Add(items);
        }
        if (Marker == null) {
            var presets = new List<ContextMenuItem>();
            foreach (var item in MapDrawContext.Current.WindowPresets.Menu(host.Config))
                presets.Add(item.Invoke == null && item.Children == null
                    ? item with { Unavailable = UnavailableAction.PresetsFull } : item);
            items.Add(new("Window presets", AtlasIcons.LayoutGrid, Children: presets));
        }
        current = items;
    }
}
