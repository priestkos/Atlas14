using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public static partial class MapToolbarDrawing {
    private const float MinLocationText = 48;
    internal const float MaxLocationBandWidth = 760;
    private static readonly ActionLabelCache locationLabel = new();

    public static bool LocationInToolbar(MapDrawingConfig config) => config.LocationPlacement == LocationPlacement.InToolbar
        && config.ShowTitleOnMap && !config.MapCircle;

    private static bool FitLocation(float lead, float separator, float place, float available, string primary,
        out bool showLead, out string fitted) {
        showLead = false;
        fitted = primary;
        if (lead > 0 && lead + separator + place <= available + .5f) {
            showLead = true;
            return true;
        }
        if (place <= available + .5f)
            return true;
        fitted = locationLabel.Fit(primary, available);
        return fitted.Length > 1;
    }

    private static void DrawAtlasLocation(ImDrawListPtr list, MapDrawContext context, float scale, Vector2 origin,
        float left, float right) {
        var (region, secondary, primary) = BottomCardsDrawing.ToolbarLines(context.Config);
        if (primary.Length == 0)
            return;
        var pad = 8 * scale;
        var available = right - left - pad - MathF.Max(pad, LocationMenuDrawing.UpReserve(scale));
        if (available < MinLocationText * scale)
            return;
        var lead = region.Length > 0 ? secondary.Length > 0 ? region + " - " + secondary : region : secondary;
        float leadWidth = 0, placeWidth, bodySize, separator;
        using (context.GetChromeFont(AtlasTheme.TextSize * scale, ChromeFontRole.Body)?.Push()) {
            if (lead.Length > 0)
                leadWidth = ImGui.CalcTextSize(lead).X;
            placeWidth = ImGui.CalcTextSize(primary).X;
            separator = 10 * scale;
            bodySize = ImGui.GetFontSize();
        }
        bool showLead;
        string fitted;
        using (context.GetChromeFont(AtlasTheme.TextSize * scale, ChromeFontRole.Body)?.Push()) {
            if (!FitLocation(leadWidth, separator, placeWidth, available, primary, out showLead, out fitted))
                return;
        }
        var top = origin.Y + 4 * scale;
        var height = AtlasTheme.ControlHeight * scale;
        var centre = top + height / 2;
        var x = left + pad;
        using (context.GetChromeFont(AtlasTheme.TextSize * scale, ChromeFontRole.Body)?.Push()) {
            var y = MathF.Round(centre - bodySize / 2);
            if (showLead) {
                list.AddText(new(x, y), ImGui.GetColorU32(AtlasTheme.Secondary), lead);
                x += leadWidth + separator;
            }
            list.AddText(new(x, y), ImGui.GetColorU32(AtlasTheme.Primary), fitted);
        }
        var cut = !showLead && lead.Length > 0 || fitted != primary;
        var card = new Vector4(left, top, right, top + height);
        ImGui.SetCursorScreenPos(new(left, top));
        LocationMenuDrawing.Draw(card, primary, region, secondary, cut);
    }
}
