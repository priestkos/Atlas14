using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Atlas14.Rendering;

public readonly record struct EventMarkerRow(uint ObjectiveId, uint MapId, uint TerritoryId, uint IconId, float Height,
    byte Flags);

public static class EventMarkerScope {
    public static bool Shows(uint objectiveId, uint markerMapId, uint viewedMapId) =>
        objectiveId == 0 || markerMapId == 0 || viewedMapId == 0 || markerMapId == viewedMapId;

    public static string Summary(IEnumerable<EventMarkerRow> rows, uint viewedMapId, uint viewedTerritoryId,
        int maxRows = 8, float? playerY = null) {
        var list = rows.ToList();
        var quests = list.Where(r => r.ObjectiveId != 0).ToList();
        var hidden = quests.Count(r => !Shows(r.ObjectiveId, r.MapId, viewedMapId));
        var text = new StringBuilder($"events viewedMap={viewedMapId} territory={viewedTerritoryId} total={list.Count} "
            + $"quest={quests.Count} hiddenOtherMap={hidden}");
        text.Append(playerY is { } y ? $" playerY={y:0.#} elevThreshold={ElevationArrow.Threshold:0.#}" : " playerY=n/a");
        var shown = quests.Where(r => Shows(r.ObjectiveId, r.MapId, viewedMapId)).Select(r => r.Height)
            .Distinct().Count();
        text.Append($" shownQuestHeights={shown}");
        foreach (var row in quests.Take(maxRows))
            text.Append($" | obj={row.ObjectiveId} map={row.MapId} terr={row.TerritoryId} icon={row.IconId} "
                + $"y={row.Height:0.#} flags={row.Flags} "
                + (Shows(row.ObjectiveId, row.MapId, viewedMapId) ? "drawn" : "other-map")
                + (playerY is { } py ? " " + ElevationArrow.Describe(row.Height, py) : ""));
        if (quests.Count > maxRows)
            text.Append($" | +{quests.Count - maxRows} more");
        return text.ToString();
    }
}
