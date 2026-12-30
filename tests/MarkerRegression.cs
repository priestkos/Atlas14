// Run in an isolated checkout with the Dalamud dev distribution: dotnet run --file tests/MarkerRegression.cs
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Numerics;
using System.Text.Json;
using Atlas14.Classes;
using Atlas14.Rendering;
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

var config = new SystemConfig { FlatMarkerSize = 14, IconScale = .5f };
MapDrawContext.Current = new MarkerContext(config);
var marker = new MarkerInfo { Position = default, Offset = default, Scale = 4, IconFamily = MarkerIconFamily.Shop };
var settings = config.Markers;
settings.ScaleWithZoom = true;
foreach (var maximum in new[] { 1.5f, 2f, 3f }) {
    settings.MaximumScale = maximum;
    settings.IconStyle = MarkerIconStyle.Game;
    var gameWidth = (MarkerVisual.HalfSize(marker).X - 2) * 2;
    Check(gameWidth == 32 * maximum, $"Game width at {maximum}x cap: {gameWidth}px");
    settings.IconStyle = MarkerIconStyle.Shapes;
    var width = MarkerVisual.FlatSize(marker);
    Check(width == 14 * maximum, $"Flat width at {maximum}x cap: {width}px");
}
marker.Scale = 2;
Check(MarkerVisual.Scale(marker) == 2, "Maximum is a ceiling, not a multiplier");
settings.MinimumScale = .3f;
marker.Scale = .2f;
Check(MarkerVisual.Scale(marker) == .3f, "Minimum below the arrow's floor");
settings.ScaleWithZoom = false;
Check(MarkerVisual.Scale(marker) == 1 && ViewportMath.SymbolScale(4) == 1.5f, "Fixed markers and arrow limits");
settings.ScaleWithZoom = true;
marker.Scale = float.NaN;
Check(MarkerVisual.Scale(marker) == 1, "Invalid zoom stays finite");

