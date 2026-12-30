using System.Numerics;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14 {
    static class Service { public static ConfigHost PluginInterface => throw new NotSupportedException(); }
    class ConfigHost { public DirectoryInfo ConfigDirectory => throw new NotSupportedException(); }
}
namespace Atlas14.Data {
    class SystemConfig { public Dictionary<uint, IconOverride> IconOverrides = []; }
}
namespace Atlas14.Rendering {
    static class UiMotion {
        public static string Item = "";
        public static void ItemId(string label) => Item = label;
    }
    static class ChromeControls {
        public static void Tooltip(string text, float scale) => ImGui.Text.Add(text);
        public static bool Button(string label, Vector2 size) {
            UiMotion.ItemId(label);
            ImGui.Native.Add(label);
            ImGui.Size = size;
            if (ImGui.NavSuppressed == 0) ImGui.Actions.Add(label);
            else ImGui.Switches.Add(label.Split("##")[0]);
            return !ImGui.Disabled && (label == ImGui.Activate || label == ImGui.Click ||
                ImGui.ToggleHide && label == "Hide this icon##Hide this icon");
        }
        public static void Feedback(DrawList list, Vector2 min, Vector2 max, float scale, float radius) =>
            ImGui.Motion.Add(UiMotion.Item);
    }
    class MapDrawContext {
        public static MapDrawContext Current { get; } = new();
        public (int Handle, Vector2 Size) GetIcon(uint id) {
            ImGui.Lookups++;
            return id == 71103 ? default : (1, Vector2.One);
        }
    }
    static class AtlasTheme {
        public static Vector4 Crystal => Vector4.One;
        public static Vector4 WarmAccent => Vector4.One;
    }
}
namespace Atlas14.Windows {
    static class SettingsLayout { public static void ChangedMark(bool changed) { } }
    static class SettingsTheme {
        public static float Scale => 1;
        public static bool Toggle(string id, ref bool value, string label) {
            return FamilyInput.Switch(label + "##" + id, ref value);
        }
    }
}
namespace KosLib {
    enum MaterialButton { Outlined, Filled, Tonal, Text }
    static class MaterialKos {
        public const float Press = .12f, Hover = .08f;
        public static Vector4 OnColor(Vector4 fill) => Vector4.UnitW;
    }
}
namespace Dalamud.Bindings.ImGui {
    enum ImGuiCol { Border, Text, NavHighlight, Button, CheckMark, TextDisabled, FrameBg }
    enum ImDrawFlags { None }
    enum ImGuiMouseButton { Left }
    enum ImGuiSliderFlags { Logarithmic }
    enum ImGuiColorEditFlags { NoInputs }
    enum ImGuiSelectableFlags { None }
    class DrawList {
        public bool KeyCtrl => ImGui.Ctrl;
        public bool KeyAlt => ImGui.Alt;
        public bool KeyShift => ImGui.Shift;
        public bool KeySuper => ImGui.Super;
        public void AddLine(Vector2 a, Vector2 b, uint colour, float stroke) => ImGui.Lines++;
        public void AddImage(int h, Vector2 a, Vector2 b) => ImGui.Images++;
        public void AddText(Vector2 p, uint c, string s) {
            if (ImGui.Switches.Contains(s)) ImGui.Text.Add(s);
            else ImGui.Placeholders++;
        }
        public void AddCircleFilled(Vector2 p, float r, uint c, int segments = 0) { }
        public Vector4[] Colors => Enumerable.Repeat(Vector4.One, 7).ToArray();
        public bool NavVisible => ImGui.NavVisible;
        public Vector2 ItemSpacing => Vector2.One;
        public Vector2 ItemInnerSpacing => Vector2.One;
        public Vector2 FramePadding => new(8, 4);
        public Vector2 GetClipRectMin() => new(0, ImGui.ClipTop);
        public Vector2 GetClipRectMax() => new(400, ImGui.ClipBottom);
        public void AddRect(Vector2 a, Vector2 b, uint color, float radius, ImDrawFlags flags, float stroke) =>
            ImGui.Rings.Add((b - a, radius));
        public void AddRectFilled(Vector2 a, Vector2 b, uint color, float radius) => ImGui.Fills.Add(radius);
        public void AddText(int font, float height, Vector2 p, uint c, string text, float width) {
            if (width > 0) ImGui.Text.Add(text);
        }
    }
    static class ImGui {
        public static int Children, Wraps, Images, Placeholders, Lookups;
        public static bool Throw, ToggleHide, Visible;
        public static readonly List<string> Actions = [], Switches = [], Motion = [];
        public static float Width = 400;
        public static float ClipTop, ClipBottom;
        public static bool Disabled;
        public static string Click = "";
        public static string Activate = "";
        public static readonly List<string> Native = [];
        public static readonly List<(Vector2 Size, float Radius)> Rings = [];
        public static readonly List<float> Fills = [];
        public static int NavSuppressed;
        public static bool NavVisible;
        public static Vector2 Size;
        public static DrawList GetIO() => new();
        public static string Focus = "";
        public static bool IsItemFocused() => Native.Last() == Focus;
        public static bool Ctrl, Alt, Shift, Super, Released, Held;
        public static int Frame, Lines;
        public static string Press = "";
        public static bool IsItemActive() => Held || IsItemClicked(ImGuiMouseButton.Left);
        public static bool IsItemClicked(ImGuiMouseButton button) => Native.Last() == Press && !Disabled;
        public static bool IsMouseReleased(ImGuiMouseButton button) => Released;
        public static uint GetID(string id) => unchecked((uint)id.GetHashCode());
        public static int GetFrameCount() => Frame;
        public static bool IsWindowFocused() => true;
        public static void AlignTextToFramePadding() { }
        public static void TextWrapped(string text) => Text.Add(text);
        public static void PushStyleColor(ImGuiCol slot, Vector4 colour) {
            if (slot != ImGuiCol.NavHighlight || colour != Vector4.Zero) throw new InvalidOperationException();
            NavSuppressed++;
        }
        public static void PopStyleColor() => NavSuppressed--;
        public static readonly List<string> Cells = [], Text = [];
        public static void Reset() {
            Ctrl = Alt = Shift = Super = Held = Released = false;
            Press = "";
            Lines = 0;
            Frame += 2;
            Children = Wraps = Images = Placeholders = Lookups = 0;
            Throw = ToggleHide = false;
            Visible = true;
            Click = "";
            Activate = "";
            Focus = "";
            Native.Clear();
            NavVisible = true;
            Rings.Clear(); Fills.Clear();
            Size = new(100, 24);
            Cells.Clear();
            Actions.Clear(); Switches.Clear(); Motion.Clear();
            Width = 400;
            ClipTop = 0;
            ClipBottom = 400;
            Disabled = false;
            Text.Clear();
        }
        public static void PushTextWrapPos(int x) => Wraps++;
        public static void PopTextWrapPos() => Wraps--;
        public static void TextDisabled(string s) => Text.Add(s);
        public static void TextUnformatted(string s) => Text.Add(s);
        public static Vector2 GetContentRegionAvail() => new(Width);
        public static float GetFrameHeight() => 24;
        public static float GetFontSize() => 16;
        public static int GetFont() => 0;
        public static Vector2 GetItemRectMax() => Size;
        public static uint GetColorU32(ImGuiCol c) => 0;
        public static void SameLine(float offset, float spacing) => Text.Add($"gap:{spacing}");
        public static DrawList GetStyle() => new();
        public static bool BeginChild(string s, Vector2 p, bool b) { Children++; return true; }
        public static void EndChild() => Children--;
        public static void SameLine() { }
        public static Vector2 GetCursorScreenPos() => default;
        public static bool Selectable(string s, bool b, ImGuiSelectableFlags f, Vector2 p) {
            if (Throw) throw new InvalidOperationException();
            Cells.Add(s);
            return s == Click;
        }
        public static DrawList GetWindowDrawList() => new();
        public static uint GetColorU32(Vector4 c) => 0;
        public static bool IsItemHovered() => false;
        public static bool IsItemVisible() => Visible;
        public static void SetTooltip(string s) { }
        public static void SetNextItemWidth(float v) { }
        public static bool SliderFloat(string s, ref float f, float a, float b, string t, ImGuiSliderFlags g) => false;
        public static bool ColorEdit4(string s, ref Vector4 c, ImGuiColorEditFlags f) => false;
        public static void Spacing() { }
        public static void BeginDisabled(bool b) => Disabled = b;
        public static void EndDisabled() => Disabled = false;
        public static void TextColored(Vector4 c, string s) => Text.Add(s);
        public static Vector2 CalcTextSize(string s) => new(8 * s.Length, 16);
        public static Vector2 CalcTextSize(string s, bool hide, float wrap) =>
            new(Math.Min(8 * s.Length, wrap), 16 * MathF.Ceiling(8 * s.Length / wrap));
    }
}
