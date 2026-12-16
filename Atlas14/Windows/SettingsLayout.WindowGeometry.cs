using System;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private const string GeometryLabel = "Window size and position", ResetGeometryLabel = "Reset window position and size";
#if ATLAS14_PREVIEW
    public Vector4 TestResetWindow;
#endif

    internal static bool GeometryMatches(string search) =>
        NamesMatch(search, "window size position geometry reset recover lost off-screen offscreen");

    private bool DrawWindowGeometry(SystemConfig config, bool searching, float scale) {
        if (searching)
            ImGui.SetNextItemOpen(true, ImGuiCond.Always);
        var open = SectionHeader.Settings("##group-Window geometry", GeometryLabel, AtlasIcons.LayoutGrid, true, scale);
#if ATLAS14_PREVIEW
        TestGroups.Add("Window geometry");
#endif
        if (!open)
            return false;
        var cardStart = ImGui.GetCursorScreenPos();
        var changed = false;
        if (ImGui.BeginTable("rows-Window geometry", 1, ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.PadOuterX)) {
            ImGui.TableNextRow(0, AtlasTheme.ControlHeight * scale);
            ImGui.TableNextColumn();
            changed = ResetWindowButton(config, scale);
            ImGui.EndTable();
        }
        var bottom = ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y;
        ImGui.GetWindowDrawList().AddRect(cardStart,
            new Vector2(cardStart.X + ImGui.GetContentRegionAvail().X, bottom),
            ImGui.GetColorU32(AtlasTheme.Border), AtlasTheme.Radius.Card * scale);
        ImGui.Spacing();
        return changed;
    }

    private bool ResetWindowButton(SystemConfig config, float scale) {
        var clicked = ChromeControls.TextButton(ResetGeometryLabel, new Vector2(ImGui.GetContentRegionAvail().X, 0),
            scale: scale);
#if ATLAS14_PREVIEW
        TestResetWindow = new(ImGui.GetItemRectMin().X, ImGui.GetItemRectMin().Y, ImGui.GetItemRectMax().X,
            ImGui.GetItemRectMax().Y);
#endif
        if (clicked)
            MapDrawContext.Current.WindowPresets.ResetCurrent(config);
        return clicked;
    }

    private bool DrawWindowGeometryClassic(SystemConfig config) {
        if (!ImGui.CollapsingHeader(GeometryLabel, ImGuiTreeNodeFlags.DefaultOpen))
            return false;
        var clicked = ImGui.Button(ResetGeometryLabel);
#if ATLAS14_PREVIEW
        TestResetWindow = new(ImGui.GetItemRectMin().X, ImGui.GetItemRectMin().Y, ImGui.GetItemRectMax().X,
            ImGui.GetItemRectMax().Y);
#endif
        if (clicked)
            MapDrawContext.Current.WindowPresets.ResetCurrent(config);
        ImGui.Spacing();
        return clicked;
    }
}
