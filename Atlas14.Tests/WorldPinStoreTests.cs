using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Atlas14.Pins;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public class PinRuleTests {
    private const string Me = "AAAAAAAAAAAAAAAA", Other = "BBBBBBBBBBBBBBBB";
    private static readonly PinPlace Here = new(399, 91, -1, Me);
    private static UserPin Pin(PinWorldScope scope = PinWorldScope.AllWorlds, uint world = 91, PinOwner owner = PinOwner.Everyone,
        string? hash = null, sbyte ward = -1, uint territory = 0) =>
        new() { MapId = 213, X = 1, Y = 2, WorldScope = scope, WorldId = world, Owner = owner, OwnerHash = hash, WardId = ward,
            TerritoryId = territory };

    [Fact] public void AllWorldsShowsOnAnotherWorld() => Assert.True(PinRules.ShowsHere(Pin(world: 72), Here));
    [Fact] public void ThisWorldShowsOnlyOnItsWorld() {
        Assert.True(PinRules.ShowsHere(Pin(PinWorldScope.ThisWorld, 91), Here));
        Assert.False(PinRules.ShowsHere(Pin(PinWorldScope.ThisWorld, 72), Here));
        Assert.False(PinRules.ShowsHere(Pin(PinWorldScope.ThisWorld, 0), Here)); // world not known: never "this world"
    }
    [Fact] public void MineShowsOnlyToItsCharacter() {
        Assert.True(PinRules.ShowsHere(Pin(owner: PinOwner.Mine, hash: Me), Here));
        Assert.False(PinRules.ShowsHere(Pin(owner: PinOwner.Mine, hash: Other), Here));
        Assert.False(PinRules.ShowsHere(Pin(owner: PinOwner.Mine, hash: Me), Here with { CharacterHash = null }));
    }
    [Fact] public void MapAndWardMustMatch() {
        Assert.True(PinRules.ShowsOnMap(Pin(), 213, Here));
        Assert.False(PinRules.ShowsOnMap(Pin(), 214, Here));
        var ward = Pin(ward: 4, territory: 339);
        Assert.False(PinRules.ShowsOnMap(ward, 213, Here));
        Assert.True(PinRules.ShowsOnMap(ward, 213, new PinPlace(339, 91, 4, Me)));
        Assert.False(PinRules.ShowsOnMap(ward, 213, new PinPlace(339, 91, 5, Me)));
    }
    // Moved from the tests of PinVisibility, an unused duplicate of these rules removed in the sweep
    [Fact] public void NoWardPinShowsInEveryWard() =>
        Assert.True(PinRules.ShowsOnMap(Pin(territory: 339), 213, new PinPlace(339, 91, 7, Me)));
    [Fact] public void EveryonePinIgnoresCharacter() =>
        Assert.True(PinRules.ShowsHere(Pin(), Here with { CharacterHash = null }));

    [Fact]
    public void ScopedThisWorldUsesTheCurrentWorldForANewPin() {
        var pin = PinRules.Scoped(Pin(world: 0), Here, thisWorld: true, mine: false);
        Assert.Equal((PinWorldScope.ThisWorld, 91u), (pin.WorldScope, pin.WorldId));
    }
    [Fact]
    public void ScopedKeepsTheWorldThePinWasMadeOn() {
        var pin = PinRules.Scoped(Pin(world: 72), Here, thisWorld: true, mine: false);
        Assert.Equal(72u, pin.WorldId);
    }
    [Fact]
    public void ScopedMineNeedsACharacter() {
        Assert.Equal(PinOwner.Everyone, PinRules.Scoped(Pin(), Here with { CharacterHash = null }, false, true).Owner);
        var mine = PinRules.Scoped(Pin(), Here, false, true);
        Assert.Equal((PinOwner.Mine, Me), (mine.Owner, mine.OwnerHash));
        var back = PinRules.Scoped(mine, Here, false, false);
        Assert.Equal((PinOwner.Everyone, (string?)null), (back.Owner, back.OwnerHash));
        // editing a Mine pin keeps its own character
        var kept = PinRules.Scoped(Pin(owner: PinOwner.Mine, hash: Other), Here, false, true);
        Assert.Equal(Other, kept.OwnerHash);
    }

    [Fact]
    public void WukLamarkPinBecomesAnAtlasPin() {
        var source = new WorldPin { Name = "Gpose spot", Note = "n", TerritoryId = 399, MapId = 213, WorldId = 91,
            Position = new Vector3(-229.6f, 87.1f, 29f), WorldScope = PinWorldScope.ThisWorld, Owner = PinOwner.Everyone,
            Colour = new Vector4(1, .8f, 0, 1), Source = "wuklamark" };
        var pin = PinRules.FromWorldPin(source);
        Assert.True(PinRecords.Valid(pin));
        Assert.Equal(source.Id, pin.Id);
        Assert.Equal(new Vector2(-229.6f, 29f), pin.World); // map uses world X and Z
        Assert.Equal((PinWorldScope.ThisWorld, 91u, "wuklamark"), (pin.WorldScope, pin.WorldId, pin.Source));
        var colour = PinRules.Unpack(pin.Tint);
        Assert.Equal(1f, colour.X, 2);
        Assert.Equal(.8f, colour.Y, 2);
    }
    [Fact] public void TintZeroMeansPalette() => Assert.NotEqual(0u, PinRules.Pack(Vector4.Zero));

    [Fact]
    public void ImportSkipsLedgerSavedAndRepeats() {
        var a = Pin() with { Source = "wuklamark" };
        var b = Pin() with { Source = "wuklamark" };
        var c = Pin() with { Source = "gratis" };
        var ledger = new HashSet<string> { PinRules.LedgerKey(a) };
        var (add, already) = PinRules.NewImports([a, b, c, b], ledger, id => id == c.Id);
        Assert.Equal([b.Id], add.Select(p => p.Id));
        Assert.Equal(3, already);
    }
}

