using Dalamud.Bindings.ImGui;
using Dalamud.IoC;
using Dalamud.Plugin.Services;
using Atlas14.Rendering;
using Atlas14.Compat.CommandManager;

namespace Atlas14.Classes;

internal sealed class ChromeDiagnosticCommand {
    [PluginService] private IChatGui ChatGui { get; set; } = null!;

    public static void Register() {
        var diagnostics = new ChromeDiagnosticCommand();
        Service.PluginInterface.Inject(diagnostics);
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/popups",
            Delegate = _ => {
                PopupDiagnostics.Pending = line => diagnostics.ChatGui.Print(line);
                diagnostics.ChatGui.Print("[Atlas14] Popup capture armed; open a menu or hover a tooltip.");
            },
        });
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/chrome",
            Delegate = _ => diagnostics.ChatGui.Print("[Atlas14] "
                + MapDrawContext.Current.Chrome.TakeDiagnostics(System.SystemConfig, ImGui.GetTime())),
        });
    }
}
