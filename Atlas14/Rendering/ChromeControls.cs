using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public static partial class ChromeControls {
    private static MapDrawContext? hoverContext;
    private static Vector4 hoverBounds;
    private static double hoverBegan;
    private static int hoverFrame = -2;
    public static Vector4 LastTooltipBounds { get; private set; }
    public static Vector4 LastTooltipAnchor { get; private set; }
    public static double LastTooltipTime { get; private set; }

    public static bool Button(string id, Vector2 size) {
        ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0);
        ImGui.PushStyleColor(ImGuiCol.Button, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.Text, Vector4.Zero);
        var clicked = ImGui.Button(id, size);
        UiMotion.ItemId(id);
        ImGui.PopStyleColor(4);
        ImGui.PopStyleVar();
        return clicked;
    }

    public static void Feedback(ImDrawListPtr list, Vector2 min, Vector2 max, bool selected = false, bool fill = true,
        float? scale = null, float? radius = null, bool tonal = false) {
        if (!ImGui.IsItemVisible())
            return;
        var s = scale ?? AtlasTheme.ChromeScale;
        var r = radius ?? AtlasTheme.Radius.Control * s;
        var hovered = UiMotion.Value(UiMotion.Item, 1, ImGui.IsItemHovered() ? 1 : 0, initial: 0);
        var pressed = UiMotion.Value(UiMotion.Item, 2, ImGui.IsItemActive() ? 1 : 0, initial: 0);
        var active = UiMotion.Value(UiMotion.Item, 6, selected ? 1 : 0);
        var focus = UiMotion.Value(UiMotion.Item, 7, ImGui.IsItemFocused() && ImGui.GetIO().NavVisible ? 1 : 0,
            initial: 0);
        if (fill && (tonal || hovered > 0 || pressed > 0 || active > 0)) {
            var scheme = SettingsColours.Scheme;
            var strength = MathF.Max(KosLib.MaterialKos.Hover * hovered, KosLib.MaterialKos.Press * pressed);
            var color = tonal
                ? KosLib.KosColor.Over(scheme.OnSecondaryContainer with { W = strength },
                    Vector4.Lerp(scheme.SecondaryContainer, scheme.SurfaceContainer, active))
                : Vector4.Lerp(scheme.OnSurface with { W = strength }, scheme.SecondaryContainer, active);
            list.AddRectFilled(min + new Vector2(s), max - new Vector2(s),
                ImGui.GetColorU32(color),
                AtlasTheme.Radius.Inner(r, s));
        }
        if (focus > 0)
            list.AddRect(min + new Vector2(2 * s), max - new Vector2(2 * s),
                ImGui.GetColorU32(AtlasTheme.Crystal with { W = focus }),
                AtlasTheme.Radius.Inner(r, 2 * s),
                ImDrawFlags.None, s);
    }

    public static bool IconButton(string id, char glyph, string label, Vector2 size, float? scale = null,
        Vector4? windowBounds = null, float? radius = null, bool selected = false, Vector4? iconColor = null) {
        var pos = ImGui.GetCursorScreenPos();
        var clicked = Button(id, size);
        var list = ImGui.GetWindowDrawList();
        var s = scale ?? AtlasTheme.ChromeScale;
        using var motion = UiMotion.Control(list, pos, pos + size);
        Feedback(list, pos, pos + size, selected, scale: s, radius: radius);
        AtlasIcons.Draw(list, pos + size / 2, glyph, iconColor ?? AtlasTheme.Secondary, AtlasTheme.IconSize * s);
        Tooltip(label, scale: s, windowBounds: windowBounds);
        return clicked;
    }

    public static void Tooltip(string label, string? shortcut = null, float? scale = null,
        Vector4? windowBounds = null, string? meta = null, HintRow[]? rows = null, bool allowDisabled = false,
        bool keyboardFocus = false, Vector4? avoid = null) {
        if (label.Length == 0 && meta == null && rows == null)
            return;
        var focused = keyboardFocus || ImGui.IsItemFocused() && ImGui.GetIO().NavVisible;
        if (!ImGui.IsItemHovered(allowDisabled ? ImGuiHoveredFlags.AllowWhenDisabled : ImGuiHoveredFlags.None) && !focused)
            return;
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        var bounds = new Vector4(min.X, min.Y, max.X, max.Y);
        var now = ImGui.GetTime();
        var frame = ImGui.GetFrameCount();
        if (!ReferenceEquals(hoverContext, MapDrawContext.Current) || hoverBounds != bounds || hoverFrame < frame - 1) {
            hoverContext = MapDrawContext.Current;
            hoverBounds = bounds;
            hoverBegan = now;
        }
        hoverFrame = frame;
        if (now - hoverBegan < .4)
            return;
        var s = scale ?? AtlasTheme.ChromeScale;
        using var style = PopupSurface.Push(PopupFaces.Chrome, scale: s);
        using var font = MapDrawContext.Current.GetChromeFont(AtlasTheme.SmallTextSize * s,
            ChromeFontRole.Body)?.Push();
        var viewport = ImGui.GetWindowViewport();
        var region = windowBounds
            ?? new Vector4(viewport.Pos.X, viewport.Pos.Y, viewport.Pos.X + viewport.Size.X,
                viewport.Pos.Y + viewport.Size.Y);
        var regionMin = new Vector2(region.X, region.Y);
        var regionMax = new Vector2(region.Z, region.W);
        if (meta == null && rows == null && string.IsNullOrEmpty(shortcut) && label.IndexOf('\n') is var split and > 0) {
            meta = label[(split + 1)..];
            label = label[..split];
        }
        var text = string.IsNullOrEmpty(shortcut) ? label : label + "  " + shortcut;
        var padding = ImGui.GetStyle().WindowPadding;
        var wrap = MathF.Max(1, MathF.Min(360 * s, regionMax.X - regionMin.X - padding.X * 2));
        if (avoid != null && windowBounds == null) {
            var (minWork, maxWork) = ChromeLayout.PopoverBounds();
            wrap = MathF.Max(1, MathF.Min(wrap, maxWork.X - minWork.X - (padding.X + s) * 2 - 2));
        }
        var card = meta != null || rows != null;
        var size = (card ? HintCard.Measure(label, meta, rows, wrap, s) : ImGui.CalcTextSize(text, false, wrap))
            + padding * 2 + new Vector2(2, 2) * s;
        if (avoid is { } drawer) {
            var (workMin, workMax) = ChromeLayout.PopoverBounds();
            var placement = ChromePopoverMath.PlaceOutside(bounds, drawer, size, Vector2.Max(regionMin, workMin),
                Vector2.Min(regionMax, workMax), 4 * s);
            if (placement == Vector4.Zero) {
                placement = ChromePopoverMath.PlaceOutside(bounds, drawer, size, workMin, workMax, 4 * s);
                if (placement == Vector4.Zero)
                    return;
            }
            LastTooltipBounds = placement;
        }
        else
            LastTooltipBounds = ChromePopoverMath.Place(bounds, size, regionMin, regionMax, 4 * s);
        LastTooltipAnchor = bounds;
        LastTooltipTime = now;
        if (card)
            UiMotion.TooltipCard(label, meta, rows, LastTooltipBounds, wrap, s);
        else
            UiMotion.TooltipText(text, LastTooltipBounds, wrap, s);
    }

    public static string FitLabel(string text, float width) {
        if (ImGui.CalcTextSize(text).X <= width + .5f)
            return text;
        const string ellipsis = "\u2026";
        if (ImGui.CalcTextSize(ellipsis).X > width)
            return "";
        var length = text.Length;
        while (length > 0) {
            length--;
            if (length > 0 && char.IsLowSurrogate(text[length]))
                length--;
            if (ImGui.CalcTextSize(text[..length] + ellipsis).X <= width)
                return text[..length] + ellipsis;
        }
        return ellipsis;
    }
}
