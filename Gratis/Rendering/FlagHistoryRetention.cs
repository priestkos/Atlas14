using System;

namespace Gratis.Rendering;

internal static class FlagHistoryRetention {
    internal static void TrackPlacement(bool gratis, bool restoring, Action place, Func<bool> readback,
        Action flagSet, Action remember) {
        if (!gratis)
            remember();
        place();
        if (gratis && (restoring || !readback()))
            return;
        flagSet();
        if (gratis)
            remember();
    }

    public static void Trim<T>(global::System.Collections.Generic.LinkedList<T> history, int limit) {
        limit = global::System.Math.Max(0, limit);
        while (history.Count > limit)
            history.RemoveLast();
    }
}
