// Run in an isolated checkout with the Dalamud dev distribution: dotnet run --file tests/SettingsRegression.cs
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Text.Json;
using Atlas14.Data;
using Atlas14.Windows;

var dev = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (context, name) => {
    var file = Path.Combine(dev, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
var failures = 0;
void Check(bool ok, string description) {
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {description}");
    if (!ok) failures++;
}

var assembly = typeof(SystemConfig).Assembly;
foreach (var obsolete in new[] { "VisualStyle", "ClassicMoveHandle", "GlassEnabled", "GlassBlur", "GlassBlurRadius", "GlassTintOpacity", "GlassHighlight", "GlassGrain", "GlassGrainIntensity" })
    Check(typeof(SystemConfig).GetField(obsolete) == null, $"Retired option: {obsolete}");
Check(typeof(SystemConfig).GetProperty("IsAtlas") == null, "No legacy renderer switch");
Check(typeof(SystemConfig).GetField("AccentColor") != null, "Map accent remains editable");
var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
var legacy = System.Text.Json.JsonSerializer.Deserialize<SystemConfig>(
    """{"VisualStyle":1,"GlassEnabled":true,"SettingsPalette":2,"SettingsFont":1,"TravelActions":true,"QuestLogReplaceJournal":true,"UseAethernetWindow":true}""", options)!;
Check(!legacy.TravelActions && !legacy.UseAethernetWindow && !legacy.PaletteTeleportButton,
    "Retiring the old layout does not enable travel or native window replacement");
legacy.TravelActions = true;
var migratedJson = System.Text.Json.JsonSerializer.Serialize(legacy, options);
Check(!migratedJson.Contains("VisualStyle") && !migratedJson.Contains("GlassEnabled") &&
    System.Text.Json.JsonSerializer.Deserialize<SystemConfig>(migratedJson, options)!.TravelActions, "Retired settings stay gone after user opts in");
var normal = System.Text.Json.JsonSerializer.Deserialize<SystemConfig>("""{"VisualStyle":0,"TravelActions":true,"UseAethernetWindow":true}""", options)!;
Check(normal.TravelActions && normal.UseAethernetWindow, "Existing Atlas choices are unchanged");
SystemConfig Reload(SystemConfig c) => JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(c, options), options)!;
bool Permissions(SystemConfig c, bool on) => c.TravelActions == on && c.PaletteTeleportButton == on
    && c.AetheryteChips == on && c.UseAethernetWindow == on && c.GhostMode == on;
var enabled = new SystemConfig { GhostMode = true,
    AccentColor = new(.25f, .5f, .75f, 1) };
bool Colours(SystemConfig c) => c.AccentColor == enabled.AccentColor;
var json = JsonSerializer.Serialize(enabled, options).Insert(1, "\"VisualStyle\":1,");
var retired = JsonSerializer.Deserialize<SystemConfig>(json, options)!;
Check(Permissions(retired, false) && retired.TravelActionsInitialized && Colours(retired), "Classic JSON blocks chips and dormant permissions, preserves colours");
Check(Permissions(Reload(retired), false), "Classic JSON opt-outs survive reload");
Check(Permissions(Reload(enabled), true) && normal.AetheryteChips, "Atlas JSON retains chip and action choices");
foreach (var style in new int?[] { null, 0, 1 }) {
    var values = ProfileCodec.Capture(enabled);
    Check(!values.ContainsKey("AetheryteChips") && !values.ContainsKey("TravelActions") && values.ContainsKey("GhostMode"),
        $"Sparse profile defaults and explicit ghost mode: {style ?? -1}");
    if (style.HasValue) values["VisualStyle"] = JsonSerializer.SerializeToElement(style.Value);
    var payload = ProfileCodec.Encode("Saved", values);
    var target = new SystemConfig();
    target.ProfileOptions.Profiles.Add(new() { Slot = 1, Name = "Saved", Data = payload });
    target = Reload(target);
    Check(ProfileManager.Apply(target, 1) > 0 && Permissions(target, style != 1) && Colours(target),
        $"Saved profile permissions and colours: {style ?? -1}");
    if (style != 1) continue;
    Check(!ProfileManager.HasUnsavedChanges(target), "Migrated slot matches the applied profile");
    Check(Permissions(Reload(target), false), "Classic profile opt-outs survive reload");
    target.TravelActions = target.AetheryteChips = target.PaletteTeleportButton = target.UseAethernetWindow = true;
    target.GhostMode = true;
    target = Reload(target);
    Check(Permissions(target, true) && Colours(target), "Re-enabling actions survives reload with old slot present");
    target.ProfileOptions.Undo = payload;
    target = Reload(target);
    Check(ProfileManager.Undo(target) && Permissions(target, false) && Colours(target), "Classic Undo blocks dormant permissions");
    values["AetheryteChips"] = values["TravelActions"] = values["PaletteTeleportButton"] = values["UseAethernetWindow"] = JsonSerializer.SerializeToElement(true);
    var clipboard = ProfileCodec.Encode("Imported", values);
    var destination = new SystemConfig { GhostMode = true };
    Check(ProfileCodec.TryDecode(clipboard, out var data, out _) && !data!.Values.ContainsKey("VisualStyle"), "Consume retired profile selector on import");
    if (data is null) continue;
    var imported = ProfileManager.Import(destination, data);
    Check(imported > 0 && Permissions(destination, true), "Import alone does not apply permissions");
    destination = Reload(destination);
    Check(ProfileManager.Apply(destination, imported) > 0 && Permissions(destination, false) && Colours(destination),
        "Imported Classic profile overrides explicit dormant switches");
}
var dormant = JsonSerializer.Deserialize<SystemConfig>("""{"LensCycleKey":550,"VisualStyle":1}""", options)!;
Check(dormant.LensCycleKey == 0 && Reload(dormant).LensCycleKey == 0, "Upgrade leaves the dormant Classic lens shortcut unbound");
dormant.LensCycleKey = 551;
Check(Reload(dormant).LensCycleKey == 551 && !ProfileCodec.Capture(dormant).ContainsKey("LensCycleKey"),
    "Rebinding after migration persists locally only");
Check(JsonSerializer.Deserialize<SystemConfig>("""{"VisualStyle":0,"LensCycleKey":550}""", options)!.LensCycleKey == 550,
    "Existing active Atlas shortcut survives upgrade");
void CheckRewrite(Dictionary<string, JsonElement> fields, string label, bool fits) {
    var original = ProfileCodec.Encode("A", fields);
    if (!ProfileCodec.TryDecode(original, out var decoded, out var error)) throw new Exception(label + error);
    var target = new SystemConfig();
    const string replacement = "New longer profile name";
    var rewritten = ProfileCodec.Encode(replacement, decoded!.Values);
    Check(ProfileCodec.TryDecode(rewritten, out _, out _) == fits, label + " fixture crosses intended boundary");
    var slot = ProfileManager.Import(target, decoded, replacement);
    Check(fits ? slot > 0 && ProfileManager.Apply(Reload(target), slot) >= 0
        : slot == 0 && target.ProfileOptions.Profiles.Count == 0, label + " import publishes only readable slots");
    target = new SystemConfig();
    target.ProfileOptions.Profiles.Add(new() { Slot = 1, Name = "A", Data = original });
    var ok = ProfileManager.Rename(target, 1, replacement);
    var saved = target.ProfileOptions.Find(1)!;
    Check(ok == fits && saved.Name == (fits ? replacement : "A") && saved.Data == (fits ? rewritten : original)
        && ProfileManager.Apply(Reload(target), 1) >= 0, label + " rename preserves readable slot");
}
var boundary = Enumerable.Range(0, 1023).ToDictionary(i => "k" + i, i => JsonSerializer.SerializeToElement(i));
boundary["VisualStyle"] = JsonSerializer.SerializeToElement(1);
CheckRewrite(boundary, "1024 legacy entries", false);
foreach (var key in new[] { "k0", "k1", "k2" }) boundary.Remove(key);
CheckRewrite(boundary, "1024 migrated entries", true);
CheckRewrite(new() { ["x"] = JsonSerializer.SerializeToElement(new string('x', 65506)) }, "JSON byte limit", false);
var noise = new byte[20000];
new Random(14).NextBytes(noise);
var padding = Convert.ToHexString(noise);
Dictionary<string, JsonElement> Large(int n) => new() { ["x"] = JsonSerializer.SerializeToElement(padding[..n]) };
int low = 1, high = padding.Length;
while (high - low > 1) {
    var mid = (high + low) / 2;
    if (ProfileCodec.Encode("A", Large(mid)).Length <= Atlas14.Rendering.SettingsProfileSet.MaxData) low = mid;
    else high = mid;
}
CheckRewrite(Large(low), "Encoded limit", false);
void CheckProfileFeedback() {
    var panel = typeof(SettingsProfilesDrawing);
    const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
    var sync = panel.GetMethod("SyncSelection", flags)!;
    var message = panel.GetField("message", flags)!;
    var selected = panel.GetField("selected", flags)!;
    var set = new SystemConfig().ProfileOptions;
    void Frame() => sync.Invoke(null, [set]);
    message.SetValue(null, "Import refused");
    Frame();
    Frame();
    Check((string)message.GetValue(null)! == "Import refused", "Empty selection keeps import refusal across frames");
    set.Profiles.Add(new() { Slot = 3, Name = "First" });
    Frame();
    Check((int)selected.GetValue(null)! == 3 && (string)message.GetValue(null)! == "", "First available profile clears stale feedback");
    message.SetValue(null, "Rename refused");
    Frame();
    Check((string)message.GetValue(null)! == "Rename refused", "Valid selection keeps feedback");
    set.Profiles.Clear();
    Frame();
    Check((int)selected.GetValue(null)! == 0 && (string)message.GetValue(null)! == "", "Deleting last profile clears stale selection and feedback");
}
CheckProfileFeedback();
void CheckProfileReset() {
    var current = new SystemConfig();
    var defaultsSlot = ProfileManager.Save(current, "Travel enabled");
    var zoomDefault = current.ZoomLocked;
    current.ZoomLocked = !zoomDefault;
    current.TravelActions = current.PaletteTeleportButton = current.AetheryteChips = current.UseAethernetWindow = current.LifestreamButtons = false;
    bool TravelOff() => !current.TravelActions && !current.PaletteTeleportButton && !current.AetheryteChips
        && !current.UseAethernetWindow && !current.LifestreamButtons;
    Check(ProfileManager.RevertToDefaults(current) == 1 && current.ZoomLocked == zoomDefault,
        "Profile reset counts only the ordinary setting restored");
    Check(TravelOff(), "Profile reset preserves all five disabled travel choices including Lifestream buttons");
    var undo = current.ProfileOptions.Undo;
    Check(ProfileManager.RevertToDefaults(current) == 0 && TravelOff() && undo.Length > 0 && current.ProfileOptions.Undo == undo,
        "Travel opt-outs alone make profile reset a no-op without replacing Undo");
    Check(ProfileManager.Undo(current) && current.ZoomLocked != zoomDefault && TravelOff(),
        "Undo restores the ordinary setting and keeps travel disabled");
    Check(ProfileManager.Apply(current, defaultsSlot) == 6 && current.ZoomLocked == zoomDefault
        && current.TravelActions && current.PaletteTeleportButton && current.AetheryteChips && current.UseAethernetWindow && current.LifestreamButtons,
        "Explicit profile application can restore enabled travel defaults");
    Check(ProfileManager.Undo(current) && TravelOff() && current.ZoomLocked != zoomDefault,
        "Undo of explicit profile application restores travel opt-outs");
}
CheckProfileReset();
var oldValues = ProfileCodec.Capture(enabled);
oldValues["VisualStyle"] = JsonSerializer.SerializeToElement(1);
oldValues["GlassBlurRadius"] = JsonSerializer.SerializeToElement(33);
oldValues["TitleScale"] = JsonSerializer.SerializeToElement(2);
oldValues["MapBorderThickness"] = JsonSerializer.SerializeToElement(7);
var oldPayload = ProfileCodec.Encode("Previous", oldValues);
var recalled = new SystemConfig();
recalled.ProfileOptions.Profiles.Add(new() { Slot = 1, Name = "Previous", Data = oldPayload });
Check(ProfileManager.Apply(recalled, 1) > 0 && Permissions(recalled, false) && Colours(recalled)
    && !ProfileManager.HasUnsavedChanges(recalled), "Retired glass, title and frame fields do not dirty a recalled slot");
oldValues["FutureField"] = JsonSerializer.SerializeToElement(new { value = 42 });
oldValues["LensCycleKey"] = JsonSerializer.SerializeToElement(550);
oldValues["ZoomLocked"] = JsonSerializer.SerializeToElement(false);
oldValues["SoftConeLength"] = JsonSerializer.SerializeToElement(999);
Check(ProfileCodec.TryDecode(ProfileCodec.Encode("Old", oldValues), out var oldData, out _), "Decode old clipboard values");
var importedConfig = new SystemConfig { LensCycleKey = 551 };
var oldSlot = ProfileManager.Import(importedConfig, oldData!);
Check(ProfileManager.Rename(importedConfig, oldSlot, "Renamed")
    && ProfileCodec.TryDecode(ProfileManager.Export(importedConfig, oldSlot), out var renamed, out _)
    && renamed!.Name == "Renamed" && renamed.Values["FutureField"].GetProperty("value").GetInt32() == 42,
    "Rename retains unknown profile data");
importedConfig = Reload(importedConfig);
Check(ProfileManager.Apply(importedConfig, oldSlot) > 0 && importedConfig.SoftConeLength == 200
    && importedConfig.LensCycleKey == 551 && Permissions(importedConfig, false) && Colours(importedConfig),
    "Import applies supported values only, clamps lengths and keeps local shortcuts");
importedConfig = Reload(importedConfig);
Check(!ProfileManager.HasUnsavedChanges(importedConfig) && Permissions(importedConfig, false),
    "Cold reload matches supported values despite unknown keys, clamping and explicit defaults");
importedConfig.TravelActions = true;
Check(ProfileManager.HasUnsavedChanges(importedConfig) && importedConfig.TravelActions, "Changed permission is dirty and comparison is read-only");
importedConfig.TravelActions = false;
importedConfig.ZoomLocked = true;
Check(ProfileManager.HasUnsavedChanges(importedConfig), "Changing a saved default is dirty");
var removed = new[] { "SettingsPalette", "SettingsFont", "MapCircle", "FramePreset", "QuestLogOpenWithMap", "QuestLogReplaceJournal",
    "SegmentedToolbar", "NeutralFrame", "HideWindowFrame", "HideWindowBackground", "FrameFont" };
var oldChoices = removed.ToDictionary(x => x, x => x is "MapCircle" or "QuestLogOpenWithMap" or "QuestLogReplaceJournal"
    ? JsonSerializer.SerializeToElement(true) : JsonSerializer.SerializeToElement(1));
foreach (var flag in new[] { "SegmentedToolbar", "NeutralFrame", "HideWindowFrame", "HideWindowBackground" })
    oldChoices[flag] = JsonSerializer.SerializeToElement(false);
oldChoices["FlatCornerRadius"] = JsonSerializer.SerializeToElement(37f);
oldChoices["ZoomLocked"] = JsonSerializer.SerializeToElement(true);
var retiredPayload = ProfileCodec.Encode("Old choices", oldChoices);
Check(ProfileCodec.TryDecode(retiredPayload, out var clean, out _) && clean!.Values.ContainsKey("ZoomLocked")
    && !removed.Any(clean.Values.ContainsKey), "Strip retired options on profile import without losing supported edits");
var prior = JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(oldChoices), options)!;
using var persisted = JsonDocument.Parse(JsonSerializer.Serialize(Reload(prior), options));
foreach (var key in removed)
    Check(!persisted.RootElement.TryGetProperty(key, out _) && !SettingsLayout.Entries.Any(e => e.Path == key), $"No retired editor or persisted choice: {key}");
