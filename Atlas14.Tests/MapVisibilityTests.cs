using Atlas14.Rendering;
using Xunit;
using static Atlas14.Rendering.MarkerVisibilityState;

namespace Atlas14.Tests;

public class MapVisibilityTests {
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void NodeDoesNotHideMap(bool nameplatesHidden, bool targeting) {
        Assert.True(MapVisibilityRules.AllowUi(false, nameplatesHidden, targeting, true));
        Assert.False(MapVisibilityRules.AllowUi(false, nameplatesHidden, targeting, false));
        Assert.False(MapVisibilityRules.AllowUi(true, nameplatesHidden, targeting, true));
    }

    [Theory]
    [InlineData(MarkerIconFamily.Aetheryte)]
    [InlineData(MarkerIconFamily.Aethernet)]
    public void AutomaticPresetPreservesCrystal(MarkerIconFamily family) {
        Assert.Equal(Normal, MapVisibilityRules.Preset(family, Quiet, true, null));
        Assert.Equal(Quiet, MapVisibilityRules.Preset(family, Quiet, false, null));
        Assert.Equal(Quiet, MapVisibilityRules.Preset(family, Quiet, true, Quiet));
        Assert.Equal(Hidden, MapVisibilityRules.Preset(family, Quiet, true, Hidden));
        Assert.Equal(Loud, MapVisibilityRules.Preset(family, Loud, true, null));
        Assert.Equal(Quiet, MapVisibilityRules.Preset(MarkerIconFamily.Shop, Quiet, true, null));
    }

    [Fact]
    public void ShowCommandRequestsMissingNativeMapOnlyWhenAllowed() {
        Assert.True(MapVisibilityRules.NeedsShow(true, false, false));
        Assert.False(MapVisibilityRules.NeedsShow(false, false, false));
        Assert.False(MapVisibilityRules.NeedsShow(true, true, false));
        Assert.False(MapVisibilityRules.NeedsShow(true, false, true));
    }

    [Fact]
    public void NormalGameplay() => Assert.True(MapVisibilityRules.AllowUi(false, false, false, false));
}
