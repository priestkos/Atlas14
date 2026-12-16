namespace Atlas14.Rendering;

public partial class MapDrawingConfig {
    /// <summary>First launch: no setup screen and no What's new; only the defaults a new install should differ in.</summary>
    public void MarkFreshInstall() {
        ArrowPoints = PlayerArrowDirection.Camera;
        LastSeenChangelogVersion = Changelog.Latest;
    }
}
