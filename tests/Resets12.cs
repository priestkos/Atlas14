#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Reflection;
using Atlas14.Data;
using Atlas14.Rendering;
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
const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
var reset = typeof(SettingsLayout).GetMethod("ResetScope", hidden);
Check(reset != null, "Named scopes are available without tab indices");
if (reset == null) return failures;
var c = new SystemConfig { TravelActions = false, AetheryteChips = false, UseAethernetWindow = false,
    PaletteTeleportButton = false, LifestreamButtons = false, TravelConfirmGil = 4321, ZoomLocked = true,
    FlatCornerRadius = 47, LockWindow = true, DebugMode = true };
var visibility = new MarkerVisibility();
bool Apply(string scope) => (bool)reset.Invoke(null, [c, scope, visibility, 10d])!;
bool Off() => !c.TravelActions && !c.AetheryteChips && !c.UseAethernetWindow && !c.PaletteTeleportButton && !c.LifestreamButtons;
Check(!Apply("Advanced") && !Apply("Map") && !Apply("") && c.DebugMode && c.ZoomLocked, "No fallback or advanced reset");
Check(Apply("Places") && c.TravelConfirmGil == new SystemConfig().TravelConfirmGil && Off() && c.ZoomLocked,
    "Places leaves view and all five refusals intact");
Check(!Apply("Places") && UndoToast.Restore(c, 11) && c.TravelConfirmGil == 4321 && Off(), "No-op preserves scoped undo");
Check(Apply("View") && !c.ZoomLocked && c.LockWindow && UndoToast.Restore(c, 11) && c.ZoomLocked, "Map view only");
Check(Apply("Appearance") && c.FlatCornerRadius == new SystemConfig().FlatCornerRadius && c.ZoomLocked, "Appearance only");
c.FlatCornerRadius = 42;
Check(!UndoToast.Restore(c, 11) && c.FlatCornerRadius == 42, "Later edit wins");
c.IconOverrides[7] = new() { Hide = true };
c.PinData[42] = [new()];
c.Markers.IconStyle = MarkerIconStyle.Game;
c.FlatMarkerSize = 21;
c.PoiMarkerColor = c.TransportMarkerColor = c.ObjectiveMarkerColor = c.LinkMarkerColor = c.ServiceMarkerColor = new(.2f, .4f, .6f, 1);
var defaults = new SystemConfig();
var custom = c.PoiMarkerColor;
bool KeepsData() => Off() && c.PinData[42].Count == 1 && c.IconOverrides[7].Hide;
Check(!SettingsLayout.Find(c, "Markers", "").Any(e => e.Path is "FlatMarkerSize" or "PoiMarkerColor"),
    "Game style hides flat marker controls");
Check(Apply("Markers") && c.FlatMarkerSize == defaults.FlatMarkerSize && c.PoiMarkerColor == defaults.PoiMarkerColor
    && c.TransportMarkerColor == defaults.TransportMarkerColor && c.ObjectiveMarkerColor == defaults.ObjectiveMarkerColor
    && c.LinkMarkerColor == defaults.LinkMarkerColor && c.ServiceMarkerColor == defaults.ServiceMarkerColor && KeepsData(),
    "Game style resets hidden size and colours without changing pins, icons or travel refusals");
Check(!Apply("Markers") && UndoToast.Restore(c, 11) && c.FlatMarkerSize == 21 && c.PoiMarkerColor == custom
    && c.TransportMarkerColor == custom && c.ObjectiveMarkerColor == custom && c.LinkMarkerColor == custom
    && c.ServiceMarkerColor == custom && KeepsData(), "No-op preserves Undo for hidden marker values");
c.Markers.ClusterDistance = 55;
c.IconScale = .77f;
Check(Apply("Markers") && c.IconOverrides[7].Hide && c.Markers.ClusterDistance == new MarkerSettings().ClusterDistance
    && UndoToast.Restore(c, 11) && c.Markers.ClusterDistance == 55 && c.IconScale == .77f, "Marker page preserves icon overrides");
visibility.Overrides[0] = MarkerVisibilityState.Hidden;
c.Filters.Quests = false;
c.ActiveLens = "Mine";
Check(Apply("Filters") && c.Filters.Quests && visibility.Overrides[0] == null && UndoToast.Restore(c, 11)
    && !c.Filters.Quests && c.ActiveLens == "Mine" && visibility.Overrides[0] == MarkerVisibilityState.Hidden, "Filter settings and session state undo together");
Check(Apply("Window") && !c.LockWindow && c.DebugMode && UndoToast.Restore(c, 11) && c.LockWindow, "Window behaviour only");
var undo = typeof(SettingsUndo);
bool Change(string method, params object[] args) => (bool?)undo.GetMethod(method, hidden)?.Invoke(null, args) == true;
Check(Change("ResetFilters", c, visibility, 10d) && visibility.Overrides[0] == null && !c.Filters.Quests && c.ActiveLens == "Mine"
    && UndoToast.Restore(c, 11) && visibility.Overrides[0] == MarkerVisibilityState.Hidden, "Manual overrides only");
c.IconOverrides[9] = new() { Tint = 42 };
Check(Change("ResetIcon", c, 7u, 10d) && !c.IconOverrides.ContainsKey(7) && c.IconOverrides[9].Tint == 42
    && UndoToast.Restore(c, 11) && c.IconOverrides[7].Hide, "Only named icon removed and restored");
