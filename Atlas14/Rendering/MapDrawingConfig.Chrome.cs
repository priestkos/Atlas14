using System.Text.Json.Serialization;

namespace Atlas14.Rendering;

public partial class MapDrawingConfig : IJsonOnDeserialized {
    public int SettingsPalette;
    public int SettingsFont;

    void IJsonOnDeserialized.OnDeserialized() {
        if ((uint)SettingsPalette >= KosLib.KosStyles.Labels.Length) SettingsPalette = 0;
        SettingsFont = KosLib.KosFonts.Normalize(SettingsFont);
        MigrateRetiredSettings();
        if (!ToolbarAnchorExplicit && ToolbarAnchor == ChromeAnchor.TopLeft)
            ToolbarAnchor = ChromeAnchor.TopCenter;
        if (!LocationAnchorExplicit && LocationAnchor == ChromeAnchor.BottomRight)
            LocationAnchor = ChromeAnchor.BottomCenter;
        if (!CoordinateAnchorExplicit && CoordinateAnchor == ChromeAnchor.BottomRight)
            CoordinateAnchor = ChromeAnchor.BottomCenter;
    }
}