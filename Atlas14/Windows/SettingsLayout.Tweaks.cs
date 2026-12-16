using System;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    public bool ModifiedTweaksOnly;
    private (int Shown, int Modified) tweakSummaryKey = (-1, -1);
    private string tweakSummary = "";
#if ATLAS14_PREVIEW
    public readonly global::System.Collections.Generic.Dictionary<string, Vector2> TestTweakActions = [];
    private void RecordTweakAction(string id) =>
        TestTweakActions[id] = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax())
        / 2;
#endif

    private bool DrawTweaks(SystemConfig config) {
        var changed = false;
        var s = SettingsTheme.Scale;
#if ATLAS14_PREVIEW
        TestTweakActions.Clear();
#endif
        var modified = ModifiedTweaksOnly;
        if (SettingsTheme.Toggle("##modified-tweaks", ref modified, "Modified only"))
            ModifiedTweaksOnly = modified;
#if ATLAS14_PREVIEW
        RecordTweakAction("modified");
#endif
        ImGui.Spacing();
        var results = TweakCatalog.Find(config, Search, ModifiedTweaksOnly);
        var modifiedCount = 0;
        for (var i = 0; i < TweakCatalog.All.Count; i++)
            if (TweakCatalog.All[i].IsModified(config))
                modifiedCount++;
        if (tweakSummaryKey != (results.Length, modifiedCount)) {
            tweakSummaryKey = (results.Length, modifiedCount);
            tweakSummary = $"{results.Length} tweaks, {modifiedCount} modified";
        }
        ImGui.TextDisabled(tweakSummary);
        if (results.Length == 0)
            SettingsTheme.Helper("No tweaks match. Try another name or turn off Modified only.");
        foreach (var group in results.GroupBy(t => t.Group)) {
            ImGui.Spacing();
            ImGui.TextColored(AtlasTheme.WarmAccent, group.Key);
            ImGui.Separator();
            foreach (var tweak in group) {
                ImGui.PushID(tweak.Id);
                if (ImGui.BeginTable("tweak", 3, ImGuiTableFlags.SizingStretchProp)) {
                    ImGui.TableSetupColumn("Tweak", ImGuiTableColumnFlags.WidthStretch);
                    ImGui.TableSetupColumn("Enabled", ImGuiTableColumnFlags.WidthFixed, 36 * s);
                    ImGui.TableSetupColumn("Reset", ImGuiTableColumnFlags.WidthFixed, 36 * s);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    var pos = ImGui.GetCursorScreenPos();
                    var width = MathF.Max(1, ImGui.GetContentRegionAvail().X);
                    var list = ImGui.GetWindowDrawList();
                    AtlasIcons.Draw(list, pos + new Vector2(8, 10) * s, tweak.Icon, AtlasTheme.Secondary, 14 * s);
                    ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 24 * s);
                    var shownName = TweakEllipsis(tweak.Name, width - 24 * s);
                    ImGui.TextUnformatted(shownName);
                    if (shownName != tweak.Name && ImGui.IsItemHovered())
                        UiMotion.TooltipText(tweak.Name, scale: SettingsTheme.Scale);
                    using (SettingsTheme.Font(12)) {
                        var shownDescription = TweakEllipsis(tweak.Description, width);
                        ImGui.TextColored(AtlasTheme.Secondary, shownDescription);
                        if (shownDescription != tweak.Description && ImGui.IsItemHovered())
                            UiMotion.TooltipText(tweak.Description, scale: SettingsTheme.Scale);
                        if (tweak.IntegrationNote is { } note) {
                            var shownNote = TweakEllipsis(note, width);
                            ImGui.TextColored(AtlasTheme.Secondary, shownNote);
                            if (shownNote != note && ImGui.IsItemHovered())
                                UiMotion.TooltipText(note, scale: SettingsTheme.Scale);
                        }
                    }
                    if (tweak.ConfigureSection is not null) {
                        if (ChromeControls.TextButton("Configure  >", scale: config.IsAtlas ? s : null))
                            ConfigureTweak(tweak, config);
#if ATLAS14_PREVIEW
                        RecordTweakAction(tweak.Id + "/configure");
#endif
                    }
                    if (Array.Exists(Entries, entry => entry.Path == tweak.ConfigPath)) {
                        ImGui.EndTable();
                        ImGui.PopID();
                        continue;
                    }
                    ImGui.TableNextColumn();
                    var value = tweak.Get(config);
#if ATLAS14_PREVIEW
                    var control = ImGui.GetCursorScreenPos();
                    TestRows.Add((tweak.ConfigPath, new(pos.X, pos.Y, pos.X + width, pos.Y + 36 * s),
                        new(control.X, control.Y, control.X + 36 * s, control.Y + 36 * s)));
#endif
                    ImGui.BeginDisabled(tweak.Locked);
                    if (SettingsTheme.Toggle("##toggle", ref value)) {
                        tweak.Set(config, value);
                        changed = true;
                    }
                    ImGui.EndDisabled();
#if ATLAS14_PREVIEW
                    RecordTweakAction(tweak.Id + "/toggle");
#endif
                    ImGui.TableNextColumn();
                    if (tweak.IsModified(config)) {
                        if (ChromeControls.IconButton("##reset", AtlasIcons.Repeat, "Reset " + tweak.Name,
                            new Vector2(36) * s, s)) {
                            tweak.Reset(config);
                            changed = true;
                        }
                    }
                    else
                        ImGui.Dummy(new Vector2(36) * s);
#if ATLAS14_PREVIEW
                    RecordTweakAction(tweak.Id + "/reset");
#endif
                    ImGui.EndTable();
                }
                ImGui.PopID();
            }
        }
        return changed;
    }

    public void ConfigureTweak(TweakDefinition tweak, SystemConfig? config = null) {
        if (tweak.ConfigureSection is null)
            return;
        SelectedSection = Array.IndexOf(Sections, tweak.ConfigureSection);
        var group = tweak.ConfigureGroup ?? "";
        if (config is { IsAtlas: false }) {
            Search = group;
            return;
        }
        var entry = Array.Find(Entries, e => e.Path == tweak.ConfigPath);
        var home = entry is null ? Home(tweak.ConfigureSection, group) : Home(entry.Section, entry.Group);
        SelectTab(home.Tab, home.Sub);
        Search = tweak.Locked ? group : "";
        if (entry is { Advanced: true } && config is not null)
            config.ShowAdvancedSettings = true;
    }

    private static string TweakEllipsis(string text, float width) {
        if (ImGui.CalcTextSize(text).X <= width)
            return text;
        const string ellipsis = "...";
        var boundaries = StringInfo.ParseCombiningCharacters(text);
        var length = boundaries.Length;
        while (length > 0) {
            var candidate = text[..boundaries[--length]] + ellipsis;
            if (ImGui.CalcTextSize(candidate).X <= width)
                return candidate;
        }
        return ImGui.CalcTextSize(ellipsis).X <= width ? ellipsis : "";
    }
}