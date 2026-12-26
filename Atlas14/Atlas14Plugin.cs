using Dalamud.Plugin;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Compat.Classes;
using Atlas14.Compat.CommandManager;
using Atlas14.Compat.Window;
using Atlas14.Controllers;
using Atlas14.Data;
using Atlas14.Windows;

namespace Atlas14;

public sealed class Atlas14Plugin : IDalamudPlugin {
    private readonly Atlas14.Classes.ScreenshotCapture screenshotCapture;
    private readonly Atlas14.Classes.GlassDiagnosticCommand glassDiagnosticCommand;
    private readonly Atlas14.Rendering.LensCommand lensCommand;
    private readonly Atlas14.Rendering.ReportLogBuffer reportLogs = new();
    private readonly Atlas14.Classes.ReportPluginLog reportLogger;
    private readonly Atlas14.Classes.ReportCommand reportCommand;
    private readonly Atlas14.Classes.PvpDiagnosticCommand pvpDiagnosticCommand;
    private readonly Atlas14.Classes.PerfCommand perfCommand;
    private readonly Atlas14.Classes.ProbeCommand probeCommand;
    private readonly AddonJournalController journalController;
    private readonly MtrOverlay mtrOverlay;
    private readonly AethernetGame aethernetGame;
    private readonly AethernetWindow aethernetWindow;
    private long aethernetOpening = -1, aethernetGraceStart;
    private readonly Atlas14.Classes.JitWarmup jitWarmup;

