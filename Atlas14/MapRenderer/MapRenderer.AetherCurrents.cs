using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Classes;
using Atlas14.Controllers;
using Atlas14.Rendering;

namespace Atlas14.MapRenderer;

public partial class MapRenderer {
    private readonly AetherMarkerCache aetherMarkers = new();

    private unsafe void DrawAetherCurrentMarkers() {
        var config = Rendering.MapDrawContext.Current.Config;
        if (!config.IsAtlas || !config.Markers.ShowAetherCurrents || Service.ClientState.IsPvP)
            return;
        var points = AetherCurrentsGame.Uncollected();
        aetherMarkers.Update(AgentMap.Instance()->SelectedMapId, points);
        for (var i = 0; i < points.Length; i++) {
            var point = points[i];
            if (!aetherMarkers.ShouldDraw(point.EObjId)) continue;
            var marker = aetherMarkers.Markers[i];
            marker.Position = (new Vector2(point.X, point.Z) * DrawHelpers.GetMapScaleFactor()
                - DrawHelpers.GetMapOffsetVector() + DrawHelpers.GetMapCenterOffsetVector()) * Scale;
            marker.Offset = DrawPosition;
            marker.Scale = Scale;
            DrawHelpers.DrawMapMarker(marker);
        }
    }
}
