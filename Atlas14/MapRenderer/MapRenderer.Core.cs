using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Lumina.Data.Files;
using Atlas14.Classes;

namespace Atlas14.MapRenderer;

public unsafe partial class MapRenderer : Rendering.IMapRendererHost, IDisposable {
    public static float Scale {
        get => System.SystemConfig.MapScale;
        set => WriteScale(value, new global::System.Diagnostics.StackFrame(1).GetMethod()?.Name ?? "external");
    }

    private readonly Rendering.MapRendererFrame frame;
    public Rendering.MapRendererFrame Frame => frame;
    public Vector2 DrawOffset {
        get => frame.DrawOffset; set => frame.CenterOnOffset(value, false);
    }

    private static void WriteScale(float value,
        [global::System.Runtime.CompilerServices.CallerMemberName] string writer = "") {
        if (System.MapRenderer is { } renderer) {
            renderer.frame.SetViewportScale(value, false);
            renderer.frame.viewportMotion.Written("scale", writer);
        }
        else
            System.SystemConfig.MapScale = value;
    }

    public Vector2 DrawPosition => frame.DrawPosition;

    // Uploaded blended textures for the last few layered maps, so going back to a map reuses its texture (and the
    // colour cache's entry keyed by that texture) instead of decoding it again. 2048x2048 RGBA is 16 MB each.
    private const int BlendedCapacity = 4;
    private sealed class BlendedSlot {
        public Task<MapLayers?>? Work;
        public IDalamudTextureWrap? Texture;
        public long Used;
        public readonly RetryBackoff Retry = new(2_000, 300_000);
    }
    private readonly Dictionary<string, BlendedSlot> blended = [];
    private long blendedUse;
    private readonly MapContentCache mapContents = new();
    private readonly Rendering.MapTerrain terrain = new(ReadTerrain);
    private readonly Rendering.TerrainTrace terrainTrace = new();
    private static Rendering.TerrainSheet ReadTerrain(uint mapId) =>
        Service.DataManager.GetExcelSheet<global::Lumina.Excel.Sheets.Map>().GetRowOrDefault(mapId) is { } row
            ? new(row.Id.ExtractText(), new(row.OffsetX, row.OffsetY), row.SizeFactor / 100f, row.TerritoryType.RowId)
            : default;
    private Rendering.MapContentBounds? contentBounds;
    private bool nativeTextureReady;
    private long viewSession = global::System.Diagnostics.Stopwatch.GetTimestamp();
    private void OnViewTerritoryChanged(uint territory) =>
        global::System.Threading.Interlocked.Increment(ref viewSession);

    public MapRenderer() {
        cameraHeading = new CameraHeadingReader();
        frame = new Rendering.MapRendererFrame(this);
        Service.ClientState.TerritoryChanged += OnViewTerritoryChanged;
    }

    public void Dispose() {
        Service.ClientState.TerritoryChanged -= OnViewTerritoryChanged;
        cameraHeading.Dispose();
        mapColours.Dispose();
        mapContents.Dispose();
        foreach (var slot in blended.Values)
            slot.Texture?.Dispose();
        blended.Clear();
        MapPixelStore.Clear();
    }

    public void CenterOnGameObject(IGameObject obj) =>
        frame.CenterOnCoordinate(new Vector2(obj.Position.X, obj.Position.Z), false);

    public void CenterOnCoordinate(Vector2 coord) => frame.CenterOnCoordinate(coord);

    private static Vector2 CoordinateOffset(Vector2 coord) => -coord * DrawHelpers.GetMapScaleFactor()
        + DrawHelpers.GetMapOffsetVector();

    public void DrawBaseTexture() => frame.DrawBaseTexture();
    public void DrawDynamicElements() => frame.DrawDynamicElements();

