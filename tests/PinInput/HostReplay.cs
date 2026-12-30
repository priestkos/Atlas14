global using IMapWindowHost = Atlas14.Rendering.HostReplay;
using System.Numerics;

namespace Atlas14.Rendering;

// Host.g.cs links the real marker handler, input scopes, corner preparation and panel Escape branches.
partial class HostReplay {
    static MapDrawContext Context => MapDrawContext.Current;
    static PinOverlay Pins => Context.Assistance.PinLayer;
    public static void Run(Action<bool, string> check) {
        var host = new HostReplay();
        void Frame(string action = "", bool move = false) {
            ImGui.Action = action;
            ImGui.Frame++;
            host.MapFocused = ImGui.Focused;
            Context.WindowMoveInputBlocked = move;
            for (var i = 0; i < 3; i++) PrepareCorner(host, default, default);
            host.Draw(host, Pins, move, false, false, false);
            check(ImGui.Disabled.Count == 0, "balanced scopes: " + action);
        }
        Frame("hover");
        Frame("right", move: true);
        Frame("miss");
        check(!Pins.Visible && ImGui.FocusCalls == 0, "no focus on hover, blocked right or miss");
        Frame("right");
        check(Pins.Visible && ImGui.FocusCalls == 1, "unfocused first right click focuses and opens");
        Frame();
        check(Pins.Visible, "retained after focus handoff");
        ImGui.Focused = false;
        Frame();
        check(!Pins.Visible && !ImGui.Focused, "focus loss dismisses without reclaim");
        Frame("pin-down");
        check(!host.MapFocused && ImGui.Focused && Pins.Spotlights == 0, "pin press takes focus before host snapshot updates");
        Frame("pin-up");
        check(Pins.Spotlights == 1 && !Pins.Visible, "first unfocused left click spotlights once");
        Frame("pin-down");
        ImGui.Focused = false;
        Frame("pin-up");
        check(Pins.Spotlights == 1 && !ImGui.Focused, "focus loss cancels left gesture");
        ImGui.Focused = true;
        Frame("right");
        Frame("inside");
        Frame("inside-up");
        check(Pins.Visible && Pins.Activations == 1, "card control remains usable");
        Frame("press");
        check(!Pins.Visible && host.Blocked, "outside toolbar press only dismisses");
        check(host.CoordinatesBlocked, "dismissal cannot activate coordinate copy");
        check(Context.TravelBlocked, "dismissal cannot activate travel");
        Frame("hold");
        check(host.Blocked, "toolbar remains blocked during hold");
        Frame("release");
        check(host.Blocked && host.Clicks == 0, "toolbar release cannot activate");
        Frame("press");
        Frame("release");
        check(host.Clicks == 1, "next toolbar gesture works once");
        check(!Context.TravelBlocked && !host.CoordinatesBlocked, "other controls re-enabled");
        Frame("right");
        Frame("miss");
        check(!Pins.Visible && host.Blocked, "outside right only dismisses");
        Frame("right-hold");
        Frame("right-release");
        check(host.Blocked && Pins.BlockMap, "right release remains consumed");
        Frame("miss");
        check(!host.Blocked && !Pins.BlockMap, "next map context gesture works");
        foreach (var panel in new Panel[] { Context.QuestLog, Context.QuestLog, Context.Fates, Context.SharedFates }) {
            panel.IsOpen = true;
            var detail = panel.DetailOpen;
            Frame("right");
            check(Pins.Visible, "open above " + panel.GetType().Name);
            Frame("escape");
            check(!Context.DismissTravel, "no underlying travel dismissal");
            check(!Pins.Visible && panel.IsOpen && panel.DetailOpen == detail && !panel.swallowEscape,
                "only card consumes Escape: " + panel.GetType().Name + " detail=" + detail);
            Frame("held-escape");
            check(Pins.OwnsEscape, "Escape held through dismissal");
            Frame();
            Frame("escape");
            check(!Pins.OwnsEscape && !panel.DetailOpen && panel.IsOpen == detail && panel.swallowEscape,
                "fresh Escape reaches panel: " + panel.GetType().Name);
            Frame();
        }
    }

