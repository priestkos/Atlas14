using System;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public static class SettingsWindowPresets {
    private static WindowPreset? editing;
    private static string name = "";
    public static bool Draw(SystemConfig config) {
        var settings = config.WindowPresetOptions;
        var controller = MapDrawContext.Current.WindowPresets;
        var changed = false;
        if (editing == null || settings.Find(editing.Slot) != editing) {
            editing = settings.Presets.Count > 0 ? settings.Presets[0] : null;
            name = editing?.Name ?? "";
        }
        var width = MathF.Max(1, ImGui.GetContentRegionAvail().X);
        SettingsLayout.EditorLabel("Open map at", 260 * SettingsTheme.Scale);
        changed |= Choice("##window-open-at", settings, ref settings.OpenAt, "Last position (default)");
        SettingsLayout.EditorLabel("In duties / instances", 260 * SettingsTheme.Scale);
        changed |= Choice("##window-duty-at", settings, ref settings.DutyOpenAt, "Use Open map at (default)");
        var first = true;
        foreach (var preset in settings.Presets) {
            ImGui.PushID(preset.Slot);
            if (SettingsProfilesDrawing.NameChip("##preset-chip", preset.Name, ReferenceEquals(editing, preset), width, !first)) {
                editing = preset;
                name = preset.Name;
            }
            ImGui.PopID();
            first = false;
        }
        ImGui.BeginDisabled(settings.Presets.Count >= WindowPresetSettings.Limit);
        if (SecondaryControls.Button("Save current as preset", kind: KosLib.MaterialButton.Filled))
            changed |= controller.SaveCurrent(config);
        ImGui.EndDisabled();
        if (settings.Presets.Count >= WindowPresetSettings.Limit)
            UnavailableDrawing.Control(UnavailableReason.Action(UnavailableAction.PresetsFull), SettingsTheme.Scale);
        if (editing != null && settings.Find(editing.Slot) == editing) {
            ImGui.SetNextItemWidth(width);
            ImGui.InputText("##window-preset-name", ref name, 80);
            if (SecondaryControls.Button("Apply preset", kind: KosLib.MaterialButton.Filled))
                controller.Request(editing.Slot);
            if (SecondaryControls.Button("Rename", inline: true)) {
                editing.Name = WindowPresetSettings.CleanName(name, editing.Slot);
                name = editing.Name;
                changed = true;
            }
            if (SecondaryControls.Button("Delete", inline: true)) {
                changed |= SettingsUndo.DeletePreset(config, editing.Slot, ImGui.GetTime(), controller);
                editing = null;
            }
        }
        if (FamilyInput.ResetButton("##reset-window-presets", "Reset window presets", caption: true)) {
            changed |= SettingsUndo.ResetPresets(config, ImGui.GetTime(), controller);
            editing = null;
        }
        if (changed)
            controller.Changed();
        return changed;
    }

    private static bool Choice(string id, WindowPresetSettings settings, ref int slot, string fallback) {
        var changed = false;
        ImGui.SetNextItemWidth(MathF.Max(1, ImGui.GetContentRegionAvail().X));
        if (ImGui.BeginCombo(id, settings.Find(slot)?.Name ?? fallback)) {
            if (ChromeControls.Selectable(fallback, slot == 0, scale: SettingsTheme.Scale)) {
                slot = 0;
                changed = true;
            }
            foreach (var preset in settings.Presets) {
                ImGui.PushID(preset.Slot);
                if (ChromeControls.Selectable(preset.Name + "###choice", slot == preset.Slot, scale: SettingsTheme.Scale)) {
                    slot = preset.Slot;
                    changed = true;
                }
                ImGui.PopID();
            }
            ImGui.EndCombo();
        }
        return changed;
    }
}