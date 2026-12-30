using System;
using System.Collections.Generic;

namespace Atlas14.Rendering;

public enum ChangeKind { New, Improved, Fixed }

public sealed record ChangelogGroup(ChangeKind Kind, IReadOnlyList<string> Items);

public sealed record ChangelogRelease(string Version, string Date, string Headline, IReadOnlyList<ChangelogGroup> Groups);

public static class Changelog {
    public static string Label(ChangeKind kind) => kind switch {
        ChangeKind.New => "New",
        ChangeKind.Improved => "Improved",
        _ => "Fixed",
    };

    public static (string Text, string? Setting) Split(string item) {
        if (Parsed.TryGetValue(item, out var cached))
            return cached;
        var at = item.LastIndexOf(" {setting:", StringComparison.Ordinal);
        return Parsed[item] = at < 0 || !item.EndsWith('}') ? (item, null)
            : (item[..at], item[(at + " {setting:".Length)..^1]);
    }

    private static readonly Dictionary<string, (string Text, string? Setting)> Parsed = new(StringComparer.Ordinal);

    public static IReadOnlyList<ChangelogRelease> Releases { get; } = Array.AsReadOnly(new[] {
        // Atlas14's own history starts here. Credits for the code it builds on are in README.md and NOTICE.md
        // (kept out of the in-app text by the user's decision, 2026-12-17).
        new ChangelogRelease("0.1.0.5", "30 Dec 2026", "Settings tabs, themes and fonts", [
            new(ChangeKind.New, [
                "Open Essentials and look under Settings window to choose a colour theme and font separately. The defaults are Dusk and Libron."]),
            new(ChangeKind.Improved, [
                "Settings now use horizontal tabs and unnumbered headings."]),
        ]),
        new ChangelogRelease("0.1.0.3", "26 Dec 2026", "Gathering and walking routes", [
            new(ChangeKind.New, [
                "With MappingTheRealm 2.0, use /atlas mtr preview to see a walking route to your flag for up to 30 seconds. It won't move you. Clear it with /atlas mtr off."]),
            new(ChangeKind.Fixed, [
                "You can open the map at a gathering node. Automatic presets no longer dim aetherytes or aethernet shards.",
                "Missing icons no longer interrupt map or settings drawing. The Triple Triad marker now uses an available icon.",
                "Fixed circular map input, settings presets, pin sharing and travel confirmation."]),
        ]),
        new ChangelogRelease("0.1.0.1", "22 Dec 2026", "A smoother first map open", [
            new(ChangeKind.Improved, [
                "The first map open after the game starts or Atlas14 reloads stalls the game far less: Atlas14 now prepares its code in the background right after it loads.",
                "Each map's artwork is decoded once and shared, so opening a map with a colour preset uses much less memory."]),
        ]),
        new ChangelogRelease("0.1.0.0", "17 Dec 2026", "Atlas14", [
            new(ChangeKind.New, [
                "A flat map in place of the game's: search, filters, travel cards, the Quest Log and FATEs.",
                "World pins: as many as you like, each for all worlds or one world, and for every character or one.",
                "Copy your WukLamark and Gratis pins in once (Markers > Your pins).",
                "Icon settings: hide, resize or tint one kind of map icon (Markers > Icon settings).",
                "Lifestream buttons for aethernet trips, pins on other worlds and instances. Nothing happens until you press one.",
                "Eight more filters: hunts, fishing, duty entrances, aether currents, landmarks, bells and market, Gold Saucer, leves.",
                "Shift-click a filter to show only it.",
                "Chrome colours from the KosLib family look.",
                "Text size setting (Appearance). Menus and settings now use larger text by default."]),
            new(ChangeKind.Improved, [
                "Plainer filter words: Hide, Focus, Highlight and Dim. Lenses are now called presets.",
                "Plainer text in settings and tweaks.",
                "No network use and no first-launch setup screen.",
                "Easier window resizing: the corner grab area is twice as large."]),
        ]),
    });

    public static string Latest => Releases[0].Version;
}
