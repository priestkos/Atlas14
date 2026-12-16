using System.Numerics;
using Atlas14.Pins;
using Xunit;

namespace Atlas14.Tests;

public class PinVisibilityTests {
    private static readonly PinPlace Home = new(TerritoryId: 132, WorldId: 91, WardId: -1, CharacterHash: "AAAA");

    private static WorldPin Pin(PinWorldScope scope = PinWorldScope.ThisWorld, PinOwner owner = PinOwner.Everyone,
        uint territory = 132, uint world = 91, sbyte ward = -1, string? hash = "AAAA") =>
        new() { TerritoryId = territory, WorldId = world, WorldScope = scope, Owner = owner, WardId = ward, OwnerHash = hash };

    [Fact] public void ThisWorldPinShowsOnItsWorld() => Assert.True(PinVisibility.Shows(Pin(), Home));
    [Fact] public void ThisWorldPinHiddenOnAnotherWorld() => Assert.False(PinVisibility.Shows(Pin(), Home with { WorldId = 72 }));
    [Fact] public void AllWorldsPinShowsOnAnotherWorld() => Assert.True(PinVisibility.Shows(Pin(PinWorldScope.AllWorlds), Home with { WorldId = 72 }));
    [Fact] public void OtherTerritoryHiddenEvenForAllWorlds() => Assert.False(PinVisibility.Shows(Pin(PinWorldScope.AllWorlds, territory: 133), Home));
    [Fact] public void WardPinOnlyInItsWard() {
        Assert.True(PinVisibility.Shows(Pin(ward: 3), Home with { WardId = 3 }));
        Assert.False(PinVisibility.Shows(Pin(ward: 3), Home with { WardId = 4 }));
        Assert.False(PinVisibility.Shows(Pin(ward: 3), Home));
    }
    [Fact] public void NoWardPinShowsInEveryWard() => Assert.True(PinVisibility.Shows(Pin(), Home with { WardId = 7 }));
    [Fact] public void MinePinOnlyForItsCharacter() {
        Assert.True(PinVisibility.Shows(Pin(owner: PinOwner.Mine), Home));
        Assert.False(PinVisibility.Shows(Pin(owner: PinOwner.Mine), Home with { CharacterHash = "BBBB" }));
        Assert.False(PinVisibility.Shows(Pin(owner: PinOwner.Mine), Home with { CharacterHash = null }));
        Assert.False(PinVisibility.Shows(Pin(owner: PinOwner.Mine, hash: null), Home with { CharacterHash = null }));
    }
    [Fact] public void EveryonePinIgnoresCharacter() => Assert.True(PinVisibility.Shows(Pin(), Home with { CharacterHash = null }));
}

public class CharacterHashTests {
    // Expected values computed outside .NET: Python hashlib.sha256(("Atlas14:" + str(id)).encode()).hexdigest()[:16].upper()
    [Theory]
    [InlineData(1UL, "BDD79BDC8F479CE6")]
    [InlineData(18014398509481984UL, "2F2BBE76622F8230")]
    public void AtlasOwnFormula(ulong contentId, string expected) => Assert.Equal(expected, CharacterHash.Of(contentId));

    // WukLamark's key, used only to match its personal markers at import: hashlib.sha256(str(id).encode())...[:16]
    [Theory]
    [InlineData(1UL, "6B86B273FF34FCE1")]
    [InlineData(18014398509481984UL, "F461866AB3464457")]
    public void WukLamarkFormulaForImportOnly(ulong contentId, string expected) => Assert.Equal(expected, WukLamarkImport.WukLamarkHash(contentId));

    [Fact] public void OwnKeyDiffersFromWukLamarks() => Assert.NotEqual(WukLamarkImport.WukLamarkHash(1), CharacterHash.Of(1));
    [Fact] public void ZeroIsNotLoggedIn() => Assert.Null(CharacterHash.Of(0));
}

public class WukLamarkImportTests {
    // Same shape as real WukLamark 1.2.1.x files (System.Text.Json, enums as numbers); values are made up.
    private const string DefaultId = "00000000-0000-0000-0000-000000000000";
    private const string SharedTemplate = "0e936b37-5899-4c57-a0e3-cc02ebfbffdf";
    private const string PlacesTemplate = "ef2a29ef-1e12-4af9-bfaa-71e621090d83";

