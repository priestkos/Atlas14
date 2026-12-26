using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Atlas14.Rendering;

namespace Atlas14.Pins;

/// <summary>The pins another plugin's files would import, and why some would not.</summary>
public sealed record ImportFound(string Plugin, bool Present, IReadOnlyList<UserPin> Pins, IReadOnlyList<string> Skipped,
    string Summary);

/// <summary>
/// Reads WukLamark's and Gratis's pin files from <c>pluginConfigs</c>, read-only, for the one-time import and for
/// <c>/atlas probe</c>. Pure System.IO: Atlas14.Tests runs it on a temporary folder.
/// </summary>
public static class PinImportSources {
    private const int MaxFiles = 5000;
    private const long MaxGratisBytes = 8 * 1024 * 1024;
    /// <summary>All WukLamark files of one scan together. The scan runs on the UI thread, so it has to stay bounded.</summary>
    private const long MaxTotalBytes = 32 * 1024 * 1024;

    public static ImportFound WukLamark(string configs, ulong contentId, long maxTotalBytes = MaxTotalBytes) {
        var root = new DirectoryInfo(Path.Combine(configs, "WukLamark"));
        if (!root.Exists)
            return new("WukLamark", false, [], [], "WukLamark: no config folder, nothing to import.");
        var skipped = new List<string>();
        // Templates first: a marker whose template was not read would come in with the wrong scope and icon.
        var templates = ReadAll(new DirectoryInfo(Path.Combine(root.FullName, "templates")), "template", ref maxTotalBytes,
            skipped, out var templateFiles);
        var markers = ReadAll(new DirectoryInfo(Path.Combine(root.FullName, "markers")), "marker", ref maxTotalBytes,
            skipped, out var markerFiles);
        var scan = WukLamarkImport.Scan(markers, templates, contentId,
            ReadDefaultTemplate(new FileInfo(Path.Combine(configs, "WukLamark.json"))));
        var pins = scan.Pins.Select(PinRules.FromWorldPin).Where(PinRecords.Valid).ToList();
        skipped.AddRange(scan.Skipped);
        if (pins.Count < scan.Pins.Count)
            skipped.Add($"{scan.Pins.Count - pins.Count} markers have map data Atlas14 cannot use");
        return new("WukLamark", true, pins, skipped,
            $"WukLamark: {markerFiles} marker files, {templateFiles} template files -> {pins.Count} pins "
            + $"({scan.ThisWorld} this world, {scan.AllWorlds} all worlds; {scan.Everyone} everyone, {scan.Mine} one character), "
            + $"{skipped.Count} skipped.");
    }

    public static ImportFound Gratis(string configs) {
        var file = new FileInfo(Path.Combine(configs, "Gratis", "System.config.json"));
        if (!file.Exists)
            return new("Gratis", false, [], [], "Gratis: no settings file, nothing to import.");
        if (file.Length > MaxGratisBytes)
            return new("Gratis", true, [], [], "Gratis: settings file is larger than 8 MB, not read.");
        try {
            var skipped = new List<string>();
            var pins = GratisPinImport.ReadPins(File.ReadAllText(file.FullName), skipped);
            return pins == null
                ? new("Gratis", true, [], [], "Gratis: settings file is not readable.")
                : new("Gratis", true, pins, skipped,
                    $"Gratis: {pins.Count} saved pins (no world, so they become All worlds pins), {skipped.Count} skipped.");
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
            return new("Gratis", true, [], [], $"Gratis: settings file could not be read ({error.GetType().Name}).");
        }
    }

    /// <summary>WukLamark's own config (Newtonsoft) holds a user-edited Default template under DefaultTemplate.</summary>
    private static string? ReadDefaultTemplate(FileInfo file) {
        if (!file.Exists || file.Length > WukLamarkImport.MaxFileBytes)
            return null;
        try {
            using var doc = JsonDocument.Parse(File.ReadAllText(file.FullName));
            return doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("DefaultTemplate", out var t)
                ? t.GetRawText() : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException) {
            return null;
        }
    }

    /// <summary>
    /// The folder's files, as long as they fit in <paramref name="budget"/> (bytes, shared by all the folders of one
    /// scan). A file that is too large, and the files after the budget or the file limit, are only listed as skipped.
    /// </summary>
    private static List<(string Name, string Json)> ReadAll(DirectoryInfo dir, string kind, ref long budget,
        List<string> skipped, out int found) {
        var files = new List<(string, string)>();
        found = 0;
        if (!dir.Exists)
            return files;
        var left = 0;
        foreach (var file in dir.EnumerateFiles("*.json")) {
            if (left > 0 || found == MaxFiles) {
                left++;
                continue;
            }
            if (file.Length > WukLamarkImport.MaxFileBytes) {
                found++;
                skipped.Add($"{kind} {file.Name}: larger than {WukLamarkImport.MaxFileBytes} bytes");
                continue;
            }
            if (file.Length > budget) {
                left++;
                continue;
            }
            found++;
            budget -= file.Length;
            try {
                files.Add((file.Name, File.ReadAllText(file.FullName)));
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
                files.Add((file.Name, ""));
            }
        }
        if (left > 0)
            skipped.Add($"{left} more {kind} files: over the limit for one import");
        return files;
    }
}
