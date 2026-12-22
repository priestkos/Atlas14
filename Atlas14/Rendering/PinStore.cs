using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Atlas14.Classes;
using Atlas14.Controllers;
using Atlas14.Pins;

namespace Atlas14.Rendering;

public enum PinChange {
    Saved, Duplicate, Limit, Invalid, WriteFailed
}

/// <summary>
/// The saved pins. They live in Atlas14's own pin files (<see cref="PinFiles"/>), not in the settings profile, and
/// each one is for this world or all worlds, and for this character or every character (<see cref="PinRules"/>).
/// Pins an older build kept in the settings file move to pin files once, as All worlds pins for every character. Each
/// one leaves the settings file only when its pin file is on the disk; a pin that cannot move stays there.
/// </summary>
public sealed class PinStore {
    public const int MaximumPins = PinFiles.MaxPins;
    private const long MoveBudgetMs = 25;
    private readonly PinFiles files;
    private readonly Func<PinPlace> place;
    private readonly Func<MapDrawingConfig> source;
    private readonly Action saveConfig, changed;
    private readonly Func<uint, bool> validMap;
    private readonly Func<uint, string> worldName;
    private readonly Func<long> clock;
    private readonly Action<string>? report;
    private readonly RetryBackoff moveRetry = new(5_000, 300_000);
    private readonly Dictionary<Guid, UserPin> pins = [];
    private MapDrawingConfig? bound;
    private bool movePending, moveUnsaved;
    private (uint Map, PinPlace Place, int Revision) cacheKey = (0, default, -1);
    private List<UserPin> cache = [];
    public int Revision { get; private set; }
    public IReadOnlyList<string> LoadProblems { get; }
    public string? LastError { get; private set; }
    /// <summary>Why old pins are still in the settings file, or null. For the settings window.</summary>
    public string? MigrationProblem { get; private set; }
    public int Count => pins.Count;
    public IEnumerable<UserPin> All => pins.Values;
    public PinPlace Place => place();

    public PinStore(PinFiles files, Func<PinPlace> place, Func<MapDrawingConfig> source, Action saveConfig,
        Action changed, Func<uint, bool>? validMap = null, Func<uint, string>? worldName = null,
        Func<long>? clock = null, Action<string>? report = null) {
        this.files = files;
        this.place = place;
        this.source = source;
        this.saveConfig = saveConfig;
        this.changed = changed;
        this.validMap = validMap ?? (id => id is > 0 and <= 100000);
        this.worldName = worldName ?? (id => $"world {id}");
        this.clock = clock ?? (() => Environment.TickCount64);
        this.report = report;
        var problems = new List<string>();
        foreach (var pin in files.Load(problems))
            pins[pin.Id] = pin;
        LoadProblems = problems;
        Adopt();
    }

    public string WorldName(uint id) => id == 0 ? "an unknown world" : worldName(id);

    /// <summary>
    /// Starts moving the pins kept in the settings file (Gratis-era storage) when the settings are first seen, then
    /// goes on with it, or tries a failed write again, when that is due. Called every frame: usually does nothing.
    /// </summary>
    private void Adopt() {
        var config = source();
        if (!ReferenceEquals(config, bound)) {
            bound = config;
            movePending = true;
            moveUnsaved = false;
            moveRetry.Succeed();
            MigrationProblem = null;
            if (!Enum.IsDefined(config.PinLabels))
                config.PinLabels = PinLabelMode.OnHover;
        }
        if (movePending && moveRetry.Due(clock()))
            MoveOldPins(config);
    }

    private enum Move { Done, Failed, Unusable }

    private void MoveOldPins(MapDrawingConfig config) {
        if (config.PinData is not { Count: > 0 } data) {
            movePending = false;
            return;
        }
        var started = clock();
        // By content: an old pin saved without an id gets a new one on every load, so its id cannot show it was moved.
        var saved = pins.Values.Select(Content).ToHashSet();
        int failed = 0, unusable = 0;
        var outOfTime = false;
        foreach (var (map, list) in data.ToArray()) {
            var keep = new List<UserPin>();
            foreach (var raw in list ?? []) {
                if (raw == null)
                    continue;
                if (outOfTime) {
                    keep.Add(raw);
                    continue;
                }
                var result = MoveOldPin(raw, saved, out var wrote);
                if (result != Move.Done)
                    keep.Add(raw);
                failed += result == Move.Failed ? 1 : 0;
                unusable += result == Move.Unusable ? 1 : 0;
                // Only a pin that was written ends the turn, so every turn gets further.
                outOfTime = wrote && clock() - started >= MoveBudgetMs;
            }
            if (list != null && keep.Count == list.Count && keep.Count > 0)
                continue;
            moveUnsaved = true;
            if (keep.Count == 0)
                data.Remove(map);
            else
                data[map] = keep;
        }
        if (outOfTime && data.Count > 0)
            return; // goes on with the next call
        if (moveUnsaved)
            saveConfig();
        moveUnsaved = false;
        movePending = failed > 0;
        if (failed > 0)
            moveRetry.Fail(clock());
        else
            moveRetry.Succeed();
        var problem = Problem(failed, unusable);
        if (problem != null && problem != MigrationProblem)
            report?.Invoke(problem);
        MigrationProblem = problem;
    }

    private Move MoveOldPin(UserPin raw, HashSet<UserPin> saved, out bool wrote) {
        wrote = false;
        var pin = Sanitize(raw with { WorldScope = PinWorldScope.AllWorlds, Owner = PinOwner.Everyone,
            OwnerHash = null, Source = "settings" });
        if (!Valid(pin) || !validMap(pin.MapId))
            return Move.Unusable;
        if (saved.Contains(Content(pin)))
            return Move.Done;
        // The id belongs to a pin with other content (or a file that could not be read): keep both.
        if (pins.ContainsKey(pin.Id) || files.Exists(pin.Id) || pins.Count >= MaximumPins)
            return Move.Unusable;
        if (!Write(pin, flush: true))
            return Move.Failed;
        wrote = true;
        saved.Add(Content(pin));
        return Move.Done;
    }

    private static UserPin Content(UserPin pin) => pin with { Id = Guid.Empty, Source = "" };

    private string? Problem(int failed, int unusable) {
        var parts = new List<string>();
        if (failed > 0)
            parts.Add($"{failed} old pins could not be saved yet ({LastError}); Atlas14 keeps trying.");
        if (unusable > 0)
            parts.Add($"{unusable} old pins could not be moved (bad map data, an id another pin has, or too many pins).");
        return parts.Count == 0 ? null : string.Join(" ", parts) + " They stay in the settings file.";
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

    private bool Write(UserPin pin, bool flush = false) {
        if (!files.Save(pin, out var error, flush)) {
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
