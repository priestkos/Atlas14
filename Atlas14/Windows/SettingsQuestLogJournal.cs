using System.Numerics;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

public static class SettingsQuestLogJournal {
    public static bool Draw(MapDrawingConfig config) {
        ImGui.Spacing();
        ImGui.TextWrapped("Open the Atlas14 Quest Log from your Journal key, Duty menu, /journal or quest links.");
        var changed = SettingsTheme.Toggle("##journal-replacement", ref config.QuestLogReplaceJournal);
        ImGui.SameLine();
        ImGui.TextWrapped("Use the Atlas14 Quest Log instead of the game's Journal");
        ImGui.Spacing();
        if (changed) MapDrawContext.Current.JournalReplacementChanged();
        return changed;
    }
}
