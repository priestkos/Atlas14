using System;
using System.Numerics;
using Atlas14.Classes;

namespace Atlas14.Rendering;

public static class MarkerVisual {
    public static bool UseFlatIcons => MapDrawContext.Current.Config is { MarkerStyle: 1 } config
        && config.Markers.IconStyle != MarkerIconStyle.Game;

    public static bool UseFlatMarker(MarkerInfo marker) => !ZoneAreaStyle.IsZoneArea(marker)
        && (UseFlatIcons || PlayerDrawing.IsPlayerMarker(marker));

    public static float FlatSize(MarkerInfo marker) {
        var context = MapDrawContext.Current;
        return context.Config.FlatMarkerSize * (context.Config.IconScale / .5f)
            * context.GlobalScale * Scale(marker)
            * (MarkerVisibility.IsPriority(marker) ? 1.18f : 1);
    }

    public static float Scale(MarkerInfo marker) {
        var context = MapDrawContext.Current;
        var config = context.Config;
        var settings = config.Markers;
        var spotlight = context.Spotlight;
        var lensScale = context.Visibility.Visual(marker).Y;
        return lensScale * ZoomScale(settings, marker.Scale) * (spotlight?.MarkerBreath(marker) ?? 1)
            * IconOverrides.ScaleOf(marker.Override);
    }

    internal static float ZoomScale(MarkerSettings settings, float zoom) {
        if (!settings.ScaleWithZoom || !float.IsFinite(zoom))
            return 1;
        var min = float.IsFinite(settings.MinimumScale) ? Math.Clamp(settings.MinimumScale, .3f, 1) : 1;
        var max = float.IsFinite(settings.MaximumScale) ? Math.Clamp(settings.MaximumScale, 1, 3) : 1;
        return Math.Clamp(zoom, min, max);
    }

    public static float Opacity {
        get {
            var opacity = MapDrawContext.Current.Config.Markers.Opacity;
            return float.IsFinite(opacity) ? Math.Clamp(opacity, .2f, 1) : 1;
        }
    }

    public static float Alpha(MarkerInfo marker) => MapDrawContext.Current.Visibility.Visual(marker).X;

    public static Vector2 HalfSize(MarkerInfo marker) {
        var context = MapDrawContext.Current;
        var config = context.Config;
        var scale = Scale(marker);
        if (UseFlatMarker(marker)) {
            var size = FlatSize(marker);
            return new Vector2(MathF.Max(size * .6f + 3 * context.GlobalScale,
                (MarkerVisibility.IsPriority(marker) ? 12 : 8) * context.GlobalScale));
        }
        var iconScale = config.IconScale;
        if (marker.IconId is 60401 or 60402)
            scale *= 2;
        if (DrawHelpers.IsRegionIcon(marker.IconId))
            return ZoneAreaStyle.Size(context, marker) / 2 + new Vector2(2 * context.GlobalScale);
        return context.GetIcon(marker.IconId).Size * scale * iconScale / 2
            + new Vector2(2 * context.GlobalScale);
    }
}
