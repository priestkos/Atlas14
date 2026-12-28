using System;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    private static void DrawMasthead(SettingsIndex rail, float s) {
        var pos = ImGui.GetCursorScreenPos();
        var list = ImGui.GetWindowDrawList();
        var centre = pos + new Vector2(rail.Compact ? 28 : 20, 18) * s;
        var gold = ImGui.GetColorU32(AtlasTheme.WarmAccent);
        var ink = ImGui.GetColorU32(AtlasTheme.Primary);
        list.AddCircle(centre, 13 * s, gold, 32, s);
        for (var i = 0; i < 4; i++) {
            var axis = i switch { 0 => Vector2.UnitX, 1 => Vector2.UnitY, 2 => -Vector2.UnitX, _ => -Vector2.UnitY };
            list.AddLine(centre + axis * 11 * s, centre + axis * 16 * s, gold, s);
        }
        var tip = new Vector2(5, -10) * s;
        var wing = new Vector2(4, 2) * s;
        list.AddTriangleFilled(centre + tip, centre + wing, centre - wing, gold);
        list.AddTriangleFilled(centre - tip, centre + wing, centre - wing, ink);
        if (!rail.Compact) {
            using var title = SettingsTheme.Font(18, ChromeFontRole.Title);
            list.AddText(pos + new Vector2(46 * s, (36 * s - ImGui.GetFontSize()) / 2), ink, "Atlas14");
        }
        ImGui.Dummy(new Vector2(rail.Width, 36 * s));
        ImGui.SameLine(0, 12 * s);
    }

    private void DrawIndex(SettingsIndex rail, float s, bool searching) {
        UiMotion.Scroll();
        var inset = rail.Compact ? 2 * s : 6 * s;
        var start = ImGui.GetCursorPosX();
        var width = MathF.Max(1, ImGui.GetContentRegionAvail().X - 2 * inset);
        ImGui.Spacing();
        for (var i = 0; i < Tabs.Length; i++) {
            var group = i switch {
                EssentialsTab => "Overview", AppearanceTab => "Map setup", TweaksTab => "Utilities", _ => null,
            };
            if (group != null && !rail.Compact) {
                if (i != EssentialsTab) ImGui.Spacing();
                using var font = SettingsTheme.Font(12, ChromeFontRole.Title);
                ImGui.SetCursorPosX(start + 14 * s);
                ImGui.TextColored(AtlasTheme.Secondary, group);
            }
            else if (group != null && i != EssentialsTab) ImGui.Separator();
            ImGui.SetCursorPosX(start + inset);
            var current = !searching && SelectedTab == i;
            var face = rail.Compact ? TabFaces.SettingsCompact with { IconCenter = new(width / (2 * s), 20) }
                : TabFaces.Settings;
            var tab = new TabStrip(NavigationIds[i], face, width, s, current);
            if (tab.Clicked) {
                SelectedTab = i;
                Search = "";
            }
            tab.Draw(Tabs[i], current, TabIcons[i]);
            if (current && !rail.Compact) {
                var p = tab.Min + new Vector2(width - 14 * s, 20 * s);
                ImGui.GetWindowDrawList().AddCircle(p, 4 * s, ImGui.GetColorU32(AtlasTheme.WarmAccent), 12, 2 * s);
            }
        }
    }

    private static readonly Vector2[] Contour = BuildContour();

    private static Vector2[] BuildContour() {
        var points = new Vector2[49];
        for (var i = 0; i < points.Length; i++) {
            var angle = i * MathF.Tau / (points.Length - 1);
            var r = 1 + .15f * MathF.Sin(3 * angle) + .09f * MathF.Cos(5 * angle);
            points[i] = new Vector2(1.65f * MathF.Cos(angle), MathF.Sin(angle)) * r;
        }
        return points;
    }

    private static void DrawLookHeading(SystemConfig config, float s) {
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var list = ImGui.GetWindowDrawList();
        var look = LookPresets.All[LookPresets.Current(config)].Name;
        float taken;
        using (SettingsTheme.Font(20, ChromeFontRole.Title)) {
            taken = ImGui.CalcTextSize(Tabs[EssentialsTab]).X;
            list.AddText(start, ImGui.GetColorU32(AtlasTheme.Primary), Tabs[EssentialsTab]);
        }
        var shape = config.MapCircle ? "Circular map" : "Rectangular map";
        var label = look + "  /  " + shape;
        if (ImGui.CalcTextSize(label).X > width) label = look;
        taken = MathF.Max(taken, ImGui.CalcTextSize(label).X);
        list.AddText(start + new Vector2(0, 28 * s), ImGui.GetColorU32(AtlasTheme.Secondary), label);
        if (width >= taken + 146 * s) {
            var centre = start + new Vector2(width - 67 * s, 25 * s);
            var contour = ImGui.GetColorU32(AtlasTheme.WarmAccent with { W = .28f });
            for (var j = 0; j < 5; j++) {
                var origin = centre + new Vector2(-9 + 3 * j, 2 - j) * s;
                var radius = (7 + 3 * j) * s;
                for (var i = 0; i < Contour.Length - 1; i++)
                    list.PathLineTo(origin + Contour[i] * radius);
                list.PathStroke(contour, ImDrawFlags.Closed, s);
            }
            var gold = ImGui.GetColorU32(AtlasTheme.WarmAccent);
            var from = centre + new Vector2(-57, 10) * s;
            var bend = centre + new Vector2(-25, 10) * s;
            var to = centre + new Vector2(46, -6) * s;
            list.AddLine(from, bend, gold, 1.5f * s);
            list.AddLine(bend, to, gold, 1.5f * s);
            list.AddCircleFilled(from, 3 * s, gold);
            list.AddCircleFilled(to, 10 * s, ImGui.GetColorU32(SettingsIndex.Paper));
            if (config.MapCircle) list.AddCircle(to, 8 * s, gold, 24, 2 * s);
            else list.AddRect(to - new Vector2(9, 7) * s, to + new Vector2(9, 7) * s, gold, 2 * s);
            list.AddCircleFilled(to, 3 * s, gold);
        }
        ImGui.Dummy(new Vector2(width, 50 * s));
    }
}
