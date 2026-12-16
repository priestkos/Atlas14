using System.Collections.Generic;
using System.Linq;
using Atlas14.Rendering;
using Lumina.Excel.Sheets;

namespace Atlas14.Controllers;

public static class GatherWindowsGame {
    public static GatherSlot[]? Load(uint gatheringPointId) {
        var transients = Service.DataManager.GetExcelSheet<GatheringPointTransient>();
        if (!transients.TryGetRow(gatheringPointId, out var row))
            return null;

        int[] starts = [], durations = [];
        if (row.GatheringRarePopTimeTable.IsValid) {
            var table = row.GatheringRarePopTimeTable.Value;
            starts = table.StartTime.Select(v => (int)v).ToArray();
            durations = table.Duration.Select(v => (int)v).ToArray();
        }
        return GatherWindow.FromRow(row.EphemeralStartTime, row.EphemeralEndTime, starts, durations);
    }

    public static string? LoadItems(uint gatheringPointId) {
        var points = Service.DataManager.GetExcelSheet<GatheringPoint>();
        if (!points.TryGetRow(gatheringPointId, out var point) || point.GatheringPointBase.RowId == 0
            || !point.GatheringPointBase.IsValid)
            return null;
        if (point.GatheringPointBase.Value.GatheringType.RowId > 3)
            return null;
        var gatheringItems = Service.DataManager.GetExcelSheet<GatheringItem>();
        var items = Service.DataManager.GetExcelSheet<Item>();
        var slots = new List<GatherItems.Slot>(8);
        foreach (var entry in point.GatheringPointBase.Value.Item) {
            if (entry.RowId == 0)
                continue;
            if (!gatheringItems.TryGetRow(entry.RowId, out var gatheringItem))
                return null;
            slots.Add(new(gatheringItem.Item.RowId, gatheringItem.IsHidden));
        }
        var names = GatherItems.Resolve(slots, id => items.TryGetRow(id, out var item) ? item.Name.ExtractText() : null);
        return GatherItems.Format(names);
    }
}
