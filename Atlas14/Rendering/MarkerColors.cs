using System.Numerics;

namespace Atlas14.Rendering;

public static class MarkerColors {
    public const string PriorityTip = "Quest, FATE and hunting-log gold, party and alliance colours and other special tints always win over these colours. Engaged enemies also have an outer ring. Player colours use dot markers.";

    public static bool IsCustomPath(string path) => path is
        "CustomPartyMarkerColor" or "OtherPlayerMarkerColor" or "EnemyEngagedMarkerColor" or "EnemyIdleMarkerColor";

    public static bool IsUnreadable(Vector4 color) => color.W <= .02f;

    public static Vector4 Enemy(MapDrawingConfig config, bool needed, bool engaged) => needed
        ? AtlasTheme.WarmAccent : engaged ? config.EnemyEngagedMarkerColor : config.EnemyIdleMarkerColor;

    public static Vector4 Player(MapDrawingConfig config, MarkerIconFamily family, Vector4 tint) {
        if (family == MarkerIconFamily.Party)
            return tint * (config.PartyColourMode switch {
                1 => new Vector4(.35f, .75f, 1, .9f),
                2 => new Vector4(.8f, .55f, 1, .9f),
                3 => new Vector4(.4f, 1, .7f, .9f),
                4 => config.CustomPartyMarkerColor,
                _ => config.AccentColor,
            });
        if (family == MarkerIconFamily.Alliance) return config.PartyMarkerColor * tint;
        if (tint.X != 1 || tint.Y != 1 || tint.Z != 1) return tint;
        return config.OtherPlayerMarkerColor * tint;
    }
}
