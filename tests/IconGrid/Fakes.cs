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
    static class SettingsTheme { public static float Scale => 1; }
}
namespace Dalamud.Bindings.ImGui {
    enum ImGuiSliderFlags { Logarithmic }
    enum ImGuiColorEditFlags { NoInputs }
    enum ImGuiSelectableFlags { None }
    class DrawList {
        public void AddImage(int h, Vector2 a, Vector2 b) => ImGui.Images++;
        public void AddText(Vector2 p, uint c, string s) => ImGui.Placeholders++;
        public void AddCircleFilled(Vector2 p, float r, uint c) { }
        public Vector2 ItemSpacing => Vector2.One;
    }
    static class ImGui {
        public static int Children, Wraps, Images, Placeholders, Lookups;
        public static bool Throw, ToggleHide, Visible;
        public static string Click = "";
        public static readonly List<string> Cells = [], Text = [];
        public static void Reset() {
            Children = Wraps = Images = Placeholders = Lookups = 0;
            Throw = ToggleHide = false;
            Visible = true;
            Click = "";
            Cells.Clear();
            Text.Clear();
        }
        public static void PushTextWrapPos(int x) => Wraps++;
        public static void PopTextWrapPos() => Wraps--;
        public static void TextDisabled(string s) => Text.Add(s);
        public static void TextUnformatted(string s) => Text.Add(s);
        public static Vector2 GetContentRegionAvail() => new(400);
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
        public static bool Checkbox(string s, ref bool b) {
            if (!ToggleHide || s != "Hide this icon") return false;
            b = !b;
            return true;
        }
        public static void SetNextItemWidth(float v) { }
        public static bool SliderFloat(string s, ref float f, float a, float b, string t, ImGuiSliderFlags g) => false;
        public static bool ColorEdit4(string s, ref Vector4 c, ImGuiColorEditFlags f) => false;
        public static bool Button(string s) => s == Click;
        public static void Spacing() { }
        public static void BeginDisabled(bool b) { }
        public static void EndDisabled() { }
        public static void TextColored(Vector4 c, string s) => Text.Add(s);
        public static Vector2 CalcTextSize(string s) => Vector2.One;
    }
}
