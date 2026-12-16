using System.Numerics;

namespace Atlas14.Rendering;

internal sealed class TerrainTrace {
    private uint selected, territory, current, currentTerritory;
    private int frames, missing, recovered, singleLayer;
    private string path = "", layer = "", colour = "", lastGap = "none";
    private Vector2 offset, sourceSize, colourSize, displaySize;
    private float factor;
    private bool? matchesSheet;
    private MapAvailability availability;

    internal void Begin(uint map, uint selectedTerritory, uint currentMap, uint playerTerritory, Vector2 origin,
        float scale, TerrainSheet sheet, bool supplied, TerrainPaths paths) {
        if (selected != map) {
            frames = missing = recovered = singleLayer = 0;
            lastGap = "none";
        }
        selected = map;
        territory = selectedTerritory;
        current = currentMap;
        currentTerritory = playerTerritory;
        offset = origin;
        factor = scale;
        matchesSheet = sheet.Factor > 0 ? sheet.Matches(origin, scale) : null;
        path = map == 0 ? "no-map" : paths.Recovered ? "sheet" : paths.Foreground.Length > 0 ? "direct"
            : supplied ? "held" : "absent";
        if (paths.Recovered) recovered++;
        sourceSize = colourSize = displaySize = default;
        colour = "none";
    }

    internal void Display(Vector2 source, DrawTexture image, DrawTexture tint = default, bool pending = false) {
        sourceSize = source;
        colourSize = tint.Size;
        displaySize = image.Size;
        colour = pending ? "pending" : MapTerrain.Ready(tint) ? "applied" : "original";
    }

    internal void End(MapAvailability state, bool layered = false, bool foreground = false, bool blending = false,
        bool viewportReady = true) {
        frames++;
        availability = state;
        layer = !layered ? "single" : !foreground ? "blend" : blending ? "blend-pending/fg" : "blend-failed/fg";
        if (!viewportReady && displaySize != default) {
            availability = MapAvailability.Loading;
            displaySize = default;
            lastGap = "viewport";
            missing++;
        } else if (displaySize == default) {
            missing++;
            lastGap = path == "direct" || path == "sheet"
                ? state == MapAvailability.TextureFailed ? "failed" : "loading"
                : path;
        } else if (layered && foreground) singleLayer++;
    }

    internal string Describe() => frames == 0 ? "terrain=unobserved" :
        $"terrain={availability} selected={selected}/{territory} current={current}/{currentTerritory} "
        + $"transform={offset}x{factor:0.####} sheetMatch={matchesSheet?.ToString() ?? "unknown"} "
        + $"path={path} layer={layer} colour={colour} source/tint/display={sourceSize}/{colourSize}/{displaySize} "
        + $"frames/missing/sheet/foreground={frames}/{missing}/{recovered}/{singleLayer} lastGap={lastGap}";
}
