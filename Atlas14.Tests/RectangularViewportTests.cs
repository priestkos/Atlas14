using System.Numerics;
using Xunit;

namespace Atlas14.Rendering;

// Only the viewport inputs from the game-dependent part of MapDrawingConfig.
public partial class MapDrawingConfig {
    public bool ClampToMap, ViewportSmallMap, FitSmallRoomsToContent;
}

public class RectangularViewportTests {
    private static readonly Vector2 Texture = new(2048);
    private readonly MapDrawingConfig config = new() { ClampToMap = true };

    [Theory]
    [InlineData(1000, 500)]
    [InlineData(500, 1000)]
    public void BothAxesSetTheZoomFloor(int width, int height) {
        var frame = new Vector2(width, height);
        var limits = ViewportMath.Limits(config, frame, Texture);
        Assert.False(limits.Small);
        Assert.Equal(1000f / 2048, limits.Minimum);
    }

    [Fact]
    public void ReapplyingBoundsPreservesTheRectangularZoomAnchorNearTheMapEdge() {
        var frame = new Vector2(1000, 500);
        var anchor = ViewportMath.ZoomOffset(config, frame, Texture, new(900, 0), Vector2.Zero, 2, 1);
        Assert.Equal(new Vector2(524, 0), anchor);
        Assert.Equal(anchor, ViewportMath.Constrain(config, frame, Texture, 1, anchor).Offset);
    }
}
