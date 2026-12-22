using Atlas14.Rendering;
using BCnEncoder.Decoder;
using BCnEncoder.Shared;
using Xunit;

namespace Atlas14.Tests;

// Atlas14's BC1 decoder must give exactly what the game-data path gave before (Lumina hands BC1 to BCnEncoder
// 2.2.1 without alpha, then Dalamud swaps BGRA to RGBA). These compare against that same library version.
public class MapTextureDecodeTests {
    private static byte[] Library(byte[] blocks, int width, int height) {
        var colours = new BcDecoder().DecodeRaw(blocks, width, height, CompressionFormat.Bc1);
        var rgba = new byte[colours.Length * 4];
        for (var i = 0; i < colours.Length; i++) {
            rgba[i * 4] = colours[i].r;
            rgba[i * 4 + 1] = colours[i].g;
            rgba[i * 4 + 2] = colours[i].b;
            rgba[i * 4 + 3] = colours[i].a;
        }
        return rgba;
    }

    [Fact]
    public void RandomBlocksMatchTheLibrary() {
        var random = new Random(14);
        const int width = 256, height = 128;
        var blocks = new byte[width / 4 * (height / 4) * 8];
        random.NextBytes(blocks);
        // A quarter of the blocks get equal endpoints, the c0 <= c1 branch random bytes rarely reach.
        for (var b = 0; b < blocks.Length; b += 32) {
            blocks[b + 2] = blocks[b];
            blocks[b + 3] = blocks[b + 1];
        }
        Assert.Equal(Library(blocks, width, height), MapTextureDecode.Bc1ToRgba(blocks, width, height));
    }

    [Fact]
    public void EveryEndpointPairInOneChannelMatchesTheLibrary() {
        // All 32 x 32 red endpoints in both orders, each block using all four indices.
        var blocks = new List<byte>();
        for (var r0 = 0; r0 < 32; r0++)
            for (var r1 = 0; r1 < 32; r1++) {
                var c0 = (ushort)(r0 << 11 | 17 << 5 | 9);
                var c1 = (ushort)(r1 << 11 | 40 << 5 | 30);
                blocks.AddRange(BitConverter.GetBytes(c0));
                blocks.AddRange(BitConverter.GetBytes(c1));
                blocks.AddRange(BitConverter.GetBytes(0b11_10_01_00_11_10_01_00_11_10_01_00_11_10_01_00u));
            }
        var data = blocks.ToArray();
        const int width = 32 * 4, height = 32 * 4;
        Assert.Equal(Library(data, width, height), MapTextureDecode.Bc1ToRgba(data, width, height));
    }

    [Fact]
    public void InterpolationIsIntegerDivisionForEveryByte() {
        for (var a = 0; a < 256; a++)
            for (var b = 0; b < 256; b++) {
                Assert.Equal((a + b) / 2, MapTextureDecode.Interpolate(a, b, 1, 2));
                Assert.Equal((2 * a + b) / 3, MapTextureDecode.Interpolate(a, b, 1, 3));
                Assert.Equal((a + 2 * b) / 3, MapTextureDecode.Interpolate(a, b, 2, 3));
            }
    }

    [Fact]
    public void BlocksLandInRowMajorOrder() {
        // 8x8: four blocks, each a solid endpoint colour (index 0 everywhere).
        ushort[] colours = [0xF800, 0x07E0, 0x001F, 0xFFFF];
        var data = colours.SelectMany(c => BitConverter.GetBytes(c).Concat(new byte[] { 0, 0, 0, 0, 0, 0 })).ToArray();
        var rgba = MapTextureDecode.Bc1ToRgba(data, 8, 8);
        byte[] Pixel(int x, int y) => rgba.AsSpan((y * 8 + x) * 4, 4).ToArray();
        Assert.Equal(new byte[] { 255, 0, 0, 255 }, Pixel(0, 0));
        Assert.Equal(new byte[] { 0, 255, 0, 255 }, Pixel(7, 3));
        Assert.Equal(new byte[] { 0, 0, 255, 255 }, Pixel(0, 4));
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, Pixel(7, 7));
    }

    [Fact]
    public void RejectsSizesItCannotDecode() {
        Assert.False(MapTextureDecode.CanDecodeBc1(6, 8, 1000));
        Assert.False(MapTextureDecode.CanDecodeBc1(8, 8, 31));
        Assert.True(MapTextureDecode.CanDecodeBc1(8, 8, 32));
        Assert.Throws<ArgumentException>(() => MapTextureDecode.Bc1ToRgba(new byte[8], 8, 8));
    }
}

public class MapLayerBlendTests {
    // The blend before this change (cloned the background, then multiplied), kept as the reference.
    private static MapLayerPixels? Before(MapLayerPixels background, MapLayerPixels foreground) {
        if (!MapLayerBlend.Valid(foreground))
            return null;
        if (!MapLayerBlend.Valid(background) || background.Width != foreground.Width
            || background.Height != foreground.Height)
            return foreground;
        var pixels = (byte[])background.Rgba.Clone();
        for (var i = 0; i < pixels.Length / 4; i++)
            for (var channel = 0; channel < 3; channel++)
                pixels[i * 4 + channel] = (byte)(pixels[i * 4 + channel] * foreground.Rgba[i * 4 + channel] / 255);
        return new(background.Width, background.Height, pixels);
    }

    private static MapLayerPixels Random(int width, int height, int seed) {
        var rgba = new byte[width * height * 4];
        new Random(seed).NextBytes(rgba);
        return new(width, height, rgba);
    }

    [Fact]
    public void ComposeMatchesTheOldBlendAndWritesInPlace() {
        var background = Random(64, 32, 1);
        var foreground = Random(64, 32, 2);
        var expected = Before(background, foreground)!.Rgba;
        var composed = MapLayerBlend.ComposeInto(background, foreground)!;
        Assert.Same(background.Rgba, composed.Rgba);
        Assert.Equal(expected, composed.Rgba);
    }

    [Fact]
    public void FallsBackToForegroundLikeBefore() {
        var foreground = Random(16, 16, 3);
        Assert.Same(foreground, MapLayerBlend.ComposeInto(Random(32, 16, 4), foreground));
        Assert.Same(foreground, MapLayerBlend.ComposeInto(null, foreground));
        Assert.Null(MapLayerBlend.ComposeInto(Random(16, 16, 5), new MapLayerPixels(16, 16, new byte[7])));
    }
}
