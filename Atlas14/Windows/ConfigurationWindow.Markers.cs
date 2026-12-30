using Dalamud.Bindings.ImGui;
using System;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public partial class MapFunctionsTab {
    private static bool DrawMarkersSection() {
        ImGui.Spacing();
        ImGui.TextUnformatted("Markers");
        ImGui.Separator();
        var settings = System.SystemConfig.Markers;
        var width = MathF.Max(1, ImGui.GetContentRegionAvail().X);
        var accent = AtlasTheme.SettingsScheme?.Primary ?? System.SystemConfig.AccentColor;
        bool Slider(string label, ref float value, float min, float max, string format) {
            ImGui.TextWrapped(label);
            ImGui.SetNextItemWidth(MathF.Min(width, 260 * SettingsTheme.Scale));
            return SettingsTheme.Slider("##" + label, ref value, min, max, format, accent);
        }
        var iconStyle = (int)settings.IconStyle;
        ImGui.TextWrapped("Marker icons (Atlas14)");
        ImGui.SetNextItemWidth(MathF.Min(width, 180 * SettingsTheme.Scale));
        var changed = ImGui.Combo("##Marker icons (Atlas14)", ref iconStyle, "Icons\0Shapes\0Game\0");
        if (changed) {
            settings.IconStyle = (MarkerIconStyle)iconStyle;
            System.SystemConfig.MarkerStyle = 1;
        }
        const string cluster = "Cluster ambient POIs / services (Atlas14)";
        const string zoom = "Zoom-aware marker size (Atlas14)";
        const string dim = "Dim irrelevant ambient markers";
        changed |= SettingsTheme.Toggle(cluster, ref settings.Declutter, cluster);
        ImGui.TextWrapped("Quests, events, transport, players and tracked / hovered markers stay visible.");
        changed |= SettingsTheme.Toggle(zoom, ref settings.ScaleWithZoom, zoom);
        changed |= Slider("Minimum marker scale", ref settings.MinimumScale, .3f, 1, "%.2fx");
        changed |= Slider("Maximum marker scale", ref settings.MaximumScale, 1, 3, "%.2fx");
        changed |= Slider("Cluster distance", ref settings.ClusterDistance, 8, 64, "%.0f px");
        changed |= SettingsTheme.Toggle(dim, ref settings.DimIrrelevant, dim);
        changed |= Slider("Irrelevant opacity", ref settings.IrrelevantAlpha, .1f, 1, "%.2f");
        if (SecondaryControls.Button("Reset Markers")) {
            changed |= SettingsUndo.ResetMarkers(System.SystemConfig, ImGui.GetTime());
        }
        return changed;
    }
}