var rows = SettingsLayout.Entries.Where(e => e.Group == "Marker colours and size").ToDictionary(e => e.Path);
var editor = typeof(SettingsEntry).GetMethod("SetFromEditor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
var press = typeof(SettingsLayout).GetMethod("ApplyPresetChoice", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
    .CreateDelegate<Func<SystemConfig, SettingsPreset, int, bool>>();
var palettes = SettingsLayout.Presets.Where(p => p.Group == "Marker colours and size").ToArray();
Check(palettes.Select(p => p.Label).SequenceEqual(["Party", "Alliance", "Other players", "Engaged enemies", "Idle enemies"]),
    "Five matching marker palettes");
string[] paths = ["CustomPartyMarkerColor", "PartyMarkerColor", "OtherPlayerMarkerColor", "EnemyEngagedMarkerColor", "EnemyIdleMarkerColor"];
Vector4[] Colours(SystemConfig c) => [MarkerColors.Player(c, MarkerIconFamily.Party, Vector4.One),
    MarkerColors.Player(c, MarkerIconFamily.Alliance, Vector4.One), MarkerColors.Player(c, MarkerIconFamily.Player, Vector4.One),
    MarkerColors.Enemy(c, false, true), MarkerColors.Enemy(c, false, false)];
var changed = typeof(SettingsLayout).GetMethod("AnyChanged", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!
    .CreateDelegate<Func<SystemConfig, SettingsEntry[], bool>>();
var reset = typeof(SettingsLayout).GetMethod("ResetScope", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
bool ResetMarkers(SystemConfig c) => (bool)reset.Invoke(null, [c, "Markers", new MarkerVisibility(), 10d])!;
var jsonOptions = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
foreach (var p in palettes.Skip(1)) {
    var c = new SystemConfig();
    var normal = p.ChoiceColor(c, 0);
    var picker = p.Picker!;
    var original = ProfileManager.Save(c, "Fresh");
    Check(!changed(c, p.Covered) && press(c, p, 1) && changed(c, p.Covered) && press(c, p, 0)
        && !changed(c, p.Covered), $"{p.Id}: Sky then Default clears the palette indicator");
    Check(!ProfileManager.HasUnsavedChanges(c) && !ProfileCodec.Capture(c).ContainsKey(p.Id), $"{p.Id}: Default is clean");
    Check(!ResetMarkers(c) && !UndoToast.Restore(c, 11), $"{p.Id}: no phantom marker Undo");
    Check(ProfileManager.Apply(c, original) == 0 && ProfileManager.RevertToDefaults(c) == 0
        && !ProfileManager.Undo(c), $"{p.Id}: no phantom profile Undo");
    var shade = new Vector4(.12f, .34f, .56f, .78f);
    var vectorOnly = JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(new Dictionary<string, Vector4> {
        [picker.Path] = shade }, jsonOptions), jsonOptions)!;
    Check(p.Current(vectorOnly) == 4 && changed(vectorOnly, p.Covered), $"{p.Id}: legacy custom selection is marked");
    var snapshot = ProfileCodec.Snapshot(vectorOnly, "Old");
    Check(ResetMarkers(vectorOnly) && press(vectorOnly, p, 1) && press(vectorOnly, p, 0)
        && !ResetMarkers(vectorOnly) && UndoToast.Restore(vectorOnly, 11) && p.Current(vectorOnly) == 4
        && p.ChoiceColor(vectorOnly, 4) == shade, $"{p.Id}: equivalent Default preserves prior legacy Undo");
    Check(!snapshot.Values.ContainsKey(p.Id) && ProfileCodec.Apply(c, snapshot) > 0 && p.Current(c) == 4
        && p.ChoiceColor(c, 4) == shade, $"{p.Id}: vector-only profile replaces explicit Default");
    Check(press(c, p, 0) && !changed(c, p.Covered) && changed(c, [picker]) && ProfileManager.HasUnsavedChanges(c),
        $"{p.Id}: saved custom shade is separate from Default");
    var cold = JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(c, jsonOptions), jsonOptions)!;
    bool Remembered() => p.Current(cold) == 0 && p.ChoiceColor(cold, 0) == normal && p.ChoiceColor(cold, 4) == shade;
    Check(Remembered() && ResetMarkers(cold) && p.ChoiceColor(cold, 4) == normal && UndoToast.Restore(cold, 11)
        && Remembered(), $"{p.Id}: marker Undo restores Default with custom memory after reload");
    Check(ProfileManager.RevertToDefaults(cold) > 0 && ProfileManager.Undo(cold) && Remembered()
        && press(cold, p, 4) && p.ChoiceColor(cold, 4) == shade, $"{p.Id}: profile Undo restores both values");
}
var sample = new SystemConfig { AccentColor = new(.6f, .3f, .8f, 1) };
var defaults = Colours(sample);
for (var i = 0; i < paths.Length; i++) {
    var row = rows[paths[i]];
    var before = Colours(sample);
    var shade = new Vector4(.1f * i, .4f, .2f, .8f);
    editor.Invoke(row, [sample, shade]);
    before[i] = shade;
    Check(row.Enabled(sample) && row.Visible(sample) && MarkerColors.IsCustomPath(row.Path) && Colours(sample).SequenceEqual(before),
        $"{row.Path}: picker changes only its marker");
    if (palettes.Length != 5) continue;
    var palette = palettes[i];
    if (i > 0) {
        var old = new SystemConfig();
        row.Set(old, shade);
        Check(Colours(old)[i] == shade && palette.Current(old) == 4 && press(old, palette, 1)
            && press(old, palette, 4) && Colours(old)[i] == shade, $"{row.Path}: legacy vector without a mode survives");
    }
    Check(palette.ChoiceLabels.SequenceEqual(["Default", "Sky", "Lilac", "Mint", "Custom"]) && palette.Current(sample) == 4,
        $"{row.Path}: picker activates Custom");
    Vector4[] expected = [defaults[i], new(.35f, .75f, 1, .9f), new(.8f, .55f, 1, .9f), new(.4f, 1, .7f, .9f)];
    for (var j = 0; j < expected.Length; j++) {
        var activated = press(sample, palette, j);
        before[i] = expected[j];
        Check(activated && !press(sample, palette, j) && palette.Current(sample) == j && Colours(sample).SequenceEqual(before),
            $"{row.Path}: {palette.ChoiceLabels[j]}");
    }
    var reload = new SystemConfig();
    ProfileCodec.Apply(reload, ProfileCodec.Snapshot(sample, "Mint"));
    before[i] = shade;
    Check((Vector4)row.Value(sample) == shade && press(sample, palette, 4) && !press(sample, palette, 4)
        && Colours(sample).SequenceEqual(before), $"{row.Path}: Custom recalls unchanged shade once");
    Check(palette.Current(reload) == 3 && press(reload, palette, 4) && Colours(reload).SequenceEqual(before),
        $"{row.Path}: saved shade survives preset profile");
    editor.Invoke(row, [sample, shade]);
}
var page = new SettingsLayout();
var catalogue = typeof(SettingsLayout).GetMethod("VisibleCatalogue", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
foreach (var palette in palettes) {
    page.Search = palette.Label == "Party" ? "PartyColourMode" : palette.Id;
    var matches = catalogue.Invoke(page, [sample, "Markers"])!;
    var group = ((System.Collections.IEnumerable)matches.GetType().GetField("Visible")!.GetValue(matches)!).Cast<object>().Single();
    var results = (List<SettingsPreset>)group.GetType().GetField("VisiblePresets")!.GetValue(group)!;
    Check(results.SequenceEqual([palette]), $"{page.Search} search exposes the {palette.Label} palette");
    group.GetType().GetMethod("PrepareRows")!.Invoke(group, [sample, true]);
    var editors = (List<SettingsEntry>)group.GetType().GetField("Rows")!.GetValue(group)!;
    Check(editors.SequenceEqual([palette.Picker!]) && palette.ChoiceColor(sample, 4) == (Vector4)palette.Picker!.Value(sample),
        $"{palette.Id}: one picker with matching Custom dot, no duplicate mode control");
}
var restored = new SystemConfig();
ProfileCodec.Apply(restored, ProfileCodec.Snapshot(sample, "Custom"));
Check(Colours(restored).SequenceEqual(Colours(sample)) && restored.PartyColourMode == 4, "Profile restores all five custom markers");
string[] retired = ["ShowRadar", "ShowRadarInDuties", "RadarColor", "RadarOutlineColor", "AreaColor", "AreaOutlineColor",
    "QuestAreaColor", "QuestAreaOutlineColor"];
Check(SettingsLayout.Entries.All(e => e.Group != "Radar and areas" && !retired.Contains(e.Path))
    && retired.All(key => typeof(SystemConfig).GetField(key) == null), "Radar and areas removed from settings and configuration");
var previous = retired.ToDictionary(key => key, _ => JsonSerializer.SerializeToElement(true));
previous["PartyColourMode"] = JsonSerializer.SerializeToElement(2);
Check(ProfileCodec.TryDecode(ProfileCodec.Encode("Previous", previous), out var migrated, out _)
    && migrated!.Values.Keys.SequenceEqual(["PartyColourMode"]), "Old profile drops area keys but retains party colour");
const System.Reflection.BindingFlags methods = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static
    | System.Reflection.BindingFlags.Instance;
var plugin = typeof(MarkerInfo).Assembly;
Check(plugin.GetType("Atlas14.Classes.DrawHelpers", true)!.GetMethod("DrawRadiusUnderlay", methods) == null
    && typeof(MarkerInfo).GetProperty("Radius") == null
    && plugin.GetType("Atlas14.Rendering.AethernetPanel", true)!.GetMethod("DrawArea", methods) == null
    && plugin.GetType("Atlas14.MapRenderer.MapRenderer", true)!.GetMethod("DrawRadar", methods) == null,
    "No radar or area draw paths");
List<QuestRecord> quest = [new(1, default, 60493, true, 1), new(1, default, 71234, false, 2),
    new(2, default, 60493, false, 3)];
AethernetQuestMarkers.Group(quest);
List<UsualMarker> usual = [];
AethernetQuestMarkers.Append(quest, new(default, 1), usual);
Check(usual is [{ Icon: 71234, Objective: true, Kind: UsualKind.Quest }], "Quest icon survives grouping without area-only records");
var party = new MarkerInfo { Position = default, Offset = default, Scale = 1, IconId = 60421 };
var alliance = new MarkerInfo { Position = default, Offset = default, Scale = 1, IconId = 60403 };
config.AccentColor = new(.3f, .2f, .5f, 1);
config.PartyMarkerColor = new(.6f, .1f, .4f, 1);
var custom = new Vector4(.2f, .6f, .7f, .8f);
var tint = new Vector4(1, 1, 1, .5f);
Vector4 Dot(MarkerInfo m) => MarkerColors.Player(config, MarkerIcon.Family(m), tint);
foreach (var style in Enum.GetValues<MarkerIconStyle>()) {
    settings.IconStyle = style;
    Check(rows["PartyMarkerColor"].Visible(config) && MarkerVisual.UseFlatMarker(party)
        && MarkerVisual.UseFlatMarker(alliance), $"{style}: both dots and Alliance editor");
    if (!rows.TryGetValue("PartyColourMode", out var mode) || !rows.TryGetValue("CustomPartyMarkerColor", out var picker))
        continue;
    mode.Set(config, 0);
    Check(mode.Visible(config) && picker.Enabled(config) && Dot(party) == config.AccentColor * tint, $"{style}: follow accent");
    picker.Set(config, custom);
    mode.Set(config, 1);
    Check(Dot(party) == new Vector4(.35f, .75f, 1, .9f) * tint, $"{style}: Sky preset");
    mode.Set(config, 4);
    Check(picker.Enabled(config) && Dot(party) == custom * tint && Dot(alliance) == config.PartyMarkerColor * tint,
        $"{style}: custom party, separate alliance");
    var slot = ProfileManager.Save(config, style.ToString());
    var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
    var cold = JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(config, options), options)!;
    Check(MarkerColors.Player(cold, MarkerIconFamily.Party, tint) == custom * tint
        && cold.PartyMarkerColor == config.PartyMarkerColor && cold.Markers.IconStyle == style,
        $"{style}: cold config restores both colours");
    mode.Set(config, 0);
    picker.Set(config, Vector4.One);
    Check(ProfileManager.Apply(config, slot) > 0 && Dot(party) == custom * tint
        && Dot(alliance) == config.PartyMarkerColor * tint && !ProfileManager.HasUnsavedChanges(config),
        $"{style}: profile restores party and alliance");
    Check(ProfileManager.Undo(config) && Dot(party) == config.AccentColor * tint, $"{style}: undo restores accent");
}


var arrowZoom = SettingsLayout.Entries.Single(e => e.Path == "ScaleWithZoom");
Check(arrowZoom.Visible(config) && arrowZoom.Label.Contains("player"), "Player zoom independent of marker zoom");
Check(SettingsLayout.Entries.Single(e => e.Path == "IconScale").Tooltip?.Contains("zoom") == true,
    "Game base size help distinguishes zoom");
var legacy = JsonSerializer.Deserialize<MarkerSettings>("""{"DimIrrelevant":true,"IrrelevantAlpha":0.25,"Opacity":0.7}""", new JsonSerializerOptions { IncludeFields = true })!;
var saved = JsonSerializer.Serialize(legacy, new JsonSerializerOptions { IncludeFields = true });
Check(legacy.Opacity == .7f && !saved.Contains("Irrelevant"), "Retired dimming discarded without losing marker opacity");
Check(MarkerVisual.Alpha(marker) == 1, "Shop stays visible");
Check(SettingsLayout.Entries.All(e => !e.Label.Contains("(Atlas14)", StringComparison.OrdinalIgnoreCase)), "No plugin suffix on settings");
return failures;

sealed class MarkerContext(SystemConfig config) : MapDrawContext {
    public override MapDrawingConfig Config => config;
    public override float GlobalScale => 1;
    public override float MapSizeFactor => 1;
    public override DrawTexture GetIcon(uint id) => default(DrawTexture) with { Size = new Vector2(64) };
    public override bool PrepareMarker(MarkerInfo marker) => true;
    public override IDrawFont? GetChromeFont(float size, ChromeFontRole role) => null;
}
