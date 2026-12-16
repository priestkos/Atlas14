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
        new ChangelogRelease("0.1.0.0", "17 Dec 2026", "Atlas14", [
            new(ChangeKind.New, [
                "A flat map in place of the game's: search, lenses, travel cards, the Quest Log and FATEs.",
                "Chrome colours from the KosLib family look.",
                "Text size setting (Appearance). Menus and settings now use larger text by default."]),
            new(ChangeKind.Improved, [
                "No network use and no first-launch setup screen.",
                "Easier window resizing: the corner grab area is twice as large."]),
        ]),
    });

    public static string Latest => Releases[0].Version;
}
