using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using System.Text.Unicode;
using Atlas14.Data;

namespace Atlas14.Windows;

public enum MappyImportStatus { Ready, NotFound, Unreadable }

public sealed record MappyImportScan(MappyImportStatus Status, ProfileData? Data = null, int Changes = 0,
    int Adjusted = 0, IReadOnlyList<string>? Groups = null);

public static class MappyImport {
    public const int MaxBytes = 256 * 1024, MaxKeys = 128;
    public const string FolderName = "Mappy", FileName = "System.config.json";

    public static Func<string?> ConfigDirectory { get; set; } =
#if ATLAS14_PREVIEW
        () => null;
#else
        () => Service.PluginInterface.ConfigDirectory.FullName;
#endif

    private static readonly (string Group, string[] Keys)[] Allowed = [
        ("behaviour", ["UseLinearZoom", "ShowMiscTooltips", "HideWithGameGui", "HideBetweenAreas", "HideInCombat",
            "KeepOpen", "FollowOnOpen", "FollowPlayer", "ScalePlayerCone", "ShowRadar", "ShowRadarInDuties",
            "EnableShiftDragMove", "LockWindow", "ScaleWithZoom", "CenterOnFlag", "CenterOnGathering", "CenterOnQuest",
            "LockCenterOnMap", "ZoomLocked", "ShowPlayers", "ShowPlayerIcon", "NoFocusOnAppear",
            "SuppressNativeMapOpenSound", "CenterOnOpen", "ZoomSpeed"]),
        ("window and toolbar", ["HideWindowFrame", "HideWindowBackground", "AlwaysShowToolbar", "ShowToolbarOnHover",
            "ShowCoordinateBar", "FadeMode", "FadePercent", "ToolbarFade", "CoordinateBarFade"]),
        ("labels", ["ShowRegionLabel", "ShowMapLabel", "ShowAreaLabel", "ShowSubAreaLabel", "ShowTextLabels",
            "ScaleTextWithZoom", "LargeAreaTextScale", "SmallAreaTextScale"]),
        ("colours", ["RadarColor", "RadarOutlineColor", "AreaColor", "AreaOutlineColor", "PlayerConeColor",
            "PlayerConeOutlineColor", "CoordinateTextColor"]),
        ("icon and cone sizes", ["IconScale", "PlayerIconScale", "ConeSize"]),
    ];

    private static readonly HashSet<string> Quiet = ["ToolbarFade", "CoordinateBarFade"];
    private static readonly HashSet<string> Colours = new(Allowed.First(g => g.Group == "colours").Keys);

    private static readonly HashSet<string> AllowedSet = new(Allowed.SelectMany(g => g.Keys));

    public static IEnumerable<string> AllowedKeys => AllowedSet;

    public static string? SourcePath() {
        try {
            var own = ConfigDirectory();
            if (string.IsNullOrWhiteSpace(own))
                return null;
            var parent = Directory.GetParent(Path.TrimEndingDirectorySeparator(own));
            return parent == null ? null : Path.Combine(parent.FullName, FolderName, FileName);
        }
        catch (Exception) {
            return null;
        }
    }

