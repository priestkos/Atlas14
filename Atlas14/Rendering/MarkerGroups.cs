using System;

namespace Atlas14.Rendering;

// The filter groups. Pure: no Dalamud or ImGui types, so Atlas14.Tests compiles this file.

/// <summary>How a filter shows its markers. Saved in presets as a number: do not reorder.</summary>
public enum MarkerVisibilityState {
    Loud, Normal, Quiet, Hidden
}

/// <summary>
/// The filters. Saved in presets by position, so append only. Groups 12 and up (2026-12-17) were split out of an
/// older, wider group; a preset saved before then gives them the state of that older group (<see cref="MarkerGroups.Parent"/>).
/// </summary>
public enum MarkerGroup {
    Quests, SideQuests, Fates, Transport, Links, Services, Housing, GatheringHunts, Treasure, Players, Other, Pins,
    Hunts, Fishing, Duties, AetherCurrents, Landmarks, Retainers, GoldSaucer, Leves,
}

public static class MarkerGroups {
    public const int Count = 20;
    /// <summary>Groups that existed before the split. A preset of this length predates groups 12 and up.</summary>
    public const int OriginalCount = 12;

    /// <summary>Full names: settings, the preset editor and search ("nearest fishing spots").</summary>
    public static readonly string[] Names = [
        "Main and feature quests",
        "Side quests",
        "FATEs",
        "Aetherytes and travel",
        "Exits to other areas",
        "Shops and services",
        "Housing",
        "Gathering points",
        "Treasure",
        "Party and other players",
        "Everything else",
        "Your pins",
        "Hunt marks",
        "Fishing spots",
        "Duty entrances",
        "Aether currents",
        "Landmarks",
        "Summoning bells, mail and market board",
        "Gold Saucer (Triple Triad, GATEs)",
        "Leves"];

    /// <summary>Short names: filter-button tooltips.</summary>
    public static readonly string[] ShortNames = [
        "Main quests", "Side quests", "FATEs", "Aetherytes", "Exits", "Shops", "Housing", "Gathering", "Treasure",
        "Players", "Other", "Pins", "Hunts", "Fishing", "Duties", "Aether currents", "Landmarks", "Bells and market",
        "Gold Saucer", "Leves"];

    /// <summary>The older group a split-out group came from; the group itself for the original twelve.</summary>
    public static MarkerGroup Parent(MarkerGroup group) => group switch {
        MarkerGroup.Hunts or MarkerGroup.Fishing => MarkerGroup.GatheringHunts,
        MarkerGroup.Duties => MarkerGroup.Links,
        MarkerGroup.AetherCurrents or MarkerGroup.Landmarks => MarkerGroup.Other,
        MarkerGroup.Retainers or MarkerGroup.GoldSaucer => MarkerGroup.Services,
        MarkerGroup.Leves => MarkerGroup.SideQuests,
        _ => group,
    };

    /// <summary>A group's state in a saved preset. Missing or unknown entries fall back to the parent group, then Normal.</summary>
    public static MarkerVisibilityState StateIn(MarkerVisibilityState[]? states, MarkerGroup group) {
        var index = (int)group;
        if (states is not null && index >= 0 && index < states.Length && Enum.IsDefined(states[index]))
            return states[index];
        var parent = Parent(group);
        return parent != group ? StateIn(states, parent) : MarkerVisibilityState.Normal;
    }

    /// <summary>A full-length copy of a saved preset, with missing groups filled from their parents.</summary>
    public static MarkerVisibilityState[] Expand(MarkerVisibilityState[]? states) {
        var result = new MarkerVisibilityState[Count];
        for (var i = 0; i < Count; i++)
            result[i] = StateIn(states, (MarkerGroup)i);
        return result;
    }

    /// <summary>The one filter left Normal while every other filter is <paramref name="rest"/>, or -1.</summary>
    public static int Single(MarkerVisibilityState?[] overrides, MarkerVisibilityState rest) {
        var found = -1;
        for (var i = 0; i < overrides.Length; i++) {
            if (overrides[i] == MarkerVisibilityState.Normal && found < 0)
                found = i;
            else if (overrides[i] != rest)
                return -1;
        }
        return found;
    }

    /// <summary>Which filter a marker belongs to. <paramref name="sideQuest"/>: a quest marker that is not main scenario or feature.</summary>
    public static MarkerGroup Of(MarkerIconFamily family, bool sideQuest = false) => family switch {
        MarkerIconFamily.Quest => sideQuest ? MarkerGroup.SideQuests : MarkerGroup.Quests,
        MarkerIconFamily.Lore => MarkerGroup.SideQuests,
        MarkerIconFamily.Leve => MarkerGroup.Leves,
        MarkerIconFamily.Fate or MarkerIconFamily.FateBoss or MarkerIconFamily.FateCollect or MarkerIconFamily.FateDefend
            or MarkerIconFamily.FateEscort or MarkerIconFamily.FateSpecial => MarkerGroup.Fates,
        MarkerIconFamily.Aetheryte or MarkerIconFamily.Aethernet or MarkerIconFamily.Anchor or MarkerIconFamily.Chocobo =>
            MarkerGroup.Transport,
        MarkerIconFamily.Exit => MarkerGroup.Links,
        MarkerIconFamily.Duty => MarkerGroup.Duties,
        MarkerIconFamily.Bell or MarkerIconFamily.Market or MarkerIconFamily.Mail => MarkerGroup.Retainers,
        MarkerIconFamily.Cards or MarkerIconFamily.Gate => MarkerGroup.GoldSaucer,
        MarkerIconFamily.Shop or MarkerIconFamily.Mender or MarkerIconFamily.Inn or MarkerIconFamily.Novice
            or MarkerIconFamily.Guildhest =>
            MarkerGroup.Services,
        MarkerIconFamily.Housing or MarkerIconFamily.Stable => MarkerGroup.Housing,
        MarkerIconFamily.Gathering or MarkerIconFamily.Botany => MarkerGroup.GatheringHunts,
        MarkerIconFamily.Fishing => MarkerGroup.Fishing,
        MarkerIconFamily.Hunt => MarkerGroup.Hunts,
        MarkerIconFamily.Treasure => MarkerGroup.Treasure,
        MarkerIconFamily.Party or MarkerIconFamily.Alliance or MarkerIconFamily.Player or MarkerIconFamily.Pet =>
            MarkerGroup.Players,
        MarkerIconFamily.AetherCurrent => MarkerGroup.AetherCurrents,
        MarkerIconFamily.Landmark => MarkerGroup.Landmarks,
        _ => MarkerGroup.Other,
    };
}
