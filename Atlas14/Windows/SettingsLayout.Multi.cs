using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private readonly Dictionary<string, ActionLabelCache> multiPreviews = [];

    private bool DrawMultiSelectRow(SystemConfig config, SettingsMultiSelect multi, float s, bool essentials) {
        ImGui.PushID(multi.Id);
        EditorLabel(multi.Label, 180 * s, AtlasTheme.ControlHeight * s);
        if (!essentials)
            ChromeControls.Tooltip(multi.Tooltip, scale: s);
        ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(280 * s, ImGui.GetContentRegionAvail().X)));
        var changed = DrawMultiSelectCombo(config, multi);
        if (essentials)
            DrawHelperLine(multi.Tooltip);
        ImGui.PopID();
        return changed;
    }

    private bool DrawMultiSelectCombo(SystemConfig config, SettingsMultiSelect multi) {
        if (!multiPreviews.TryGetValue(multi.Id, out var preview))
            multiPreviews.Add(multi.Id, preview = new());
        var s = SettingsTheme.Scale;
        var room = ImGui.CalcItemWidth() - 38 * s;
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding,
            new Vector2(10 * s, MathF.Max(0, (AtlasTheme.ControlHeight * s - ImGui.GetFontSize()) / 2)));
        var parent = ImGui.GetWindowDrawList();
        var center = ImGui.GetCursorScreenPos() + new Vector2(ImGui.CalcItemWidth() - 15 * s, ImGui.GetFrameHeight() / 2);
        var open = ImGui.BeginCombo("##multi", preview.Fit(multi.Summary(config), MathF.Max(1, room)),
            ImGuiComboFlags.NoArrowButton);
        ImGui.PopStyleVar();
        parent.AddTriangleFilled(center + new Vector2(-4, -2) * s, center + new Vector2(4, -2) * s,
            center + new Vector2(0, 3) * s, ImGui.GetColorU32(AtlasTheme.Secondary));
        var changed = false;
        if (open) {
            for (var i = 0; i < multi.ItemCount; i++) {
                var on = multi.IsOn(config, i);
                ImGui.PushID(i);
                if (DrawSwitch("##item", multi.ItemLabels[i], ref on)) {
                    multi.Set(config, i, on);
                    changed = true;
                }
                ImGui.PopID();
            }
            ImGui.EndCombo();
        }
        return changed;
    }
}