Check(prior.ZoomLocked, "Old settings preserve zoom lock");
Check(Reload(prior).EffectiveCornerRadius == 37f, "Legacy native frame keeps the chosen corner radius");
foreach (var (input, expected) in new[] { (-1f, 0f), (81f, 80f), (float.NaN, 12f), (4f, 4f) }) {
    prior.FlatCornerRadius = input;
    Check(prior.EffectiveCornerRadius == expected, $"Bounded corner radius: {input}");
}
var opacity = new SystemConfig { FadePercent = .42f, GhostOpacity = .28f, GhostRestoreDelay = .9f, AnimationSpeed = .77f };
opacity.Motion.TrailOpacity = .21f;
foreach (var ghost in new[] { false, true }) {
    opacity.GhostMode = ghost;
    opacity.FadeMode = ghost ? 0 : FadeMode.WhenUnFocused;
    opacity = Reload(opacity);
    var slot = ProfileManager.Save(opacity, "Controls");
    SettingsLayout.Reset(opacity, "Chrome & motion");
    var defaults = new SystemConfig();
    Check(opacity.FadePercent == defaults.FadePercent && opacity.GhostOpacity == defaults.GhostOpacity
        && opacity.Motion.TrailOpacity == defaults.Motion.TrailOpacity && opacity.AnimationSpeed == defaults.AnimationSpeed,
        "Controls reset restores both opacity and motion defaults");
    Check(ProfileManager.Apply(opacity, slot) > 0 && opacity.GhostMode == ghost
        && opacity.FadeMode == (ghost ? 0 : FadeMode.WhenUnFocused) && opacity.GhostRestoreDelay == .9f
        && opacity.FadePercent == .42f && opacity.GhostOpacity == .28f && opacity.AnimationSpeed == .77f
        && opacity.Motion.TrailOpacity == .21f, $"Independent controls survive reload and profile apply: ghost={ghost}");
}
var cone = new SystemConfig { FlatPlayer = false, ShowPlayerIcon = false, ConeSize = 239,
    PlayerConeColor = new(.1f, .2f, .3f, .4f), PlayerConeOutlineColor = new(.8f, .7f, .6f, .5f) };
