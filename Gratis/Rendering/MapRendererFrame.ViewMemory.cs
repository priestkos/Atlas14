using System;
using System.Numerics;

namespace Gratis.Rendering;

public sealed partial class MapRendererFrame {
    public MapViewMemory ViewMemory { get; } = new();
    private uint? rememberedMap;
    private Vector2 rememberedTexture;
    private (ulong Key, Vector2 Texture)? pendingTerritory;
    private (RememberedMapView View, Vector2 Cursor)? interruptedZoom;
    private RememberedMapView? restoringView;
    private Vector2 restorePanVelocity;
    private float restoreZoomVelocity;
    private double lastViewSave;
    private bool viewDirty;
    private const double OpenCenterSeconds = 3;
    private (Data.CenterTarget Target, Vector2? Player, double Until)? openCenter;
    public void RestoreMapViewOnOpen() {
        rememberedMap = null;
        pendingTerritory = null;
        interruptedZoom = null;
        openCenter = null;
        AutoFit.Invalidate();
    }

    public void CenterOnOpen(Data.CenterTarget target, Vector2? player) {
        switch (target) {
            case Data.CenterTarget.Player when player is { } position:
                openCenter = (target, position, host.Now + OpenCenterSeconds);
                CenterOnCoordinate(position, false);
                break;
            case Data.CenterTarget.Map:
                openCenter = (target, null, host.Now + OpenCenterSeconds);
                CenterOnOffset(Vector2.Zero, false);
                break;
        }
    }

    public string ViewMemoryDiagnostics() =>
        $"map={host.MapId} rememberView/lens={host.Config.RememberMapView}/{host.Config.RememberMapLens} "
        + $"entries={ViewMemory.Normalize(host.Config.MapViews).Count}/{MapViewMemory.Capacity} "
        + $"restoring={restoringView is not null} follow={host.Config.FollowPlayer}";

    private void ResolveRememberedTerritory(ulong? previousKey, bool manual) {
        if (previousKey is not { } previous || !host.Config.RememberMapView || host.InstanceMap || host.MapId == 0) {
            pendingTerritory = null;
            interruptedZoom = null;
            return;
        }
        if (host.MapKey != previous && host.MapKey != pendingTerritory?.Key)
            interruptedZoom = null;
        var continuing = host.MapKey == pendingTerritory?.Key || host.MapKey == previous
            && (pendingTerritory.HasValue || viewportMotion.PendingZoom.HasValue);
        if (continuing && manual && ValidSize(viewportTextureSize) && restoringView is null && !Spotlight.OwnsViewport) {
            var pending = host.Config.ZoomLocked ? null : viewportMotion.PendingZoom;
            var offset = pending is { } goal ? ViewportMath.ZoomOffset(host.Config, viewportSize, viewportTextureSize,
                DrawOffset, viewportMotion.ZoomCursor, Scale, goal) : DrawOffset;
            viewDirty |= ViewMemory.Capture(host.Config, host.MapId, pending ?? Scale, offset, viewportSize, true,
                viewportTextureSize, previous, host.ViewSession);
            interruptedZoom = pending.HasValue && ViewMemory.Find(host.Config, host.MapId) is { } view
                ? (view, viewportMotion.ZoomCursor) : null;
            if (pendingTerritory is { } destination)
                pendingTerritory = (destination.Key, viewportTextureSize);
        }
        if (host.MapKey == previous)
            return;
        var expected = pendingTerritory;
        pendingTerritory = null;
        var sameTerritory = (previous >> 32) == (host.MapKey >> 32);
        if (sameTerritory && host.MapTerritoryId is > 0 and var territory) {
            if (territory != host.MapKey >> 32)
                pendingTerritory = (((ulong)territory << 32) | host.MapId, default);
            return;
        }
        if (!sameTerritory && expected?.Key != host.MapKey)
            return;
        if (ViewMemory.Find(host.Config, host.MapId) is not { Manual: true, MapKey: not 0 } saved)
            return;
        if (sameTerritory && saved.MapKey != host.MapKey)
            pendingTerritory = (saved.MapKey, default);
        else if (expected?.Key == host.MapKey && saved.MapKey == previous && (saved.TextureSize == viewportTextureSize
            || expected.Value.Texture != default && saved.TextureSize == expected.Value.Texture)) {
            saved.MapKey = host.MapKey;
            viewDirty = true;
        }
    }

