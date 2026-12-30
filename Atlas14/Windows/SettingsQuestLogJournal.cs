using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public static class SettingsQuestLogJournal {
    public static bool Draw(MapDrawingConfig config) {
        ImGui.Spacing();
        ImGui.TextWrapped("Open the Atlas14 Quest Log from your Journal key, Duty menu, /journal or quest links.");
        const string label = "Use the Atlas14 Quest Log instead of the game's Journal";
        var inline = ImGui.CalcTextSize(label).X + 2 * ImGui.GetFrameHeight() <= ImGui.GetContentRegionAvail().X;
        var changed = SettingsTheme.Toggle("##journal-replacement", ref config.QuestLogReplaceJournal, inline ? label : null);
        if (!inline) {
            ImGui.SameLine(0, 8 * SettingsTheme.Scale);
            ImGui.AlignTextToFramePadding();
            ImGui.TextWrapped(label);
        }
        ImGui.Spacing();
        if (changed) MapDrawContext.Current.JournalReplacementChanged();
        return changed;
    }
}
