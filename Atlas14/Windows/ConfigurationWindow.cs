using System.Numerics;
using Dalamud.Bindings.ImGui;
using Atlas14.Compat.CommandManager;
using Atlas14.Compat.Window;
using Atlas14.Data;
using Atlas14.Rendering;

namespace Atlas14.Windows;

public class ConfigurationWindow : Window {
    private readonly SettingsLayout layout = new();

    public ConfigurationWindow() : base("Atlas14###AtlasSettingsWindow", new Vector2(780, 620)) {
        System.CommandManager.RegisterCommand(new CommandHandler {
            Delegate = _ => System.ConfigWindow.Toggle(), ActivationPath = "/",
        });
    }

    public void OpenSection(string section) {
        if (!layout.OpenSection(section))
            return;
        UnCollapseOrShow();
        ImGui.SetWindowFocus(WindowName);
    }

    public void OpenSetting(string path) {
        if (!layout.OpenSetting(path, System.SystemConfig))
            return;
        UnCollapseOrShow();
        ImGui.SetWindowFocus(WindowName);
    }

    public override void OnClose() {
        layout.DisarmReset();
        base.OnClose();
    }

    protected override void DrawContents() {
        if (!layout.Draw(System.SystemConfig, DrawExtensions))
            return;
        if (System.MapWindow.SizeConstraints is { } constraints) {
            System.SystemConfig.WindowSize = Vector2.Max(System.SystemConfig.WindowSize, constraints.MinimumSize);
        }
        System.MapWindow.RefreshTitle();
        SystemConfig.Save();
    }

    private bool DrawExtensions(string section, string search) {
        if (section == "Marker options") {
            ImGui.PushItemWidth(180 * ImGui.GetFontSize() / 18);
            try {
                return MapFunctionsTab.DrawOwnedMarkers();
            }
            finally { ImGui.PopItemWidth(); }
        }
        if (section != "Modules / tools")
            return false;
        var limit = System.FlagConfig.HistoryLimit;
        if (SettingsLayout.DrawTools(search, ref limit)) {
            System.FlagConfig.HistoryLimit = limit;
            System.FlagConfig.Save();
        }
        return false;
    }
}

public partial class MapFunctionsTab {
    public static bool DrawOwnedMarkers() => DrawMarkersSection();
}
