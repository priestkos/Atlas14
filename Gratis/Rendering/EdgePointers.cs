using System;
using System.Collections.Generic;
using System.Numerics;
using Gratis.Classes;
#if GRATIS_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Gratis.Rendering;

public readonly record struct EdgePointerTarget(Vector2 World, string Name, Vector4 Colour, SpotlightSource Source,
    uint? Icon = null);

public sealed class EdgePointers {
    private readonly List<EdgePointerTarget> targets = [];
    private readonly List<EdgePointerBounds> obstacles = [];
    private (Vector2 Min, Vector2 Max, Vector4 Feedback, Vector4 Coordinates) awake;
    internal Vector4 ReturningToolbar { get; set; }
    private Vector2 sortOrigin;
    private Comparison<EdgePointerTarget>? nearestFirst;
    public List<(EdgePointerTarget Target, Vector2 Center, float Distance)> Drawn { get; } = [];
    public bool InputActive { get; private set; }
    internal readonly List<EdgePointerBounds> HitAreas = [];
    public bool PointerOver {
        get {
            if (!MapDrawContext.Current.Config.IsGratis || !MapDrawContext.Current.Config.EdgePointers)
                return false;
            var mouse = ImGui.GetMousePos();
            foreach (var area in HitAreas)
                if (area.Contains(mouse))
                    return true;
            return false;
        }
    }
    private MapRendererFrame? renderer;
    public void Begin(MapRendererFrame frame) {
        renderer = frame;
        targets.Clear();
    }

    public void ClearPvp() {
        targets.Clear();
        Drawn.Clear();
        HitAreas.Clear();
        awake = default;
        InputActive = false;
    }

    public void Observe(MarkerInfo marker) {
        if (MapDrawContext.Current.IsPvP && PvpMapPolicy.IsPlayer(marker))
            return;
        var config = MapDrawContext.Current.Config;
        if (!config.IsGratis || !config.EdgePointers || renderer == null)
            return;
        var quest = MarkerIcon.TryQuest(marker.IconId, out var q) && q.MainScenario
            && q.State is QuestMarkerState.InProgress or QuestMarkerState.Complete;
        var priority = marker.IsFlag || marker.IsTarget || marker.IsTracked || marker.IsObjective
            || marker.IsSpotlighted || quest;
        var party = config.EdgePointerParty
            && MarkerIcon.Family(marker) is MarkerIconFamily.Party or MarkerIconFamily.Alliance;
        if (!priority && !party)
            return;
        if (!priority && MapDrawContext.Current.Visibility.State(
            MarkerVisibility.Group(marker)) is MarkerVisibilityState.Quiet or MarkerVisibilityState.Hidden)
            return;
        var screen = ImGui.GetWindowPos() + marker.Position + marker.Offset;
        Add(new(renderer.ScreenToWorld(screen, ImGui.GetWindowPos()),
            marker.PrimaryText?.Invoke() ?? FlatMarkerDrawing.Label(marker),
            FlatMarkerDrawing.Color(FlatMarkerDrawing.Category(marker)),
            marker.IsFlag ? SpotlightSource.Flag : SpotlightSource.Quest, marker.IconId));
    }

    private void Add(EdgePointerTarget target) {
        if (!float.IsFinite(target.World.X) || !float.IsFinite(target.World.Y))
            return;
        foreach (var other in targets)
            if (Vector2.DistanceSquared(other.World, target.World) < 1)
                return;
        targets.Add(target);
    }

    private int CompareDistance(EdgePointerTarget a, EdgePointerTarget b) =>
        Vector2.DistanceSquared(a.World, sortOrigin).CompareTo(Vector2.DistanceSquared(b.World, sortOrigin));

