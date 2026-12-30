using System;
using System.Linq;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private sealed record Scope(string Name, string Section, string Group, params string[] Extras);

    private static readonly Scope[] ResetScopes = [
        new("Appearance", "Appearance", "Style"),
        new("View", "Map", "Viewport", "PvpMapOnly"),
        new("Places", "Map", "Travel"),
        new("Markers", "Markers", "Player", "MarkerStyle", "IconScale", "Markers.IconStyle", "Markers.Declutter",
            "Markers.ScaleWithZoom", "Markers.MinimumScale", "Markers.MaximumScale", "Markers.ClusterDistance"),
        new("Filters", "Filters", "Presets", "Filters.Mode"),
        new("Quest log", "Map", "Quest Log"),
        new("Layout & visibility", "Chrome & motion", "Chrome layout"),
        new("Cards & motion", "Chrome & motion", "Motion"),
        new("Window", "Advanced", "Window behaviour"),
    ];

    private uint resetIcon;
    private string resetMessage = "";
    private double messageUntil;

    private bool DrawResets(SystemConfig config, float scale) {
        if (!SectionHeader.Settings("##settings-resets", "Resets", AtlasIcons.LayoutGrid, true, scale))
            return false;
        SettingsTheme.Helper("Hold Ctrl and click a bin. Disabled travel options stay off. Undo appears above the tabs.");
        var context = MapDrawContext.Current;
        var now = ImGui.GetTime();
        var changed = false;
        foreach (var scope in ResetScopes) {
            var label = scope.Name switch {
                "Markers" => "Map: markers (keep pins and individual icons)",
                "Filters" => "Map: filter buttons and preset selection (keep saved presets)",
                "Window" => "Controls: window behaviour",
                "Appearance" => scope.Name,
                "Layout & visibility" or "Cards & motion" => "Controls: " + scope.Name,
                _ => "Map: " + scope.Name,
            };
            if (FamilyInput.ResetButton("##reset-scope-" + scope.Name, label, caption: true))
                changed |= ResetScope(config, scope.Name, context.Visibility, now);
        }
        ImGui.Separator();
        if (FamilyInput.ResetButton("##reset-filters", "Return temporary filters to the current preset", caption: true))
            changed |= SettingsUndo.ResetFilters(config, context.Visibility, now);
        if (FamilyInput.ResetButton("##reset-markers", "Marker style, clustering, zoom and overlays only", caption: true))
            changed |= SettingsUndo.ResetMarkers(config, now);
        changed |= DrawIconReset(config, now);
        if (FamilyInput.ResetButton("##reset-geometry", "Map window size and position", caption: true))
            changed |= ResetWindowGeometry(config, context.WindowPresets, now);
        if (FamilyInput.ResetButton("##reset-window-presets", "Delete all window presets and opening choices", caption: true))
            changed |= SettingsUndo.ResetPresets(config, now, context.WindowPresets);
        var flags = System.FlagConfig;
        if (FamilyInput.ResetButton("##reset-history", "Flag history limit (trim older flags)", caption: true))
            changed |= SettingsUndo.ResetHistory(config, flags, flags.Save, now);
        ImGui.Separator();
        SettingsTheme.Helper("Reset all settings included in profiles. Saved profiles stay intact. Undo once on Profiles.");
        if (FamilyInput.ResetButton("##reset-profile-settings", "All current profile settings", caption: true)) {
            var count = ProfileManager.RevertToDefaults(config);
            resetMessage = count == 0 ? "Already at defaults." : "Profile settings reset. Undo on Profiles.";
            messageUntil = now + UndoToast.Duration;
            changed |= count > 0;
        }
        if (now < messageUntil)
            ImGui.TextWrapped(resetMessage);
        return changed;
    }

    private bool DrawIconReset(SystemConfig config, double now) {
        var map = config.IconOverrides;
        if (map == null || map.Count == 0) {
            resetIcon = 0;
            SettingsTheme.Helper("No individual icons changed.");
            return false;
        }
        if (!map.ContainsKey(resetIcon))
            resetIcon = 0;
        ImGui.SetNextItemWidth(MathF.Min(240 * SettingsTheme.Scale, ImGui.GetContentRegionAvail().X));
        if (ImGui.BeginCombo("##changed-icon", resetIcon == 0 ? "Choose a changed icon" : $"Icon {resetIcon}")) {
            try {
                foreach (var id in map.Keys.Order())
                    if (id != 0 && ImGui.Selectable($"Icon {id}", id == resetIcon))
                        resetIcon = id;
            }
            finally { ImGui.EndCombo(); }
        }
        if (resetIcon == 0)
            return false;
        if (FamilyInput.ResetButton($"##reset-icon-{resetIcon}", $"Reset icon {resetIcon} only", caption: true))
            return SettingsUndo.ResetIcon(config, resetIcon, now);
        return IconOverrides.Find(map, resetIcon) is { Tint: not 0 }
            && FamilyInput.ResetButton($"##reset-tint-{resetIcon}", $"Remove tint from icon {resetIcon} only", caption: true)
            && SettingsUndo.ResetTint(config, resetIcon, now);
    }

    private static bool ResetScope(SystemConfig config, string name, MarkerVisibility visibility, double now) {
        var scope = Array.Find(ResetScopes, item => item.Name == name);
        if (scope == null)
            return false;
        var home = Home(scope.Section, scope.Group);
        if (home.Tab == AdvancedTab)
            return false;
        _ = config.FilterOptions;
        var defaults = new SystemConfig();
        // Marker style hides the other style's controls, not its saved values.
        var candidates = name == "Markers"
            ? Entries.Where(entry => entry.Section == scope.Section && MayReset(config, entry.Path))
            : ResetCandidates(config);
        var entries = candidates.Where(entry => Home(entry.Section, entry.Group) == home
            && entry.Path is not ("PinData" or "IconOverrides" or "WindowPresets" or "CustomLenses" or "Profiles"))
            .Concat(scope.Extras.Select(path => new SettingsEntry(scope.Section, scope.Group, path, path)))
            .DistinctBy(entry => entry.Path).ToList();
        // Set writes anchor provenance, so restore the flags after the anchors themselves.
        foreach (var path in new[] { "ToolbarAnchor", "LocationAnchor", "CoordinateAnchor" })
            if (entries.Any(entry => entry.Path == path))
                entries.Add(new SettingsEntry(scope.Section, scope.Group, path + "Explicit", path));
        var before = entries.Select(entry => entry.Value(config)).ToArray();
        var manual = name == "Filters" ? visibility.Overrides.ToArray() : null;
        var lens = visibility.EffectiveLens;
        foreach (var entry in entries)
            if (!entry.Equivalent(config, entry.Value(config), entry.Value(defaults)))
                entry.Reset(config, defaults);
        if (manual != null)
            visibility.ResetFilters();
        var after = entries.Select(entry => entry.Value(config)).ToArray();
        if (before.SequenceEqual(after) && (manual == null || manual.All(state => state == null)))
            return false;
        UndoToast.Offer(config, name + " reset", now,
            () => entries.Zip(after).All(pair => pair.First.Equivalent(config, pair.First.Value(config), pair.Second))
                && (manual == null || visibility.Overrides.All(state => state == null)),
            () => {
                for (var i = 0; i < entries.Count; i++)
                    if (!Equals(before[i], after[i]) || entries[i].Palette != null
                        || entries[i].Path.EndsWith("AnchorExplicit", StringComparison.Ordinal))
                        entries[i].Set(config, before[i]);
                if (manual != null)
                    visibility.RestoreFilters(lens, manual);
            });
        return true;
    }
}