public sealed class PinFileTests : IDisposable {
    private readonly string dir = Path.Combine(Path.GetTempPath(), "atlas14-pins-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    [Fact]
    public void SaveLoadRoundTripKeepsEveryField() {
        var files = new PinFiles(dir);
        var pin = new UserPin { MapId = 213, X = -229.6f, Y = 29, Title = "Spot", Note = "line 1\nline 2", Colour = 3, Pointer = true,
            WorldScope = PinWorldScope.ThisWorld, WorldId = 91, Owner = PinOwner.Mine, OwnerHash = "0123456789ABCDEF",
            TerritoryId = 339, WardId = 4, Tint = 0xFF8800FF, Source = "wuklamark" };
        Assert.True(files.Save(pin, out _));
        var problems = new List<string>();
        var loaded = Assert.Single(files.Load(problems));
        Assert.Empty(problems);
        Assert.Equal(pin, loaded);
        Assert.False(File.Exists(files.PathOf(pin.Id) + ".tmp"));
    }

    [Fact]
    public void ManyPinsOnOneMapAreKept() {
        // Gratis capped pins at 200 per map; Atlas14 does not
        var files = new PinFiles(dir);
        for (var i = 0; i < 250; i++)
            Assert.True(files.Save(new UserPin { MapId = 213, X = i, Y = i, Title = "Pin " + i }, out _));
        Assert.Equal(250, files.Load([]).Count);
    }

    [Fact]
    public void BadFilesAreSkippedAndNamed() {
        var files = new PinFiles(dir);
        Directory.CreateDirectory(dir);
        var good = new UserPin { MapId = 213, Title = "Good" };
        files.Save(good, out _);
        File.WriteAllText(Path.Combine(dir, Guid.NewGuid().ToString("N") + ".json"), "{ broken");
        File.WriteAllText(Path.Combine(dir, "notaguid.json"), "{}");
        var wrongId = new UserPin { MapId = 213, Title = "Moved" };
        File.WriteAllText(Path.Combine(dir, Guid.NewGuid().ToString("N") + ".json"), System.Text.Json.JsonSerializer.Serialize(wrongId));
        File.WriteAllText(Path.Combine(dir, Guid.NewGuid().ToString("N") + ".json"), new string(' ', PinFiles.MaxFileBytes + 1));
        var problems = new List<string>();
        Assert.Equal(good.Id, Assert.Single(files.Load(problems)).Id);
        Assert.Equal(4, problems.Count);
    }

    [Fact]
    public void DeleteRemovesTheFileAndLedgerSurvives() {
        var files = new PinFiles(dir);
        var pin = new UserPin { MapId = 213, Title = "Gone" };
        files.Save(pin, out _);
        Assert.True(files.WriteLedger(new HashSet<string> { "gratis:" + pin.Id.ToString("N") }, out _));
        Assert.True(files.Delete(pin.Id, out _));
        Assert.Empty(files.Load([])); // the ledger file is not read as a pin
        Assert.True(files.ReadLedger(out var ledger, out _));
        Assert.Contains("gratis:" + pin.Id.ToString("N"), ledger);
    }

    [Fact] public void MissingFolderIsEmpty() => Assert.Empty(new PinFiles(dir).Load([]));
}

public sealed class PinImportSourceTests : IDisposable {
    private readonly string configs = Path.Combine(Path.GetTempPath(), "atlas14-configs-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(configs)) Directory.Delete(configs, true); }

    [Fact]
    public void NothingInstalled() {
        Directory.CreateDirectory(configs);
        Assert.False(PinImportSources.WukLamark(configs, 1).Present);
        Assert.False(PinImportSources.Gratis(configs).Present);
    }

    [Fact]
    public void GratisPinsBecomeAllWorldsForEveryone() {
        Directory.CreateDirectory(Path.Combine(configs, "Gratis"));
        var id = Guid.NewGuid();
        var text = """
            {"$type":"Gratis.Data.SystemConfig, Gratis","PinData":{"$type":"x","213":{"$type":"y","$values":[
              {"Id":"ID1","MapId":213,"X":10.5,"Y":-4,"Title":"Bench","Note":"","Colour":2,"Pointer":true,"Version":1},
              {"Id":"ID2","MapId":213,"X":"bad","Y":1,"Title":"Broken","Note":"","Colour":0}]}}}
            """.Replace("ID1", id.ToString()).Replace("ID2", Guid.NewGuid().ToString());
        File.WriteAllText(Path.Combine(configs, "Gratis", "System.config.json"), text);
        var found = PinImportSources.Gratis(configs);
        var pin = Assert.Single(found.Pins);
        Assert.Single(found.Skipped);
        Assert.Equal((id, 213u, 10.5f, -4f, 2, true), (pin.Id, pin.MapId, pin.X, pin.Y, pin.Colour, pin.Pointer));
        Assert.Equal((PinWorldScope.AllWorlds, PinOwner.Everyone, "gratis"), (pin.WorldScope, pin.Owner, pin.Source));
    }

    [Fact]
    public void WukLamarkMarkerFilesAreRead() {
        var markers = Path.Combine(configs, "WukLamark", "markers");
        Directory.CreateDirectory(markers);
        File.WriteAllText(Path.Combine(markers, "a.json"), """
            {"FileVersion":1,"Id":"0c03d112-ee7b-43a5-87b4-e4b7798b953a","Name":"Spot","Position":{"X":-229.6,"Y":87.1,"Z":29.0},
             "TerritoryId":399,"WardId":-1,"MapId":213,"WorldId":91,"AppliesToAllWorlds":false,"Notes":"",
             "TemplateId":null,"Icon":{"SourceType":0,"GameIconId":null,"Shape":0,"Color":{"X":1,"Y":0.8,"Z":0,"W":1},"Size":0,
             "UseShapeColor":true,"VisibilityRadius":0},"Scope":1,"CharacterHash":"0123456789ABCDEF","IsReadOnly":false}
            """);
        var found = PinImportSources.WukLamark(configs, 1);
        var pin = Assert.Single(found.Pins);
        Assert.Equal((PinWorldScope.ThisWorld, 91u, 213u), (pin.WorldScope, pin.WorldId, pin.MapId));
        Assert.Equal(new Vector2(-229.6f, 29f), pin.World);
    }
}
