using System;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {

    private bool DrawAtlas(SystemConfig config, Func<string, string, bool>? drawExtension,
        Action<string>? resetExtension) {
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
        var filterTweaks = SelectedTab == TweaksTab;
        var searchFace = filterTweaks ? FieldFaces.Tweaks : FieldFaces.Settings;
        var query = Search;
        Search = TextField.Draw("##settings-search", ref query, new(searchFace, Scale: scale)).Cleared ? "" : query;
        ImGui.Spacing();
        var available = ImGui.GetContentRegionAvail();

        var contentTab = UiMotion.Page("##settings-page", SelectedTab, out var pageAlpha, out var pageInput);
        if (UiMotion.Child("settings-content", new Vector2(0, available.Y),
            ImGuiWindowFlags.NoScrollWithMouse | (pageInput ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs))) {
            UiMotion.Scroll();
            using var pageMotion = new UiMotion.VisualScope(ImGui.GetWindowDrawList(), ImGui.GetWindowPos(), pageAlpha,
                UiMotion.Full ? new Vector2((1 - pageAlpha) * 6 * scale, 0) : Vector2.Zero);
            var searching = !string.IsNullOrWhiteSpace(Search);
            var tweaksPage = contentTab == TweaksTab;
            var changelogPage = contentTab == ChangelogTab && !searching;
            if (tweaksPage)
                changed |= DrawTweaks(config);
            if (SelectedTab == ChangelogTab && config.LastSeenTweakVersion != TweakNews.LatestVersion) {
                TweakNews.Dismiss(config);
                changed = true;
            }
            if (changelogPage)
                DrawChangelog(config);
            var found = true;
            if (tweaksPage || changelogPage) { }
            else if (searching)
                changed |= DrawSearchResults(config, drawExtension, resetExtension, scale, out found);
            else if (contentTab == EssentialsTab) {
                changed |= DrawEssentials(config, scale);
            }
            else
                changed |= DrawTabPage(config, contentTab, drawExtension, resetExtension, scale);
            if (!found)
                SettingsTheme.Helper("No settings match. Try another name.");
        }
        ImGui.EndChild();
        UiMotion.DrawTooltipTail();
        return changed;
    }

    private bool DrawSearchResults(SystemConfig config, Func<string, string, bool>? drawExtension,
        Action<string>? resetExtension, float scale, out bool found) {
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
            changed |= DrawPageHeader(config, SectionLabel(section), scale, false, SectionResetKey(section),
                $"Reset all of {SectionLabel(section)} to defaults", out var reset);
            if (reset) {
                Reset(config, section);
                resetExtension?.Invoke(section);
                changed = true;
            }
            if (section == "Filters")
                DrawFiltersIntro(config, scale);
            ImGui.Spacing();
            if (section == "Markers" && MarkerOptionsMatch(Search) && drawExtension is not null)
                changed |= drawExtension("Marker options", Search);
            foreach (var group in entries.Visible)
                changed |= DrawGroup(config, group, true, scale);
            if (geometry)
                changed |= DrawWindowGeometry(config, true, scale);
            if (extension && drawExtension is not null)
                changed |= drawExtension(section, Search);
            ImGui.Spacing();
            ImGui.PopID();
        }
        return changed;
    }

    private bool DrawTabPage(SystemConfig config, int tab, Func<string, string, bool>? drawExtension,
        Action<string>? resetExtension, float scale) {
        PrepareTab(config, tab);
        var changed = false;
        var hasSubTabs = SubTabs[tab].Length > 0;
        ImGui.PushID(tab);
        var sub = EffectiveSubTab(tab);
        var resetSub = hasSubTabs ? sub : -1;
        var resetKey = PageResetKey(tab, resetSub);
        if (lastResetPage != resetKey) {
            DisarmReset();
            lastResetPage = resetKey;
        }
        changed |= DrawPageHeader(config, Tabs[tab], scale, true, resetKey,
            hasSubTabs ? $"Reset {SubTabs[tab][sub]} to defaults" : "Reset section to defaults", out var reset);
        if (hasSubTabs) {
            ImGui.Dummy(new Vector2(0, AtlasTheme.Grid * scale));
            if (shownSubTabCount > 1) {
                var next = DrawNavigation("##subtabs", SubTabs[tab], sub, ref lastSubTabs[tab],
                    shownSubTabs.AsSpan(0, shownSubTabCount), out var activated);
                if (activated || next != sub) {
                    DisarmReset();
                    reset = false;
                    chosenSubTab[tab] = sub = next;
                }
            }
        }
        if (reset && tab == SelectedTab) {
            ResetPage(config, tab, resetSub, resetExtension);
            changed = true;
        }
        ImGui.Spacing();
        if (shownSubTabCount == 0)
            SettingsTheme.Helper("No settings are available on this page.");
        if (tab == MapTab && sub == Sub.Filters)
            DrawFiltersIntro(config, scale);
        if (tab == MapTab && sub == Sub.Markers && ExtensionMatches(config, "Markers", "") && drawExtension is not null)
            changed |= drawExtension("Marker options", "");
        foreach (var section in TabSections[tab]) {
            foreach (var group in catalogue[section].Visible)
                if (group.Tab == tab && group.Sub == sub && !IsHousekeeping(tab, group))
                    changed |= DrawGroup(config, group, false, scale);
            if (tab == AdvancedTab && section == "Advanced")
                changed |= DrawWindowGeometry(config, false, scale);
        }
        foreach (var section in TabSections[tab])
            foreach (var group in catalogue[section].Visible)
                if (group.Tab == tab && group.Sub == sub && IsHousekeeping(tab, group))
                    changed |= DrawGroup(config, group, false, scale);
        if (tab == MapTab && sub == Sub.View && ChromeControls.TextButton("Marker declutter settings", scale: scale))
            SelectTab(MapTab, Sub.Markers);
        if (tab == MapTab && sub == Sub.QuestTools && ExtensionMatches(config, "Modules / tools", "")
            && drawExtension is not null)
            changed |= drawExtension("Modules / tools", "");
        ImGui.Spacing();
        ImGui.PopID();
        return changed;
    }

    private static bool IsHousekeeping(int tab, EntryGroup group) =>
        tab == AppearanceTab && group.Key is "Profiles";

    private readonly ArmedConfirm resetConfirm = new();
    private string? lastResetPage;
    private static string PageResetKey(int tab, int sub) => $"page:{tab}:{sub}";
    private static string SectionResetKey(string section) => "section:" + section;
    internal void DisarmReset() => resetConfirm.Clear();

    private bool DrawPageHeader(SystemConfig config, string title, float scale, bool advancedToggle,
        string resetKey, string resetTip, out bool reset) {
        var changed = false;
        using (SettingsTheme.Font(14, ChromeFontRole.Title)) {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(title);
        }
        var size = ImGui.GetFrameHeight();
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        if (advancedToggle) {
            var required = SwitchWidth + ImGui.GetStyle().ItemInnerSpacing.X + ImGui.CalcTextSize(AdvancedLabel).X;
            if (ImGui.GetItemRectMax().X + gap + required + gap + size <= right)
                ImGui.SameLine();
            var shown = config.ShowAdvancedSettings;
            ImGui.BeginGroup();
            if (DrawSwitch("##show-advanced", AdvancedLabel, ref shown)) {
                DisarmReset();
                config.ShowAdvancedSettings = shown;
                changed = true;
            }
            ImGui.EndGroup();
            ChromeControls.Tooltip(AdvancedTip, scale: scale);
        }
        if (ImGui.GetItemRectMax().X + gap + size <= right)
            ImGui.SameLine();
        var armed = resetConfirm.IsArmed(resetKey);
        var resetClicked = ChromeControls.IconButton("##reset-" + resetKey, armed ? AtlasIcons.Check : AtlasIcons.Repeat,
            armed ? "Click again to confirm: " + resetTip : resetTip, new Vector2(size), scale);
        reset = resetClicked && resetConfirm.Click(resetKey);
        return changed;
    }



    private static void DrawFiltersIntro(SystemConfig config, float scale) {
        if (ImGui.TreeNode("How filters work")) {
            SettingsTheme.Helper("Each filter button stands for one kind of marker.");
            SettingsTheme.Helper("Click: hide or show it. Shift-click: show only it. Ctrl-click or Alt-click: focus on it "
                + "(the others are dimmed). Right-click: highlight or dim it.");
            SettingsTheme.Helper($"Hold {config.PeekKey} to see every marker for a moment.");
            SettingsTheme.Helper("Quests, FATEs, your flag and other important markers stay on the map until you hide "
                + "their filter.");
            SettingsTheme.Helper("Filter changes last until you pick another preset.");
            ImGui.TreePop();
        }
        if (ChromeControls.TextButton("Reset filters to the preset", new Vector2(0, 36 * scale), scale: scale))
            MapDrawContext.Current.Visibility.ResetFilters();
    }

    private bool DrawGroup(SystemConfig config, EntryGroup group, bool searching, float scale) {
        if (group.Key == "Journal replacement") {
            var journal = SettingsQuestLogJournal.Draw(config);
            ImGui.Spacing();
            return journal;
        }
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

    private const string AdvancedLabel = "Show advanced";
    private const string AdvancedTip = "Show fine-tuning settings. Search includes them even when this is off. "
        + "Some settings depend on other options being enabled.";
}
