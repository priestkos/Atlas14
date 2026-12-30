using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public static partial class ChromeControls {
    public static bool TextButton(string label, Vector2 size = default, float? scale = null, float? radius = null) =>
        ActionButton.Draw(label, label, new(ActionFaces.NativeText, Size: size, Scale: scale, Radius: radius));

    internal static string ComboPreview(string[] items, int selected) =>
        items.Length == 0 ? "" : items[Math.Clamp(selected, 0, items.Length - 1)];

    private static bool SettingsCombo(string id, ref int selected, string[] items) {
        if (!ImGui.BeginCombo(id, ComboPreview(items, selected)))
            return false;
        try {
            for (var i = 0; i < items.Length; i++) {
                ImGui.PushID(i);
                try {
                    if (Selectable(items[i], selected == i)) {
                        selected = i;
                        return true;
                    }
                    if (selected == i)
                        ImGui.SetItemDefaultFocus();
                }
                finally { ImGui.PopID(); }
            }
            return false;
        }
        finally { ImGui.EndCombo(); }
    }

    public static bool Combo(string id, ref int selected, string[] items, float? scale = null) {
        if (AtlasTheme.SettingsScheme is not null)
            return SettingsCombo(id, ref selected, items);

        selected = Math.Clamp(selected, 0, Math.Max(0, items.Length - 1));
        var s = scale ?? AtlasTheme.ChromeScale;
        var pos = ImGui.GetCursorScreenPos();
        var size = new Vector2(MathF.Max(40 * s, ImGui.CalcItemWidth()), AtlasTheme.ControlHeight * s);
        if (Button(id, size))
            ImGui.OpenPopup(id);
        var list = ImGui.GetWindowDrawList();
        using (var control = UiMotion.Control(list, pos, pos + size)) {
            list.AddRectFilled(pos, pos + size, ImGui.GetColorU32(new Vector4(1, 1, 1, .035f)),
                AtlasTheme.Radius.Control * s);
            list.AddRect(pos, pos + size, ImGui.GetColorU32(AtlasTheme.Border), AtlasTheme.Radius.Control * s);
            Feedback(list, pos, pos + size, scale: s);
            var label = items.Length == 0 ? "" : FitLabel(items[selected], size.X - 38 * s);
            list.AddText(pos + new Vector2(10 * s, (size.Y - ImGui.GetFontSize()) / 2),
                ImGui.GetColorU32(AtlasTheme.Primary), label);
            var center = pos + new Vector2(size.X - 15 * s, size.Y / 2);
            list.AddTriangleFilled(center + new Vector2(-4, -2) * s, center + new Vector2(4, -2) * s,
                center + new Vector2(0, 3) * s, ImGui.GetColorU32(AtlasTheme.Secondary));
        }
        var viewport = ImGui.GetWindowViewport();
        var menuSize = new Vector2(size.X,
            MathF.Min(MathF.Min(items.Length, 8) * AtlasTheme.ControlHeight * s + 16 * s, viewport.Size.Y - 28 * s));
        var bounds = ChromePopoverMath.Place(new(pos.X, pos.Y, pos.X + size.X, pos.Y + size.Y), menuSize,
            viewport.Pos + new Vector2(14 * s), viewport.Pos + viewport.Size - new Vector2(14 * s), 4 * s);
        using var style = PopupSurface.Push(PopupFaces.Chrome, scale: s);
        using var popup = UiMotion.Popup(id, !ImGui.IsKeyPressed(ImGuiKey.Escape, false), new(bounds.X, bounds.Y),
            menuSize, ImGuiWindowFlags.NoScrollWithMouse | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings,
            scale: s);
        if (!popup.Visible)
            return false;
        UiMotion.Scroll();
        var changed = false;
        for (var i = 0; i < items.Length; i++) {
            ImGui.PushID(i);
            if (Selectable(items[i], selected == i, new(0, AtlasTheme.ControlHeight * s), s)) {
                selected = i;
                changed = true;
                ImGui.CloseCurrentPopup();
            }
            if (selected == i && ImGui.IsWindowAppearing())
                UiMotion.ScrollToItem();
            ImGui.PopID();
        }
        return changed;
    }
}
