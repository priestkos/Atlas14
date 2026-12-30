using System.Text.Json.Serialization;

namespace Atlas14.Rendering;

public partial class MapDrawingConfig : IJsonOnDeserialized {
    [JsonInclude, JsonPropertyName("PinChrome"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    private bool LegacyPinChrome { get; set; }

    void IJsonOnDeserialized.OnDeserialized() {
        if (LegacyPinChrome) {
            AutoHideChrome = false;
            LegacyPinChrome = false;
        }
        MigrateRetiredSettings();
        if (!ToolbarAnchorExplicit && ToolbarAnchor == ChromeAnchor.TopLeft)
            ToolbarAnchor = ChromeAnchor.TopCenter;
        if (!LocationAnchorExplicit && LocationAnchor == ChromeAnchor.BottomRight)
            LocationAnchor = ChromeAnchor.BottomCenter;
        if (!CoordinateAnchorExplicit && CoordinateAnchor == ChromeAnchor.BottomRight)
            CoordinateAnchor = ChromeAnchor.BottomCenter;
    }
}
