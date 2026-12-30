using System.Collections.Generic;
using System.Linq;

namespace Atlas14.Windows;

public static class SettingsMultiSelects {
    public static readonly SettingsMultiSelectDefinition[] Definitions = [
        new("centre-on", "Map", "Map links", "Centre on",
            "What moves the map when a link or target is set.", [
            new("CenterOnFlag", "Flags"),
            new("CenterOnGathering", "Gathering areas"),
            new("CenterOnQuest", "Quests"),
        ], NoneLabel: "Nothing"),
    ];

    internal static HashSet<string> CoveredPaths() => [.. Definitions.SelectMany(d => d.Items.Select(i => i.Path))];
}
