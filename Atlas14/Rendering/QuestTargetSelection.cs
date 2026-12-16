using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Atlas14.Controllers;

namespace Atlas14.Rendering;

public enum QuestMapAccess { Reachable, Duty, Instanced }

public enum QuestDestinationSource { None, Marker, DutyEntrance, EntryNpc, QuestGiver, InstanceMap, Door, QuestData }

public sealed record QuestEntryPoint(uint DestinationTerritory, PlaceEntry Location, QuestMapAccess Access);

public sealed record QuestDestination(IReadOnlyList<PlaceEntry> Targets, QuestDestinationSource Source, string Note = "");

internal interface IQuestTargetSource {
    IReadOnlyList<(uint MapId, Vector2 World)> Positions { get; }
    PlaceEntry[] EventTargets();
    QuestDestination FromQuestData(PlaceEntry? sample);
}

public static class QuestTargetSelection {
    public const string InstanceMapNote = "The objective is inside an instance; showing its map.";
    public const string ThroughDoor = "This quest is through a door";

    internal static QuestDestination? SelectTargets<T>(PlaceEntry[] raw, T source, out PlaceEntry[] markers)
        where T : IQuestTargetSource {
        var eventsFirst = raw.Length == 0;
        var candidates = eventsFirst ? source.EventTargets() : raw;
        var positions = source.Positions;
        markers = KeepPositioned(candidates, 0, null, positions);
        if (!eventsFirst && markers.Length == 0)
            markers = KeepPositioned(source.EventTargets(), 0, null, positions);
        return markers.Length > 0 ? null : source.FromQuestData(eventsFirst ? null : raw[0]);
    }

    internal static bool IsQuestEvent(uint id, uint objective, byte flags, uint map, float x, float z) =>
        id > 65536u && objective == id - 65536u && (flags & 1) == 0 && map != 0 && float.IsFinite(x) && float.IsFinite(z);

    internal static PlaceEntry[] CurrentStep(byte? sequence, (byte Seq, PlaceEntry Place)[] steps) =>
        sequence is { } current ? steps.Where(s => s.Seq == current).Select(s => s.Place).ToArray() : [];

    internal static QuestDestination ResolveAuthored(PlaceEntry[] step, PlaceEntry? giver, uint territory, Vector2? player) {
        var ordered = OrderAuthored(step, giver, territory, player);
        return ordered.Length > 0 ? new(ordered, QuestDestinationSource.QuestData)
            : new([], QuestDestinationSource.None);
    }

    public static QuestDestination Resolve(IReadOnlyList<PlaceEntry> targets, Func<PlaceEntry, QuestMapAccess> access,
        Func<PlaceEntry, PlaceEntry?> entrance, Func<PlaceEntry?> giver, Func<PlaceEntry?>? entryNpc = null,
        Func<PlaceEntry?>? door = null) {
        if (targets.Count == 0)
            return new(targets, QuestDestinationSource.None);
        var reachable = targets.Where(t => access(t) == QuestMapAccess.Reachable).ToArray();
        if (reachable.Length > 0)
            return new(reachable.Length == targets.Count ? targets : reachable, QuestDestinationSource.Marker);
        var entrances = targets.Select(entrance).OfType<PlaceEntry>()
            .DistinctBy(t => (t.MapId, t.World)).ToArray();
        if (entrances.Length > 0)
            return new(entrances, QuestDestinationSource.DutyEntrance, "Showing the entrance to " + (entrances[0].Subtitle.Length > 0 ? entrances[0].Subtitle : "the duty"));
        if (entryNpc?.Invoke() is { } entry)
            return new([entry], QuestDestinationSource.EntryNpc,
                EntranceLabel(entry));
        if (door?.Invoke() is { } doorway)
            return new([doorway], QuestDestinationSource.Door, EntranceLabel(doorway));
        if (giver() is { } start)
            return new([start], QuestDestinationSource.QuestGiver,
                "The objective is inside an instance; showing where the quest started.");
        return new(targets, QuestDestinationSource.InstanceMap, InstanceMapNote);
    }

