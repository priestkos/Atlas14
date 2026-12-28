using System.Numerics;
using Atlas14.Rendering;
using KosLib;
using Xunit;

namespace Atlas14.Tests;

/// <summary>
/// The KosLib look on the map chrome: text on a card must stay readable whatever map art is under the card, since
/// the card is translucent. Worst cases are a pure white and a pure black map behind it.
/// </summary>
public class PaletteTests {
    private static readonly Vector4 White = Vector4.One, Black = new(0, 0, 0, 1);

    private static float Worst(Vector4 ink) =>
        MathF.Min(KosColor.Contrast(ink, KosColor.Over(AtlasPalette.Surface, White)),
                  KosColor.Contrast(ink, KosColor.Over(AtlasPalette.Surface, Black)));

    [Fact] public void TextIsReadableOnAnyMap() => Assert.True(Worst(AtlasPalette.Text) >= 4.5f, $"{Worst(AtlasPalette.Text):0.00}:1");
    [Fact] public void SecondaryTextIsReadableOnAnyMap() => Assert.True(Worst(AtlasPalette.SecondaryText) >= 4.5f, $"{Worst(AtlasPalette.SecondaryText):0.00}:1");
    [Fact] public void AccentIsVisibleOnAnyMap() => Assert.True(Worst(AtlasPalette.Accent) >= 3f, $"{Worst(AtlasPalette.Accent):0.00}:1");
    [Fact] public void WarmAccentIsVisibleOnAnyMap() => Assert.True(Worst(AtlasPalette.WarmAccent) >= 3f, $"{Worst(AtlasPalette.WarmAccent):0.00}:1");

    [Fact]
    public void SettingsHeadingOnNormalAndHoveredRows() {
        var background = AtlasPalette.Surface with { W = 1 };
        var hover = KosColor.Over(White with { W = .06f }, background);
        Assert.True(KosColor.Contrast(AtlasPalette.SettingsGold, background) >= 4.5f);
        Assert.True(KosColor.Contrast(AtlasPalette.SettingsGold, hover) >= 4.5f);
    }

    [Fact]
    public void ControlFailsAtALowerCardAlpha() {
        // Proves the check can fail: the same text on a 40% card over a white map is not readable.
        var thin = AtlasPalette.Surface with { W = .4f };
        Assert.True(KosColor.Contrast(AtlasPalette.SecondaryText, KosColor.Over(thin, White)) < 4.5f);
    }

    [Fact]
    public void ColoursComeFromTheKosMosScheme() {
        var scheme = MaterialKos.Scheme(KosAccent.KosMos, light: false)!;
        Assert.Equal(scheme.Primary, AtlasPalette.Accent);
        Assert.Equal(scheme.Tertiary, AtlasPalette.WarmAccent);
        Assert.Equal(scheme.OnSurface, AtlasPalette.Text);
        Assert.Equal(scheme.SurfaceContainer with { W = .85f }, AtlasPalette.Surface);
    }
}
