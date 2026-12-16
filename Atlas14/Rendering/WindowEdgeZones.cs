using System;
using System.Numerics;

namespace Atlas14.Rendering;

public enum WindowEdgeZone {
    None, MoveNorth, MoveEast, MoveSouth, MoveWest, CornerNW, CornerNE, CornerSE, CornerSW
}

public static partial class WindowEdgeZones {
    public const float BandWidth = 6;
    // Corner grab size. Gratis used 14 px, which the user found hard to hit (2026-12-17); 28 matches the size of the
    // corner cue better. RevealCorner stays larger so the cue still appears before the pointer is in the zone.
    public const float CornerSize = 28;
    public const float RevealBand = 24;
    public const float RevealCorner = 36;

    public static bool IsMove(WindowEdgeZone zone) => zone is >= WindowEdgeZone.MoveNorth and <= WindowEdgeZone.MoveWest;
    public static bool IsCorner(WindowEdgeZone zone) => zone is >= WindowEdgeZone.CornerNW and <= WindowEdgeZone.CornerSW;

    public static (float Corner, float Band) Metrics(Vector2 size, float scale) {
        var corner = MathF.Max(0, MathF.Min(CornerSize * scale, MathF.Min(size.X, size.Y) / 2));
        return (corner, MathF.Min(BandWidth * scale, corner / 2));
    }

    public static WindowEdgeZone At(Vector2 point, Vector2 min, Vector2 max, bool circle, float scale, bool yield = false) =>
        Find(point, min, max, circle, scale, yield, reveal: false);

    public static WindowEdgeZone Near(Vector2 point, Vector2 min, Vector2 max, bool circle, float scale, bool yield = false) =>
        Find(point, min, max, circle, scale, yield, reveal: true);

    private static WindowEdgeZone Find(Vector2 point, Vector2 min, Vector2 max, bool circle, float scale, bool yield,
        bool reveal) {
        if (yield || !float.IsFinite(point.X) || !float.IsFinite(point.Y) || !float.IsFinite(scale) || scale <= 0
            || !(max.X > min.X) || !(max.Y > min.Y))
            return WindowEdgeZone.None;
        var (corner, band) = reveal ? RevealMetrics(max - min, scale) : Metrics(max - min, scale);
        if (corner <= 0)
            return WindowEdgeZone.None;
        return circle ? AtCircle(point, min, max, corner, band) : AtRectangle(point, min, max, corner, band);
    }

    private static (float Corner, float Band) RevealMetrics(Vector2 size, float scale) {
        var corner = MathF.Max(0, MathF.Min(RevealCorner * scale, MathF.Min(size.X, size.Y) / 3));
        return (corner, MathF.Min(RevealBand * scale, corner * .67f));
    }

    private static WindowEdgeZone AtRectangle(Vector2 point, Vector2 min, Vector2 max, float corner, float band) {
        if (point.X < min.X || point.Y < min.Y || point.X > max.X || point.Y > max.Y)
            return WindowEdgeZone.None;
        var left = point.X - min.X;
        var right = max.X - point.X;
        var top = point.Y - min.Y;
        var bottom = max.Y - point.Y;
        var nearX = left < corner || right < corner;
        var nearY = top < corner || bottom < corner;
        if (nearX && nearY)
            return Corner(left < right, top < bottom);
        if (left < band)
            return WindowEdgeZone.MoveWest;
        if (right < band)
            return WindowEdgeZone.MoveEast;
        if (top < band)
            return WindowEdgeZone.MoveNorth;
        return bottom < band ? WindowEdgeZone.MoveSouth : WindowEdgeZone.None;
    }

    private static WindowEdgeZone AtCircle(Vector2 point, Vector2 min, Vector2 max, float corner, float band) {
        var center = (min + max) / 2;
        var radius = MathF.Min(max.X - min.X, max.Y - min.Y) / 2;
        var offset = point - center;
        var distance = offset.Length();
        if (distance > radius || distance < radius - corner)
            return WindowEdgeZone.None;
        var diagonal = radius * .70710678f;
        var anchor = new Vector2(offset.X < 0 ? -diagonal : diagonal, offset.Y < 0 ? -diagonal : diagonal);
        if (Vector2.Distance(offset, anchor) <= corner)
            return Corner(offset.X < 0, offset.Y < 0);
        if (distance < radius - band)
            return WindowEdgeZone.None;
        return MathF.Abs(offset.Y) > MathF.Abs(offset.X)
            ? offset.Y < 0 ? WindowEdgeZone.MoveNorth : WindowEdgeZone.MoveSouth
            : offset.X < 0 ? WindowEdgeZone.MoveWest : WindowEdgeZone.MoveEast;
    }

    private static WindowEdgeZone Corner(bool west, bool north) => west
        ? north ? WindowEdgeZone.CornerNW : WindowEdgeZone.CornerSW
        : north ? WindowEdgeZone.CornerNE : WindowEdgeZone.CornerSE;

    public static Vector2 Direction(WindowEdgeZone zone) => zone switch {
        WindowEdgeZone.CornerNW => new(-1, -1),
        WindowEdgeZone.CornerNE => new(1, -1),
        WindowEdgeZone.CornerSE => new(1, 1),
        WindowEdgeZone.CornerSW => new(-1, 1),
        _ => Vector2.Zero,
    };

    public static (Vector2 Min, Vector2 Max) Rectangle(WindowEdgeZone zone, Vector2 min, Vector2 max, float scale) {
        var (corner, band) = Metrics(max - min, scale);
        return zone switch {
            WindowEdgeZone.MoveNorth => (new(min.X + corner, min.Y), new(max.X - corner, min.Y + band)),
            WindowEdgeZone.MoveSouth => (new(min.X + corner, max.Y - band), new(max.X - corner, max.Y)),
            WindowEdgeZone.MoveWest => (new(min.X, min.Y + corner), new(min.X + band, max.Y - corner)),
            WindowEdgeZone.MoveEast => (new(max.X - band, min.Y + corner), new(max.X, max.Y - corner)),
            WindowEdgeZone.CornerNW => (min, min + new Vector2(corner)),
            WindowEdgeZone.CornerNE => (new(max.X - corner, min.Y), new(max.X, min.Y + corner)),
            WindowEdgeZone.CornerSE => (max - new Vector2(corner), max),
            WindowEdgeZone.CornerSW => (new(min.X, max.Y - corner), new(min.X + corner, max.Y)),
            _ => (Vector2.Zero, Vector2.Zero),
        };
    }

    private static bool Finite(Vector2 v) => float.IsFinite(v.X) && float.IsFinite(v.Y);
}
