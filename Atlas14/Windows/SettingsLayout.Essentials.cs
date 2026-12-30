using System;
using System.Collections.Generic;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private sealed record EssentialCard(string Id, string Title, char Icon, string[] Paths, string[]? PresetIds = null,
        string[]? MultiIds = null) {
        public string HeaderId { get; } = "##essentials-" + Id;
        public string RowsId { get; } = "essentials-rows-" + Id;
    }

    private static readonly EssentialCard[] EssentialDefinitions = [
        new("look", "Map appearance", AtlasIcons.Eye, ["AccentColor", "FlatCornerRadius"]),
        new("controls", "Controls and motion", AtlasIcons.Layers, ["FollowPlayer"],
            ["controls-visibility", "map-fade", "motion"], ["hide-map"]),
    ];
    private static (EssentialCard Card, SettingsEntry[] Entries, SettingsPreset[] Presets,
        SettingsMultiSelect[] MultiSelects)[]? essentialCards;
    private readonly List<SettingsEntry> essentialRows = [];
    private readonly List<SettingsPreset> essentialPresets = [];
    private readonly List<SettingsMultiSelect> essentialMultis = [];

    private static (EssentialCard Card, SettingsEntry[] Entries, SettingsPreset[] Presets,
        SettingsMultiSelect[] MultiSelects)[] ResolveEssentials() =>
        essentialCards ??= Array.ConvertAll(EssentialDefinitions, card => (card, Array.ConvertAll(card.Paths,
            path => Array.Find(Entries, entry => entry.Path == path)
                ?? throw new InvalidOperationException("Essentials setting not in the catalog: " + path)),
            Array.ConvertAll(card.PresetIds ?? [], id => Array.Find(Presets, preset => preset.Id == id)
                ?? throw new InvalidOperationException("Essentials preset not in the catalog: " + id)),
            Array.ConvertAll(card.MultiIds ?? [], id => Array.Find(MultiSelects, multi => multi.Id == id)
                ?? throw new InvalidOperationException("Essentials multi-select not in the catalog: " + id))));

    private bool DrawEssentials(SystemConfig config, float scale) {
        var cards = ResolveEssentials();
        var changed = false;
        ImGui.PushID("essentials");

        foreach (var (card, entries, presets, multiSelects) in cards) {
            essentialRows.Clear();
            essentialPresets.Clear();
            essentialMultis.Clear();
            foreach (var entry in entries)
                if (entry.Visible(config) && entry.Enabled(config))
                    essentialRows.Add(entry);
            essentialPresets.AddRange(presets);
            essentialMultis.AddRange(multiSelects);
            if (essentialRows.Count == 0 && essentialPresets.Count == 0 && essentialMultis.Count == 0)
                continue;
            if (!SectionHeader.Settings(card.HeaderId, card.Title, card.Icon, true, scale))
                continue;

            changed |= DrawEntryRows(config, essentialRows, card.RowsId, essentials: true, presets: essentialPresets,
                multiSelects: essentialMultis);

            ImGui.Spacing();
        }
        ImGui.PopID();
        return changed;
    }

    private static SettingsEntry? FadeEditor(SystemConfig config) => config.GhostMode
        ? Array.Find(Entries, entry => entry.Path == nameof(SystemConfig.GhostOpacity))
        : config.FadeMode != 0 ? Array.Find(Entries, entry => entry.Path == nameof(SystemConfig.FadePercent)) : null;

    private static void DrawHelperLine(string text) {
        using var font = SettingsTheme.Font(12);
        ImGui.PushTextWrapPos();
        ImGui.TextColored(AtlasTheme.Secondary, text);
        ImGui.PopTextWrapPos();
    }
}