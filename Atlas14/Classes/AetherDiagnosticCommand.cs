using Dalamud.IoC;
using Dalamud.Plugin.Services;
using Atlas14.Compat.CommandManager;
using Atlas14.Controllers;

namespace Atlas14.Classes;

internal sealed class AetherDiagnosticCommand {
    [PluginService] private IChatGui ChatGui { get; set; } = null!;

    public static void Register() {
        var command = new AetherDiagnosticCommand();
        Service.PluginInterface.Inject(command);
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/aether",
            Delegate = _ => {
                var text = "[Atlas14 aether] " + AetherCurrentsGame.Diagnostics();
                Service.Log.Information(text);
                command.ChatGui.Print(text);
            },
        });
    }
}
