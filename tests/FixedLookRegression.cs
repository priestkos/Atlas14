// dotnet run --file tests/FixedLookRegression.cs -c Debug
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
using System.Security.Cryptography;
using Atlas14.Rendering;
using Atlas14.Data;
using System.Text.Json;

var dev = Environment.GetEnvironmentVariable("DALAMUD_HOME") ?? Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "addon", "Hooks", "dev");
System.Runtime.Loader.AssemblyLoadContext.Default.Resolving += (context, name) => {
    var file = Path.Combine(dev, name.Name + ".dll");
    return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
};

var assembly = typeof(AtlasTheme).Assembly;
var fonts = assembly.GetManifestResourceNames().Where(n => n.EndsWith(".ttf", StringComparison.OrdinalIgnoreCase)).Order().ToArray();
if (!fonts.SequenceEqual(["Atlas14.Assets.Fonts.Icons.icons.ttf", "KosLib.Fonts.Libron-Regular.ttf"]))
    throw new Exception($"Expected icons + Libron only; found {fonts.Length} fonts.");
foreach (var (name, path) in new[] {
    (fonts[0], "Atlas14/Assets/Fonts/Icons/icons.ttf"), (fonts[1], "KosLib/fonts/Libron-Regular.ttf") }) {
    using var actual = assembly.GetManifestResourceStream(name)!;
    using var source = File.OpenRead(path);
    if (!SHA256.HashData(actual).SequenceEqual(SHA256.HashData(source))) throw new Exception(name);
}
foreach (var type in new[] { "KosLib.KosFontPicker", "KosLib.KosFonts" })
    if (assembly.GetType(type) != null) throw new Exception(type);
Console.WriteLine("PASS fixed text and icon resources");

var options = Atlas14.Compat.Configuration.Configuration.SerializerOptions;
var config = new SystemConfig { AccentColor = new(.25f, .5f, .75f, 1) };
var legacy = JsonSerializer.Serialize(config, options).Insert(1, "\"SettingsPalette\":2,\"SettingsFont\":44,");
var restored = JsonSerializer.Deserialize<SystemConfig>(legacy, options)!;
var saved = JsonSerializer.Serialize(restored, options);
if (restored.AccentColor != config.AccentColor || saved.Contains("SettingsPalette") || saved.Contains("SettingsFont"))
    throw new Exception("Legacy choices must disappear without changing the map accent.");
var colours = assembly.GetType("Atlas14.Rendering.SettingsColours", true)!;
var kos = assembly.GetType("KosLib.MaterialKos", true)!;
var accent = Enum.Parse(assembly.GetType("KosLib.KosAccent", true)!, "KosMos");
var expected = kos.GetMethod("Scheme")!.Invoke(null, [accent, false]);
if (expected is null || !expected.Equals(colours.GetProperty("Scheme")?.GetValue(null)))
    throw new Exception("Expected the dark K’os Mos scheme.");
Console.WriteLine("PASS fixed settings colours and legacy map accent");

var budget = new FontAtlasBudget(FontAtlasBudget.MaximumTextHandles, FontAtlasBudget.MaximumArea / 2);
foreach (var size in TextDrawing.Sizes)
    if (!budget.Reserve(0, size, FontAtlasBudget.TextGlyphs))
        throw new Exception($"Full map cache could starve settings at {size}px");
foreach (var (source, output) in new[] {
    ("KosLib/fonts/NOTICE.txt", "KosFonts/NOTICE.txt"),
    ("Atlas14/Assets/Fonts/Icons/LICENSE-Lucide.txt", "Assets/Fonts/Icons/LICENSE-Lucide.txt"),
    ("Atlas14/Assets/Fonts/Icons/LICENSE-Phosphor.txt", "Assets/Fonts/Icons/LICENSE-Phosphor.txt") }) {
    if (!File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, output))))
        throw new Exception(output);
}
Console.WriteLine("PASS shared text size budget and font licences");
