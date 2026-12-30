using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public static partial class MapToolbarDrawing {
    private readonly record struct ToolbarSize(string Surface, ChromeAnchor Anchor, float Width, float Height,
        int Count, bool Compact, bool SmallSearch, bool FullBand, float SearchWidth);

    private static int ButtonCount(float available, float scale, bool compact, float searchWidth) {
        if (available < CollapsedWidth(2) * scale)
            return 1;
        var preferred = compact ? 3 : FullButtonCount;
        return available < CollapsedWidth(preferred) * scale + searchWidth ? 2 : preferred;
    }

    private static int ButtonIndex(int count, int index) => (count, index) switch {
        (1, _) => 1, // Lens owns the map menu, including overflow actions.
        (3, 2) => 6, // Close
        _ => index,
    };

    private static ToolbarSize? MeasureSegmented(PaletteOverlay? palette) {
        var context = MapDrawContext.Current;
        var scale = AtlasTheme.ChromeScale;
        var (safeMin, safeMax) = ChromeLayout.ToolbarSafeBounds();
        var available = safeMax.X - safeMin.X;
        var fullWidth = CollapsedWidth(FullButtonCount) * scale;
        var searchWidth = palette?.InlineWidth(scale) ?? 0;
        var searching = palette?.IsOpen == true;
        var collapsedCount = ButtonCount(available, scale, available < fullWidth, 0);
        var singleButton = collapsedCount == 1;
        if (palette != null) {
            palette.SetPanelSearch(available < (CollapsedWidth(2) + 72) * scale);
            if (palette.PanelSearch) {
                if (searching)
                    return null;
                searchWidth = 0;
            }
        }
        var targetSearchWidth = searching ? 240 * scale : searchWidth;
        var centerAllowance = 2 * (AtlasTheme.ToolbarCenterMargin - AtlasTheme.Inset) * scale;
        var compact = available < fullWidth + targetSearchWidth;
        if (!ReferenceEquals(searchContext, context)) {
            searchContext = context;
            compactDuringSearch = compact;
        }
        if (searching)
            compactDuringSearch = compact;
        else if (searchWidth > 1)
            compact = compactDuringSearch;
        var count = ButtonCount(available, scale, compact, targetSearchWidth);
        searchWidth = MathF.Min(searchWidth, MathF.Max(0, available - CollapsedWidth(count) * scale));
        var contentWidth = MathF.Max(CollapsedWidth(collapsedCount) * scale,
            CollapsedWidth(count) * scale + searchWidth);
        var anchor = context.Config.ToolbarAnchor;
        var effectiveAnchor = anchor == ChromeAnchor.TopCenter
            && available < MathF.Max(fullWidth, contentWidth) + centerAllowance
            ? ChromeAnchor.TopLeft : anchor;
        var fullBand = !singleButton && !context.Config.SegmentedToolbar;
        var width = fullBand ? available : contentWidth;
        if (fullBand && effectiveAnchor == ChromeAnchor.TopCenter)
            width -= centerAllowance;
        var smallSearch = singleButton && (available < AtlasTheme.ToolbarHeight * scale
            || safeMax.Y - safeMin.Y < (AtlasTheme.ToolbarHeight + AtlasTheme.Gap + BottomCardsDrawing.Height) * scale);
        var height = (smallSearch ? 24 : AtlasTheme.ToolbarHeight) * scale;
        if (smallSearch)
            width = height;
        var surface = smallSearch ? "compact-search" : singleButton ? "search" : "toolbar";
        return new(surface, effectiveAnchor, width, height, count, compact, smallSearch, fullBand, searchWidth);
    }

    internal static Vector4 ReturningToolbarBounds() {
        if (MeasureSegmented(null) is not { } bar)
            return default;
        var bounds = ChromeLayout.Place(bar.Surface, new(bar.Width, bar.Height), bar.Anchor);
        ChromeLayout.Release(bar.Surface);
        return bounds;
    }

    private static void DrawSegmented(Action<ToolbarAction> activate, Action drawLayersContextMenu,
        PaletteOverlay? palette) {
        if (MeasureSegmented(palette) is not { } bar)
            return;
        var (surface, anchor, width, height, count, compact, smallSearch, fullBand, searchWidth) = bar;
        var context = MapDrawContext.Current;
        var scale = AtlasTheme.ChromeScale;
        var searching = palette?.IsOpen == true;
        EffectiveAnchor = anchor;
        var bounds = ChromeLayout.Place(surface, new Vector2(width, height), EffectiveAnchor);
        if (bounds == Vector4.Zero) {
            if (searching)
                palette!.SetPanelSearch(true);
            return;
        }
        var surfaceList = ImGui.GetWindowDrawList();
        var surfaceOrigin = ChromeLayout.Position(bounds);
        ImGui.SetCursorScreenPos(surfaceOrigin);
        ImGui.Dummy(Vector2.Zero);
        ImGui.SetCursorScreenPos(surfaceOrigin);
        LastBounds = bounds;
        ImGui.PushStyleColor(ImGuiCol.ChildBg, Vector4.Zero);
        var visible = ImGui.BeginChild("toolbar_child", new Vector2(width, height));
        try {
            if (!visible)
                return;
            var origin = ImGui.GetWindowPos();
            var list = ImGui.GetWindowDrawList();
            MapWindowDrawing.DrawSurface(surfaceList, surfaceOrigin, surfaceOrigin + new Vector2(width, height),
            AtlasTheme.Radius.Card * scale, chromeId: "Toolbar");
            var inset = smallSearch ? 0 : 4 * scale;
            var x = inset;
            var divider = 0;
            for (var index = 0; index < count; index++) {
                var buttonIndex = ButtonIndex(count, index);
                var (id, action, tooltip) = Buttons[buttonIndex];
                var separated = index > 0 && !(buttonIndex == 2 && !compact);
                if (fullBand && (count == FullButtonCount ? buttonIndex == 5 : index == 1))
                    x = MathF.Max(x, width - 4 * scale - (count - index) * AtlasTheme.ControlHeight * scale
                        - (count - index - 1) * DividerSpace * scale - (separated ? DividerSpace * scale : 0));
                if (separated) {
                    var spacing = DividerSpace * scale;
                    var dx = origin.X + x + spacing / 2;
                    list.AddLine(new(dx, origin.Y + 13 * scale), new(dx, origin.Y + 31 * scale),
                        ImGui.GetColorU32(AtlasTheme.Border), scale);
                    DividerBounds[divider++] = new(dx - scale / 2, origin.Y + 13 * scale, dx + scale / 2,
                        origin.Y + 31 * scale);
                    x += spacing;
                }
                var radius = AtlasTheme.Radius.Inner(AtlasTheme.Radius.Card * scale, 4 * scale);
                var min = origin + new Vector2(x, inset);
                var buttonSize = new Vector2(height - 2 * inset);
                ButtonBounds[buttonIndex] = new(min.X, min.Y, min.X + buttonSize.X, min.Y + buttonSize.Y);
                var active = action == ToolbarAction.Follow && context.Config.FollowingPlayer
                    || id == "Lens" && (ImGui.IsPopupOpen(MapMenu) || ImGui.IsPopupOpen("Atlas_Show_Layers"))
                    || id == "Filters" && FilterBarDrawing.PopoverOpen;
                ImGui.SetCursorScreenPos(min);
                var buttonId = ButtonIds[buttonIndex];
                context.Trace?.Widget(ImGui.GetID(buttonId));
                var clicked = ChromeControls.Button(buttonId, buttonSize);
                var hovered = ImGui.IsItemHovered();
                using var press = UiMotion.Control(list, min, min + buttonSize);
                var lift = UiMotion.Value(UiMotion.Item, 1, hovered ? 1 : 0, initial: 0);
                var chosen = UiMotion.Value(UiMotion.Item, 6, active ? 1 : 0);
                if (chosen > 0 || lift > 0)
                    list.AddRectFilled(min, min + buttonSize,
                        ImGui.GetColorU32(Vector4.Lerp(new Vector4(1, 1, 1, .06f * lift),
                            context.Config.AccentColor with { W = .12f }, chosen)),
                        radius);
                ChromeControls.Feedback(list, min, min + buttonSize, active,
                    fill: false, radius: radius);
                var ink = active ? context.Config.AccentColor : AtlasTheme.Primary;
                if (id == "Lens" && count < FullButtonCount) {
                    tooltip = "Map menu: FATEs, quests, flag history and settings";
                    var center = min + buttonSize / 2;
                    for (var line = -1; line <= 1; line++) {
                        var mid = center + new Vector2(0, line * 5 * scale);
                        list.AddLine(mid - new Vector2(8 * scale, 0), mid + new Vector2(8 * scale, 0),
                            ImGui.GetColorU32(ink), 2 * scale);
                    }
                    GlyphBounds[buttonIndex] = new(center.X - 8 * scale, center.Y - 6 * scale,
                        center.X + 8 * scale, center.Y + 6 * scale);
                }
                else
                    DrawToolbarGlyph(list, min + buttonSize / 2, buttonIndex, action, ink, scale);
                var news = UiMotion.Value(UiMotion.Item, 14,
                    id == "Settings" && TweakNews.HasUnseen(context.Config) ? 1 : 0, InterfaceMotionTokens.Standard,
                    initial: 0);
                if (news > 0)
                    Pill.Draw(list, min, "", PillFaces.SettingsDot, scale, alpha: news);
                if (id == "Filters" && FilterBarDrawing.ActiveCount > 0)
                    Pill.Draw(list, min, "", PillFaces.FilterDot, scale);
                ChromeControls.Tooltip(tooltip, windowBounds: WindowBounds,
                    meta: id == "Filters" && FilterBarDrawing.TriggerLabel.Length > 0
                        ? FilterBarDrawing.TriggerLabel
                        : id == "Settings" && news > .5f ? "New changes to read" : null);
                if (clicked) {
                    if (id != "Search" && palette?.IsOpen == true)
                        palette.Close(false);
                    if (id == "Lens")
                        ImGui.OpenPopup(MapMenu);
                    else if (id == "Filters") {
                        FilterBarDrawing.TogglePopover();
                    }
                    else if (id == "Search" && palette?.IsOpen == true)
                        palette.Close();
                    else
                        activate(action);
                }
                x += buttonSize.X;
                if (id == "Search" && searchWidth > 1 && palette != null) {
                    if (!searching)
                        ClosingSearchBounds = new(origin.X + x, origin.Y + 4 * scale, origin.X + x + searchWidth,
                            origin.Y + 4 * scale + buttonSize.Y);
                    palette.DrawInline(origin + new Vector2(x, 4 * scale), new Vector2(searchWidth, buttonSize.Y));
                    x += searchWidth;
                }
                if (id == "Lens") {
                    DrawMapMenu(activate, count);
                    if (ImGui.IsPopupOpen("Atlas_Show_Layers"))
                        context.Chrome.Reveal(ImGui.GetTime());
                    using var menuStyle = PopupSurface.Push(PopupFaces.Chrome);
                    using var menuFont = context.GetChromeFont(AtlasTheme.TextSize * scale,
                        ChromeFontRole.Body)?.Push();
                    drawLayersContextMenu();
                }
            }
        }
        finally { ImGui.EndChild(); ImGui.PopStyleColor(); }
    }
}
