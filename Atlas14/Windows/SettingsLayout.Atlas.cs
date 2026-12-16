using System;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
#if ATLAS14_PREVIEW
    internal string TestSearchHint = "";
    internal int TestSelectedNav = -1;
#endif

    private bool DrawAtlas(SystemConfig config, Func<string, string, bool>? drawExtension,
        Action<string>? resetExtension) {
        config.MapColour ??= new MapColourSettings();
        config.Motion ??= new MotionSettings();
        config.Markers ??= new MarkerSettings();
        var scale = SettingsTheme.Scale;
        var changed = false;
        var list = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var filterTweaks = SelectedTab == TweaksTab;
        var searchFace = filterTweaks ? FieldFaces.Tweaks : FieldFaces.Settings;
        if (TextField.Draw("##settings-search", ref Search, new(searchFace, Scale: scale)).Cleared)
            Search = "";
        ImGui.Spacing();
        var available = ImGui.GetContentRegionAvail();
        var compactNav = width < 640 * scale;
        var navWidth = (compactNav ? 44 : 168) * scale;
        var navStart = ImGui.GetCursorScreenPos();
        var searchingNav = !filterTweaks && !string.IsNullOrWhiteSpace(Search);
#if ATLAS14_PREVIEW
        TestSearchHint = searchFace.Hint;
        TestSelectedNav = -1;
        TestRows.Clear(); TestPresetChips.Clear(); TestPresetRows.Clear(); TestMultiRows.Clear(); TestMultiItems.Clear(); TestNavigation = new(navStart.X, navStart.Y, navStart.X + navWidth, navStart.Y + available.Y);
        TestSubTabs.Clear(); TestGroups.Clear(); TestShownTab = TestShownSubTab = -1; TestSearchResults = false;
#endif
        if (UiMotion.Child("settings-navigation", new Vector2(navWidth, available.Y),
            ImGuiWindowFlags.NoScrollWithMouse)) {
            UiMotion.Scroll();
            if (!compactNav)
                using (SettingsTheme.Font(12)) {
                    ImGui.TextColored(AtlasTheme.Secondary, "SETTINGS");
                }
            ImGui.Spacing();
            for (var index = 0; index < Tabs.Length; index++) {
                if (index == ChangelogTab)
                    ImGui.Separator();
                var current = !searchingNav && SelectedTab == index;
                var tab = new TabStrip(NavigationIds[index],
                    compactNav ? TabFaces.SettingsCompact : TabFaces.Settings, navWidth, scale, current);
                if (tab.Clicked) {
                    SelectedTab = index;
                    Search = "";
                }
#if ATLAS14_PREVIEW
                if (current)
                    TestSelectedNav = index;
                TestTabs[index] = new(tab.Min.X, tab.Min.Y, tab.Min.X + tab.Size.X, tab.Min.Y + tab.Size.Y);
#endif
                tab.Draw(Tabs[index], current, TabIcons[index]);
            }
        }
        ImGui.EndChild();
        list.AddLine(navStart + new Vector2(navWidth, 0), navStart + new Vector2(navWidth, available.Y),
            ImGui.GetColorU32(AtlasTheme.Border));
        ImGui.SameLine(0, 12 * scale);
#if ATLAS14_PREVIEW
        var testContent = ImGui.GetCursorScreenPos(); TestContent = new(testContent.X, testContent.Y,
            testContent.X + ImGui.GetContentRegionAvail().X, testContent.Y + available.Y);
#endif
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
#if ATLAS14_PREVIEW
                TestShownTab = EssentialsTab;
#endif
                changed |= DrawEssentials(config, scale);
            }
            else
                changed |= DrawTabPage(config, contentTab, drawExtension, resetExtension, scale);
            if (!found)
                SettingsTheme.Helper("No settings match. Try another name or change the visual style.");
        }
        ImGui.EndChild();
        UiMotion.DrawTooltipTail();
        return changed;
    }

    private bool DrawSearchResults(SystemConfig config, Func<string, string, bool>? drawExtension,
        Action<string>? resetExtension, float scale, out bool found) {
        var changed = false;
        found = false;
#if ATLAS14_PREVIEW
        TestSearchResults = true;
#endif
        foreach (var section in Sections) {
            var entries = VisibleCatalogue(config, section);
            var extension = ExtensionMatches(config, section, Search);
            var geometry = section == "Advanced" && GeometryMatches(Search);
            if (entries.Visible.Count == 0 && !extension && !geometry)
                continue;
            found = true;
            ImGui.PushID(section);
            changed |= DrawPageHeader(config, SectionLabel(section), scale, false,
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
        changed |= DrawPageHeader(config, Tabs[tab], scale, true,
            hasSubTabs ? "Reset this page to defaults" : "Reset section to defaults", out var reset);
        var sub = EffectiveSubTab(tab);
        if (hasSubTabs) {
            ImGui.Dummy(new Vector2(0, AtlasTheme.Grid * scale));
            sub = DrawSubTabStrip(tab, sub, scale);
        }
        if (reset) {
            ResetPage(config, tab, hasSubTabs ? sub : -1, resetExtension);
            changed = true;
        }
#if ATLAS14_PREVIEW
        TestShownTab = tab; TestShownSubTab = sub;
#endif
        ImGui.Spacing();
        if (shownSubTabCount == 0)
            SettingsTheme.Helper("Nothing here applies to the current visual style.");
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

    private static readonly ArmedConfirm resetConfirm = new();

    private bool DrawPageHeader(SystemConfig config, string title, float scale, bool advancedToggle,
        string resetTip, out bool reset) {
        var changed = false;
        using (SettingsTheme.Font(14, ChromeFontRole.Title)) {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(title);
        }
        var resetX = MathF.Max(ImGui.GetCursorPosX(), ImGui.GetWindowWidth() - 40 * scale);
        if (advancedToggle)
            changed |= DrawAdvancedToggle(config, resetX,
                ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + ImGui.GetScrollX(), scale);
        ImGui.SameLine(resetX);
        var resetKey = "reset:" + title;
        var armed = resetConfirm.IsArmed(resetKey);
        var resetClicked = ChromeControls.IconButton("##reset-section", armed ? AtlasIcons.Check : AtlasIcons.Repeat,
            armed ? "Click again to confirm: " + resetTip : resetTip, new Vector2(36) * scale, scale);
        reset = resetClicked && resetConfirm.Click(resetKey);
        return changed;
    }

    private static void DrawPageTitle(string title) {
        using (SettingsTheme.Font(14, ChromeFontRole.Title)) {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted(title);
        }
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
#if ATLAS14_PREVIEW
            TestGroups.Add(group.Key);
#endif
            return journal;
        }
        group.PrepareRows(config, searching);
        var rows = group.Rows;
        if (rows.Count == 0 && group.VisiblePresets.Count == 0 && group.VisibleMultis.Count == 0)
            return false;
        if (searching)
            ImGui.SetNextItemOpen(true, ImGuiCond.Always);
        var quiet = rows.Count + group.VisiblePresets.Count + group.VisibleMultis.Count <= 3;
        var open = true;
        if (quiet) {
            ImGui.Spacing();
            using var font = SettingsTheme.Font(AtlasTheme.SmallTextSize);
            ImGui.TextColored(AtlasTheme.Secondary, GroupLabel(group.Key));
        }
        else
            open = SectionHeader.Settings(group.HeaderId, GroupLabel(group.Key), GroupIcon(group.Key),
                ExpandedByDefault(group.Key), scale);
#if ATLAS14_PREVIEW
        TestGroups.Add(group.Key);
#endif
        if (!open)
            return false;
        var cardStart = ImGui.GetCursorScreenPos();
        var changed = DrawEntryRows(config, rows, group.PrimaryId, presets: group.VisiblePresets,
            multiSelects: group.VisibleMultis);
        var bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y;
        if (!quiet)
            ImGui.GetWindowDrawList().AddRect(cardStart,
            new Vector2(cardStart.X + ImGui.GetContentRegionAvail().X, bottom),
            ImGui.GetColorU32(AtlasTheme.Border), AtlasTheme.Radius.Card * scale);
        ImGui.Spacing();
        return changed;
    }

    private int DrawSubTabStrip(int tab, int selected, float scale) {
        if (shownSubTabCount < 2)
            return selected;
        var names = SubTabs[tab];
        using var font = SettingsTheme.Font(AtlasTheme.TextSize, ChromeFontRole.Chip);
        var origin = ImGui.GetCursorScreenPos();
        var gap = AtlasTheme.Grid * scale;
        var height = ChipFaces.Compact.Height * scale;
        var width = MathF.Max(1, ImGui.GetContentRegionAvail().X);
        float x = 0, y = 0;
        var result = selected;
        ImGui.PushID("subtabs");
        for (var i = 0; i < shownSubTabCount; i++) {
            var sub = shownSubTabs[i];
            var chip = MathF.Min(width, TextDrawing.Measure(names[sub]).X + ChipFaces.Compact.WidthPadding * scale);
            if (x > 0 && x + chip > width) {
                x = 0;
                y += height + gap;
            }
            ImGui.SetCursorScreenPos(origin + new Vector2(x, y));
            if (SegmentedChip.Draw(SubTabIds[sub], names[sub], sub == selected,
                new(ChipFaces.Compact, AtlasTheme.WarmAccent, new Vector2(chip, height), scale,
                    LabelCache: subTabLabels[sub]))) {
                chosenSubTab[tab] = sub;
                result = sub;
            }
#if ATLAS14_PREVIEW
            var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();
            TestSubTabs.Add((sub, new(min.X, min.Y, max.X, max.Y)));
#endif
            x += chip + gap;
        }
        ImGui.PopID();
        ImGui.SetCursorScreenPos(origin + new Vector2(0, y + height));
        ImGui.Dummy(Vector2.Zero);
        return result;
    }

    private const string AdvancedLabel = "Show advanced";
    private const string AdvancedTip = "Show every fine-tuning setting. Search always finds them, switched on or not.";
#if ATLAS14_PREVIEW
    public Vector4 TestAdvancedToggle;
#endif

    private bool DrawAdvancedToggle(SystemConfig config, float resetX, float titleEnd, float scale) {
        var full = 44 * scale + ImGui.CalcTextSize(AdvancedLabel).X;
        var labelled = resetX - 8 * scale - full >= titleEnd + 12 * scale;
        var width = labelled ? full : 36 * scale;
        var shown = config.ShowAdvancedSettings;
        ImGui.SameLine(resetX - 8 * scale - width);
        var changed = SettingsTheme.Toggle("##show-advanced", ref shown, labelled ? AdvancedLabel : null);
        if (!labelled)
            ChromeControls.Tooltip(AdvancedTip, scale: scale);
#if ATLAS14_PREVIEW
        var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();
        TestAdvancedToggle = new(min.X, min.Y, max.X, max.Y);
#endif
        if (changed)
            config.ShowAdvancedSettings = shown;
        return changed;
    }
}
