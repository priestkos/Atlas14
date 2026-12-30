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
var essentials = Source("SettingsLayout.Essentials.cs");
Check(!new[] { "Features", "Manage profiles", "TravelActions", "QuestLog", "quest-log-opens", "SettingsPalette", "MapCircle" }
    .Any(essentials.Contains), "Essentials omits feature shortcuts and retired settings");
Check(layout.OpenSetting("FeatherWidth", config), "Return to Appearance");
var refused = new SystemConfig { TravelActions = false, PaletteTeleportButton = false, AetheryteChips = false,
    UseAethernetWindow = false, LifestreamButtons = false };
SettingsLayout.ResetPage(refused, SettingsLayout.MapTab, Array.IndexOf(SettingsLayout.SubTabs[SettingsLayout.MapTab], "Places"));
SettingsLayout.Reset(refused, "Map");
Check(!refused.TravelActions && !refused.PaletteTeleportButton && !refused.AetheryteChips && !refused.UseAethernetWindow,
    "Neither Places nor Map reset grants refused travel permissions");
Check(!refused.LifestreamButtons, "Map reset keeps Lifestream buttons disabled");
SettingsLayout.Reset(refused, "Tweaks");
Check(!refused.TravelActions && !refused.AetheryteChips, "Tweak reset respects refused permissions");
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
    var fade = SettingsLayout.Presets.Single(p => p.Id == "map-fade");
    var c = new SystemConfig { FadeMode = FadeMode.WhenMoving, FadePercent = .42f, GhostOpacity = .64f,
        GhostRestoreDelay = .9f };
    Check(fade.Current(c) == SettingsPreset.Custom && commit(c, fade, 1) && c.FadePercent == .42f
        && c.FadeMode == FadeMode.WhenUnFocused && !c.GhostMode, "Dim preserves custom opacity");
    c.FadePercent = .53f;
    Check(fade.Current(c) == 1 && !commit(c, fade, 1) && c.FadePercent == .53f, "Adjusting dim keeps Dim selected");
    Check(commit(c, fade, 2) && c.GhostMode && c.FadeMode == 0 && c.GhostOpacity == .64f
        && c.GhostRestoreDelay == .9f, "Click-through clears dim and preserves opacity and delay");
    c.GhostOpacity = .28f;
    Check(fade.Current(c) == 2 && !commit(c, fade, 2), "Adjusting moving opacity keeps Click-through selected");
    c.FadeMode = FadeMode.WhenFocused;
    Check(fade.Current(c) == SettingsPreset.Custom && commit(c, fade, 2) && c.FadeMode == 0,
        "Reapplying Click-through repairs mixed saved modes");
    Check(commit(c, fade, 0) && !c.GhostMode && c.FadeMode == 0 && c.GhostOpacity == .28f && c.FadePercent == .53f,
        "Solid clears both modes without resetting intensity");
    var editor = typeof(SettingsLayout).GetMethod("FadeEditor", BindingFlags.Static | BindingFlags.NonPublic)!
        .CreateDelegate<Func<SystemConfig, SettingsEntry?>>();
    var set = typeof(SettingsEntry).GetMethod("SetFromEditor", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<SettingsEntry, SystemConfig, object>>();
    Check(editor(c) is null, "No opacity editor for Solid");
    set(SettingsLayout.Entries.Single(e => e.Path == "FadeMode"), c, FadeMode.WhenMoving);
    Check(editor(c)?.Path == "FadePercent" && fade.Current(c) == SettingsPreset.Custom, "Custom triggers use Dim opacity");
    set(SettingsLayout.Entries.Single(e => e.Path == "GhostMode"), c, true);
    Check(editor(c)?.Path == "GhostOpacity" && c.FadeMode == 0 && fade.Current(c) == 2,
        "Manual click-through switches the active editor and clears old fade triggers");
    set(SettingsLayout.Entries.Single(e => e.Path == "FadeMode"), c, FadeMode.WhenUnFocused);
    Check(!c.GhostMode && fade.Current(c) == 1 && editor(c)?.Path == "FadePercent",
        "Choosing fade triggers manually leaves click-through");
    var visibility = SettingsLayout.Presets.Single(p => p.Id == "controls-visibility");
    c.ShowToolbarOnHover = true;
    c.AlwaysShowToolbar = false;
    visibility.Apply(c, 0);
    Check(!c.PinChrome && !c.AutoHideChrome && c.ShowToolbarOnHover && !c.AlwaysShowToolbar
        && visibility.ChoiceLabels[0] != "Always shown", "Toolbar rules can mean hover only");
    visibility.Apply(c, 2);
    Check(c.PinChrome && !c.AutoHideChrome && visibility.Tooltip.Contains("drag"), "Pin bypasses toolbar rules during drag");
    var preset = SettingsLayout.Presets.Single(p => p.Id == "motion");
    preset.Apply(c, 1);
    Check(!c.Motion.PlayerTrail && !c.Motion.PanInertia && c.Motion.ZoneSlidePixels == 0 && c.AnimationSpeed == .75f
        && preset.Tooltip.Contains("trail"), "Calm keeps animations but removes trail, glide and slide");
    preset.Apply(c, 2);
    Check(c.Motion.PlayerTrail && c.Motion.PanInertia && c.Motion.ZoneSlidePixels == 8 && c.AnimationSpeed == 1,
        "Full restores trail, glide, zone slide and normal speed");
    config.AnimationSpeed = .77f;
    Check(preset.Current(config) == SettingsPreset.Custom && !commit(config, preset, -1)
        && !commit(config, preset, preset.ChoiceCount) && config.AnimationSpeed == .77f,
        "Passive or invalid selection leaves custom motion unchanged");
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
var tweaks = Source("SettingsLayout.Tweaks.cs");
var chrome = Source("SettingsLayout.Chrome.cs");
Check(atlas.Contains("ImRaii.TabBar(") && atlas.Contains("ImGui.BeginTabItem(") && !atlas.Contains("TextTab(")
    && atlas.Contains("UiMotion.Page(") && atlas.Contains("UiMotion.Scroll()"), "Native pages retain motion and scroll");
Check(!chrome.Contains("BeginTable(") && !tweaks.Contains("BeginTable(") && tweaks.Contains("DrawSwitch(")
    && !tweaks.Contains("TweakEllipsis"), "Flat settings and tweak switches with unabridged help");
Check(Source("SettingsLayout.cs").Contains("ActionButton.Draw("), "Tool actions use family controls");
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
foreach (var query in new[] { "FATEs", "Quests", "Recent flags to keep", "FATE list", "Quest list", "Flag history", "flag history limit" })
    Check(SettingsLayout.ExtensionMatches(config, "Modules / tools", query), $"Find tool: {query}");
foreach (var query in new[] { "FATE history", "quest limit", "FATE flags" })
    Check(!SettingsLayout.ExtensionMatches(config, "Modules / tools", query), $"No mixed tool match: {query}");
Check(!atlas.Contains("Show advanced") && !atlas.Contains("Marker declutter settings")
    && typeof(SystemConfig).GetField("ShowAdvancedSettings") == null, "No advanced switch or View shortcut");
Check(!essentials.Contains("FollowPlayer") && new[] { "FollowPlayer", "FollowOnOpen", "CenterOnOpen",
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
Check(new[] { "ZoomSpeed", "FollowReturnIdleSeconds", "QuestSpotlight", "SpotlightDim", "SpotlightPulse",
    "SpotlightSeconds", "SpotlightGuideLine", "SpotlightHideOthers" }.All(rows.Contains)
    && Rows("Advanced").Contains("DebugMode"), "Fine controls appear without search");
state.FollowReturnToPlayer = false;
state.PinChrome = true;
Check(!Rows("Map").Contains("FollowReturnIdleSeconds") && !Rows("Chrome & motion").Contains("AlwaysShowToolbar"),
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
var target = typeof(SettingsLayout).Assembly.GetType("Atlas14.Windows.FamilyInput", true)!.GetField("resetTarget", helper)!;
var pageKey = typeof(SettingsLayout).GetMethod("PageResetKey", helper)!.CreateDelegate<Func<int, int, string>>();
var sectionKey = typeof(SettingsLayout).GetMethod("SectionResetKey", helper)!.CreateDelegate<Func<string, string>>();
var map = pageKey(SettingsLayout.MapTab, 0);
var markers = pageKey(SettingsLayout.MapTab, Array.IndexOf(SettingsLayout.SubTabs[SettingsLayout.MapTab], "Markers"));
Check(new[] { map, markers, sectionKey("Map"), sectionKey("Markers") }.Distinct().Count() == 4,
    "Page and search reset targets are distinct");
void Interrupted(string name, Action change) {
    target.SetValue(null, 42u);
    change();
    Check((uint)target.GetValue(null)! == 0, name);
}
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