using System.Numerics;
using Atlas14.Classes;
using Atlas14.Data;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public interface IMapWindowHost {
    SystemConfig Config { get; }
    MapRendererFrame Renderer { get; }
    Vector2? PlayerPosition { get; }
    double Now { get; }
    bool SettingsOpen { get; }
    bool ShouldFade { get; }
    bool PlayerMoving => false;
    bool MapFocused => false;
    SubZoneLocation? SubZone => null;
    MapLocation? Location => null;
    string Title { get; }
    ImGuiWindowFlags Flags { get; set; }
    PaletteOverlay? Palette => null;
    void UpdateWindow();
    MoveWorkArea MoveWorkArea => MoveWorkAreaAt(ImGui.GetMousePos());
    MoveWorkArea MoveWorkAreaAt(Vector2 point) => MoveHandleScreen.At(point);
    Vector2 MinimumWindowSize => new Vector2(400, 250) * MapDrawContext.Current.GlobalScale;
    void SaveWindowPosition() {
    }
    void DrawToolbar();
    void DrawCoordinates(bool mapHovered, Vector2 offset);
    void DrawContextMenu(Vector2 offset);
}

public sealed partial class MapWindowFrame {
    public Vector2 MapDrawOffset { get; private set; }
    public HoverFlags HoveredFlags { get; private set; }
    private bool isDragStarted;
    private (ulong Key, long Session) dragView;
    private Vector2 lastWindowSize;
    public bool Dragging => isDragStarted;
    public MoveHandleInput MoveHandle { get; } = new();
    public void ResetWindowInput() {
        isDragStarted = false;
        MapDrawContext.Current.Assistance?.PinLayer?.SuspendInput();
        MoveHandle.Cancel();
    }

    public SubZoneBanner ZoneBanner { get; } = new();
    public void PreDraw(IMapWindowHost host) {
        if (isDragStarted && dragView != host.Renderer.ViewIdentity)
            isDragStarted = false;
        MapDrawContext.Current.WindowPresets.PrepareWindow(host, MoveHandle.Dragging || MoveHandle.Resizing || isDragStarted);
        MoveHandle.PrepareWindow(host);
        PrepareCorner(host, host.Config.WindowPosition, host.Config.WindowSize);
        PrepareGhost(host);
    }

    private static void PrepareCorner(IMapWindowHost host, Vector2 position, Vector2 size) {
        var pins = MapDrawContext.Current.Assistance?.PinLayer;
        var pinInput = pins?.OwnsPointer == true || pins?.OwnsEscape == true;
        MapDrawContext.Current.QuestLog.Prepare(host, position, size, pinInput);
        MapDrawContext.Current.Fates.Prepare(host, position, size, pinInput);
        MapDrawContext.Current.SharedFates.Prepare(host, position, size, pinInput);
    }

    private static bool IsBoundedBy(Vector2 cursor, Vector2 min, Vector2 max) => cursor.X >= min.X && cursor.Y >= min.Y
        && cursor.X <= max.X && cursor.Y <= max.Y;

