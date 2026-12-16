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
        // Atlas14's own history starts here. Gratis's release notes up to 0.1.4.0 stay in the git history
        // (Rendering/Changelog.cs before the Atlas14 rename) and in its repository, github.com/t3sco/Gratis.
        new ChangelogRelease("0.1.0.0", "16 Dec 2026", "Hello, Atlas14", [
            new(ChangeKind.New, [
                "Atlas14 is a remake of Gratis 0.1.4.0 by t3sco (itself based on Mappy by MidoriKami and harbingerftw): every map, search, lens, travel and Quest Log feature it had is here.",
                "The KosLib family look: chrome colours come from MaterialKos in KosMos colours.",
                "/atlas probe prints what Atlas14 can see of Lifestream and what a WukLamark or Gratis pin import would find. It changes nothing."]),
            new(ChangeKind.Improved, [
                "No network use: the feedback button (which posted to the Gratis author's server) and the five-minute update check are gone. Dalamud's installer still shows updates.",
                "Settings profiles copied from Gratis (GRATIS1: codes) can be pasted in."]),
        ]),
    });

    public static string Latest => Releases[0].Version;
}
