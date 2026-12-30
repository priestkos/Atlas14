using Dalamud.Bindings.ImGui;

namespace Atlas14.Rendering;

public sealed class ArmedConfirm {
    public const double Seconds = 4;
    private string? armed;
    private double until;

    public bool IsArmed(string key) => armed == key && ImGui.GetTime() < until;

    public bool Click(string key) => ClickAt(key, ImGui.GetTime());

    internal bool ClickAt(string key, double now) {
        if (armed == key && now < until) {
            armed = null;
            return true;
        }
        armed = key;
        until = now + Seconds;
        return false;
    }

    public void Clear() => armed = null;
}
