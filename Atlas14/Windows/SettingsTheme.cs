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
    private readonly bool previousMotion;
    private readonly bool previousSettings;
    private readonly bool previousType;
    internal static bool SettingsType { get; private set; }
    private readonly SettingsColours.Scope? colours;
    private int styleCount;

    internal static Vector2 TitleSpacing(Vector2 current, float scale) =>
        new(MathF.Max(current.X, 8 * scale), current.Y);

    private SettingsTheme(SystemConfig config, bool settingsType) {
        motionPolicy = UiMotion.Policy(config);
        previousMotion = MaterialKos.Motion;
        previousSettings = AtlasTheme.InSettings;
        previousType = SettingsType;
        try {
            SettingsType = settingsType;
            AtlasTheme.InSettings = true;
            MaterialKos.Motion = UiMotion.Full;
            font = Font(14);
            colours = SettingsColours.PushStyle();
            var spacing = TitleSpacing(ImGui.GetStyle().ItemInnerSpacing, Scale);
            ImGui.PushStyleVar(ImGuiStyleVar.ItemInnerSpacing, spacing);
            styleCount++;
            ImGui.PushStyleVar(ImGuiStyleVar.SelectableTextAlign, new Vector2(0, .5f));
            styleCount++;
        }
        catch {
            Pop();
            throw;
        }
    }

    public static SettingsTheme Push(SystemConfig config, bool settingsType = false) => new(config, settingsType);

    public void Pop() {
        try {
            try {
                if (styleCount > 0) ImGui.PopStyleVar(styleCount);
            }
            finally { colours?.Dispose(); }
        }
        finally {
            try { font?.Dispose(); }
            finally {
                MaterialKos.Motion = previousMotion;
                AtlasTheme.InSettings = previousSettings;
                SettingsType = previousType;
                motionPolicy.Dispose();
            }
        }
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
