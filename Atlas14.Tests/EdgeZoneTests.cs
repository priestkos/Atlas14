using System.Numerics;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

/// <summary>The map window's own resize corners and move bands (Atlas14 look), on a 400 x 300 window at scale 1.</summary>
public class EdgeZoneTests {
    private static readonly Vector2 Min = new(100, 100), Max = new(500, 400);
    private static WindowEdgeZone At(float x, float y, float scale = 1) => WindowEdgeZones.At(new(x, y), Min, Max, false, scale);

    [Fact] public void TwentyPixelsInFromTheCornerResizes() => Assert.Equal(WindowEdgeZone.CornerSE, At(480, 380)); // was None at 14 px
    [Fact] public void CornerZoneScalesWithTheUi() => Assert.Equal(WindowEdgeZone.CornerSE, At(460, 360, scale: 1.5f));
    [Fact] public void ThirtyPixelsInIsTheMap() => Assert.Equal(WindowEdgeZone.None, At(470, 370));
    [Fact] public void AllFourCorners() {
        Assert.Equal(WindowEdgeZone.CornerNW, At(120, 120));
        Assert.Equal(WindowEdgeZone.CornerNE, At(480, 120));
        Assert.Equal(WindowEdgeZone.CornerSW, At(120, 380));
    }
    [Fact] public void EdgeBandStillMoves() => Assert.Equal(WindowEdgeZone.MoveSouth, At(300, 397));
    [Fact] public void MiddleIsTheMap() => Assert.Equal(WindowEdgeZone.None, At(300, 250));
    [Fact] public void OutsideIsNothing() => Assert.Equal(WindowEdgeZone.None, At(510, 410));
    [Fact] public void ATinyWindowKeepsItsCentre() {
        // the corner is capped at half the short side, so a 40 x 40 window still has a centre that is not a corner
        Assert.Equal(WindowEdgeZone.CornerNW, WindowEdgeZones.At(new(10, 10), Vector2.Zero, new(40, 40), false, 1));
        Assert.Equal(WindowEdgeZone.None, WindowEdgeZones.At(new(20, 20), Vector2.Zero, new(40, 40), false, 1));
    }
}
