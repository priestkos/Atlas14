using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Atlas14.Rendering;

namespace Atlas14.Pins;

/// <summary>
/// Atlas14's pin storage: one JSON file per pin in <c>pluginConfigs\Atlas14\pins\</c>, outside the settings profiles,
/// so switching or undoing a profile never touches pins. A write goes to a temporary file and then replaces the pin
/// file, so a crash mid-write leaves the old pin. Pure System.IO: Atlas14.Tests runs it on a temporary folder.
/// </summary>
public sealed class PinFiles(string directory) {
    /// <summary>Sanity ceiling against a runaway folder, not a pin limit you meet in normal use.</summary>
    public const int MaxPins = 20000;
    public const int MaxFileBytes = 64 * 1024;
    public const string LedgerName = "imported.json";
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public string Directory { get; } = directory;

    public List<UserPin> Load(List<string> problems) {
        var pins = new List<UserPin>();
        if (!global::System.IO.Directory.Exists(Directory))
            return pins;
        var ids = new HashSet<Guid>();
        foreach (var path in global::System.IO.Directory.EnumerateFiles(Directory, "*.json").Take(MaxPins + 1)) {
            var name = Path.GetFileNameWithoutExtension(path);
            if (Path.GetFileName(path) == LedgerName)
                continue;
            if (pins.Count == MaxPins) {
                problems.Add($"more than {MaxPins} pin files; the rest were not loaded");
                break;
            }
            try {
                if (new FileInfo(path).Length > MaxFileBytes) {
                    problems.Add(name + ": file too large");
                    continue;
                }
                var pin = JsonSerializer.Deserialize<UserPin>(File.ReadAllText(path), Options);
                if (pin == null || !Guid.TryParseExact(name, "N", out var id) || id == Guid.Empty || pin.Id != id) {
                    problems.Add(name + ": not a pin file");
                    continue;
                }
                pin = PinRecords.Sanitize(pin);
                if (!PinRecords.Valid(pin) || !ids.Add(pin.Id)) {
                    problems.Add(name + ": invalid pin");
                    continue;
                }
                pins.Add(pin);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException
                or NotSupportedException) {
                problems.Add($"{name}: {error.GetType().Name}");
            }
        }
        return pins;
    }

    public string PathOf(Guid id) => Path.Combine(Directory, id.ToString("N") + ".json");

    /// <summary>A pin file with this id exists, whether or not it could be read.</summary>
    public bool Exists(Guid id) => File.Exists(PathOf(id));

    /// <param name="flush">Also wait until the disk has the data: for a pin whose only other copy is about to go.</param>
    public bool Save(UserPin pin, out string? error, bool flush = false, bool overwrite = true) =>
        Write(PathOf(pin.Id), JsonSerializer.Serialize(pin, Options), out error, flush, overwrite);

    public bool Delete(Guid id, out string? error) {
        error = null;
        try {
            var path = PathOf(id);
            if (File.Exists(path))
                File.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            error = e.GetType().Name;
            return false;
        }
    }

    /// <summary>
    /// Ledger of pins already imported once ("source:id"), so an import never brings back a deleted pin. No file means
    /// nothing was imported yet. False when the file is there but cannot be read: that is not an empty ledger.
    /// </summary>
    public bool ReadLedger(out HashSet<string> ledger, out string? error) {
        ledger = [];
        error = null;
        try {
            var path = Path.Combine(Directory, LedgerName);
            if (!File.Exists(path))
                return true;
            if (new FileInfo(path).Length > 4 * 1024 * 1024)
                error = "file too large";
            else if (JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(path)) is { } read)
                ledger = read;
            else
                error = "no list in the file";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) {
            error = e.GetType().Name;
        }
        return error == null;
    }

    /// <summary>Renames the ledger to <c>imported.json.bad-(time)</c>, so the next import starts a new one.</summary>
    public bool SetLedgerAside(out string? error) {
        error = null;
        try {
            var path = Path.Combine(Directory, LedgerName);
            if (File.Exists(path))
                File.Move(path, $"{path}.bad-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}");
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            error = e.GetType().Name;
            return false;
        }
    }

    public bool WriteLedger(ISet<string> ledger, out string? error) =>
        Write(Path.Combine(Directory, LedgerName), JsonSerializer.Serialize(ledger.OrderBy(k => k, StringComparer.Ordinal), Options), out error);

    private bool Write(string path, string text, out string? error, bool flush = false, bool overwrite = true) {
        error = null;
        var temp = path + ".tmp";
        try {
            global::System.IO.Directory.CreateDirectory(Directory);
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None)) {
                stream.Write(global::System.Text.Encoding.UTF8.GetBytes(text));
                stream.Flush(flush);
            }
            File.Move(temp, path, overwrite);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            error = e.GetType().Name;
            try { File.Delete(temp); } catch (Exception) { /* best effort */ }
            return false;
        }
    }
}
