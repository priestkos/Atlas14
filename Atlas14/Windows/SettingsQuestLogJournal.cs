using System.Numerics;
using Atlas14.Rendering;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Windows;

public static class SettingsQuestLogJournal {
#if ATLAS14_PREVIEW
    public static Vector4 ToggleBounds;
#endif
    public static bool Draw(MapDrawingConfig config) {
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var pad = 12 * SettingsTheme.Scale;
        ImGui.SetCursorScreenPos(start + new Vector2(pad));
        ImGui.BeginGroup();
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width - pad * 2);
        ImGui.TextWrapped("Open the Atlas14 Quest Log from your Journal key, Duty menu, /journal or quest links.");
        var changed = SettingsTheme.Toggle("##journal-replacement", ref config.QuestLogReplaceJournal);
#if ATLAS14_PREVIEW
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        ToggleBounds = new(min.X, min.Y, max.X, max.Y);
#endif
        ImGui.SameLine();
        ImGui.TextWrapped("Use the Atlas14 Quest Log instead of the game's Journal");
        ImGui.PopTextWrapPos();
        ImGui.EndGroup();
        var bottom = ImGui.GetItemRectMax().Y + pad;
        ImGui.GetWindowDrawList().AddRect(start, new(start.X + width, bottom), ImGui.GetColorU32(AtlasTheme.Border),
            AtlasTheme.Radius.Card * SettingsTheme.Scale);
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new(width, bottom - start.Y));
        if (changed) MapDrawContext.Current.JournalReplacementChanged();
        return changed;
    }
}
