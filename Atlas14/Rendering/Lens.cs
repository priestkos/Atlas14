using System;
using System.Collections.Generic;
using System.Numerics;

namespace Atlas14.Rendering;

public enum MarkerPeekKey {
    None, RightAlt, LeftAlt, RightCtrl, LeftCtrl
}

public sealed class Lens {
    public string Name = "My lens";
    public MarkerVisibilityState[] States = CreateStates(MarkerVisibilityState.Normal);
    public Vector4 MapTint = Vector4.Zero;
    public static MarkerVisibilityState[] CreateStates(MarkerVisibilityState state) {
        var values = new MarkerVisibilityState[MarkerGroups.Count];
        Array.Fill(values, state);
        return values;
    }

    // A preset saved before the 2026-12-17 filter split has 12 entries; the new filters take their parent's state.
    public MarkerVisibilityState State(MarkerGroup group) => MarkerGroups.StateIn(States, group);
    public Lens Copy(string name) => new() {
        Name = name,
        States = MarkerGroups.Expand(States),
        MapTint = MapTint
    };
}

public static class Lenses {
    public static readonly Lens[] BuiltIn = Create();
    private static Lens[] Create() {
        Lens Make(string name, MarkerVisibilityState rest = MarkerVisibilityState.Normal) =>
            new() { Name = name, States = Lens.CreateStates(rest) };
        var explore = Make("Explore");
        var quests = Make("Quests");
        void Set(Lens lens, MarkerVisibilityState state, params MarkerGroup[] groups) {
            foreach (var group in groups)
                lens.States[(int)group] = state;
        }
        Set(quests, MarkerVisibilityState.Loud, MarkerGroup.Quests, MarkerGroup.SideQuests, MarkerGroup.Leves);
        Set(quests, MarkerVisibilityState.Quiet, MarkerGroup.Services, MarkerGroup.GatheringHunts, MarkerGroup.Hunts,
            MarkerGroup.Fishing, MarkerGroup.Retainers, MarkerGroup.GoldSaucer);
        var gather = Make("Gather", MarkerVisibilityState.Quiet);
        Set(gather, MarkerVisibilityState.Loud, MarkerGroup.GatheringHunts, MarkerGroup.Fishing, MarkerGroup.Treasure);
        var hunt = Make("Hunt", MarkerVisibilityState.Quiet);
        Set(hunt, MarkerVisibilityState.Loud, MarkerGroup.Hunts, MarkerGroup.Fates);
        var travel = Make("Travel", MarkerVisibilityState.Quiet);
        Set(travel, MarkerVisibilityState.Loud, MarkerGroup.Transport, MarkerGroup.Links, MarkerGroup.Duties);
        var minimal = Make("Minimal", MarkerVisibilityState.Hidden);
        explore.MapTint = new Vector4(.64f, .77f, .68f, .035f);
        quests.MapTint = new Vector4(.65f, .54f, .85f, .05f);
        gather.MapTint = new Vector4(.35f, .76f, .58f, .05f);
        hunt.MapTint = new Vector4(.73f, .45f, .5f, .05f);
        travel.MapTint = new Vector4(.42f, .69f, .84f, .05f);
        return [explore, quests, gather, hunt, travel, minimal];
    }

    public static Lens Find(MapDrawingConfig config, string name) {
        foreach (var lens in BuiltIn)
            if (string.Equals(lens.Name, name, StringComparison.Ordinal))
                return lens;
        if (config.CustomLenses is { } custom)
            foreach (var lens in custom)
                if (lens is not null && string.Equals(lens.Name, name, StringComparison.Ordinal))
                    return lens;
        return BuiltIn[0];
    }

    private static readonly HashSet<uint> OpenDutyTerritories = [939, 732, 763, 795, 827, 920, 975, 1252];

    public static bool FixedDuty(bool boundByDuty, uint territory) => boundByDuty
        && !OpenDutyTerritories.Contains(territory);

    public static string Suggest(bool inDuty, bool gatheringClass, bool nearNode) => inDuty ? "Minimal"
        : gatheringClass && nearNode ? "Gather" : "Explore";
    public static void Cycle(MapDrawingConfig config) {
        var found = false;
        foreach (var lens in BuiltIn) {
            if (found) {
                config.ActiveLens = lens.Name;
                return;
            }
            found = lens.Name == config.ActiveLens;
        }
        if (config.CustomLenses is { } custom)
            foreach (var lens in custom) {
                if (lens is null)
                    continue;
                if (found) {
                    config.ActiveLens = lens.Name;
                    return;
                }
                found = lens.Name == config.ActiveLens;
            }
        config.ActiveLens = "Explore";
    }
}