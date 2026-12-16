using System.Collections.Generic;
using Atlas14.Controllers;

namespace Atlas14.Rendering;

public interface ITravelPlaces {
    IEnumerable<PlaceEntry> Entries { get; }
    int? Revision => null;
    PlaceSearchContext Context { get; }
    void Refresh();
    PlaceAccess Access(PlaceEntry place);
    string Teleport(PlaceEntry place, bool confirmed, bool requireQuote = false);
    void Show(PlaceEntry place);
}
