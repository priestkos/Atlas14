using System;
using System.Collections.Generic;
using System.Numerics;

namespace Atlas14.Rendering;

public static class TravelPopoverMath {
    internal static Vector4 ResolveInCircle(Vector2 center, float radius, Vector2 size, Vector2 target,
        IReadOnlyList<Vector4> obstacles, float gap, float minimumGap) {
        var half = size / 2;
        if (radius <= 0 || half.LengthSquared() > radius * radius)
            return default;
        var across = new Vector2(MathF.Sqrt(radius * radius - half.Y * half.Y), half.Y);
        var result = Resolve(center - across, center + across, size, target, obstacles, gap, false, minimumGap);
        if (result != default)
            return result;
        var down = new Vector2(half.X, MathF.Sqrt(radius * radius - half.X * half.X));
        return Resolve(center - down, center + down, size, target, obstacles, gap, false, minimumGap);
    }

    public static Vector4 Resolve(Vector2 min, Vector2 max, Vector2 size, Vector2 target,
        IReadOnlyList<Vector4> obstacles, float gap, bool allowOverlap = false, float minimumGap = 4) {
        if (size.X > max.X - min.X || size.Y > max.Y - min.Y)
            return Vector4.Zero;
        var best = Vector4.Zero;
        var distance = float.PositiveInfinity;
        var crowded = Vector4.Zero;
        var crowdedOverlap = float.PositiveInfinity;
        var crowdedDistance = float.PositiveInfinity;
        void Consider(Vector2 candidate) {
            var p = Vector2.Clamp(candidate, min, max - size);
            var rect = new Vector4(p.X, p.Y, p.X + size.X, p.Y + size.Y);
            var overlap = 0f;
            for (var i = 0; i < obstacles.Count; i++) {
                overlap += OverlapArea(rect, obstacles[i] + new Vector4(-4, -4, 4, 4));
                if (!allowOverlap && overlap > 0)
                    return;
            }
            var score = Vector2.DistanceSquared(target, Vector2.Clamp(target, p, p + size))
                + Vector2.DistanceSquared(p, candidate);
            if (overlap == 0) {
                if (score < distance) {
                    distance = score;
                    best = rect;
                }
            }
            else if (overlap < crowdedOverlap || overlap == crowdedOverlap && score < crowdedDistance) {
                crowdedOverlap = overlap;
                crowdedDistance = score;
                crowded = rect;
            }
        }
        void BesideControls(float margin) {
            for (var i = 0; i < obstacles.Count; i++) {
                var obstacle = obstacles[i];
                Consider(new(target.X - size.X / 2, obstacle.Y - margin - size.Y));
                Consider(new(target.X - size.X / 2, obstacle.W + margin));
                Consider(new(obstacle.X - margin - size.X, target.Y - size.Y / 2));
                Consider(new(obstacle.Z + margin, target.Y - size.Y / 2));
            }
        }
        Consider(new(target.X + gap, target.Y - size.Y / 2));
        Consider(new(target.X - gap - size.X, target.Y - size.Y / 2));
        Consider(new(target.X - size.X / 2, target.Y + gap));
        Consider(new(target.X - size.X / 2, target.Y - gap - size.Y));
        BesideControls(gap);
        if (best == Vector4.Zero && gap > minimumGap)
            BesideControls(minimumGap);
        if (best == Vector4.Zero) {
            var margin = MathF.Max(4, minimumGap);
            for (var i = 0; i < obstacles.Count; i++) {
                var left = obstacles[i].X - margin - size.X;
                var right = obstacles[i].Z + margin;
                if (left < min.X && right + size.X > max.X)
                    continue;
                for (var j = 0; j < obstacles.Count; j++) {
                    if (i == j) continue;
                    var above = obstacles[j].Y - margin - size.Y;
                    var below = obstacles[j].W + margin;
                    if (above >= min.Y) {
                        if (left >= min.X) Consider(new(left, above));
                        if (right + size.X <= max.X) Consider(new(right, above));
                    }
                    if (below + size.Y <= max.Y) {
                        if (left >= min.X) Consider(new(left, below));
                        if (right + size.X <= max.X) Consider(new(right, below));
                    }
                }
            }
        }
        return best != Vector4.Zero || !allowOverlap ? best : crowded;
    }

    private static float OverlapArea(Vector4 a, Vector4 b) =>
        MathF.Max(0, MathF.Min(a.Z, b.Z) - MathF.Max(a.X, b.X))
        * MathF.Max(0, MathF.Min(a.W, b.W) - MathF.Max(a.Y, b.Y));
}
