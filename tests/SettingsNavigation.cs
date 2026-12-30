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
var config = new SystemConfig();
Check(layout.OpenSetting("RingThickness", config) && layout.SelectedTab == SettingsLayout.AppearanceTab
    && config.ShowAdvancedSettings && layout.Search == "", "Deep link reveals advanced appearance");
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
    var preset = SettingsLayout.Presets.Single(p => p.Id == "motion");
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
Check(choices.Contains("ImRaii.TabBar(") && choices.Contains("ImGui.BeginTabItem(")
    && choices.Contains("ImGui.CalcTextSize(") && !choices.Contains("AddRectFilled("),
    "Preset tabs measure for narrow windows without a selection underline");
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
var tip = (string)typeof(SettingsLayout).GetField("AdvancedTip", BindingFlags.Static | BindingFlags.NonPublic)!.GetRawConstantValue()!;
Check(!tip.Contains("always finds") && tip.Contains("depend"), "Search help explains dependencies");
const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Instance;
var guardField = typeof(SettingsLayout).GetField("resetConfirm", hidden)!;
var guard = (Atlas14.Rendering.ArmedConfirm)guardField.GetValue(layout)!;
Check(!ReferenceEquals(guard, guardField.GetValue(new SettingsLayout())), "Reset consent belongs to one window");
const BindingFlags helper = BindingFlags.NonPublic | BindingFlags.Static;
var pageKey = typeof(SettingsLayout).GetMethod("PageResetKey", helper)!.CreateDelegate<Func<int, int, string>>();
var sectionKey = typeof(SettingsLayout).GetMethod("SectionResetKey", helper)!.CreateDelegate<Func<string, string>>();
var click = guard.GetType().GetMethod("ClickAt", hidden)!.CreateDelegate<Func<string, double, bool>>(guard);
var map = pageKey(SettingsLayout.MapTab, 0);
var markers = pageKey(SettingsLayout.MapTab, Array.IndexOf(SettingsLayout.SubTabs[SettingsLayout.MapTab], "Markers"));
Check(!click(map, 0) && !click(markers, 1) && click(markers, 2) && !click(markers, 3),
    "Different subpage needs two clicks; confirmation is consumed");
Check(!click(map, 4) && !click(sectionKey("Map"), 5) && !click(sectionKey("Markers"), 6)
    && click(sectionKey("Markers"), 7), "Search resets cannot borrow a page or another section's click");
Check(!click(map, 8) && !click(map, 12) && click(map, 13), "Expired reset requires fresh consent");
void Interrupted(string name, Action change) {
    guard.Clear();
    var armed = !click(map, 1);
    change();
    Check(armed && !click(map, 2) && click(map, 3), name);
}
var original = subs[SettingsLayout.MapTab];
Interrupted("Subpage A-B-A", () => { layout.SelectTab(SettingsLayout.MapTab, 0); layout.SelectTab(SettingsLayout.MapTab, original); });
Interrupted("Tab A-B-A", () => { layout.SelectTab(SettingsLayout.AppearanceTab); layout.SelectTab(SettingsLayout.MapTab); });
Interrupted("Query A-B-A", () => { layout.Search = "map"; layout.Search = ""; });
Interrupted("Same section link", () => layout.OpenSection("Map", "Quest Log"));
layout.OpenSetting("RingThickness", config);
Interrupted("Same setting link", () => layout.OpenSetting("RingThickness", config));
var windowType = typeof(SettingsLayout).Assembly.GetType("Atlas14.Windows.ConfigurationWindow", true)!;
var window = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(windowType);
windowType.GetField("layout", hidden)!.SetValue(window, layout);
Interrupted("Window close", () => windowType.GetMethod("OnClose")!.Invoke(window, null));
guard.Clear();
layout.Search = "zoom";
var first = click(sectionKey("Map"), 1);
layout.Search = "zoom";
Check(!first && click(sectionKey("Map"), 2), "Unchanged search frame preserves confirmation");
return failures;
