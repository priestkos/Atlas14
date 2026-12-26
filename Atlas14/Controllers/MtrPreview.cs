using System;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas14.Controllers;

internal readonly record struct MtrFlag(uint Territory, uint Map, Vector2 World);

// Poll completion on the framework thread. No continuation can publish a superseded request.
internal sealed class MtrPreview : IDisposable {
    private MtrFlag? requested;
    private long started;
    private Task<Vector3[]>? pending;
    private CancellationTokenSource? cancellation;
    public bool Active => requested != null;
    public Vector3[] Points { get; private set; } = [];

    public void Start(MtrFlag flag, long now, Func<CancellationToken, Task<Vector3[]>> query) {
        Clear();
        if (flag.Map == 0 || flag.Territory == 0 || !Valid(new Vector3(flag.World, 0))) return;
        requested = flag;
        started = now;
        cancellation = new();
        try {
            pending = query(cancellation.Token);
            _ = pending.ContinueWith(static t => { _ = t.Exception; }, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        }
        catch (Exception) { Clear(); }
    }

    public void Update(MtrFlag? flag, long now) {
        if (requested != flag || now - started >= (pending == null ? 30000 : 10000)) {
            Clear();
            return;
        }
        if (pending is not { IsCompleted: true }) return;
        if (!pending.IsCompletedSuccessfully || pending.Result is not { Length: >= 2 and <= 4096 } path
            || Array.Exists(path, p => !Valid(p))) {
            Clear();
            return;
        }
        Points = path;
        pending = null;
    }

    internal static bool Valid(Vector3 point) => point.LengthSquared() <= 10000f * 10000f;

    public void Clear() {
        requested = null;
        Points = [];
        using var source = cancellation;
        cancellation = null;
        var cancel = pending is { IsCompleted: false };
        pending = null;
        if (cancel) {
            try { source?.Cancel(); }
            catch (AggregateException) { /* The optional provider may already be unloading. */ }
        }
    }

    public void Dispose() => Clear();
}
