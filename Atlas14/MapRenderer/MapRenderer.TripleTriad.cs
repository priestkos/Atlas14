using Atlas14.Classes;
using Atlas14.Controllers;

namespace Atlas14.MapRenderer;

public partial class MapRenderer {
    private void DrawTripleTriadMarkers() {
        foreach (var point in TripleTriadGame.Visible()) {
            var marker = point.Marker;
            marker.Position = (point.Row.World * DrawHelpers.GetMapScaleFactor()
                - DrawHelpers.GetMapOffsetVector() + DrawHelpers.GetMapCenterOffsetVector()) * Scale;
            marker.Offset = DrawPosition;
            marker.Scale = Scale;
            DrawHelpers.DrawMapMarker(marker);
        }
    }
}