    private const ulong Me = 1; // WukLamark hash 6B86B273FF34FCE1
    private const string MyWukHash = "6B86B273FF34FCE1", OtherWukHash = "0123456789ABCDEF";

    private static string Marker(string id, string? template, bool allWorlds = false, int scope = 1, int ward = -1, string hash = OtherWukHash,
        string icon = """{"SourceType":0,"GameIconId":null,"Shape":0,"Color":{"X":1,"Y":0.8,"Z":0,"W":1},"Size":0,"UseShapeColor":true,"VisibilityRadius":0}""") =>
        $$"""
        {"FileVersion":1,"Id":"{{id}}","Name":"Marker","Position":{"X":-229.6,"Y":87.1,"Z":29.0},"TerritoryId":399,
         "WardId":{{ward}},"MapId":213,"WorldId":91,"AppliesToAllWorlds":{{(allWorlds ? "true" : "false")}},
         "CreatedAt":"2026-11-04T07:38:35.7191858+05:30","Notes":"Gpose spot",
         "TemplateId":{{(template == null ? "null" : $"\"{template}\"")}},"Icon":{{icon}},"Scope":{{scope}},
         "CharacterHash":"{{hash}}","IsReadOnly":false}
        """;

    private static string Template(string id, string name, int scope, bool allWorlds) => $$"""
        {"FileVersion":1,"Id":"{{id}}","Name":"{{name}}","GroupId":null,
         "DefaultIcon":{"SourceType":0,"GameIconId":null,"Shape":3,"CustomIconName":null,"Color":{"X":1,"Y":0,"Z":0,"W":1},"Size":0,"UseShapeColor":false,"VisibilityRadius":0},
         "DefaultScope":{{scope}},"DefaultAppliesToAllWorlds":{{(allWorlds ? "true" : "false")}},
         "CreatedAt":"2026-07-02T19:17:50.0885318+05:30","CharacterHash":"0123456789ABCDEF"}
        """;

    private static readonly (string, string)[] Templates = [
        ("shared.json", Template(SharedTemplate, "Shared", 1, false)),
        ("places.json", Template(PlacesTemplate, "Places", 1, true)),
    ];

