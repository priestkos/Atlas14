using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Dalamud.Utility;
using Lumina.Data.Files;
using Atlas14.Rendering;

namespace Atlas14.MapRenderer;

// Decoded map layers for one map: the foreground art and the foreground-times-background composite the map shows.
// Composite is null when a background was asked for but its file is missing (the map then counts as unavailable,
// as the old blend path did); it is the foreground itself when there is no background.
internal sealed record MapLayers(int Width, int Height, byte[] Foreground, byte[]? Composite) {
    public MapColourPixels ForegroundPixels => new(Width, Height, Foreground);
    public MapColourPixels CompositePixels => new(Width, Height,
        Composite ?? throw new InvalidOperationException("Map background is missing."));
}

// One decode per map, shared by everything that needs the pixels: the blended texture upload, the colour cache and
// the small-room content scan (main map and aethernet panel alike). Before this each of them decoded the same files
// on its own thread pool task, about 330 MB of short-lived large-object-heap arrays for one layered map with a colour
// preset, which brought full collections forward. A finished result is held only weakly: the arrays stay shared for
// as long as the GC keeps them, and nothing extra is pinned in memory between map changes.
internal static class MapPixelStore {
    private const int KeyLimit = 16;
    private static readonly object gate = new();
    private static readonly Dictionary<string, Entry> entries = [];
    private static readonly HashSet<string> logged = [];
    private static long sequence;

    private sealed class Entry {
        public Task<MapLayers?>? Running;
        public WeakReference<MapLayers>? Done;
        public long Used;
    }

    public static Task<MapLayers?> Get(string foreground, string? background = null) {
        var key = background is null ? foreground : background + "|" + foreground;
        lock (gate) {
            if (!entries.TryGetValue(key, out var entry)) {
                if (entries.Count >= KeyLimit)
                    Evict();
                entries[key] = entry = new Entry();
            }
            entry.Used = ++sequence;
            if (entry.Running is { } running) {
                // A failed decode stays as its finished task, so a missing file is not retried every frame.
                if (!running.IsCompleted || running.Result is not { } finished)
                    return running;
                entry.Running = null;
                entry.Done = new WeakReference<MapLayers>(finished);
                return running;
            }
            if (entry.Done is not null && entry.Done.TryGetTarget(out var held))
                return Task.FromResult<MapLayers?>(held);
            entry.Done = null;
            return entry.Running = Task.Run(() => Decode(key, foreground, background));
        }
    }

    // Lets a failed map be decoded again the next time it is asked for. Key is "background|foreground" or the
    // foreground alone, the same string Get builds.
    public static void Forget(string key) {
        lock (gate) {
            entries.Remove(key);
            logged.Remove(key);
        }
    }

    // Plugin unload: drop every held reference so nothing outlives the plugin's load context.
    public static void Clear() {
        lock (gate) {
            entries.Clear();
            logged.Clear();
        }
    }

    // The colour cache and the content scan call this on their own pool task, so waiting on the shared decode there
    // does not touch the framework thread.
    public static MapLayers Wait(string foreground, string? background = null) =>
        Get(foreground, background).GetAwaiter().GetResult()
        ?? throw new InvalidOperationException($"Cannot load map {foreground}");

    private static void Evict() {
        string? oldest = null;
        var used = long.MaxValue;
        foreach (var pair in entries)
            if (pair.Value.Running is null or { IsCompleted: true } && pair.Value.Used < used) {
                oldest = pair.Key;
                used = pair.Value.Used;
            }
        if (oldest is not null)
            entries.Remove(oldest);
    }

    private static MapLayers? Decode(string key, string foregroundPath, string? backgroundPath) {
        try {
            if (GetTexFile(foregroundPath) is not { } foregroundFile) {
                Warn(key, null, $"Cannot load map {foregroundPath}");
                return null;
            }
            var foreground = new MapLayerPixels(foregroundFile.Header.Width, foregroundFile.Header.Height,
                DecodeRgba(foregroundFile));
            if (!MapLayerBlend.Valid(foreground)) {
                Warn(key, null, $"Map {foregroundPath} decoded to an unexpected size");
                return null;
            }
            if (backgroundPath is null)
                return new MapLayers(foreground.Width, foreground.Height, foreground.Rgba, foreground.Rgba);
            if (GetTexFile(backgroundPath) is not { } backgroundFile) {
                Warn(key, null, "Failed to load map textures");
                return new MapLayers(foreground.Width, foreground.Height, foreground.Rgba, null);
            }
            var background = new MapLayerPixels(backgroundFile.Header.Width, backgroundFile.Header.Height,
                DecodeRgba(backgroundFile));
            var composite = MapLayerBlend.ComposeInto(background, foreground)!;
            return new MapLayers(foreground.Width, foreground.Height, foreground.Rgba, composite.Rgba);
        }
        catch (Exception error) {
            Warn(key, error, "Failed to blend map textures");
            return null;
        }
    }

    private static void Warn(string key, Exception? error, string message) {
        lock (gate)
            if (!logged.Add(key))
                return;
        Service.Log.Warning(error, "[Atlas14] {Message} ({Key})", message, key);
    }

    // BC1 maps go through Atlas14's single-array decoder (byte-identical to Lumina's path); anything else, such as a
    // replaced map in another format, still goes through Lumina and Dalamud.
    internal static byte[] DecodeRgba(TexFile file) {
        var header = file.Header;
        var raw = file.TextureBuffer.RawData;
        if (header.Format == TexFile.TextureFormat.BC1
            && (header.Type & TexFile.Attribute.TextureTypeMask) == TexFile.Attribute.TextureType2D
            && MapTextureDecode.CanDecodeBc1(header.Width, header.Height, raw.Length))
            return MapTextureDecode.Bc1ToRgba(raw, header.Width, header.Height);
        return file.GetRgbaImageData();
    }

    internal static TexFile? GetTexFile(string rawPath) {
        var path = Service.TextureSubstitutionProvider.GetSubstitutedPath(rawPath);
        if (global::System.IO.Path.IsPathRooted(path))
            return Service.DataManager.GameData.GetFileFromDisk<TexFile>(path);
        return Service.DataManager.GetFile<TexFile>(path);
    }
}
