using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Classes.MapWindowComponents;
using Atlas14.Rendering;
using Lumina.Excel.Sheets;

namespace Atlas14.Controllers;

public sealed partial class PlaceIndexGame : ILocationMenuSource {
    private uint parentsMap = uint.MaxValue;
    private IReadOnlyList<LocationMenuParent> parents = [];

    public IPaletteSource Places => this;

    public unsafe IReadOnlyList<LocationMenuParent> Parents {
        get {
            var selected = AgentMap.Instance()->SelectedMapId;
            if (selected == parentsMap)
                return parents;
            parentsMap = selected;
            var map = Service.DataManager.GetExcelSheet<Map>().GetRowOrDefault(selected);
            if (map is not { } current)
                return parents = [];
            var region = current.PlaceNameRegion.ValueNullable?.Name.ExtractText() ?? "";
            var name = current.PlaceName.ValueNullable?.Name.ExtractText() ?? "";
            return parents = region.Length > 0 && region != name
                ? [new(region, MapToolbar.OpenParent)] : [];
        }
    }
}
