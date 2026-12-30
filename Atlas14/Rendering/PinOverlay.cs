using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Controllers;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public sealed class PinOverlay(PinStore store, Action<PlaceEntry> show) {
    private const float PinHitRadius = 15;

    public PinStore Store => store;
    public UserPin? Draft { get; private set; }
    public bool CapturesInput { get; private set; }
    public bool TitleFocused { get; private set; }
    public bool InputActive { get; private set; }
    public int Drawn { get; private set; }
    public bool CardVisible { get; private set; }
    public Vector4 EditorBounds { get; private set; }
    public string Toast { get; private set; } = "";
    public string LastShareCode { get; private set; } = "";
    public Dictionary<Guid, Vector2> Positions { get; } = [];
    public Dictionary<string, Vector2> Buttons { get; } = [];
    private readonly Dictionary<Guid, string> buttonIds = [];
    private int buttonRevision;
    private readonly PinInput input = new();
    private IReadOnlyList<UserPin> markers = [];
    private UserPin? markerHit, retainedDraft, editedFrom;
    private Vector2 anchor, actionPress, cardMin, cardMax;
    private double toastUntil;
    private bool swallowingEscape;
    private int leftFrame = -1, rightFrame = -1;
    private static bool Continuing(int frame, ImGuiMouseButton button) => frame == ImGui.GetFrameCount() - 1
        && !ImGui.IsMouseClicked(button) && (ImGui.IsMouseDown(button) || ImGui.IsMouseReleased(button));
    internal bool OwnsPointer => CardOpen || Continuing(leftFrame, ImGuiMouseButton.Left)
        || Continuing(rightFrame, ImGuiMouseButton.Right);
    internal bool MarkerHovered => markerHit != null;
    internal bool BlockMap { get; private set; }
    internal bool CardOpen => input.Card != null && cardFrame == ImGui.GetFrameCount() - 1;
    internal bool OwnsEscape => CardOpen || swallowingEscape && ImGui.IsKeyDown(ImGuiKey.Escape);
    private bool focusTitle, importing, actionDragged, thisWorld, mine;
    private string title = "", note = "", editorMessage = "";
    private int colour;
    private string headerMap = "", headerTag = "", counterText = "";
    private readonly ActionLabelCache headerLabel = new();
    private (uint Map, Vector2 World, uint ViewedMap, int Revision) headerKey;
    private int counterLength = -1;
    private int editorSerial, editorFrame = -1, cardFrame = -1;
    private uint viewedMap;
    public static readonly Vector4[] Colours = [new(.35f,.79f,.84f,1),new(.37f,.63f,.96f,1),new(.53f,.54f,.94f,1),
        new(.74f,.52f,.91f,1),new(.94f,.56f,.73f,1),new(.94f,.48f,.42f,1),new(.94f,.74f,.35f,1),new(.48f,.79f,.55f,1)];
    private static readonly string[] ColourNames = ["Teal",
        "Blue",
        "Indigo",
        "Violet",
        "Rose",
        "Coral",
        "Amber",
        "Green"];

    public void Edit(uint mapId, Vector2 world, UserPin? existing = null) {
        input.Clear();
        deleteConfirm.Clear();
        editedFrom = existing is null ? null : existing with { };
        Draft = existing is null ? new() { MapId = mapId, X = world.X, Y = world.Y, WorldId = store.Place.WorldId }
            : existing with { };
        title = Draft.Title;
        thisWorld = Draft.WorldScope == Pins.PinWorldScope.ThisWorld;
        mine = Draft.Owner == Pins.PinOwner.Mine;
        note = Draft.Note;
        // A custom tint has no selected swatch, even if its fallback palette index is zero.
        colour = Draft.Tint == 0 ? Draft.Colour : -1;
        importing = false;
        focusTitle = true;
        editorMessage = "";
        CapturesInput = true;
        editorSerial++;
        editorFrame = -1;
    }

    public void CancelEditor() {
        Draft = null;
        editedFrom = null;
        importing = false;
        editorMessage = "";
        CapturesInput = false;
    }

    internal void SuspendInput() {
        InputActive = CapturesInput = CardVisible = TitleFocused = false;
        EditorBounds = default;
        input.Clear();
        BlockMap = swallowingEscape = false;
        leftFrame = rightFrame = -1;
        Buttons.Clear();
        deleteConfirm.Clear();
    }

    public PinChange SaveEditor() {
        if (Draft == null)
            return PinChange.Invalid;
        if (!importing && editedFrom != null && !store.IsCurrent(editedFrom)) {
            editorMessage = "This pin changed or was removed. Reopen it before saving.";
            return PinChange.Invalid;
        }
        var updated = Pins.PinRules.Scoped(Draft with {
            Title = title, Note = note, Colour = colour < 0 ? Draft.Colour : colour, Tint = colour < 0 ? Draft.Tint : 0,
        }, store.Place, thisWorld, mine);
        var result = store.Put(updated);
        if (result == PinChange.Saved) {
            Notify(importing ? "Pin imported" : "Pin saved");
            CancelEditor();
            input.Clear();
        }
        else
            editorMessage = result switch {
                PinChange.Duplicate => "This pin is already saved.",
                PinChange.Limit => $"You have {PinStore.MaximumPins:N0} pins, the most Atlas14 keeps.",
                PinChange.WriteFailed => $"The pin could not be saved to disk ({store.LastError}).",
                _ => "This pin has invalid map data."
            };
        return result;
    }

    public bool Import(string? code) {
        if (!PinShareCode.TryDecode(code?.Trim(), out var pin) || pin == null) {
            Notify("Invalid pin share code");
            return false;
        }
        if (store.Contains(pin)) {
            Notify("This pin is already saved");
            return false;
        }
        Edit(pin.MapId, pin.World, pin);
        importing = true;
        return true;
    }

    public string Copy(UserPin pin) {
        LastShareCode = PinShareCode.Encode(pin);
        ImGui.SetClipboardText(LastShareCode);
        Notify("Pin share code copied");
        return LastShareCode;
    }

    private void Notify(string message) {
        Toast = message;
        toastUntil = ImGui.GetTime() + 3;
    }

    public void Spotlight(UserPin pin) {
        input.Clear();
        show(PinStore.Entry(pin));
    }

    private PinScope CurrentScope(IMapWindowHost host) => new(host.Renderer.ViewIdentity, store.Revision, store.Place);

    // Hit-test before dynamic markers can dispatch clicks. Paint after them so pins stay on top.
    internal void PrepareMarkers(IMapWindowHost host, bool measureGesture) {
        Positions.Clear();
        Drawn = 0;
        markers = [];
        markerHit = null;
        var context = MapDrawContext.Current;
        var escape = ImGui.IsKeyDown(ImGuiKey.Escape);
        swallowingEscape = escape && (swallowingEscape || CardOpen);
        BlockMap = OwnsPointer;
        if (BlockMap) {
            if (ImGui.IsMouseDown(ImGuiMouseButton.Left)) leftFrame = ImGui.GetFrameCount();
            if (ImGui.IsMouseDown(ImGuiMouseButton.Right)) rightFrame = ImGui.GetFrameCount();
        }
        if (!host.Config.Pins || !host.Renderer.ViewportReady) {
            input.Clear();
            return;
        }
        viewedMap = host.Renderer.ViewedMapId;
        var pins = store.ForMap(viewedMap);
        context.Visibility.Counts[(int)MarkerGroup.Pins] += pins.Count;
        if (context.Visibility.State(MarkerGroup.Pins, true) == MarkerVisibilityState.Hidden) {
            input.Clear();
            return;
        }
        if (buttonRevision != store.Revision) {
            buttonRevision = store.Revision;
            buttonIds.Clear();
        }
        markers = pins;
        var s = context.GlobalScale;
        var cursor = ImGui.GetCursorPos();
        var dragging = ImGui.IsMouseDragging(ImGuiMouseButton.Left);
        var leftDown = ImGui.IsMouseDown(ImGuiMouseButton.Left);
        var leftReleased = ImGui.IsMouseReleased(ImGuiMouseButton.Left);
        var pinActive = false;
        var pinClicked = false;
        var enabled = !context.IsPvP && !context.ReportCapture && !measureGesture && Draft == null
            && host.Palette?.IsOpen != true && !context.ContextMenu.CapturesInput
            && !ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel);
        for (var i = pins.Count - 1; i >= 0; i--) {
            var pin = pins[i];
            var center = host.Renderer.WorldToScreen(pin.World, ImGui.GetWindowPos()) - new Vector2(0, 10 * s);
            if (!Classes.MapShape.ContainsSymbol(center, new Vector2(17 * s, 22 * s)))
                continue;
            Positions[pin.Id] = center;
            Drawn++;
            if (!enabled || context.WindowMoveInputBlocked || BlockMap)
                continue;
            ImGui.SetCursorScreenPos(center - new Vector2(PinHitRadius * s));
            if (!buttonIds.TryGetValue(pin.Id, out var buttonId))
                buttonIds[pin.Id] = buttonId = $"##pin-{pin.Id:N}";
            var clicked = ImGui.InvisibleButton(buttonId, new Vector2(2 * PinHitRadius * s));
            pinActive |= ImGui.IsItemActive();
            if (!dragging && markerHit == null && ImGui.IsItemHovered()) {
                markerHit = pin;
                pinClicked = clicked;
            }
        }
        ImGui.SetCursorPos(cursor);
        ImGui.Dummy(Vector2.Zero);
        var right = ImGui.IsMouseClicked(ImGuiMouseButton.Right);
        var left = ImGui.IsMouseClicked(ImGuiMouseButton.Left);
        // Reading the player's place is only necessary for an actual gesture.
        var scope = input.Pending || markerHit != null && (left || right) ? CurrentScope(host) : default;
        var frame = ImGui.GetFrameCount();
        var visible = input.Card == null || CardOpen && Positions.ContainsKey(input.Card.Id);
        // The pin button can acquire focus after the host sampled it for this frame.
        var leftActivation = left && pinActive && markerHit != null;
        var focused = (host.MapFocused || leftActivation) && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        if (!focused && right && markerHit != null && !escape && !leftDown && !leftReleased) {
            ImGui.SetWindowFocus();
            focused = ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows);
        }
        var selected = input.Step(frame, scope,
            enabled && !escape && focused
                && (CardOpen || !context.WindowMoveInputBlocked && (!leftDown || pinActive)
                    && (!leftReleased || pinClicked)), visible, markerHit,
            ImGui.IsMouseHoveringRect(cardMin, cardMax, false), right, left, leftDown, leftReleased, dragging,
            ImGui.GetMousePos(), ImGui.GetIO().MouseDragThreshold);
        BlockMap |= input.BlockMap;
        if (input.Card is { } card && markerHit == card)
            anchor = Positions[card.Id];
        if (selected != null)
            Spotlight(selected);
    }

    public void DrawMarkers(IMapWindowHost host) {
        var context = MapDrawContext.Current;
        var s = context.GlobalScale;
        var list = ImGui.GetWindowDrawList();
        var presentation = MarkerVisibility.Presentation(context.Visibility.State(MarkerGroup.Pins, true));
        for (var i = 0; i < markers.Count; i++) {
            var pin = markers[i];
            if (!Positions.TryGetValue(pin.Id, out var center))
                continue;
            var isHovered = markerHit == pin;
            Symbol(list, center, 13 * s * presentation.Y, ColourOf(pin), isHovered, presentation.X);
            if (!context.ReportCapture && PinInput.Label(host.Config.PinLabels, isHovered)) {
                using var font = context.GetChromeFont(11 * s, ChromeFontRole.Chip)?.Push();
                var size = Pill.Measure(pin.Title, PillFaces.PinLabel, s);
                var position = center + new Vector2(19 * s, -size.Y / 2);
                if (Classes.MapShape.ContainsSymbol(position + size / 2, size / 2)) {
                    Pill.Draw(list, position, pin.Title, PillFaces.PinLabel, s,
                        AtlasTheme.Primary with { W = AtlasTheme.Primary.W * presentation.X });
                }
            }
        }
    }

    public static Vector4 ColourOf(UserPin pin) => pin.Tint != 0 ? Pins.PinRules.Unpack(pin.Tint) with { W = 1 }
        : Colours[Math.Clamp(pin.Colour, 0, Colours.Length - 1)];

    /// <summary>"All worlds · All characters", "Only on Phoenix · Only this character" and so on.</summary>
    public string ScopeText(UserPin pin) =>
        (pin.WorldScope == Pins.PinWorldScope.ThisWorld ? "Only on " + store.WorldName(pin.WorldId) : "All worlds")
        + " · " + (pin.Owner == Pins.PinOwner.Mine ? "Only this character" : "All characters");

    private static void Symbol(ImDrawListPtr list, Vector2 center, float radius, Vector4 colour, bool hovered,
        float alpha) {
        var s = MapDrawContext.Current.GlobalScale;
        for (var i = 0; i < 14; i++) {
            var angle = MathF.PI * (.75f - 1.5f * i / 13);
            list.PathLineTo(center + new Vector2(MathF.Sin(angle) * .82f, -MathF.Cos(angle) * .82f - .12f) * radius);
        }
        list.PathLineTo(center + new Vector2(0, 1.05f * radius));
        list.PathFillConvex(ImGui.GetColorU32(Vector4.Lerp(AtlasTheme.Outline with { W = 1 }, colour,
            hovered ? .85f : .6f) with { W = alpha }));
        for (var i = 0; i < 14; i++) {
            var angle = MathF.PI * (.75f - 1.5f * i / 13);
            list.PathLineTo(center + new Vector2(MathF.Sin(angle) * .82f, -MathF.Cos(angle) * .82f - .12f) * radius);
        }
        list.PathLineTo(center + new Vector2(0, 1.05f * radius));
        list.PathStroke(ImGui.GetColorU32(colour with { W = .95f * alpha }), ImDrawFlags.Closed, 1.4f * s);
        AtlasIcons.Draw(list, center - new Vector2(0, 2 * s), AtlasIcons.MapPin, new Vector4(1, 1, 1, .94f * alpha),
            16 * s);
    }

    public void Draw(IMapWindowHost host, MapAssistance assistance) {
        Buttons.Clear();
        InputActive = CardVisible = false;
        EditorBounds = Vector4.Zero;
        if (MapDrawContext.Current.ReportCapture)
            return;
        if (!host.Config.Pins) {
            CancelEditor();
            input.Clear();
            return;
        }
        var editorWasOpen = Draft != null;
        var keyboard = host.MapFocused && host.Palette?.IsOpen != true && !MapDrawContext.Current.ContextMenu.IsOpen
            && !MapDrawContext.Current.QuestLog.CapturesKeyboard && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)
            && !ImGui.IsPopupOpen("", ImGuiPopupFlags.AnyPopupId | ImGuiPopupFlags.AnyPopupLevel);
        if (Draft == null && keyboard && !ImGui.GetIO().WantTextInput && ImGui.GetIO().KeyCtrl
            && ImGui.IsKeyPressed(ImGuiKey.V, false)) {
            var clipboard = ImGui.GetClipboardText()?.Trim() ?? "";
            if (clipboard.StartsWith(PinShareCode.Prefix, StringComparison.Ordinal))
                Import(clipboard);
        }
        if (Draft != null) {
            retainedDraft = Draft;
            DrawEditor(assistance, true, keyboard);
        }
        else {
            if (retainedDraft != null && UiMotion.Visibility(ImGui.GetID("##pin-editor"), false) > .001f)
                DrawEditor(assistance, false, false);
            else
                retainedDraft = null;
            DrawCard(host, assistance);
        }
        CapturesInput = editorWasOpen || Draft != null;
        var notice = !CardVisible && !CapturesInput;
        var toastAlpha = UiMotion.Visibility(ImGui.GetID("##pin-notice"),
            notice && Toast.Length > 0 && ImGui.GetTime() < toastUntil);
        if (notice && toastAlpha > .001f) {
            var s = AtlasTheme.ChromeScale;
            using var font = MapDrawContext.Current.GetChromeFont(AtlasTheme.SmallTextSize * s, ChromeFontRole.Body)?.Push();
            var (min, max) = ChromeLayout.SafeBounds();
            var padding = AtlasTheme.Gap * s;
            var width = MathF.Min(max.X - min.X, TextDrawing.Measure(Toast).X + 2 * padding);
            if (width <= 2 * padding)
                return;
            var textSize = TextDrawing.Measure(Toast, width - 2 * padding);
            var size = new Vector2(width, MathF.Max(AtlasTheme.ControlHeight * s, textSize.Y + 2 * padding));
            var x = (min.X + max.X - width) / 2;
            var (top, bottom) = VerticalRoom(x, width, min.Y, max.Y, padding);
            var pos = new Vector2(x, Math.Clamp(ImGui.GetWindowPos().Y + ImGui.GetWindowHeight() - 130 * s,
                top, MathF.Max(top, bottom - size.Y)));
            using var motion = new UiMotion.VisualScope(ImGui.GetWindowDrawList(), pos, toastAlpha,
                UiMotion.Full ? new Vector2(0, (1 - toastAlpha) * 6 * s) : Vector2.Zero);
            MapWindowDrawing.DrawSurface(ImGui.GetWindowDrawList(), pos, pos + size, AtlasTheme.Radius.Card * s, surfaceOpacity: 1);
            TextDrawing.Draw(ImGui.GetWindowDrawList(), pos + (size - textSize) / 2,
                ImGui.GetColorU32(AtlasTheme.Primary), Toast, width - 2 * padding);
        }
    }

    private static (float Top, float Bottom) VerticalRoom(float x, float width, float top, float bottom, float gap) {
        var toolbar = MapToolbarDrawing.LastBounds;
        var context = MapDrawContext.Current;
        if (context.Chrome.ControlsAlpha(context.Config) >= .05f && toolbar.W > toolbar.Y
            && toolbar.X < x + width && toolbar.Z > x) {
            if (toolbar.Y + toolbar.W < top + bottom)
                top = MathF.Max(top, MathF.Ceiling(toolbar.W + gap));
            else
                bottom = MathF.Min(bottom, MathF.Floor(toolbar.Y - gap));
        }
        return (top, bottom);
    }

    private static (Vector2 Min, Vector2 Max, float Gap) PinRoom(out bool tight) {
        var (min, max) = ChromeLayout.SafeBounds();
        var s = AtlasTheme.ChromeScale;
        tight = max.Y - min.Y < 120 * s;
        if (!tight)
            return (min, max, AtlasTheme.Gap * s);
        (min, max) = ChromeLayout.CompactBounds();
        return (min, max, AtlasTheme.Grid * s);
    }

    internal void ReserveCompactRoom(IMapWindowHost host) {
        if (!host.Config.Pins || MapDrawContext.Current.IsPvP
            || MapDrawContext.Current.ReportCapture || Draft == null && input.Card == null)
            return;
        var (min, max, gap) = PinRoom(out var tight);
        if (!tight)
            return;
        var (top, bottom) = VerticalRoom(min.X, max.X - min.X, min.Y, max.Y, gap);
        ChromeLayout.ReserveOverlay("pin-panel", new(min.X, top), new(max.X, bottom));
    }

    private void DrawCard(IMapWindowHost host, MapAssistance assistance) {
        var pin = input.Pending
            ? input.CardForDraw(CurrentScope(host), host.Palette?.IsOpen != true && host.Renderer.ViewportReady)
            : null;
        if (pin == null) {
            deleteConfirm.Clear();
            return;
        }
        var reset = cardFrame != ImGui.GetFrameCount() - 1;
        if (reset)
            deleteConfirm.Clear();
        var s = AtlasTheme.ChromeScale;
        var (min, max, gap) = PinRoom(out _);
        var available = max - min;
        var preferred = ImGui.GetWindowWidth() * .85f;
        var width = MathF.Min(available.X, Math.Clamp(preferred, 210 * s, 348 * s));
        var x = Math.Clamp(anchor.X + 24 * s, min.X, MathF.Max(min.X, max.X - width));
        var (top, bottom) = VerticalRoom(x, width, min.Y, max.Y, gap);
        if (bottom - top < 32 * s || width < 48 * s) {
            input.Clear();
            return;
        }
        var context = MapDrawContext.Current;
        var fontSize = AtlasTheme.TextSize * s;
        var bodyFont = context.GetChromeFont(fontSize, ChromeFontRole.Body);
        var titleFont = context.GetChromeFont(fontSize, ChromeFontRole.Title);
        var spacing = new Vector2(AtlasTheme.Gap, AtlasTheme.Grid) * s;
        const float padding = 12;
        var scope = ScopeText(pin);
        (float Height, float TextWidth, float TitleHeight, float NoteHeight, bool InlineDelete, bool InlineFlag,
            bool Compact) Measure(float scrollbar) {
            using var body = bodyFont?.Push();
            float ButtonWidth(string label) => TextDrawing.Measure(label).X + ActionFaces.Quiet.WidthPadding * s;
            var room = MathF.Floor(width) - 2 * padding * s - scrollbar;
            var editRow = ButtonWidth("Edit") + spacing.X + ButtonWidth("Spotlight");
            var confirm = ButtonWidth("Confirm delete");
            var copy = ButtonWidth("Copy share code");
            var flag = ButtonWidth(PinFlag.Label);
            var compact = room < MathF.Max(MathF.Max(editRow, confirm), MathF.Max(copy, flag))
                || bottom - top < 100 * s;
            var inlineDelete = !compact && editRow + spacing.X + confirm <= room;
            var inlineFlag = !compact && copy + spacing.X + flag <= room;
            var rows = compact ? 5 : 2 + (inlineDelete ? 0 : 1) + (inlineFlag ? 0 : 1);
            var inset = (compact ? AtlasTheme.Grid : padding) * s;
            var textWidth = MathF.Max(1, MathF.Floor(width) - 2 * inset - scrollbar);
            var noteHeight = pin.Note.Length > 0 ? TextDrawing.Measure(pin.Note, textWidth).Y : 0;
            noteHeight += TextDrawing.Measure(scope, textWidth).Y + (pin.Note.Length > 0 ? spacing.Y : 0);
            float titleHeight;
            using (titleFont?.Push())
                titleHeight = TextDrawing.Measure(pin.Title, textWidth).Y;
            var gaps = rows + 2;
            var height = 2 * inset + titleHeight + noteHeight + rows * ButtonHeight(compact) * s + gaps * spacing.Y;
            return (MathF.Ceiling(height), textWidth, titleHeight, noteHeight, inlineDelete, inlineFlag, compact);
        }
        var layout = Measure(0);
        var size = new Vector2(width, MathF.Min(bottom - top, layout.Height));
        var pos = new Vector2(x, Math.Clamp(anchor.Y + 12 * s, top, MathF.Max(top, bottom - size.Y)));
        var hitHalf = new Vector2(PinHitRadius * MapDrawContext.Current.GlobalScale);
        var pinMin = anchor - hitHalf;
        var pinMax = anchor + hitHalf;
        if (ChromeLayout.Overlap(new(pos.X, pos.Y, pos.X + width, pos.Y + size.Y),
                new(pinMin.X, pinMin.Y, pinMax.X, pinMax.Y))) {
            var above = MathF.Min(bottom, MathF.Floor(pinMin.Y));
            var below = MathF.Max(top, MathF.Ceiling(pinMax.Y));
            var aboveRoom = above - top;
            var belowRoom = bottom - below;
            var room = MathF.Max(aboveRoom, belowRoom);
            if (room >= MathF.Min(size.Y, (layout.Compact ? 60 : 100) * s)) {
                size.Y = MathF.Min(size.Y, room);
                pos.Y = belowRoom >= aboveRoom ? below : above - size.Y;
            }
        }
        if (layout.Height > MathF.Floor(size.Y))
            layout = Measure(ImGui.GetStyle().ScrollbarSize);
        cardMin = pos;
        cardMax = pos + size;
        CardVisible = true;
        ChromeLayout.ReserveOverlay("pin-card", pos, pos + size);
        assistance.Panel("##pin-card", pos, size, () => {
            cardFrame = ImGui.GetFrameCount();
            ImGui.PushID(HashCode.Combine(pin.Id, store.Revision));
            void DrawText(string text, float height, uint ink) {
                TextDrawing.Draw(ImGui.GetWindowDrawList(), ImGui.GetCursorScreenPos(), ink, text, layout.TextWidth);
                ImGui.Dummy(new Vector2(layout.TextWidth, height));
            }
            using (titleFont?.Push())
                DrawText(pin.Title, layout.TitleHeight, ImGui.GetColorU32(ImGuiCol.Text));
            if (pin.Note.Length > 0) {
                var noteOnly = TextDrawing.Measure(pin.Note, layout.TextWidth).Y;
                DrawText(pin.Note, noteOnly, ImGui.GetColorU32(ActionFaces.QuestAbandon.Ink));
            }
            DrawText(scope, TextDrawing.Measure(scope, layout.TextWidth).Y, ImGui.GetColorU32(AtlasTheme.Secondary));
            ImGui.Spacing();
            var compact = layout.Compact;
            if (Button("Edit", compact))
                Edit(pin.MapId, pin.World, pin);
            if (!compact)
                ImGui.SameLine();
            if (Button("Spotlight", compact))
                Spotlight(pin);
            if (layout.InlineDelete)
                ImGui.SameLine();
            var deleteKey = "pin-delete:" + pin.Id;
            if (Button(deleteConfirm.IsArmed(deleteKey) ? "Confirm delete" : "Delete", compact)
                && deleteConfirm.Click(deleteKey)) {
                Notify(store.Delete(pin) ? "Pin deleted" : "Pin changed. Try again.");
                input.Clear();
            }
            if (Button("Copy share code", compact)) {
                Copy(pin);
                input.Clear();
            }
            var block = PinFlag.Shared.Check(pin);
            if (layout.InlineFlag)
                ImGui.SameLine();
            ImGui.PushID(HashCode.Combine(PinFlag.Shared, block, MapDrawContext.Current.ContextMenu.Actions?.CurrentFlag));
            if (Button(PinFlag.Label, compact, block == PinFlagBlock.None)) {
                Notify(PinFlag.Shared.Place(pin) ? PinFlag.Done : "Flag not placed");
                input.Clear();
            }
            if (block != PinFlagBlock.None)
                UnavailableDrawing.Control(PinFlag.Reason(block), s);
            ImGui.PopID();
            ImGui.PopID();
            InputActive = true;
        }, scroll: true,
            padding: layout.Compact ? AtlasTheme.Grid : padding, resetScroll: reset);
    }

    private void DrawEditor(MapAssistance assistance, bool interactive, bool keyboard) {
        var draft = Draft ?? retainedDraft;
        if (draft == null)
            return;
        var s = AtlasTheme.ChromeScale;
        var (safeMin, safeMax, gap) = PinRoom(out _);
        var size = Vector2.Min(new Vector2(360, 384) * s, safeMax - safeMin);
        var pos = (safeMin + safeMax - size) / 2;
        var (top, bottom) = VerticalRoom(pos.X, size.X, safeMin.Y, safeMax.Y, gap);
        if (bottom - top >= 32 * s) {
            size.Y = MathF.Min(size.Y, bottom - top);
            pos.Y = Math.Clamp(pos.Y, top, MathF.Max(top, bottom - size.Y));
        }
        var compact = size.X < 160 * s || size.Y < 100 * s;
        var reset = interactive && editorFrame != ImGui.GetFrameCount() - 1;
        EditorBounds = interactive ? new(pos.X, pos.Y, pos.X + size.X, pos.Y + size.Y) : Vector4.Zero;
        ChromeLayout.ReserveOverlay("pin-editor", pos, pos + size);
        assistance.Panel("##pin-editor", pos, size, () => {
            InputActive = interactive;
            var ready = interactive && editorFrame == ImGui.GetFrameCount() - 1;
            if (interactive)
                editorFrame = ImGui.GetFrameCount();
            ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(1, 1, 1, .055f));
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(7, 5) * s);
            if (interactive)
                ImGui.SetNextFrameWantCaptureKeyboard(true);
            using (MapDrawContext.Current.GetChromeFont(AtlasTheme.TextSize * s, ChromeFontRole.Title)?.Push())
                ImGui.TextUnformatted(importing ? "Import pin" : "Pin details");
            DrawEditorHeader(draft, s);
            ImGui.Spacing();
            ImGui.TextUnformatted("Title");
            ImGui.SetNextItemWidth(-1);
            if (interactive && focusTitle) {
                ImGui.SetKeyboardFocusHere();
                focusTitle = false;
            }
            var changed = ImGui.InputText("##pin-title-" + editorSerial, ref title, 80,
                ImGuiInputTextFlags.AutoSelectAll);
            TitleFocused = interactive && ImGui.IsItemActive();
            if (TitleFocused && (changed || !importing && ImGui.IsItemActivated()))
                UiMotion.ScrollToItem();
            var titleInput = TitleFocused || ImGui.IsItemDeactivated();
            ImGui.PushID(editorSerial);
            ImGui.TextUnformatted("Note");
            ImGui.SetNextItemWidth(-1);
            var noteId = "##pin-note-" + editorSerial;
            var noteBar = UiMotion.ScrollbarBegin(noteId);
            var typed = ImGui.InputTextMultiline(noteId, ref note, 280, new Vector2(-1, 78 * s));
            var noteActive = interactive && (ImGui.IsItemActive() || ImGui.IsItemDeactivated());
            UiMotion.ScrollbarEndItem(noteBar, typed);
            ImGui.PopStyleVar();
            ImGui.PopStyleColor();
            var pointer = draft.Pointer;
            ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(1, 1, 1, .12f));
            ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, new Vector4(1, 1, 1, .20f));
            ImGui.PushStyleColor(ImGuiCol.FrameBgActive, new Vector4(1, 1, 1, .28f));
            ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(1, 1, 1, .45f));
            ImGui.PushStyleColor(ImGuiCol.CheckMark, AtlasTheme.WarmAccent);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, MathF.Max(1, s));
            var shortLabel = ImGui.CalcTextSize("Edge pointer").X + ImGui.GetFrameHeight()
                + ImGui.GetStyle().ItemInnerSpacing.X > ImGui.GetContentRegionAvail().X;
            if (ImGui.Checkbox(shortLabel ? "Pointer" : "Edge pointer", ref pointer))
                draft.Pointer = pointer;
            if (shortLabel)
                ChromeControls.Tooltip("Edge pointer");
            ImGui.PopStyleVar();
            ImGui.PopStyleColor(5);
            DrawEditorCounter(s, ImGui.GetItemRectMin(), ImGui.GetItemRectSize());
            DrawScopeChoices(draft);
            var swatch = (compact ? 24 : AtlasTheme.ControlHeight) * s;
            var columns = Math.Max(1, (int)((ImGui.GetContentRegionAvail().X + 4 * s) / (swatch + 4 * s)));
            for (var i = 0; i < 8; i++) {
                if (i % columns != 0)
                    ImGui.SameLine(0, 4 * s);
                var min = ImGui.GetCursorScreenPos();
                if (ChromeControls.Button("##pin-colour-" + i, new Vector2(swatch)))
                    colour = i;
                ChromeControls.Feedback(ImGui.GetWindowDrawList(), min, min + new Vector2(swatch));
                var center = min + new Vector2(swatch / 2);
                ImGui.GetWindowDrawList().AddCircleFilled(center, (compact ? 7 : 8) * s, ImGui.GetColorU32(Colours[i]), 20);
                if (colour == i)
                    ImGui.GetWindowDrawList().AddCircle(center, (compact ? 10 : 12) * s,
                        ImGui.GetColorU32(AtlasTheme.Primary), 24, s);
                if (ImGui.IsItemHovered())
                    UiMotion.TooltipText(ColourNames[i]);
            }
            ImGui.Spacing();
            var primary = importing ? "Import pin" : "Save pin";
            var save = Button(primary, compact);
            if (!compact && ImGui.GetItemRectSize().X + ImGui.CalcTextSize("Cancel").X + 24 * s < ImGui.GetContentRegionAvail().X)
                ImGui.SameLine();
            var cancel = Button("Cancel", compact);
            ImGui.PopID();
            if (editorMessage.Length > 0)
                ImGui.TextWrapped(editorMessage);
            if (interactive && (cancel || keyboard && ImGui.IsKeyPressed(ImGuiKey.Escape, false)))
                CancelEditor();
            else if (ready && !ImGui.IsKeyDown(ImGuiKey.Escape) && (save || keyboard
                && (titleInput || noteActive || !ImGui.GetIO().WantTextInput) && ImGui.IsKeyPressed(ImGuiKey.Enter, false)
                && (!noteActive || ImGui.GetIO().KeyCtrl)))
                SaveEditor();
        }, scroll: true, interactive: interactive, padding: compact ? AtlasTheme.Grid : 12, resetScroll: reset);
    }

    private void DrawScopeChoices(UserPin draft) {
        var s = AtlasTheme.ChromeScale;
        var here = store.Place;
        ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(1, 1, 1, .12f));
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, new Vector4(1, 1, 1, .20f));
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, new Vector4(1, 1, 1, .28f));
        ImGui.PushStyleColor(ImGuiCol.Border, new Vector4(1, 1, 1, .45f));
        ImGui.PushStyleColor(ImGuiCol.CheckMark, AtlasTheme.WarmAccent);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, MathF.Max(1, s));
        var world = draft.WorldId != 0 ? draft.WorldId : here.WorldId;
        if (world == 0)
            thisWorld = false;
        ImGui.BeginDisabled(world == 0);
        ImGui.Checkbox($"Only on {store.WorldName(world)}##pin-world", ref thisWorld);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            UiMotion.TooltipText(world == 0 ? "Log in to make a pin for one world." : "Off: the pin shows on every world.");
        var known = here.CharacterHash != null || draft.Owner == Pins.PinOwner.Mine;
        if (!known)
            mine = false;
        ImGui.BeginDisabled(!known);
        ImGui.Checkbox("Only for this character##pin-mine", ref mine);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            UiMotion.TooltipText(known ? "Off: every character on this PC sees the pin." : "Log in to make a pin for one character.");
        ImGui.PopStyleVar();
        ImGui.PopStyleColor(5);
    }

    private static string PinMapName(IPaletteSource? places, uint mapId) {
        if (places != null)
            foreach (var place in places.Entries)
                if (place.Kind == PlaceKind.Zone && place.MapId == mapId)
                    return place.Layer.Length == 0 ? place.Name : $"{place.Name} · {place.Layer}";
        return $"Map {mapId}";
    }

    private void DrawEditorHeader(UserPin draft, float s) {
        var context = MapDrawContext.Current;
        var otherMap = draft.MapId != viewedMap;
        var places = otherMap ? context.LocationMenu?.Places : null;
        var key = (draft.MapId, draft.World, viewedMap, places?.Revision ?? -1);
        if (headerKey != key) {
            headerKey = key;
            if (otherMap) {
                headerMap = PinMapName(places, draft.MapId);
                headerTag = "Other map";
            }
            else {
                var actions = context.ContextMenu.Actions;
                headerMap = actions?.MapName ?? "";
                headerTag = actions == null ? "" : CoordinateShare.Text(actions.Coordinates(draft.World));
            }
        }
        if (headerTag.Length == 0)
            return;
        var list = ImGui.GetWindowDrawList();
        var at = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        using (MapDrawContext.Current.GetChromeFont(AtlasTheme.SmallTextSize * s, ChromeFontRole.Body)?.Push()) {
            var tag = Pill.Measure(headerTag, PillFaces.Tag, s);
            var stack = tag.X + 56 * s > width;
            var label = headerLabel.Fit(headerMap, stack ? width : width - tag.X - AtlasTheme.Gap * s);
            TextDrawing.Draw(list, at + new Vector2(0, (tag.Y - TextDrawing.Measure(label).Y) / 2),
                ImGui.GetColorU32(AtlasTheme.Secondary), label);
            if (stack) {
                ImGui.Dummy(new Vector2(width, tag.Y));
                at = ImGui.GetCursorScreenPos();
            }
            if (tag.X > width) {
                var text = TextDrawing.Measure(headerTag, width);
                TextDrawing.Draw(list, at, ImGui.GetColorU32(AtlasTheme.Primary), headerTag, width);
                ImGui.Dummy(new Vector2(width, text.Y));
                return;
            }
            Pill.Draw(list, at + new Vector2(stack ? 0 : width - tag.X, 0), headerTag, PillFaces.Tag, s);
            ImGui.Dummy(new Vector2(width, tag.Y));
        }
    }

    private void DrawEditorCounter(float s, Vector2 rowMin, Vector2 rowSize) {
        if (note.Length < 240)
            return;
        if (counterLength != note.Length) {
            counterLength = note.Length;
            counterText = $"{note.Length}/280";
        }
        var left = ImGui.GetCursorScreenPos().X;
        var width = ImGui.GetContentRegionAvail().X;
        using (MapDrawContext.Current.GetChromeFont(AtlasTheme.SmallTextSize * s, ChromeFontRole.Body)?.Push()) {
            var counter = TextDrawing.Measure(counterText);
            var y = rowMin.Y + (rowSize.Y - counter.Y) / 2;
            if (rowSize.X + counter.X + AtlasTheme.Gap * s > width) {
                y = ImGui.GetCursorScreenPos().Y;
                ImGui.Dummy(new Vector2(width, counter.Y));
            }
            TextDrawing.Draw(ImGui.GetWindowDrawList(), new(left + width - counter.X, y),
                ImGui.GetColorU32(note.Length >= 280 ? AtlasTheme.Objective : AtlasTheme.Secondary), counterText);
        }
    }

    private readonly ArmedConfirm deleteConfirm = new();

    private static float ButtonHeight(bool compact) => compact ? 24 : AtlasTheme.ControlHeight;

    private bool Button(string text, bool compact, bool enabled = true) {
        var s = AtlasTheme.ChromeScale;
        var primary = text is "Save pin" or "Import pin";
        var face = text switch {
            "Delete" => ActionFaces.QuestAbandon,
            "Confirm delete" => ActionFaces.QuestAbandonConfirm,
            _ when primary => ActionFaces.PrimaryTravel,
            _ => ActionFaces.Quiet with { Ink = enabled ? ActionFaces.QuestAbandon.Ink : AtlasTheme.Secondary,
                HoverInk = AtlasTheme.Primary },
        };
        var labelWidth = TextDrawing.Measure(text).X;
        var width = compact ? ImGui.GetContentRegionAvail().X
            : labelWidth + (primary ? face.WidthPadding : ActionFaces.Quiet.WidthPadding) * s;
        var size = new Vector2(width, ButtonHeight(compact) * s);
        var label = text;
        if (compact) {
            face = face with { Label = ActionLabel.Center, IconSize = 0 };
            if (labelWidth + AtlasTheme.Gap * s > width)
                label = text switch {
                    "Copy share code" => "Copy code",
                    PinFlag.Label => "Set flag",
                    "Confirm delete" => "Delete?",
                    "Import pin" => "Import",
                    "Save pin" => "Save",
                    _ => text
                };
        }
        var visible = Visible(ImGui.GetCursorScreenPos(), size);
        if (!visible && text == "Confirm delete")
            deleteConfirm.Clear();
        ImGui.PushID(visible ? 1 : 0);
        if (!enabled)
            ImGui.PushStyleVar(ImGuiStyleVar.DisabledAlpha, 1);
        var result = ActionButton.Draw(text, label, new(face, Icon: primary ? AtlasIcons.Check : '\0',
            Enabled: enabled && visible, Size: size));
        if (ImGui.IsItemActive()) {
            if (ImGui.IsMouseClicked(ImGuiMouseButton.Left)) {
                actionPress = ImGui.GetMousePos();
                actionDragged = false;
            }
            actionDragged |= ImGui.IsMouseDragging(ImGuiMouseButton.Left);
        }
        if (!enabled)
            ImGui.PopStyleVar();
        ImGui.PopID();
        if (label != text && enabled)
            ChromeControls.Tooltip(text);
        Buttons[text] = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) / 2;
        return result && visible && enabled && !ImGui.IsKeyDown(ImGuiKey.Escape)
            && (!ImGui.IsMouseReleased(ImGuiMouseButton.Left) || !actionDragged && Stationary(actionPress));
    }

    private static bool Stationary(Vector2 start) {
        var threshold = ImGui.GetIO().MouseDragThreshold;
        return Vector2.DistanceSquared(ImGui.GetMousePos(), start) < threshold * threshold;
    }

    private static bool Visible(Vector2 pos, Vector2 size) {
        var list = ImGui.GetWindowDrawList();
        var clip = list.GetClipRectMin();
        var end = list.GetClipRectMax();
        return pos.X >= clip.X - 1 && pos.X + size.X <= end.X + 1
            && pos.Y >= clip.Y - 1 && pos.Y + size.Y <= end.Y + 1;
    }
}