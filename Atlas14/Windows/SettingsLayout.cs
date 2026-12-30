using System;
using System.Linq;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    public static readonly string[] Sections = [
        "Appearance",
        "Map",
        "Markers",
        "Chrome & motion",
        "Modules / tools",
        "Advanced",
        "Filters",
        "Changelog",
        "Profiles"];
    public string Search {
        get;
        set {
            if (field != value)
                DisarmReset();
            field = value;
        }
    } = "";
    public int SelectedSection;
    public static SettingsEntry[] Entries { get; } = CreateEntries();

    public static SettingsEntry[] Find(SystemConfig config, string section, string search) {
        _ = config.FilterOptions;
        return Entries.Where(entry => entry.Section == section && entry.Visible(config)
            && entry.Matches(search)).ToArray();
    }

    // Resetting defaults is not consent to restore an opt-in that defaults to on.
    internal static bool MayReset(SystemConfig config, string path) => path switch {
        nameof(SystemConfig.TravelActions) => config.TravelActions,
        nameof(SystemConfig.PaletteTeleportButton) => config.PaletteTeleportButton,
        nameof(SystemConfig.AetheryteChips) => config.AetheryteChips,
        nameof(SystemConfig.UseAethernetWindow) => config.UseAethernetWindow,
        nameof(SystemConfig.LifestreamButtons) => config.LifestreamButtons,
        _ => true,
    };

    // Resetting an earlier field can hide other rows in the same operation.
    private static SettingsEntry[] ResetCandidates(SystemConfig config, string? section = null) =>
        Entries.Where(entry => (section == null || entry.Section == section) && MayReset(config, entry.Path)
            && (entry.Visible(config) || entry.Path is "CenterOnFlag" or "CenterOnGathering" or "CenterOnQuest")).ToArray();

    public static void Reset(SystemConfig config, string section) {
        if (section == "Advanced")
            return;
        var entries = ResetCandidates(config, section);
        var defaults = new SystemConfig();
        foreach (var entry in entries)
            entry.Reset(config, defaults);
        if (section == "Map")
            config.PvpMapOnly = defaults.PvpMapOnly;
        if (section == "Filters") {
            config.ResetFilterBar();
            MapDrawContext.Current?.Visibility.ResetFilters();
        }
        if (section == "Markers") {
            config.ResetMarkers();
            config.MarkerStyle = 1;
            config.IconScale = defaults.IconScale;
        }
    }

    public bool Draw(SystemConfig config, Func<string, string, bool>? drawExtension = null) {
        var changed = UndoToast.Draw(config, ImGui.GetFontSize() / 18);
        return DrawAtlas(config, drawExtension) | changed;
    }

    public static bool ExtensionMatches(SystemConfig config, string section, string search) {
        return section switch {
            "Markers" => MarkerOptionsMatch(search),
            "Modules / tools" => HistoryMatches(search),
            _ => false,
        };
    }

    private static bool NamesMatch(string search, string names) => string.IsNullOrWhiteSpace(search)
        || search.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            names.Contains(word, StringComparison.OrdinalIgnoreCase));

    public static bool MarkerOptionsMatch(string search) =>
        NamesMatch(search, "markers icons shapes game declutter zoom minimum maximum scale hide low "
            + "priority cluster distance");

    private static readonly int DefaultHistoryLimit = new FlagConfig().HistoryLimit;
    private const string HistoryLabel = "Recent flags to keep";
    private static bool HistoryMatches(string search) => NamesMatch(search, HistoryLabel + " Flag history limit");

    public static bool DrawTools(string search, ref int historyLimit) {
        if (!HistoryMatches(search))
            return false;
        var s = SettingsTheme.Scale;
        ChangedMark(historyLimit != DefaultHistoryLimit);
        EditorLabel(HistoryLabel, 180 * s);
        ImGui.SetNextItemWidth(MathF.Min(280 * s, ImGui.GetContentRegionAvail().X));
        float count = historyLimit;
        var changed = SettingsTheme.Slider("##flag-history-limit", ref count, 1, 100, "%d flags",
            AtlasTheme.WarmAccent, true);
        if (changed)
            historyLimit = (int)count;
        return changed;
    }
}