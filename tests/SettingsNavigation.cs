// dotnet run --file tests/SettingsNavigation.cs -c Debug
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Reflection;
using Atlas14.Data;
using Atlas14.Windows;

var dev = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (context, name) => {
    var file = Path.Combine(dev, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
var failures = 0;
void Check(bool ok, string name) {
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {name}");
    if (!ok) failures++;
}
var layout = new SettingsLayout { Search = "zoom" };
var config = new SystemConfig { TravelActions = false };
Check(layout.OpenSetting("FeatherWidth", config) && layout.SelectedTab == SettingsLayout.AppearanceTab
    && layout.Search == "", "Appearance links clear search");
Check(SettingsLayout.SubTabs[SettingsLayout.AppearanceTab].Length == 0,
    "One Appearance page exposes all applicable controls");
Check(new[] { "AccentColor", "FlatCornerRadius", "FeatherWidth", "MapColour.HueShift", "MapColour.Highlight" }
    .All(path => layout.OpenSetting(path, config) && layout.SelectedTab == SettingsLayout.AppearanceTab),
    "Look, frame and colour share one page");
Check(SettingsLayout.Entries.Where(e => e.Section == "Appearance").Select(e => e.Group).Distinct()
    .SequenceEqual(new[] { "Style", "Frame", "Map recolour" })
    && SettingsLayout.Entries.Single(e => e.Path == "FeatherWidth").Group == "Frame",
    "Frame contains both corners and feather before map colour");
Check(layout.OpenSetting("Profiles", config) && SettingsLayout.Tabs[layout.SelectedTab] == "Profiles"
    && layout.OpenSetting("TravelActions", config) && layout.SelectedTab == SettingsLayout.MapTab
    && !config.TravelActions, "Profiles have a page and finding travel does not grant consent");
Check(new[] { "MapCircle", "SettingsPalette", "SettingsFont", "FramePreset", "NeutralFrame", "QuestLogReplaceJournal",
    "QuestLogOpenWithMap", "QuestLogPinned", "QuestLogKeepOpenOnShow" }.All(path => !layout.OpenSetting(path, config))
    && !SettingsLayout.Presets.Any(p => p.Id is "quest-log-opens" or "frame-effects"), "Retired controls cannot appear in search");
Check(SettingsLayout.Tabs.SequenceEqual(new[] { "Appearance", "Map", "Controls", "Advanced", "Changelog", "Profiles" })
    && new SettingsLayout().SelectedTab == SettingsLayout.AppearanceTab && !SettingsLayout.Sections.Contains("Tweaks"),
    "Start on Appearance without duplicate pages");
Check(!SettingsLayout.Presets.Any(p => p.Id is "map-fade" or "motion"),
    "No bundled fade or motion choices");
foreach (var tweak in Atlas14.Rendering.TweakCatalog.All.Where(t => !t.Locked))
    Check(layout.OpenSetting(tweak.ConfigPath, config) && SettingsLayout.Breadcrumb(tweak.ConfigPath) != null,
        $"Editable tweak has a home: {tweak.ConfigPath}");
Check(!layout.OpenSetting("PvpMapOnly", config) && layout.OpenSetting("SetFlagOnFateClick", config)
    && layout.SelectedTab == SettingsLayout.MapTab && !config.SetFlagOnFateClick
    && layout.OpenSetting("ShowWhatsNew", config) && layout.SelectedTab == SettingsLayout.AdvancedTab,
    "PvP remains locked, FATE flag and update notices have dedicated homes");
Check(layout.OpenSetting("FeatherWidth", config), "Return to Appearance");
var refused = new SystemConfig { TravelActions = false, PaletteTeleportButton = false, AetheryteChips = false,
    UseAethernetWindow = false, LifestreamButtons = false };
SettingsLayout.ResetPage(refused, SettingsLayout.MapTab, Array.IndexOf(SettingsLayout.SubTabs[SettingsLayout.MapTab], "Places"));
SettingsLayout.Reset(refused, "Map");
Check(!refused.TravelActions && !refused.PaletteTeleportButton && !refused.AetheryteChips && !refused.UseAethernetWindow,
    "Neither Places nor Map reset grants refused travel permissions");
Check(!refused.LifestreamButtons, "Map reset keeps Lifestream buttons disabled");
var method = typeof(SettingsLayout).GetMethod("ResolveTab", BindingFlags.Static | BindingFlags.NonPublic);
Check(method != null, "Native navigation reconciles deferred selection");
if (method != null) {
    var resolve = method.CreateDelegate<Func<int, bool, int, int, int>>();
    Check(resolve(3, true, 0, -1) == 3, "Old visible tab cannot cancel deep link");
    Check(resolve(3, false, -1, -1) == 3, "No visible tab on first frame retains page");
    Check(resolve(3, false, 2, -1) == 2, "Native keyboard or scroll selection updates page");
    Check(resolve(3, false, 3, 1) == 1, "Explicit activation wins over stale visible tab");
}
var apply = typeof(SettingsLayout).GetMethod("ApplyPresetChoice", BindingFlags.Static | BindingFlags.NonPublic);
Check(apply != null, "Preset writes require explicit activation");
if (apply != null) {
    var commit = apply.CreateDelegate<Func<SystemConfig, SettingsPreset, int, bool>>();
    var c = new SystemConfig { FadeMode = 0, GhostMode = false, FadePercent = .42f, GhostOpacity = .64f,
        GhostRestoreDelay = .9f };
    SettingsEntry? editor(SystemConfig current) => SettingsLayout.Entries.SingleOrDefault(e =>
        (e.Path is "FadePercent" or "GhostOpacity") && e.Visible(current) && e.Enabled(current));
    var set = typeof(SettingsEntry).GetMethod("SetFromEditor", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<SettingsEntry, SystemConfig, object>>();
    void Edit(string path, object value) => set(SettingsLayout.Entries.Single(e => e.Path == path), c, value);
    Check(editor(c) is null, "No active opacity editor with both modes off");
    Edit("FadeMode", FadeMode.WhenMoving);
    Check(editor(c)?.Path == "FadePercent", "Fade triggers use the fade opacity");
    Edit("FadePercent", .53f);
    Edit("GhostMode", true);
    Check(editor(c)?.Path == "GhostOpacity" && c.FadeMode == 0 && c.GhostOpacity == .64f && c.GhostRestoreDelay == .9f,
        "Click-through clears fade triggers and retains moving opacity and delay");
    Edit("GhostOpacity", .28f);
    Edit("FadeMode", FadeMode.WhenUnFocused);
    Check(!c.GhostMode && editor(c)?.Path == "FadePercent" && c.FadePercent == .53f && c.GhostOpacity == .28f,
        "Choosing a fade trigger clears click-through without losing either opacity");
    Check(!SettingsLayout.Presets.Any(p => p.Id == "controls-visibility") && new SettingsLayout().OpenSetting("AutoHideChrome", c), "Auto-hide switch replaces toolbar modes");
    Edit("AnimationSpeed", .77f);
    Edit("Motion.PlayerTrail", true);
    Edit("InterfaceAnimations", Atlas14.Rendering.InterfaceAnimationMode.Off);
    Check(c.AnimationSpeed == .77f && c.Motion.PlayerTrail, "Disabling animations preserves motion preferences");
    var preset = SettingsLayout.Presets.Single(p => p.Id == "map-labels");
    config.LargeAreaTextOpacity = .77f;
    Check(preset.Current(config) == SettingsPreset.Custom && !commit(config, preset, -1)
        && !commit(config, preset, preset.ChoiceCount) && config.LargeAreaTextOpacity == .77f,
        "Passive or invalid selection leaves custom labels unchanged");
    Check(commit(config, preset, 0) && preset.Current(config) == 0 && !commit(config, preset, 0),
        "Apply exactly once on a changed choice");
}
var inline = typeof(SettingsLayout).GetMethod("FitsInline", BindingFlags.Static | BindingFlags.NonPublic);
Check(inline != null, "Rows reflow using measured label and control widths");
if (inline != null) {
    var fits = inline.CreateDelegate<Func<float, float, float, float, bool>>();
    Check(fits(280, 100, 172, 8) && !fits(279, 100, 172, 8) && !fits(280, 120, 172, 8),
        "Preserve spacing at the exact wrap boundary and after font growth");
}
string Source(string file, [System.Runtime.CompilerServices.CallerFilePath] string path = "") =>
    File.ReadAllText(Path.Combine(Path.GetDirectoryName(path)!, "..", "Atlas14", "Windows", file));
var atlas = Source("SettingsLayout.Atlas.cs");
var chrome = Source("SettingsLayout.Chrome.cs");
Check(atlas.Contains("ImRaii.TabBar(") && atlas.Contains("ImGui.BeginTabItem(") && !atlas.Contains("TextTab(")
    && atlas.Contains("UiMotion.Page(\"##settings-page\"") && atlas.Contains("UiMotion.Page(\"##settings-subpage\"")
    && atlas.Contains("UiMotion.Scroll()"), "Native tabs and subtabs retain motion and scroll");
Check(!chrome.Contains("BeginTable(") && chrome.Contains("DrawSwitch(") && !atlas.Contains("DrawTweaks(")
    && !atlas.Contains("DrawEssentials("), "Flat settings without duplicate render paths");
CheckSearch();
void CheckSearch() {
    var searchFace = Atlas14.Rendering.FieldFaces.Settings;
    Check(searchFace.Padding is { Y: <= 5 } && searchFace.ClearSize <= 28, "Thin settings search and clear target");
}
var cache = Activator.CreateInstance(typeof(SettingsLayout).Assembly.GetType("Atlas14.Rendering.CoordinateTextCache", true)!)!;
string Format(System.Numerics.Vector2? point) => (string)cache.GetType().GetMethod("Format")!.Invoke(cache, [point])!;
Check(Format(new(6.5f, 12.1f)) == "6.5/12.1" && Format(null) == "--.-/--.-" && Format(new(-1, 99)) == "-1.0/99.0",
    "Compact coordinates retain precision, signs and missing state");
var choices = Source("SettingsLayout.Presets.cs");
Check(choices.Contains("SecondaryControls.Width(") && choices.Contains("inline: i > 0")
    && choices.Contains("current == i ? MaterialButton.Filled : MaterialButton.Outlined") && !choices.Contains("TabPressed("),
    "Preset buttons wrap by measured width and indicate the current choice without tab activation");
layout.Search = "markers";
Check(!layout.OpenSetting("not-a-setting", config) && layout.Search == "markers"
    && layout.SelectedTab == SettingsLayout.AppearanceTab, "Invalid deep link leaves search and page alone");
Check(layout.OpenSection("Map", "Quest Log") && layout.SelectedTab == SettingsLayout.MapTab
    && layout.Search.Length == 0, "Section navigation clears the filter");
var subs = (int[])typeof(SettingsLayout).GetField("chosenSubTab", BindingFlags.Instance | BindingFlags.NonPublic)!
    .GetValue(layout)!;
layout.SelectTab(SettingsLayout.AppearanceTab);
layout.SelectTab(SettingsLayout.MapTab);
Check(SettingsLayout.SubTabs[layout.SelectedTab][subs[layout.SelectedTab]] == "Quest log & tools",
    "Page round trip retains the selected subtab");
foreach (var query in new[] { "FATEs", "Quests", "FATE list", "Quest list" })
    Check(!SettingsLayout.ExtensionMatches(config, "Modules / tools", query), $"Map-only action: {query}");
var mapMenu = File.ReadAllText("Atlas14/Rendering/MapToolbarDrawing.Menu.cs");
var toolbar = File.ReadAllText("Atlas14/Classes/MapWindowComponents/MapToolbar.cs");
var segmented = File.ReadAllText("Atlas14/Rendering/MapToolbarDrawing.Segmented.cs");
Check(!segmented.Contains("fullBand", StringComparison.OrdinalIgnoreCase), "Toolbar has no full-width layout branch");
Check(!Source("ConfigurationWindow.cs").Contains("OpenTool(") && mapMenu.Contains("RowFaces.Navigation"),
    "Tool actions use family map menu rows instead of Settings buttons");
Check(segmented.Contains("tonal: true") && segmented.Contains("active ? context.Config.AccentColor"),
    "Tonal toolbar buttons retain the configured active accent");
var barType = typeof(Atlas14.Rendering.MapToolbarDrawing);
var slot = barType.GetMethod("ButtonIndex", BindingFlags.NonPublic | BindingFlags.Static);
var ids = (string[])barType.GetField("ButtonIds", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
var countFor = barType.GetMethod("ButtonCount", BindingFlags.NonPublic | BindingFlags.Static);
foreach (var (width, corners, expectedCount) in new[] { (400, 1, 3), (400, 2, 2), (320, 2, 1) }) {
    const float scale = 1.6f;
    var available = width - 2 * MathF.Ceiling(Atlas14.Rendering.AtlasTheme.Inset * scale)
        - corners * (Atlas14.Rendering.AtlasTheme.ToolbarHeight + Atlas14.Rendering.AtlasTheme.Gap) * scale;
    Check(countFor != null && (int)countFor.Invoke(null, [available, scale, true, 0f])! == expectedCount,
        $"Width {width} at 1.6x with {corners} corner controls uses {expectedCount} toolbar slots");
}
foreach (var expected in new[] { "Lens", "Search Lens", "Search Lens Close", "Search Lens Filters Follow Locate Settings Close" }) {
    var names = expected.Split(' ');
    Check(slot != null && Enumerable.Range(0, names.Length).Select(i => ids[(int)slot.Invoke(null, [names.Length, i])!])
        .SequenceEqual(names.Select(name => "##atlas-" + name)), $"Toolbar slots: {expected}");
}
Check(segmented.Contains("ButtonIndex(count, index)") && segmented.Contains("ImGui.OpenPopup(MapMenu)")
    && segmented.Contains("DrawMapMenu(activate, count)") && segmented.Contains("drawLayersContextMenu();"),
    "Lens opens the map menu and retains the layers popup in the toolbar child");
foreach (var (label, action, threshold) in new[] { ("Search places", "Search", "count == 1"),
    ("Settings", "Settings", "count < FullButtonCount"), ("Close map", "Close", "count < 3") })
    Check(mapMenu.Contains($"{threshold} && NavigationItem(\"{label}\"") && mapMenu.Contains($"selected = ToolbarAction.{action};")
        && toolbar.Contains($"case ToolbarAction.{action}:"), $"Compact menu restores {label} when its button is absent");
Check(mapMenu.Contains("if (popup.Interactive && selected.HasValue)")
    && mapMenu.IndexOf("finally { popup.Dispose(); }", StringComparison.Ordinal) is var disposed && disposed >= 0
    && mapMenu.IndexOf("activate(action);", StringComparison.Ordinal) > disposed,
    "Overflow and layers dispatch after the interactive menu closes");
foreach (var (label, action) in new[] { ("FATEs", "Fates"), ("Quests", "Quests"), ("Flag history", "FlagHistory") })
    Check(mapMenu.Contains($"NavigationItem(\"{label}\"") && mapMenu.Contains($"ToolbarAction.{action}")
        && toolbar.Contains($"case ToolbarAction.{action}:"), $"Map menu dispatches {label}");
foreach (var query in new[] { "Recent flags to keep", "Flag history", "flag history limit" })
    Check(SettingsLayout.ExtensionMatches(config, "Modules / tools", query), $"Find tool: {query}");
foreach (var query in new[] { "FATE history", "quest limit", "FATE flags" })
    Check(!SettingsLayout.ExtensionMatches(config, "Modules / tools", query), $"No mixed tool match: {query}");
Check(!atlas.Contains("Show advanced") && !atlas.Contains("Marker declutter settings")
    && typeof(SystemConfig).GetField("ShowAdvancedSettings") == null, "No advanced switch or View shortcut");
Check(new[] { "FollowPlayer", "FollowOnOpen", "CenterOnOpen",
    "ZoomLocked", "ZoomSpeed", "UseLinearZoom" }.All(path => SettingsLayout.Entries.Single(e => e.Path == path).Group == "Viewport"
        && SettingsLayout.Breadcrumb(path)!.StartsWith("Map > View > ")), "View groups follow, opening and zoom outside Essentials");
Check(!SettingsLayout.Presets.Any(p => p.Id is "map-open" or "follow-return" or "spotlight")
    && SettingsLayout.Entries.Single(e => e.Path == "FollowReturnTrigger").Label == "Go back to you",
    "Individual controls replace open, return and spotlight presets");
string Help(string path) => SettingsLayout.Entries.Single(e => e.Path == path).Tooltip ?? "";
Check(Help("ClampToMap").Contains("zoom") && Help("ClampToMap").Contains("pan")
    && Help("UseAethernetWindow").Contains("game") && Help("UseAethernetWindow").Contains("destination"),
    "View limits and the alternative destination window are explained");
var page = new SettingsLayout();
var state = new SystemConfig { FollowReturnToPlayer = true, FollowReturnTrigger = Atlas14.Rendering.FollowReturnTrigger.AfterIdle };
string[] Rows(string section) {
    var catalogue = typeof(SettingsLayout).GetMethod("VisibleCatalogue", BindingFlags.Instance | BindingFlags.NonPublic)!
        .Invoke(page, [state, section])!;
    var groups = (System.Collections.IEnumerable)catalogue.GetType().GetField("Visible")!.GetValue(catalogue)!;
    var result = new List<string>();
    foreach (object group in groups) {
        group.GetType().GetMethod("PrepareRows")!.Invoke(group, [state, false]);
        result.AddRange(((List<SettingsEntry>)group.GetType().GetField("Rows")!.GetValue(group)!).Select(e => e.Path));
    }
    return result.ToArray();
}
var rows = Rows("Map");
var controls = Rows("Chrome & motion");
Check(new[] { "GhostMode", "FadeMode", "InterfaceAnimations", "AnimationSpeed", "Motion.PlayerTrail", "Motion.PanInertia",
    "Motion.ZoneTransition", "IconSize" }.All(path => controls.Count(row => row == path) == 1),
    "Direct controls appear once without search");
var windowRows = Rows("Advanced");
Check(new[] { "Move window with", "Hide the map when" }.All(q => SettingsLayout.Find(state, "Advanced", q).Length == 3)
    && SettingsLayout.Find(state, "Advanced", "game UI hidden").SingleOrDefault()?.Path == "HideWithGameGui",
    "Retired dropdown terms find the direct switches");
Check(SettingsLayout.Find(state, "Map", "fate-flag").Any(e => e.Path == "SetFlagOnFateClick")
    && SettingsLayout.Find(state, "Advanced", "whats-new").Any(e => e.Path == "ShowWhatsNew"),
    "Existing tweak search terms work in global search");
Check(!ProfileCodec.Portable.Any(e => e.Path is "SetFlagOnFateClick" or "ShowWhatsNew"),
    "Moving switches does not make them writable by old profiles");
Check(SettingsLayout.MultiSelects.All(m => m.Id is not ("move-window" or "hide-map"))
    && new[] { "HideWithGameGui", "HideBetweenAreas", "HideInCombat", "MoveHandle", "AltDragMovesWindow", "EnableShiftDragMove" }
        .All(p => windowRows.Count(row => row == p) == 1 && SettingsLayout.Breadcrumb(p)!.StartsWith("Controls > Window > ")
            && SettingsLayout.Find(state, "Advanced", "Map Window behaviour").Any(e => e.Path == p)),
    "Six direct, searchable window switches replace the two dropdowns");
Check(Rows("Map").Contains("SetFlagOnFateClick") && windowRows.Contains("ShowWhatsNew"),
    "Unique tweak rows are visible without search");
Check(new[] { "ZoomSpeed", "FollowReturnIdleSeconds", "QuestSpotlight", "SpotlightDim", "SpotlightPulse",
    "SpotlightSeconds", "SpotlightGuideLine", "SpotlightHideOthers" }.All(rows.Contains)
    && Rows("Advanced").Contains("DebugMode"), "Fine controls appear without search");
state.FollowReturnToPlayer = false;
state.AutoHideChrome = false;
Check(!Rows("Map").Contains("FollowReturnIdleSeconds") && !Rows("Chrome & motion").Contains("ChromeIdleDelay"),
    "Row and group dependencies still apply");
var labels = SettingsLayout.Presets.Single(p => p.Id == "map-labels");
var saved = new SystemConfig { ShowTextLabels = true, LargeAreaTextOpacity = .15f, SmallAreaTextOpacity = .7f,
    HideOverlappingLabels = true };
Check(labels.ChoiceLabels.SequenceEqual(new[] { "Off", "Normal", "Large" }) && labels.Current(saved) == SettingsPreset.Custom
    && saved.LargeAreaTextOpacity == .15f && saved.SmallAreaTextOpacity == .7f && saved.HideOverlappingLabels,
    "Former Quiet settings remain custom without rewriting opacity or overlap");
foreach (var (name, size) in new[] { ("Normal", 1f), ("Large", 1.5f) }) {
    saved.LargeAreaTextScale = size;
    saved.SmallAreaTextScale = size / 2;
    saved.LargeAreaTextOpacity = .3f;
    saved.SmallAreaTextOpacity = 1;
    Check(labels.Current(saved) == Array.IndexOf(labels.ChoiceLabels, name), $"Saved labels still match {name}");
}
const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
const BindingFlags helper = BindingFlags.NonPublic | BindingFlags.Static;
var scheme = typeof(SettingsLayout).Assembly.GetType("Atlas14.Rendering.SettingsColours", true)!
    .GetProperty("Scheme")!.GetValue(null)!;
var navigation = Atlas14.Rendering.RowFaces.Navigation;
Check(navigation.Fit && navigation.Ink == (System.Numerics.Vector4)scheme.GetType().GetProperty("OnSurface")!.GetValue(scheme)!,
    "Map menu uses Settings ink and fits narrow rows");
Func<float, int> textSize = Atlas14.Rendering.TextDrawing.SettingsPixels;
Check(textSize(12) == 13 && textSize(14) == 16 && textSize(16) == 18 && textSize(24) == 24
    && Atlas14.Rendering.TextDrawing.PixelSize(14) == 14, "Larger Settings type within the existing atlas; map text unchanged");
double Light(System.Numerics.Vector4 c) {
    static double Linear(float v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
    return .2126 * Linear(c.X) + .7152 * Linear(c.Y) + .0722 * Linear(c.Z) + .05;
}
var blue = (System.Numerics.Vector4)typeof(SettingsLayout).GetField("ChangedBlue", helper)!.GetValue(null)!;
var contrast = new[] { "Surface", "SurfaceContainer", "SurfaceContainerHighest" }.Min(role =>
    Light(blue) / Light((System.Numerics.Vector4)scheme.GetType().GetProperty(role)!.GetValue(scheme)!));
Check(blue.Z > blue.Y && blue.Y > blue.X && contrast >= 4.5, $"Blue change mark contrast {contrast:F2}:1");
Check(Source("../Rendering/LensDrawing.cs").Contains("SettingsLayout.ChangedMark("), "Custom preset states have individual marks");
var diff = typeof(SettingsLayout).GetMethod("DiffersFromDefault", helper);
var grouped = typeof(SettingsLayout).GetMethod("AnyChanged", helper);
Check(diff != null && grouped != null, "Compare rows and grouped options with a fresh configuration");
if (diff != null && grouped != null) {
    var differs = diff.CreateDelegate<Func<SettingsEntry, object, bool>>();
    var any = grouped.CreateDelegate<Func<SystemConfig, SettingsEntry[], bool>>();
    var fresh = new SystemConfig();
    var all = SettingsLayout.Entries;
    bool Marked(string path) {
        var e = all.Single(e => e.Path == path);
        return differs(e, e.Value(fresh));
    }
    Check(!any(fresh, all) && SettingsLayout.Presets.All(p => !any(fresh, p.Covered)),
        "Fresh settings, including independent empty collections, have no marks");
    var centre = SettingsLayout.MultiSelects.Single(m => m.Id == "centre-on");
    fresh.CenterOnQuest = false;
    Check(any(fresh, centre.Covered) && Marked("CenterOnQuest") && !Marked("CenterOnFlag"),
        "Changed centre option marks its group and only that item");
    fresh.CenterOnQuest = true;
    fresh.Motion.TrailOpacity += .01f;
    Check(Marked("Motion.TrailOpacity") && !Marked("Motion.PlayerTrail") && !any(fresh, centre.Covered),
        "Trail opacity marks only its own row");
    fresh.Motion = new();
    fresh.WindowPresets.Presets.Add(new() { Slot = 1 });
    fresh.Profiles.Profiles.Add(new() { Slot = 1 });
    fresh.CustomLenses.Add(new() { Name = "Test" });
    fresh.IconOverrides[123] = new();
    Check(!Marked("IconOverrides"), "Unmodified icon records are not overrides");
    fresh.IconOverrides[123].Hide = true;
    fresh.LensCycleKey = 1;
    Check(new[] { "WindowPresets", "Profiles", "CustomLenses", "IconOverrides", "LensCycleKey" }.All(Marked),
        "Custom panels reflect their contents and key bindings");
    fresh = new();
    Check(!any(fresh, all), "A replacement configuration clears all marks");
}
Check(chrome.Contains("ChangedMark(DiffersFromDefault(") && chrome.Contains("\"!\"")
    && choices.Contains("AnyChanged(config, preset.Covered)") && Source("SettingsLayout.Multi.cs").Contains("AnyChanged(config, multi.Covered)")
    && Source("ConfigurationWindow.Markers.cs").Contains("SettingsLayout.ChangedMark(")
    && Source("SettingsIconOverrides.cs").Contains("SettingsLayout.ChangedMark(")
    && Source("SettingsEntry.cs").Contains("SettingsLayout.ChangedMark("), "Default markers reach rows, presets, multi-selects, markers and fade flags");
var windowPresets = Source("SettingsWindowPresets.cs");
Check(windowPresets.Contains("if (settings.Presets.Count > 0) {") && windowPresets.Contains("SettingsLayout.ChangedMark(")
    && windowPresets.Contains("Save current as preset"), "Only show window selectors when there is a saved position");
Check(atlas.Contains("SettingsTheme.Font(18, ChromeFontRole.Title)") && atlas.Contains("SettingsTheme.Font(16)")
    && atlas.Contains("ImGui.TextWrapped(\"Each filter"), "Filter guide uses larger title and wrapped body fonts");
var target = typeof(SettingsLayout).Assembly.GetType("Atlas14.Windows.FamilyInput", true)!.GetField("resetTarget", helper)!;
Check(!atlas.Contains("ResetButton(") && Source("SettingsLayout.Resets.cs").Contains("##reset-scope-"), "Guarded resets moved out of pages and search");
void Interrupted(string name, Action change) {
    target.SetValue(null, 42u);
    change();
    Check((uint)target.GetValue(null)! == 0, name);
}
foreach (var group in new[] { "Window behaviour", "Map Window behaviour" })
    Check(layout.OpenSection("Advanced", group) && layout.SelectedTab == SettingsLayout.ControlsTab
        && SettingsLayout.SubTabs[layout.SelectedTab][subs[layout.SelectedTab]] == "Window", $"Window link: {group}");
layout.OpenSection("Map", "Quest Log");
var original = subs[SettingsLayout.MapTab];
Interrupted("Subpage A-B-A", () => { layout.SelectTab(SettingsLayout.MapTab, 0); layout.SelectTab(SettingsLayout.MapTab, original); });
Interrupted("Tab A-B-A", () => { layout.SelectTab(SettingsLayout.AppearanceTab); layout.SelectTab(SettingsLayout.MapTab); });
Interrupted("Query A-B-A", () => { layout.Search = "map"; layout.Search = ""; });
Interrupted("Same section link", () => layout.OpenSection("Map", "Quest Log"));
layout.OpenSetting("FeatherWidth", config);
Interrupted("Same setting link", () => layout.OpenSetting("FeatherWidth", config));
var windowType = typeof(SettingsLayout).Assembly.GetType("Atlas14.Windows.ConfigurationWindow", true)!;
var window = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(windowType);
windowType.GetField("layout", hidden)!.SetValue(window, layout);
Interrupted("Window close", () => windowType.GetMethod("OnClose")!.Invoke(window, null));
layout.Search = "zoom";
target.SetValue(null, 42u);
layout.Search = "zoom";
Check((uint)target.GetValue(null)! == 42, "Unchanged search frame preserves the held gesture");
return failures;