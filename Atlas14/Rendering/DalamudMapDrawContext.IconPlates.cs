using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Interface.Textures;
using Lumina.Data.Files;

namespace Atlas14.Rendering;

internal sealed partial class DalamudMapDrawContext {
    private readonly ConcurrentDictionary<uint, bool> iconPlates = new();
    private readonly SemaphoreSlim iconPlateReads = new(1, 1);
    private readonly CancellationTokenSource iconPlateCancel = new();

    public override bool IconPlated(uint id) {
        if (iconPlates.TryGetValue(id, out var plated))
            return plated;
        if (iconPlates.TryAdd(id, false) && !iconPlateCancel.IsCancellationRequested)
            _ = ReadPlatedAsync(id, iconPlateCancel.Token);
        return false;
    }

    private async Task ReadPlatedAsync(uint id, CancellationToken cancel) {
        try {
            await iconPlateReads.WaitAsync(cancel).ConfigureAwait(false);
        }
        catch (OperationCanceledException) { return; }
        catch (ObjectDisposedException) { return; }
        try {
            if (!cancel.IsCancellationRequested)
                iconPlates[id] = ReadPlated(id, cancel);
        }
        finally {
            if (!cancel.IsCancellationRequested)
                iconPlateReads.Release();
        }
    }

    private static bool ReadPlated(uint id, CancellationToken cancel) {
        try {
            if (!Service.TextureProvider.TryGetIconPath(new GameIconLookup(id), out var raw))
                return false;
            var path = Service.TextureSubstitutionProvider.GetSubstitutedPath(raw);
            var file = Path.IsPathRooted(path)
                ? Service.DataManager.GameData.GetFileFromDisk<TexFile>(path)
                : Service.DataManager.GetFile<TexFile>(path);
            return file is not null && IconBackdrop.Plated(file.ImageData);
        }
        catch (Exception error) {
            if (!cancel.IsCancellationRequested)
                Service.Log.Debug(error, $"[Atlas14] Could not read icon {id} to check for a plate");
            return false;
        }
    }

    private void CancelIconPlateReads() => iconPlateCancel.Cancel();
}
