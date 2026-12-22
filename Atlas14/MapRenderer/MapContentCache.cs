using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Atlas14.Rendering;

namespace Atlas14.MapRenderer;

internal sealed class MapContentCache : IDisposable {
    private readonly Dictionary<(uint Map, string Path), Task<MapContentBounds?>> entries = [];
    private bool disposed;
    public MapContentBounds? Get(uint map, string path, Func<MapColourPixels> load) {
        if (disposed)
            return null;
        var key = (map, path);
        if (!entries.TryGetValue(key, out var work)) {
            if (entries.Values.Count(task => !task.IsCompleted) >= 2)
                return null;
            if (entries.Count >= 32)
                entries.Remove(entries.First(pair => pair.Value.IsCompleted).Key);
            work = Task.Run(() => {
                try {
                    var pixels = load();
                    return MapContent.Scan(pixels.Rgba, pixels.Width, pixels.Height);
                }
                catch (Exception error) {
                    Service.Log.Warning(error,
                        "[Atlas14] Small-room content scan unavailable; using map/player extents.");
                    return null;
                }
            });
            entries[key] = work;
        }
        return work.IsCompletedSuccessfully ? work.Result : null;
    }

    // Scan again a map whose scan gave nothing: its art could not be decoded then, and is being tried again now.
    public void ForgetEmpty(string path) {
        foreach (var pair in entries.Where(pair => pair.Key.Path == path
                     && pair.Value is { IsCompletedSuccessfully: true, Result: null }).ToArray())
            entries.Remove(pair.Key);
    }

    public void Dispose() {
        disposed = true;
        entries.Clear();
    }
}