    public Atlas14Plugin(IDalamudPluginInterface pluginInterface) {
        pluginInterface.Create<Service>();
        reportLogger = new Atlas14.Classes.ReportPluginLog(Service.Log, reportLogs);
        Service.Log = reportLogger;

        System.SystemConfig = SystemConfig.Load();
        System.FlagConfig = FlagConfig.Load();

        System.Teleporter = new Teleporter(Service.PluginInterface);

        System.CommandManager = new CommandManager(Service.PluginInterface, "atlas");

        System.MapRenderer = new MapRenderer.MapRenderer();

        System.ConfigWindow = new ConfigurationWindow();
        System.MapWindow = new MapWindow();
        mtrOverlay = new MtrOverlay();
        System.MapRenderer.DrawRoutePreview = mtrOverlay.Draw;
        Rendering.MapDrawContext.Current.Assistance = TravelIntegration.Assistance;

        System.WindowManager = new WindowManager(Service.PluginInterface);
        System.WindowManager.AddWindow(System.ConfigWindow, WindowFlags.IsConfigWindow | WindowFlags.RequireLoggedIn);
        System.WindowManager.AddWindow(System.MapWindow, WindowFlags.RequireLoggedIn);
        System.WindowManager.AddWindow(new WhatsNewWindow());
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/whatsnew", Delegate = _ => System.WindowManager.GetWindow<WhatsNewWindow>()?.ShowNow(),
        });

        screenshotCapture = new Atlas14.Classes.ScreenshotCapture();
        glassDiagnosticCommand = new Atlas14.Classes.GlassDiagnosticCommand();
        lensCommand = new Atlas14.Rendering.LensCommand();

        System.FlagController = new FlagController();
        System.AreaMapController = new AddonAreaMapController();
        System.IntegrationsController = new IntegrationsController();
        System.ZoneSwitchController = new ZoneSwitchController();
        reportCommand = new Atlas14.Classes.ReportCommand(screenshotCapture, reportLogs);
        pvpDiagnosticCommand = new Atlas14.Classes.PvpDiagnosticCommand();
        perfCommand = Atlas14.Classes.PerfCommand.Register();
        probeCommand = new Atlas14.Classes.ProbeCommand();


        System.JournalController = journalController = new AddonJournalController();
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/journal", Delegate = _ => journalController.Toggle(),
        });

        aethernetGame = new AethernetGame(() => System.SystemConfig.UseAethernetWindow, CanPresentAethernet,
            () => System.MapWindow.PlacePalette.Entries);
        aethernetWindow = new AethernetWindow(aethernetGame, aethernetGame);
        aethernetWindow.Panel.Dismissed = aethernetGame.CloseNative;
        System.WindowManager.AddWindow(aethernetWindow);

        Service.PluginInterface.UiBuilder.OpenMainUi += OpenMapWindow;

        System.CommandManager.RegisterCommand(new ToggleCommandHandler {
            BaseActivationPath = "/fatelist",
            EnableDelegate = _ => System.WindowManager.OpenOrCreateUnique<FateListWindow>(WindowFlags.OpenImmediately
                    | WindowFlags.RequireLoggedIn),
            DisableDelegate = _ => System.WindowManager.GetWindow<FateListWindow>()?.Close(),
            ToggleDelegate = _ => System.WindowManager.GetWindow<FateListWindow>()?.UnCollapseOrToggle(),
        });

        System.CommandManager.RegisterCommand(new ToggleCommandHandler {
            BaseActivationPath = "/questlist",
            EnableDelegate = _ => System.WindowManager.OpenOrCreateUnique<QuestListWindow>(WindowFlags.OpenImmediately
                    | WindowFlags.RequireLoggedIn),
            DisableDelegate = _ => System.WindowManager.GetWindow<QuestListWindow>()?.Close(),
            ToggleDelegate = _ => System.WindowManager.GetWindow<QuestListWindow>()?.UnCollapseOrToggle(),
        });

        System.CommandManager.RegisterCommand(new ToggleCommandHandler {
            BaseActivationPath = "/flaglist",
            EnableDelegate = _ => System.WindowManager.OpenOrCreateUnique<FlagHistoryWindow>(WindowFlags.OpenImmediately
                    | WindowFlags.RequireLoggedIn),
            DisableDelegate = _ => System.WindowManager.GetWindow<FlagHistoryWindow>()?.Close(),
            ToggleDelegate = _ => System.WindowManager.GetWindow<FlagHistoryWindow>()?.UnCollapseOrToggle(),
        });

        // Last, once everything above has loaded: compile the map's drawing code off the framework thread so the
        // first open after a load or reload does not stall the game while the JIT runs.
        jitWarmup = new Atlas14.Classes.JitWarmup(
            Atlas14.Classes.JitWarmup.TypesOf(typeof(Atlas14Plugin).Assembly),
            ["Atlas14.Rendering", "Atlas14.MapRenderer", "Atlas14.Windows", "Atlas14.Controllers", "Atlas14.Classes"],
            result => Service.Log.Information(
                "[Atlas14] Pre-compiled {Prepared} methods in {Milliseconds:0} ms off the game thread ({Failed} left for first use).",
                result.Prepared, result.Milliseconds, result.Failed));
    }

    private unsafe void OpenMapWindow() => AgentMap.Instance()->Show();

    private static void Release(string name, global::System.Action step) {
        try {
            step();
        }
        catch (global::System.Exception error) {
            Service.Log.Error(error, "[Atlas14] {Step} failed while unloading.", name);
        }
    }

    private bool CanPresentAethernet() {
        if (aethernetOpening != aethernetGame.Opening) {
            aethernetOpening = aethernetGame.Opening;
            aethernetGraceStart = 0;
        }
        if (aethernetWindow.Showing) {
            aethernetGraceStart = 0;
            return true;
        }
        var now = global::System.Environment.TickCount64;
        if (aethernetGraceStart == 0)
            aethernetGraceStart = now;
        return now - aethernetGraceStart < 1000;
    }

    public void Dispose() {
        Release("jit warm-up", jitWarmup.Dispose);
        System.MapRenderer.DrawRoutePreview = null;
        Release("MTR preview", mtrOverlay.Dispose);
        Release("aethernet", () => {
            aethernetGame.Dispose();
            aethernetWindow.Release();
        });
        Release("journal controller", () => {
            journalController.Dispose();
            System.JournalController = null;
        });
        Release("pvp command", pvpDiagnosticCommand.Dispose);
        Release("perf command", perfCommand.Dispose);
        Release("probe command", probeCommand.Dispose);
        Release("report command", reportCommand.Dispose);
        Release("screenshot capture", screenshotCapture.Dispose);
        Release("glass command", glassDiagnosticCommand.Dispose);
        Release("lens command", lensCommand.Dispose);
        Release("zone switch", () => {
            System.ZoneSwitchController?.Dispose();
            System.ZoneSwitchController = null;
        });
        Release("map window", () => {
            System.MapWindow.OnClose();
            System.MapWindow.PlacePalette.Dispose();
            System.MapWindow.QuestLog.Dispose();
        });
        Release("windows", System.WindowManager.Dispose);
        Release("integrations", System.IntegrationsController.Dispose);
        Release("area map", System.AreaMapController.Dispose);
        Release("flag", System.FlagController.Dispose);
        Release("triad index", TripleTriadGame.Dispose);
        Release("aether index", AetherCurrentsGame.Dispose);
        Release("renderer", System.MapRenderer.Dispose);
        Release("draw context", () => (Rendering.MapDrawContext.Current as global::System.IDisposable)?.Dispose());
        Release("commands", System.CommandManager.Dispose);

        Service.PluginInterface.UiBuilder.OpenMainUi -= OpenMapWindow;
        reportLogger.Dispose();
    }
}
