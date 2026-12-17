using System;
using System.Collections.Generic;
using System.Numerics;

namespace Atlas14.Rendering;

/// <summary>
/// Which pixels of a region map's zone-area texture are painted. Each zone on a region map (La Noscea, Thanalan …) is a
/// map-sized, mostly transparent texture (icons 63200+ / 62620+) with that zone's shape painted on it, so its bounding
/// box says nothing about where the zone is. The mask is a coarse grid of the texture's alpha (a cell is set when any
/// pixel in it is opaque), sampled by texture UV.
/// </summary>
public sealed class ZoneShapeMask {
    public const int DefaultCells = 256;
    public const byte DefaultThreshold = 32;

    private readonly bool[] cells;

    public int Width { get; }
    public int Height { get; }

    /// <summary>Painted cells. Smaller area = more specific zone (an airship landing inside a city).</summary>
    public int Area { get; }

    private ZoneShapeMask(bool[] cells, int width, int height, int area) {
        this.cells = cells;
        Width = width;
        Height = height;
        Area = area;
    }

    /// <summary>Builds a mask from 32-bit BGRA pixels (alpha in byte 3), as Lumina's TexFile.ImageData returns them.</summary>
    public static ZoneShapeMask? FromBgra(ReadOnlySpan<byte> bgra, int width, int height, int maxCells = DefaultCells,
        byte threshold = DefaultThreshold) {
        if (width <= 0 || height <= 0 || maxCells <= 0 || bgra.Length < (long)width * height * 4)
            return null;
        var cellsX = Math.Min(maxCells, width);
        var cellsY = Math.Min(maxCells, height);
        var grid = new bool[cellsX * cellsY];
        var area = 0;
        for (var y = 0; y < height; y++) {
            var cy = (int)((long)y * cellsY / height);
            var row = y * width * 4;
            for (var x = 0; x < width; x++) {
                if (bgra[row + x * 4 + 3] <= threshold)
                    continue;
                var index = cy * cellsX + (int)((long)x * cellsX / width);
                if (grid[index])
                    continue;
                grid[index] = true;
                area++;
            }
        }
        return new ZoneShapeMask(grid, cellsX, cellsY, area);
    }

    /// <summary>True when the texture is painted at this UV (0..1 across the drawn texture).</summary>
    public bool Contains(Vector2 uv) {
        if (!float.IsFinite(uv.X) || !float.IsFinite(uv.Y) || uv.X < 0 || uv.Y < 0 || uv.X >= 1 || uv.Y >= 1)
            return false;
        return cells[(int)(uv.Y * Height) * Width + (int)(uv.X * Width)];
    }

    /// <summary>UV of <paramref name="point"/> on a texture drawn from <paramref name="min"/> with <paramref name="size"/>.</summary>
    public static Vector2 Uv(Vector2 point, Vector2 min, Vector2 size) => (point - min) / size;
}

/// <summary>
/// Picks the one zone area under the mouse. Zone areas are drawn one at a time, so a frame collects every candidate and
/// the next frame acts on the winner: the zone whose painted shape is under the mouse, the smallest one when shapes
/// overlap (Limsa's three areas share one centre). One frame of lag, no hit at all off the painted shapes.
/// </summary>
public sealed class ZoneHover {
    public readonly record struct Candidate(uint Icon, uint Data, Vector2 Min, Vector2 Size, ZoneShapeMask Mask);

    private readonly List<Candidate> collecting = [];
    private int frame = int.MinValue;

    public (uint Icon, uint Data)? Winner { get; private set; }

    public void BeginFrame(int frameCount, Vector2 mouse) {
        if (frameCount == frame)
            return;
        frame = frameCount;
        Winner = Pick(collecting, mouse);
        collecting.Clear();
    }

    public void Observe(Candidate candidate) => collecting.Add(candidate);

    public bool IsWinner(uint icon, uint data) => Winner is { } winner && winner.Icon == icon && winner.Data == data;

    public static (uint Icon, uint Data)? Pick(IReadOnlyList<Candidate> candidates, Vector2 mouse) {
        Candidate? best = null;
        foreach (var candidate in candidates) {
            if (!candidate.Mask.Contains(ZoneShapeMask.Uv(mouse, candidate.Min, candidate.Size)))
                continue;
            if (best is null || candidate.Mask.Area < best.Value.Mask.Area)
                best = candidate;
        }
        return best is { } hit ? (hit.Icon, hit.Data) : null;
    }
}
