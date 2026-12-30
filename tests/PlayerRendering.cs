// dotnet run --file tests/PlayerRendering.cs -c Debug
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Text.Json;
using System.Numerics;
using System.Reflection;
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

var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
var config = JsonSerializer.Deserialize<SystemConfig>("""{"PlayerInnerHighlight":true}""", options)!;
var glow = SettingsLayout.Find(config, "Appearance", "Inset glow").SingleOrDefault(e => e.Path == "InsetGlow");
Check(glow?.Value(config) is true && glow.Value(new SystemConfig()) is true, "Inset glow defaults on for legacy and new settings");
if (glow != null) {
    glow.Set(config, false);
    config = JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(config, options), options)!;
    Check(glow.Value(config) is false, "Inset glow stays off across reload");
    SettingsLayout.Reset(config, "Appearance");
    Check(glow.Value(config) is true, "Appearance reset restores glow");
}
Check(!JsonSerializer.Serialize(config, options).Contains("PlayerInnerHighlight")
    && !SettingsLayout.Entries.Any(e => e.Path == "PlayerInnerHighlight"), "No saved or editable arrow highlight");
var opacity = SettingsLayout.Entries.Single(e => e.Path == "SoftConeOpacity");
opacity.Set(config, opacity.Maximum);
Check(config.SoftConeOpacity == 1 && opacity.Minimum == 0, "Soft cone editor reaches full opacity");
const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
var frame = typeof(MapWindowDrawing).GetMethod("FrameColors", flags);
Check(frame != null, "Frame separates the hard outline from the feather and inset glow");
if (frame != null) {
    config.AccentColor = new(.25f, .5f, 0, 1);
    foreach (var width in new[] { 0f, .5f, 25f, 48f })
        foreach (var inset in new[] { false, true }) {
            config.InsetGlow = inset;
            var (stroke, ring) = ((Vector4, Vector4))frame.Invoke(null, [config, width])!;
            Check(stroke == (width > 0 ? Vector4.Zero : new Vector4(1, 1, 1, .14f))
                && ring == (inset ? config.AccentColor with { W = .65f } : Vector4.Zero),
                $"Only a hard edge has a white stroke, feather={width}, glow={inset}");
        }
}
var trail = SettingsLayout.Find(config, "Chrome & motion", "Trail colour").SingleOrDefault(e => e.Path == "Motion.TrailColor");
Check(trail != null, "Motion has a separate trail colour editor");
if (trail != null) {
    var legacy = JsonSerializer.Deserialize<SystemConfig>("""{"Motion":{"TrailOpacity":0.25}}""", options)!;
    var original = legacy.AccentColor;
    Check(trail.Enabled(legacy) && trail.Value(legacy).Equals(original), "Legacy trail defaults to the standard accent");
    legacy.Motion.PlayerTrail = false;
    Check(!trail.Enabled(legacy), "Trail colour needs player trail");
    legacy.Motion.PlayerTrail = true;
    legacy.InterfaceAnimations = InterfaceAnimationMode.Off;
    Check(!trail.Enabled(legacy), "Trail colour needs animations");
    legacy.InterfaceAnimations = InterfaceAnimationMode.Full;
    var tint = new Vector4(.25f, .5f, 1, .5f);
    trail.Set(legacy, tint);
    var slot = ProfileManager.Save(legacy, "Trail");
    var saved = JsonSerializer.Deserialize<SystemConfig>(JsonSerializer.Serialize(legacy, options), options)!;
    Check(trail.Value(saved).Equals(tint) && saved.AccentColor == original, "Trail RGBA reloads without changing accent");
    SettingsLayout.Reset(saved, "Chrome & motion");
    Check(trail.Value(saved).Equals(original) && slot > 0 && ProfileManager.Apply(saved, slot) > 0
        && trail.Value(saved).Equals(tint), "Motion reset and saved profile restore trail colour");
    saved.AccentColor = new(0, 1, 0, 1);
    var sample = typeof(MapMotion).GetMethod("TrailColor", flags);
    Check(sample != null, "Trail draw colour includes the picker alpha");
    if (sample != null) {
        saved.Motion.TrailSeconds = 4;
        Vector4 Color(double age) => (Vector4)sample.Invoke(null, [saved.Motion, age, 0d])!;
        Check(Color(0) == tint with { W = .125f } && Color(2) == tint with { W = .0625f }
            && Color(4).W == 0, "Trail uses chosen RGB, alpha, opacity and age, not the edited accent");
        trail.Set(saved, tint with { W = 0 });
        Check(Color(0).W == 0, "Transparent trail has no visible fill or outline");
    }
    Check(ProfileManager.Undo(saved) && trail.Value(saved).Equals(original), "Profile undo restores trail colour");
}
var plan = typeof(PlayerDrawing).GetMethod("BuildCone", flags)?.CreateDelegate<BuildCone>();
Check(plan != null, "Renderer has a headless cone geometry path");
if (plan != null) {
    var rays = new Vector2[33];
    config.ScalePlayerCone = true;
    config.SoftConeLength = 160;
    config.ConeSize = 120;
    float Build(Vector2 center, float angle, float radius = 0, float feather = 8) =>
        plan(config, center, angle, 1.5f, 1.25f, Vector2.Zero, new Vector2(400), radius, feather, rays);
    foreach (var flat in new[] { true, false }) {
        config.FlatPlayer = flat;
        var reach = flat ? 200 : 120;
        foreach (var angle in new[] { 0f, MathF.PI / 2, MathF.PI, -MathF.PI / 2 }) {
            var heading = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            var player = new Vector2(200) + 178 * heading;
            Check(Build(player, angle) == reach && Vector2.Distance(rays[16], heading * 14) < .02f,
                $"Outward ray clips without turning {angle}, flat={flat}");
            Check(Build(player, angle + MathF.PI) == reach && Vector2.Distance(rays[16], -heading * reach) < .02f,
                $"Inward ray keeps reach {angle}, flat={flat}");
        }
        Check(Build(new(60), -3 * MathF.PI / 4, 60) == reach && Math.Abs(rays[16].Length() - 52) < .02f
            && rays[16].X < 0 && rays[16].Y < 0, "Rounded feather boundary");
        Check(Build(new(60), -3 * MathF.PI / 4, 60, 0) == reach && Math.Abs(rays[16].Length() - 60) < .02f,
            "Rounded unfeathered boundary");
        Check(Build(new(2), 0) == 0 && Build(new(200), float.NaN) == 0, "Invalid origin or heading suppressed");
        config.ScalePlayerCone = false;
        Check(Build(new(200), 0) == reach * 1.5f && rays[16].X <= 192, "Zoom scales reach but not the clip");
        config.ScalePlayerCone = true;
    }
}
var shade = typeof(PlayerDrawing).GetMethod("ConeColor", flags);
Check(shade != null, "Cone vertex opacity uses the original distance, not the clipped length");
if (shade != null) {
    uint Alpha(float distance, int sector) => (uint)shade.Invoke(null, [0xffffffffu, distance, sector])! >> 24;
    Check(Alpha(0, 16) == 255 && Alpha(.1f, 16) > 240 && Alpha(.5f, 16) == 128,
        "Full opacity at the origin, still visible at a nearby clip and half at midrange");
    Check(Alpha(1, 16) == 0 && Alpha(.5f, 0) == 0, "Natural fade at cone rim and sides");
}
return failures == 0 ? 0 : 1;

delegate float BuildCone(MapDrawingConfig config, Vector2 center, float angle, float scale, float globalScale,
    Vector2 min, Vector2 max, float radius, float feather, Span<Vector2> rays);