var soft = new SystemConfig();
foreach (var path in new[] { "ConeSize", "PlayerConeColor", "PlayerConeOutlineColor" }) {
    var editor = SettingsLayout.Entries.SingleOrDefault(e => e.Path == path);
    Check(editor != null && editor.Visible(cone) && editor.Enabled(cone) && !editor.Enabled(soft)
        && ProfileCodec.Capture(cone).ContainsKey(path),
        $"Non-flat editor independent of player icon and portable: {path}");
}
var softLength = SettingsLayout.Entries.Single(e => e.Path == "SoftConeLength");
Check(softLength.Enabled(soft) && !softLength.Enabled(cone), "Soft cone uses its own length");
var coneSlot = ProfileManager.Save(cone, "Cone");
var coneCopy = Reload(cone);
coneCopy.ConeSize = soft.ConeSize;
coneCopy.PlayerConeColor = soft.PlayerConeColor;
coneCopy.PlayerConeOutlineColor = soft.PlayerConeOutlineColor;
Check(ProfileManager.HasUnsavedChanges(coneCopy) && ProfileManager.Apply(coneCopy, coneSlot) == 3
    && coneCopy.ConeSize == cone.ConeSize && coneCopy.PlayerConeColor == cone.PlayerConeColor
    && coneCopy.PlayerConeOutlineColor == cone.PlayerConeOutlineColor && !ProfileManager.HasUnsavedChanges(Reload(coneCopy)),
    "Cone edits are detected and restored after reload");