    bool armed, Blocked;
    int Clicks;
    void DrawToolbar(IMapWindowHost host) {
        Blocked = ImGui.Disabled.Contains(true);
        if (!Blocked && ImGui.Action == "press") armed = true;
        if (ImGui.Action == "release") {
            if (!Blocked && armed) Clicks++;
            armed = false;
        }
    }
    void DrawMapElements(IMapWindowHost host, bool measureGesture) => Pins.PrepareMarkers(host, measureGesture);
    public bool MapFocused { get; set; }
    public MapDrawingConfig Config { get; } = new();
    public HostReplay Renderer => this;
    public uint ViewedMapId => 1;
    public bool ViewportReady => true;
    public Vector2 WorldToScreen(Vector2 world, Vector2 pos) => world;
    public MapDrawContext? Palette => null;
    int MapDrawOffset => 0;
    int ZoneBanner => 0;
    int Title => 0;
    int Location => 0;
    int SubZone => 0;
    MapDrawContext MoveHandle => Context;
    void DrawFrameEffects() { }
    bool CoordinatesBlocked;
    void DrawCoordinateBar(IMapWindowHost host) => CoordinatesBlocked = ImGui.Disabled.Contains(true);
    static class BottomCardsDrawing { public static void Prepare(int a, int b, int c) { } }
    static class MapWindowDrawing { public static void DrawTitleOnMap(int title) { } }
    static class LocationMenuDrawing { public static void FinishLayout() { } }
    static class SubZoneBannerDrawing { public static void Draw(int banner) { } }
    static class FilterBarDrawing { public static void Draw() { } }
}

class Panel {
    public bool IsOpen, DetailOpen, swallowEscape;
    protected bool suspended, keyboard, searchOpen, shortcutFocus;
    protected bool IsPinned => false;
    protected bool PointerOver => false;
    protected int escapeFrame = -1;
    protected uint viewedMap;
    protected Panel Layout => this;
    public bool DetailOverlay => false;
    protected void CloseDetail() => DetailOpen = false;
    protected void CloseLog() => Close();
    protected void Close() => IsOpen = false;
    protected void HideSearch() => searchOpen = false;
    protected void ShowSearch() => searchOpen = true;
    public void Draw(IMapWindowHost host) { }
}

partial class PinOverlay {
    readonly PinInput input = new();
    readonly Dictionary<Guid, Vector2> Positions = [];
    readonly Dictionary<Guid, string> buttonIds = [];
    readonly UserPin[] saved = [new()];
    IReadOnlyList<UserPin> markers = [];
    UserPin? markerHit;
    int Drawn, buttonRevision, cardFrame = -1;
    uint viewedMap;
    Vector2 anchor, cardMin = default, cardMax = default;
    const int PinHitRadius = 15;
    UserPin? Draft => null;
    PinOverlay store => this;
    int Revision => 1;
    IReadOnlyList<UserPin> ForMap(uint map) => saved;
    PinScope CurrentScope(IMapWindowHost host) => new((1, 1), 1, default);
    public int Spotlights;
    void Spotlight(UserPin pin) => Spotlights++;
    public bool CapturesInput => false;
    public void ReserveCompactRoom(IMapWindowHost host) { }
    public bool Visible => input.Card != null;
    public int Activations;
    public void Draw(IMapWindowHost host, MapDrawContext context) {
        if (!Visible) return;
        cardFrame = ImGui.Frame;
        if (!ImGui.Disabled.Contains(true) && ImGui.Action == "inside-up") Activations++;
    }
}

