// dotnet run --file tests/Chrome12.cs -c Debug
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Text.Json;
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
var options = new JsonSerializerOptions { IncludeFields = true };
SystemConfig Load(string json) => JsonSerializer.Deserialize<SystemConfig>(json, options)!;
var pinned = Load("""{"PinChrome":true,"AutoHideChrome":true,"ChromeControlsMinAlpha":0.2}""");
Check(!pinned.AutoHideChrome && pinned.ChromeControlsMinAlpha == .2f, "Legacy pin wins regardless of field order");
var chrome = new ChromeVisibility();
chrome.Update(pinned, 0, false);
chrome.Update(pinned, 20, false);
Check(chrome.ControlsAlpha(pinned) == 1 && chrome.TitleAlpha(pinned) == 1, "Off stays visible when idle");
pinned.AutoHideChrome = true;
var saved = JsonSerializer.Serialize(pinned, options);
var cold = Load(saved);
chrome.Update(cold, 40, false);
Check(!saved.Contains("PinChrome") && chrome.ControlsAlpha(cold) == .2f, "Re-enabling survives reload and fades to saved opacity");
chrome.Update(cold, 41, ChromeActivity.Hover);
Check(chrome.ControlsAlpha(cold) == 1, "Hover restores controls");
var values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"PinChrome":true,"ShowToolbarOnHover":true,"AlwaysShowToolbar":false}""")!;
Check(ProfileCodec.TryDecode(ProfileCodec.Encode("Legacy", values), out var data, out _)
    && data!.Values.Count == 1 && data.Values["AutoHideChrome"].ValueKind == JsonValueKind.False,
    "Sparse pinned profile becomes one switch");
ProfileCodec.Apply(cold, data!);
Check(!cold.AutoHideChrome, "Applying the migrated profile keeps controls visible");
var rows = SettingsLayout.Entries;
Check(rows.Count(e => e.Path == "AutoHideChrome") == 1 && !rows.Any(e => e.Path is "PinChrome" or "AlwaysShowToolbar" or "ShowToolbarOnHover")
    && !SettingsLayout.Presets.Any(p => p.Id == "controls-visibility"), "One switch without competing toolbar rules");
var oldTitle = Load("""{"LocationPlacement":1,"ShowTitleOnMap":true,"SegmentedToolbar":false}""");
Check(oldTitle.ShowTitleOnMap && !oldTitle.SegmentedToolbar && typeof(SystemConfig).GetField("LocationPlacement") == null
    && typeof(MapToolbarDrawing).GetMethod("LocationInToolbar") == null && !rows.Any(e => e.Path == "LocationPlacement"),
    "Old inline location becomes floating without changing the toolbar layout");
Check(rows.Single(e => e.Path == "SegmentedToolbar").Tooltip?.Contains("width") == true
    && rows.Single(e => e.Path == "IconSize").Visible(oldTitle), "Split explains width and icon size works for both layouts");
Check(!rows.Any(e => e.Path == "ShowWeather") && typeof(SystemConfig).GetField("ShowWeather") == null
    && typeof(ILocationMenuSource).GetProperty("WeatherHint") == null
    && typeof(ILocationMenuSource).GetProperty("AetherHint") != null,
    "Zone hover retains aether hints without weather");
var retired = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"ShowWeather":true,"LocationPlacement":1,"SegmentedToolbar":false}""")!;
Check(ProfileCodec.TryDecode(ProfileCodec.Encode("Old", retired), out var migrated, out _)
    && migrated!.Values.Keys.SequenceEqual(new[] { "SegmentedToolbar" }), "Profiles discard weather and inline location only");
var idle = rows.Single(e => e.Path == "ChromeControlsMinAlpha");
var toggle = rows.Single(e => e.Path == "AutoHideChrome");
var oldRules = Load("""{"AutoHideChrome":false,"AlwaysShowToolbar":false,"ShowToolbarOnHover":true}""");
Check(!idle.Enabled(oldRules) && chrome.ControlsAlpha(oldRules) == 1, "Old hover rule cannot override off");
toggle.Set(oldRules, true);
Check(idle.Group == toggle.Group && idle.Enabled(oldRules) && idle.Tooltip?.Contains("1 keeps") == true,
    "Auto-hide explains how to keep toolbar visible at idle");
idle.Set(oldRules, 1f);
chrome.Update(oldRules, 60, false);
Check(chrome.ControlsAlpha(oldRules) == 1 && chrome.TitleAlpha(oldRules) < 1, "Toolbar stays visible while location fades");
idle.Set(oldRules, 0f);
Check(chrome.ControlsAlpha(oldRules) == 0, "Zero hides the idle toolbar");
return failures;
