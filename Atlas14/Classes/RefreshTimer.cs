namespace Atlas14.Classes;

/// <summary>
/// Says when a value checked now and then is due again: the first time, then once more than
/// <paramref name="intervalMs"/> has passed. Pure, so Atlas14.Tests runs it.
/// </summary>
internal sealed class RefreshTimer(long intervalMs) {
    private long? last; // null, not long.MinValue: now - long.MinValue overflows to a negative number

    public bool Due(long now) {
        if (last is { } at && now - at <= intervalMs)
            return false;
        last = now;
        return true;
    }
}
