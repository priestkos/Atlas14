using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Atlas14.Rendering;

namespace Atlas14.Pins;

/// <summary>The pins another plugin's files would import, and why some would not.</summary>
public sealed record ImportFound(string Plugin, bool Present, IReadOnlyList<UserPin> Pins, IReadOnlyList<string> Skipped,
    string Summary, string? Truncation = null);

/// <summary>
/// Reads WukLamark's and Gratis's pin files from <c>pluginConfigs</c>, read-only, for the one-time import and for
/// <c>/atlas probe</c>. Pure System.IO: Atlas14.Tests runs it on a temporary folder.
/// </summary>
public static class PinImportSources {
    private const int MaxEntriesPerFolder = 5000;
    private const long MaxGratisBytes = 8 * 1024 * 1024;
    /// <summary>All WukLamark files of one scan together. The scan runs on the UI thread, so it has to stay bounded.</summary>
    private const long MaxTotalBytes = 32 * 1024 * 1024;

    public static ImportFound WukLamark(string configs, ulong contentId, long maxTotalBytes = MaxTotalBytes) =>
        WukLamark(configs, contentId, maxTotalBytes, MaxEntriesPerFolder, null);

    internal static ImportFound WukLamark(string configs, ulong contentId, long maxTotalBytes, int maxEntries,
        Action<FileSystemInfo>? onVisit) {
        var root = new DirectoryInfo(Path.Combine(configs, "WukLamark"));
        if (!root.Exists)
            return new("WukLamark", false, [], [], "WukLamark: no config folder, nothing to import.");
        var skipped = new List<string>();
        // Templates first: a marker whose template was not read would come in with the wrong scope and icon.
        string? truncation = null;
        var templates = ReadAll("templates", "template", out var templateFiles);
        var markerFiles = 0;
        var markers = truncation == null ? ReadAll("markers", "marker", out markerFiles) : [];
        var scan = WukLamarkImport.Scan(markers, templates, contentId,
            ReadDefaultTemplate(new FileInfo(Path.Combine(configs, "WukLamark.json"))));
        var pins = scan.Pins.Select(PinRules.FromWorldPin).Where(PinRecords.Valid).ToList();
        skipped.AddRange(scan.Skipped);
        if (pins.Count < scan.Pins.Count)
            skipped.Add($"{scan.Pins.Count - pins.Count} markers have map data Atlas14 cannot use");
        return new("WukLamark", true, pins, skipped,
            $"WukLamark: {markerFiles} marker files, {templateFiles} template files -> {pins.Count} pins "
            + $"({scan.ThisWorld} this world, {scan.AllWorlds} all worlds; {scan.Everyone} everyone, {scan.Mine} one character), "
            + $"{skipped.Count} skipped." + (truncation == null ? "" : " " + truncation), truncation);

        List<(string Name, string Json)> ReadAll(string folder, string kind, out int found) {
            var files = new List<(string, string)>();
            found = 0;
            var dir = new DirectoryInfo(Path.Combine(root.FullName, folder));
            if (!dir.Exists)
                return files;
            // Count before filtering. One lookahead distinguishes an exact fit from a truncated scan.
            var visited = 0;
            foreach (var entry in dir.EnumerateFileSystemInfos()) {
                onVisit?.Invoke(entry);
                if (++visited > maxEntries || maxTotalBytes <= 0) {
                    Truncate(visited > maxEntries ? "entry" : "byte");
                    break;
                }
                if (entry is not FileInfo file || !file.Extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (file.Length > WukLamarkImport.MaxFileBytes) {
                    found++;
                    skipped.Add($"{kind} {file.Name}: larger than {WukLamarkImport.MaxFileBytes} bytes");
                    continue;
                }
                if (file.Length > maxTotalBytes) {
                    Truncate("byte");
                    break;
                }
                found++;
                maxTotalBytes -= file.Length;
                try {
                    files.Add((file.Name, File.ReadAllText(file.FullName)));
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) {
                    files.Add((file.Name, ""));
                }
            }
            return files;

            void Truncate(string limit) => truncation = $"WukLamark {kind} scan truncated at the {limit} limit."
                + (kind == "template" ? " Markers were not scanned." : "");
        }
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
}
