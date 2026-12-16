using System;
using System.Collections.Generic;

namespace Atlas14.Rendering;

public readonly record struct GatherSlot(int StartHhmm, int DurationEtMinutes);

public static class GatherWindow {
    public const int NoWindow = 65535;

    public const int RarePopDurationEtMinutesPerUnit = 1;

    private const int EtDayMinutes = 1440;
    private const int UnitsPerEtMinute = 35;
    private const int UnitsPerRealSecond = 12;
    private const int DayUnits = EtDayMinutes * UnitsPerEtMinute;
    private const int RealDaySeconds = 4200;

    public static bool IsValidHhmm(int hhmm) => hhmm is >= 0 and < 2400 && hhmm % 100 < 60;

    private static int ToEtMinutes(int hhmm) => hhmm / 100 * 60 + hhmm % 100;

    public static GatherSlot? Ephemeral(int startHhmm, int endHhmm) {
        if (!IsValidHhmm(startHhmm) || !IsValidHhmm(endHhmm))
            return null;
        var length = (ToEtMinutes(endHhmm) - ToEtMinutes(startHhmm) + EtDayMinutes) % EtDayMinutes;
        return length == 0 ? null : new GatherSlot(startHhmm, length);
    }

    public static GatherSlot? RarePop(int startHhmm, int duration) {
        if (!IsValidHhmm(startHhmm) || duration <= 0)
            return null;
        return new GatherSlot(startHhmm, duration * RarePopDurationEtMinutesPerUnit);
    }

    public static GatherSlot[]? FromRow(int ephemeralStart, int ephemeralEnd, int[] rareStarts, int[] rareDurations) {
        var slots = new List<GatherSlot>(4);
        if (Ephemeral(ephemeralStart, ephemeralEnd) is { } ephemeral)
            slots.Add(ephemeral);
        for (var i = 0; i < rareStarts.Length && i < rareDurations.Length; i++) {
            if (RarePop(rareStarts[i], rareDurations[i]) is { } rare)
                slots.Add(rare);
        }
        return slots.Count == 0 ? null : slots.ToArray();
    }

    public static (bool Up, long Seconds)? Evaluate(long unixSeconds, ReadOnlySpan<GatherSlot> slots) {
        if (slots.IsEmpty)
            return null;
        var now = (int)(((unixSeconds % RealDaySeconds) + RealDaySeconds) % RealDaySeconds) * UnitsPerRealSecond;
        var up = false;
        long best = long.MaxValue;
        var bestUp = long.MinValue;
        foreach (var slot in slots) {
            if (!IsValidHhmm(slot.StartHhmm) || slot.DurationEtMinutes <= 0)
                continue;
            var start = ToEtMinutes(slot.StartHhmm) * UnitsPerEtMinute;
            var length = (long)slot.DurationEtMinutes * UnitsPerEtMinute;
            var elapsed = ((now - start) % DayUnits + DayUnits) % DayUnits;
            if (elapsed < length) {
                up = true;
                bestUp = Math.Max(bestUp, length - elapsed);
            } else
                best = Math.Min(best, DayUnits - elapsed);
        }
        if (up)
            return (true, CeilSeconds(bestUp));
        return best == long.MaxValue ? null : (false, CeilSeconds(best));
    }

    private static long CeilSeconds(long units) => (units + UnitsPerRealSecond - 1) / UnitsPerRealSecond;

    public static string Format(bool up, long seconds) {
        if (seconds < 0)
            seconds = 0;
        var text = global::System.FormattableString.Invariant($"{seconds / 60:00}:{seconds % 60:00}");
        return up ? "Up now, ends in " + text : "Next up in " + text;
    }

    public static string? Describe(long unixSeconds, ReadOnlySpan<GatherSlot> slots) =>
        Evaluate(unixSeconds, slots) is { } r ? Format(r.Up, r.Seconds) : null;
}

public sealed class GatherWindowCache(Func<uint, GatherSlot[]?> loader, Func<uint, string?>? itemsLoader = null) {
    private sealed class Entry(GatherSlot[]? slots, string? items) {
        public readonly GatherSlot[]? Slots = slots;
        public readonly string? Items = items;
        public long Second = long.MinValue;
        public string? Text;
    }

    private readonly Dictionary<uint, Entry> entries = [];

    internal static bool ShowsHover(MapDrawingConfig config) => config.IsAtlas && config.Markers.ShowGatherWindows;

    public string? Text(uint nodeId, long unixSeconds) {
        if (!entries.TryGetValue(nodeId, out var entry)) {
            var slots = loader(nodeId);
            entries[nodeId] = entry = new Entry(slots, slots is { Length: > 0 } ? itemsLoader?.Invoke(nodeId) : null);
        }
        if (entry.Slots is not { Length: > 0 })
            return null;
        if (entry.Second != unixSeconds) {
            entry.Second = unixSeconds;
            var window = GatherWindow.Describe(unixSeconds, entry.Slots);
            entry.Text = window is null || entry.Items is null ? window : window + "\n" + entry.Items;
        }
        return entry.Text;
    }
}
