using System;
using System.Linq;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    public bool ModifiedTweaksOnly;
    private (int Shown, int Modified) tweakSummaryKey = (-1, -1);
    private string tweakSummary = "";

    private bool DrawTweaks(SystemConfig config) {
        var changed = false;
        var s = SettingsTheme.Scale;
        var modified = ModifiedTweaksOnly;
        if (SettingsTheme.Toggle("##modified-tweaks", ref modified, "Modified only"))
            ModifiedTweaksOnly = modified;
        ImGui.Spacing();
        var results = TweakCatalog.Find(config, Search, ModifiedTweaksOnly);
        var modifiedCount = 0;
        for (var i = 0; i < TweakCatalog.All.Count; i++)
            if (TweakCatalog.All[i].IsModified(config))
                modifiedCount++;
        if (tweakSummaryKey != (results.Length, modifiedCount)) {
            tweakSummaryKey = (results.Length, modifiedCount);
            tweakSummary = $"{results.Length} tweaks, {modifiedCount} modified";
        }
        ImGui.TextDisabled(tweakSummary);
        if (results.Length == 0)
            SettingsTheme.Helper("No tweaks match. Try another name or turn off Modified only.");
        foreach (var group in results.GroupBy(t => t.Group)) {
            ImGui.Spacing();
            ImGui.TextColored(AtlasTheme.WarmAccent, group.Key);
            ImGui.Separator();
            foreach (var tweak in group) {
                ImGui.PushID(tweak.Id);
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(16 * s, ImGui.GetFrameHeight()));
                AtlasIcons.Draw(ImGui.GetWindowDrawList(), pos + new Vector2(8 * s, ImGui.GetFrameHeight() / 2),
                    tweak.Icon, AtlasTheme.Secondary, 14 * s);
                ImGui.SameLine();
                var linked = Array.Exists(Entries, entry => entry.Path == tweak.ConfigPath);
                if (linked) {
                    ImGui.AlignTextToFramePadding();
                    ImGui.PushTextWrapPos();
                    ImGui.TextUnformatted(tweak.Name);
                    ImGui.PopTextWrapPos();
                }
                else {
                    var value = tweak.Get(config);
                    ImGui.BeginDisabled(tweak.Locked);
                    if (DrawSwitch("##toggle", tweak.Name, ref value) && !tweak.Locked) {
                        tweak.Set(config, value);
                        changed = true;
                    }
                    ImGui.EndDisabled();
                }
                DrawHelperLine(tweak.Description);
                if (tweak.IntegrationNote is { } note)
                    DrawHelperLine(note);
                if (tweak.ConfigureSection is not null && ChromeControls.TextButton("Configure", scale: s))
                    ConfigureTweak(tweak, config);
                if (!linked && tweak.IsModified(config)) {
                    if (tweak.ConfigureSection is not null && ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X
                        + ImGui.GetFrameHeight() <= ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X)
                        ImGui.SameLine();
                    if (ChromeControls.IconButton("##reset", AtlasIcons.Repeat, "Reset " + tweak.Name,
                        new Vector2(ImGui.GetFrameHeight()), s)) {
                        tweak.Reset(config);
                        changed = true;
                    }
                }
                ImGui.PopID();
            }
        }
        return changed;
    }

    public void ConfigureTweak(TweakDefinition tweak, SystemConfig? config = null) {
        if (tweak.ConfigureSection is null)
            return;
        SelectedSection = Array.IndexOf(Sections, tweak.ConfigureSection);
        var group = tweak.ConfigureGroup ?? "";
        var entry = Array.Find(Entries, e => e.Path == tweak.ConfigPath);
        var home = entry is null ? Home(tweak.ConfigureSection, group) : Home(entry.Section, entry.Group);
        SelectTab(home.Tab, home.Sub);
        Search = tweak.Locked ? group : "";
        if (entry is { Advanced: true } && config is not null)
            config.ShowAdvancedSettings = true;
    }

}