    public void Draw(IMapWindowHost host) {
        Drawn.Clear();
        HitAreas.Clear();
        InputActive = false;
        if (!host.Config.IsGratis || !host.Config.EdgePointers || !host.Renderer.ViewportReady)
            return;
        var context = MapDrawContext.Current;
        var s = context.GlobalScale;
        if (host.Renderer.Spotlight is { Active: true, Request: { } request })
            Add(new(request.Target, "Spotlight target", FlatMarkerDrawing.Color(MarkerCategory.Objective),
                request.Source, request.Icon));
        if (host.Config.Pins && context.Assistance?.PinLayer is { } pins)
            foreach (var pin in pins.Store.ForMap(host.Renderer.ViewedMapId))
                if (pin.Pointer)
                    Add(new(pin.World, pin.Title, PinOverlay.Colours[pin.Colour], SpotlightSource.Pin));
        var origin = ImGui.GetWindowPos();
        var (min, max) = MapShape.Bounds(origin, ImGui.GetWindowSize());
        var hiding = host.Config.AutoHideChrome && !host.Config.PinChrome
            && context.Chrome.ControlsAlpha(host.Config) < .05f;
        if (!hiding)
            awake = (min, max, FeedbackButtonDrawing.LastBounds, MapWindowDrawing.CoordinateBounds);
        if (targets.Count == 0)
            return;
        obstacles.Clear();
        var gap = GratisTheme.Grid * s;
        var returning = hiding && awake.Min == min && awake.Max == max;
        ChromeLayout.CollectEdgeObstacles(obstacles, gap, ReturningToolbar,
            returning && host.Config.ShowFeedbackButton ? awake.Feedback : default,
            returning && host.Config.ShowCoordinateBar ? awake.Coordinates : default);
        var playerPosition = host.PlayerPosition;
        sortOrigin = playerPosition ?? Vector2.Zero;
        targets.Sort(nearestFirst ??= CompareDistance);
        using var font = context.GetChromeFont(GratisTheme.SmallTextSize * s, ChromeFontRole.Chip)?.Push();
        foreach (var target in targets) {
            if (Drawn.Count >= Math.Clamp(host.Config.EdgePointerMax, 1, 12))
                break;
            var screen = host.Renderer.WorldToScreen(target.World, origin);
            var outside = EdgePointerMath.Outside(screen, min, max, host.Config.MapCircle);
            if (outside <= 0)
                continue;
            var distance = playerPosition is { } player ? Vector2.Distance(target.World, player) : float.NaN;
            var label = host.Config.EdgePointerDistance && float.IsFinite(distance) ? $"{distance:0}y" : "";
            var half = new Vector2(label.Length == 0 ? 13 * s : (ImGui.CalcTextSize(label).X + 34 * s) / 2, 12 * s);
            if (!EdgePointerMath.Project(screen, min, max, host.Config.MapCircle, half, 8 * s, obstacles,
                out var point))
                continue;
            obstacles.Add(new(point - half - new Vector2(gap), point + half + new Vector2(gap)));
            Drawn.Add((target, point, distance));
            var pulse = (host.Config.InterfaceAnimations == InterfaceAnimationMode.Off) ? 1 : .87f + .13f * MathF.Sin((float)host.Now * MathF.Tau / 1.8f);
            var alpha = Math.Clamp(outside / (20 * s), 0, 1);
            var list = ImGui.GetWindowDrawList();
            MapWindowDrawing.DrawSurface(list, point - half, point + half, GratisTheme.Radius.Control * s,
                alpha: alpha, surfaceOpacity: 1);
            var tip = point - new Vector2(half.X - 12 * s, 0);
            var direction = Vector2.Normalize(screen - (min + max) / 2);
            var side = new Vector2(-direction.Y, direction.X);
            var colour = ImGui.GetColorU32(target.Colour with { W = alpha * pulse });
            list.AddLine(tip - direction * 4 * s + side * 5 * s, tip + direction * 3 * s, colour, 2 * s);
            list.AddLine(tip + direction * 3 * s, tip - direction * 4 * s - side * 5 * s, colour, 2 * s);
            if (label.Length > 0)
                TextDrawing.Draw(list, point + new Vector2(-half.X + 25 * s, -TextDrawing.Measure(label).Y / 2),
                    ImGui.GetColorU32(target.Colour with { W = alpha }), label);
            if (alpha < .8f)
                continue;
            HitAreas.Add(new(point - half, point + half));
            if (context.WindowMoveInputBlocked || context.Measure.InputActive || host.Palette?.IsOpen == true
                || !ImGui.IsWindowHovered())
                continue;
            if (!ImGui.IsMouseHoveringRect(point - half, point + half, false))
                continue;
            InputActive = true;
            UiMotion.TooltipText(target.Name);
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
                host.Renderer.BeginSpotlight(new(target.World, host.Renderer.ViewedMapId, target.Source,
                    Icon: target.Icon));
        }
    }

    public string Diagnostics() => $"edge-pointers enabled={MapDrawContext.Current.Config.EdgePointers} "
        + $"candidates={targets.Count} drawn={Drawn.Count} max={MapDrawContext.Current.Config.EdgePointerMax} "
        + $"priority-only={!MapDrawContext.Current.Config.EdgePointerParty}";
}
