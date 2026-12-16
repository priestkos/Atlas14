using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using Atlas14.Controllers;
using Atlas14.Pins;

namespace Atlas14.Rendering;

public enum PinChange {
    Saved, Duplicate, Limit, Invalid, WriteFailed
}

/// <summary>
/// The saved pins. They live in Atlas14's own pin files (<see cref="PinFiles"/>), not in the settings profile, and
/// each one is for this world or all worlds, and for this character or every character (<see cref="PinRules"/>).
/// Pins an older build kept in the settings file move to pin files once, as All worlds pins for every character.
/// </summary>
public sealed class PinStore {
    public const int MaximumPins = PinFiles.MaxPins;
    private readonly PinFiles files;
    private readonly Func<PinPlace> place;
    private readonly Func<MapDrawingConfig> source;
    private readonly Action saveConfig, changed;
    private readonly Func<uint, bool> validMap;
    private readonly Func<uint, string> worldName;
    private readonly Dictionary<Guid, UserPin> pins = [];
    private MapDrawingConfig? bound;
    private (uint Map, PinPlace Place, int Revision) cacheKey = (0, default, -1);
    private List<UserPin> cache = [];
    public int Revision { get; private set; }
    public IReadOnlyList<string> LoadProblems { get; }
    public string? LastError { get; private set; }
    public int Count => pins.Count;
    public IEnumerable<UserPin> All => pins.Values;
    public PinPlace Place => place();

    public PinStore(PinFiles files, Func<PinPlace> place, Func<MapDrawingConfig> source, Action saveConfig,
        Action changed, Func<uint, bool>? validMap = null, Func<uint, string>? worldName = null) {
        this.files = files;
        this.place = place;
        this.source = source;
        this.saveConfig = saveConfig;
        this.changed = changed;
        this.validMap = validMap ?? (id => id is > 0 and <= 100000);
        this.worldName = worldName ?? (id => $"world {id}");
        var problems = new List<string>();
        foreach (var pin in files.Load(problems))
            pins[pin.Id] = pin;
        LoadProblems = problems;
        Adopt();
    }

    public string WorldName(uint id) => id == 0 ? "an unknown world" : worldName(id);

    /// <summary>Moves pins kept in the settings file (Gratis-era storage) to pin files, once per settings profile.</summary>
    private void Adopt() {
        var config = source();
        if (ReferenceEquals(config, bound))
            return;
        bound = config;
        if (!Enum.IsDefined(config.PinLabels))
            config.PinLabels = PinLabelMode.OnHover;
        if (config.PinData is not { Count: > 0 } data)
            return;
        var moved = true;
        foreach (var list in data.Values.Take(2048))
            foreach (var raw in list ?? [])
                if (raw != null) {
                    var pin = Sanitize(raw with { WorldScope = PinWorldScope.AllWorlds, Owner = PinOwner.Everyone,
                        OwnerHash = null, Source = "settings" });
                    if (Valid(pin) && validMap(pin.MapId) && !pins.ContainsKey(pin.Id))
                        moved &= Write(pin);
                }
        if (!moved)
            return; // keep the settings copy until every pin is in a file
        config.PinData = [];
        saveConfig();
        Revision++;
    }

    public IReadOnlyList<UserPin> ForMap(uint mapId) {
        Adopt();
        var here = place();
        if (cacheKey != (mapId, here, Revision)) {
            cacheKey = (mapId, here, Revision);
            cache = pins.Values.Where(p => PinRules.ShowsOnMap(p, mapId, here)).OrderBy(p => p.Id).ToList();
        }
        return cache;
    }

    public IEnumerable<PlaceEntry> Entries => !source().Pins ? []
        : pins.Values.Where(p => PinRules.ShowsHere(p, place())).Select(Entry);
    public static PlaceEntry Entry(UserPin pin) =>
        new("pin:" + pin.Id.ToString("N"), PlaceKind.Pin, pin.Title,
            "Saved pin" + (pin.Note.Length == 0 ? "" : " > " + pin.Note.Replace('\n', ' ')), pin.MapId, 0, pin.World);
    public bool Contains(UserPin pin) {
        var clean = Sanitize(pin);
        return pins.ContainsKey(clean.Id) || pins.Values.Any(p => Equivalent(p, clean));
    }
    public bool Has(Guid id) => pins.ContainsKey(id);
    internal bool IsCurrent(UserPin pin) => pins.TryGetValue(pin.Id, out var saved) && saved == pin;

    public PinChange Put(UserPin raw) {
        var pin = Sanitize(raw);
        if (!Valid(pin) || !validMap(pin.MapId))
            return PinChange.Invalid;
        if (pins.Values.Any(p => p.Id != pin.Id && Equivalent(p, pin)))
            return PinChange.Duplicate;
        if (!pins.ContainsKey(pin.Id) && pins.Count >= MaximumPins)
            return PinChange.Limit;
        return Write(pin) ? PinChange.Saved : PinChange.WriteFailed;
    }

    public bool Delete(UserPin pin) {
        if (!pins.TryGetValue(pin.Id, out var saved) || saved != pin)
            return false;
        if (!files.Delete(pin.Id, out var error)) {
            LastError = error;
            return false;
        }
        pins.Remove(pin.Id);
        Touch();
        return true;
    }

    /// <summary>
    /// The one-time import: adds the candidates that were never imported before and are not saved yet, then records
    /// every candidate in the ledger. Returns (added, already imported or saved, failed writes).
    /// </summary>
    public (int Added, int Already, int Failed) Import(IEnumerable<UserPin> candidates) {
        var list = candidates.Select(Sanitize).Where(p => Valid(p) && validMap(p.MapId)).ToList();
        var ledger = files.ReadLedger();
        var (add, already) = PinRules.NewImports(list, ledger, pins.ContainsKey);
        var failed = 0;
        foreach (var pin in add) {
            if (pins.Count >= MaximumPins || !Write(pin)) {
                failed++;
                continue;
            }
            ledger.Add(PinRules.LedgerKey(pin));
        }
        foreach (var pin in list)
            if (pins.ContainsKey(pin.Id))
                ledger.Add(PinRules.LedgerKey(pin));
        if (!files.WriteLedger(ledger, out var error))
            LastError = error;
        return (add.Count - failed, already, failed);
    }

    /// <summary>How many of these pins an <see cref="Import"/> would add now.</summary>
    public int CountNew(IEnumerable<UserPin> candidates) => PinRules.NewImports(
        candidates.Select(Sanitize).Where(p => Valid(p) && validMap(p.MapId)), files.ReadLedger(), pins.ContainsKey).Add.Count;

    private bool Write(UserPin pin) {
        if (!files.Save(pin, out var error)) {
            LastError = error;
            return false;
        }
        pins[pin.Id] = pin;
        Touch();
        return true;
    }

    private void Touch() {
        Revision++;
        changed();
    }

    public static bool Valid(UserPin? pin) => PinRecords.Valid(pin);
    public static UserPin Sanitize(UserPin pin) => PinRecords.Sanitize(pin);
    public static string Text(string? value, int limit, bool lines) => PinRecords.Text(value, limit, lines);

    private static bool Equivalent(UserPin a, UserPin b) => a.MapId == b.MapId
        && Vector2.DistanceSquared(a.World, b.World) < .0001f && a.Title == b.Title && a.Note == b.Note
        && a.Colour == b.Colour;
}
