using System;
using System.Globalization;
using System.Numerics;

namespace Atlas14.Rendering;

internal enum CoordinateLinkSource { Player, Cursor, Unavailable }

internal readonly record struct LinkCursor(Vector2 World, uint Map, uint Territory, long ObservedAt) {
    public CoordinateLinkSource Select(string[] args, uint map, uint territory, long now) {
        var cursor = args.Length != 0 && (args[0].Equals("cursor", StringComparison.OrdinalIgnoreCase)
            || args[0].Equals("hovered", StringComparison.OrdinalIgnoreCase));
        if (!cursor && args.Length != 0)
            return CoordinateLinkSource.Player;
        if (Map != 0 && Territory != 0 && Map == map && Territory == territory
            && ObservedAt >= 0 && now >= ObservedAt && now - ObservedAt < 250
            && float.IsFinite(World.X) && float.IsFinite(World.Y))
            return CoordinateLinkSource.Cursor;
        return cursor ? CoordinateLinkSource.Unavailable : CoordinateLinkSource.Player;
    }
}

public static class CoordinateShare {
    public static Vector2 WorldToMap(Vector2 world, Vector2 offset, float factor) => new Vector2(1)
        + ((world + offset) * factor + new Vector2(1024)) * (41f / (2048 * factor));
    public static Vector2 MapToWorld(Vector2 map, Vector2 offset, float factor) =>
        ((map - Vector2.One) * (2048 * factor / 41f) - new Vector2(1024))
        / factor - offset;
    internal static string Axis(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);
    public static string Text(Vector2 point, string? mapName = null) {
        var coordinates = Axis(point.X) + ", " + Axis(point.Y);
        return string.IsNullOrWhiteSpace(mapName) ? coordinates : mapName + " (" + coordinates + ")";
    }
}
