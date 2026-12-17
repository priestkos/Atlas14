using System.Numerics;
using Atlas14.Rendering;
using Xunit;

namespace Atlas14.Tests;

public class ZoneShapeTests {
    // A width x height BGRA image, opaque inside [x0, x1) x [y0, y1)
    private static byte[] Image(int width, int height, int x0, int y0, int x1, int y1) {
        var data = new byte[width * height * 4];
        for (var y = y0; y < y1; y++)
            for (var x = x0; x < x1; x++)
                data[(y * width + x) * 4 + 3] = 255;
        return data;
    }

    private static ZoneShapeMask Mask(int width, int x0, int y0, int x1, int y1, int cells = ZoneShapeMask.DefaultCells) =>
        ZoneShapeMask.FromBgra(Image(width, width, x0, y0, x1, y1), width, width, cells)!;

    [Fact]
    public void Painted_pixels_hit_and_transparent_ones_do_not() {
        var mask = Mask(8, 2, 2, 4, 4);
        Assert.Equal(4, mask.Area);
        Assert.True(mask.Contains(new Vector2(3.5f / 8)));
        Assert.False(mask.Contains(new Vector2(.5f / 8)));
        Assert.False(mask.Contains(new Vector2(6.5f / 8)));
        // The middle of the texture (where the old click target sat) is transparent here
        Assert.False(mask.Contains(new Vector2(.5f)));
    }

    [Fact]
    public void Faint_pixels_below_the_threshold_are_not_part_of_the_shape() {
        var data = Image(4, 4, 0, 0, 4, 4);
        for (var i = 3; i < data.Length; i += 4)
            data[i] = ZoneShapeMask.DefaultThreshold;
        Assert.Equal(0, ZoneShapeMask.FromBgra(data, 4, 4)!.Area);
    }

    [Fact]
    public void Downsampling_keeps_a_single_painted_pixel() {
        var mask = Mask(1024, 700, 300, 701, 301);
        Assert.Equal(256, mask.Width);
        Assert.Equal(1, mask.Area);
        Assert.True(mask.Contains(new Vector2(700.5f / 1024, 300.5f / 1024)));
        Assert.False(mask.Contains(new Vector2(720.5f / 1024, 300.5f / 1024)));
    }

    [Theory]
    [InlineData(-.01f, .5f)]
    [InlineData(.5f, 1f)]
    [InlineData(1.2f, .5f)]
    [InlineData(float.NaN, .5f)]
    [InlineData(.5f, float.PositiveInfinity)]
    public void Points_off_the_texture_never_hit(float u, float v) {
        Assert.False(Mask(8, 0, 0, 8, 8).Contains(new Vector2(u, v)));
    }

    [Fact]
    public void Bad_input_gives_no_mask() {
        Assert.Null(ZoneShapeMask.FromBgra(new byte[10], 4, 4));
        Assert.Null(ZoneShapeMask.FromBgra(new byte[64], 0, 4));
    }

    [Fact]
    public void Uv_maps_the_drawn_rectangle_to_zero_one() {
        Assert.Equal(new Vector2(.25f, .5f), ZoneShapeMask.Uv(new Vector2(150, 300), new Vector2(100, 200), new Vector2(200)));
    }

    // Limsa on the La Noscea map: the city's zones share one centre; a small zone sits inside a bigger one
    private static readonly ZoneHover.Candidate City = new(63201, 11, Vector2.Zero, new Vector2(100), Mask(100, 20, 20, 80, 80));
    private static readonly ZoneHover.Candidate Landing = new(63211, 74, Vector2.Zero, new Vector2(100), Mask(100, 45, 45, 55, 55));
    private static readonly ZoneHover.Candidate Field = new(63203, 15, Vector2.Zero, new Vector2(100), Mask(100, 80, 0, 100, 100));

    [Fact]
    public void The_smallest_shape_under_the_mouse_wins_whatever_the_draw_order() {
        Assert.Equal((63211u, 74u), ZoneHover.Pick([City, Landing, Field], new Vector2(50)));
        Assert.Equal((63211u, 74u), ZoneHover.Pick([Landing, City, Field], new Vector2(50)));
        Assert.Equal((63201u, 11u), ZoneHover.Pick([Landing, City, Field], new Vector2(30)));
        Assert.Equal((63203u, 15u), ZoneHover.Pick([City, Landing, Field], new Vector2(90, 10)));
    }

    [Fact]
    public void A_point_on_no_shape_picks_nothing() {
        Assert.Null(ZoneHover.Pick([City, Landing, Field], new Vector2(5, 5)));
        Assert.Null(ZoneHover.Pick([], new Vector2(50)));
    }

    [Fact]
    public void Shapes_are_tested_where_they_are_drawn() {
        var moved = City with { Min = new Vector2(1000, 1000) };
        Assert.Null(ZoneHover.Pick([moved], new Vector2(50)));
        Assert.Equal((63201u, 11u), ZoneHover.Pick([moved], new Vector2(1050)));
    }

    [Fact]
    public void Winner_comes_from_the_previous_frame_and_is_computed_once_per_frame() {
        var hover = new ZoneHover();
        hover.BeginFrame(1, new Vector2(50));
        hover.Observe(City);
        hover.Observe(Landing);
        Assert.Null(hover.Winner);

        hover.BeginFrame(2, new Vector2(50));
        Assert.True(hover.IsWinner(63211, 74));
        Assert.False(hover.IsWinner(63201, 11));
        hover.Observe(City);
        hover.BeginFrame(2, new Vector2(30)); // same frame: no re-pick
        Assert.True(hover.IsWinner(63211, 74));

        hover.BeginFrame(3, new Vector2(30));
        Assert.True(hover.IsWinner(63201, 11));
        hover.BeginFrame(4, new Vector2(30)); // nothing observed in frame 3
        Assert.Null(hover.Winner);
    }
}
