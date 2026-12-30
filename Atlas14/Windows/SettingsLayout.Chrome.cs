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
        "Conic ring" => "Gradient border",
        "Edge feather" => "Soft edge",
        "Legacy zoom scale" => "Icon zoom",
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
        "Map recolour" or "Edge feather" or "Conic ring" or "Frame effects" => AtlasIcons.Sparkles,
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
        var changed = false;
        ImGui.PushID(id);
        if (presets is not null)
            foreach (var preset in presets)
                changed |= DrawPresetRow(config, preset, s, essentials);
        if (multiSelects is not null)
            foreach (var multi in multiSelects)
                changed |= DrawMultiSelectRow(config, multi, s, essentials);
        foreach (var entry in entries) {
            ImGui.PushID(entry.Path);
            var enabled = entry.Enabled(config);
            var value = entry.Value(config);
            var label = RowLabel(entry);
            if (entry.Path.StartsWith("Filters.", StringComparison.Ordinal)
                && Enum.TryParse<MarkerGroup>(entry.Path[8..], out var category)) {
                var pos = ImGui.GetCursorScreenPos();
                ImGui.Dummy(new Vector2(16 * s, ImGui.GetFrameHeight()));
                ImGui.SameLine(0, 8 * s);
                AtlasIcons.Draw(ImGui.GetWindowDrawList(), pos + new Vector2(8 * s, ImGui.GetFrameHeight() / 2),
                    MarkerVisibility.Icons[(int)category], AtlasTheme.FilterTints[(int)category], 14 * s);
            }
            if (value is not bool) {
                var panel = entry.Path is "Profiles" or "WindowPresets" or "PinData" or "IconOverrides"
                    or "CustomLenses" or "ActiveLens" or "LensCycleKey";
                var combo = value is int && entry.ChoiceCount > 0 || value is Enum and not FadeMode;
                EditorLabel(label, panel ? float.PositiveInfinity : 180 * s, combo ? AtlasTheme.ControlHeight * s : 0);
                if (!essentials && entry.Tooltip is { } tip)
                    ChromeControls.Tooltip(tip, scale: s);
            }
            using (var disabled = UiMotion.Disabled("##setting-enabled", enabled)) {
                ImGui.BeginGroup();
                if (value is bool flag) {
                    if (DrawSwitch("##value", label, ref flag) && enabled) {
                        entry.Set(config, flag);
                        changed = true;
                    }
                }
                else {
                    ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(280 * s, ImGui.GetContentRegionAvail().X)));
                    changed |= entry.Draw(config);
                }
                ImGui.EndGroup();
            }
            if (!enabled)
                UnavailableDrawing.Control(UnavailableReason.Setting(entry.Path), s);
            else if (!essentials && value is bool && entry.Tooltip is { } hint)
                ChromeControls.Tooltip(hint, scale: s);
            if (essentials && entry.Tooltip is { } caption)
                DrawHelperLine(caption);
            ImGui.PopID();
        }
        ImGui.PopID();
        return changed;
    }

    private static bool FitsInline(float available, float label, float control, float gap) =>
        label + gap + control <= available;

    private static void EditorLabel(string label, float minWidth, float height = 0) {
        var inline = FitsInline(ImGui.GetContentRegionAvail().X, ImGui.CalcTextSize(label).X, minWidth,
            ImGui.GetStyle().ItemSpacing.X);
        if (inline) {
            if (height > 0)
                ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(ImGui.GetStyle().FramePadding.X,
                    MathF.Max(0, (height - ImGui.GetFontSize()) / 2)));
            ImGui.AlignTextToFramePadding();
            if (height > 0)
                ImGui.PopStyleVar();
        }
        ImGui.PushTextWrapPos();
        ImGui.TextUnformatted(label);
        ImGui.PopTextWrapPos();
        if (inline)
            ImGui.SameLine();
    }

    private static float SwitchWidth => MathF.Round(ImGui.GetFrameHeight() * 1.625f);

    private static bool DrawSwitch(string id, string label, ref bool value) {
        var gap = ImGui.GetStyle().ItemInnerSpacing.X;
        if (FitsInline(ImGui.GetContentRegionAvail().X, ImGui.CalcTextSize(label).X, SwitchWidth, gap))
            return SettingsTheme.Toggle(id, ref value, label);
        var changed = SettingsTheme.Toggle(id, ref value);
        ImGui.SameLine(0, gap);
        ImGui.AlignTextToFramePadding();
        ImGui.PushTextWrapPos();
        ImGui.TextUnformatted(label);
        ImGui.PopTextWrapPos();
        return changed;
    }
}
