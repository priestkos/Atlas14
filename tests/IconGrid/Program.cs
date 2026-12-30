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
        Require(ImGui.Children == 0 && ImGui.Wraps == 0 && ImGui.NavSuppressed == 0, "unbalanced ImGui stack");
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
foreach (var label in new[] { "Moving##id", "##id" }) {
    Check($"switch focus, activation and guards: {label}", () => {
        var value = true;
        ImGui.Focus = label;
        Require(!FamilyInput.Switch(label, ref value) && value, "focus toggled switch");
        Require(ImGui.Native.SequenceEqual([label]) && ImGui.Rings.Single() == (new Vector2(43, 28), 14f), "focus must follow just the pill");
        Require(ImGui.Text.Contains("Moving") == label.StartsWith("Moving"), "wrong caption");
        ImGui.Activate = ImGui.Click = label;
        Require(FamilyInput.Switch(label, ref value) && !value && ImGui.Native.Count == 2, "expected one toggle");
        ImGui.Disabled = true;
        Require(!FamilyInput.Switch(label, ref value) && !value, "disabled switch changed");
        ImGui.Disabled = false;
        ImGui.Visible = false;
        Require(!FamilyInput.Switch(label, ref value) && !value, "hidden switch changed");
    });
}
foreach (var width in new[] { 400, 96 }) {
    Check($"native activation at width {width}", () => {
        ImGui.Width = width;
        ImGui.Activate = "Confirm import##action";
        Require(SecondaryControls.Button(ImGui.Activate) && ImGui.Native.SequenceEqual([ImGui.Activate]), "expected one native activation");
        Require(ImGui.Rings.Single().Radius == 12 && ImGui.Motion.Single() == ImGui.Activate, "outline or feedback missing");
        SecondaryControls.Button("Confirm import##filled", kind: KosLib.MaterialButton.Filled);
        Require(ImGui.Fills.Single() == 12 && ImGui.Rings.Count == 1, "filled action lost its style");
        ImGui.Disabled = true;
        Require(!SecondaryControls.Button(ImGui.Activate), "disabled action ran");
        ImGui.Disabled = false;
        ImGui.Visible = false;
        Require(!SecondaryControls.Button(ImGui.Activate), "hidden action ran");
    });
}
Check("action spacing and full narrow confirmation", () => {
    ImGui.Width = 184;
    SecondaryControls.Button("Cancel##mappy-icons", inline: true);
    Require(ImGui.Text.Contains("gap:8"), "exact fit did not use gap");
    ImGui.Text.Clear();
    ImGui.Size = new(100, 24);
    ImGui.Width = 183;
    SecondaryControls.Button("Cancel##mappy-icons", inline: true);
    Require(ImGui.Text.Count == 0, "narrow row did not break");
    ImGui.Width = 96;
    ImGui.Click = "Confirm import 12 settings";
    Require(SecondaryControls.Button(ImGui.Click) && ImGui.Text.Contains(ImGui.Click), "confirmation lost text or target");
});
Check("partly clipped actions do not dispatch", () => {
    ImGui.Click = "Place";
    ImGui.ClipBottom = 23;
    Require(!SecondaryControls.Button("Place", requireFullHeight: true), "bottom clipped");
    ImGui.ClipBottom = 24;
    ImGui.ClipTop = 1;
    Require(!SecondaryControls.Button("Place", requireFullHeight: true), "top clipped");
    ImGui.ClipTop = 0;
    Require(SecondaryControls.Button("Place", requireFullHeight: true), "full button blocked");
});
static string PanelPath(string panel, [global::System.Runtime.CompilerServices.CallerFilePath] string source = "") =>
    Path.Combine(Path.GetDirectoryName(source)!, "../../Atlas14/Windows", panel + ".cs");
foreach (var panel in new[] { "SettingsProfilesDrawing", "SettingsWindowPresets", "SettingsMappyImportPanel",
    "SettingsPinImport", "ConfigurationWindow.Markers", "FlagHistoryWindow", "SettingsQuestLogJournal" }) {
    Check(panel + " family controls", () => {
        var source = File.ReadAllText(PanelPath(panel));
        Require(!source.Contains("ImGui.Checkbox(") && !source.Contains("ImGui.Button(") && !source.Contains("ImGui.SmallButton(")
            && !source.Contains("ChromeControls.TextButton("), "legacy action");
        Require(panel == "SettingsQuestLogJournal" ? source.Contains("ref config.QuestLogReplaceJournal,")
            : source.Contains("SecondaryControls.Button("), "missing family control");
        if (panel == "SettingsPinImport") Require(source.Contains("&& travel.Click(key)") && source.Contains("ImGui.BeginDisabled(fresh == 0)"), "pin guards");
        if (panel == "SettingsProfilesDrawing") Require(source.Contains("&& deleteConfirm.Click(deleteKey)"), "delete guard");
        if (panel == "SettingsMappyImportPanel") Require(source.Contains("import && confirm.Click(ConfirmKey)"), "import guard");
        if (panel == "FlagHistoryWindow") Require(source.Contains("ImRaii.Disabled(flag.IsFlagSet())") && source.Contains("GetFrameHeight()"), "flag guard or sizing");
    });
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
Check("family actions and switches keep their targets", () => {
    ImGui.ToggleHide = true;
    Require(IconOverridesPanel.Draw(config) && config.IconOverrides[71103].Hide, "hide not applied");
    Require(ImGui.Switches.SequenceEqual(["Hide this icon", "Show its tooltip", "Allow clicks on it"]), "missing family switches");
    Require(ImGui.Actions.Contains("Reset this icon") && ImGui.Motion.Contains("Reset this icon"), "missing animated action");
    ImGui.ToggleHide = false;
    ImGui.Click = "Reset this icon";
    Require(IconOverridesPanel.Draw(config) && config.IconOverrides.Count == 0, "reset not applied");
});
Check("empty import blocks copy but permits cancel", () => {
    var field = typeof(IconOverridesPanel).GetField("mappyFound", global::System.Reflection.BindingFlags.Static
        | global::System.Reflection.BindingFlags.NonPublic)!;
    field.SetValue(null, new Dictionary<uint, IconOverride>());
    ImGui.Click = "Copy 0 icon settings";
    Require(!IconOverridesPanel.Draw(config) && field.GetValue(null) != null, "disabled copy ran");
    ImGui.Click = "Cancel##mappy-icons";
    Require(!IconOverridesPanel.Draw(config) && field.GetValue(null) == null, "cancel blocked");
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
