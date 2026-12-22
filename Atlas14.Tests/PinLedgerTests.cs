using System;
using System.IO;
using System.Linq;
using Atlas14.Pins;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

/// <summary>The list of pins already imported: a failure to read or write it is said, never hidden or overwritten.</summary>
public sealed class PinLedgerTests : IDisposable {
    private readonly string dir = Path.Combine(Path.GetTempPath(), "atlas14-ledger-" + Guid.NewGuid().ToString("N"));
    private readonly PinFiles files;
    private string LedgerPath => Path.Combine(dir, PinFiles.LedgerName);

    public PinLedgerTests() => files = new PinFiles(dir);
    public void Dispose() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    private PinStore Open() => new(files, () => default, () => new MapDrawingConfig(), () => { }, () => { });
    private static UserPin Pin() => new() { MapId = 213, Title = "Imported", Source = "gratis" };

    [Fact]
    public void AGoodImportHasNoLedgerError() {
        var store = Open();
        var pin = Pin();
        Assert.Equal(1, store.CountNew([pin], out var error));
        Assert.Null(error);
        Assert.Equal(new PinImportResult(1, 0, 0, null), store.Import([pin]));
        Assert.True(store.Delete(store.All.Single()));
        Assert.Equal(new PinImportResult(0, 1, 0, null), Open().Import([pin])); // a deleted pin stays deleted
    }

    [Theory]
    [InlineData("{ damaged")]
    [InlineData("null")]
    [InlineData("")]
    public void AnUnreadableLedgerStopsTheImportAndIsLeftAlone(string text) {
        Directory.CreateDirectory(dir);
        File.WriteAllText(LedgerPath, text);
        var store = Open();
        store.CountNew([Pin()], out var countError);
        var result = store.Import([Pin()]);
        Assert.NotNull(countError);
        Assert.NotNull(result.LedgerError);
        Assert.Equal(0, result.Added);
        Assert.Equal(0, store.Count);
        Assert.Equal(text, File.ReadAllText(LedgerPath));
    }

    [Fact]
    public void ATooLargeLedgerIsUnreadableNotEmpty() {
        Directory.CreateDirectory(dir);
        File.WriteAllText(LedgerPath, new string(' ', 4 * 1024 * 1024) + "[]");
        Assert.False(files.ReadLedger(out _, out var error));
        Assert.NotNull(error);
        Assert.NotNull(Open().Import([Pin()]).LedgerError);
    }

    [Fact]
    public void ALockedLedgerIsUnreadableUntilItIsFree() {
        Assert.True(files.WriteLedger(new[] { "gratis:x" }.ToHashSet(), out _));
        var store = Open();
        using (new FileStream(LedgerPath, FileMode.Open, FileAccess.Read, FileShare.None))
            Assert.NotNull(store.Import([Pin()]).LedgerError);
        Assert.Equal(1, store.Import([Pin()]).Added);
        Assert.True(files.ReadLedger(out var ledger, out _));
        Assert.Contains("gratis:x", ledger);
    }

    [Fact]
    public void AFailedLedgerWriteIsReturnedAndCanBeTriedAgain() {
        var store = Open();
        var pin = Pin();
        Directory.CreateDirectory(LedgerPath + ".tmp"); // the ledger's temporary file cannot be made
        var result = store.Import([pin]);
        Assert.Equal((1, 0), (result.Added, result.Failed));
        Assert.NotNull(result.LedgerError);
        Assert.True(store.LedgerUnsaved);
        // Deleted before the ledger could be saved: this session still knows it was imported.
        Assert.True(store.Delete(store.All.Single()));
        Assert.Equal(0, store.CountNew([pin], out _));
        Assert.NotNull(store.SaveLedger());
        Directory.Delete(LedgerPath + ".tmp");
        Assert.Null(store.SaveLedger());
        Assert.False(store.LedgerUnsaved);
        Assert.Equal(1, Open().Import([pin]).Already);
    }

    [Fact]
    public void StartingANewLedgerKeepsTheOldFile() {
        Directory.CreateDirectory(dir);
        File.WriteAllText(LedgerPath, "{ damaged");
        var store = Open();
        Assert.Null(store.StartNewLedger());
        Assert.Equal("{ damaged", File.ReadAllText(Assert.Single(Directory.GetFiles(dir, PinFiles.LedgerName + ".bad-*"))));
        Assert.Equal(new PinImportResult(1, 0, 0, null), store.Import([Pin()]));
        Assert.Empty(Open().LoadProblems); // the file set aside is not read as a pin
    }
}
