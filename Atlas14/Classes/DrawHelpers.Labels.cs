using System.Numerics;
using Dalamud.Bindings.ImGui;
using SeString = Dalamud.Game.Text.SeStringHandling.SeString;
using Atlas14.Rendering;

namespace Atlas14.Classes;

public static partial class DrawHelpers {
    public static void DrawText(MarkerInfo marker, SeString text) => DrawText(marker, text.ToString());

    public static void DrawText(MarkerInfo marker, string text) {
        using var benchmark = BenchmarkProbe.Measure(BenchmarkSection.Label);
        var pixels = 96 * marker.Scale;
        using var font = MapDrawContext.Current.GetChromeFont(pixels, ChromeFontRole.Body)?.Push();
        var size = TextDrawing.Measure(text, pixels: pixels);
        var position = TextDrawing.Snap(marker.Position + marker.Offset + ImGui.GetWindowPos() - size / 2);
        if (!MapShape.ContainsSymbol(position + size / 2, size / 2 + Vector2.One))
            return;
        if (!LabelLayout.Place(ref position, size, MapDrawContext.Current.Config.HideOverlappingLabels,
                text.GetHashCode() | 1))
            return;
        var list = ImGui.GetWindowDrawList();
        for (var x = -1; x <= 1; x++)
            for (var y = -1; y <= 1; y++)
                if (x != 0 || y != 0)
                    TextDrawing.Draw(list, position + new Vector2(x, y), ImGui.GetColorU32(new Vector4(0, 0, 0, .9f)),
                        text, pixels: pixels);
        TextDrawing.Draw(list, position, ImGui.GetColorU32(MapDrawContext.Current.Config.MapLabelColor), text,
            pixels: pixels);
        // A place name that links to another map (the "Thanalan" at the foot of La Noscea) opens it when clicked
        if (marker is { OnLeftClicked: not null, IconFamily: MarkerIconFamily.Exit }
            && !MapDrawContext.Current.WindowMoveInputBlocked) {
            ImGui.SetCursorScreenPos(position);
            ImGui.Dummy(size);
            if (ImGui.IsItemHovered())
                ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
            ProcessInteractions(marker, clickOnRelease: true);
            DrawTooltip(marker);
        }
    }
}
