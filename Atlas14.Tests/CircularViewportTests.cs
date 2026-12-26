using System.Numerics;
using Xunit;

namespace Atlas14.Rendering;

// Only the viewport inputs from the game-dependent part of MapDrawingConfig.
public partial class MapDrawingConfig {
    public bool IsAtlas, MapCircle, ClampToMap, ViewportSmallMap, FitSmallRoomsToContent;
}

public class CircularViewportTests {
    private static readonly Vector2 Texture = new(2048);
    private readonly MapDrawingConfig config = new() { IsAtlas = true, MapCircle = true, ClampToMap = true };

    [Theory]
    [InlineData(1000, 500)]
    [InlineData(500, 1000)]
    public void HiddenMarginsDoNotRaiseTheZoomFloor(int width, int height) {
        var frame = new Vector2(width, height);
        var limits = ViewportMath.Limits(config, frame, Texture);
        Assert.False(limits.Small);
        Assert.Equal(500f / 2048, limits.Minimum);
        config.MapCircle = false;
        Assert.Equal(1000f / 2048, ViewportMath.Limits(config, frame, Texture).Minimum);
    }

    [Fact]
    public void ReapplyingBoundsPreservesTheCircularZoomAnchorNearTheMapEdge() {
        var frame = new Vector2(1000, 500);
        var anchor = ViewportMath.ZoomOffset(config, frame, Texture, new(900, 0), Vector2.Zero, 2, 1);
        Assert.Equal(new Vector2(774, 0), anchor);
        Assert.Equal(anchor, ViewportMath.Constrain(config, frame, Texture, 1, anchor).Offset);
    }
}
