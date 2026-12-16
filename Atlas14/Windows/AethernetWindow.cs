using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using WindowSizeConstraints = Dalamud.Interface.Windowing.WindowSizeConstraints;
using Atlas14.Compat.Window;
using Atlas14.Controllers;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public sealed class AethernetWindow : Window {
    public const string WindowId = "###AtlasAethernetWindow2";
    private readonly AethernetSpotlight spotlight = new();
    private readonly AethernetMapArt art = new();
    private SettingsTheme? theme;

    public AethernetWindow(IAethernetSource source, IAethernetTravel travel)
        : base(AethernetPanel.WindowTitle + WindowId,
            new Vector2(AethernetPanel.MinWidth, AethernetPanel.MinHeight)) {
        Panel = new AethernetPanel(source, travel) { Highlight = Highlight, Map = art, GuideTarget = GuidedStop };
        DisableWindowSounds = true;
        RespectCloseHotkey = false;
        SizeCondition = ImGuiCond.FirstUseEver;
        PositionCondition = ImGuiCond.FirstUseEver;
    }

    public AethernetPanel Panel { get; }

    public bool Showing { get; private set; }

    public override void PreOpenCheck() {
        Showing = Panel.Update(System.SystemConfig, MapDrawContext.Current.IsPvP, ImGui.GetTime());
        IsOpen = Showing;
    }

    public override void PreDraw() {
        var config = System.SystemConfig;
        var scale = ImGuiHelpers.GlobalScale;
        var viewport = ImGuiHelpers.MainViewport;
        Flags = AethernetPanel.AtlasFlags;
        SizeConstraints = new WindowSizeConstraints {
            MinimumSize = AethernetPanel.MinimumSize(viewport.Size),
            MaximumSize = new Vector2(float.PositiveInfinity),
        };
        Size = Vector2.Min(AethernetPanel.SizeWithMap(scale), viewport.Size);
        Position = viewport.Pos + AethernetPanel.DefaultPosition(viewport.Size, config.WindowPosition - viewport.Pos,
            config.WindowSize, scale, withMap: true);
        theme = SettingsTheme.Push(config);
        AethernetPanel.PushStyle();
    }

    public override void PostDraw() {
        AethernetPanel.PopStyle();
        theme?.Pop();
        theme = null;
    }

    protected override void DrawContents() => Panel.Draw(System.SystemConfig, ImGui.GetTime());

    public void Release() {
        Panel.Release();
        art.Dispose();
        if (System.MapRenderer is { } renderer)
            spotlight.Release(renderer.Frame, ImGui.GetTime());
    }

    private static uint? GuidedStop() => TravelIntegration.Assistance.GuideTarget is { AetheryteId: not 0 } stop
        ? stop.AetheryteId : null;

    private void Highlight(AethernetEntry? entry) {
        if (System.MapRenderer is null)
            return;
        spotlight.Show(System.MapRenderer.Frame, entry, ImGui.GetTime());
    }
}
