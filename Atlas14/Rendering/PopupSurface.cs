using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

internal readonly record struct PopupProfile {
    public float Radius { get; init; }
    public float BorderSize { get; init; }
    public Vector4 Background { get; init; }
    public bool Controls { get; init; }
    public Vector2 Padding { get; init; }
    public float ChildRadius { get; init; }
    public float FrameRadius { get; init; }
    public float GrabInset { get; init; }
    public Vector2 FramePadding { get; init; }
    public Vector2 ItemSpacing { get; init; }
}

internal static class PopupFaces {
    public static readonly PopupProfile Native = new() {
        Radius = AtlasTheme.Radius.Popup, BorderSize = 0, Background = AtlasTheme.Surface with { W = 1 },
    };
    public static readonly PopupProfile Chrome = Native with {
        Controls = true, Padding = new(12), ChildRadius = AtlasTheme.Radius.Card,
        FrameRadius = AtlasTheme.Radius.Control, GrabInset = 2,
        FramePadding = new(10, 7), ItemSpacing = new(8, 4),
    };
}

internal static class PopupSurface {
    public static Scope Push(in PopupProfile profile, float? scale = null, bool transparent = false) {
        var s = scale ?? AtlasTheme.ChromeScale;
        var background = transparent ? Vector4.Zero : profile.Background;
        if (!profile.Controls) {
            ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, profile.Radius * s);
            ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, profile.Radius * s);
            ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, profile.BorderSize);
            ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, profile.BorderSize);
            ImGui.PushStyleColor(ImGuiCol.PopupBg, background);
            ImGui.PushStyleColor(ImGuiCol.WindowBg, background);
            return new(4, 2);
        }
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, profile.Padding * s);
        ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, profile.Radius * s);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, profile.Radius * s);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, profile.BorderSize);
        ImGui.PushStyleVar(ImGuiStyleVar.ChildRounding, profile.ChildRadius * s);
        ImGui.PushStyleVar(ImGuiStyleVar.GrabRounding, AtlasTheme.Radius.Inner(profile.FrameRadius * s, profile.GrabInset * s));
        ImGui.PushStyleVar(ImGuiStyleVar.ScrollbarRounding, AtlasTheme.Radius.Pill(new(ImGui.GetStyle().ScrollbarSize)));
        ImGui.PushStyleVar(ImGuiStyleVar.PopupBorderSize, profile.BorderSize);
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, profile.FrameRadius * s);
        ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, profile.FramePadding * s);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, profile.ItemSpacing * s);
        ImGui.PushStyleColor(ImGuiCol.PopupBg, background);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, background);
        foreach (var (slot, color) in SettingsColours.PopupControls)
            ImGui.PushStyleColor(slot, color);
        return new(11, 2 + SettingsColours.PopupControls.Length);
    }

    public readonly struct Scope(int variables, int colors) : IDisposable {
        public void Dispose() {
            ImGui.PopStyleColor(colors);
            ImGui.PopStyleVar(variables);
        }
    }
}
