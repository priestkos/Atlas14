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
        PinImportSources.WukLamark(configs, 1); // compiled and warm
        var before = GC.GetAllocatedBytesForCurrentThread();
        var found = PinImportSources.WukLamark(configs, 1);
        var used = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Single(found.Pins);
        Assert.Equal(count + 1, found.Skipped.Count);
        Assert.Contains($"marker big0.json: larger than {WukLamarkImport.MaxFileBytes} bytes", found.Skipped);
        Assert.Contains(found.Skipped, s => s.StartsWith("template bigtemplate.json"));
        Assert.InRange(used, 0, 4 * 1024 * 1024); // the placeholders took 512 KB each
    }

    [Fact]
    public void ReadingStopsAtTheTotalAndSaysHowManyAreLeft() {
        for (var i = 0; i < 10; i++)
            Write("markers", $"m{i}.json", New());
        var each = new FileInfo(Path.Combine(configs, "WukLamark", "markers", "m0.json")).Length;
        var found = PinImportSources.WukLamark(configs, 1, each * 4);
        Assert.Equal(4, found.Pins.Count);
        Assert.Contains("6 more marker files", Assert.Single(found.Skipped));
        Assert.Equal(10, PinImportSources.WukLamark(configs, 1).Pins.Count);
    }

    [Fact]
    public void TemplatesAreReadBeforeMarkersUseUpTheTotal() {
        // Without its template a marker falls back to its own values, so it would come in with the wrong scope.
        var template = Guid.NewGuid();
        Write("templates", "t.json", $$"""{"Id":"{{template}}","DefaultScope":1,"DefaultAppliesToAllWorlds":true}""");
        Write("markers", "m.json", New().Replace("\"Scope\":1", $"\"Scope\":1,\"TemplateId\":\"{template}\""));
        var size = Directory.GetFiles(Path.Combine(configs, "WukLamark"), "*.json", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
        var pin = Assert.Single(PinImportSources.WukLamark(configs, 1, size).Pins);
        Assert.Equal(PinWorldScope.AllWorlds, pin.WorldScope);
        Assert.Empty(PinImportSources.WukLamark(configs, 1, size - 1).Pins);
    }
}
