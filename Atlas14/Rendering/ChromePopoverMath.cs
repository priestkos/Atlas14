using System;
using System.Numerics;

namespace Atlas14.Rendering;

public static class ChromePopoverMath {
    public static Vector4 PlaceOutside(Vector4 anchor, Vector4 avoid, Vector2 size, Vector2 min, Vector2 max,
        float gap) {
        if (size.X > max.X - min.X || size.Y > max.Y - min.Y)
            return Vector4.Zero;
        var center = new Vector2(anchor.X + anchor.Z, anchor.Y + anchor.W) / 2;
        var pos = center - size / 2;
        var left = avoid.X - gap - size.X;
        var right = avoid.Z + gap;
        var above = avoid.Y - gap - size.Y;
        var below = avoid.W + gap;
        if (left >= min.X && (right + size.X > max.X || center.X <= (avoid.X + avoid.Z) / 2))
            pos.X = left;
        else if (right + size.X <= max.X)
            pos.X = right;
        else if (above >= min.Y && (below + size.Y > max.Y || center.Y <= (avoid.Y + avoid.W) / 2))
            pos.Y = above;
        else if (below + size.Y <= max.Y)
            pos.Y = below;
        else
            return Vector4.Zero;
        pos = Vector2.Clamp(pos, min, max - size);
        return new(pos.X, pos.Y, pos.X + size.X, pos.Y + size.Y);
    }

    public static Vector4 Place(Vector4 anchor, Vector2 requested, Vector2 min, Vector2 max, float gap,
        bool centered = true) {
        var size = Vector2.Min(requested, Vector2.Max(Vector2.One, max - min));
        var below = max.Y - anchor.W - gap;
        var above = anchor.Y - min.Y - gap;
        var flip = below < size.Y && above > below;
        size.Y = MathF.Min(size.Y, MathF.Max(1, flip ? above : below));
        var x = centered ? (anchor.X + anchor.Z - size.X) / 2 : anchor.X;
        var y = flip ? anchor.Y - gap - size.Y : anchor.W + gap;
        var pos = Vector2.Clamp(new(x, y), min, Vector2.Max(min, max - size));
        return new(pos.X, pos.Y, pos.X + size.X, pos.Y + size.Y);
    }
}
