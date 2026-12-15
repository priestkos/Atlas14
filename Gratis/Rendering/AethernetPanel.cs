using System;
using System.Collections.Generic;
using System.Numerics;
#if GRATIS_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Gratis.Rendering;

public sealed partial class AethernetPanel {
    public const string WindowTitle = "Aethernet";
    public const string EmptyText = "No aethernet destinations here.";
    public const string SentText = "Travelling...";
    public const string NextStopText = "Next stop";
    public const string StalledText = "The game did not respond. Choose again to retry.";
    public const float Width = 340, Height = 560, MinWidth = 280, MinHeight = 260;
    public const string FilterHint = "Filter destinations...";
    public const uint FilterCapacity = 64;
    public const double HoverDwell = .12, MessageSeconds = 4, SendTimeout = 6;
    private const float Pad = 12, CloseSize = 30, RowHeight = 34, HeadingHeight = 28, CardHeight = 48, FieldHeight = 36;
    public const ImGuiWindowFlags GratisFlags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse
        | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoBackground;

    private readonly IAethernetSource source;
    private readonly IAethernetTravel travel;
    private readonly List<(AethernetRow Row, Vector4 Bounds)> rows = [];
    private AethernetView view = AethernetView.Empty;
    private long viewRevision = -1;
    private string viewQuery = "\0";
    private string query = "";
    private uint selectedId;
    private bool hasSelection, scrollToSelected, swallowEscape, dismissed, filterActive, lit, visiting;
    private int opens, actedFrame = -1;
    private double sentAt = double.NaN, messageAt = double.NegativeInfinity, pendingSince;
    private uint litId;
    private AethernetEntry? pending;
    private const int GuideScrollFrames = 30;
    private uint guideScrolledFor, guideTipFor;
    private int guideScrollTries;
    private AethernetStatus guideTipStatus;
    private string guideTip = "";
    private Vector4 guideChip;
    private string message = "";

    public AethernetPanel(IAethernetSource source, IAethernetTravel travel) {
        this.source = source;
        this.travel = travel;
    }

    public Action<AethernetEntry?>? Highlight { get; set; }
    public Action? Dismissed { get; set; }
    public Func<uint?>? GuideTarget { get; set; }
    public uint GuideId { get; private set; }
    public Vector4 GuideRowBounds { get; private set; }
    public Vector4 GuideChipBounds { get; private set; }

    public AethernetView View => view;
    public string Query => query;
    public string Message => message;
    public bool IsDismissed => dismissed;
    public bool Busy => !double.IsNaN(sentAt);
    public bool KeyboardCaptured => swallowEscape;
    public int Chosen { get; private set; }
    public Vector4 WindowBounds { get; private set; }
    public Vector4 CloseBounds { get; private set; }
    public Vector4 CardBounds { get; private set; }
    public Vector4 FilterBounds { get; private set; }
    public Vector4 ListBounds { get; private set; }
    public IReadOnlyList<(AethernetRow Row, Vector4 Bounds)> Rows => rows;
    public int HeadingsDrawn { get; private set; }
    public int SelectedIndex => hasSelection ? AethernetModel.Find(view, selectedId) : -1;
    public bool IsLit => lit;
    public uint LitId => litId;

    public static bool IsEligible(MapDrawingConfig config, bool isPvP, IAethernetSource source) =>
        config.UseAethernetWindow && config.IsGratis && !isPvP && source.Open && source.Snapshot is not null;

    public static void PushStyle() {
        var s = GratisTheme.ChromeScale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Pad * s));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, GratisTheme.Radius.Popup * s);
    }

    public static void PopStyle() => ImGui.PopStyleVar(3);

    public static Vector2 Size(float scale) => new Vector2(Width, Height) * scale;

    public static Vector2 DefaultPosition(Vector2 display, Vector2 mapPosition, Vector2 mapSize, float scale,
        bool withMap = false) {
        var size = withMap ? SizeWithMap(scale) : Size(scale);
        var gap = GratisTheme.Gap * scale * 2;
        var y = MathF.Max(0, MathF.Min(mapPosition.Y, display.Y - size.Y));
        var right = mapPosition.X + mapSize.X + gap;
        if (right + size.X <= display.X)
            return new(MathF.Round(right), MathF.Round(y));
        var left = mapPosition.X - gap - size.X;
        if (left >= 0)
            return new(MathF.Round(left), MathF.Round(y));
        return new(MathF.Round((display.X - size.X) / 2), MathF.Round(MathF.Max(0, (display.Y - size.Y) / 2)));
    }

    public bool Update(MapDrawingConfig config, bool isPvP, double now) {
        swallowEscape &= ImGui.IsKeyDown(ImGuiKey.Escape);
        if (swallowEscape)
            ImGui.SetNextFrameWantCaptureKeyboard(true);
        if (!source.Open || source.Snapshot is null) {
            Reset();
            return false;
        }
        visiting = true;
        if (!config.UseAethernetWindow || !config.IsGratis || isPvP || dismissed) {
            LetGo();
            return false;
        }
        return true;
    }

    public void Release() => LetGo();

    public void Dismiss() {
        if (dismissed)
            return;
        dismissed = true;
        LetGo();
        Dismissed?.Invoke();
    }

    private void Reset() {
        LetGo();
        if (!visiting)
            return;
        visiting = false;
        dismissed = false;
        query = "";
        viewQuery = "\0";
        viewRevision = -1;
        view = AethernetView.Empty;
        hasSelection = scrollToSelected = filterActive = false;
        sentAt = double.NaN;
        message = "";
        messageAt = double.NegativeInfinity;
        rows.Clear();
        ResetMap();
        GuideId = guideScrolledFor = 0;
        guideScrollTries = 0;
        GuideRowBounds = GuideChipBounds = guideChip = Vector4.Zero;
        WindowBounds = CloseBounds = CardBounds = FilterBounds = ListBounds = Vector4.Zero;
        opens++;
    }

    private void LetGo() {
        HideMap();
        litId = 0;
        pending = null;
        if (lit)
            Highlight?.Invoke(null);
        lit = false;
    }

    private void Say(string text, double now) {
        message = text;
        messageAt = now;
    }

    private void Choose(AethernetRow row, double now) {
        if (Busy || !row.Enabled || actedFrame == ImGui.GetFrameCount())
            return;
        actedFrame = ImGui.GetFrameCount();
        Chosen++;
        var reason = travel.Choose(row.Entry);
        if (reason.Length == 0) {
            sentAt = now;
            message = "";
        }
        else
            Say(reason, now);
    }

    private void Refresh() {
        var snapshot = source.Snapshot;
        var revision = snapshot?.Revision ?? -1;
        if (revision == viewRevision && query == viewQuery)
            return;
        var queryChanged = query != viewQuery;
        view = AethernetModel.Build(snapshot, query);
        viewRevision = revision;
        viewQuery = query;
        if (queryChanged) {
            var start = AethernetModel.Start(view);
            hasSelection = start >= 0;
            selectedId = hasSelection ? view.Choosable[start].Entry.AetheryteId : 0;
            scrollToSelected = hasSelection;
        }
        else if (hasSelection && AethernetModel.Find(view, selectedId) < 0)
            hasSelection = false;
    }

    private static ImGuiKey Digit(int number, bool keypad) =>
