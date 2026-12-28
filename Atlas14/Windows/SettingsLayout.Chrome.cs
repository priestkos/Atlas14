using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    internal static string SectionLabel(string section) => section switch {
        "Chrome & motion" => "Controls & motion",
        "Modules / tools" => "Tools",
        _ => section,
    };
    internal static string GroupLabel(string group) => group switch {
        "Chrome visibility" => "Auto-hide controls",
        "Viewport" => "View",
        "Glass surfaces" => "Frosted panels",
        "Conic ring" => "Gradient border",
        "Edge feather" => "Soft edge",
        "Legacy zoom scale" => "Icon zoom",
        "Map backdrop" => "Background blur",
        "Native window" => "Game window frame",
        "Chrome layout" => "Control positions",
        "Atlas14 toolbar" => "Toolbar",
        "Atlas14 title" => "Location card",
        "Atlas14 coordinates" => "Coordinates",
        "Atlas14 style" => "Map style",
        _ => group,
    };
    private static bool ExpandedByDefault(string group) => group is not
        ("Filter buttons" or "Conic ring" or "Edge feather");
    private static char GroupIcon(string group) => group switch {
        "Travel" or "Place search" or "Aethernet" => AtlasIcons.Compass,
        "Chrome layout" => AtlasIcons.Anchor,
        "Chrome visibility" or "Visibility and interaction" or "Filter buttons" => AtlasIcons.Eye,
        "Arrival notices" => AtlasIcons.Flag,
        "Presets" or "Atlas14 toolbar" => AtlasIcons.Layers,
        "Coordinates" or "Atlas14 coordinates" or "Viewport" or "Zoom" => AtlasIcons.LocateFixed,
        "Motion" or "Player" or "Atlas14 player" => AtlasIcons.Footprints,
        "Pins and notes" or "Marker colours and size" => AtlasIcons.MapPin,
        "Map recolour" or "Glass surfaces" or "Edge feather" or "Conic ring" or "Frame effects" => AtlasIcons.Sparkles,
        _ => AtlasIcons.Settings,
    };
    internal static string RowLabel(SettingsEntry entry) => entry.Path switch {
        "AetheryteChips" => "Nearest aetheryte card",
        "TravelActions" => "Teleport actions",
        "TravelConfirmGil" => "Confirm travel from",
        "ShowEorzeaTime" => "Show Eorzea time",
        _ => entry.Label,
    };
    private bool DrawEntryRows(SystemConfig config, List<SettingsEntry> entries, string id, bool essentials = false,
        List<SettingsPreset>? presets = null, List<SettingsMultiSelect>? multiSelects = null) {
        if (entries.Count == 0 && presets is not { Count: > 0 } && multiSelects is not { Count: > 0 })
            return false;
        var s = SettingsTheme.Scale;
        var width = ImGui.GetContentRegionAvail().X;
        var stacked = width < 360 * s;
        ImGui.PushStyleColor(ImGuiCol.TableRowBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.TableRowBgAlt, AtlasTheme.Primary with { W = .032f });
        try {
            if (!ImGui.BeginTable(id, stacked ? 1 : 2,
                ImGuiTableFlags.SizingStretchProp | ImGuiTableFlags.PadOuterX | ImGuiTableFlags.RowBg))
                return false;
            try { return DrawTableRows(config, entries, essentials, presets, multiSelects, s, width, stacked); }
            finally { ImGui.EndTable(); }
        }
        finally { ImGui.PopStyleColor(2); }
    }

    private bool DrawTableRows(SystemConfig config, List<SettingsEntry> entries, bool essentials,
        List<SettingsPreset>? presets, List<SettingsMultiSelect>? multiSelects, float s, float width, bool stacked) {
        var changed = false;
        ImGui.TableSetupColumn("Setting",
            stacked ? ImGuiTableColumnFlags.WidthStretch : ImGuiTableColumnFlags.WidthFixed,
            essentials ? MathF.Min(300 * s, width * .56f) : MathF.Min(220 * s, width * .48f));
        if (!stacked)
            ImGui.TableSetupColumn("Value", ImGuiTableColumnFlags.WidthStretch);
        if (presets is not null)
            foreach (var preset in presets)
                changed |= DrawPresetRow(config, preset, s, stacked, essentials);
        if (multiSelects is not null)
            foreach (var multi in multiSelects)
                changed |= DrawMultiSelectRow(config, multi, s, stacked, essentials);
        foreach (var entry in entries) {
            ImGui.PushID(entry.Path);
            var caption = essentials && entry.Path == "VisualStyle"
                ? LookPresets.All[LookPresets.Current(config)].Blurb : entry.Tooltip;
            ImGui.TableNextRow(0, RowHeight(essentials && caption is not null, s));
            ImGui.TableNextColumn();
            ImGui.AlignTextToFramePadding();
            var rowTop = ImGui.GetCursorPosY();
            if (essentials && entry.Path == "VisualStyle") {
                rowTop += MathF.Max(0, (RowHeight(false, s) - (AtlasTheme.ControlHeight - 4) * s) / 2);
                ImGui.SetCursorPosY(rowTop);
            }
            var cellStart = ImGui.GetCursorScreenPos();
            var cellWidth = ImGui.GetContentRegionAvail().X;
            var inlineToggle = stacked && entry.Value(config) is bool;
            if (entry.Path.StartsWith("Filters.", StringComparison.Ordinal)
                && Enum.TryParse<MarkerGroup>(entry.Path[8..], out var category)) {
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(16 * s, ImGui.GetFontSize()));
                ImGui.SameLine(0, 8 * s);
                AtlasIcons.Draw(ImGui.GetWindowDrawList(), pos + new Vector2(8 * s, ImGui.GetFontSize() / 2),
                    MarkerVisibility.Icons[(int)category],
                    AtlasTheme.FilterTints[(int)category], 14 * s);
            }
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X
                - (inlineToggle ? 52 * s : 0));
            ImGui.TextUnformatted(essentials && entry.Path == "VisualStyle" ? "Look" : RowLabel(entry));
            ImGui.PopTextWrapPos();
            if (caption is { } tip) {
                if (essentials)
                    DrawHelperLine(entry.Path, tip, cellWidth - (inlineToggle ? 52 * s : 0), rowTop, s);
                else
                    ChromeControls.Tooltip(tip, scale: s);
            }
            if (!stacked)
                ImGui.TableNextColumn();
            else if (inlineToggle) {
                ImGui.SameLine();
                ImGui.SetCursorScreenPos(new(cellStart.X + cellWidth - 36 * s, cellStart.Y));
            }
            ImGui.SetNextItemWidth(-1);
            using (var disabled = UiMotion.Disabled("##setting-enabled", entry.Enabled(config))) {
                if (!stacked && essentials && entry.Path == "VisualStyle")
                    ImGui.SetCursorPosY(rowTop);
                ImGui.BeginGroup();
                changed |= essentials && entry.Path == "VisualStyle" ? DrawLookChips(config, s) : entry.Draw(config);
                ImGui.EndGroup();
            }
            if (!entry.Enabled(config)) UnavailableDrawing.Control(UnavailableReason.Setting(entry.Path), s);
            ImGui.PopID();
        }
        return changed;
    }
}