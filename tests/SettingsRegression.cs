// Run in an isolated checkout with the Dalamud dev distribution: dotnet run --file tests/SettingsRegression.cs
#:project ../Atlas14/Atlas14.csproj
#:property TargetFramework=net10.0-windows
#:property PublishAot=false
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
var resources = assembly.GetManifestResourceNames().Where(x => x.StartsWith("KosLib.Fonts.")).ToArray();
Check(resources.Length == 44, "All bundled Settings faces embedded once");
var fonts = assembly.GetType("Atlas14.Rendering.SettingsFaces", true)!;
var open = fonts.GetMethod("Open")!;
var labels = (string[])fonts.GetField("Labels")!.GetValue(null)!;
foreach (var (label, index) in labels.Select((label, index) => (label, index))) {
    using var stream = (Stream)open.Invoke(null, [index])!;
    if (index != 2) {
        var key = index == 1 ? "AtkinsonHyperlegible" : label.Replace(' ', '_');
        using var expected = assembly.GetManifestResourceStream($"KosLib.Fonts.{key}-Regular.ttf")!;
        Check(System.Security.Cryptography.SHA256.HashData(stream).SequenceEqual(System.Security.Cryptography.SHA256.HashData(expected)), $"Saved face {index} opens {key}");
        stream.Position = 0;
    }
    using var reader = new BinaryReader(stream);
    Check(reader.ReadUInt32() == 0x100 && stream.Length > 1024, $"Readable TrueType: {label}");
}
var config = new SystemConfig { ZoomLocked = true };
foreach (var (path, count) in new[] { ("SettingsPalette", 4), ("SettingsFont", 45) }) {
    var row = SettingsLayout.Entries.SingleOrDefault(e => e.Path == path);
    Check(row?.ChoiceCount == count && row.Visible(config), $"{path} catalog choices");
    if (row is null) continue;
    Check((int)row.Value(config) == 0, $"{path} defaults to first choice");
    row.Set(config, count - 1);
    var saved = ProfileManager.Save(config, path);
    SettingsLayout.Reset(config, "Appearance");
    Check((int)row.Value(config) == 0, $"{path} reset");
    Check(ProfileManager.Apply(config, saved) > 0 && (int)row.Value(config) == count - 1, $"{path} profile");
    row.Reset(config, new SystemConfig());
}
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
config.NeutralFrame = false;
config.FramePreset = Atlas14.Rendering.FramePreset.Hairline;
config.RingThickness = 8;
Check(SettingsLayout.Find(config, "Appearance", "RingThickness").Length > 0, "Ring thickness starts visible");
SettingsLayout.Reset(config, "Appearance");
Check(config.RingThickness == new SystemConfig().RingThickness, "Appearance reset restores initially visible ring settings");
config.NeutralFrame = false;
config.FramePreset = Atlas14.Rendering.FramePreset.Hairline;
config.RingThickness = 8;
SettingsLayout.ResetPage(config, SettingsLayout.AppearanceTab, -1);
Check(config.RingThickness == new SystemConfig().RingThickness, "Whole tab reset restores initially visible ring settings");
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
