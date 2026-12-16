using System;
using System.Numerics;

namespace Atlas14.Rendering;

// Split from WindowEdgeZones.cs so the hit-zone half stays free of DisplayGeometry and the tests can compile it alone.
public static partial class WindowEdgeZones {
    public static (Vector2 Position, Vector2 Size) Resize(WindowEdgeZone corner, Vector2 startPosition,
        Vector2 startSize, Vector2 delta, Vector2 minimum, MoveWorkArea area, bool keepAspect) {
        var direction = Direction(corner);
        if (direction == Vector2.Zero || !Finite(startPosition) || !Finite(startSize) || !Finite(delta)
            || startSize.X <= 0 || startSize.Y <= 0)
            return (startPosition, startSize);
        area = DisplayGeometry.SafeArea(area);
        minimum = DisplayGeometry.Minimum(minimum);
        var fixedEdge = new Vector2(direction.X > 0 ? startPosition.X : startPosition.X + startSize.X,
            direction.Y > 0 ? startPosition.Y : startPosition.Y + startSize.Y);
        var low = Vector2.Min(minimum, startSize);
        var high = new Vector2(Limit(fixedEdge.X, direction.X, startSize.X, area.Min.X, area.Max.X),
            Limit(fixedEdge.Y, direction.Y, startSize.Y, area.Min.Y, area.Max.Y));
        high = Vector2.Max(high, low);
        var wanted = startSize + direction * delta;
        Vector2 size;
        if (keepAspect) {
            var factor = (wanted.X / startSize.X + wanted.Y / startSize.Y) / 2;
            var smallest = MathF.Max(low.X / startSize.X, low.Y / startSize.Y);
            var largest = MathF.Min(high.X / startSize.X, high.Y / startSize.Y);
            var scaled = startSize * Math.Clamp(factor, smallest, MathF.Max(smallest, largest));
            size = new(MathF.Round(scaled.X), MathF.Round(scaled.Y));
        }
        else
            size = Vector2.Clamp(wanted, low, high);
        return (new(direction.X > 0 ? fixedEdge.X : fixedEdge.X - size.X,
            direction.Y > 0 ? fixedEdge.Y : fixedEdge.Y - size.Y), size);
    }

    private static float Limit(float fixedEdge, float direction, float start, float areaMin, float areaMax) =>
        MathF.Max(start, MathF.Min(areaMax - areaMin, direction > 0 ? areaMax - fixedEdge : fixedEdge - areaMin));
}
