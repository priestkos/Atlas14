using System;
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
    private void DrawChangelog(SystemConfig config) {
        var s = SettingsTheme.Scale;
        using (SettingsTheme.Font(14, ChromeFontRole.Title)) {
            ImGui.AlignTextToFramePadding();
            ImGui.TextUnformatted("What's new in Atlas14");
        }
        SettingsTheme.Helper("The good stuff, newest first.");
        var first = true;
        foreach (var release in Changelog.Releases) {
            ImGui.Spacing();
            ImGui.PushID(release.Version);
            using (SettingsTheme.Font(14, ChromeFontRole.Title)) {
                ImGui.TextColored(AtlasTheme.WarmAccent, release.Headline);
            }
            using (SettingsTheme.Font(12)) {
                ImGui.TextColored(AtlasTheme.Secondary, first ? $"{release.Version}  /  {release.Date}  /  latest"
                    : $"{release.Version}  /  {release.Date}");
            }
            first = false;
            var indent = 16 * s;
            var list = ImGui.GetWindowDrawList();
            foreach (var group in release.Groups) {
                var tint = group.Kind switch {
                    ChangeKind.New => AtlasTheme.Crystal,
                    ChangeKind.Improved => AtlasTheme.WarmAccent,
                    _ => AtlasTheme.Secondary,
                };
                ImGui.Dummy(new(0, 2 * s));
                using (SettingsTheme.Font(12))
                    ImGui.TextColored(tint, Changelog.Label(group.Kind).ToUpperInvariant());
                foreach (var line in group.Items) {
                    var pos = ImGui.GetCursorScreenPos();
                    list.AddCircleFilled(pos + new Vector2(5 * s, ImGui.GetTextLineHeight() / 2), 2 * s,
                        ImGui.GetColorU32(tint));
                    ImGui.Indent(indent);
                    ImGui.PushTextWrapPos(0);
                    var (text, setting) = Changelog.Split(line);
                    ImGui.TextUnformatted(text);
                    ImGui.PopTextWrapPos();
                    if (setting is not null && WhatsNewPanel.SettingLink(setting, config.IsAtlas))
                        OpenSetting(setting, config);
                    ImGui.Unindent(indent);
                }
            }
            ImGui.PopID();
            ImGui.Spacing();
            ImGui.Separator();
        }
        // AGPL-3.0 section 5(d): keep the licence notice reachable from the interface. Names and credits live in
        // README.md and NOTICE.md (user decision 2026-12-17: no attribution in the app's own text).
        ImGui.Spacing();
        using (SettingsTheme.Font(12)) {
            ImGui.PushTextWrapPos(0);
            ImGui.TextColored(AtlasTheme.Secondary, "Atlas14 is free software under the GNU Affero General Public "
                + "License v3 or later, with no warranty. Source, credits and licences are in its repository.");
            ImGui.PopTextWrapPos();
        }
    }
}
