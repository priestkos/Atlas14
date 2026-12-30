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
        "Tweaks",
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

    public static bool HidesAdvanced(SystemConfig config, string search) =>
        !config.ShowAdvancedSettings && string.IsNullOrWhiteSpace(search);

    public static SettingsEntry[] Find(SystemConfig config, string section, string search) {
        _ = config.FilterOptions;
        return Entries.Where(entry => entry.Section == section && entry.Visible(config)
            && entry.Matches(search)).ToArray();
    }

    // A page reset is not consent to restore an opt-in that defaults to on.
    private static bool MayReset(SystemConfig config, string path) => path switch {
        nameof(SystemConfig.TravelActions) => config.TravelActions,
        nameof(SystemConfig.PaletteTeleportButton) => config.PaletteTeleportButton,
        nameof(SystemConfig.AetheryteChips) => config.AetheryteChips,
        nameof(SystemConfig.UseAethernetWindow) => config.UseAethernetWindow,
        _ => true,
    };

    // Resetting an earlier field can hide other rows in the same operation.
    private static SettingsEntry[] ResetCandidates(SystemConfig config, string? section = null) =>
        Entries.Where(entry => (section == null || entry.Section == section) && MayReset(config, entry.Path)
            && (entry.Visible(config) || entry.Path is "CenterOnFlag" or "CenterOnGathering" or "CenterOnQuest")).ToArray();

    public static void Reset(SystemConfig config, string section) {
        if (section == "Tweaks") {
            foreach (var tweak in TweakCatalog.All)
                if (MayReset(config, tweak.ConfigPath))
                    tweak.Reset(config);
            return;
        }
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

    public bool Draw(SystemConfig config, Func<string, string, bool>? drawExtension = null,
        Action<string>? resetExtension = null) {
        var changed = UndoToast.Draw(config, ImGui.GetFontSize() / 18);
        return DrawAtlas(config, drawExtension, resetExtension) | changed;
    }

    public static bool ExtensionMatches(SystemConfig config, string section, string search) {
        return section switch {
            "Markers" => MarkerOptionsMatch(search),
            "Modules / tools" => Tools.Any(tool => tool.Matches(search)) || HistoryLimit.Matches(search),
            _ => false,
        };
    }

    private static bool NamesMatch(string search, string names) => string.IsNullOrWhiteSpace(search)
        || search.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            names.Contains(word, StringComparison.OrdinalIgnoreCase));

    public static bool MarkerOptionsMatch(string search) =>
        NamesMatch(search, "markers icons shapes game declutter zoom minimum maximum scale hide low "
            + "priority cluster distance dim irrelevant opacity priority");
    private readonly record struct ToolControl(string Alias, string Label, char Glyph = default) {
        public bool Matches(string search) => NamesMatch(search, Label + " " + Alias);
    }

    private static readonly ToolControl[] Tools = [
        new("FATE list", "FATEs", AtlasIcons.Swords),
        new("Quest list", "Quests", AtlasIcons.BookOpen),
        new("Flag history", "Flag history", AtlasIcons.Flag),
    ];
    private static readonly ToolControl HistoryLimit = new("Flag history limit", "Recent flags to keep");

    public static bool DrawTools(string search, ref int historyLimit, Action<string>? activate) {
        var s = SettingsTheme.Scale;
        foreach (var control in Tools) {
            if (!control.Matches(search))
                continue;
            var (tool, label, glyph) = control;
            var size = new Vector2(MathF.Min(ImGui.CalcTextSize(label).X + 44 * s,
                MathF.Max(1, ImGui.GetContentRegionAvail().X)), AtlasTheme.ControlHeight * s);
            if (ActionButton.Draw("##open-" + tool, label, new(ActionFaces.Action, Icon: glyph,
                Enabled: activate is not null, Size: size, Scale: s, Radius: AtlasTheme.Radius.Pill(size))))
                activate?.Invoke(tool);
            if (activate is null) UnavailableDrawing.Control(UnavailableReason.Action(UnavailableAction.ToolUnavailable));
        }
        if (!HistoryLimit.Matches(search))
            return false;
        EditorLabel(HistoryLimit.Label, 180 * s);
        ImGui.SetNextItemWidth(MathF.Min(280 * s, ImGui.GetContentRegionAvail().X));
        float count = historyLimit;
        var changed = SettingsTheme.Slider("##flag-history-limit", ref count, 1, 100, "%d flags",
            AtlasTheme.WarmAccent, true);
        if (changed)
            historyLimit = (int)count;
        return changed;
    }
}