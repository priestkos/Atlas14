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
Check(rows.ContainsKey("PartyColourMode") && rows.ContainsKey("CustomPartyMarkerColor"), "Party palette and picker");
Check(SettingsLayout.Entries.Single(e => e.Path == "ShowRadar").Tooltip?.Contains("PvP") == true,
    "Radar help explains availability");
Check(SettingsLayout.Entries.Single(e => e.Path == "AreaColor").Tooltip?.Contains("opacity") == true,
    "Area help explains opacity");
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
    Check(mode.Visible(config) && !picker.Enabled(config) && Dot(party) == config.AccentColor * tint, $"{style}: follow accent");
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

Check(UnavailableReason.Setting("CustomPartyMarkerColor").Contains("Custom"), "Picker explains how to enable it");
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
    public override bool IsRadiusHovered(Vector2 center, float radius) => false;
    public override IDrawFont? GetChromeFont(float size, ChromeFontRole role) => null;
}
