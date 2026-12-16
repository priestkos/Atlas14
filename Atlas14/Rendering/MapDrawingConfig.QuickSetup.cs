namespace Atlas14.Rendering;

public partial class MapDrawingConfig {
    public bool QuickSetupDone = true;
    public void MarkFreshInstall() {
        QuickSetupDone = false;
        ArrowPoints = PlayerArrowDirection.Camera;
        LastSeenChangelogVersion = Changelog.Latest;
    }
}
