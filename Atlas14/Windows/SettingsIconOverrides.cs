using System;
using System.Linq;
using System.Numerics;
using Atlas14.Classes;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using KosLib;

namespace Atlas14.Windows;

internal static class SecondaryControls {
    // Match MaterialKos.Button's horizontal padding when deciding where to break a row.
    public static float Width(string caption) =>
        ImGui.CalcTextSize(caption).X + 2 * MathF.Round(ImGui.GetFrameHeight() * .6f);

    public static void ContinueRow(float width) {
        var gap = MathF.Max(ImGui.GetStyle().ItemSpacing.X, 8 * SettingsTheme.Scale);
        if (ImGui.GetItemRectMax().X + gap + width <= ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X)
            ImGui.SameLine(0, gap);
    }

    public static bool Button(string label, bool inline = false, MaterialButton kind = MaterialButton.Outlined,
        bool requireFullHeight = false, Vector4? swatch = null) {
        var separator = label.IndexOf("##", StringComparison.Ordinal);
        var caption = separator < 0 ? label : label[..separator];
        var extra = swatch.HasValue ? 16 * SettingsTheme.Scale : 0;
        var width = Width(caption) + extra;
        if (inline)
            ContinueRow(width);
        var available = MathF.Max(1, ImGui.GetContentRegionAvail().X);
        var height = ImGui.GetFrameHeight();
        var min = ImGui.GetCursorScreenPos();
        var list = ImGui.GetWindowDrawList();
        var wrap = width <= available ? 0 : MathF.Max(1, available - extra - 2 * ImGui.GetStyle().FramePadding.X);
        var text = wrap == 0 ? ImGui.CalcTextSize(caption) : ImGui.CalcTextSize(caption, false, wrap);
        var size = wrap == 0 ? new Vector2(width, height) : new Vector2(available, text.Y + 2 * ImGui.GetStyle().FramePadding.Y);
        var clicked = ChromeControls.Button(label, size);
        if (!ImGui.IsItemVisible())
            return false;
        var max = ImGui.GetItemRectMax();
        FamilyInput.DrawButton(kind, min, size, caption, text + new Vector2(extra, 0), wrap);
        if (swatch is { } colour)
            list.AddCircleFilled(min + new Vector2((size.X + text.X) / 2, size.Y / 2), 4 * SettingsTheme.Scale,
                ImGui.GetColorU32(colour));
        ChromeControls.Feedback(list, min, max, scale: SettingsTheme.Scale, radius: height / 2);
        return clicked && (!requireFullHeight || min.Y >= list.GetClipRectMin().Y && max.Y <= list.GetClipRectMax().Y);
    }
}

/// <summary>Per-icon visibility, scale, tint and interaction.</summary>
internal static class IconOverridesPanel {
    private static readonly IconOverride Defaults = new();
    private static uint selected;
    private static uint[] icons = [];
    private static int seenRevision = -1;
    private static uint[] overrideIds = [];

    public static bool Draw(SystemConfig config) {
        ImGui.PushTextWrapPos(0);
        try { return DrawPanel(config); }
        finally { ImGui.PopTextWrapPos(); }
    }

