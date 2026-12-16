using System;
using System.Numerics;

namespace Atlas14.Rendering;

public sealed class AethernetMapView {
    public const float MinSpan = .08f;
    public const float ZoomStep = .85f;
    public const float DragThreshold = 4;
    public const float EaseRate = 16;

    private bool active;
    private Vector2 anchor, share;
    private float width, target;

    public bool Active => active;
    public float TargetWidth => target;
    public float Width => width;

    public void Reset() => active = false;

    private void Engage(Vector4 shown) {
        if (active)
            return;
        active = true;
        width = target = shown.Z - shown.X;
        anchor = new((shown.X + shown.Z) / 2, (shown.Y + shown.W) / 2);
        share = new(.5f);
    }

    public void Pan(Vector2 pixels, Vector2 pane, Vector4 shown) {
        if (pane.X < 1 || pane.Y < 1 || !float.IsFinite(pixels.X) || !float.IsFinite(pixels.Y))
            return;
        Engage(shown);
        anchor -= pixels / pane * new Vector2(shown.Z - shown.X, shown.W - shown.Y);
    }

    public void Zoom(float notches, Vector2 pointer, Vector4 shown) {
        if (!float.IsFinite(notches) || notches == 0)
            return;
        Engage(shown);
        pointer = Vector2.Clamp(pointer, Vector2.Zero, Vector2.One);
        anchor = new Vector2(shown.X, shown.Y) + pointer * new Vector2(shown.Z - shown.X, shown.W - shown.Y);
        share = pointer;
        target *= MathF.Pow(ZoomStep, notches);
    }

    public void Step(float seconds, bool animate) {
        if (!active)
            return;
        if (!animate)
            width = target;
        else if (float.IsFinite(seconds) && seconds > 0)
            width += (target - width) * (1 - MathF.Exp(-EaseRate * Math.Clamp(seconds, 0, .25f)));
        if (MathF.Abs(target - width) < 1e-4f)
            width = target;
    }

    public static float MaxWidth(Vector4 defaultCrop, float aspect) => MathF.Max(defaultCrop.Z - defaultCrop.X, MathF.Min(1, aspect));

    public static float MinWidth(float aspect) => MathF.Max(MinSpan, MinSpan * aspect);

    public Vector4 Crop(Vector4 defaultCrop, float aspect) {
        if (!active)
            return defaultCrop;
        aspect = float.IsFinite(aspect) && aspect > .05f ? aspect : 1;
        var most = MaxWidth(defaultCrop, aspect);
        var least = MathF.Min(MinWidth(aspect), most);
        target = Math.Clamp(target, least, most);
        width = Math.Clamp(width, least, most);
        var size = new Vector2(width, width / aspect);
        var start = anchor - share * size;
        start = new(Fit(start.X, size.X), Fit(start.Y, size.Y));
        anchor = start + share * size;
        return new(start.X, start.Y, start.X + size.X, start.Y + size.Y);
    }

    private static float Fit(float start, float span) => span >= 1 ? .5f - span / 2 : Math.Clamp(start, 0, 1 - span);
}
