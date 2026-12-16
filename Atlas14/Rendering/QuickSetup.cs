using System;
using System.Linq;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Windows;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public enum QuickSetupStep { Welcome, Look, Behaviours, Done }

public readonly record struct QuickSetupBehaviour(string Path, string Id, string Label, string Detail);

public sealed partial class QuickSetup {
    public const int MaxSlots = 16;
    public static readonly QuickSetupBehaviour[] Behaviours = [
        new("TravelActions", "##qs-travel", "Teleport actions",
            "Costly teleports still ask you first."),
        new("QuestLogReplaceJournal", "##qs-journal", "Replace the game's Journal",
            "Opens from the Journal key and /journal."),
        new("AutoHideChrome", "##qs-autohide", "Auto-hide controls",
            "Fade when idle, hover to show."),
        new("GhostMode", "##qs-ghost", "Click-through while moving",
            "Fade the map and let clicks reach the game while you move."),
    ];
    private static SettingsEntry[]? entries;
    private static SettingsEntry Entry(int index) => (entries ??= Array.ConvertAll(Behaviours,
        b => Array.Find(SettingsLayout.Entries, e => e.Path == b.Path)
            ?? throw new InvalidOperationException("Unknown setting " + b.Path)))[index];

    private static SettingsEntry? arrowEntry;
    private static SettingsEntry ArrowEntry => arrowEntry ??= Array.Find(SettingsLayout.Entries,
        e => e.Path == "ArrowPoints") ?? throw new InvalidOperationException("Unknown setting ArrowPoints");

    public bool IsOpen { get; private set; }
    public bool Visible { get; private set; }
    public bool InputActive { get; private set; }
    public QuickSetupStep Step { get; private set; }
    public Vector4 Bounds { get; private set; }
    public bool CapturesKeyboard => Visible && fits || swallowEscape;
    public Action? ShowMap { get; set; }

    private sealed class StepSnapshot(SettingsEntry[] entries, object[] values, bool hasIcon, MarkerIconStyle icon) {
        public bool Dirty;
        public void Restore(SystemConfig config) {
            for (var i = 0; i < entries.Length; i++)
                entries[i].Set(config, values[i]);
            if (hasIcon)
                config.Markers.IconStyle = icon;
            Dirty = false;
        }
    }

    private bool swallowEscape, gesture, keyboardFocus, fits, reveal;
    private const float FadeOut = .12f, FadeIn = .26f, Slide = 18;
    private int focus = -1, pending = -1, slotCount, primary;
    private float scroll;
    private QuickSetupStep movedFrom;
    private int moveDirection;
    private double moveStart = double.NegativeInfinity;
    private float moveHeight, lastHeight;
    private readonly StepSnapshot?[] snapshots = new StepSnapshot?[4];
    private readonly Vector4[] hit = new Vector4[MaxSlots];
    private readonly string[] names = new string[MaxSlots];

    public int Slots => slotCount;
    public Vector4 BoundsOf(string label) {
        for (var i = 0; i < slotCount; i++)
            if (names[i] == label)
                return hit[i];
        return Vector4.Zero;
    }

    public float ScrollOffset => scroll;
    public bool HasChange => snapshots[(int)Step]?.Dirty == true;
    public string FocusedLabel => Focus() >= 0 && Focus() < slotCount ? names[Focus()] : "";
    public float Opacity { get; private set; }

    public void Replay(SystemConfig config) {
        IsOpen = true;
        Step = QuickSetupStep.Welcome;
        Array.Clear(snapshots);
        fits = false;
        Enter(config);
        ShowMap?.Invoke();
    }

    private static StepSnapshot? Capture(SystemConfig config, QuickSetupStep step) {
        SettingsEntry[] entries = step switch {
            QuickSetupStep.Look => QuickSetupLooks.OwnedEntries,
            QuickSetupStep.Behaviours => Enumerable.Range(0, Behaviours.Length).Select(Entry).Append(ArrowEntry).ToArray(),
            _ => [],
        };
        return entries.Length == 0 ? null : new(entries, Array.ConvertAll(entries, e => e.Value(config)),
            step == QuickSetupStep.Look, config.Markers.IconStyle);
    }

    private void Enter(SystemConfig config) {
        focus = -1;
        keyboardFocus = reveal = false;
        scroll = 0;
        if (snapshots[(int)Step]?.Dirty != true)
            snapshots[(int)Step] = Capture(config, Step);
    }

    private void MarkDirty() {
        if (snapshots[(int)Step] is { } snapshot)
            snapshot.Dirty = true;
    }

    private void Close(SystemConfig config) {
        IsOpen = Visible = InputActive = gesture = false;
        Bounds = Vector4.Zero;
        Array.Clear(snapshots);
        config.QuickSetupDone = true;
        MapDrawContext.Current.MarkQuickSetupDone();
        MapDrawContext.Current.SaveConfig();
    }

    public void Skip(SystemConfig config) {
        foreach (var snapshot in snapshots)
            if (snapshot is { Dirty: true })
                snapshot.Restore(config);
        Close(config);
    }

