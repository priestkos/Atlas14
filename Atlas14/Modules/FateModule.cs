using Atlas14.Classes;

namespace Atlas14.Modules;

public class FateModule : ModuleBase {
    public override bool ProcessMarker(MarkerInfo markerInfo) =>
        markerInfo.MarkerType is MarkerType.Fate && System.MapRenderer.PrepareFateProgress(markerInfo);
}