using System.Text.Json.Serialization;

namespace Atlas14.Rendering;

public partial class MapDrawingConfig : IJsonOnDeserialized {
    void IJsonOnDeserialized.OnDeserialized() {
        MigrateRetiredSettings();
        if (!ToolbarAnchorExplicit && ToolbarAnchor == ChromeAnchor.TopLeft)
            ToolbarAnchor = ChromeAnchor.TopCenter;
        if (!LocationAnchorExplicit && LocationAnchor == ChromeAnchor.BottomRight)
            LocationAnchor = ChromeAnchor.BottomCenter;
        if (!CoordinateAnchorExplicit && CoordinateAnchor == ChromeAnchor.BottomRight)
            CoordinateAnchor = ChromeAnchor.BottomCenter;
    }
}
