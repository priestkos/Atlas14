using Dalamud.IoC;
using Dalamud.Plugin.Services;
using Atlas14.Controllers;
using Atlas14.Compat.CommandManager;

namespace Atlas14.Classes;

internal sealed class ZoneDiagnosticCommand {
    [PluginService] private IChatGui ChatGui { get; set; } = null!;

    public static void Register(ZoneSwitchController controller) {
        var command = new ZoneDiagnosticCommand();
        Service.PluginInterface.Inject(command);
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/zone",
            Delegate = _ => command.ChatGui.Print("[Atlas14 zone] " + controller.Diagnostics()),
        });
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/reload",
            Delegate = _ => controller.Reload(),
        });
    }
}