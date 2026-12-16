using System;
using System.Collections.Generic;
using System.Numerics;

namespace Atlas14.Rendering;

public static class MeasureToolMath {
    internal static bool Covered(Vector2 a, Vector2 b, EdgePointerBounds box, float pad, out (float From, float To) range) {
        static bool Intersect(float origin, float delta, float min, float max, ref float from, ref float to) {
            if (MathF.Abs(delta) < .0001f)
                return origin >= min && origin <= max;
            var first = (min - origin) / delta;
            var last = (max - origin) / delta;
            from = MathF.Max(from, MathF.Min(first, last));
            to = MathF.Min(to, MathF.Max(first, last));
            return from < to;
        }
        range = (0, 1);
        return Intersect(a.X, b.X - a.X, box.Min.X - pad, box.Max.X + pad, ref range.From, ref range.To)
            && Intersect(a.Y, b.Y - a.Y, box.Min.Y - pad, box.Max.Y + pad, ref range.From, ref range.To);
    }

    internal static Vector2? LabelPosition(Vector2 a, Vector2 b, Vector2 size, Vector2 min, Vector2 max, float rounding,
        float inset, float scale, bool compact, IReadOnlyList<EdgePointerBounds> obstacles) {
        var half = size / 2;
        var low = min + half + new Vector2(inset);
        var high = max - half - new Vector2(inset);
        if (low.X > high.X || low.Y > high.Y)
            return null;
        var center = (min + max) / 2;
        var mid = (a + b) / 2;
        var delta = (a - b) / 2;
        var gap = compact ? MathF.Min(4, 4 * scale) : 4 * scale;
        var clearance = half + new Vector2((compact ? 6 : 10) * scale);
        var normal = new Vector2(-delta.Y, delta.X);
        var best = float.PositiveInfinity;
        Vector2? result = null;
        void Candidate(Vector2 point) {
            var p = Vector2.Clamp(point, low, high);
            var distance = Vector2.DistanceSquared(p, mid);
            if (distance >= best)
                return;
            var far = center + Vector2.Abs(p - center) + half;
            if (Depth(far, min, max, rounding) < inset - .01f)
                return;
            var diff = Vector2.Abs(p - mid) - Vector2.Abs(delta);
            if (diff.X < clearance.X - .01f && diff.Y < clearance.Y - .01f
                && MathF.Abs(Vector2.Dot(p - mid, normal)) <= Vector2.Dot(clearance, Vector2.Abs(normal)))
                return;
            for (var i = 0; i < obstacles.Count; i++) {
                var box = obstacles[i];
                if (p.X + half.X > box.Min.X - gap + .01f && p.X - half.X < box.Max.X + gap - .01f
                    && p.Y + half.Y > box.Min.Y - gap + .01f && p.Y - half.Y < box.Max.Y + gap - .01f)
                    return;
            }
            best = distance;
            result = p - half;
        }
        var reach = clearance + Vector2.Abs(delta);
        void Row(float y) {
            Candidate(new(mid.X, y));
            Candidate(new(mid.X - reach.X, y));
            Candidate(new(mid.X + reach.X, y));
        }
        Row(mid.Y + reach.Y);
        Row(mid.Y - reach.Y);
        Row(mid.Y);
        if (normal.X != 0 && normal.Y != 0) {
            var offset = normal * ((Vector2.Dot(clearance, Vector2.Abs(normal)) + .1f) / normal.LengthSquared());
            Candidate(mid + offset);
            Candidate(mid - offset);
        }
        if (result.HasValue)
            return result;
        for (var i = 0; i < obstacles.Count; i++) {
            var box = obstacles[i];
            Row(box.Min.Y - gap - half.Y);
            Row(box.Max.Y + gap + half.Y);
            Candidate(new(box.Min.X - gap - half.X, mid.Y));
            Candidate(new(box.Max.X + gap + half.X, mid.Y));
        }
        return result;
    }

    public static float SegmentDistance(Vector2 point, Vector2 a, Vector2 b) {
        var delta = b - a;
        var square = delta.LengthSquared();
        var t = square < .0001f ? 0 : Math.Clamp(Vector2.Dot(point - a, delta) / square, 0, 1);
        return Vector2.Distance(point, a + delta * t);
    }

    public static float Depth(Vector2 p, Vector2 min, Vector2 max, float radius) {
        var half = (max - min) / 2;
        radius = Math.Clamp(radius, 0, MathF.Min(half.X, half.Y));
        var q = Vector2.Abs(p - (min + max) / 2) - half + new Vector2(radius);
        return radius - Vector2.Max(q, Vector2.Zero).Length() - MathF.Min(MathF.Max(q.X, q.Y), 0);
    }

    public static bool Clip(
        Vector2 a, Vector2 b, Vector2 min, Vector2 max, float radius, float inset, out Vector2 start, out Vector2 end) {
        start = a;
        end = b;
        if (!float.IsFinite(a.X) || !float.IsFinite(a.Y) || !float.IsFinite(b.X) || !float.IsFinite(b.Y))
            return false;
        if (max.X <= min.X || max.Y <= min.Y)
            return false;
        float At(float t) => Depth(Vector2.Lerp(a, b, t), min, max, radius) - inset;
        var lo = 0f;
        var hi = 1f;
        for (var i = 0; i < 36; i++) {
            var l = lo + (hi - lo) / 3;
            var r = hi - (hi - lo) / 3;
            if (At(l) < At(r))
                lo = l;
            else
                hi = r;
        }
        var peak = (lo + hi) / 2;
        if (At(peak) < -.0001f)
            return false;
        if (At(0) < 0) {
            lo = 0;
            hi = peak;
            for (var i = 0; i < 28; i++) {
                var mid = (lo + hi) / 2;
                if (At(mid) >= 0)
                    hi = mid;
                else
                    lo = mid;
            }
            start = Vector2.Lerp(a, b, hi);
        }
        if (At(1) < 0) {
            lo = peak;
            hi = 1;
            for (var i = 0; i < 28; i++) {
                var mid = (lo + hi) / 2;
                if (At(mid) >= 0)
                    lo = mid;
                else
                    hi = mid;
            }
            end = Vector2.Lerp(a, b, lo);
        }
        return true;
    }
}
