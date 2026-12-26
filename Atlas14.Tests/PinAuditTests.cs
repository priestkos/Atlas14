using Atlas14.Pins;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public sealed class PinAuditTests : IDisposable {
    private readonly string root = Path.Combine(Path.GetTempPath(), "atlas-pin-audit-" + Guid.NewGuid());
    private PinFiles Files => new(Path.Combine(root, "pins"));
    private PinStore Open() => new(Files, () => default, () => new MapDrawingConfig(), () => { }, () => { });
    public void Dispose() { if (Directory.Exists(root)) Directory.Delete(root, true); }

    [Fact]
    public void AnotherCharactersPinDoesNotBlockSavingTheSameLocation() {
        var store = Open();
        var mine = new UserPin { MapId = 213, Owner = PinOwner.Mine, OwnerHash = CharacterHash.Of(1) };
        Assert.Equal(PinChange.Saved, store.Put(mine));
        var other = mine with { Id = Guid.NewGuid(), OwnerHash = CharacterHash.Of(2) };
        Assert.False(store.Contains(other));
        Assert.Equal(PinChange.Saved, store.Put(other));
        Assert.Equal(PinChange.Duplicate, store.Put(other with { Id = Guid.NewGuid() }));
    }

    [Fact]
    public void ImportNeverReplacesAnUnreadablePin() {
        var pin = new UserPin { MapId = 213, Source = "gratis" };
        Directory.CreateDirectory(Files.Directory);
        File.WriteAllText(Files.PathOf(pin.Id), "damaged");
        var store = Open();
        Assert.Single(store.LoadProblems);
        Assert.Equal(1, store.Import([pin]).Failed);
        Assert.Equal("damaged", File.ReadAllText(Files.PathOf(pin.Id)));
        File.Delete(Files.PathOf(pin.Id));
        Assert.Equal(1, Open().Import([pin]).Added);
    }

    [Fact]
    public void EmptyFileIdCannotCreateAnUndeletablePin() {
        Directory.CreateDirectory(Files.Directory);
        File.WriteAllText(Files.PathOf(Guid.Empty), """{"Id":"00000000-0000-0000-0000-000000000000","MapId":213}""");
        var store = Open();
        Assert.Empty(store.All);
        Assert.Single(store.LoadProblems);
    }

    private const string Marker = """
        {"TerritoryId":399,"MapId":213,"WorldId":91,"Scope":1,"Position":{"X":1,"Z":3},"CreatedAt":42}
        """;

    [Fact]
    public void BadOptionalTimestampDoesNotAbortScan() =>
        Assert.Single(WukLamarkImport.Scan([("a.json", Marker)], [], 1).Pins);

    [Fact]
    public void NonObjectSettingsDoNotAbortScan() {
        Directory.CreateDirectory(Path.Combine(root, "WukLamark"));
        File.WriteAllText(Path.Combine(root, "WukLamark.json"), "[]");
        Assert.Empty(PinImportSources.WukLamark(root, 1).Pins);
    }

    [Fact]
    public void InvalidPositionIsNotInventedAtZero() {
        var bad = Marker.Replace("\"X\":1", "\"X\":null").Replace("42", "\"unknown\"");
        var scan = WukLamarkImport.Scan([("bad.json", bad)], [], 1);
        Assert.Empty(scan.Pins);
        Assert.Single(scan.Skipped);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADeletedLegacyPinWithoutAnIdStaysDeleted(bool gratis) {
        UserPin Read() => gratis
            ? Assert.Single(GratisPinImport.ReadPins("""{"PinData":{"213":[{"X":1,"Y":3}]}}""", [])!)
            : PinRules.FromWorldPin(Assert.Single(WukLamarkImport.Scan(
                [("a.json", Marker.Replace("42", "\"unknown\""))], [], 1).Pins));
        var store = Open();
        Assert.Equal(1, store.Import([Read()]).Added);
        Assert.True(store.Delete(Assert.Single(store.All)));
        Assert.Equal(0, Open().Import([Read()]).Added);
    }

    [Fact]
    public void NativeShareKeepsTheDisplayedColourButNoPrivateScope() {
        var pin = new UserPin { MapId = 213, Tint = 0xff8800ff, WorldScope = PinWorldScope.ThisWorld,
            WorldId = 91, Owner = PinOwner.Mine, OwnerHash = CharacterHash.Of(1), Source = "wuklamark" };
        var code = PinShareCode.Encode(pin);
        Assert.StartsWith("atlas-pin:", code);
        Assert.True(PinShareCode.TryDecode(code, out var copy));
        Assert.NotNull(copy);
        Assert.Equal(pin.Tint, copy.Tint);
        Assert.Equal((PinOwner.Everyone, PinWorldScope.AllWorlds, 0u, "atlas"),
            (copy.Owner, copy.WorldScope, copy.WorldId, copy.Source));
        Assert.Null(copy.OwnerHash);
        Assert.NotEqual(pin.Id, copy.Id);
    }

    [Fact]
    public void ReformattingLegacyConfigDoesNotCreateANewPin() {
        var a = Assert.Single(GratisPinImport.ReadPins("""{"PinData":{"213":[{"X":1,"Y":3}]}}""", [])!);
        var b = Assert.Single(GratisPinImport.ReadPins("""{"PinData":{"213":[{ "Y":3, "X":1.0 }]}}""", [])!);
        Assert.Equal(a.Id, b.Id);
    }
}
