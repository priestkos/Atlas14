using System.Collections.Generic;
using System.Linq;

namespace Atlas14.Rendering;

public static class QuestLogFlags {
    public const string PriorityLabel = "Priority";
    public const string HiddenLabel = "Hidden";
    public const string HiddenChip = "Hidden from map";

    public static bool ShowPriority(QuestLogQuest quest, QuestLogTab tab) =>
        tab == QuestLogTab.Accepted && quest.Priority;

    public static bool ShowHidden(QuestLogQuest quest, QuestLogTab tab) =>
        tab == QuestLogTab.Accepted && quest.Hidden;

    public static QuestLogQuest[] Order(IEnumerable<QuestLogQuest> rows, uint scenarioId) =>
        rows.OrderByDescending(q => q.Priority).ThenByDescending(q => q.RowId == scenarioId).ToArray();

    public static string ObjectiveFallback(QuestLogQuest quest) =>
        quest.Targets.Count > 0 ? "Objective unavailable" : quest.Hidden ? HiddenChip : "No map destination";
}
