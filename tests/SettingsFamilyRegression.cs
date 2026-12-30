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

var colours = theme.Assembly.GetType("Atlas14.Rendering.SettingsColours", true)!;
var get = colours.GetMethod("Get")!;
var names = (string[])colours.GetField("Labels")!.GetValue(null)!;
Check(names.SequenceEqual(["Dusk", "Ledger", "Signal", "K’os Mos"]), "Stable palette IDs");
foreach (var i in Enumerable.Range(0, names.Length)) {
    var scheme = get.Invoke(null, [i])!;
    double L(string role) {
        var c = (Vector4)scheme.GetType().GetProperty(role)!.GetValue(scheme)!;
        static double Linear(float v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
        return .2126 * Linear(c.X) + .7152 * Linear(c.Y) + .0722 * Linear(c.Z) + .05;
    }
    var ratio = new[] { "Surface", "SurfaceContainerHighest", "SecondaryContainer" }.Min(bg => L("OnSurface") / L(bg));
    Check(ratio >= 4.5, $"{names[i]} body, input and selected text minimum: {ratio:F2}:1");
}
var combo = theme.Assembly.GetType("Atlas14.Rendering.ChromeControls", true)!
    .GetMethod("ComboPreview", BindingFlags.Static | BindingFlags.NonPublic);
foreach (var (items, selected, expected) in new[] {
    (Array.Empty<string>(), 0, ""), (names, -1, "Dusk"), (names, 2, "Signal"), (names, 10, "K’os Mos") })
    Check((string?)combo?.Invoke(null, [items, selected]) == expected, $"Combo preview: {items.Length} choices, index {selected}");
return failures;
