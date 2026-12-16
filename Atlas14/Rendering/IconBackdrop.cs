using System;

namespace Atlas14.Rendering;

public static class IconBackdrop {
    public const float PlatedShare = .20f;

    public const byte SoftMin = 21, SoftMax = 199;

    public static bool Plated(ReadOnlySpan<byte> bgra) {
        var pixels = bgra.Length / 4;
        if (pixels == 0)
            return false;
        var soft = 0;
        for (var i = 3; i < pixels * 4; i += 4)
            if (bgra[i] is >= SoftMin and <= SoftMax)
                soft++;
        return soft >= pixels * PlatedShare;
    }
}
