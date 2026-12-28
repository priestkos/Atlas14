using System.Numerics;
using KosLib;

namespace Atlas14.Rendering;

/// <summary>
/// The family look for Atlas14's chrome: KosLib's MaterialKos scheme in KosMos colours (crimson primary, foxfire-gold
/// tertiary, night-blue neutrals), in dark tones because the chrome sits on top of the map. Pure (no Dalamud or ImGui),
/// so Atlas14.Tests checks the contrast of exactly these values. <see cref="AtlasTheme"/> reads them.
/// </summary>
public static class AtlasPalette {
    // Declared first: static initialisers run in source order and every colour below reads it.
    private static readonly MaterialScheme Kos = MaterialKos.Scheme(KosAccent.KosMos, light: false)!;

    /// <summary>Card and toolbar fill. Translucent, so the map shows through a little (Gratis used .85 too).</summary>
    public static readonly Vector4 Surface = Kos.SurfaceContainer with { W = .85f };
    public static readonly Vector4 Border = Kos.OutlineVariant with { W = .55f };
    public static readonly Vector4 Text = Kos.OnSurface;
    public static readonly Vector4 SecondaryText = Kos.OnSurfaceVariant;
    public static readonly Vector4 Accent = Kos.Primary;
    public static readonly Vector4 WarmAccent = Kos.Tertiary;
    public static readonly Vector4 SettingsGold = new(.94f, .83f, .60f, 1);
}
