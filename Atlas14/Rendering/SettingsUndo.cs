using Atlas14.Data;
using System;
using System.Linq;
using global::System.Text.Json;

namespace Atlas14.Rendering;

public static class SettingsUndo {
    private static readonly JsonSerializerOptions Json = new() { IncludeFields = true };

    private static bool Change<T>(SystemConfig config, string message, double now,
        global::System.Func<T> read, global::System.Action<T> write, global::System.Action change,
        global::System.Action? restored = null) {
        var before = JsonSerializer.Serialize(read(), Json);
        change();
        var after = JsonSerializer.Serialize(read(), Json);
        if (before == after) return false;
        UndoToast.Offer(config, message, now, () => JsonSerializer.Serialize(read(), Json) == after, () => {
            write(JsonSerializer.Deserialize<T>(before, Json)!);
            restored?.Invoke();
        });
        return true;
    }

    public static bool DeletePreset(SystemConfig config, int slot, double now, WindowPresetController controller) =>
        Change(config, "Window preset deleted", now, () => config.WindowPresetOptions,
            value => config.WindowPresets = value, () => { config.WindowPresetOptions.Delete(slot); }, controller.Changed);

    public static bool ResetPresets(SystemConfig config, double now, WindowPresetController controller) {
        if (!Change(config, "Window presets reset", now, () => config.WindowPresetOptions,
            value => config.WindowPresets = value, () => config.WindowPresets = new(), controller.Changed))
            return false;
        controller.Cancel();
        controller.Changed();
        return true;
    }

    internal static bool ResetGeometry(SystemConfig config, WindowPresetController controller, Action reset, double now) {
        WindowGeometry Read() => new(config.WindowPosition, config.WindowSize);
        var before = Read();
        reset();
        var after = Read();
        if (before == after)
            return false;
        UndoToast.Offer(config, "Map window reset", now, () => Read() == after && controller.Pending == 0,
            () => controller.RestoreGeometry(config, before));
        return true;
    }

    internal static bool ResetFilters(SystemConfig config, MarkerVisibility visibility, double now) {
        var manual = visibility.Overrides.ToArray();
        if (manual.All(state => state == null))
            return false;
        var lens = visibility.EffectiveLens;
        visibility.ResetFilters();
        UndoToast.Offer(config, "Filters reset", now,
            () => visibility.EffectiveLens == lens && visibility.Overrides.All(state => state == null),
            () => visibility.RestoreFilters(lens, manual));
        return true;
    }

    internal static bool ResetTint(SystemConfig config, uint id, double now) {
        if (id == 0 || IconOverrides.Find(config.IconOverrides, id) is not { Tint: not 0 } icon)
            return false;
        var edit = icon.Copy();
        edit.Tint = 0;
        if (edit.IsDefault)
            return ResetIcon(config, id, now);
        config.IconOverrides[id] = edit;
        UndoToast.Offer(config, $"Icon {id} tint reset", now,
            () => ReferenceEquals(IconOverrides.Find(config.IconOverrides, id), edit) && edit.Tint == 0,
            () => edit.Tint = icon.Tint);
        return true;
    }

    internal static bool ResetIcon(SystemConfig config, uint id, double now) {
        if (id == 0 || config.IconOverrides == null || !config.IconOverrides.Remove(id, out var icon))
            return false;
        UndoToast.Offer(config, $"Icon {id} reset", now,
            () => config.IconOverrides is { Count: < IconOverrides.MaxEntries } && !config.IconOverrides.ContainsKey(id),
            () => config.IconOverrides.Add(id, icon));
        return true;
    }

    internal static bool ResetHistory(SystemConfig config, FlagConfig flags, Action save, double now) {
        var limit = new FlagConfig().HistoryLimit;
        var before = flags.HistoryLimit;
        if (before == limit)
            return false;
        var history = flags.FlagHistory.ToArray();
        flags.HistoryLimit = limit;
        var retained = flags.FlagHistory.ToArray();
        UndoToast.Offer(config, "Flag history limit reset", now,
            () => flags.HistoryLimit == limit && flags.FlagHistory.SequenceEqual(retained), () => {
                flags.HistoryLimit = before;
                foreach (var flag in history.Skip(retained.Length))
                    flags.FlagHistory.AddLast(flag);
                save();
            });
        save();
        return true;
    }

    public sealed class MarkerSnapshot {
        public MarkerSettings Markers = new();
        public int Style;
    }

    public static bool ResetMarkers(SystemConfig config, double now) =>
        Change(config, "Markers reset", now, () => new MarkerSnapshot { Markers = config.Markers, Style = config.MarkerStyle },
            value => { config.Markers = value.Markers; config.MarkerStyle = value.Style; },
            () => { config.ResetMarkers(); config.MarkerStyle = 1; });
}
