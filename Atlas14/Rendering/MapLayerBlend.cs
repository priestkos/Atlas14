namespace Atlas14.Rendering;

internal sealed record MapLayerPixels(int Width, int Height, byte[] Rgba);

internal static class MapLayerBlend {
    internal static bool Valid(MapLayerPixels layer) => layer.Width > 0 && layer.Height > 0
        && (long)layer.Width * layer.Height * 4 == layer.Rgba.LongLength;

    // Multiplies the background's RGB by the foreground's, keeping the background's alpha. Writes into the
    // background's own array (the decoded background is not needed afterwards), so no third full-size array is made.
    // Falls back to the foreground when the background is unusable or a different size, as before.
    public static MapLayerPixels? ComposeInto(MapLayerPixels? background, MapLayerPixels foreground) {
        if (!Valid(foreground))
            return null;
        if (background is null || !Valid(background) || background.Width != foreground.Width
            || background.Height != foreground.Height)
            return foreground;
        var pixels = background.Rgba;
        var fg = foreground.Rgba;
        for (var i = 0; i < pixels.Length; i += 4) {
            pixels[i] = (byte)(pixels[i] * fg[i] / 255);
            pixels[i + 1] = (byte)(pixels[i + 1] * fg[i + 1] / 255);
            pixels[i + 2] = (byte)(pixels[i + 2] * fg[i + 2] / 255);
        }
        return background;
    }
}