    public static MappyImportScan Scan(SystemConfig config) {
        try {
            var path = SourcePath();
            if (path == null || !File.Exists(path))
                return new(MappyImportStatus.NotFound);
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > MaxBytes)
                return new(MappyImportStatus.Unreadable);
            var buffer = new byte[MaxBytes + 1];
            var total = 0;
            int read;
            while (total < buffer.Length && (read = stream.Read(buffer, total, buffer.Length - total)) > 0)
                total += read;
            return total > MaxBytes ? new(MappyImportStatus.Unreadable) : Parse(buffer.AsSpan(0, total), config);
        }
        catch (Exception) {
            return new(MappyImportStatus.Unreadable);
        }
    }

    public static MappyImportScan Parse(ReadOnlySpan<byte> bytes, SystemConfig config) {
        try {
            if (bytes.Length > MaxBytes)
                return new(MappyImportStatus.Unreadable);
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
                bytes = bytes[3..];
            if (!Utf8.IsValid(bytes))
                return new(MappyImportStatus.Unreadable);
            using var document = JsonDocument.Parse(bytes.ToArray(), new JsonDocumentOptions { MaxDepth = 4 });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return new(MappyImportStatus.Unreadable);
            var entries = ProfileCodec.Portable.ToDictionary(e => e.Path);
            var defaults = new SystemConfig();
            var values = new Dictionary<string, JsonElement>();
            var clamped = new HashSet<string>();
            var seen = new HashSet<string>();
            var inspected = 0;
            foreach (var property in document.RootElement.EnumerateObject()) {
                if (++inspected > MaxKeys)
                    return new(MappyImportStatus.Unreadable);
                if (!AllowedSet.Contains(property.Name) || !entries.TryGetValue(property.Name, out var entry))
                    continue;
                if (!seen.Add(property.Name))
                    return new(MappyImportStatus.Unreadable);
                var element = property.Value;
                if (Colours.Contains(property.Name) && !TryColour(element, out element))
                    continue;
                if (!ProfileCodec.TryRead(entry, entry.Value(defaults), element, out var value))
                    continue;
                values[property.Name] = element.Clone();
                if (WasClamped(element, value))
                    clamped.Add(property.Name);
            }
            if (values.Count == 0)
                return new(MappyImportStatus.Unreadable);
            var data = new ProfileData("Mappy import", values);
            var changed = new List<string>();
            ProfileCodec.Merge(config, data, false, changed);
            var visible = changed.Where(p => !Quiet.Contains(p)).ToList();
            var groups = Allowed.Where(g => g.Keys.Any(visible.Contains)).Select(g => g.Group).ToArray();
            return new(MappyImportStatus.Ready, data, visible.Count, visible.Count(clamped.Contains), groups);
        }
        catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException
            or FormatException or OverflowException) {
            return new(MappyImportStatus.Unreadable);
        }
    }

    public static int Apply(SystemConfig config, ProfileData data) {
        var changed = new List<string>();
        ProfileCodec.Merge(config, data, false, changed);
        var visible = changed.Count(p => !Quiet.Contains(p));
        if (visible == 0)
            return 0;
        var before = ProfileCodec.Encode("Before Mappy import", ProfileCodec.Capture(config));
        ProfileCodec.Merge(config, data);
        config.ProfileOptions.Undo = before;
        return visible;
    }

    private static bool TryColour(JsonElement element, out JsonElement array) {
        array = element;
        if (element.ValueKind == JsonValueKind.Array)
            return true;
        if (element.ValueKind != JsonValueKind.Object)
            return false;
        var parts = new float[4];
        var found = 0;
        foreach (var property in element.EnumerateObject()) {
            var at = property.Name switch { "X" => 0, "Y" => 1, "Z" => 2, "W" => 3, _ => -1 };
            if (at < 0 || property.Value.ValueKind != JsonValueKind.Number
                || !property.Value.TryGetSingle(out parts[at]) || !float.IsFinite(parts[at]))
                return false;
            if ((found & 1 << at) != 0)
                return false;
            found |= 1 << at;
        }
        if (found != 15)
            return false;
        array = JsonSerializer.SerializeToElement(parts);
        return true;
    }

    private static bool WasClamped(JsonElement raw, object value) => value switch {
        float f => raw.TryGetSingle(out var r) && r != f,
        int i => raw.TryGetInt32(out var r) && r != i,
        Enum e => raw.TryGetInt32(out var r) && r != Convert.ToInt32(e),
        Vector4 v => raw.ValueKind == JsonValueKind.Array && raw.EnumerateArray().Select(x => x.GetSingle()).ToArray()
            is { Length: 4 } c && (c[0] != v.X || c[1] != v.Y || c[2] != v.Z || c[3] != v.W),
        _ => false,
    };
}
