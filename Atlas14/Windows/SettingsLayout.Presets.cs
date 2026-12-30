using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    internal const int MaxChipChoices = 4;
    private const string CustomLabel = "Custom";

    private sealed class PresetControls(SettingsPreset preset) {
        public readonly string[] Names = [.. preset.ChoiceLabels, CustomLabel];
        public readonly string[] Tabs = MarkerColors.IsCustomPath(preset.Id)
            ? Array.ConvertAll(preset.ChoiceLabels, name => name + "    ") : preset.ChoiceLabels;
    }

    private readonly Dictionary<string, PresetControls> presetControls = [];

    private bool DrawPresetRow(SystemConfig config, SettingsPreset preset, float s, bool essentials) {
        using var id = ImRaii.PushId(preset.Id);
        if (!presetControls.TryGetValue(preset.Id, out var controls))
            presetControls.Add(preset.Id, controls = new(preset));
        var current = preset.Current(config);
        var count = preset.ChoiceCount;
        var selected = current == SettingsPreset.Custom ? count : current;
        var style = ImGui.GetStyle();
        var padding = 2 * style.FramePadding.X + style.ItemInnerSpacing.X;
        var width = current == SettingsPreset.Custom ? ImGui.CalcTextSize(CustomLabel).X + padding : 0;
        foreach (var name in controls.Tabs)
            width += ImGui.CalcTextSize(name).X + padding;
        var dropdown = count > MaxChipChoices || width > ImGui.GetContentRegionAvail().X;
        EditorLabel(preset.Label, dropdown ? 180 * s : width, dropdown ? AtlasTheme.ControlHeight * s : 0);
        if (!essentials)
            ChromeControls.Tooltip(preset.Tooltip, scale: s);
        ImGui.BeginGroup();
        var changed = DrawPresetChoices(config, preset, controls, selected, dropdown, s);
        ImGui.EndGroup();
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

    private static bool DrawPresetChoices(SystemConfig config, SettingsPreset preset, PresetControls controls,
        int selected, bool dropdown, float scale) {
        var count = preset.ChoiceCount;
        if (dropdown) {
            ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(280 * scale, ImGui.GetContentRegionAvail().X)));
            if (!ChromeControls.Combo("##preset", ref selected, selected == count ? controls.Names : preset.ChoiceLabels, scale))
                return false;
            return ApplyPresetChoice(config, preset, selected);
        }
        using var bar = ImRaii.TabBar("##preset", ImGuiTabBarFlags.FittingPolicyScroll);
        if (!bar)
            return false;
        var pressed = -1;
        for (var i = 0; i < count; i++) {
            var flags = i == selected ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
            if (ImGui.BeginTabItem(controls.Tabs[i], flags))
                ImGui.EndTabItem();
            if (TabPressed())
                pressed = i;
            if (preset.ChoiceTips[i] is { } tip)
                ChromeControls.Tooltip(tip, scale: scale);
            if (MarkerColors.IsCustomPath(preset.Id) && ImGui.IsItemVisible()) {
                var min = ImGui.GetItemRectMin();
                var max = ImGui.GetItemRectMax();
                var center = new Vector2(max.X - ImGui.GetStyle().FramePadding.X - 4 * scale, (min.Y + max.Y) / 2);
                ImGui.GetWindowDrawList().AddCircleFilled(center, 4 * scale, ImGui.GetColorU32(preset.ChoiceColor(i)));
            }
        }
        if (selected == count && ImGui.BeginTabItem(CustomLabel, ImGuiTabItemFlags.SetSelected))
            ImGui.EndTabItem();
        return ApplyPresetChoice(config, preset, pressed);
    }

    // ImGui also selects tabs on first display and after filtering. Neither is consent to apply a preset.
    private static bool ApplyPresetChoice(SystemConfig config, SettingsPreset preset, int pressed) {
        if (pressed < 0 || pressed >= preset.ChoiceCount || pressed == preset.Current(config))
            return false;
        preset.Apply(config, pressed);
        return true;
    }
}