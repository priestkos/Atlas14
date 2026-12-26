using System.Numerics;
using Atlas14.Classes;
using Atlas14.Data;
using Atlas14.Rendering;
using Atlas14.Windows;
using Dalamud.Bindings.ImGui;

// Exercise the actual settings panel off-game. Only texture availability and ImGui IO are substitutes.
var config = new SystemConfig();
void Check(string name, Action test) {
    ImGui.Reset();
    try {
        test();
        Require(ImGui.Children == 0 && ImGui.Wraps == 0, "unbalanced ImGui stack");
        Console.WriteLine("PASS " + name);
    }
    catch (Exception e) {
        Console.WriteLine($"FAIL {name}: {e.Message}");
        Environment.ExitCode = 1;
    }
}
void Require(bool ok, string message) {
    if (!ok) throw new Exception(message);
}
IconOverridesSeen.Note(60443);
Check("known texture", () => {
    IconOverridesPanel.Draw(config);
    Require(ImGui.Images == 1, "known icon not drawn");
});
IconOverridesSeen.Note(71103);
IconOverridesSeen.Note(72000);
Check("missing texture remains selectable and later rows draw", () => {
    ImGui.Click = "##icon-71103";
    IconOverridesPanel.Draw(config);
    Require(ImGui.Images == 2 && ImGui.Placeholders == 1 && ImGui.Text.Contains("Icon 71103")
        && ImGui.Cells.Contains("##icon-72000"), "missing icon interrupted drawing");
});
Check("same count profile switch", () => {
    config.IconOverrides = new() { [10] = new() };
    IconOverridesPanel.Draw(config);
    ImGui.Cells.Clear();
    config.IconOverrides = new() { [20] = new() };
    IconOverridesPanel.Draw(config);
    Require(ImGui.Cells.Contains("##icon-20") && !ImGui.Cells.Contains("##icon-10"), "stale override ids");
});
Check("null override", () => {
    config.IconOverrides = new() { [71103] = null! };
    IconOverridesPanel.Draw(config);
});
Check("unwind on unexpected error", () => {
    ImGui.Throw = true;
    try { IconOverridesPanel.Draw(config); }
    catch (InvalidOperationException) { return; }
    throw new Exception("failure injection did not run");
});
Check("full list does not claim an unsaved edit", () => {
    config.IconOverrides = Enumerable.Range(1, IconOverrides.MaxEntries).ToDictionary(i => (uint)i, _ => new IconOverride { Hide = true });
    ImGui.ToggleHide = true;
    Require(!IconOverridesPanel.Draw(config) && ImGui.Text.Any(t => t.Contains("limit")), "missing limit feedback");
});
Check("clipped cells do not request textures", () => {
    ImGui.Visible = false;
    IconOverridesPanel.Draw(config);
    Require(ImGui.Lookups == 0, $"{ImGui.Lookups} hidden lookups");
});

Check("import only counts the overrides that fit", () => {
    typeof(IconOverridesPanel).GetField("mappyFound", global::System.Reflection.BindingFlags.Static
        | global::System.Reflection.BindingFlags.NonPublic)!.SetValue(null, new Dictionary<uint, IconOverride> {
            [1] = new() { Scale = 2 }, [5000] = new() { Scale = 3 },
        });
    ImGui.Click = "Copy 2 icon settings";
    Require(IconOverridesPanel.Draw(config) && config.IconOverrides[1].Scale == 2
        && !config.IconOverrides.ContainsKey(5000) && ImGui.Text.Any(t => t.Contains("Copied 1 of 2")), "wrong import count");
});
