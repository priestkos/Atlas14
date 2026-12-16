#if !ATLAS14_PREVIEW
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Excel.Sheets;

namespace Atlas14.Rendering;

internal static unsafe class PinFlagGame {
    public static IPinFlag Create(GameContextMenuActions actions) => new PinFlagService(
        () => Service.ClientState.IsLoggedIn,
        () => Service.ClientState.IsPvP,
        mapId => Service.DataManager.GetExcelSheet<Map>().GetRowOrDefault(mapId)?.TerritoryType.RowId ?? 0,
        () => AgentMap.Instance() != null,
        (territory, map, world) => actions.TryPlace(new(territory, map, world)));
}
#endif
