#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Rendering;

public sealed class ArmedConfirm {
    public const double Seconds = 4;
    private string? armed;
    private double until;

    public bool IsArmed(string key) => armed == key && ImGui.GetTime() < until;

    public bool Click(string key) {
        if (IsArmed(key)) {
            armed = null;
            return true;
        }
        armed = key;
        until = ImGui.GetTime() + Seconds;
        return false;
    }

    public void Clear() => armed = null;
}
