using System.Linq;
using Gratis.Rendering;
using Lumina.Excel.Sheets;

namespace Gratis.Controllers;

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
}
