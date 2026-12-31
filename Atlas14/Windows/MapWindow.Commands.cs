using Atlas14.Classes;

namespace Atlas14.Windows;

public partial class MapWindow {
    private void RegisterCommands() {
        ChromeDiagnosticCommand.Register();
        MotionDiagnosticCommand.Register();
        AetherDiagnosticCommand.Register();
    }
}