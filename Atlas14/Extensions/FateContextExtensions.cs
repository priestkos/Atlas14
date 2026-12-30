using System;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;

namespace Atlas14.Extensions;

public static class FateContextExtensions {
    public static TimeSpan GetTimeRemaining(this DynamicEvent e) {
        if (e.Duration is 0)
            return TimeSpan.Zero;

        var unixNow = DateTimeOffset.Now.ToUnixTimeSeconds();
        if (e.DynamicEventType == 4) {
            return TimeSpan.FromSeconds(e.StartTimestamp - unixNow);
        }

        if (e.SecondsLeft != 0)
            return TimeSpan.FromSeconds(e.SecondsLeft);

        return TimeSpan.FromSeconds(e.StartTimestamp + e.Duration - unixNow);
    }
}