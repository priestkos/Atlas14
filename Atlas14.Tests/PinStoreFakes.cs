using System.Numerics;

namespace Atlas14.Controllers;

// The two place-search types PinStore.Entries returns. The real ones (Controllers/PlaceIndex.cs) pull in the whole
// place index; no test here looks at them.
public enum PlaceKind { Pin }
public sealed record PlaceEntry(string Id, PlaceKind Kind, string Name, string Subtitle, uint MapId, uint TerritoryId, Vector2? World = null);