var direction = SettingsLayout.Entries.Single(e => e.Path == "ArrowPoints");
var facing = new SystemConfig();
Check(direction.Visible(facing) && direction.ChoiceCount == 3, "Arrow and cone have a separate heading option");
var split = Atlas14.Rendering.PlayerArrowDirection.CharacterWithCameraCone;
direction.Set(facing, split);
var headingSlot = ProfileManager.Save(facing, "Independent headings");
facing.ArrowPoints = Atlas14.Rendering.PlayerArrowDirection.Camera;
Check(ProfileManager.Apply(facing, headingSlot) > 0 && facing.ArrowPoints == split, "Independent headings survive profile recall");
Check(Reload(facing).ArrowPoints == split, "Independent headings survive reload");
var config = new SystemConfig { ZoomLocked = true };
config.WindowPresetOptions.Presets.Add(new() { Slot = 1, Name = "Raid", Size = new(500, 500) });
config.WindowPresets.OpenAt = 1;
SettingsLayout.Reset(config, "Map");
Check(!config.ZoomLocked && config.WindowPresetOptions.Find(1)?.Name == "Raid" && config.WindowPresets.OpenAt == 1,
    "Map section reset keeps saved window presets and opening slot");
config.CustomLenses.Add(new() { Name = "Gathering" });
config.ActiveLens = "Gathering";
SettingsLayout.Reset(config, "Filters");
Check(config.ActiveLens == new SystemConfig().ActiveLens && config.CustomLenses.SingleOrDefault()?.Name == "Gathering",
    "Filters section reset deselects but keeps the saved preset");
