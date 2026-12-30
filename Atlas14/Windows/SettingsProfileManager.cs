using Atlas14.Data;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public static class ProfileManager {
    public static int Save(SystemConfig config, string? name) {
        var set = config.ProfileOptions;
        var slot = set.FreeSlot();
        if (slot == 0)
            return 0;
        var clean = SettingsProfileSet.CleanName(name, $"Profile {slot}");
        set.Profiles.Add(new() { Slot = slot, Name = clean,
            Data = ProfileCodec.Encode(clean, ProfileCodec.Capture(config)) });
        set.Profiles.Sort((a, b) => a.Slot.CompareTo(b.Slot));
        return slot;
    }

    public static int Import(SystemConfig config, ProfileData data, string? name = null) {
        var set = config.ProfileOptions;
        var slot = set.FreeSlot();
        if (slot == 0)
            return 0;
        var clean = SettingsProfileSet.CleanName(name ?? data.Name, $"Profile {slot}");
        if (!TryRewrite(clean, data, out var encoded))
            return 0;
        set.Profiles.Add(new() { Slot = slot, Name = clean, Data = encoded });
        set.Profiles.Sort((a, b) => a.Slot.CompareTo(b.Slot));
        return slot;
    }

    public static int Apply(SystemConfig config, int slot) {
        var set = config.ProfileOptions;
        if (set.Find(slot) is not { } profile || !ProfileCodec.TryDecode(profile.Data, out var data, out _))
            return -1;
        var before = ProfileCodec.Encode("Before profile", ProfileCodec.Capture(config));
        var changed = ProfileCodec.Apply(config, data!);
        if (changed > 0)
            set.Undo = before;
        return changed;
    }

    public static bool Undo(SystemConfig config) {
        var set = config.ProfileOptions;
        if (set.Undo.Length == 0 || !ProfileCodec.TryDecode(set.Undo, out var data, out _))
            return false;
        ProfileCodec.Apply(config, data!);
        set.Undo = "";
        return true;
    }

    public static bool HasUnsavedChanges(SystemConfig config) {
        var defaults = new SystemConfig();
        if (ProfileCodec.Matches(config, defaults))
            return false;
        foreach (var profile in config.ProfileOptions.Profiles)
            if (ProfileCodec.TryDecode(profile.Data, out var data, out _) && ProfileCodec.Matches(config, defaults, data))
                return false;
        return true;
    }

    public static int RevertToDefaults(SystemConfig config) {
        var before = ProfileCodec.Encode("Before revert", ProfileCodec.Capture(config));
        var defaults = new SystemConfig();
        var changed = 0;
        foreach (var entry in ProfileCodec.Portable) {
            if (!SettingsLayout.MayReset(config, entry.Path) || entry.Equivalent(config, entry.Value(config), entry.Value(defaults)))
                continue;
            entry.Reset(config, defaults);
            changed++;
        }
        if (changed > 0)
            config.ProfileOptions.Undo = before;
        return changed;
    }

    public static bool Rename(SystemConfig config, int slot, string? name) {
        if (config.ProfileOptions.Find(slot) is not { } profile
            || !ProfileCodec.TryDecode(profile.Data, out var data, out _))
            return false;
        var clean = SettingsProfileSet.CleanName(name, $"Profile {slot}");
        if (!TryRewrite(clean, data!, out var encoded))
            return false;
        profile.Name = clean;
        profile.Data = encoded;
        return true;
    }

    private static bool TryRewrite(string name, ProfileData data, out string encoded) {
        // Migration can add opt-outs, and a longer name can exceed either byte limit.
        encoded = ProfileCodec.Encode(name, data.Values);
        return ProfileCodec.TryDecode(encoded, out _, out _);
    }

    public static string Export(SystemConfig config, int slot) => config.ProfileOptions.Find(slot)?.Data ?? "";

    public static bool Delete(SystemConfig config, int slot) => config.ProfileOptions.Delete(slot);
}
