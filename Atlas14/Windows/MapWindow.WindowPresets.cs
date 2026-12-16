using Atlas14.Compat.Extensions;

namespace Atlas14.Windows;

public partial class MapWindow {
    public string WindowPresetDiagnostics() =>
        Rendering.MapDrawContext.Current.WindowPresets.Diagnostics(System.SystemConfig,
            Service.Condition.IsBoundByDuty());
}