#if GRATIS_PREVIEW
        keypad ? ImGuiKey.Keypad0 + number : ImGuiKey._0 + number;
#else
        keypad ? ImGuiKey.Keypad0 + number : ImGuiKey.Key0 + number;
#endif

    private char TypedChar() {
        for (var key = ImGuiKey.A; key <= ImGuiKey.Z; key++)
            if (ImGui.IsKeyPressed(key, false))
                return (char)('a' + (key - ImGuiKey.A));
        if (ImGui.IsKeyPressed(ImGuiKey.Apostrophe, false))
            return (char)39;
        if (ImGui.IsKeyPressed(ImGuiKey.Minus, false))
            return '-';
        return query.Length > 0 && query[^1] != (char)32 && ImGui.IsKeyPressed(ImGuiKey.Space, false) ? (char)32 : (char)0;
    }

    private void HandleKeys(double now) {
        var io = ImGui.GetIO();
        if (!ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
            return;
        ImGui.SetNextFrameWantCaptureKeyboard(true);
        if (ImGui.IsKeyPressed(ImGuiKey.Escape, false)) {
            swallowEscape = true;
            if (query.Length > 0 && !filterActive)
                query = "";
            else if (query.Length == 0)
                Dismiss();
            if (dismissed)
                return;
        }
        if (!filterActive && !io.KeyCtrl && !io.KeyAlt) {
            if (TypedChar() is var typed && typed != (char)0 && query.Length < FilterCapacity - 1)
                query += typed;
            else if (query.Length > 0 && ImGui.IsKeyPressed(ImGuiKey.Backspace))
                query = query[..^1];
        }
        var step = (ImGui.IsKeyPressed(ImGuiKey.DownArrow) ? 1 : 0) - (ImGui.IsKeyPressed(ImGuiKey.UpArrow) ? 1 : 0);
        if (step != 0 && view.Choosable.Count > 0) {
            var next = AethernetModel.Move(view, SelectedIndex, step);
            if (next >= 0) {
                hasSelection = true;
                selectedId = view.Choosable[next].Entry.AetheryteId;
                scrollToSelected = true;
            }
        }
        if ((ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false))
            && SelectedIndex is >= 0 and var chosen)
            Choose(view.Choosable[chosen], now);
        if (filterActive || io.KeyCtrl || io.KeyAlt)
            return;
        for (var number = 1; number <= AethernetModel.NumberKeys; number++)
            if ((ImGui.IsKeyPressed(Digit(number, false), false) || ImGui.IsKeyPressed(Digit(number, true), false))
                && AethernetModel.ForNumber(view, number) is { } row) {
                Choose(row, now);
                break;
            }
    }

    private void UpdateHighlight(AethernetEntry? candidate, double now) {
        if (candidate?.AetheryteId != pending?.AetheryteId) {
            pending = candidate;
            pendingSince = now;
            if (candidate is null && lit) {
                lit = false;
                litId = 0;
                Highlight?.Invoke(null);
            }
        }
        else if (candidate is not null && litId != candidate.AetheryteId && now - pendingSince >= HoverDwell) {
            lit = true;
            litId = candidate.AetheryteId;
            Highlight?.Invoke(candidate);
        }
    }

    private AethernetEntry? Target(AethernetEntry? hovered) =>
        hovered ?? (hasSelection && SelectedIndex is >= 0 and var i ? view.Choosable[i].Entry : null);

    public void Draw(MapDrawingConfig config, double now) {
        Refresh();
        if (Busy && now - sentAt > SendTimeout) {
            sentAt = double.NaN;
            Say(StalledText, now);
        }
        var origin = ImGui.GetWindowPos();
        WindowBounds = new(origin.X, origin.Y, origin.X + ImGui.GetWindowWidth(), origin.Y + ImGui.GetWindowHeight());
        DrawGratis(now);
    }
}
