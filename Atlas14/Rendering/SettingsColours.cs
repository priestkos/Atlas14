#nullable enable
using System.Numerics;

using KosLib;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace Atlas14.Rendering;

internal static class SettingsColours
{
    public static MaterialScheme Scheme { get; } = MaterialKos.Scheme(KosAccent.KosMos, false)!;
    private static readonly (ImGuiCol, Vector4)[] Slots = Build(Scheme);
    internal static readonly (ImGuiCol, Vector4)[] PopupControls = global::System.Array.FindAll(Slots, pair =>
        pair.Item1 is ImGuiCol.Text or ImGuiCol.TextDisabled or ImGuiCol.Border or ImGuiCol.CheckMark
            or ImGuiCol.FrameBg or ImGuiCol.FrameBgHovered or ImGuiCol.FrameBgActive
            or ImGuiCol.Header or ImGuiCol.HeaderHovered or ImGuiCol.HeaderActive
            or ImGuiCol.Button or ImGuiCol.ButtonHovered or ImGuiCol.ButtonActive);

    private static (ImGuiCol, Vector4)[] Build(MaterialScheme s)
    {
        Vector4 State(Vector4 under, Vector4 ink, float a) => KosColor.Over(ink with { W = a }, under);
        Vector4 Clear(Vector4 c) => c with { W = 0 };
        var (bg, ink) = (s.Surface, s.OnSurface);

        (ImGuiCol, Vector4)[] window =
        [
            (ImGuiCol.WindowBg, bg with { W = s.Surface.W }),
            (ImGuiCol.ChildBg, Clear(bg)),
            (ImGuiCol.PopupBg, s.SurfaceContainer with { W = 0.98f }),
            (ImGuiCol.MenuBarBg, s.SurfaceContainer),
            (ImGuiCol.TitleBg, s.SurfaceContainerLow),
            (ImGuiCol.TitleBgActive, s.SurfaceContainerHigh),
            (ImGuiCol.TitleBgCollapsed, s.SurfaceContainerLow with { W = 0.75f }),
            (ImGuiCol.Text, ink),
            (ImGuiCol.TextDisabled, s.OnSurfaceVariant), // ImGui's "disabled" text is mostly hint text: M3's variant role
            (ImGuiCol.TextSelectedBg, s.Primary with { W = 0.35f }),
            (ImGuiCol.Border, s.OutlineVariant),
            (ImGuiCol.BorderShadow, Clear(bg)),
            (ImGuiCol.Separator, s.OutlineVariant),
            (ImGuiCol.SeparatorHovered, s.Primary with { W = 0.65f }),
            (ImGuiCol.SeparatorActive, s.Primary),
            (ImGuiCol.ScrollbarBg, Clear(bg)),
            (ImGuiCol.ScrollbarGrab, s.Outline with { W = 0.50f }),
            (ImGuiCol.ScrollbarGrabHovered, s.Outline with { W = 0.75f }),
            (ImGuiCol.ScrollbarGrabActive, s.Primary),
            (ImGuiCol.ResizeGrip, Clear(s.Primary)),
            (ImGuiCol.ResizeGripHovered, s.Primary with { W = 0.35f }),
            (ImGuiCol.ResizeGripActive, s.Primary with { W = 0.65f }),
            (ImGuiCol.TableHeaderBg, s.SurfaceContainerHigh),
            (ImGuiCol.TableBorderStrong, s.OutlineVariant),
            (ImGuiCol.TableBorderLight, s.OutlineVariant with { W = 0.5f }),
            (ImGuiCol.TableRowBgAlt, ink with { W = 0.04f }),
            (ImGuiCol.PlotLines, s.Primary),
            (ImGuiCol.PlotLinesHovered, s.Tertiary),
            (ImGuiCol.PlotHistogram, s.Tertiary),
            (ImGuiCol.PlotHistogramHovered, s.Primary),
            (ImGuiCol.NavHighlight, s.Primary),
        ];
        var sc = s.SecondaryContainer;
        var tabIdle = s.SurfaceContainer;
        (ImGuiCol, Vector4)[] components =
        [
            (ImGuiCol.Button, sc), // ImGui buttons are M3 tonal buttons
            (ImGuiCol.ButtonHovered, State(sc, s.OnSecondaryContainer, MaterialKos.Hover)),
            (ImGuiCol.ButtonActive, State(sc, s.OnSecondaryContainer, MaterialKos.Press)),
            (ImGuiCol.Tab, tabIdle),
            (ImGuiCol.TabHovered, State(tabIdle, ink, MaterialKos.Hover)),
            (ImGuiCol.TabActive, sc),
            (ImGuiCol.TabUnfocused, tabIdle),
            (ImGuiCol.TabUnfocusedActive, KosColor.Mix(sc, tabIdle, 0.4f)),
            (ImGuiCol.Header, sc with { W = 0.55f }),
            (ImGuiCol.HeaderHovered, State(s.SurfaceContainerHigh, ink, MaterialKos.Hover)),
            (ImGuiCol.HeaderActive, sc),
            (ImGuiCol.CheckMark, s.Primary),
            (ImGuiCol.SliderGrab, s.Primary),
            (ImGuiCol.SliderGrabActive, KosColor.Mix(s.Primary, ink, 0.3f)),
            (ImGuiCol.FrameBg, s.SurfaceContainerHighest),
            (ImGuiCol.FrameBgHovered, State(s.SurfaceContainerHighest, ink, MaterialKos.Hover)),
            (ImGuiCol.FrameBgActive, State(s.SurfaceContainerHighest, ink, MaterialKos.Press)),
        ];
        return [.. window, .. components];
    }

    internal readonly struct Scope(KosTheme.Scope window, ImRaii.ColorDisposable colors) : global::System.IDisposable
    {
        public void Dispose()
        {
            try { colors.Dispose(); }
            finally { window.Dispose(); }
        }
    }

    public static Scope PushStyle()
    {
        var colors = new ImRaii.ColorDisposable();
        var window = KosTheme.PushWindow(KosAccent.KosMos, material: true, frosted: false);
        var scope = new Scope(window, colors);
        try
        {
            foreach (var (slot, color) in Slots) colors.Push(slot, color);
            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }
}