    [Fact]
    public void TemplatesDecideTheWorldScope() {
        // His real layout: one marker on Default, one on "Shared", one on "Places"; every raw AppliesToAllWorlds false.
        var scan = WukLamarkImport.Scan([
            ("a.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", DefaultId)),
            ("b.json", Marker("2cba9b3c-f8f7-4076-a998-e20dbbc273c1", PlacesTemplate)),
            ("c.json", Marker("93820d7a-4525-465e-a382-296080d22fd0", SharedTemplate)),
        ], Templates, Me);
        Assert.Empty(scan.Skipped);
        Assert.Equal(3, scan.Pins.Count);
        Assert.Equal(1, scan.AllWorlds);
        Assert.Equal(2, scan.ThisWorld);
        Assert.Equal(3, scan.Everyone);
        var places = Assert.Single(scan.Pins, p => p.WorldScope == PinWorldScope.AllWorlds);
        Assert.Equal(PinShape.Diamond, places.Shape); // the template's icon wins over the marker's own
        Assert.Equal(new Vector4(1, 0, 0, 1), places.Colour);
    }

    [Fact]
    public void NoTemplateUsesTheMarkersOwnValues() {
        var scan = WukLamarkImport.Scan([("a.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", null, allWorlds: true, scope: 0, hash: MyWukHash))], Templates, Me);
        var pin = Assert.Single(scan.Pins);
        Assert.Equal(PinWorldScope.AllWorlds, pin.WorldScope);
        Assert.Equal(PinOwner.Mine, pin.Owner);
        Assert.Equal(CharacterHash.Of(Me), pin.OwnerHash); // re-keyed to Atlas14's own owner key
    }

    [Fact]
    public void AnotherCharactersPersonalMarkerIsSkipped() {
        var scan = WukLamarkImport.Scan([("a.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", null, scope: 0))], [], Me);
        Assert.Empty(scan.Pins);
        Assert.Contains("personal to another character", Assert.Single(scan.Skipped));
    }

    [Fact]
    public void LoggedOutImportsSharedOnly() {
        var scan = WukLamarkImport.Scan([
            ("mine.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", null, scope: 0, hash: MyWukHash)),
            ("shared.json", Marker("2cba9b3c-f8f7-4076-a998-e20dbbc273c1", null)),
        ], [], 0);
        Assert.Equal(PinOwner.Everyone, Assert.Single(scan.Pins).Owner);
        Assert.Null(scan.Pins[0].OwnerHash);
    }

    [Fact]
    public void MissingTemplateFileFallsBackToTheMarker() {
        var scan = WukLamarkImport.Scan([("a.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", "11111111-2222-3333-4444-555555555555", allWorlds: true))], [], Me);
        Assert.Equal(PinWorldScope.AllWorlds, Assert.Single(scan.Pins).WorldScope);
    }

    [Fact]
    public void DefaultTemplateIsSharedAndThisWorldUnlessOverridden() {
        var marker = ("a.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", DefaultId, allWorlds: true, scope: 0, hash: MyWukHash));
        var builtIn = Assert.Single(WukLamarkImport.Scan([marker], [], Me).Pins);
        Assert.Equal(PinWorldScope.ThisWorld, builtIn.WorldScope);
        Assert.Equal(PinOwner.Everyone, builtIn.Owner);
        var custom = Assert.Single(WukLamarkImport.Scan([marker], [], Me, Template(DefaultId, "Default", 0, true)).Pins);
        Assert.Equal(PinWorldScope.AllWorlds, custom.WorldScope);
        Assert.Equal(PinOwner.Mine, custom.Owner);
    }

    [Fact]
    public void FieldsCarryOver() {
        var pin = Assert.Single(WukLamarkImport.Scan([("a.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", null, ward: 5,
            icon: """{"SourceType":1,"GameIconId":60453,"Shape":4,"Color":{"X":2,"Y":-1,"Z":0.5,"W":1},"Size":1.5,"UseShapeColor":false,"VisibilityRadius":40}""")
        )], [], Me).Pins);
        Assert.Equal(Guid.Parse("0c03d112-ee7b-43a5-87b4-e4b7798b953a"), pin.Id);
        Assert.Equal((399u, 213u, 91u, (sbyte)5), (pin.TerritoryId, pin.MapId, pin.WorldId, pin.WardId));
        Assert.Equal(new Vector3(-229.6f, 87.1f, 29.0f), pin.Position);
        Assert.Equal("Gpose spot", pin.Note);
        Assert.Equal(60453u, pin.GameIconId);
        Assert.Equal(PinShape.Star, pin.Shape);
        Assert.Equal(new Vector4(1, 0, .5f, 1), pin.Colour); // clamped to 0..1
        Assert.Equal((1.5f, 40f), (pin.Size, pin.ShowWithin));
        Assert.Equal("wuklamark", pin.Source);
    }

    [Fact]
    public void BadFilesAreSkippedNotThrown() {
        var scan = WukLamarkImport.Scan([
            ("broken.json", "{ not json"),
            ("array.json", "[1,2,3]"),
            ("other.json", """{"Name":"not a marker"}"""),
            ("huge.json", new string(' ', WukLamarkImport.MaxFileBytes + 1)),
            ("good.json", Marker("0c03d112-ee7b-43a5-87b4-e4b7798b953a", null)),
        ], [("bad-template.json", "nope")], Me);
        Assert.Single(scan.Pins);
        Assert.Equal(5, scan.Skipped.Count);
    }
}

public class GratisPinImportTests {
    [Fact] public void CountsPlainLists() => Assert.Equal(3, GratisPinImport.CountPins("""{"PinData":{"12":[{},{}],"30":[{}]}}"""));
    [Fact] public void CountsNewtonsoftWrappedLists() =>
        Assert.Equal(2, GratisPinImport.CountPins("""{"PinData":{"$type":"x","12":{"$type":"y","$values":[{},{}]}}}"""));
    [Fact] public void NoPinsKeyIsZero() => Assert.Equal(0, GratisPinImport.CountPins("""{"Version":2}"""));
    [Fact] public void EmptyPinDataIsZero() => Assert.Equal(0, GratisPinImport.CountPins("""{"PinData":{}}"""));
    [Fact] public void GarbageIsMinusOne() => Assert.Equal(-1, GratisPinImport.CountPins("not json"));
}
