using System;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {

    private bool DrawAtlas(SystemConfig config, Func<string, string, bool>? drawExtension) {
        config.MapColour ??= new MapColourSettings();
        config.Motion ??= new MotionSettings();
        config.Markers ??= new MarkerSettings();
        var scale = SettingsTheme.Scale;
        var changed = false;
        var next = DrawNavigation("##settings-tabs", Tabs, SelectedTab, ref lastTab, default, out var activated);
        if (activated || next != SelectedTab) {
            SelectTab(next);
            Search = "";
        }
        var query = Search;
        Search = TextField.Draw("##settings-search", ref query, new(FieldFaces.Settings, Scale: scale)).Cleared ? "" : query;
        ImGui.Spacing();
        var available = ImGui.GetContentRegionAvail();

        var contentTab = UiMotion.Page("##settings-page", SelectedTab, out var pageAlpha, out var pageInput);
        if (UiMotion.Child("settings-content", new Vector2(0, available.Y),
            ImGuiWindowFlags.NoScrollWithMouse | (pageInput ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs))) {
            UiMotion.Scroll();
            using var pageMotion = PageMotion(pageAlpha, scale);
            var searching = !string.IsNullOrWhiteSpace(Search);
            var found = true;
            if (searching)
                changed |= DrawSearchResults(config, drawExtension, scale, out found);
            else
                changed |= DrawTabPage(config, contentTab, drawExtension, pageInput, scale);
            if (!found)
                SettingsTheme.Helper("No settings match. Try another name.");
        }
        ImGui.EndChild();
        UiMotion.DrawTooltipTail();
        return changed;
    }

    private bool DrawSearchResults(SystemConfig config, Func<string, string, bool>? drawExtension,
        float scale, out bool found) {
        var changed = false;
        found = false;
        foreach (var section in Sections) {
            var entries = VisibleCatalogue(config, section);
            var extension = ExtensionMatches(config, section, Search);
            var geometry = section == "Advanced" && GeometryMatches(Search);
            if (entries.Visible.Count == 0 && !extension && !geometry)
                continue;
            found = true;
            ImGui.PushID(section);
            if (section != "Profiles") {
                using var font = SettingsTheme.Font(14, ChromeFontRole.Title);
                ImGui.TextUnformatted(SectionLabel(section));
            }
            if (section == "Filters")
                DrawFiltersIntro(config, scale);
            ImGui.Spacing();
            if (section == "Markers" && MarkerOptionsMatch(Search) && drawExtension is not null)
                changed |= drawExtension("Marker options", Search);
            foreach (var group in entries.Visible)
                changed |= DrawGroup(config, group, true, scale);
            if (geometry)
                SettingsTheme.Helper("Clear search and open Advanced > Resets for window size and position.");
            if (extension && drawExtension is not null)
                changed |= drawExtension(section, Search);
            ImGui.Spacing();
            ImGui.PopID();
        }
        return changed;
    }

    private bool DrawTabPage(SystemConfig config, int tab, Func<string, string, bool>? drawExtension,
        bool pageInput, float scale) {
        PrepareTab(config, tab);
        var changed = false;
        using var tabId = ImRaii.PushId(tab);
        var sub = EffectiveSubTab(tab);
        var visible = shownSubTabs.AsSpan(0, shownSubTabCount);
        if (SubTabs[tab].Length > 0 && shownSubTabCount > 1) {
            var next = DrawNavigation("##subtabs", SubTabs[tab], sub, ref lastSubTabs[tab], visible, out var activated);
            if (activated || next != sub) {
                DisarmReset();
                chosenSubTab[tab] = sub = next;
            }
        }
        var shown = UiMotion.Page("##settings-subpage", sub, out var alpha, out var interactive);
        if (!visible.Contains(shown)) {
            alpha = 1;
            interactive = true;
        }
        else
            sub = shown;
        using var transition = PageMotion(alpha, scale);
        using var disabled = ImRaii.Disabled(!interactive);
        ImGui.Spacing();
        if (shownSubTabCount == 0)
            SettingsTheme.Helper("No settings are available on this page.");
        if (tab == MapTab && sub == Sub.Filters)
            DrawFiltersIntro(config, scale);
        if (tab == MapTab && sub == Sub.Markers && ExtensionMatches(config, "Markers", "") && drawExtension is not null)
            changed |= drawExtension("Marker options", "");
        foreach (var section in TabSections[tab]) {
            foreach (var group in catalogue[section].Visible)
                if (group.Tab == tab && group.Sub == sub)
                    changed |= DrawGroup(config, group, false, scale);
        }
        if (tab == AdvancedTab && tab == SelectedTab && pageInput && interactive)
            changed |= DrawResets(config, scale);
        if (tab == AdvancedTab)
            DrawLicenceNotice();
        if (tab == MapTab && sub == Sub.QuestTools && ExtensionMatches(config, "Modules / tools", "")
            && drawExtension is not null)
            changed |= drawExtension("Modules / tools", "");
        ImGui.Spacing();
        return changed;
    }

    private static void DrawLicenceNotice() {
        ImGui.Spacing();
        using (SettingsTheme.Font(12)) {
            ImGui.PushTextWrapPos(0);
            ImGui.TextColored(AtlasTheme.Secondary, "Atlas14 is free software under the GNU Affero General Public "
                + "License v3 or later, with no warranty. Source, credits and licences are in its repository.");
            ImGui.PopTextWrapPos();
        }
    }

    private static UiMotion.VisualScope PageMotion(float alpha, float scale) =>
        new(ImGui.GetWindowDrawList(), ImGui.GetWindowPos(), alpha,
            UiMotion.Full ? new Vector2((1 - alpha) * 6 * scale, 0) : Vector2.Zero);

    internal void DisarmReset() => FamilyInput.CancelReset();

    private static void DrawFiltersIntro(SystemConfig config, float scale) {
        bool open;
        using (SettingsTheme.Font(18, ChromeFontRole.Title))
            open = ImGui.TreeNode("How filters work");
        if (open) {
            using var body = SettingsTheme.Font(16);
            ImGui.TextWrapped("Each filter button stands for one kind of marker.");
            ImGui.TextWrapped("Click: hide or show it. Shift-click: show only it. Ctrl-click or Alt-click: focus on it "
                + "(the others are dimmed). Right-click: highlight or dim it.");
            if (config.PeekKey != MarkerPeekKey.None)
                ImGui.TextWrapped($"Hold {config.PeekKey} to see every marker for a moment.");
            ImGui.TextWrapped("Quests, FATEs, your flag and other important markers stay on the map until you hide "
                + "their filter.");
            ImGui.TextWrapped("Filter changes last until you pick another preset.");
            ImGui.TreePop();
        }
    }

    private bool DrawGroup(SystemConfig config, EntryGroup group, bool searching, float scale) {
        group.PrepareRows(config, searching);
        var rows = group.Rows;
        if (rows.Count == 0 && group.VisiblePresets.Count == 0 && group.VisibleMultis.Count == 0)
            return false;
        if (searching)
            ImGui.SetNextItemOpen(true, ImGuiCond.Always);
        if (!SectionHeader.Settings(group.HeaderId, GroupLabel(group.Key), GroupIcon(group.Key),
            ExpandedByDefault(group.Key), scale))
            return false;
        var changed = DrawEntryRows(config, rows, group.PrimaryId, presets: group.VisiblePresets,
            multiSelects: group.VisibleMultis);

        ImGui.Spacing();
        return changed;
    }

    private int? lastTab;
    private readonly int?[] lastSubTabs = new int?[Tabs.Length];

    // SetSelected takes effect on the next frame. The old visible item isn't a new choice.
    private static int ResolveTab(int selected, bool requesting, int visible, int pressed) =>
        pressed >= 0 ? pressed : requesting || visible < 0 ? selected : visible;

    private static bool TabPressed() => ImGui.IsItemClicked() || (ImGui.IsWindowFocused()
        && ImGui.IsItemVisible() && ImGui.IsItemFocused() &&
        (ImGui.IsKeyPressed(ImGuiKey.Enter, false) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter, false)
            || ImGui.IsKeyPressed(ImGuiKey.Space, false)));

    private static int DrawNavigation(string id, string[] names, int selected, ref int? previous,
        ReadOnlySpan<int> indices, out bool activated) {
        activated = false;
        using var bar = ImRaii.TabBar(id, ImGuiTabBarFlags.FittingPolicyScroll);
        if (!bar)
            return selected;
        var requesting = previous != selected;
        var visible = -1;
        var pressed = -1;
        for (var i = 0; i < (indices.IsEmpty ? names.Length : indices.Length); i++) {
            var index = indices.IsEmpty ? i : indices[i];
            var flags = requesting && index == selected ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
            if (ImGui.BeginTabItem(names[index], flags)) {
                visible = index;
                ImGui.EndTabItem();
            }
            if (TabPressed())
                pressed = index;
        }
        activated = pressed >= 0;
        var next = ResolveTab(selected, requesting, visible, pressed);
        previous = pressed >= 0 && pressed != selected ? null : next;
        return next;
    }

}