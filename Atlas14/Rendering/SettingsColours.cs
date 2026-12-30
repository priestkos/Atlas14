// Atlas14-only saved themes, adapted from KosLib 535825a src/{KosStyles,MaterialKos,KosTheme.Styles}.cs.
#nullable enable
using System.Numerics;

using KosLib;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace Atlas14.Rendering;

/// <summary>Opt-in dark window colours. Persist the index; append new styles only.</summary>
internal static class SettingsColours
{
    public static readonly string[] Labels = ["Dusk", "Ledger", "Signal", "K’os Mos"];
    private static readonly MaterialScheme[] Schemes = [
        Make(0x1c202b, 0xf0d499, 0xbfc4d0),
        Make(0x302e26, 0xffe5a2, 0xd8d1bf),
        Make(0x0e2126, 0x8feaca, 0xbdd2d3),
        MaterialKos.Scheme(KosAccent.KosMos, false)!,
    ];

    public static MaterialScheme Get(int index) => Schemes[(uint)index < Schemes.Length ? index : 0];

    private static MaterialScheme Make(int background, int highlight, int muted)
    {
        static Vector4 Rgb(int c) => new((c >> 16) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, 1);
        var bg = Rgb(background);
        var ink = Rgb(0xeae8e4);
        var accent = Rgb(highlight);
        Vector4 Tint(float amount) => Vector4.Lerp(bg, accent, amount);
        return new MaterialScheme(false, accent, bg, Tint(.20f), ink, Tint(.14f), ink, accent,
            bg, Tint(.02f), Tint(.04f), Tint(.07f), Tint(.10f), ink, Rgb(muted), Tint(.52f), Tint(.29f));
    }

    private static readonly (ImGuiCol, Vector4)[][] Slots = global::System.Array.ConvertAll(Schemes, Build);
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

    internal readonly struct Scope(ImRaii.ColorDisposable colors, ImRaii.StyleDisposable styles) : global::System.IDisposable
    {
        public void Dispose()
        {
            try { styles.Dispose(); }
            finally { colors.Dispose(); }
        }
    }

    public static Scope PushStyle(int index)
    {
        var colors = new ImRaii.ColorDisposable();
        var styles = new ImRaii.StyleDisposable();
        var scope = new Scope(colors, styles);
        try
        {
            foreach (var (slot, color) in Slots[(uint)index < Slots.Length ? index : 0]) colors.Push(slot, color);
            var radius = (index switch { 1 => 3f, 2 => 0f, 3 => 12f, _ => 8f }) * ImGuiHelpers.GlobalScale;
            styles.Push(ImGuiStyleVar.WindowRounding, radius);
            styles.Push(ImGuiStyleVar.FrameRounding, radius * .5f);
            styles.Push(ImGuiStyleVar.PopupRounding, radius);
            return scope;
        }
        catch
        {
            scope.Dispose();
            throw;
        }
    }
}
