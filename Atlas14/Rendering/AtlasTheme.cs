using System.Numerics;

namespace Atlas14.Rendering;

public static class AtlasTheme {
    public const float Grid = 4;
    public const float Inset = 14;
    public const float Gap = 8;
    public const float ControlHeight = 36;
    public const float ToolbarHeight = 44;
    public const float ToolbarCenterMargin = 32;
    // Text sizes follow the Text size setting (Atlas14 look only; the Classic look keeps Dalamud's own font).
    public static float TextScale => MapDrawContext.Current.Config is { IsAtlas: true } config
        ? MapDrawingConfig.TextFactor(config.TextSize) : 1;
    public static float TextSize => 14 * TextScale;
    public static float SmallTextSize => 12 * TextScale;
    public static float TravelTitleSize => 16 * TextScale;
    public const float IconSize = 18;
    public static readonly Vector4[] FilterTints = [
        new(1, .76f, .3f, 1), new(.96f, .86f, .61f, 1), new(.77f, .58f, 1, 1),
        new(.35f, .82f, 1, 1), new(.58f, .72f, 1, 1), new(.31f, .87f, .73f, 1),
        new(.87f, .75f, .6f, 1), new(.58f, .87f, .46f, 1), new(.98f, .82f, .36f, 1),
        new(.42f, .91f, .59f, 1), new(.75f, .78f, .82f, 1), new(.96f, .62f, .49f, 1),
        // filters split out on 2026-12-17: hunts, fishing, duties, aether currents, landmarks, bells/market,
        // Gold Saucer, leves
        new(.93f, .45f, .45f, 1), new(.4f, .74f, .95f, 1), new(.66f, .66f, .98f, 1), new(.5f, .95f, .9f, 1),
        new(.85f, .8f, .7f, 1), new(.95f, .8f, .5f, 1), new(1, .7f, .85f, 1), new(.9f, .9f, .55f, 1),
    ];
    internal static KosLib.MaterialScheme? SettingsScheme { get; set; }
    public static readonly Vector4 WarmAccent = AtlasPalette.WarmAccent;
    public static readonly Vector4 Danger = new(.96f, .46f, .42f, 1);
    public static readonly Vector4 Crystal = new(.72f, .9f, 1, 1);
    public static float ChromeScale => MapDrawContext.Current.GlobalScale
        * global::System.Math.Clamp(float.IsFinite(MapDrawContext.Current.Config.ChromeScale)
            ? MapDrawContext.Current.Config.ChromeScale : 1,
            .8f, 1.6f);
    public static class Radius {
        public const float Control = 6;
        public const float Card = 8;
        public const float Popup = 8;

        public static float Inner(float outer, float inset) => global::System.MathF.Max(0, outer - inset);
        public static float Pill(Vector2 size) => global::System.MathF.Max(0, global::System.MathF.Min(size.X, size.Y) / 2);
    }

    public const float CardRadius = 8;
    public const float ButtonRadius = 6;
    // Chrome colours: the KosLib family look, see AtlasPalette.
    public static readonly Vector4 Surface = AtlasPalette.Surface;
    public static readonly Vector4 Border = AtlasPalette.Border;
    public static readonly Vector4 Primary = AtlasPalette.Text;
    public static readonly Vector4 Secondary = AtlasPalette.SecondaryText;
    public static readonly Vector4 Accent = AtlasPalette.Accent;
    /// <summary>The default for the user-editable accent (<c>MapDrawingConfig.AccentColor</c>).</summary>
    public static Vector4 DefaultAccent => AtlasPalette.Accent;
    public static readonly Vector4 Outline = new(0, 0, 0, .35f);
    public static readonly Vector4 Poi = new(1, 1, 1, 1);
    public static readonly Vector4 Transport = new(.20f, .75f, 1, 1);
    public static readonly Vector4 Objective = new(1, .69f, .12f, 1);
    public static readonly Vector4 Link = new(.72f, .42f, 1, 1);
    public static readonly Vector4 Service = new(.08f, .88f, .72f, 1);
    public static readonly Vector4 Party = new(.35f, .95f, .42f, 1);
}