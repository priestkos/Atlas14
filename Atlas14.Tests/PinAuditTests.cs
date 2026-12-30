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
    public void SaveNeverReplacesAnUnreadablePin() {
        var pin = new UserPin { MapId = 213, Source = "gratis" };
        Directory.CreateDirectory(Files.Directory);
        File.WriteAllText(Files.PathOf(pin.Id), "damaged");
        var store = Open();
        Assert.Single(store.LoadProblems);
        Assert.Equal(PinChange.WriteFailed, store.Put(pin));
        Assert.Equal("damaged", File.ReadAllText(Files.PathOf(pin.Id)));
        File.Delete(Files.PathOf(pin.Id));
        Assert.Equal(PinChange.Saved, Open().Put(pin));
    }

    [Fact]
    public void EmptyFileIdCannotCreateAnUndeletablePin() {
        Directory.CreateDirectory(Files.Directory);
        File.WriteAllText(Files.PathOf(Guid.Empty), """{"Id":"00000000-0000-0000-0000-000000000000","MapId":213}""");
        var store = Open();
        Assert.Empty(store.All);
        Assert.Single(store.LoadProblems);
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
}
