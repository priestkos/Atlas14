using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

internal static class DrawBinding {
    public static unsafe float GlyphAdvance(ImFontPtr font, char codepoint) {
        var glyph = font.FindGlyph(codepoint);
        return glyph == null ? 0 : glyph->AdvanceX;
    }

    public static unsafe nint FontId(ImFontPtr font) =>
        (nint)font.Handle;

    public static unsafe bool ValidTextFont(ImFontPtr font) {
        if (font.Handle == null || font.ContainerAtlas.Handle == null || font.ContainerAtlas.Textures.Size == 0)
            return false;
        var atlas = font.ContainerAtlas;
        if (atlas.TextureIndexCommon < 0 || atlas.TextureIndexCommon >= atlas.Textures.Size
            || atlas.Textures[atlas.TextureIndexCommon].TexID == default)
            return false;
        foreach (var codepoint in "Am0?") {
            if (!TryGlyphBounds(font, codepoint, out var bounds))
                return false;
            var glyph = font.FindGlyphNoFallback(codepoint);
            var uv = new Vector4(glyph->U0, glyph->V0, glyph->U1, glyph->V1);
            if (!FontAtlasBudget.ValidGlyph(font.FontSize, bounds, uv))
                return false;
        }
        return true;
    }

    public static void PushTexture(ImDrawListPtr list, DrawTexture texture) => list.PushTextureID(texture.Handle);

    public static void PopTexture(ImDrawListPtr list) => list.PopTextureID();

    public static void PushFontTexture(ImDrawListPtr list) {
        var atlas = ImGui.GetFont().ContainerAtlas;
        var textures = atlas.Textures;
        var index = atlas.TextureIndexCommon;
        list.PushTextureID(textures[index >= 0 && index < textures.Size ? index : 0].TexID);
    }

    public static unsafe bool TryGlyphBounds(ImFontPtr font, char codepoint, out Vector4 bounds) {
        var glyph = font.FindGlyphNoFallback(codepoint);
        if (glyph == null) {
            bounds = default;
            return false;
        }
        bounds = new Vector4(glyph->X0, glyph->Y0, glyph->X1, glyph->Y1);
        return true;
    }

    public static Vector2 MeasureText(float size, string text, float wrap = 0) =>
        ImGui.CalcTextSize(text, false, wrap > 0 ? wrap * ImGui.GetFontSize() / size : 0)
        * (size / ImGui.GetFontSize());

    public static Vector2 ContentRegionMax() =>
        ImGui.GetContentRegionMax();

    public static uint VertexIndex(ImDrawListPtr list) =>
        list.VtxCurrentIdx;
}