using Atlas14.Classes;

namespace Atlas14.Rendering;

public static class MarkerOrder {
    public const int ZoneAreaTier = -2;

    public static int Tier(MarkerInfo marker) {
        if (ZoneAreaStyle.IsZoneArea(marker)) return ZoneAreaTier;
        var family = MarkerIcon.Family(marker);
        if (family == MarkerIconFamily.Pet && !marker.IsTarget) return -1;
        if (family == MarkerIconFamily.Player) return 3;
        if (marker.IsFlag || family is MarkerIconFamily.Flag or MarkerIconFamily.Pin) return 2;
        if (marker.IsTarget || marker.IsTracked || marker.IsObjective || marker.IsSpotlighted
            || marker.MarkerType is MarkerType.Fate or MarkerType.Stellar
            || family is MarkerIconFamily.Quest or MarkerIconFamily.Leve
                or MarkerIconFamily.Fate or MarkerIconFamily.FateBoss or MarkerIconFamily.FateCollect
                or MarkerIconFamily.FateDefend or MarkerIconFamily.FateEscort or MarkerIconFamily.FateSpecial)
            return 1;
        return 0;
    }
}