Check(Change("ResetIcon", c, 7u, 10d), "Second icon reset");
c.IconOverrides[7] = new() { Scale = 2 };
Check(!UndoToast.Restore(c, 11) && c.IconOverrides[7].Scale == 2, "Replacing an icon invalidates undo");
var controller = new WindowPresetController();
c.WindowPosition = new(30, 60);
c.WindowSize = new(600, 550);
Action move = () => controller.ResetGeometry(c, new(new(0, 0), new(1920, 1080)), new(400, 250));
Check(Change("ResetGeometry", c, controller, move, 10d) && c.WindowPosition.X != 30 && UndoToast.Restore(c, 11)
    && c.WindowPosition.X == 30 && c.WindowSize.Y == 550 && controller.Decision == "restored", "Geometry undo queues a window update");
var flags = new FlagConfig { HistoryLimit = 20 };
for (uint i = 0; i < 15; i++) flags.FlagHistory.AddLast(new Flag(1, 1, i, 0, 0));
var saved = flags.FlagHistory.ToArray();
var saves = 0;
Action save = () => saves++;
Check(Change("ResetHistory", c, flags, save, 10d) && flags.HistoryLimit == new FlagConfig().HistoryLimit
    && UndoToast.Restore(c, 11) && flags.HistoryLimit == 20 && flags.FlagHistory.SequenceEqual(saved) && saves == 2,
    "History limit undo restores trimmed flags in order");
c.WindowPresetOptions.Presets.Add(new() { Slot = 1, Name = "Home", Size = new(.5f, .5f) });
Check(c.WindowPresetOptions.Find(1) != null, "Fixture contains a valid preset");
Check(SettingsUndo.ResetPresets(c, 10, controller) && controller.Revision == 1 && c.WindowPresetOptions.Find(1) == null
    && UndoToast.Restore(c, 11) && c.WindowPresetOptions.Find(1)?.Name == "Home" && controller.Revision == 2,
    "Window preset reset and undo both refresh commands");
c.DebugMode = true;
c.LockWindow = true;
SettingsLayout.Reset(c, "Advanced");
SettingsLayout.ResetPage(c, SettingsLayout.AdvancedTab, -1);
Check(c.DebugMode && c.LockWindow, "Legacy reset helpers cannot reset Advanced");
SettingsLayout.ResetPage(c, SettingsLayout.MapTab, -1);
Check(c.ZoomLocked && c.IconOverrides.ContainsKey(9), "No implicit whole map reset");
c.QuestLogWidth = 411;
c.AnimationSpeed = 1.4f;
c.ChromeScale = 1.4f;
Check(Apply("Quest log") && c.QuestLogWidth == new SystemConfig().QuestLogWidth && c.AnimationSpeed == 1.4f
    && UndoToast.Restore(c, 11) && c.QuestLogWidth == 411, "Quest log only");
Check(Apply("Cards & motion") && c.AnimationSpeed == new SystemConfig().AnimationSpeed && c.ChromeScale == 1.4f
    && UndoToast.Restore(c, 11) && c.AnimationSpeed == 1.4f, "Cards and motion only");
c.ToolbarAnchor = ChromeAnchor.BottomRight;
c.ToolbarAnchorExplicit = false;
Check(Apply("Layout & visibility") && c.ChromeScale == new SystemConfig().ChromeScale && c.AnimationSpeed == 1.4f
    && UndoToast.Restore(c, 11) && c.ChromeScale == 1.4f && c.ToolbarAnchor == ChromeAnchor.BottomRight
    && !c.ToolbarAnchorExplicit, "Layout restores anchor metadata");
Check(ProfileManager.RevertToDefaults(c) > 0 && Off() && ProfileManager.Undo(c) && Off(), "Profile reset and Undo retain refusals");
c.IconOverrides[9] = new() { Tint = 42, Hide = true };
Check(Change("ResetTint", c, 9u, 10d) && c.IconOverrides[9].Hide && c.IconOverrides[9].Tint == 0
    && UndoToast.Restore(c, 11) && c.IconOverrides[9].Tint == 42, "Tint reset preserves the other icon settings");
c.IconOverrides[9] = new() { Tint = 42 };
Check(Change("ResetTint", c, 9u, 10d) && !c.IconOverrides.ContainsKey(9) && UndoToast.Restore(c, 11)
    && c.IconOverrides[9].Tint == 42, "Tint-only override frees the slot until Undo");
var root = Path.Combine("Atlas14", "Windows");
string Source(string file) => File.ReadAllText(Path.Combine(root, file + ".cs"));
var layout = Source("SettingsLayout.Atlas");
var hub = Source("SettingsLayout.Resets");
Check(!layout.Contains("DrawPageHeader") && !layout.Contains("ResetPage(") && !layout.Contains("Reset(config,"),
    "No redundant page titles, page resets or search resets");
Check(layout.Contains("tab == AdvancedTab && tab == SelectedTab") && layout.Contains("DrawResets(config")
    && !layout[..layout.IndexOf("private bool DrawTabPage", StringComparison.Ordinal)].Contains("DrawResets(config"),
    "Reset actions only on selected Advanced page outside search");
foreach (var file in new[] { "SettingsLayout.Atlas", "ConfigurationWindow.Markers", "SettingsWindowPresets",
    "SettingsProfilesDrawing", "SettingsIconOverrides", "SettingsLayout.WindowGeometry" })
    Check(!Source(file).Contains("FamilyInput.ResetButton"), "No local reset: " + file);
foreach (var id in new[] { "scope-", "filters", "markers", "window-presets", "profile-settings", "geometry", "icon-", "tint-", "history" })
    Check(hub.Contains("##reset-" + id) && hub.Contains("FamilyInput.ResetButton"), "Guarded Advanced target: " + id);
return failures;
