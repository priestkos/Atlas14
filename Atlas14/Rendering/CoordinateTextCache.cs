using System;
using System.Numerics;

namespace Atlas14.Rendering;

internal sealed class CoordinateTextCache {
    private int x, y;
    private string text = "--.- / --.-";
    private string first = "", second = "";
    private string? stacked;
    private bool hasValue;
    public string Stacked => hasValue ? stacked ??= $"X {first}\nY {second}" : "X --.-\nY --.-";

    public string Format(Vector2? value) {
        if (value is not { } point) {
            hasValue = false;
            return "--.- / --.-";
        }
        var nextX = BitConverter.SingleToInt32Bits(point.X);
        var nextY = BitConverter.SingleToInt32Bits(point.Y);
        if (!hasValue || x != nextX || y != nextY) {
            x = nextX;
            y = nextY;
            hasValue = true;
            first = CoordinateShare.Axis(point.X);
            second = CoordinateShare.Axis(point.Y);
            text = first.PadLeft(4) + " / " + second.PadRight(4);
            stacked = null;
        }
        return text;
    }
}