    private void PrepareRememberedView() {
        var entering = rememberedMap != host.MapId;
        if (!host.Config.IsGratis || !entering && (rememberedTexture == viewportTextureSize
            || AutoFit.Mode == ViewportViewMode.Manual))
            return;
        if (entering && viewDirty) {
            MapDrawContext.Current.SaveConfig();
            viewDirty = false;
        }
        rememberedMap = host.MapId;
        rememberedTexture = viewportTextureSize;
        restorePanVelocity = Vector2.Zero;
        restoreZoomVelocity = 0;
        var saved = ViewMemory.Find(host.Config, host.MapId, entering);
        restoringView = host.Config.RememberMapView
            && saved?.CanRestore(host.MapKey, host.ViewSession, host.InstanceMap, viewportTextureSize) == true
            ? saved : null;
        if (restoringView is not null) {
            AutoFit.Manual(host.Now, "remembered manual view");
            restoredMetadata = restoringView;
        }
        if (entering && host.Config.RememberMapLens && saved is not null)
            host.Config.ActiveLens = Lenses.Find(host.Config, saved.Lens).Name;
    }

    private void AdvanceRememberedView() {
        var config = host.Config;
        if (!config.IsGratis || !config.RememberMapView)
            restoringView = null;
        if (interruptedZoom is { } wheel) {
            interruptedZoom = null;
            if (ReferenceEquals(restoringView, wheel.View) && !Spotlight.OwnsViewport
                && (config.ZoomLocked || QueueViewportZoom(wheel.View.ResolveScale(config, viewportSize, viewportTextureSize),
                    wheel.Cursor)))
                restoringView = null;
        }
        if (restoringView is { } saved && !Spotlight.OwnsViewport) {
            var scale = saved.ResolveScale(config, viewportSize, viewportTextureSize);
            var motion = config.Motion ??= new MotionSettings();
            var ease = MapMotion.IsEnabled(config);
            var next = ease && motion.EaseZoom
                ? MotionMath.Damp(Scale, scale, ref restoreZoomVelocity, viewportMotion.LastStep, motion.SettleSeconds)
                : scale;
            host.Config.MapScale = next;
            viewportMotion.Zoom.Resolve(viewportSize, next, config.ScaleWithFrame);
            var target = !config.FollowPlayer && !config.LockCenterOnMap ? OpenCenterOffset() ?? saved.Offset : null;
            if (target is { } pan)
                DrawOffset = ease && motion.EaseFollow
                    ? MotionMath.DampBounded(DrawOffset, pan, ref restorePanVelocity, viewportMotion.LastStep,
                        motion.SettleSeconds)
                    : pan;
            if (config.ClampToMap)
                DrawOffset = new Vector2(1024)
                    - ViewportMath.ClampCenter(new Vector2(1024) - DrawOffset, viewportSize, viewportTextureSize, next,
                        config.MapCircle);
            var clampedTarget = target is { } t && config.ClampToMap
                ? new Vector2(1024) - ViewportMath.ClampCenter(new Vector2(1024) - t, viewportSize, viewportTextureSize,
                    next, config.MapCircle)
                : target;
            if (MathF.Abs(next - scale) < .0001f
                && (clampedTarget is null || Vector2.DistanceSquared(DrawOffset, clampedTarget.Value) < .0025f))
                restoringView = null;
        }
        if (restoringView is null && !Spotlight.OwnsViewport)
            viewDirty |= ViewMemory.Capture(config, host.MapId, Scale, DrawOffset, viewportSize,
                AutoFit.Mode == ViewportViewMode.Manual, viewportTextureSize, host.MapKey, host.ViewSession);
        if (viewDirty && host.Now - lastViewSave >= 2) {
            MapDrawContext.Current.SaveConfig();
            lastViewSave = host.Now;
            viewDirty = false;
        }
    }

    private Vector2? OpenCenterOffset() {
        if (openCenter is not { } center)
            return null;
        if (host.Now > center.Until) {
            openCenter = null;
            return null;
        }
        return center.Target == Data.CenterTarget.Map ? Vector2.Zero
            : center.Player is { } player ? host.CoordinateOffset(player) : null;
    }

    private void RememberSpotlightReturn() {
        ObserveViewIdentity();
        if (!viewportReady)
            return;
        PrepareRememberedView();
        if (!Spotlight.OwnsViewport && restoringView is null)
            ViewMemory.Capture(host.Config, host.MapId, Scale, DrawOffset,
                viewportSize.X > 0 ? viewportSize : host.Config.WindowSize, AutoFit.Mode == ViewportViewMode.Manual,
                viewportTextureSize, host.MapKey, host.ViewSession);
    }
}
