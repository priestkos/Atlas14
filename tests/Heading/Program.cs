using System.Numerics;
using Atlas14.Rendering;
using Direction = Atlas14.Rendering.PlayerArrowDirection;

var dev = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (context, name) => {
    var file = Path.Combine(dev, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};
var failures = 0;
void Check(bool ok, string label) {
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")} {label}");
    if (!ok) failures++;
}

var config = new MapDrawingConfig();
Check((int)Direction.Camera == 0 && (int)Direction.Character == 1 && config.ArrowPoints == Direction.Character,
    "legacy values and config default");
config.MarkFreshInstall();
Check(config.ArrowPoints == Direction.Camera, "fresh install default");
const Direction split = (Direction)2;
Check(split.ToString() == "CharacterWithCameraCone", "split mode persists as 2");
var orientation = new PlayerOrientation();
config.ArrowPoints = split;
config.PlayerArrowSmoothing = PlayerArrowSmoothing.High;
config.InterfaceAnimations = InterfaceAnimationMode.Full;
float Step(long frame, float rotation, float? cone, ulong map = 1) =>
    orientation.Advance(config, rotation, 1.2f, frame * .016, frame, map, Vector3.Zero, cone);
const float south = MathF.PI / 2;
const float north = -south;
static bool Near(float actual, float expected) => Math.Abs(PlayerHeading.Wrap(actual - expected)) < .0001;
Check(Near(Step(1, 0, 0), south), "arrow points south with north camera");
float Cone() => orientation.ConeAngle;
Check(Near(Cone(), north), "cone points north independently of arrow");
Check(Near(Step(2, 0, -90), south) && Cone() > north && Cone() < 0, "camera alone smooths cone");
var previous = Cone();
Check(Near(Step(2, south, 180), south) && Cone() == previous, "duplicate frame preserves both outputs");
var turning = Step(3, south, -90);
Check(turning > 0 && turning < south && Cone() > previous && Cone() < 0, "both smooth independently");
Check(Near(Step(4, south, null), Cone()) && Cone() > 0, "missing cone follows smoothed character, not manager yaw");
var diag = orientation.CameraDiagnostics("missing");
Check(diag.Contains("source=Character fallback=False") && diag.Contains("coneSource=Character coneFallback=True")
    && diag.Contains("finalConeAngle="), "diagnostics distinguish fallback from arrow");
Step(5, south, 0);
Check(Near(Cone(), north) && orientation.Angle > 0, "camera recovery does not reset character smoothing");
config.ArrowPoints = Direction.Camera;
Check(Near(Step(6, 0, -90), 0) && Cone() == orientation.Angle, "switch to camera without character bleed");
Check(Near(Step(7, 0, float.NaN), south) && Cone() == orientation.Angle && orientation.Selection.Fallback,
    "camera mode falls back to character");
config.ArrowPoints = Direction.Character;
Check(Near(Step(8, south, 0), 0) && Cone() == orientation.Angle, "character mode ignores camera");
config.ArrowPoints = split;
Check(Near(Step(8, 0, 0), south) && Near(Cone(), north), "same-frame preference switch starts clean");
Check(Near(Step(9, south, -90, 2), 0) && Near(Cone(), 0), "map reset clears both histories");
config.InterfaceAnimations = InterfaceAnimationMode.Off;
Check(Near(Step(10, 0, 0, 2), south) && Near(Cone(), north), "motion bypass applies to both");
config.InterfaceAnimations = InterfaceAnimationMode.Full;
config.PlayerArrowSmoothing = PlayerArrowSmoothing.Off;
Check(Near(Step(11, float.NaN, float.PositiveInfinity), south) && Near(Cone(), south), "nonfinite fallback stays finite");
Check(Near(Step(12, south, 0), 0) && Near(Cone(), north), "smoothing off uses both current samples");
return failures == 0 ? 0 : 1;
