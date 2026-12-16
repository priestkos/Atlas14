namespace Atlas14.Rendering;

/// <summary>Text size of the menus, cards, panels and settings. Saved as a number: append only.</summary>
public enum TextSizeMode { Normal = 0, Large = 1, Larger = 2 }

public partial class MapDrawingConfig {
    /// <summary>Large by default (user request 2026-12-17: menu and settings text larger and easier to read).</summary>
    public TextSizeMode TextSize = TextSizeMode.Large;

    /// <summary>Multiplier on the chrome and settings font sizes. Normal is the original (Gratis) size.</summary>
    public static float TextFactor(TextSizeMode mode) => mode switch {
        TextSizeMode.Large => 1.15f,
        TextSizeMode.Larger => 1.3f,
        _ => 1f,
    };
}
