using System.Collections.Generic;
using Atlas14.Data;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public static class SettingsPresets {
    private static Dictionary<string, object> With(Dictionary<string, object> basis, params (string, object)[] changes) {
        var result = new Dictionary<string, object>(basis);
        foreach (var (path, value) in changes)
            result[path] = value;
        return result;
    }

    private static readonly Dictionary<string, object> MotionFull = new() {
        ["InterfaceAnimations"] = InterfaceAnimationMode.Full, ["AnimationSpeed"] = 1f,
        ["Motion.Pings"] = true, ["Motion.PingSeconds"] = .9f, ["Motion.PlayerTrail"] = true,
        ["Motion.TrailSeconds"] = 8.3f, ["Motion.TrailOpacity"] = .33f, ["Motion.EaseFollow"] = true,
        ["Motion.EaseZoom"] = true, ["Motion.PanInertia"] = true, ["Motion.PanInertiaStrength"] = .35f,
        ["Motion.SettleSeconds"] = .12f, ["Motion.ZoneTransition"] = true, ["Motion.ZoneSeconds"] = .18f,
        ["Motion.ZoneSlidePixels"] = 8f, ["PlayerArrowSmoothing"] = PlayerArrowSmoothing.Low,
    };

    private static readonly Dictionary<string, object> LabelsNormal = new() {
        ["ShowTextLabels"] = true, ["LargeAreaTextScale"] = 1f, ["SmallAreaTextScale"] = .5f,
        ["LargeAreaTextOpacity"] = .3f, ["SmallAreaTextOpacity"] = 1f,
    };

    private static SettingsPresetDefinition MarkerColour(string picker, string label) {
        var mode = MarkerColors.ModePath(picker)!;
        return new(mode, "Markers", "Marker colours and size", label,
            (mode == nameof(SystemConfig.PartyColourMode) ? "Default follows the map accent. " : "Special colours win. ")
            + "Custom uses the shade saved in the colour picker.", [
                new("Default", new() { [mode] = 0 }),
                new("Sky", new() { [mode] = 1 }),
                new("Lilac", new() { [mode] = 2 }),
                new("Mint", new() { [mode] = 3 }),
                new("Custom", new() { [mode] = MarkerColors.Custom }),
            ]);
    }

    public static readonly SettingsPresetDefinition[] Definitions = [
        MarkerColour("CustomPartyMarkerColor", "Party"),
        MarkerColour("PartyMarkerColor", "Alliance"),
        MarkerColour("OtherPlayerMarkerColor", "Other players"),
        MarkerColour("EnemyEngagedMarkerColor", "Engaged enemies"),
        MarkerColour("EnemyIdleMarkerColor", "Idle enemies"),
        new("motion", "Chrome & motion", "Motion", "Motion",
            "Calm slows controls and shortens pings. Full adds a player trail, glide after dragging and a slide on zone changes.", [
            new("Off", new() {
                ["InterfaceAnimations"] = InterfaceAnimationMode.Off,
                ["PlayerArrowSmoothing"] = PlayerArrowSmoothing.Off }),
            new("Calm", With(MotionFull, ("AnimationSpeed", .75f), ("Motion.PlayerTrail", false),
                ("Motion.PanInertia", false), ("Motion.ZoneSlidePixels", 0f), ("Motion.PingSeconds", .6f))),
            new("Full", MotionFull),
        ], Keep: ["PlayerArrowSmoothing"]),

        new("map-fade", "Chrome & motion", "Map opacity", "Map fade",
            "Dim fades the unfocused map. Click-through passes clicks to the game while you move. Point at the map to interact.", [
            new("Solid", new() { ["FadeMode"] = (FadeMode)0, ["GhostMode"] = false }),
            new("Dim", new() {
                ["FadeMode"] = FadeMode.WhenUnFocused, ["GhostMode"] = false },
                "Dim when unfocused"),
            new("Click-through", new() {
                ["FadeMode"] = (FadeMode)0, ["GhostMode"] = true }, "Click-through while moving"),
        ], Keep: ["FadeMode"]),

        new("map-labels", "Map", "Map labels", "Map labels", "Hide place names or choose their size.", [
            new("Off", new() { ["ShowTextLabels"] = false }),
            new("Normal", LabelsNormal),
            new("Large", With(LabelsNormal, ("LargeAreaTextScale", 1.5f), ("SmallAreaTextScale", .75f))),
        ]),

    ];
}
