using System;
using System.Numerics;
using Atlas14.Classes;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public sealed class MarkerVisibility {
    public const int GroupCount = MarkerGroups.Count;
    public static string[] Names => MarkerGroups.Names;
    public static readonly char[] Icons = [AtlasIcons.Flag,
        AtlasIcons.BookOpen,
        AtlasIcons.Swords,
        AtlasIcons.Compass,
        AtlasIcons.DoorOpen,
        AtlasIcons.Store,
        AtlasIcons.House,
        AtlasIcons.Pickaxe,
        AtlasIcons.Package,
        AtlasIcons.LocateFixed,
        AtlasIcons.Info,
        AtlasIcons.MapPin,
        AtlasIcons.Skull,
        AtlasIcons.Fish,
        AtlasIcons.Shield,
        AtlasIcons.Sparkles,
        AtlasIcons.Landmark,
        AtlasIcons.Bell,
        AtlasIcons.Ticket,
        AtlasIcons.Repeat];
    private readonly MarkerVisibilityState[] states = new MarkerVisibilityState[GroupCount];
    private readonly Vector2[] values = new Vector2[GroupCount * 2];
    private readonly Vector2[] starts = new Vector2[GroupCount * 2];
    private readonly Vector2[] targets = new Vector2[GroupCount * 2];
    private readonly double[] changed = new double[GroupCount * 2];
    public int[] Counts { get; } = new int[GroupCount];
    public int[] PriorityCounts { get; } = new int[GroupCount];
    public MarkerVisibilityState?[] Overrides { get; } = new MarkerVisibilityState?[GroupCount];
    public bool Peek { get; private set; }
    public string EffectiveLens { get; private set; } = "Explore";
    private bool initialized;
    private string? lastLens;
    private int lastFrame = -1;

    public static MarkerGroup Group(MarkerInfo marker) {
        var family = MarkerIcon.Family(marker);
        return MarkerGroups.Of(family, family == MarkerIconFamily.Quest
            && MarkerIcon.TryQuest(marker.IconId, out var quest) && !quest.MainScenario && !quest.Feature);
    }
    public static bool IsPriority(MarkerInfo marker) => marker.IsTarget || marker.IsFlag || marker.IsTracked
        || marker.IsHovered || marker.IsSpotlighted || marker.IsObjective
        || marker.MarkerType is MarkerType.Fate or MarkerType.Stellar
        || MarkerIcon.Family(marker) is MarkerIconFamily.Quest or MarkerIconFamily.Leve or MarkerIconFamily.Fate or MarkerIconFamily.FateBoss or MarkerIconFamily.FateCollect or MarkerIconFamily.FateDefend or MarkerIconFamily.FateEscort or MarkerIconFamily.FateSpecial or MarkerIconFamily.Aetheryte or MarkerIconFamily.Aethernet or MarkerIconFamily.Flag or MarkerIconFamily.Pin or MarkerIconFamily.Party or MarkerIconFamily.Alliance;

    public static MarkerVisibilityState Resolve(MarkerVisibilityState lens, MarkerVisibilityState? filter,
        bool priority, bool peek) =>

        peek ? MarkerVisibilityState.Normal : filter == MarkerVisibilityState.Hidden ? MarkerVisibilityState.Hidden
            : priority && (filter ?? lens) == MarkerVisibilityState.Hidden ? MarkerVisibilityState.Normal
            : filter ?? lens;
    public static Vector2 Presentation(MarkerVisibilityState state) => state switch {
        MarkerVisibilityState.Loud => new Vector2(1, 1.1f),
        MarkerVisibilityState.Quiet => new Vector2(.45f, .72f),
        MarkerVisibilityState.Hidden => new Vector2(0, .65f),
        _ => Vector2.One,
    };
    public void BeginFrame(MapDrawContext context) {
        if (lastFrame == ImGui.GetFrameCount())
            return;
        lastFrame = ImGui.GetFrameCount();
        Array.Clear(Counts);
        Array.Clear(PriorityCounts);
        var config = context.Config;
        var peek = !ImGui.GetIO().WantTextInput
            && (ImGui.IsWindowHovered() || ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows))
            && IsPeekDown(config.PeekKey);
        if (config.LensCycleKey != 0 && !ImGui.GetIO().WantTextInput
            && ImGui.IsWindowFocused(ImGuiFocusedFlags.RootAndChildWindows)
            && Enum.IsDefined((ImGuiKey)config.LensCycleKey)
            && ImGui.IsKeyPressed((ImGuiKey)config.LensCycleKey, false)) {
            Lenses.Cycle(config);
            context.SaveConfig();
        }
        var selected = config.LensAuto
            ? Lenses.Suggest(context.LensInDuty, context.LensGatheringClass, context.LensNearNode) : config.ActiveLens;
        Advance(config, ImGui.GetTime(), peek, selected);
    }

    internal void Advance(MapDrawingConfig config, double now, bool peek, string? selected = null) {
        EffectiveLens = selected ?? config.ActiveLens;
        if (lastLens != EffectiveLens) {
            Array.Clear(Overrides);
            lastLens = EffectiveLens;
        }
        Peek = peek;
        var lens = Lenses.Find(config, EffectiveLens);
        for (var i = 0; i < GroupCount; i++) {
            states[i] = (MarkerGroup)i == MarkerGroup.Pins ? MarkerVisibilityState.Normal : lens.State((MarkerGroup)i);
            for (var p = 0; p < 2; p++) {
                var index = i * 2 + p;
                var target = Presentation(Resolve(states[i], Overrides[i], p != 0, peek));
                values[index] = Vector2.Lerp(starts[index], targets[index],
                    (float)Math.Clamp((now - changed[index]) / .15, 0, 1));
                if (!initialized || (config.InterfaceAnimations == InterfaceAnimationMode.Off))
                    values[index] = starts[index] = targets[index] = target;
                else if (targets[index] != target) {
                    starts[index] = values[index];
                    targets[index] = target;
                    changed[index] = now;
                }
            }
        }
        initialized = true;
    }

    public MarkerVisibilityState State(MarkerGroup group, bool priority = false) =>
        Resolve(initialized ? states[(int)group] : MarkerVisibilityState.Normal, Overrides[(int)group], priority, Peek);
    public Vector2 Visual(MarkerInfo marker) {
        if (ZoneAreaStyle.IsZoneArea(marker))
            return Vector2.One;
        var group = Group(marker);
        if (initialized && group == MarkerGroup.Transport && !Peek) {
            var preset = states[(int)group];
            var manual = Overrides[(int)group];
            if (MapVisibilityRules.Preset(MarkerIcon.Family(marker), preset,
                    MapDrawContext.Current.Config.LensAuto, manual) != (manual ?? preset))
                return Vector2.One;
        }
        var priority = IsPriority(marker);
        if (priority && State(group, true) != MarkerVisibilityState.Hidden && values[(int)group * 2 + 1].X == 0)
            return Vector2.One;
        var visual = values[(int)group * 2 + (priority ? 1 : 0)];
        if (EffectiveLens == "Explore" && MarkerIcon.Family(marker) == MarkerIconFamily.Landmark
            && Overrides[(int)group] is null && !Peek)
            visual.Y *= 1.1f;
        return initialized ? visual : Vector2.One;
    }

    public void Count(MarkerInfo marker) {
        if (ZoneAreaStyle.IsZoneArea(marker))
            return;
        var group = (int)Group(marker);
        Counts[group]++;
        if (IsPriority(marker))
            PriorityCounts[group]++;
    }

    public void Toggle(MarkerGroup group) {
        var index = (int)group;
        var hidden = Overrides[index] == MarkerVisibilityState.Hidden
            || Overrides[index] is null && State(group) == MarkerVisibilityState.Hidden && PriorityCounts[index] == 0;
        Overrides[index] = hidden ? MarkerVisibilityState.Normal : MarkerVisibilityState.Hidden;
    }

    public void Emphasize(MarkerGroup group) => Overrides[(int)group] = State(group) == MarkerVisibilityState.Loud
        ? MarkerVisibilityState.Quiet : MarkerVisibilityState.Loud;
    /// <summary>Focus: this filter normal, every other one dimmed (was "Solo").</summary>
    public void Focus(MarkerGroup group) {
        for (var i = 0; i < GroupCount; i++)
            Overrides[i] = i == (int)group ? MarkerVisibilityState.Normal : MarkerVisibilityState.Quiet;
    }

    /// <summary>Show only this filter: every other one hidden, important markers included.</summary>
    public void Only(MarkerGroup group) {
        for (var i = 0; i < GroupCount; i++)
            Overrides[i] = i == (int)group ? MarkerVisibilityState.Normal : MarkerVisibilityState.Hidden;
    }

    public void ResetFilters() => Array.Clear(Overrides);

    internal void RestoreFilters(string lens, MarkerVisibilityState?[] saved) {
        // Advance clears overrides on a lens transition, including the first frame after Undo.
        lastLens = lens;
        saved.CopyTo(Overrides, 0);
    }
    public Lens Snapshot(string name) {
        var lens = new Lens { Name = name };
        for (var i = 0; i < GroupCount; i++)
            lens.States[i] = State((MarkerGroup)i);
        return lens;
    }

    private static bool IsPeekDown(MarkerPeekKey key) => key != MarkerPeekKey.None && ImGui.IsKeyDown(key switch {
        MarkerPeekKey.LeftAlt => ImGuiKey.LeftAlt,
        MarkerPeekKey.RightCtrl => ImGuiKey.RightCtrl,
        MarkerPeekKey.LeftCtrl => ImGuiKey.LeftCtrl,
        _ => ImGuiKey.RightAlt,
    });
}