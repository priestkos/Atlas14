// dotnet run --file tests/SettingsFamilyRegression.cs -c Debug
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Numerics;
using System.Reflection;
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

var theme = typeof(SettingsTheme);
Check(File.ReadAllText("Atlas14/Windows/SettingsTheme.cs").Contains("FamilyInput.Switch(SwitchCaption(id, label), ref value)"),
    "Settings switches route the full caption to the navigable control");
Check(File.ReadAllText("Atlas14/Rendering/ChromeControls.cs").Contains("ImGui.Button(id, size)"),
    "Chrome input uses a native navigable button");
var spacing = theme.GetMethod("TitleSpacing", BindingFlags.Static | BindingFlags.NonPublic);
foreach (var (current, scale, expected) in new[] { (4f, 1f, 8f), (6f, 1.5f, 12f), (20f, 2f, 20f) })
    Check(spacing?.Invoke(null, [new Vector2(current, 3), scale]) is Vector2 result && result == new Vector2(expected, 3),
        $"Title button spacing at {scale}x: {current} -> {expected}, preserving Y");
var caption = theme.GetMethod("SwitchCaption", BindingFlags.Static | BindingFlags.NonPublic);
foreach (var (id, label, expected) in new[] {
    ("##value", (string?)null, "##value"), ("##value", "Moving", "Moving##value"), ("flag", "Always", "Always##flag") })
    Check((string?)caption?.Invoke(null, [id, label]) == expected, $"Switch caption: {expected}");

{
    var colours = theme.Assembly.GetType("Atlas14.Rendering.SettingsColours", true)!;
    var scheme = colours.GetProperty("Scheme")!.GetValue(null)!;
    double L(string role) {
        var c = (Vector4)scheme.GetType().GetProperty(role)!.GetValue(scheme)!;
        static double Linear(float v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
        return .2126 * Linear(c.X) + .7152 * Linear(c.Y) + .0722 * Linear(c.Z) + .05;
    }
    var ratio = new[] { "Surface", "SurfaceContainerHighest", "SecondaryContainer" }.Min(bg => L("OnSurface") / L(bg));
    Check(ratio >= 4.5, $"K’os Mos body, input and selected text minimum: {ratio:F2}:1");
    var primary = L("Primary");
    var pillRatio = Math.Min(primary / L("Surface"), Math.Max(primary / .05, 1.05 / primary));
    Check(pillRatio >= 4.5, $"Outlined and selected preset text at rest: {pillRatio:F2}:1 minimum");
}
var combo = theme.Assembly.GetType("Atlas14.Rendering.ChromeControls", true)!
    .GetMethod("ComboPreview", BindingFlags.Static | BindingFlags.NonPublic);
string[] names = ["Normal", "Large", "Larger"];
foreach (var (items, selected, expected) in new[] {
    (Array.Empty<string>(), 0, ""), (names, -1, "Normal"), (names, 1, "Large"), (names, 10, "Larger") })
    Check((string?)combo?.Invoke(null, [items, selected]) == expected, $"Combo preview: {items.Length} choices, index {selected}");
var rows = File.ReadAllText("Atlas14/Windows/SettingsLayout.Chrome.cs");
Check(!rows.Contains("AtlasTheme.ControlHeight") && rows.Contains("ImGui.AlignTextToFramePadding()"),
    "Native Text size combo and slider labels use the current frame padding, not map chrome height");
var presets = File.ReadAllText("Atlas14/Windows/SettingsLayout.Presets.cs");
var multi = File.ReadAllText("Atlas14/Windows/SettingsLayout.Multi.cs");
Check(!multi.Contains("AtlasTheme.ControlHeight") && multi.Contains("ImGui.GetStyle().FramePadding.Y")
    && !presets.Contains("AtlasTheme.ControlHeight"), "Multi-selects and preset labels use native frame height");
foreach (var editor in new[] { "ConfigurationWindow.Markers", "SettingsWindowPresets" })
    Check(File.ReadAllText($"Atlas14/Windows/{editor}.cs").Contains("SettingsLayout.EditorLabel("),
        $"{editor} aligns custom fields and reflows on narrow windows");
Check(!presets.Contains("TabItem") && !presets.Contains("TabBar") && !presets.Contains("ChromeControls.Combo")
    && presets.Contains("SecondaryControls.Button(") && presets.Contains("MaterialButton.Filled")
    && presets.Contains("MaterialButton.Outlined"), "Preset choices stay selected family buttons at narrow widths");
foreach (var file in new[] { "SettingsLayout.Atlas", "SettingsLayout.WindowGeometry", "SettingsLayout.Resets",
    "ConfigurationWindow.Markers", "SettingsWindowPresets", "SettingsIconOverrides", "SettingsProfilesDrawing" }) {
    var source = File.ReadAllText($"Atlas14/Windows/{file}.cs");
    Check(source.Contains("FamilyInput.ResetButton(") == (file == "SettingsLayout.Resets") && !source.Contains("AtlasIcons.Repeat") && !source.Contains("revertArmed"),
        $"{file} respects centralized bin resets");
}
return failures;
