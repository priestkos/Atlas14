using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public class TextSizeTests {
    [Fact] public void NormalIsTheOriginalSize() => Assert.Equal(1f, MapDrawingConfig.TextFactor(TextSizeMode.Normal));

    [Fact]
    public void LargeIsTheDefaultAndBigger() {
        Assert.Equal(TextSizeMode.Large, new MapDrawingConfig().TextSize);
        Assert.True(MapDrawingConfig.TextFactor(TextSizeMode.Large) > 1);
        Assert.True(MapDrawingConfig.TextFactor(TextSizeMode.Larger) > MapDrawingConfig.TextFactor(TextSizeMode.Large));
    }

    [Theory]
    // body 14 px and small 12 px, as AtlasTheme multiplies them; the font sizes 14/16/18 exist in TextDrawing.Sizes
    [InlineData(TextSizeMode.Large, 14, 16)]
    [InlineData(TextSizeMode.Large, 12, 14)]
    [InlineData(TextSizeMode.Larger, 14, 18)]
    [InlineData(TextSizeMode.Larger, 12, 16)]
    public void LandsOnAFontSize(TextSizeMode mode, float baseSize, int expected) =>
        Assert.Equal(expected, (int)System.MathF.Round(baseSize * MapDrawingConfig.TextFactor(mode)));

    [Fact] public void UnknownSavedValueFallsBackToNormal() => Assert.Equal(1f, MapDrawingConfig.TextFactor((TextSizeMode)99));
}
