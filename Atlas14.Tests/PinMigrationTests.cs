using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atlas14.Pins;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

/// <summary>Moving pins out of the settings file: nothing leaves it before it is safely in a pin file.</summary>
public sealed class PinMigrationTests : IDisposable {
    private readonly string dir = Path.Combine(Path.GetTempPath(), "atlas14-migrate-" + Guid.NewGuid().ToString("N"));
    private readonly PinFiles files;
    private readonly List<string> reports = [];
    private MapDrawingConfig config = new();
    private long now = 1_000_000;
    private int saves;

    public PinMigrationTests() => files = new PinFiles(dir);
    public void Dispose() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    private PinStore Open() => new(files, () => new PinPlace(399, 91, -1, null), () => config, () => saves++, () => { },
        clock: () => now, report: reports.Add);
    private static UserPin Pin(uint map, string title = "Old pin") => new() { MapId = map, X = map, Y = 1, Title = title };
    private void Old(params UserPin[] pins) =>
        config.PinData = pins.GroupBy(p => p.MapId).ToDictionary(g => g.Key, g => g.ToList());
    private List<UserPin> OnDisk() => files.Load([]);
    /// <summary>A folder where the pin file should go: the write fails until it is removed.</summary>
    private void Block(UserPin pin) => Directory.CreateDirectory(files.PathOf(pin.Id));
    private void Unblock(UserPin pin) => Directory.Delete(files.PathOf(pin.Id));

    [Fact]
    public void GoodPinsMoveAndTheSettingsCopyIsEmptied() {
        Old(Pin(213), Pin(214));
        var store = Open();
        Assert.Equal(2, store.Count);
        Assert.Equal(2, OnDisk().Count);
        Assert.Empty(config.PinData);
        Assert.Equal(1, saves);
        Assert.Null(store.MigrationProblem);
    }

    [Fact]
    public void MoreThan2048MapsLoseNothing() {
        // 2,055 maps with an unusable pin each (cheap: no write), then 5 good ones past the old cut-off
        Old(Enumerable.Range(1, 2060).Select(i => Pin((uint)i) with { Colour = i <= 2055 ? 99 : 0 }).ToArray());
        Open();
        Assert.Equal(5, OnDisk().Count);
        Assert.Equal(2055, config.PinData.Values.Sum(l => l.Count));
    }

    [Fact]
    public void RejectedPinsStayInTheSettingsFileAndAreReportedOnce() {
        var bad = Pin(213) with { Colour = 99 };
        var good = Pin(213, "Good");
        Old(bad, good);
        var store = Open();
        for (var i = 0; i < 50; i++) { now += 60_000; store.ForMap(213); }
        Assert.Equal(good.Id, Assert.Single(OnDisk()).Id);
        Assert.Equal(bad, Assert.Single(Assert.Single(config.PinData).Value));
        Assert.Single(reports);
        Assert.NotNull(store.MigrationProblem);
        Assert.Equal(1, saves);
    }

    [Fact]
    public void AFailedWriteIsTriedAgainAfterADelayNotEveryFrame() {
        var stuck = Pin(213, "Stuck");
        Old(stuck);
        Block(stuck);
        var store = Open();
        Assert.Equal(stuck, Assert.Single(config.PinData[213]));
        Unblock(stuck);
        for (var i = 0; i < 100; i++) store.ForMap(213); // same moment: no second attempt
        Assert.Empty(OnDisk());
        now += 10_000;
        Assert.Equal(stuck.Id, Assert.Single(store.ForMap(213)).Id);
        Assert.Equal(stuck.Id, Assert.Single(OnDisk()).Id);
        Assert.Empty(config.PinData);
        Assert.Null(store.MigrationProblem);
    }

    [Fact]
    public void OnlyThePinThatFailedStaysBehind() {
        UserPin good = Pin(213, "Good"), stuck = Pin(213, "Stuck"), other = Pin(214, "Other");
        Old(good, stuck, other);
        Block(stuck);
        Open();
        Assert.Equal(new[] { good.Id, other.Id }.Order(), OnDisk().Select(p => p.Id).Order());
        Assert.Equal(stuck, Assert.Single(Assert.Single(config.PinData).Value));
    }

    [Fact]
    public void ARunThatStoppedBeforeTheSettingsWereSavedMakesNoDuplicates() {
        // An old pin saved without an id gets a new random id every time the settings are read.
        var old = Pin(213, "No id");
        Old(old);
        Open();
        config = new MapDrawingConfig();
        Old(old with { Id = Guid.NewGuid() }); // the settings file as it still is on disk
        var store = Open();
        Assert.Single(OnDisk());
        Assert.Equal(1, store.Count);
        Assert.Empty(config.PinData);
    }

    [Fact]
    public void TwoDifferentOldPinsWithOneIdAreBothKept() {
        var first = Pin(213, "First");
        var second = Pin(214, "Second") with { Id = first.Id };
        Old(first, second);
        Open();
        var kept = OnDisk().Concat(config.PinData.Values.SelectMany(l => l)).Select(p => p.Title).Order();
        Assert.Equal(["First", "Second"], kept);
    }

    [Fact]
    public void AnEditedPinIsNotOverwrittenByItsOldCopy() {
        var old = Pin(213, "Before");
        Assert.True(files.Save(old with { Title = "After" }, out _));
        Old(old);
        Open();
        Assert.Equal("After", Assert.Single(OnDisk()).Title);
    }

    [Fact]
    public void APinFileThatCannotBeReadIsNotOverwritten() {
        var old = Pin(213);
        Directory.CreateDirectory(dir);
        File.WriteAllText(files.PathOf(old.Id), "{ damaged");
        Old(old);
        Open();
        Assert.Equal("{ damaged", File.ReadAllText(files.PathOf(old.Id)));
        Assert.Equal(old, Assert.Single(config.PinData[213]));
    }

    [Fact]
    public void ALongMoveIsSpreadOverSeveralCallsAndSavedOnceAtTheEnd() {
        Old(Enumerable.Range(1, 40).Select(i => Pin((uint)i)).ToArray());
        var store = new PinStore(files, () => default, () => config, () => saves++, () => { },
            clock: () => now += 20, report: reports.Add);
        Assert.InRange(store.Count, 1, 39);
        Assert.Equal(40, store.Count + config.PinData.Values.Sum(l => l.Count));
        for (var i = 0; i < 40; i++) store.ForMap(1);
        Assert.Equal(40, OnDisk().Count);
        Assert.Empty(config.PinData);
        Assert.Equal(1, saves);
        Assert.Empty(reports);
    }
}
