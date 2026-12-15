using System;
using System.Numerics;
#if GRATIS_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Gratis.Rendering;

public sealed partial class MapAssistance {
    private const float PanelPadding = 12;

    internal static Vector2 ConstrainPanel(Vector2 position, Vector2 size) {
        var (min, max) = Classes.MapShape.Bounds(ImGui.GetWindowPos(), ImGui.GetWindowSize());
        if (MapDrawContext.Current.Config.MapCircle) {
            var inset = (max - min) * .14644661f;
            min += inset;
            max -= inset;
        }
        var margin = new Vector2(GratisTheme.Inset * GratisTheme.ChromeScale);
        return Vector2.Clamp(position, min + margin, Vector2.Max(min + margin, max - size - margin));
    }

    internal void Panel(string id, Vector2 pos, Vector2 size, Action content, bool scroll = false,
        bool interactive = true, Vector2? pivot = null, bool mousePassthrough = false,
        float padding = PanelPadding, bool resetScroll = false, bool fadeScrollbar = true, bool flattenNavigation = false) {
        if (interactive && !mousePassthrough)
            panelBounds.Add((pos, pos + size));
        var alpha = UiMotion.Visibility(ImGui.GetID(id), interactive);
        var s = GratisTheme.ChromeScale;
        using var font = MapDrawContext.Current.GetChromeFont(GratisTheme.TextSize * s, ChromeFontRole.Body)?.Push();
        var cursor = ImGui.GetCursorPos();
        using (new UiMotion.VisualScope(ImGui.GetWindowDrawList(), pivot ?? pos, alpha,
            UiMotion.Full ? new Vector2(0, (1 - alpha) * 6 * s) : Vector2.Zero,
            UiMotion.Full ? .97f + .03f * alpha : 1))
            MapWindowDrawing.DrawSurface(ImGui.GetWindowDrawList(), pos, pos + size, GratisTheme.Radius.Card * s,
                surfaceOpacity: 1);
        ImGui.SetCursorScreenPos(pos);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(padding) * s);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, GratisTheme.Radius.Card * s);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, GratisTheme.Radius.Control * s);
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, GratisTheme.Radius.Pill(new(ImGui.GetStyle().ScrollbarSize)));
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, GratisTheme.Radius.Inner(GratisTheme.Radius.Control * s, 2 * s));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8, 4) * s);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Vector4.Zero);
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(.25f, .48f, .56f, .26f));
        ImGui.PushStyleColor(ImGuiCol.Text, GratisTheme.Primary);
        try {
            var flags = ImGuiWindowFlags.NoBackground
                | ImGuiWindowFlags.NoScrollWithMouse
                | (scroll ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar)
                | (interactive ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs)
                | (mousePassthrough ? ImGuiWindowFlags.NoMouseInputs : ImGuiWindowFlags.None);
            var bar = fadeScrollbar ? UiMotion.ScrollbarBegin(id, flags) : 0;
#if GRATIS_PREVIEW
            var child = ImGuiChildFlags.AlwaysUseWindowPadding;
            if (flattenNavigation) child |= ImGuiChildFlags.NavFlattened;
            var visible = ImGui.BeginChild(id, size, child, flags);
#else
            if (flattenNavigation) flags |= ImGuiWindowFlags.NavFlattened;
            var visible = ImGui.BeginChild(id, size, false, flags | ImGuiWindowFlags.AlwaysUseWindowPadding);
#endif
            UiMotion.ScrollbarEnd(bar, visible);
            if (visible) {
                using var motion = new UiMotion.VisualScope(ImGui.GetWindowDrawList(), pivot ?? pos, alpha,
                    UiMotion.Full ? new Vector2(0, (1 - alpha) * 6 * s) : Vector2.Zero,
                    UiMotion.Full ? .97f + .03f * alpha : 1);
                if (scroll) {
                    UiMotion.ScrollList(resetScroll);
                    if (resetScroll && ImGui.GetScrollY() > 0)
                        ImGui.SetCursorPosY(ImGui.GetCursorPosY() + ImGui.GetScrollY());
                }
                ImGui.BeginDisabled(!interactive);
                content();
                ImGui.EndDisabled();
                if (interactive && !mousePassthrough
                    && (ImGui.IsWindowHovered() || ImGui.IsWindowFocused() && ImGui.IsAnyItemActive())) {
                    InputActive = true;
                    MapDrawContext.Current.Chrome.Reveal(ImGui.GetTime());
                }
            }
            ImGui.EndChild();
            ImGui.SetCursorPos(cursor);
            ImGui.Dummy(Vector2.Zero);
        }
        finally { ImGui.PopStyleColor(3); ImGui.PopStyleVar(6); }
    }
}