    private static string EntranceLabel(PlaceEntry entry) => "Entrance: "
        + (string.IsNullOrWhiteSpace(entry.Subtitle) ? "instance" : entry.Subtitle);

    public static PlaceEntry? ChooseEntry(PlaceEntry objective, IReadOnlyList<QuestEntryPoint> candidates,
        uint playerTerritory = 0, Vector2? playerWorld = null) => candidates
        .Where(c => c.DestinationTerritory == objective.TerritoryId && c.Access == QuestMapAccess.Reachable
            && c.Location.MapId != 0 && c.Location.World is { } at && float.IsFinite(at.X) && float.IsFinite(at.Y))
        .OrderBy(c => c.Location.TerritoryId == playerTerritory ? 0 : 1)
        .ThenBy(c => c.Location.TerritoryId == playerTerritory && playerWorld is { } player
            && float.IsFinite(player.X) && float.IsFinite(player.Y)
                ? Vector2.DistanceSquared(c.Location.World!.Value, player) : 0)
        .Select(c => c.Location).FirstOrDefault();

    public const float PlayerSnap = 1.5f, AuthoredSnap = 3f, OriginSnap = .01f;

    public static bool HasRealPosition(PlaceEntry target, uint playerMap, Vector2? player,
        IReadOnlyList<(uint MapId, Vector2 World)> authored) {
        if (target.World is not { } at || !float.IsFinite(at.X) || !float.IsFinite(at.Y))
            return false;
        var atOrigin = MathF.Abs(at.X) <= OriginSnap && MathF.Abs(at.Y) <= OriginSnap;
        var atPlayer = !atOrigin && player is { } who && target.MapId == playerMap && float.IsFinite(who.X)
            && float.IsFinite(who.Y) && Vector2.DistanceSquared(at, who) <= PlayerSnap * PlayerSnap;
        if (!atOrigin && !atPlayer)
            return true;
        foreach (var place in authored)
            if (place.MapId == target.MapId && Vector2.DistanceSquared(place.World, at) <= AuthoredSnap * AuthoredSnap)
                return true;
        return false;
    }

    public static PlaceEntry[] KeepPositioned(PlaceEntry[] targets, uint playerMap, Vector2? player,
        IReadOnlyList<(uint MapId, Vector2 World)> authored) {
        foreach (var target in targets)
            if (!HasRealPosition(target, playerMap, player, authored))
                return targets.Where(t => HasRealPosition(t, playerMap, player, authored)).ToArray();
        return targets;
    }

    public static PlaceEntry[] OrderAuthored(IReadOnlyList<PlaceEntry> candidates, PlaceEntry? giver,
        uint playerTerritory = 0, Vector2? player = null) => candidates
        .Where(c => c.MapId != 0 && c.World is { } at && float.IsFinite(at.X) && float.IsFinite(at.Y))
        .DistinctBy(c => (c.MapId, c.World))
        .OrderBy(c => giver != null && c.MapId == giver.MapId && c.World == giver.World ? 1 : 0)
        .ThenBy(c => c.TerritoryId == playerTerritory ? 0 : 1)
        .ThenBy(c => c.TerritoryId == playerTerritory && player is { } who && float.IsFinite(who.X) && float.IsFinite(who.Y)
            ? Vector2.DistanceSquared(c.World!.Value, who) : 0)
        .ToArray();

    public static PlaceEntry? Choose(IReadOnlyList<PlaceEntry> targets, uint selectedMapId) {
        PlaceEntry? first = null;
        for (var i = 0; i < targets.Count; i++) {
            var target = targets[i];
            if (target.World == null)
                continue;
            if (target.MapId == selectedMapId)
                return target;
            first ??= target;
        }
        return first;
    }

    public static QuestMapAccess Classify(uint territoryUse) => territoryUse switch {
        3 or 4 or 8 or 10 or 31 or 57 or 58 => QuestMapAccess.Duty,
        15 => QuestMapAccess.Instanced,
        _ => QuestMapAccess.Reachable,
    };
}
