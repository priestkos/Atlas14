using System;
using System.Numerics;
using Atlas14.Classes;

namespace Atlas14.Rendering;

public static class AreaCircleColours {
    public const float OtherFillCap = .10f, OtherOutlineCap = .28f;

    public const float QuestOutlineWidth = 1.5f, HaloExtra = 1f, HaloStrength = .55f;

    public static Vector4 Halo(Vector4 outline) => new(0, 0, 0, HaloStrength * Math.Clamp(outline.W, 0, 1));

    public static bool IsQuest(MarkerInfo marker) => MarkerIcon.Family(marker) switch {
        MarkerIconFamily.Quest => true,
        MarkerIconFamily.Neutral => marker is { Source: MapMarkerSource.NativeEvent, ObjectiveId: > 0,
            MarkerType: MarkerType.Unknown },
        _ => false,
    };

    public static (Vector4 Fill, Vector4 Outline) Flat(MarkerInfo marker, MapDrawingConfig config) {
        if (IsQuest(marker))
            return (config.AreaColor.W > 0 ? config.QuestAreaColor : config.QuestAreaColor with { W = 0 },
                config.AreaOutlineColor.W > 0 ? config.QuestAreaOutlineColor : config.QuestAreaOutlineColor with { W = 0 });
        var color = FlatMarkerDrawing.Color(FlatMarkerDrawing.Category(marker));
        return (color with { W = MathF.Min(config.AreaColor.W, OtherFillCap) },
            color with { W = MathF.Min(config.AreaOutlineColor.W, OtherOutlineCap) });
    }
}
