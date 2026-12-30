using System;
using System.Numerics;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using KosLib;

namespace Atlas14.Windows;

// MaterialKosWidgets geometry and colour roles, with native ImGui.Button input via ChromeControls.
internal static class FamilyInput {
    private static uint resetTarget;
    private static int resetFrame;

    internal static void CancelReset() => resetTarget = 0;

    public static bool ResetButton(string id, string action, bool caption = false) {
        var size = ImGui.GetFrameHeight();
        var min = ImGui.GetCursorScreenPos();
        var clicked = ChromeControls.Button(id, new Vector2(size));
        var list = ImGui.GetWindowDrawList();
        var max = ImGui.GetItemRectMax();
        var io = ImGui.GetIO();
        var ctrlOnly = io.KeyCtrl && !io.KeyShift && !io.KeyAlt && !io.KeySuper;
        var valid = ctrlOnly && ImGui.IsItemVisible() && ImGui.IsWindowFocused()
            && min.X >= list.GetClipRectMin().X && min.Y >= list.GetClipRectMin().Y
            && max.X <= list.GetClipRectMax().X && max.Y <= list.GetClipRectMax().Y;
        var target = ImGui.GetID(id);
        var frame = ImGui.GetFrameCount();
        var reset = false;
        // A late Ctrl press or keyboard activation cannot complete a mouse gesture.
        if (ImGui.IsItemClicked(ImGuiMouseButton.Left)) {
            resetTarget = valid && ImGui.IsItemActive() ? target : 0;
            resetFrame = frame;
        }
        else if (target != 0 && resetTarget == target) {
            valid &= resetFrame == frame - 1;
            reset = valid && clicked && ImGui.IsMouseReleased(ImGuiMouseButton.Left);
            if (!valid || !ImGui.IsItemActive() || reset)
                CancelReset();
            resetFrame = frame;
        }
        var scale = SettingsTheme.Scale;
        ChromeControls.Feedback(list, min, max, scale: scale, radius: size / 2);
        var ink = ImGui.GetColorU32(ctrlOnly ? ImGuiCol.CheckMark : ImGuiCol.Text);
        var unit = size / 24;
        Vector2 Point(float x, float y) => min + new Vector2(x, y) * unit;
        var stroke = MathF.Max(1, 1.5f * unit);
        list.AddRect(Point(7, 8), Point(17, 20), ink, unit, ImDrawFlags.None, stroke);
        list.AddLine(Point(5, 6), Point(19, 6), ink, stroke);
        list.AddLine(Point(10, 4), Point(14, 4), ink, stroke);
        list.AddLine(Point(10, 10), Point(10, 17), ink, stroke);
        list.AddLine(Point(14, 10), Point(14, 17), ink, stroke);
        ChromeControls.Tooltip("Ctrl+click: " + action, scale: scale);
        if (caption) {
            SecondaryControls.ContinueRow(ImGui.CalcTextSize(action).X);
            ImGui.AlignTextToFramePadding();
            ImGui.TextWrapped(action);
        }
        return reset;
    }

    private static Vector4 Colour(ImGuiCol slot) => ImGui.GetStyle().Colors[(int)slot];
    private static float Layer => ImGui.IsItemActive() ? MaterialKos.Press : ImGui.IsItemHovered() ? MaterialKos.Hover : 0;

    public static bool Switch(string label, ref bool value) {
        var separator = label.IndexOf("##", StringComparison.Ordinal);
        var caption = separator < 0 ? label : label[..separator];
        var text = ImGui.CalcTextSize(caption);
        var gap = ImGui.GetStyle().ItemInnerSpacing.X;
        var h = ImGui.GetFrameHeight();
        var track = new Vector2(MathF.Round(h * 1.625f), h);
        var size = new Vector2(track.X + (caption.Length == 0 ? 0 : gap + text.X), h);
        var min = ImGui.GetCursorScreenPos();
        // The native highlight surrounds the whole label. Replace only its paint, not navigation.
        ImGui.PushStyleColor(ImGuiCol.NavHighlight, Vector4.Zero);
        bool changed;
        try { changed = ChromeControls.Button(label, size); }
        finally { ImGui.PopStyleColor(); }
        if (!ImGui.IsItemVisible())
            return false;
        if (changed)
            value = !value;

        var draw = ImGui.GetWindowDrawList();
        var scale = SettingsTheme.Scale;
        var r = h / 2;
        var primary = Colour(ImGuiCol.CheckMark) with { W = 1 };
        var outline = Colour(ImGuiCol.TextDisabled);
        draw.AddRectFilled(min, min + track, ImGui.GetColorU32(value ? primary : Colour(ImGuiCol.FrameBg)), r);
        if (!value)
            draw.AddRect(min, min + track, ImGui.GetColorU32(outline), r, ImDrawFlags.None, 2 * scale);
        var centre = min + new Vector2(value ? track.X - r : r, r);
        var thumb = h * (ImGui.IsItemActive() ? .4375f : value ? .375f : .25f);
        var layer = Layer;
        if (layer > 0)
            draw.AddCircleFilled(centre, r * 1.25f, ImGui.GetColorU32((value ? primary : Colour(ImGuiCol.Text)) with { W = layer }), 24);
        draw.AddCircleFilled(centre, thumb, ImGui.GetColorU32(value ? MaterialKos.OnColor(primary) : outline), 24);
        if (ImGui.IsItemFocused() && ImGui.GetIO().NavVisible) {
            var pad = new Vector2(2 * scale);
            draw.AddRect(min - pad, min + track + pad, ImGui.GetColorU32(ImGuiCol.Text), r + pad.X, ImDrawFlags.None, 2 * scale);
        }
        if (caption.Length > 0)
            draw.AddText(min + new Vector2(track.X + gap, (h - text.Y) / 2), ImGui.GetColorU32(ImGuiCol.Text), caption);
        return changed;
    }

    public static void DrawButton(MaterialButton kind, Vector2 min, Vector2 size, string caption, Vector2 text, float wrap) {
        var primary = Colour(ImGuiCol.CheckMark) with { W = 1 };
        var (fill, ink) = kind switch {
            MaterialButton.Filled => (primary, MaterialKos.OnColor(primary)),
            MaterialButton.Tonal => (Colour(ImGuiCol.Button), Colour(ImGuiCol.Text)),
            _ => (Vector4.Zero, primary),
        };
        var draw = ImGui.GetWindowDrawList();
        var r = ImGui.GetFrameHeight() / 2;
        var layer = Layer;
        if (fill.W > 0)
            draw.AddRectFilled(min, min + size, ImGui.GetColorU32(fill), r);
        if (layer > 0)
            draw.AddRectFilled(min, min + size, ImGui.GetColorU32(ink with { W = layer }), r);
        if (kind == MaterialButton.Outlined)
            draw.AddRect(min, min + size, ImGui.GetColorU32(ImGuiCol.Border), r, ImDrawFlags.None, SettingsTheme.Scale);
        draw.AddText(ImGui.GetFont(), ImGui.GetFontSize(), min + (size - text) / 2, ImGui.GetColorU32(ink), caption, wrap);
    }
}
