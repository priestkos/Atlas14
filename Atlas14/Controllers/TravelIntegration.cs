using System.Collections.Generic;
using System.Linq;
using Atlas14.Data;
using Atlas14.Rendering;
using Atlas14.Compat.CommandManager;

namespace Atlas14.Controllers;

internal sealed class TravelPlacesAdapter : ITravelPlaces {
    private readonly GameTeleportService teleportService = new();
    private PlaceIndexGame Source => System.MapWindow.PlacePalette;
    public IEnumerable<PlaceEntry> Entries => Source.Entries;
    public int? Revision => Source.Revision;
    public PlaceSearchContext Context => Source.Context;
    public PlaceAccess Access(PlaceEntry place) => Source.Access(place);
    public void Refresh() => Source.Refresh();
    public string Teleport(PlaceEntry place, bool confirmed, bool requireQuote = false) =>
        teleportService.Request(place, confirmed, Source, requireQuote: requireQuote);
    public void Show(PlaceEntry place) => Source.Show(place);
}

internal sealed class TravelIntegration {
    private static TravelIntegration? current;
    public static MapAssistance Assistance => (current ??= new()).Ui;
    public MapAssistance Ui { get; }

    private TravelIntegration() {
        MapAssistance? ui = null;
        var provider = new GuidedTravelProvider(() => !Service.ClientState.IsPvP, () => ui?.ClearGuide());
        Ui = ui = new MapAssistance(provider, new TravelPlacesAdapter(), GameTeleportService.CanTeleport, SystemConfig.Save,
            GameTeleportService.BlockedReason);
        var files = new Pins.PinFiles(global::System.IO.Path.Combine(Service.PluginInterface.ConfigDirectory.FullName, "pins"));
        Ui.PinLayer = new PinOverlay(new PinStore(files, PinPlaceReader.Current, () => System.SystemConfig, SystemConfig.Save,
            () => System.MapWindow.PlacePalette.Invalidate(),
            id => Service.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Map>().GetRowOrDefault(id) != null,
            PinPlaceReader.WorldName),
            place => System.MapWindow.PlacePalette.Show(place));
        System.MapWindow.PlacePalette.Pins = () => Ui.PinLayer.Store.Entries;
        Ui.CapturePinKeys = () => {
            foreach (var key in Service.KeyState.GetValidVirtualKeys())
                Service.KeyState[key] = false;
        };
    }

}
