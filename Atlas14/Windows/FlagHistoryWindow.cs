using System;
using System.Collections.Immutable;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Atlas14.Compat.Window;
using Atlas14.Data;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public class FlagHistoryWindow : Window {
    public FlagHistoryWindow() : base("Atlas14 Flag History Window", new Vector2(400.0f, 400.0f)) {
    }

    protected override void DrawContents() {
        var width = ImGui.GetContentRegionAvail().X;
        var gap = MathF.Max(ImGui.GetStyle().ItemSpacing.X, 8 * SettingsTheme.Scale);
        var buttons = SecondaryControls.Width("Focus") + gap + SecondaryControls.Width("Place");
        var image = MathF.Min(155 * ImGuiHelpers.GlobalScale, width - gap - buttons - 2);
        if (image < ImGui.GetFrameHeight() * 2)
            image = 0;
        var rows = width >= buttons + 2 ? 1 : 2;
        var height = MathF.Ceiling(4 * ImGui.GetTextLineHeightWithSpacing()
            + rows * ImGui.GetFrameHeightWithSpacing());
        ImGuiClip.ClippedDraw(System.FlagConfig.FlagHistory.ToImmutableList(),
            flag => DrawFlag(flag, height, image), height + ImGui.GetStyle().ItemSpacing.Y);
    }

    private void DrawFlag(Flag flag, float height, float image) {
        using var id = ImRaii.PushId(flag.GetIdString());
        using var container = ImRaii.Child("flag_container", new Vector2(0, height));
        if (!container.Success)
            return;
        if (image > 0) {
            using (ImRaii.Child("flag_image_container", new Vector2(image, ImGui.GetContentRegionAvail().Y))) {
                DrawFlagImage(flag);
            }
            ImGui.SameLine();
        }
        using var content = ImRaii.Child("flag_contents_container", ImGui.GetContentRegionAvail());
        if (content.Success) {
            DrawFlagData(flag);
            DrawButtons(flag);
        }
    }

    private void DrawFlagImage(Flag flag) {
        var texture = flag.GetMapTexture();
        if (texture is not null) {
            ImGui.Image(texture.Handle, ImGui.GetContentRegionAvail(), new Vector2(0.15f, 0.15f),
                new Vector2(0.85f, 0.85f));
        }
        else {
            ImGui.Dummy(ImGui.GetContentRegionAvail());
        }
    }

    private void DrawFlagData(Flag flag) {
        var width = ImGui.GetContentRegionAvail().X;
        void Line(string text, Vector4 color) {
            var label = ChromeControls.FitLabel(text, width);
            ImGui.TextColored(color, label);
            if (label != text)
                ChromeControls.Tooltip(text, scale: SettingsTheme.Scale);
        }
        Line(flag.GetMap().PlaceName.Value.Name.ExtractText(), AtlasTheme.Primary);
        var coordinate = flag.GetMapCoordinate();
        Line($"{coordinate.X:F1}, {coordinate.Y:F1}", AtlasTheme.Primary);
        Line(flag.GetTerritoryType().PlaceNameZone.Value.Name.ExtractText(), AtlasTheme.Secondary);
        if (flag.IsFlagSet())
            Line("Flag is currently active", AtlasTheme.Crystal);
        else
            ImGui.Dummy(new Vector2(1, ImGui.GetTextLineHeight()));
    }

    private void DrawButtons(Flag flag) {
        if (SecondaryControls.Button("Focus", requireFullHeight: true))
            flag.Focus();
        using (ImRaii.Disabled(flag.IsFlagSet())) {
            if (SecondaryControls.Button("Place", inline: true, requireFullHeight: true))
                flag.PlaceFlag();
        }
    }

    public override void OnClose() {
        System.WindowManager.RemoveWindow(this);
    }
}
