using System.Numerics;

namespace Atlas14.Rendering;

public static class MapCoordinateDrawing {
    public static void Draw(Vector2 character, bool showCharacter, Vector2? cursor) {
        var context = MapDrawContext.Current;
        if (!context.Config.ShowCoordinateBar)
            return;
        MapWindowDrawing.DrawCoordinates(showCharacter ? character : null, cursor);
        CoordinateCopy.Draw(showCharacter ? character : null, cursor);
    }
}
