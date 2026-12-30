using System;
using System.Numerics;
using KosLib;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed class SettingsTheme {
    private readonly UiMotion.PolicyScope motionPolicy;
    private readonly IDisposable? font;
    private readonly bool? previousMotion;

    internal static Vector2 TitleSpacing(Vector2 current, float scale) =>
        new(MathF.Max(current.X, 8 * scale), current.Y);

    private SettingsTheme(SystemConfig config) {
        motionPolicy = UiMotion.Policy(config);
        // Aethernet and What's New share Push but retain their own chrome.
        if (AtlasTheme.SettingsScheme is not null) {
            var spacing = TitleSpacing(ImGui.GetStyle().ItemInnerSpacing, Scale);
            ImGui.PushStyleVar(ImGuiStyleVar.ItemInnerSpacing, spacing);
            ImGui.PushStyleVar(ImGuiStyleVar.SelectableTextAlign, new Vector2(0, .5f));
            previousMotion = MaterialKos.Motion;
            MaterialKos.Motion = UiMotion.Full;
            return;
        }
        font = Font(14);
        var scale = Scale;
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(12) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(8, 6) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.CellPadding, new Vector2(12, 4) * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, AtlasTheme.Radius.Card * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, AtlasTheme.Radius.Card * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, AtlasTheme.Radius.Control * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, AtlasTheme.Radius.Popup * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 1);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarSize, 10 * scale);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, AtlasTheme.Radius.Pill(new Vector2(10 * scale)));
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, AtlasTheme.Radius.Inner(AtlasTheme.Radius.Control * scale, 2 * scale));
        ImGui.PushStyleVar(ImGuiStyleVar.DisabledAlpha, .7f);
        var surface = AtlasTheme.Surface with { W = 1 };
        var hover = new Vector4(1, 1, 1, .06f);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, surface);
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, surface);
        ImGui.PushStyleColor(ImGuiCol.Border, AtlasTheme.Border);
        ImGui.PushStyleColor(ImGuiCol.BorderShadow, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.Text, AtlasTheme.Primary);
        ImGui.PushStyleColor(ImGuiCol.TextDisabled, AtlasTheme.Secondary);
        ImGui.PushStyleColor(ImGuiCol.TitleBg, surface);
        ImGui.PushStyleColor(ImGuiCol.TitleBgActive, surface);
        ImGui.PushStyleColor(ImGuiCol.TitleBgCollapsed, surface);
        ImGui.PushStyleColor(ImGuiCol.FrameBg, new Vector4(1, 1, 1, .025f));
        ImGui.PushStyleColor(ImGuiCol.FrameBgHovered, hover);
        ImGui.PushStyleColor(ImGuiCol.FrameBgActive, new Vector4(1, 1, 1, .08f));
        ImGui.PushStyleColor(ImGuiCol.Button, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, hover);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(1, 1, 1, .10f));
        ImGui.PushStyleColor(ImGuiCol.Header, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.HeaderHovered, hover);
        ImGui.PushStyleColor(ImGuiCol.HeaderActive, hover);
        ImGui.PushStyleColor(ImGuiCol.Separator, AtlasTheme.Border);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrab, new Vector4(1, 1, 1, .18f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabHovered, new Vector4(1, 1, 1, .3f));
        ImGui.PushStyleColor(ImGuiCol.ScrollbarGrabActive, new Vector4(1, 1, 1, .4f));
        ImGui.PushStyleColor(ImGuiCol.CheckMark, config.AccentColor);
        ImGui.PushStyleColor(ImGuiCol.SliderGrab, config.AccentColor);
        ImGui.PushStyleColor(ImGuiCol.SliderGrabActive, config.AccentColor);
        ImGui.PushStyleColor(ImGuiCol.ResizeGrip, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripHovered, hover);
        ImGui.PushStyleColor(ImGuiCol.ResizeGripActive, config.AccentColor);
    }

    public static SettingsTheme Push(SystemConfig config) => new(config);
    public void Pop() {
        motionPolicy.Dispose();
        if (previousMotion is { } motion) {
            MaterialKos.Motion = motion;
            ImGui.PopStyleVar(2);
            return;
        }
        ImGui.PopStyleColor(30);
        ImGui.PopStyleVar(14);
        font?.Dispose();
    }

    public static float Scale => MapDrawContext.Current.GlobalScale;
    public static IDisposable
        ? Font(float size, ChromeFontRole role = ChromeFontRole.Body) =>
            MapDrawContext.Current.GetChromeFont(size * Scale * AtlasTheme.TextScale, role)?.Push();

    public static void Helper(string text) {
        EmptyState.Draw(text, EmptyFaces.SettingsHelper, Scale);
    }

    internal static string SwitchCaption(string id, string? label) =>
        string.IsNullOrEmpty(label) ? id : label + (id.StartsWith("##", StringComparison.Ordinal) ? id : "##" + id);

    public static bool Toggle(string id, ref bool value, string? label = null) =>
        FamilyInput.Switch(SwitchCaption(id, label), ref value);

    public static bool Slider(string id, ref float value, float min, float max, string format, Vector4 accent,
        bool integer = false) {
        if (!integer)
            return ImGui.SliderFloat(id, ref value, min, max, format, ImGuiSliderFlags.AlwaysClamp);

        var number = (int)value;
        if (!ImGui.SliderInt(id, ref number, (int)min, (int)max, format, ImGuiSliderFlags.AlwaysClamp))
            return false;
        value = number;
        return true;
    }
}