    private static bool DrawPanel(SystemConfig config) {
        var map = config.IconOverrides ??= [];
        var changed = false;
        ImGui.TextDisabled("Pick an icon you have seen on the map, then hide it, resize it, tint it, or turn off its "
            + "tooltip or clicks. Your flag and your target are never hidden.");
        if (seenRevision != IconOverridesSeen.Revision || !overrideIds.SequenceEqual(map.Keys)) {
            seenRevision = IconOverridesSeen.Revision;
            overrideIds = map.Keys.ToArray();
            icons = IconOverridesSeen.All.Concat(overrideIds).Where(id => id != 0).Distinct().Order().ToArray();
            if (Array.BinarySearch(icons, selected) < 0)
                selected = 0;
        }
        if (icons.Length == 0)
            ImGui.TextUnformatted("Open the map first: icons show here once they have been on the map.");
        var size = new Vector2(30 * SettingsTheme.Scale);
        var columns = Math.Max(1, (int)(ImGui.GetContentRegionAvail().X / (size.X + ImGui.GetStyle().ItemSpacing.X)));
        var visible = ImGui.BeginChild("##icon-grid", new Vector2(0, MathF.Min(4, (icons.Length + columns - 1) / columns + .2f)
                * (size.Y + ImGui.GetStyle().ItemSpacing.Y)), false);
        try {
            if (visible) {
                for (var i = 0; i < icons.Length; i++) {
                    if (i % columns != 0)
                        ImGui.SameLine();
                    var id = icons[i];
                    var start = ImGui.GetCursorScreenPos();
                    if (ImGui.Selectable($"##icon-{id}", selected == id, ImGuiSelectableFlags.None, size))
                        selected = selected == id ? 0 : id;
                    if (!ImGui.IsItemVisible())
                        continue;
                    var texture = MapDrawContext.Current.GetIcon(id);
                    if (texture.Size.X > 0)
                        ImGui.GetWindowDrawList().AddImage(texture.Handle, start, start + size);
                    else
                        ImGui.GetWindowDrawList().AddText(start + (size - ImGui.CalcTextSize("?")) / 2,
                            ImGui.GetColorU32(AtlasTheme.Crystal), "?");
                    if (map.TryGetValue(id, out var o) && o is { IsDefault: false })
                        ImGui.GetWindowDrawList().AddCircleFilled(start + size - new Vector2(4), 3 * SettingsTheme.Scale,
                            ImGui.GetColorU32(AtlasTheme.WarmAccent));
                    if (ImGui.IsItemHovered())
                        ImGui.SetTooltip(map.TryGetValue(id, out var h) && h is { IsDefault: false } ? $"Icon {id} (changed)" : $"Icon {id}");
                }
            }
        }
        finally { ImGui.EndChild(); }
        if (selected != 0 && map.Count >= IconOverrides.MaxEntries && !map.ContainsKey(selected))
            ImGui.TextDisabled($"Icon limit reached ({IconOverrides.MaxEntries}). Reset an icon in Advanced first.");
        else if (selected != 0) {
            var setting = IconOverrides.Find(map, selected) ?? new IconOverride();
            var edit = setting.Copy();
            ImGui.TextUnformatted($"Icon {selected}");
            SettingsLayout.ChangedMark(edit.Hide != Defaults.Hide);
            changed |= SettingsTheme.Toggle("Hide this icon", ref edit.Hide, "Hide this icon");
            SettingsLayout.ChangedMark(edit.AllowTooltip != Defaults.AllowTooltip);
            changed |= SettingsTheme.Toggle("Show its tooltip", ref edit.AllowTooltip, "Show its tooltip");
            SettingsLayout.ChangedMark(edit.AllowClick != Defaults.AllowClick);
            changed |= SettingsTheme.Toggle("Allow clicks on it", ref edit.AllowClick, "Allow clicks on it");
            SettingsLayout.ChangedMark(edit.Scale != Defaults.Scale);
            ImGui.SetNextItemWidth(MathF.Max(1, MathF.Min(200 * SettingsTheme.Scale,
                ImGui.GetContentRegionAvail().X - ImGui.CalcTextSize("Size").X - ImGui.GetStyle().ItemInnerSpacing.X)));
            changed |= ImGui.SliderFloat("Size", ref edit.Scale, .25f, 4, "%.2fx", ImGuiSliderFlags.Logarithmic);
            var tint = IconOverrides.Unpack(edit.Tint);
            SettingsLayout.ChangedMark(edit.Tint != Defaults.Tint);
            ImGui.SetNextItemWidth(200 * SettingsTheme.Scale);
            if (ImGui.ColorEdit4("Tint", ref tint, ImGuiColorEditFlags.NoInputs)) {
                edit.Tint = tint == Vector4.One ? 0 : IconOverrides.Pack(tint);
                changed = true;
            }
            if (!edit.IsDefault)
                ImGui.TextWrapped("To reset this icon or its tint, choose its ID in Advanced > Resets.");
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
        return changed;
    }
}
