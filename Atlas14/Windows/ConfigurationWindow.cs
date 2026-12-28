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

    private SettingsTheme? theme;
    private KosLib.KosTheme.Scope? colours;

    public override void PreDraw() {
        var context = Rendering.MapDrawContext.Current;
        context.SettingsTypography = System.SystemConfig.IsAtlas;
        try {
            if (context.SettingsTypography) {
                context.PrepareSettingsFont(System.SystemConfig.SettingsFont);
                AtlasTheme.SettingsScheme = KosLib.KosStyles.Get(System.SystemConfig.SettingsPalette);
            }
            theme = SettingsTheme.Push(System.SystemConfig);
            if (context.SettingsTypography)
                colours = KosLib.KosTheme.PushStyle(System.SystemConfig.SettingsPalette);
        }
        catch {
            PostDraw();
            throw;
        }
    }

    public override void PostDraw() {
        try {
            colours?.Dispose();
            theme?.Pop();
        }
        finally {
            colours = null;
            AtlasTheme.SettingsScheme = null;
            Rendering.MapDrawContext.Current.SettingsTypography = false;
            theme = null;
        }
    }

    protected override void DrawContents() {
        if (!layout.Draw(System.SystemConfig, DrawExtensions, ResetExtensions))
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
        if (SettingsLayout.DrawTools(search, ref limit, OpenTool)) {
            System.FlagConfig.HistoryLimit = limit;
            System.FlagConfig.Save();
        }
        return false;
    }

    private static void ResetExtensions(string section) {
        if (section != "Modules / tools")
            return;
        System.FlagConfig.HistoryLimit = new FlagConfig().HistoryLimit;
        System.FlagConfig.Save();
    }

    private static void OpenTool(string tool) {
        Window? existing = tool switch {
            "FATE list" => System.WindowManager.GetWindow<FateListWindow>(),
            "Quest list" => System.WindowManager.GetWindow<QuestListWindow>(),
            "Flag history" => System.WindowManager.GetWindow<FlagHistoryWindow>(),
            _ => null,
        };
        if (existing is not null) {
            existing.UnCollapseOrShow();
            return;
        }
        Window? window = tool switch {
            "FATE list" => new FateListWindow(),
            "Quest list" => new QuestListWindow(),
            "Flag history" => new FlagHistoryWindow(),
            _ => null,
        };
        if (window is not null)
            System.WindowManager.AddWindow(window, WindowFlags.OpenImmediately | WindowFlags.RequireLoggedIn);
    }
}

public partial class MapFunctionsTab {
    public static bool DrawOwnedMarkers() => DrawMarkersSection();
}
