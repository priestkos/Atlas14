using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private readonly Dictionary<string, ActionLabelCache> multiPreviews = [];

    private bool DrawMultiSelectRow(SystemConfig config, SettingsMultiSelect multi, float s, bool stacked, bool essentials) {
        ImGui.PushID(multi.Id);
        ImGui.TableNextRow(0, RowHeight(essentials, s));
        ImGui.TableNextColumn();
        var rowTop = ImGui.GetCursorPosY();
        ImGui.AlignTextToFramePadding();
        var cellWidth = ImGui.GetContentRegionAvail().X;
        ImGui.TextUnformatted(multi.Label);
        if (essentials)
            DrawHelperLine("multi-" + multi.Id, multi.Tooltip, cellWidth, rowTop, s);
        else
            ChromeControls.Tooltip(multi.Tooltip, scale: s);
        if (!stacked)
            ImGui.TableNextColumn();
        ImGui.SetNextItemWidth(-1);
        ImGui.BeginGroup();
        var changed = DrawMultiSelectCombo(config, multi);
        ImGui.EndGroup();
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
        var open = ImGui.BeginCombo("##multi", preview.Fit(multi.Summary(config), MathF.Max(1, room)),
            ImGuiComboFlags.NoArrowButton);
        ImGui.PopStyleVar();
        var min = ImGui.GetItemRectMin(); var max = ImGui.GetItemRectMax();
        var center = new Vector2(max.X - 15 * s, (min.Y + max.Y) / 2);
        ImGui.GetWindowDrawList().AddTriangleFilled(center + new Vector2(-4, -2) * s, center + new Vector2(4, -2) * s,
            center + new Vector2(0, 3) * s, ImGui.GetColorU32(AtlasTheme.Secondary));
        var changed = false;
        if (open) {
            for (var i = 0; i < multi.ItemCount; i++) {
                var on = multi.IsOn(config, i);
                ImGui.PushID(i);
                if (SettingsTheme.Toggle("##item", ref on, multi.ItemLabels[i])) {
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
