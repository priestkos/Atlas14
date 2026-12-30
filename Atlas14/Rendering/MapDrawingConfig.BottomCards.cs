namespace Atlas14.Rendering;

public enum LocationCardContent {
    AreaOnly, Zone, ZoneAndArea, RegionZoneArea
}
public enum CoordinateContent {
    Player, Cursor, Both
}

public partial class MapDrawingConfig {
    public LocationCardContent LocationCardShows = LocationCardContent.ZoneAndArea;
    public CoordinateContent CoordinatesShow = CoordinateContent.Both;
    public bool LocationAnchorExplicit;
    public bool CoordinateAnchorExplicit;
}