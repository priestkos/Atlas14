using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Atlas14.Classes;
using Atlas14.Data;
using Atlas14.Rendering;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Windows;

/// <summary>Settings > Markers > Icon settings: one kind of map icon at a time (Mappy's icon settings).</summary>
internal static class IconOverridesPanel {
    private static uint selected;
    private static string mappyStatus = "";
    private static global::System.Collections.Generic.Dictionary<uint, IconOverride>? mappyFound;
    private static int mappyEntries;
    private static uint[] icons = [];
    private static (int Seen, int Count) iconsKey = (-1, -1);

    public static bool Draw(SystemConfig config) {
        var map = config.IconOverrides ??= [];
        var changed = false;
        ImGui.PushTextWrapPos(0);
        ImGui.TextDisabled("Pick an icon you have seen on the map, then hide it, resize it, tint it, or turn off its "
            + "tooltip or clicks. Your flag and your target are never hidden.");
        if (iconsKey != (IconOverridesSeen.Revision, map.Count)) {
            iconsKey = (IconOverridesSeen.Revision, map.Count);
            icons = IconOverridesSeen.All.Concat(map.Keys).Distinct().Order().ToArray();
        }
        if (icons.Length == 0)
            ImGui.TextUnformatted("Open the map first: icons show here once they have been on the map.");
        var size = new Vector2(30 * SettingsTheme.Scale);
        var columns = Math.Max(1, (int)(ImGui.GetContentRegionAvail().X / (size.X + ImGui.GetStyle().ItemSpacing.X)));
        if (ImGui.BeginChild("##icon-grid", new Vector2(0, MathF.Min(4, (icons.Length + columns - 1) / columns + .2f)
                * (size.Y + ImGui.GetStyle().ItemSpacing.Y)), false)) {
            for (var i = 0; i < icons.Length; i++) {
                if (i % columns != 0)
                    ImGui.SameLine();
                var id = icons[i];
                var texture = Service.TextureProvider.GetFromGameIcon(id).GetWrapOrEmpty();
                var start = ImGui.GetCursorScreenPos();
                if (ImGui.Selectable($"##icon-{id}", selected == id, ImGuiSelectableFlags.None, size))
                    selected = selected == id ? 0 : id;
                ImGui.GetWindowDrawList().AddImage(texture.Handle, start, start + size);
                if (map.TryGetValue(id, out var o) && !o.IsDefault)
                    ImGui.GetWindowDrawList().AddCircleFilled(start + size - new Vector2(4), 3 * SettingsTheme.Scale,
                        ImGui.GetColorU32(AtlasTheme.WarmAccent));
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(map.TryGetValue(id, out var h) && !h.IsDefault ? $"Icon {id} (changed)" : $"Icon {id}");
            }
        }
        ImGui.EndChild();
        if (selected != 0) {
            var setting = map.TryGetValue(selected, out var found) ? found : new IconOverride();
            var edit = setting.Copy();
            ImGui.TextUnformatted($"Icon {selected}");
            changed |= ImGui.Checkbox("Hide this icon", ref edit.Hide);
            changed |= ImGui.Checkbox("Show its tooltip", ref edit.AllowTooltip);
            changed |= ImGui.Checkbox("Allow clicks on it", ref edit.AllowClick);
            ImGui.SetNextItemWidth(200 * SettingsTheme.Scale);
            changed |= ImGui.SliderFloat("Size", ref edit.Scale, .25f, 4, "%.2fx", ImGuiSliderFlags.Logarithmic);
            var tint = IconOverrides.Unpack(edit.Tint);
            ImGui.SetNextItemWidth(200 * SettingsTheme.Scale);
            if (ImGui.ColorEdit4("Tint", ref tint, ImGuiColorEditFlags.NoInputs)) {
                edit.Tint = tint == Vector4.One ? 0 : IconOverrides.Pack(tint);
                changed = true;
            }
            if (edit.Tint != 0) {
                ImGui.SameLine();
                if (ImGui.Button("No tint")) {
                    edit.Tint = 0;
                    changed = true;
                }
            }
            if (ImGui.Button("Reset this icon")) {
                edit = new IconOverride();
                changed = true;
            }
            if (changed) {
                edit.Scale = Math.Clamp(float.IsFinite(edit.Scale) ? edit.Scale : 1, IconOverrides.MinScale, IconOverrides.MaxScale);
                if (edit.IsDefault)
                    map.Remove(selected);
                else if (map.ContainsKey(selected) || map.Count < IconOverrides.MaxEntries)
                    map[selected] = edit;
            }
        }
        ImGui.Spacing();
        var changedCount = map.Values.Count(v => v is { IsDefault: false });
        ImGui.TextUnformatted(changedCount == 1 ? "1 icon changed." : $"{changedCount} icons changed.");
        if (mappyFound == null) {
            if (ImGui.Button("Look for Mappy icon settings")) {
                var file = Service.PluginInterface.ConfigDirectory.Parent is { } configs
                    ? new FileInfo(Path.Combine(configs.FullName, "Mappy", "Icons.config.json")) : null;
                if (file is not { Exists: true })
                    mappyStatus = "Mappy has no icon settings file.";
                else if (file.Length > 8 * 1024 * 1024)
                    mappyStatus = "Mappy's icon settings file is larger than 8 MB, not read.";
                else {
                    try {
                        mappyFound = IconOverrides.FromMappy(File.ReadAllText(file.FullName), out mappyEntries);
                        mappyStatus = mappyFound == null ? "Mappy's icon settings file is not readable." : "";
                    }
                    catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
                        mappyStatus = $"Mappy's icon settings could not be read ({error.GetType().Name}).";
                    }
                }
            }
        }
        else {
            ImGui.TextUnformatted($"Mappy lists {mappyEntries} icons; {mappyFound.Count} of them are changed from Mappy's defaults.");
            ImGui.BeginDisabled(mappyFound.Count == 0);
            if (ImGui.Button(mappyFound.Count == 1 ? "Copy 1 icon setting" : $"Copy {mappyFound.Count} icon settings")) {
                foreach (var (id, value) in mappyFound)
                    if (map.ContainsKey(id) || map.Count < IconOverrides.MaxEntries)
                        map[id] = value;
                mappyStatus = $"Copied {mappyFound.Count} icon settings from Mappy. Mappy is not changed.";
                mappyFound = null;
                changed = true;
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Cancel##mappy-icons"))
                mappyFound = null;
        }
        if (mappyStatus.Length > 0)
            ImGui.TextColored(AtlasTheme.Crystal, mappyStatus);
        ImGui.PopTextWrapPos();
        return changed;
    }
}