config.FlatCornerRadius = 8;
Check(SettingsLayout.Find(config, "Appearance", "FlatCornerRadius").Length > 0, "Corner radius starts visible");
SettingsLayout.Reset(config, "Appearance");
Check(config.FlatCornerRadius == new SystemConfig().FlatCornerRadius, "Appearance reset restores initially visible frame settings");
config.FlatCornerRadius = 8;
SettingsLayout.ResetPage(config, SettingsLayout.AppearanceTab, -1);
Check(config.FlatCornerRadius == new SystemConfig().FlatCornerRadius, "Whole tab reset restores initially visible frame settings");
foreach (var preset in SettingsLayout.Presets) {
    for (var i = 0; i < preset.ChoiceCount; ++i) {
        var source = new SystemConfig();
        preset.Apply(source, i);
        var slot = ProfileManager.Save(source, "Test");
        var baseline = ProfileCodec.Encode("Test", ProfileCodec.Capture(source));
        source.ZoomLocked = !source.ZoomLocked;
        var before = ProfileCodec.Encode("Test", ProfileCodec.Capture(source));
        Check(preset.Current(source) == i && ProfileManager.Apply(source, slot) > 0
            && ProfileCodec.Encode("Test", ProfileCodec.Capture(source)) == baseline
            && ProfileManager.Undo(source) && ProfileCodec.Encode("Test", ProfileCodec.Capture(source)) == before,
            $"Profile round trip and undo: {preset.Id}/{i}");
    }
}
return failures;