using System;

namespace Atlas14.Rendering;

internal static class FlagHistoryRetention {
    internal static void TrackPlacement(bool atlas, bool restoring, Action place, Func<bool> readback,
        Action flagSet, Action remember) {
        if (!atlas)
            remember();
        place();
        if (atlas && (restoring || !readback()))
            return;
        flagSet();
        if (atlas)
            remember();
    }

    public static void Trim<T>(global::System.Collections.Generic.LinkedList<T> history, int limit) {
        limit = global::System.Math.Max(0, limit);
        while (history.Count > limit)
            history.RemoveLast();
    }
}
