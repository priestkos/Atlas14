namespace Atlas14.Rendering;

public partial class MapDrawingConfig {
    /// <summary>Defaults specific to a fresh installation.</summary>
    public void MarkFreshInstall() {
        ArrowPoints = PlayerArrowDirection.Camera;
    }
}
