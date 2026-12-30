using System.Numerics;

namespace Atlas14.Rendering;

public static class MarkerColors {
    public const string PriorityTip = "Quest, FATE and hunting-log gold, party and alliance colours and other special tints always win over these colours. Engaged enemies also have an outer ring. Player colours use dot markers.";

    public const int Custom = 4;
    // Older saves stored only the effective colour for non-party markers.
    public const int Legacy = 5;
    private static readonly MapDrawingConfig Defaults = new();

    public static string? ModePath(string path) => path switch {
        "CustomPartyMarkerColor" => "PartyColourMode",
        "PartyMarkerColor" => "AllianceColourMode",
        "OtherPlayerMarkerColor" => "OtherPlayerColourMode",
        "EnemyEngagedMarkerColor" => "EnemyEngagedColourMode",
        "EnemyIdleMarkerColor" => "EnemyIdleColourMode",
        _ => null,
    };

    public static bool IsCustomPath(string path) => ModePath(path) != null;

    public static bool IsUnreadable(Vector4 color) => color.W <= .02f;

    public static Vector4 Enemy(MapDrawingConfig config, bool needed, bool engaged) => needed
        ? AtlasTheme.WarmAccent : engaged
            ? Shade(config.EnemyEngagedColourMode, Defaults.EnemyEngagedMarkerColor, config.EnemyEngagedMarkerColor)
            : Shade(config.EnemyIdleColourMode, Defaults.EnemyIdleMarkerColor, config.EnemyIdleMarkerColor);

    public static Vector4 Party(MapDrawingConfig config, int mode) =>
        Shade(mode is >= 0 and <= Custom ? mode : 0, config.AccentColor, config.CustomPartyMarkerColor);

    public static Vector4 Alliance(MapDrawingConfig config) =>
        Shade(config.AllianceColourMode, Defaults.PartyMarkerColor, config.PartyMarkerColor);

    public static Vector4 Shade(int mode, Vector4 normal, Vector4 custom) => mode switch {
        1 => new Vector4(.35f, .75f, 1, .9f),
        2 => new Vector4(.8f, .55f, 1, .9f),
        3 => new Vector4(.4f, 1, .7f, .9f),
        0 => normal,
        _ => custom,
    };

    public static Vector4 Player(MapDrawingConfig config, MarkerIconFamily family, Vector4 tint) {
        if (family == MarkerIconFamily.Party)
            return tint * Party(config, config.PartyColourMode);
        if (family == MarkerIconFamily.Alliance) return Alliance(config) * tint;
        if (tint.X != 1 || tint.Y != 1 || tint.Z != 1) return tint;
        return Shade(config.OtherPlayerColourMode, Defaults.OtherPlayerMarkerColor, config.OtherPlayerMarkerColor) * tint;
    }
}