    public void Undo(SystemConfig config) {
        snapshots[(int)Step]?.Restore(config);
        MapDrawContext.Current.SaveConfig();
    }

    public void Next(SystemConfig config) {
        Move(1);
        snapshots[(int)Step] = null;
        var skipsBehaviours = Step == QuickSetupStep.Look && !config.IsAtlas;
        Step = skipsBehaviours ? QuickSetupStep.Done : Step + 1;
        if (skipsBehaviours) {
            snapshots[(int)QuickSetupStep.Behaviours]?.Restore(config);
            snapshots[(int)QuickSetupStep.Behaviours] = null;
        }
        MapDrawContext.Current.SaveConfig();
        Enter(config);
    }

    public void Back(SystemConfig config) {
        Move(-1);
        Step = Step == QuickSetupStep.Done && !config.IsAtlas ? QuickSetupStep.Look : Step - 1;
        Enter(config);
    }

    public void Finish(SystemConfig config) => Close(config);

    private void Move(int direction) {
        if (!UiMotion.Full || !Visible || !fits)
            return;
        movedFrom = Step;
        moveDirection = direction;
        moveHeight = lastHeight;
        moveStart = ImGui.GetTime();
    }

    public bool Moving => ImGui.GetTime() - moveStart < FadeOut + FadeIn;

    public void ChooseLook(SystemConfig config, int look) {
        if (QuickSetupLooks.Apply(config, look) > 0)
            MarkDirty();
    }

    public void ChooseIcons(SystemConfig config, MarkerIconStyle style) {
        if (config.Markers.IconStyle == style)
            return;
        config.Markers.IconStyle = style;
        MarkDirty();
    }

    public void ChooseArrow(SystemConfig config, PlayerArrowDirection direction) {
        if (config.ArrowPoints == direction)
            return;
        config.ArrowPoints = direction;
        MarkDirty();
    }

    public void Toggle(SystemConfig config, int behaviour, bool value) {
        Entry(behaviour).Set(config, value);
        MarkDirty();
    }

    public bool BehaviourValue(SystemConfig config, int behaviour) => (bool)Entry(behaviour).Value(config);

    private static bool Pressed(ImGuiKey key, bool repeat = true) => ImGui.IsKeyPressed(key, repeat);

    private int Focus() => focus >= 0 ? focus : primary;

    public void Prepare(IMapWindowHost host) {
        var context = MapDrawContext.Current;
        var config = host.Config;
        swallowEscape &= ImGui.IsKeyDown(ImGuiKey.Escape);
        Visible = InputActive = false;
        pending = -1;
        if (!IsOpen) {
            if (config.QuickSetupDone || context.IsPvP || context.QuickSetupBlocked)
                return;
            IsOpen = true;
            Step = QuickSetupStep.Welcome;
            Enter(config);
        }
        if (context.IsPvP || context.QuickSetupBlocked || host.Palette?.IsOpen == true) {
            gesture = fits = false;
            return;
        }
        Visible = true;
        var over = Bounds.Z > Bounds.X && ImGui.IsMouseHoveringRect(new(Bounds.X, Bounds.Y), new(Bounds.Z, Bounds.W),
            false);
        gesture = ImGui.IsAnyMouseDown() && (gesture || over);
        InputActive = over || gesture;
        if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
            keyboardFocus = false;
        if (over && fits && ImGui.GetIO().MouseWheel != 0) {
            scroll -= ImGui.GetIO().MouseWheel * WheelStep * AtlasTheme.ChromeScale;
            reveal = false;
        }
        if (!host.MapFocused || !fits)
            return;
        ImGui.SetNextFrameWantCaptureKeyboard(true);
        if (Pressed(ImGuiKey.Escape, false) || Pressed(ImGuiKey.GamepadFaceRight, false)) {
            swallowEscape = true;
            Finish(config);
            return;
        }
        var shift = ImGui.GetIO().KeyShift;
        var forward = Pressed(ImGuiKey.RightArrow) || Pressed(ImGuiKey.DownArrow) || Pressed(ImGuiKey.GamepadDpadRight)
            || Pressed(ImGuiKey.GamepadDpadDown) || Pressed(ImGuiKey.Tab) && !shift;
        var backward = Pressed(ImGuiKey.LeftArrow) || Pressed(ImGuiKey.UpArrow) || Pressed(ImGuiKey.GamepadDpadLeft)
            || Pressed(ImGuiKey.GamepadDpadUp) || Pressed(ImGuiKey.Tab) && shift;
        if ((forward || backward) && slotCount > 0) {
            focus = (Focus() + (forward ? 1 : slotCount - 1)) % slotCount;
            keyboardFocus = reveal = true;
        }
        if (Pressed(ImGuiKey.Enter, false) || Pressed(ImGuiKey.KeypadEnter, false) || Pressed(ImGuiKey.Space, false)
            || Pressed(ImGuiKey.GamepadFaceDown, false)) {
            pending = Focus();
            keyboardFocus = true;
        }
    }
}
