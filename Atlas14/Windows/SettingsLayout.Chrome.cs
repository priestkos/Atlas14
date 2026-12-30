using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private static readonly SystemConfig IndicatorDefaults = new();
    internal static FadeMode DefaultFadeMode => IndicatorDefaults.FadeMode;
    private static readonly Vector4 ChangedBlue = new(.42f, .78f, 1, 1);

    private static bool DiffersFromDefault(SettingsEntry entry, object? value) => value switch {
        SettingsProfileSet profiles => profiles.Profiles is { Count: > 0 },
        WindowPresetSettings windows => windows.Presets is { Count: > 0 },
        Dictionary<uint, IconOverride> icons => HasOverrides(icons),
        global::System.Collections.ICollection collection => collection.Count > 0,
        null when entry.Path is "WindowPresets" or "Profiles" or "CustomLenses" or "PinData" or "IconOverrides" => false,
        _ => !Equals(value, entry.Value(IndicatorDefaults)),
    };

    private static bool HasOverrides(Dictionary<uint, IconOverride> icons) {
        foreach (var icon in icons.Values)
            if (icon is { IsDefault: false })
                return true;
        return false;
    }

    private static bool AnyChanged(SystemConfig config, SettingsEntry[] entries) {
        foreach (var entry in entries)
            if (entry.Palette is { } palette ? palette.Current(config) != 0 : DiffersFromDefault(entry, entry.Value(config)))
                return true;
        return false;
    }

    internal static void ChangedMark(bool changed) {
        // Keep the editor under the pointer when a drag crosses its default value.
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(ImGui.GetFontSize() * .75f, ImGui.GetFrameHeight());
        ImGui.Dummy(size);
        if (changed && ImGui.IsItemVisible()) {
            ImGui.GetWindowDrawList().AddText(pos + (size - ImGui.CalcTextSize("!")) / 2,
                ImGui.GetColorU32(ChangedBlue), "!");
            ChromeControls.Tooltip("Different from the default", scale: SettingsTheme.Scale);
        }
        ImGui.SameLine(0, ImGui.GetStyle().ItemInnerSpacing.X);
    }

    internal static string SectionLabel(string section) => section switch {
        "Chrome & motion" => "Controls & motion",
        "Modules / tools" => "Tools",
        _ => section,
    };
    internal static string GroupLabel(string group) => group switch {
        "Window behaviour" => "Map Window behaviour",
        "Chrome visibility" => "Auto-hide controls",
        "Viewport" => "View options",
        "Style" => "Look",
        "Map recolour" => "Map colour",
        "Legacy zoom scale" => "Icon zoom",
        "Chrome layout" => "Control positions",
        "Atlas14 toolbar" => "Toolbar",
        "Atlas14 title" => "Location card",
        "Atlas14 coordinates" => "Coordinates",
        _ => group,
    };
    private static bool ExpandedByDefault(string group) => group != "Filter buttons";
    private static char GroupIcon(string group) => group switch {
        "Travel" or "Place search" or "Aethernet" => AtlasIcons.Compass,
        "Chrome layout" => AtlasIcons.Anchor,
        "Chrome visibility" or "Visibility and interaction" or "Filter buttons" => AtlasIcons.Eye,
        "Arrival notices" => AtlasIcons.Flag,
        "Presets" or "Atlas14 toolbar" => AtlasIcons.Layers,
        "Coordinates" or "Atlas14 coordinates" or "Viewport" => AtlasIcons.LocateFixed,
        "Motion" or "Player" or "Atlas14 player" => AtlasIcons.Footprints,
        "Pins and notes" or "Marker colours and size" => AtlasIcons.MapPin,
        "Map recolour" or "Frame" => AtlasIcons.Sparkles,
        _ => AtlasIcons.Settings,
    };
    internal static string RowLabel(SettingsEntry entry) => entry.Path switch {
        "AetheryteChips" => "Nearest aetheryte card",
        "TravelActions" => "Teleport actions",
        "TravelConfirmGil" => "Confirm travel from",
        "ShowEorzeaTime" => "Show Eorzea time",
        _ => entry.Label,
    };
    private bool DrawEntryRows(SystemConfig config, List<SettingsEntry> entries, string id,
        List<SettingsPreset>? presets = null, List<SettingsMultiSelect>? multiSelects = null) {
        if (entries.Count == 0 && presets is not { Count: > 0 } && multiSelects is not { Count: > 0 })
            return false;
        var s = SettingsTheme.Scale;
        var changed = false;
        ImGui.PushID(id);
        if (presets is not null)
            foreach (var preset in presets)
                changed |= DrawPresetRow(config, preset, s);
        if (multiSelects is not null)
            foreach (var multi in multiSelects)
                changed |= DrawMultiSelectRow(config, multi, s);
        foreach (var entry in entries) {
            ImGui.PushID(entry.Path);
            var enabled = entry.Enabled(config);
            var value = entry.Value(config);
            ChangedMark(DiffersFromDefault(entry, value));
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
                    or "CustomLenses" or "LensCycleKey";
                EditorLabel(label, panel ? float.PositiveInfinity : 180 * s);
                if (entry.Tooltip is { } tip)
                    ChromeControls.Tooltip(tip, scale: s);
            }
            using (var disabled = UiMotion.Disabled("##setting-enabled", enabled)) {
                ImGui.BeginGroup();
                if (value is bool flag) {
                    if (DrawSwitch("##value", label, ref flag) && enabled) {
                        entry.SetFromEditor(config, flag);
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
            else if (value is bool && entry.Tooltip is { } hint)
                ChromeControls.Tooltip(hint, scale: s);
            ImGui.PopID();
        }
        ImGui.PopID();
        return changed;
    }

    private static bool FitsInline(float available, float label, float control, float gap) =>
        label + gap + control <= available;

    internal static void EditorLabel(string label, float minWidth) {
        var inline = FitsInline(ImGui.GetContentRegionAvail().X, ImGui.CalcTextSize(label).X, minWidth,
            ImGui.GetStyle().ItemSpacing.X);
        if (inline)
            ImGui.AlignTextToFramePadding();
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