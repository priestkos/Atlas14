using Atlas14.Rendering;
using Atlas14.Compat.CommandManager;

namespace Atlas14.Controllers;

public sealed partial class PlaceIndexGame {
    private void RegisterStoryAction() => System.CommandManager.RegisterCommand(new CommandHandler {
        ActivationPath = "/msq", Delegate = _ => ShowMainStory(),
    });
    public void ShowMainStory() {
        refreshed = double.NegativeInfinity;
        Refresh();
        if (System.SystemConfig.IsAtlas) {
            System.ZoneSwitchController?.NotifyUserAction();
            System.MapWindow.ProcessingCommand = true;
        }
        MapDrawContext.Current.Story.Show(System.MapRenderer.Frame, Entries, Context);
        Chat.Print("[Atlas14] " + MapDrawContext.Current.Story.Diagnostics());
        if (System.SystemConfig.IsAtlas)
            System.MapWindow.IsOpen = true;
    }
}