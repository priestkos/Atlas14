using System.Numerics;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public class IconOverrideTests {
    [Fact]
    public void FlagAndTargetAreNeverHidden() {
        var hidden = new IconOverride { Hide = true };
        Assert.True(IconOverrides.Hides(hidden, flagOrTarget: false));
        Assert.False(IconOverrides.Hides(hidden, flagOrTarget: true));
        Assert.False(IconOverrides.Hides(null, false));
    }

    [Fact]
    public void ScaleIsClampedAndDefaultsToOne() {
        Assert.Equal(1f, IconOverrides.ScaleOf(null));
        Assert.Equal(1f, IconOverrides.ScaleOf(new IconOverride { Scale = float.NaN }));
        Assert.Equal(IconOverrides.MinScale, IconOverrides.ScaleOf(new IconOverride { Scale = 0 }));
    }

    [Fact] public void NoTintIsWhite() => Assert.Equal(Vector4.One, IconOverrides.Unpack(0));
}