    public void Draw(IMapWindowHost host) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.Window);
        MapDrawContext.Current.Trace?.BeginFrame(ImGui.GetFrameCount());
        PrepareCorner(host, ImGui.GetWindowPos(), ImGui.GetWindowSize());
        host.UpdateWindow();
        UiMotion.Begin();
        UiMotion.IncludeGhost(Ghost.AnimationActive, Ghost.AnimationKeys);
        ZoneBanner.Update(host.Config, host.SubZone, host.Now);
        MapDrawContext.Current.Measure.BeginFrame();
        MapDrawContext.Current.ContextMenu.Measure ??= MapDrawContext.Current.Measure;
        MapDrawContext.Current.Assistance?.Prepare(host);
        host.Palette?.Prepare(host.Config, ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows));
        var paletteInput = host.Palette?.CapturesInput == true;
        var questInput = MapDrawContext.Current.QuestLog.InputActive
            || MapDrawContext.Current.Fates.InputActive || MapDrawContext.Current.SharedFates.InputActive;
        MapDrawContext.Current.ContextMenu.Prepare(host.Config);
        var pins = MapDrawContext.Current.Assistance?.PinLayer;
        var assistanceInput = pins?.OwnsPointer == true
            || MapDrawContext.Current.Assistance?.BlocksMapInput(isDragStarted) == true
            || MapDrawContext.Current.ContextMenu.CapturesInput;
        var filterInput = !MoveHandle.Dragging && FilterBarDrawing.PointerOver;
        var measureGesture = MapDrawContext.Current.Measure.WantsGesture(host.Config);
        if (paletteInput || assistanceInput || measureGesture || questInput)
            MoveHandle.Cancel();
        else if (!filterInput)
            MoveHandle.Update(host, isDragStarted, MapDrawContext.Current.EdgePointers.PointerOver);
        else
            MoveHandle.YieldEdges();
        var moveBlocked = !filterInput && MoveHandle.BlocksMapInput;
        MapDrawContext.Current.WindowMoveInputBlocked = moveBlocked || paletteInput || assistanceInput || questInput;
        if (moveBlocked || paletteInput || assistanceInput || questInput)
            isDragStarted = false;
        if (host.Config.FollowingPlayer && host.PlayerPosition is { } player)
            host.Renderer.FollowPlayer(player);
        if (host.Config.LockCenterOnMap && !host.Renderer.Spotlight.OwnsViewport) {
            host.Config.PauseFollow();
            host.Renderer.DrawOffset = Vector2.Zero;
        }

        HoveredFlags = HoverFlags.Nothing;

        if (IsBoundedBy(ImGui.GetMousePos(), ImGui.GetCursorScreenPos(),
            ImGui.GetCursorScreenPos() + DrawBinding.ContentRegionMax())) {
            HoveredFlags |= HoverFlags.Window;
        }

        MapDrawOffset = ImGui.GetCursorScreenPos();
        bool mouseOverFrame;
        var opacity = host.Config.GhostMode ? Ghost.Opacity : host.ShouldFade ? host.Config.FadePercent : 1;
        using var fade = FrameScopes.PushStyle(ImGuiStyleVar.Alpha, opacity, true);
        using (var renderChild = FrameScopes.Child("render_child", ImGui.GetContentRegionAvail(),
            ImGuiWindowFlags.NoScrollWithMouse
            | ImGuiWindowFlags.NoScrollbar
            |
            (Ghost.ClickThrough ? ImGuiWindowFlags.NoInputs : ImGuiWindowFlags.None))) {
            if (!renderChild.Visible)
                return;
            MapShape.Update(ImGui.GetWindowSize());
            PrepareCorner(host, ImGui.GetWindowPos(), ImGui.GetWindowSize());

            mouseOverFrame = !paletteInput && !questInput && ChromeVisibility.IsMapFrameHovered();
            var activity = ChromeActivity.None;
            if (moveBlocked)
                activity |= ChromeActivity.WindowMove;
            else if (mouseOverFrame)
                activity |= ChromeActivity.Hover;
            if (isDragStarted)
                activity |= ChromeActivity.Drag;
            if (host.SettingsOpen)
                activity |= ChromeActivity.Settings;
            if (!paletteInput && !moveBlocked && ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows)
                && ImGui.IsAnyItemActive())
                activity |= ChromeActivity.FocusedActiveItem;
            MapDrawContext.Current.Chrome.Update(host.Config, host.Now, activity, parentAlpha: ImGui.GetStyle().Alpha);
            var mapFocused = ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows);
            var mapInteracting = pins?.OwnsPointer != true && !paletteInput && !questInput
                && (isDragStarted || !MapDrawContext.Current.EdgePointers.PointerOver
                    && MapDrawContext.Current.Assistance?.InputActive != true && mouseOverFrame
                    && (ImGui.IsAnyMouseDown() || ImGui.IsAnyItemActive() || ImGui.GetIO().MouseWheel != 0));
            host.Renderer.UpdateFollowInteraction(!moveBlocked && mapInteracting, !moveBlocked && mouseOverFrame,
                mapFocused, host.PlayerPosition);
            MapDrawContext.Current.Visibility.BeginFrame(MapDrawContext.Current);
            using (var moveInput = new MoveHandleInput.InputScope(moveBlocked)) {
                using (var measureInput = new MoveHandleInput.InputScope(measureGesture || paletteInput || questInput))
                    DrawMapElements(host, measureGesture);

                ImGui.SetCursorPos(Vector2.Zero);
                ImGui.Dummy(Vector2.Zero);
                DrawFrameEffects();
                MapDrawContext.Current.Trace?.Chrome("toolbar-call");
                BottomCardsDrawing.Prepare(host.Title, host.SubZone, host.Location);
                bool earlyTravel;
                using (var chromeInput = new MoveHandleInput.InputScope(pins?.BlockMap == true)) {
                    DrawToolbar(host);
                    using var paletteInputScope = new MoveHandleInput.InputScope(paletteInput);
                    pins?.ReserveCompactRoom(host);
                    earlyTravel = MapDrawContext.Current.Assistance?.DrawCompactTravel(host) == true;
                    MapDrawContext.Current.Measure.ReserveDistance(host);
                    MapDrawContext.Current.Trace?.Chrome("coordinates-call");
                    DrawCoordinateBar(host);
                    MapDrawContext.Current.Trace?.Chrome("title-call");
                    MapWindowDrawing.DrawTitleOnMap(host.Title);
                    LocationMenuDrawing.FinishLayout();
                    SubZoneBannerDrawing.Draw(ZoneBanner);
                    FilterBarDrawing.Draw();
                }
                using (var paletteBlock = new MoveHandleInput.InputScope(paletteInput)) {
                    MapDrawContext.Current.Assistance?.Draw(host, earlyTravel);
                    MoveHandle.Draw(host.Config);
                    MapDrawContext.Current.Measure.Draw(host, MoveHandle.Geometry);
                    MapDrawContext.Current.EdgePointers.Draw(host);
                }
            }
            MapDrawContext.Current.QuestLog.Draw(host);
            MapDrawContext.Current.Fates.Draw(host);
            MapDrawContext.Current.SharedFates.Draw(host);
            if (!MapDrawContext.Current.Measure.InputActive && !questInput)
                MapDrawContext.Current.ContextMenu.Draw(host, MapDrawOffset);
            host.Palette?.Draw(host.Config);
            DrawGhostHint(host);
            HoverCardDrawing.DrawTail();
            UiMotion.DrawTooltipTail();
        }

        if (ImGui.IsItemHovered()) {
            HoveredFlags |= HoverFlags.WindowInnerFrame;
        }

        ProcessInputs(host, questInput, mouseOverFrame);
    }

    private void DrawMapElements(IMapWindowHost host, bool measureGesture) {
        host.Renderer.DrawBaseTexture();
        MapDrawContext.Current.FlagArrival.Update(host);
        if (ImGui.IsItemHovered()) {
            HoveredFlags |= HoverFlags.MapTexture;
        }

        LensDrawing.DrawMapHint();
        var context = MapDrawContext.Current;
        var pins = context.Assistance?.PinLayer;
        pins?.PrepareMarkers(host, measureGesture);
        context.WindowMoveInputBlocked |= pins?.BlockMap == true;
        using (var pinInput = new MoveHandleInput.InputScope(pins?.BlockMap == true || pins?.MarkerHovered == true))
            host.Renderer.DrawDynamicElements();
        pins?.DrawMarkers(host);
    }

    private void DrawToolbar(IMapWindowHost host) {
        var pointers = MapDrawContext.Current.EdgePointers;
        pointers.ReturningToolbar = default;
        if (!ShouldShowToolbar(host)) {
            if (host.Config.EdgePointers)
                pointers.ReturningToolbar = MapToolbarDrawing.ReturningToolbarBounds();
            return;
        }

        using (FrameScopes.Group()) {
            host.DrawToolbar();
        }

        if (ImGui.IsItemHovered()) {
            HoveredFlags |= HoverFlags.Toolbar;
        }
    }

    private void DrawCoordinateBar(IMapWindowHost host) {
        if (!host.Config.ShowCoordinateBar) {
            if (host.Renderer.ViewportReady && ChromeVisibility.IsMapFrameHovered())
                host.DrawCoordinates(true, MapDrawOffset);
            return;
        }

        using (FrameScopes.Group()) {
            ImGui.PushID(global::System.HashCode.Combine(host.Renderer.ViewedTerritoryId, host.Renderer.ViewedMapId));
            try { host.DrawCoordinates(host.Renderer.ViewportReady && ChromeVisibility.IsMapFrameHovered(), MapDrawOffset); }
            finally { ImGui.PopID(); }
        }

        if (ImGui.IsItemHovered()) {
            HoveredFlags |= HoverFlags.CoordinateBar;
        }
    }

    private void DrawFrameEffects() => MapWindowDrawing.DrawFrameEffects();

    private static bool ShouldShowToolbar(IMapWindowHost host) => host.Palette?.IsOpen == true
        || MapDrawContext.Current.Chrome.ControlsAlpha(host.Config) * ImGui.GetStyle().Alpha >= .05f;

    private void ProcessInputs(IMapWindowHost host, bool panelInput, bool mouseOverFrame) {
        if (MapDrawContext.Current.Assistance?.PinLayer?.BlockMap == true || panelInput
            || !host.Renderer.ViewportReady || MapDrawContext.Current.QuestLog.InputActive
            || MapDrawContext.Current.Fates.InputActive || MapDrawContext.Current.SharedFates.InputActive
            || MapDrawContext.Current.Measure.InputActive) {
            isDragStarted = false;
            host.Flags |= ImGuiWindowFlags.NoMove;
            return;
        }
        if (!isDragStarted && MapDrawContext.Current.EdgePointers.InputActive) {
            host.Flags |= ImGuiWindowFlags.NoMove;
            return;
        }
        if (MapDrawContext.Current.Assistance?.BlocksMapInput(isDragStarted) == true
            || MapDrawContext.Current.ContextMenu.CapturesInput || !isDragStarted && CoordinateCopy.InputActive
            || FilterBarDrawing.InputActive || LocationMenuDrawing.InputActive) {
            isDragStarted = false;
            return;
        }
        if (MoveHandle.BlocksMapInput || host.Palette?.CapturesInput == true || host.Palette?.IsOpen == true) {
            isDragStarted = false;
            host.Flags |= ImGuiWindowFlags.NoMove;
            return;
        }
        if (host.Config.AtlasContextMenu && ImGui.IsMouseDown(ImGuiMouseButton.Right)) {
            isDragStarted = false;
            return;
        }
        if (mouseOverFrame && ImGui.IsItemClicked(ImGuiMouseButton.Right)) {
            ImGui.OpenPopup("Atlas_Context_Menu");
        }
        else {
            if (mouseOverFrame && HoveredFlags.Any()) {
                if (!host.Config.LockWindow && host.Config.EnableShiftDragMove && ImGui.GetIO().KeyShift) {
                    host.Flags &= ~ImGuiWindowFlags.NoMove;
                }
                else {
                    ProcessMouseScroll(host);
                    ProcessMapDragStart(host);
                    host.Flags |= ImGuiWindowFlags.NoMove;
                }
            }

            ProcessMapDragDragging(host);
            ProcessMapDragEnd();
        }

        if (!host.Config.AtlasContextMenu)
            host.DrawContextMenu(MapDrawOffset);
    }

    private void ProcessMouseScroll(IMapWindowHost host) {
        if (host.Config.ZoomLocked)
            return;
        if (ImGui.GetIO().MouseWheel is 0)
            return;
        if (!HoveredFlags.HasFlag(HoverFlags.WindowInnerFrame))
            return;

        var scale = host.Config.MapScale;
        var wheel = host.Config.ZoomSpeed * ImGui.GetIO().MouseWheel;
        var requestedScale = host.Config.UseLinearZoom ? scale + wheel : scale * (1.0f + wheel);
        host.Renderer.ZoomViewport(requestedScale,
            ImGui.GetMousePos() - MapDrawOffset - host.Renderer.ViewportSize / 2);
    }

    private void ProcessMapDragDragging(IMapWindowHost host) {
        if (ImGui.IsMouseDragging(ImGuiMouseButton.Left) && isDragStarted) {
            host.Renderer.PanViewport(ImGui.GetMouseDragDelta() / host.Config.MapScale);
            ImGui.ResetMouseDragDelta();
        }
    }

    private void ProcessMapDragEnd() {
        if (ImGui.IsMouseReleased(ImGuiMouseButton.Left)) {
            isDragStarted = false;
        }
    }

    private void ProcessMapDragStart(IMapWindowHost host) {
        if (ImGui.GetWindowSize() == lastWindowSize) {
            var pressed = ImGui.IsMouseClicked(ImGuiMouseButton.Left)
                && ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows | ImGuiHoveredFlags.AllowWhenBlockedByActiveItem)
                && (!HoveredFlags.HasFlag(HoverFlags.Toolbar) || MapToolbarDrawing.SearchExitPointerOver);
            if (pressed && !isDragStarted) {
                isDragStarted = true;
                dragView = host.Renderer.ViewIdentity;
            }
        }
        else {
            lastWindowSize = ImGui.GetWindowSize();
            isDragStarted = false;
        }
    }

}