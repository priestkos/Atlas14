using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    internal const int MaxChipChoices = 4;
    private const string CustomLabel = "Custom";

    private sealed class PresetControls(SettingsPreset preset) {
        public readonly string[] Names = [.. preset.ChoiceLabels, CustomLabel];
    }

    private readonly Dictionary<string, PresetControls> presetControls = [];

    private bool DrawPresetRow(SystemConfig config, SettingsPreset preset, float s, bool stacked, bool essentials) {
        ImGui.PushID(preset.Id);
        ImGui.TableNextRow(0, RowHeight(essentials, s));
        ImGui.TableNextColumn();
        var rowTop = ImGui.GetCursorPosY() + MathF.Max(0, (RowHeight(false, s) - ChipFaces.Compact.Height * s) / 2);
        ImGui.SetCursorPosY(rowTop);
        ImGui.AlignTextToFramePadding();
        var cellStart = ImGui.GetCursorScreenPos();
        var cellWidth = ImGui.GetContentRegionAvail().X;
        var current = preset.Current(config);
        if (current == SettingsPreset.Custom) {
            using var font = SettingsTheme.Font(12);
            var width = ImGui.CalcTextSize(CustomLabel).X;
            ImGui.SetCursorScreenPos(new(cellStart.X + MathF.Max(0, cellWidth - width), cellStart.Y));
            ImGui.TextColored(AtlasTheme.Secondary, CustomLabel);
            ImGui.SetCursorScreenPos(cellStart);
        }
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(preset.Label);
        if (essentials)
            DrawHelperLine("preset-" + preset.Id, preset.Tooltip, cellWidth, rowTop, s);
        else
            ChromeControls.Tooltip(preset.Tooltip, scale: s);
        if (!stacked) {
            ImGui.TableNextColumn();
            ImGui.SetCursorPosY(rowTop);
        }
        ImGui.SetNextItemWidth(-1);
        ImGui.BeginGroup();
        var changed = DrawPresetChoices(config, preset, current, s);
        ImGui.EndGroup();
        ImGui.PopID();
        return changed;
    }

    private bool DrawPresetChoices(SystemConfig config, SettingsPreset preset, int current, float scale) {
        if (!presetControls.TryGetValue(preset.Id, out var controls))
            presetControls.Add(preset.Id, controls = new(preset));
        var count = preset.ChoiceCount;
        if (count > MaxChipChoices) {
            var selected = current == SettingsPreset.Custom ? count : current;
            if (!ChromeControls.Combo("##preset", ref selected, controls.Names, scale) || selected >= count
                || selected == current)
                return false;
            preset.Apply(config, selected);
            return true;
        }
        var changed = false;
        for (var i = 0; i < count; i++) {
            ImGui.PushID(i);
            var clicked = TextTab(preset.ChoiceLabels[i], i == current, i == 0, scale);
            if (preset.ChoiceTips[i] is { } tip)
                ChromeControls.Tooltip(tip, scale: scale);
            if (MarkerColors.IsCustomPath(preset.Id)) {
                var swatchMin = ImGui.GetItemRectMin();
                var swatchMax = ImGui.GetItemRectMax();
                ImGui.GetWindowDrawList().AddRectFilled(
                    new(swatchMin.X + 6 * scale, swatchMax.Y - 4 * scale),
                    new(swatchMax.X - 6 * scale, swatchMax.Y - 2 * scale),
                    ImGui.GetColorU32(preset.ChoiceColor(i)));
            }
            ImGui.PopID();
            if (clicked && i != current) {
                preset.Apply(config, i);
                changed = true;
            }
        }
        return changed;
    }
}
