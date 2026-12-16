using Atlas14.Pins;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Atlas14.Controllers;

/// <summary>Where the player is, for the pin rules: territory, world, housing ward and the hashed character key.</summary>
internal static unsafe class PinPlaceReader {
    private static ulong hashedId;
    private static string? hash;

    public static PinPlace Current() {
        var player = Service.PlayerState;
        if (!player.IsLoaded)
            return new PinPlace(Service.ClientState.TerritoryType, 0, -1, null);
        var id = player.ContentId;
        if (id != hashedId) {
            hashedId = id;
            hash = CharacterHash.Of(id);
        }
        var housing = HousingManager.Instance();
        var ward = housing != null ? housing->GetCurrentWard() : (sbyte)-1;
        return new PinPlace(Service.ClientState.TerritoryType, player.CurrentWorld.RowId, ward, hash);
    }

    public static string WorldName(uint id) =>
        Service.DataManager.GetExcelSheet<Lumina.Excel.Sheets.World>().GetRowOrDefault(id) is { } world
            ? world.Name.ExtractText() : $"world {id}";
}
