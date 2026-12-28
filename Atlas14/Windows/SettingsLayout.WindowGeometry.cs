using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private const string GeometryLabel = "Window size and position", ResetGeometryLabel = "Reset window position and size";

    internal static bool GeometryMatches(string search) =>
        NamesMatch(search, "window size position geometry reset recover lost off-screen offscreen");

    private bool DrawWindowGeometry(SystemConfig config, bool searching, float scale) {
        if (searching)
            ImGui.SetNextItemOpen(true, ImGuiCond.Always);
        var open = SectionHeader.Settings("##group-Window geometry", GeometryLabel, AtlasIcons.LayoutGrid, true, scale);
        if (!open)
            return false;
        var changed = ResetWindowButton(config, scale);
        ImGui.Spacing();
        return changed;
    }

    private bool ResetWindowButton(SystemConfig config, float scale) {
        var clicked = ChromeControls.TextButton(ResetGeometryLabel, new Vector2(ImGui.GetContentRegionAvail().X, 0),
            scale: scale);
        if (clicked)
            MapDrawContext.Current.WindowPresets.ResetCurrent(config);
        return clicked;
    }

    private bool DrawWindowGeometryClassic(SystemConfig config) {
        if (!ImGui.CollapsingHeader(GeometryLabel, ImGuiTreeNodeFlags.DefaultOpen))
            return false;
        var clicked = ImGui.Button(ResetGeometryLabel);
        if (clicked)
            MapDrawContext.Current.WindowPresets.ResetCurrent(config);
        ImGui.Spacing();
        return clicked;
    }
}
