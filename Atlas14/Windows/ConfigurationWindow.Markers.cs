using Dalamud.Bindings.ImGui;
using System;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public partial class MapFunctionsTab {
    private static readonly MarkerSettings MarkerDefaults = new();

    private static bool DrawMarkersSection() {
        ImGui.Spacing();
        ImGui.TextUnformatted("Markers");
        ImGui.Separator();
        var settings = System.SystemConfig.Markers;
        var accent = AtlasTheme.SettingsScheme?.Primary ?? System.SystemConfig.AccentColor;
        bool Slider(string label, ref float value, float initial, float min, float max, string format) {
            SettingsLayout.ChangedMark(value != initial);
            SettingsLayout.EditorLabel(label, 180 * SettingsTheme.Scale);
            ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(ImGui.GetContentRegionAvail().X, 260 * SettingsTheme.Scale)));
            return SettingsTheme.Slider("##" + label, ref value, min, max, format, accent);
        }
        var iconStyle = (int)settings.IconStyle;
        SettingsLayout.ChangedMark(settings.IconStyle != MarkerDefaults.IconStyle);
        SettingsLayout.EditorLabel("Marker icons", 180 * SettingsTheme.Scale);
        ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(ImGui.GetContentRegionAvail().X, 180 * SettingsTheme.Scale)));
        var changed = ImGui.Combo("##Marker icons", ref iconStyle, "Icons\0Shapes\0Game\0");
        if (changed) {
            settings.IconStyle = (MarkerIconStyle)iconStyle;
            System.SystemConfig.MarkerStyle = 1;
        }
        const string cluster = "Cluster nearby points of interest and services";
        const string zoom = "Zoom-aware marker size";
        SettingsLayout.ChangedMark(settings.Declutter != MarkerDefaults.Declutter);
        changed |= SettingsTheme.Toggle(cluster, ref settings.Declutter, cluster);
        ImGui.TextWrapped("Groups nearby shops and landmarks into a count. Quests, events, transport and players stay separate.");
        changed |= Slider("Cluster distance", ref settings.ClusterDistance, MarkerDefaults.ClusterDistance, 8, 64, "%.0f px");
        SettingsLayout.ChangedMark(settings.ScaleWithZoom != MarkerDefaults.ScaleWithZoom);
        changed |= SettingsTheme.Toggle(zoom, ref settings.ScaleWithZoom, zoom);
        ImGui.TextWrapped("Zoom scales the base size between these limits. A 3x maximum only takes full effect at 3x map zoom or higher. Off keeps the base size.");
        changed |= Slider("Minimum marker scale", ref settings.MinimumScale, MarkerDefaults.MinimumScale, .3f, 1, "%.2fx");
        changed |= Slider("Maximum marker scale", ref settings.MaximumScale, MarkerDefaults.MaximumScale, 1, 3, "%.2fx");
        return changed;
    }
}