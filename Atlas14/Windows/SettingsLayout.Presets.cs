using System;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using KosLib;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private static bool DrawPresetRow(SystemConfig config, SettingsPreset preset, float s, bool essentials) {
        using var id = ImRaii.PushId(preset.Id);
        var current = preset.Current(config);
        var swatches = MarkerColors.IsCustomPath(preset.Id);
        var gap = MathF.Max(ImGui.GetStyle().ItemSpacing.X, 8 * s);
        var width = current == SettingsPreset.Custom ? ImGui.CalcTextSize("Custom").X + gap : 0;
        foreach (var name in preset.ChoiceLabels)
            width += SecondaryControls.Width(name) + (swatches ? 16 * s : 0) + gap;
        EditorLabel(preset.Label, width - gap);
        if (!essentials)
            ChromeControls.Tooltip(preset.Tooltip, scale: s);
        var pressed = -1;
        ImGui.BeginGroup();
        for (var i = 0; i < preset.ChoiceCount; i++) {
            using var choice = ImRaii.PushId(i);
            var kind = current == i ? MaterialButton.Filled : MaterialButton.Outlined;
            if (SecondaryControls.Button(preset.ChoiceLabels[i], inline: i > 0, kind: kind,
                swatch: swatches ? preset.ChoiceColor(i) : null))
                pressed = i;
            if (preset.ChoiceTips[i] is { } tip)
                ChromeControls.Tooltip(tip, scale: s);
        }
        if (current == SettingsPreset.Custom) {
            SecondaryControls.ContinueRow(ImGui.CalcTextSize("Custom").X);
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted("Custom");
        }
        ImGui.EndGroup();
        var changed = ApplyPresetChoice(config, preset, pressed);
        if (essentials) {
            if (preset.Id == "map-fade" && FadeEditor(config) is { } opacity) {
                using var editor = ImRaii.PushId(opacity.Path);
                EditorLabel(opacity.Label, 180 * s);
                ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(280 * s, ImGui.GetContentRegionAvail().X)));
                changed |= opacity.Draw(config);
            }
            DrawHelperLine(preset.Tooltip);
        }
        return changed;
    }

    private static bool ApplyPresetChoice(SystemConfig config, SettingsPreset preset, int pressed) {
        if (pressed < 0 || pressed >= preset.ChoiceCount || pressed == preset.Current(config))
            return false;
        preset.Apply(config, pressed);
        return true;
    }
}
