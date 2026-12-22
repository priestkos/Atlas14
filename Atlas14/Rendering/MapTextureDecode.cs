using System;
using System.Buffers.Binary;

namespace Atlas14.Rendering;

// Map art is BC1. Decoding it through Lumina (TexFile.ImageData -> BCnEncoder -> B8G8R8A8) and then Dalamud's
// GetRgbaImageData allocates four full-size arrays per texture (raw blocks, colours, BGRA, RGBA): about 64 MB on the
// large-object heap for one 2048x2048 map. This writes the RGBA result directly into one array. The output is meant
// to be byte-identical to that path (BCnEncoder 2.2.1 Bc1Block.Decode(useAlpha: false), RGB565 expansion and
// Interpolation.Interpolate); Atlas14.Tests/MapTextureDecodeTests checks the arithmetic, and the comparison against the
// real library on every map texture in the game files was done off-game with a scratch console.
internal static class MapTextureDecode {
    public static bool CanDecodeBc1(int width, int height, int dataLength) =>
        width > 0 && height > 0 && width % 4 == 0 && height % 4 == 0
        && (long)width / 4 * (height / 4) * 8 <= dataLength;

    public static byte[] Bc1ToRgba(ReadOnlySpan<byte> blocks, int width, int height) {
        if (!CanDecodeBc1(width, height, blocks.Length))
            throw new ArgumentException("BC1 data does not match the texture size.", nameof(blocks));
        var rgba = GC.AllocateUninitializedArray<byte>(checked(width * height * 4));
        Bc1ToRgba(blocks, width, height, rgba);
        return rgba;
    }

    public static void Bc1ToRgba(ReadOnlySpan<byte> blocks, int width, int height, Span<byte> rgba) {
        if (!CanDecodeBc1(width, height, blocks.Length) || rgba.Length < (long)width * height * 4)
            throw new ArgumentException("BC1 data does not match the texture size.");
        Span<byte> palette = stackalloc byte[16];
        var blocksWide = width / 4;
        var stride = width * 4;
        var source = 0;
        for (var by = 0; by < height / 4; by++)
            for (var bx = 0; bx < blocksWide; bx++, source += 8) {
                var c0 = BinaryPrimitives.ReadUInt16LittleEndian(blocks[source..]);
                var c1 = BinaryPrimitives.ReadUInt16LittleEndian(blocks[(source + 2)..]);
                var indices = BinaryPrimitives.ReadUInt32LittleEndian(blocks[(source + 4)..]);
                Palette(c0, c1, palette);
                var row = by * 4 * stride + bx * 16;
                for (var i = 0; i < 16; i++) {
                    var entry = (int)(indices >> (i * 2) & 3) * 4;
                    var target = row + (i >> 2) * stride + (i & 3) * 4;
                    rgba[target] = palette[entry];
                    rgba[target + 1] = palette[entry + 1];
                    rgba[target + 2] = palette[entry + 2];
                    rgba[target + 3] = 255;
                }
            }
    }

    // Four RGBA palette entries. c0 <= c1 is BCnEncoder's HasAlphaOrBlack: half-way colour plus black, and Lumina
    // decodes without alpha, so entry 3 is opaque black rather than transparent.
    internal static void Palette(ushort c0, ushort c1, Span<byte> palette) {
        Expand(c0, palette[..4]);
        Expand(c1, palette.Slice(4, 4));
        for (var channel = 0; channel < 3; channel++) {
            int a = palette[channel], b = palette[4 + channel];
            if (c0 <= c1) {
                palette[8 + channel] = Interpolate(a, b, 1, 2);
                palette[12 + channel] = 0;
            }
            else {
                palette[8 + channel] = Interpolate(a, b, 1, 3);
                palette[12 + channel] = Interpolate(a, b, 2, 3);
            }
        }
    }

    internal static void Expand(ushort colour, Span<byte> rgb) {
        var r = colour >> 11 & 0x1f;
        var g = colour >> 5 & 0x3f;
        var b = colour & 0x1f;
        rgb[0] = (byte)(r << 3 | r >> 2);
        rgb[1] = (byte)(g << 2 | g >> 4);
        rgb[2] = (byte)(b << 3 | b >> 2);
    }

    // BCnEncoder's Interpolation.Interpolate, kept in its float form so the rounding is the library's.
    internal static byte Interpolate(int a, int b, int num, int den) =>
        (byte)(int)(((den - num) * a + num * b) / (float)den);
}
