using Dalamud.IoC;
using Dalamud.Plugin.Services;
using Gratis.Compat.CommandManager;
using Gratis.Controllers;

namespace Gratis.Classes;

internal sealed class AetherDiagnosticCommand {
    [PluginService] private IChatGui ChatGui { get; set; } = null!;

    public static void Register() {
        var command = new AetherDiagnosticCommand();
        Service.PluginInterface.Inject(command);
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/aether",
            Delegate = _ => {
                var text = "[Gratis aether] " + AetherCurrentsGame.Diagnostics();
                Service.Log.Information(text);
                command.ChatGui.Print(text);
            },
        });
    }
}
