using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public static partial class MapToolbarDrawing {
    private static readonly MenuRowCache[] NavigationRows = [
        new("##navigation-Locate player"), new("##navigation-Centre map"),
        new("##navigation-Parent map"), new("##navigation-Map layers"),
        new("##navigation-FATEs"), new("##navigation-Quests"), new("##navigation-Flag history"),
    ];

    private static readonly MenuRowCache SearchRow = new("##navigation-Search");
    private static readonly MenuRowCache SettingsRow = new("##navigation-Settings");
    private static readonly MenuRowCache CloseRow = new("##navigation-Close");

    private static void DrawMapMenu(Action<ToolbarAction> activate, int count) {
        var context = MapDrawContext.Current;
        ToolbarAction? selected = null;
        using var style = PopupSurface.Push(PopupFaces.Chrome);
        using var font = context.GetChromeFont(TextDrawing.SettingsPixels(AtlasTheme.TextSize * AtlasTheme.ChromeScale),
            ChromeFontRole.Body)?.Push();
        var s = AtlasTheme.ChromeScale;
        var (min, max) = ChromeLayout.PopoverBounds();
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        var rows = NavigationRows.Length + (count < FullButtonCount ? 4 - count : 0);
        var height = 2 * ImGui.GetStyle().WindowPadding.Y + ImGui.GetFrameHeight() + 1
            + rows * AtlasTheme.ControlHeight * s + (rows + 4) * spacing + 1
            + (count < FullButtonCount ? spacing + 1 : 0);
        var size = Vector2.Min(new Vector2(240 * s, MathF.Ceiling(height)), max - min);
        var anchor = LastBounds.Z > LastBounds.X ? LastBounds : ButtonBounds[1];
        var b = ChromePopoverMath.Place(anchor, size, min, max, AtlasTheme.Gap * s);
        var popup = UiMotion.Popup(MapMenu, !ImGui.IsKeyPressed(ImGuiKey.Escape, false), new(b.X, b.Y), size);
        if (!popup.Visible)
            return;
        try {
            UiMotion.Scroll();
            MapMenuOpen = popup.Interactive;
            context.Chrome.Reveal(ImGui.GetTime());
            ImGui.SetNextItemWidth(-1);
            if (LensDrawing.DrawSelector(context.Config))
                context.SaveConfig();
            ImGui.Separator();
            if (NavigationItem("Locate player", AtlasIcons.LocateFixed, NavigationRows[0])) {
                activate(ToolbarAction.CenterPlayer);
                ImGui.CloseCurrentPopup();
            }
            if (NavigationItem("Centre map", AtlasIcons.LayoutGrid, NavigationRows[1])) {
                activate(ToolbarAction.CenterMap);
                ImGui.CloseCurrentPopup();
            }
            if (NavigationItem("Parent map", AtlasIcons.ArrowUp, NavigationRows[2])) {
                activate(ToolbarAction.Parent);
                ImGui.CloseCurrentPopup();
            }
            if (NavigationItem("Map layers", AtlasIcons.Layers, NavigationRows[3]))
                selected = ToolbarAction.Layers;
            ImGui.Separator();
            if (NavigationItem("FATEs", AtlasIcons.Swords, NavigationRows[4])) {
                ImGui.CloseCurrentPopup();
                activate(ToolbarAction.Fates);
            }
            if (NavigationItem("Quests", AtlasIcons.BookOpen, NavigationRows[5])) {
                ImGui.CloseCurrentPopup();
                activate(ToolbarAction.Quests);
            }
            if (NavigationItem("Flag history", AtlasIcons.Flag, NavigationRows[6])) {
                ImGui.CloseCurrentPopup();
                activate(ToolbarAction.FlagHistory);
            }
            if (count < FullButtonCount)
                ImGui.Separator();
            if (count == 1 && NavigationItem("Search places", AtlasIcons.Search, SearchRow))
                selected = ToolbarAction.Search;
            if (count < FullButtonCount && NavigationItem("Settings", AtlasIcons.Settings, SettingsRow))
                selected = ToolbarAction.Settings;
            if (count < 3 && NavigationItem("Close map", AtlasIcons.X, CloseRow))
                selected = ToolbarAction.Close;
            if (popup.Interactive && selected.HasValue)
                ImGui.CloseCurrentPopup();
        }
        finally { popup.Dispose(); }
        if (popup.Interactive && selected is { } action)
            activate(action);
    }

    private static bool NavigationItem(string label, char glyph, MenuRowCache cache) {
        var row = new MenuRow(cache, new(RowFaces.Navigation, AtlasTheme.ChromeScale, Icon: glyph));
        row.Draw(label);
        return row.Clicked;
    }
}
