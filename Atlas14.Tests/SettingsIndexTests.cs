using Atlas14.Rendering;
using KosLib;
using Xunit;

namespace Atlas14.Tests;

public class SettingsIndexTests {
    [Theory]
    [InlineData(1f)]
    [InlineData(1.5f)]
    [InlineData(2f)]
    public void RailReservesRoomForTheEditor(float scale) {
        for (int width = 300; width <= 1200; width++) {
            var index = SettingsIndex.Measure(width * scale, scale, 96 * scale);
            Assert.True(index.Width + 12 * scale + Math.Min(440, width - 68) * scale <= width * scale);
            Assert.Equal(width >= 640, !index.Compact);
            if (!index.Compact) Assert.True(index.Width >= 160 * scale);
        }
        Assert.True(SettingsIndex.Measure(650 * scale, scale, 154 * scale).Compact);
    }

    [Fact]
    public void IndexAndGroupInkStayLegible() {
        foreach (var fill in new[] { SettingsIndex.Paper, SettingsIndex.Active, SettingsIndex.Band })
            foreach (var ink in new[] { AtlasPalette.Text, AtlasPalette.SecondaryText, AtlasPalette.WarmAccent })
                Assert.True(KosColor.Contrast(ink, fill) >= 4.5f);
    }
}
