using System;
using Atlas14.Data;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    public static string? Breadcrumb(string path, bool atlas) {
        var entry = Array.Find(Entries, e => e.Path == path);
        if (entry is null)
            return null;
        if (!atlas)
            return $"{entry.Section} > {entry.Label}";
        var home = Home(entry.Section, entry.Group);
        var sub = SubTabs[home.Tab];
        return sub.Length > home.Sub ? $"{Tabs[home.Tab]} > {sub[home.Sub]} > {entry.Label}"
            : $"{Tabs[home.Tab]} > {entry.Label}";
    }

    public bool OpenSetting(string path, SystemConfig config) {
        var entry = Array.Find(Entries, e => e.Path == path);
        if (entry is null)
            return false;
        SelectedSection = Array.IndexOf(Sections, entry.Section);
        if (!config.IsAtlas) {
            Search = entry.Label;
            return true;
        }
        var home = Home(entry.Section, entry.Group);
        SelectTab(home.Tab, home.Sub);
        Search = "";
        if (entry.Advanced)
            config.ShowAdvancedSettings = true;
        return true;
    }
}
