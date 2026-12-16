using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Atlas14.Rendering;

public sealed record SharedFateZone(uint TerritoryId, int Order, string Name, int Rank, int MaxRank, int Progress,
    int Needed);

public sealed record SharedFateSnapshot(int Revision, IReadOnlyList<SharedFateZone>[] Tabs, int ActiveTab = 0,
    int Gemstones = -1, int GemstoneMax = 0) {
    public static readonly SharedFateSnapshot Empty = new(0, [[], [], []]);

    public IReadOnlyList<SharedFateZone> Zones(int tab) =>
        (uint)tab < (uint)Tabs.Length ? Tabs[tab] : [];

    public bool IsLoaded(int tab) {
        var zones = Zones(tab);
        for (var index = 0; index < zones.Count; index++)
            if (SharedFateList.IsListed(zones[index]))
                return true;
        return false;
    }

    public bool AnyLoaded => IsLoaded(0) || IsLoaded(1) || IsLoaded(2);
}

public interface ISharedFateSource {
    SharedFateSnapshot Snapshot { get; }

    string Unavailable { get; }
}

public static class SharedFateList {
    public const int TabCount = 3;
    public const string PvpReason = "Shared FATEs are not available in PvP.";
    public const string NoRoomReason = FateList.NoRoomReason;
    public const string NotReadyReason = "Shared FATE data is not ready.";
    public const string UnloadedText = "Open the Shared FATE window once in game to load it.";
    public const string TabUnloadedText = "Open this tab in the Shared FATE window once in game to load it.";
    public const string Caption = "Shows what the game last loaded.";

    private static readonly string[] tabLabels = ["Tab 1", "Tab 2", "Tab 3"];

    public const int MaxPips = 12;

    public static string TabLabel(int tab) => (uint)tab < (uint)tabLabels.Length ? tabLabels[tab] : "";

    public static bool IsListed(SharedFateZone zone) => zone.TerritoryId != 0 || zone.Name.Length > 0;

    public static SharedFateZone[] Order(IEnumerable<SharedFateZone> zones) => zones
        .Where(IsListed)
        .OrderBy(z => z.Order)
        .ThenBy(z => z.Name, StringComparer.OrdinalIgnoreCase)
        .ThenBy(z => z.TerritoryId)
        .ToArray();

    public static bool IsMaxRank(SharedFateZone zone) => zone.MaxRank > 0 && zone.Rank >= zone.MaxRank;

    public static string RankLabel(SharedFateZone zone) => "Rank " + Math.Max(0, zone.Rank).ToString(CultureInfo.InvariantCulture);

    public const string MaxRankLabel = "Max rank";

    public static string Chip(SharedFateZone zone) => IsMaxRank(zone) ? MaxRankLabel : RankLabel(zone);

    public static string ProgressText(SharedFateZone zone) => IsMaxRank(zone) || zone.Needed <= 0 ? ""
        : Filled(zone).ToString(CultureInfo.InvariantCulture) + "/" + zone.Needed.ToString(CultureInfo.InvariantCulture);

    public static int Filled(SharedFateZone zone) => Math.Clamp(zone.Progress, 0, Math.Max(0, zone.Needed));

    public static float Fraction(SharedFateZone zone) => IsMaxRank(zone) ? 1
        : zone.Needed <= 0 ? 0 : Filled(zone) / (float)zone.Needed;

    public static int Pips(SharedFateZone zone) => !IsMaxRank(zone) && zone.Needed is > 0 and <= MaxPips ? zone.Needed : 0;

    public static string GemText(int count, int max) => count < 0 ? ""
        : max > 0 ? count.ToString("N0", CultureInfo.InvariantCulture) + " / " + max.ToString("N0", CultureInfo.InvariantCulture)
        : count.ToString("N0", CultureInfo.InvariantCulture);

    public static float GemFraction(int count, int max) => count < 0 || max <= 0 ? 0 : Math.Clamp(count / (float)max, 0, 1);

    public static int DefaultTab(SharedFateSnapshot snapshot) {
        if ((uint)snapshot.ActiveTab < TabCount && snapshot.IsLoaded(snapshot.ActiveTab))
            return snapshot.ActiveTab;
        for (var tab = 0; tab < TabCount; tab++)
            if (snapshot.IsLoaded(tab))
                return tab;
        return 0;
    }

    public static string EmptyText(SharedFateSnapshot snapshot) => snapshot.AnyLoaded ? TabUnloadedText : UnloadedText;

    public static string Reason(bool pvp, ISharedFateSource? source) => pvp ? PvpReason : source?.Unavailable ?? "";
}