    Data.SystemConfig Rendering.IMapRendererHost.Config => System.SystemConfig;
    double Rendering.IMapRendererHost.Now => ImGui.GetTime();
    int Rendering.IMapRendererHost.FrameId => ImGui.GetFrameCount();
    uint Rendering.IMapRendererHost.MapId => AgentMap.Instance()->SelectedMapId;
    uint Rendering.IMapRendererHost.MapTerritoryId => terrain.ForMap(AgentMap.Instance()->SelectedMapId).Territory;
    ulong Rendering.IMapRendererHost.MapKey => ((ulong)AgentMap.Instance()->SelectedTerritoryId << 32)
        | AgentMap.Instance()->SelectedMapId;
    Rendering.MapContentBounds? Rendering.IMapRendererHost.ContentBounds => contentBounds;
    bool Rendering.IMapRendererHost.SmallMapHint => DrawHelpers.GetMapScaleFactor() >= 2;
    bool Rendering.IMapRendererHost.TextureReady => nativeTextureReady;
    bool Rendering.IMapRendererHost.InstanceMap =>
        Service.Condition[global::Dalamud.Game.ClientState.Conditions.ConditionFlag.BoundByDuty];
    long Rendering.IMapRendererHost.ViewSession => viewSession;
    Vector2 Rendering.IMapRendererHost.CoordinateOffset(Vector2 position) => CoordinateOffset(position);
    void Rendering.IMapRendererHost.DrawBackgroundTexture() {
        using var image = Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.MapImage);
        DrawBackgroundTexture();
    }
    void Rendering.IMapRendererHost.DrawFlag() => DrawFlag();
    void Rendering.IMapRendererHost.DrawPlayer() {
        using var arrow = Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.PlayerArrow);
        DrawPlayer();
    }
    void Rendering.IMapRendererHost.DrawTextMarkers() => DrawStaticTextMarkers();
    internal Action<Rendering.MapRendererFrame>? DrawRoutePreview { get; set; }
    void Rendering.IMapRendererHost.CollectMarkers() {
        Rendering.MapDrawContext.Current.SynchronizePvp();
        if (nativeTextureReady) DrawRoutePreview?.Invoke(frame);
        using (Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.Enemies)) DrawEnemies();
        using (Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.StaticMarkers)) DrawStaticMapMarkers();
        using (Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.DynamicMarkers)) DrawDynamicMarkers();
        using (Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.GameObjects)) DrawGameObjects();
        using (Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.GroupMembers)) DrawGroupMembers();
        using (Rendering.BenchmarkProbe.Measure(Rendering.BenchmarkSection.OtherMarkers)) {
            DrawTemporaryMarkers();
            if (!Service.ClientState.IsPvP)
                DrawGatheringMarkers();
            DrawFieldMarkers();
            DrawAetherCurrentMarkers();
        }
        DrawEnemyTooltip();
    }

    private void DrawBackgroundTexture() {
        nativeTextureReady = false;
        var agent = AgentMap.Instance();
        var changing = !Service.ClientState.IsLoggedIn || Service.ObjectTable.LocalPlayer == null
            || Service.Condition[global::Dalamud.Game.ClientState.Conditions.ConditionFlag.BetweenAreas]
            || Service.Condition[global::Dalamud.Game.ClientState.Conditions.ConditionFlag.BetweenAreas51];
        var selected = agent->SelectedMapId;
        var hasMap = selected != 0;
        var origin = new Vector2(-agent->SelectedOffsetX, -agent->SelectedOffsetY);
        var factor = agent->SelectedMapSizeFactorFloat;
        var paths = terrain.Resolve(selected,
            agent->SelectedMapPath.Length > 0 ? $"{agent->SelectedMapPath.ToString()}.tex" : "",
            agent->SelectedMapBgPath.Length > 0 ? $"{agent->SelectedMapBgPath.ToString()}.tex" : "",
            System.SystemConfig.IsAtlas, origin, factor);
        terrainTrace.Begin(selected, agent->SelectedTerritoryId, agent->CurrentMapId, agent->CurrentTerritoryId,
            origin, factor, System.SystemConfig.IsAtlas ? terrain.ForMap(selected) : default,
            agent->SelectedMapPath.Length > 0, paths);
        var hasPath = paths.Foreground.Length > 0;
        if (!hasMap || !hasPath) {
            var territory = Service.DataManager.GetExcelSheet<global::Lumina.Excel.Sheets.TerritoryType>()
                .GetRowOrDefault(agent->SelectedTerritoryId);
            var map = Service.DataManager.GetExcelSheet<global::Lumina.Excel.Sheets.Map>()
                .GetRowOrDefault(selected);
            changing |= agent->SelectedTerritoryId == 0 || (!hasMap
                ? territory == null || territory.Value.Map.RowId != 0
                : map is { } row && row.Id.ToString().Length > 0);
            contentBounds = null;
            var unavailable = Rendering.UnavailableReason.MapState(false, changing, hasMap, hasPath, false);
            terrainTrace.End(unavailable);
            Rendering.UnavailableDrawing.Map(unavailable);
            return;
        }
        var failed = false;
        var foregroundPath = paths.Foreground;
        var layered = paths.Background.Length > 0;
        string? layerBackground = layered ? paths.Background : null;
        contentBounds = System.SystemConfig.IsAtlas && System.SystemConfig.FitSmallRoomsToContent
            ? mapContents.Get(selected, foregroundPath,
                () => MapPixelStore.Wait(foregroundPath, layerBackground).ForegroundPixels)
            : null;
        var blendPending = false;
        if (layered) {
            var backgroundPath = paths.Background;
            var source = backgroundPath + "|" + foregroundPath;
            var slot = BlendedFor(source, foregroundPath, backgroundPath);
            blendPending = slot.Work != null && !slot.Retry.Failing; // a retry keeps showing what the failure shows
            failed = !blendPending && slot.Texture == null;
            if (slot.Texture is { } blendedTexture) {
                nativeTextureReady = Rendering.MapTerrain.Ready(new(blendedTexture.Handle, blendedTexture.Size));
                if (nativeTextureReady)
                    DrawColouredMapImage(blendedTexture, source,
                        () => MapPixelStore.Wait(foregroundPath, backgroundPath).CompositePixels);
                else
                    failed = true;
            }
        }
        var useForeground = Rendering.MapTerrain.UseForeground(layered, nativeTextureReady, System.SystemConfig.IsAtlas);
        if (useForeground) {
            var shared = Service.TextureProvider.GetFromGame(foregroundPath);
            if (shared.TryGetWrap(out var texture, out var error)) {
                var original = new Rendering.DrawTexture(texture.Handle, texture.Size);
                nativeTextureReady = Rendering.MapTerrain.Ready(original);
                if (nativeTextureReady) {
                    if (layered && blendPending) {
                        terrainTrace.Display(original.Size, original);
                        frame.DrawMapImage(original);
                    } else
                        DrawColouredMapImage(texture, foregroundPath,
                            () => MapPixelStore.Wait(foregroundPath, layerBackground).ForegroundPixels);
                }
            }
            failed = (!layered || !blendPending) && (error != null || texture != null && !nativeTextureReady);
        }
        var availability = Rendering.UnavailableReason.MapState(nativeTextureReady, changing, hasMap, hasPath, failed);
        terrainTrace.End(availability, layered, useForeground, blendPending, frame.ViewportReady);
        Rendering.UnavailableDrawing.Map(availability);
    }

    private BlendedSlot BlendedFor(string source, string foreground, string background) {
        if (!blended.TryGetValue(source, out var slot)) {
            // Drop failed slots (so a map whose files were missing is tried again when it is next opened, as before)
            // and the least recently used ones beyond the capacity. The slot drawn this frame is never the one evicted.
            foreach (var pair in blended.Where(pair => pair.Value is { Work: null, Texture: null }).ToArray()) {
                blended.Remove(pair.Key);
                MapPixelStore.Forget(pair.Key);
            }
            while (blended.Count >= BlendedCapacity) {
                var oldest = blended.MinBy(pair => pair.Value.Used);
                oldest.Value.Texture?.Dispose();
                blended.Remove(oldest.Key);
            }
            blended[source] = slot = new BlendedSlot { Work = MapPixelStore.Get(foreground, background) };
        }
        slot.Used = ++blendedUse;
        if (slot is { Work: null, Texture: null } && slot.Retry.Due(Environment.TickCount64)) {
            // The last try failed: the stores keep that result, so clear it before asking for a new decode.
            MapPixelStore.Forget(source);
            mapContents.ForgetEmpty(foreground);
            slot.Work = MapPixelStore.Get(foreground, background);
        }
        if (slot.Work is { IsCompleted: true } finished) {
            slot.Work = null;
            if (finished.IsCompletedSuccessfully && finished.Result is { Composite: { } composite } layers) {
                try {
                    slot.Texture = Service.TextureProvider.CreateFromRaw(
                        RawImageSpecification.Rgba32(layers.Width, layers.Height), composite);
                }
                catch (Exception error) { Service.Log.Warning(error, "Failed to upload map texture"); }
            }
            if (slot.Texture is null)
                slot.Retry.Fail(Environment.TickCount64);
            else
                slot.Retry.Succeed();
        }
        return slot;
    }
}
