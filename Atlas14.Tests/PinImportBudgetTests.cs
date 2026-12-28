using System;
using System.IO;
using System.Linq;
using Atlas14.Pins;
using Xunit;

namespace Atlas14.Tests;

public sealed class PinImportBudgetTests : IDisposable {
    private const string Marker = """
        {"Id":"ID","Name":"Spot","Position":{"X":1,"Y":2,"Z":3},"TerritoryId":399,"MapId":213,"WorldId":91,"Scope":1}
        """;
    private readonly string configs = Path.Combine(Path.GetTempPath(), "atlas14-budget-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(configs)) Directory.Delete(configs, true); }

    private void Write(string folder, string name, string text) {
        var dir = Path.Combine(configs, "WukLamark", folder);
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, name), text);
    }
    private static string New() => Marker.Replace("ID", Guid.NewGuid().ToString());

    [Fact]
    public void OversizedFilesAreSkippedByNameWithoutBeingHeldInMemory() {
        const int count = 100;
        for (var i = 0; i < count; i++)
            Write("markers", $"big{i}.json", new string(' ', WukLamarkImport.MaxFileBytes + 1));
        Write("templates", "bigtemplate.json", new string(' ', WukLamarkImport.MaxFileBytes + 1));
        Write("markers", "good.json", New());
        Write("markers", "ignore.txt", New());
        PinImportSources.WukLamark(configs, 1); // compiled and warm
        var before = GC.GetAllocatedBytesForCurrentThread();
        var visits = 0;
        var found = PinImportSources.WukLamark(configs, 1, 10000, count + 2, _ => visits++);
        var used = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(count + 3, visits);
        Assert.Null(found.Truncation);
        Assert.Single(found.Pins);
        Assert.Equal(count + 1, found.Skipped.Count);
        Assert.Contains($"marker big0.json: larger than {WukLamarkImport.MaxFileBytes} bytes", found.Skipped);
        Assert.Contains(found.Skipped, s => s.StartsWith("template bigtemplate.json"));
        Assert.InRange(used, 0, 4 * 1024 * 1024); // the placeholders took 512 KB each
    }

    [Fact]
    public void ReadingStopsAtTheTotalAndReportsTruncation() {
        for (var i = 0; i < 10; i++)
            Write("markers", $"m{i}.json", New());
        var each = new FileInfo(Path.Combine(configs, "WukLamark", "markers", "m0.json")).Length;
        var visits = 0;
        var found = PinImportSources.WukLamark(configs, 1, each * 4, 100, _ => visits++);
        Assert.Equal(5, visits);
        Assert.Equal(4, found.Pins.Count);
        Assert.Contains("truncated", found.Summary);
        Assert.Empty(found.Skipped);
        Assert.Equal(10, PinImportSources.WukLamark(configs, 1).Pins.Count);
    }

    [Theory]
    [InlineData(1, 1, false)]
    [InlineData(3, 3, false)]
    [InlineData(12, 4, true)]
    public void OnlyOneLookaheadBeyondTheEntryLimit(int count, int expectedVisits, bool truncated) {
        for (var i = 0; i < count; i++)
            Write("markers", $"m{i}.JSON", New());
        var visits = 0;
        var found = PinImportSources.WukLamark(configs, 1, 10000, 3, _ => visits++);
        Assert.Equal(expectedVisits, visits);
        Assert.Equal(Math.Min(count, 3), found.Pins.Count);
        Assert.Equal(truncated, found.Truncation != null);
        Assert.Equal(truncated, found.Summary.Contains("truncated"));
    }

    [Theory]
    [InlineData("directory")]
    [InlineData("nonmatching")]
    [InlineData("oversized")]
    [InlineData("invalid")]
    public void SkipsAndNonmatchingEntriesSpendVisits(string kind) {
        for (var i = 0; i < 9; i++) {
            if (kind == "directory")
                Directory.CreateDirectory(Path.Combine(configs, "WukLamark", "markers", $"dir{i}.json"));
            else
                Write("markers", kind == "nonmatching" ? $"m{i}.txt" : $"m{i}.json",
                    kind == "oversized" ? new string(' ', WukLamarkImport.MaxFileBytes + 1) : "{}");
        }
        var visits = 0;
        var found = PinImportSources.WukLamark(configs, 1, 10000, 3, _ => visits++);
        Assert.Equal(4, visits);
        Assert.Empty(found.Pins);
        Assert.Equal(kind is "oversized" or "invalid" ? 3 : 0, found.Skipped.Count);
        Assert.Contains("marker scan truncated", found.Truncation);
    }

    [Theory]
    [InlineData(10000, 2, 3)]
    [InlineData(200, 10, 1)]
    public void TruncatedTemplatesPreventMarkerVisitsEvenWhenTheMarkerWouldFit(int bytes, int limit, int expected) {
        for (var i = 0; i < 8; i++)
            Write("templates", $"t{i}.json", $$"""{"Id":"{{Guid.NewGuid()}}","DefaultScope":1}""".PadRight(201));
        Write("markers", "good.json", New());
        var visits = 0;
        var found = PinImportSources.WukLamark(configs, 1, bytes, limit, entry => {
            Assert.Equal("templates", Path.GetFileName(Path.GetDirectoryName(entry.FullName)));
            visits++;
        });
        Assert.Equal(expected, visits);
        Assert.Empty(found.Pins);
        Assert.Contains("template scan truncated", found.Truncation);
        Assert.Contains("Markers were not scanned", found.Summary);
    }

    [Fact]
    public void TemplatesAreReadBeforeMarkersUseUpTheTotal() {
        // Without its template a marker falls back to its own values, so it would come in with the wrong scope.
        var template = Guid.NewGuid();
        Write("templates", "t.json", $$"""{"Id":"{{template}}","DefaultScope":1,"DefaultAppliesToAllWorlds":true}""");
        Write("markers", "m.json", New().Replace("\"Scope\":1", $"\"Scope\":1,\"TemplateId\":\"{template}\""));
        var size = Directory.GetFiles(Path.Combine(configs, "WukLamark"), "*.json", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
        var visits = 0;
        var exact = PinImportSources.WukLamark(configs, 1, size, 1, _ => visits++);
        Assert.Equal(2, visits);
        Assert.Null(exact.Truncation);
        var pin = Assert.Single(exact.Pins);
        Assert.Equal(PinWorldScope.AllWorlds, pin.WorldScope);
        Assert.Empty(PinImportSources.WukLamark(configs, 1, size - 1).Pins);
    }
}
