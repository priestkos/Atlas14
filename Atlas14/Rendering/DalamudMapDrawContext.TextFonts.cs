using System;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;

namespace Atlas14.Rendering;

internal sealed partial class DalamudMapDrawContext {
    private readonly FontAtlasBudget textBudget = new(FontAtlasBudget.MaximumTextHandles,
        FontAtlasBudget.MaximumArea / 2);
    private readonly FontAtlasBudget fontBudget = new();
    private readonly global::System.Collections.Generic.Dictionary<int, IFontHandle> textHandles = [];
    private readonly global::System.Collections.Generic.Dictionary<IFontHandle, TextFont> textDrawFonts = [];

    private DefaultTextFont? defaultText;

    private bool fontFailureLogged;

    private int defaultFallbacks;

    private bool textSnap;

    private int textOversample = 1;

    private sealed class Font(IFontHandle handle) : IDrawFont {
        public IDisposable Push() => handle.Push();
    }

    private IDrawFont DefaultText => defaultText ??= new DefaultTextFont(this);

    private sealed class DefaultTextFont(DalamudMapDrawContext owner) : IDrawFont {
        public IDisposable Push() {
            owner.defaultFallbacks++;
            return Service.PluginInterface.UiBuilder.DefaultFontHandle.Push();
        }
    }

    private sealed class TextFont(DalamudMapDrawContext owner, IFontHandle handle, int pixels) : IDrawFont {
        public readonly int Pixels = pixels;
        public string Validity = "not-checked";
        public int Fallbacks;
        public unsafe IDisposable Push() {
            IDisposable? pushed = null;
            try {
                using var locked = handle.TryLock(out _);
                if (locked is not null && handle.LoadException is null) {
                    pushed = handle.Push();
                    if (ImGui.GetFont().Handle == locked.ImFont.Handle && DrawBinding.ValidTextFont(ImGui.GetFont())) {
                        Validity = "valid";
                        return pushed;
                    }
                    pushed.Dispose();
                    pushed = null;
                    Validity = "invalid-font/texture/ASCII";
                }
                else
                    Validity = "pending/failed";
            }
            catch (Exception error) {
                pushed?.Dispose();
                Validity = "failed:" + error.GetType().Name;
                owner.LogFontFailure(error);
            }
            Fallbacks++;
            TextFont? nearest = null;
            foreach (var other in owner.textDrawFonts.Values)
                if (!ReferenceEquals(other, this) && other.Validity == "valid"
                    && (nearest is null || Math.Abs(other.Pixels - Pixels) < Math.Abs(nearest.Pixels - Pixels)))
                    nearest = other;
            return (nearest is null ? owner.DefaultText : nearest).Push();
        }
    }

    private IDrawFont GuardText(IFontHandle? handle, int pixels = 0) {
        if (handle is null)
            return DefaultText;
        if (!textDrawFonts.TryGetValue(handle, out var cached))
            textDrawFonts[handle] = cached = new TextFont(this, handle, pixels);
        return cached;
    }

    public override IDisposable PushDefaultTextFont() => DefaultText.Push();

    public override IDrawFont? GetChromeFont(float size, ChromeFontRole role) {
        try {
            return GetChromeFontCore(size);
        }
        catch (Exception error) {
            LogFontFailure(error);
            return DefaultText;
        }
    }

    private void LogFontFailure(Exception error) {
        if (fontFailureLogged)
            return;
        fontFailureLogged = true;
        Service.Log.Warning(error, "Sized text unavailable; using the default Dalamud UI font.");
    }

    private IDrawFont GetChromeFontCore(float size) {
        var pixels = Windows.SettingsTheme.SettingsType ? TextDrawing.SettingsPixels(size) : TextDrawing.PixelSize(size);
        if (!textHandles.TryGetValue(pixels, out var handle)) {
            if (!textBudget.Reserve(0, pixels, FontAtlasBudget.TextGlyphs)) {
                var nearest = 0;
                foreach (var cached in textHandles.Keys)
                    if (nearest == 0 || Math.Abs(cached - pixels) < Math.Abs(nearest - pixels))
                        nearest = cached;
                return nearest == 0 ? DefaultText : GuardText(textHandles[nearest], nearest);
            }
            handle = CreateTextFont(pixels);
            textHandles[pixels] = handle;
        }
        return GuardText(handle, pixels);
    }

    private IFontHandle CreateTextFont(int pixels) {
        var snap = Config.TextPixelSnap;
        var oversample = Math.Clamp(Config.TextOversampleH, 1, 2);
        textSnap = snap;
        textOversample = oversample;
        return Service.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(toolkit => {
            using var stream = SettingsFaces.Open();
            toolkit.Font = toolkit.AddFontFromStream(stream, new SafeFontConfig {
                SizePx = pixels,
                OversampleH = oversample,
                OversampleV = 1,
                PixelSnapH = snap,
                GlyphRanges = FontAtlasBudget.TextRanges
            }, false, SettingsFaces.FileName);
            toolkit.AddDalamudAssetFont(global::Dalamud.DalamudAsset.NotoSansCjkMedium, new SafeFontConfig {
                SizePx = pixels,
                OversampleH = oversample,
                OversampleV = 1,
                PixelSnapH = snap,
                MergeFont = toolkit.Font,
                GlyphRanges = FontAtlasBudget.FallbackRanges,
            });
            toolkit.AddGameGlyphs(new global::Dalamud.Interface.GameFonts.GameFontStyle {
                FamilyAndSize = global::Dalamud.Interface.GameFonts.GameFontFamilyAndSize.Axis14,
                SizePx = pixels,
            }, FontAtlasBudget.GameSymbolRanges, toolkit.Font);
        }));
    }

    public override string TextDiagnostics() {
        var message = new global::System.Text.StringBuilder(base.TextDiagnostics());
        long iconArea = 0;
        foreach (var size in iconFonts.Keys)
            iconArea += FontAtlasBudget.Estimate(size, AtlasIcons.GlyphRanges.Length / 2);
        var totalArea = textBudget.EstimatedArea + iconArea;
        message.Append($" handles={textBudget.Count}/{FontAtlasBudget.MaximumTextHandles} "
            + $"allOwnedHandles={textHandles.Count + iconFonts.Count} "
            + $"estimatedArea={totalArea}/{FontAtlasBudget.MaximumArea}px "
            + $"textArea={textBudget.EstimatedArea} iconArea={iconArea} "
            + $"budgetWarning={textBudget.Denied > 0 || totalArea > FontAtlasBudget.MaximumArea / 2} "
            + $"denied={textBudget.Denied} iconDenied={fontBudget.Denied} "
            + $"defaultFallbacks={defaultFallbacks} oversample={textOversample}x1 pixelSnapH={textSnap}");
        foreach (var pair in textHandles) {
            textDrawFonts.TryGetValue(pair.Value, out var font);
            const string ranges = "0020-00FF,0300-03FF,2000-206F,221E,2502,2523,2528,2573,E0BE-E0BF";
            message.Append($"; text({pair.Key}) built={pair.Value.Available} "
                + $"loadError={pair.Value.LoadException?.GetType().Name ?? "none"} ranges={ranges} "
                + $"validity={font?.Validity ?? "not-checked"} fallbacks={font?.Fallbacks ?? 0}");
        }
        return message.Append("; ").Append(IconFontDiagnostics()).ToString();
    }
}
