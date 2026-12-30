using System;
using Dalamud.Bindings.ImGui;
using Atlas14.Classes;

namespace Atlas14.Rendering;

public static class MapTextureDrawing {
    public static void DrawMapImage(DrawTexture texture, float scale) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.Texture);
        var size = texture.Size * scale;
        var rounding = MapShape.Rounding(ImGui.GetWindowSize());
        if (MapShape.FeatherWidth > 0 || rounding > 0) {
            var origin = ImGui.GetCursorScreenPos();
            ImGui.Dummy(size);
            FeatheredMapDrawing.Draw(ImGui.GetWindowDrawList(), texture, origin, size, ImGui.GetWindowPos(),
                ImGui.GetWindowPos() + ImGui.GetWindowSize(), rounding, MathF.Max(.5f, MapShape.FeatherWidth));
            return;
        }
        ImGui.Image(texture.Handle, size);
    }
}
