using System;

namespace Atlas14.Classes;

/// <summary>
/// When to try a failed job again: after <paramref name="firstMs"/>, then twice as long after each further failure, up
/// to <paramref name="maxMs"/>. Times are milliseconds on any steady clock. Pure, so Atlas14.Tests runs it.
/// </summary>
internal sealed class RetryBackoff(long firstMs, long maxMs) {
    private long delay, dueAt;

    /// <summary>The last attempt failed and none has succeeded since.</summary>
    public bool Failing => delay != 0;
    public bool Due(long now) => !Failing || now >= dueAt;

    public void Fail(long now) {
        delay = delay == 0 ? firstMs : Math.Min(delay * 2, maxMs);
        dueAt = now + delay;
    }

    public void Succeed() => delay = dueAt = 0;
}