partial class MapDrawContext {
    public bool DismissTravel => DismissPopover(default, 0);
    public static readonly MapDrawContext Current = new();
    public readonly QuestLogPanel QuestLog = new() { DetailOpen = true };
    public readonly FatePanel Fates = new();
    public readonly SharedFatePanel SharedFates = new();
    public readonly PinOverlay PinLayer = new();
    public bool WindowMoveInputBlocked;
    public bool IsOpen => false;
    public bool IsPvP => false;
    public bool ReportCapture => false;
    public bool CapturesInput => false;
    public bool InputActive => false;
    public int GlobalScale => 1;
    public int Geometry => 0;
    public MapDrawContext Assistance => this;
    public MapDrawContext Visibility => this;
    public MapDrawContext Measure => this;
    public MapDrawContext ContextMenu => this;
    public MapDrawContext EdgePointers => this;
    public MapDrawContext? Trace => null;
    public int[] Counts = [0];
    public MarkerVisibilityState State(MarkerGroup group, bool enabled) => MarkerVisibilityState.Visible;
    public void Chrome(string label) { }
    public void ReserveDistance(IMapWindowHost host) { }
    public bool DrawCompactTravel(IMapWindowHost host) => false;
    public bool TravelBlocked;
    void DrawTravel(IMapWindowHost host, bool earlyTravel) => TravelBlocked = ImGui.Disabled.Contains(true);
    public void Draw(IMapWindowHost host) { }
    public void Draw(IMapWindowHost host, int value) { }
    public void Draw(MapDrawingConfig config) { }
}

static class Classes { public static class MapShape { public static bool ContainsSymbol(Vector2 p, Vector2 size) => true; } }
enum MarkerGroup { Pins }
enum MarkerVisibilityState { Visible, Hidden }
enum ImGuiStyleVar { DisabledAlpha }
enum ImGuiMouseButton { Left, Right }
enum ImGuiFocusedFlags { RootAndChildWindows }
enum ImGuiPopupFlags { AnyPopupId, AnyPopupLevel }
enum ImGuiKey { Escape, F }
static class ImGui {
    public static Stack<bool> Disabled = new();
    public static string Action = "";
    public static bool Focused;
    public static int Frame, FocusCalls;
    public static void SetWindowFocus() { FocusCalls++; Focused = true; }
    public static bool IsWindowFocused(ImGuiFocusedFlags flags) => Focused;
    public static int GetFrameCount() => Frame;
    public static bool IsKeyDown(ImGuiKey key) => key == ImGuiKey.Escape && Action is "escape" or "held-escape";
    public static bool IsKeyPressed(ImGuiKey key, bool repeat = true) => key == ImGuiKey.Escape && Action == "escape";
    public static bool IsPopupOpen(string id, ImGuiPopupFlags flags) => false;
    public static bool IsMouseClicked(ImGuiMouseButton b) => b == ImGuiMouseButton.Right ? Action is "right" or "miss" : Action is "press" or "inside" or "pin-down";
    public static bool IsMouseDown(ImGuiMouseButton b) => IsMouseClicked(b) || Action == (b == ImGuiMouseButton.Left ? "hold" : "right-hold");
    public static bool IsMouseReleased(ImGuiMouseButton b) => b == ImGuiMouseButton.Left ? Action is "release" or "inside-up" or "pin-up" : Action == "right-release";
    public static double GetTime() => 1;
    public static bool IsMouseDragging(ImGuiMouseButton b) => false;
    public static bool IsMouseHoveringRect(Vector2 min, Vector2 max, bool clip) => Action is "inside" or "inside-up";
    public static bool IsItemHovered() => Action is "hover" or "right" or "pin-down" or "pin-up";
    public static bool IsItemActive() => Action == "pin-down";
    public static bool InvisibleButton(string id, Vector2 size) {
        if (Action == "pin-down") Focused = true;
        return Action == "pin-up";
    }
    public static (float MouseDragThreshold, bool KeyCtrl) GetIO() => (6, false);
    public static Vector2 GetMousePos() => default;
    public static Vector2 GetCursorPos() => default;
    public static Vector2 GetWindowPos() => default;
    public static void SetCursorPos(Vector2 p) { }
    public static void SetCursorScreenPos(Vector2 p) { }
    public static void Dummy(Vector2 size) { }
    public static void PushStyleVar(ImGuiStyleVar style, int value) { }
    public static void PopStyleVar() { }
    public static void BeginDisabled(bool blocked) => Disabled.Push(blocked);
    public static void EndDisabled() => Disabled.Pop();
}
