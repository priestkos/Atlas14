using Atlas14.Data;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public sealed partial class SettingsLayout {
    internal static bool GeometryMatches(string search) =>
        NamesMatch(search, "window size position geometry reset recover lost off-screen offscreen");

    private static bool ResetWindowGeometry(SystemConfig config, WindowPresetController controller, double now) =>
        SettingsUndo.ResetGeometry(config, controller, () => controller.ResetCurrent(config), now);
}
