using System;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Atlas14.Compat.CommandManager;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace Atlas14.Controllers;

// The shared vnavmesh subscriber exposes no provider identity. Use only MTR's own query endpoints.
internal sealed class MtrOverlay : IDisposable {
    [PluginService] private IChatGui Chat { get; set; } = null!;
    private readonly MtrPreview preview = new();
    private readonly CommandHandler command;
    private volatile bool invalidated;

    public MtrOverlay() {
        Service.PluginInterface.Inject(this);
        command = new() { ActivationPath = "/mtr", Delegate = Run };
        System.CommandManager.RegisterCommand(command);
        Service.PluginInterface.ActivePluginsChanged += PluginsChanged;
        Service.Framework.Update += Update;
    }

    private void PluginsChanged(IActivePluginsChangedEventArgs args) {
        if (args.AffectedInternalNames.Contains("MappingTheRealm")) invalidated = true;
    }

    private static unsafe MtrFlag? CurrentFlag() {
        if (!Service.ClientState.IsLoggedIn || Service.ClientState.IsPvP || Service.ObjectTable.LocalPlayer == null
            || Service.Condition[ConditionFlag.BetweenAreas] || Service.Condition[ConditionFlag.BetweenAreas51]) return null;
        var map = AgentMap.Instance();
        if (map == null || map->FlagMarkerCount == 0 || map->CurrentMapId == 0 || map->CurrentTerritoryId == 0
            || map->CurrentTerritoryId != Service.ClientState.TerritoryType
            || map->SelectedTerritoryId != map->CurrentTerritoryId || map->SelectedMapId != map->CurrentMapId) return null;
        ref var flag = ref map->FlagMapMarkers[0];
        return flag.MapId == map->CurrentMapId && flag.TerritoryId == map->CurrentTerritoryId
            ? new(flag.TerritoryId, flag.MapId, new(flag.XFloat, flag.YFloat)) : null;
    }

    private void Run(string[] args) {
        if (args is ["off"]) {
            preview.Clear();
            Chat.Print("[Atlas14] MTR preview cleared.");
            return;
        }
        if (args is not ([] or ["preview"])) {
            Chat.Print("[Atlas14] /atlas mtr preview | off");
            return;
        }
        preview.Clear();
        invalidated = false;
        try {
            if (CurrentFlag() is not { } flag || Service.ObjectTable.LocalPlayer is not { } player) {
                Chat.Print("[Atlas14] View your current map with a flag on it first (outside PvP).");
                return;
            }
            var from = player.Position;
            var pi = Service.PluginInterface;
            if (!pi.InstalledPlugins.Any(p => p.IsLoaded && p.InternalName == "MappingTheRealm" && p.Version.Major == 2)
                || pi.GetIpcSubscriber<int>("MappingTheRealm.ApiVersion").InvokeFunc() != 1) {
                Chat.Print("[Atlas14] MappingTheRealm 2.x (API 1) is required.");
                return;
            }
            var mesh = pi.GetIpcSubscriber<(uint, bool, bool, bool, bool, float)>("MappingTheRealm.GetMeshStatus").InvokeFunc();
            if (mesh.Item1 != flag.Territory || !mesh.Item2 || mesh.Item5 || !MtrPreview.Valid(from)
                || pi.GetIpcSubscriber<Vector3?>("MappingTheRealm.GetMapFlagPosition").InvokeFunc() is not { } to
                || !MtrPreview.Valid(to) || CurrentFlag() != flag || invalidated) {
                Chat.Print("[Atlas14] No ready MTR ground mesh or reachable flag floor for this map.");
                return;
            }
            var path = pi.GetIpcSubscriber<Vector3, Vector3, bool, CancellationToken, Task<Vector3[]>>(
                "MappingTheRealm.CalculatePath");
            preview.Start(flag, Environment.TickCount64, token => path.InvokeFunc(from, to, false, token));
            Chat.Print(preview.Active ? "[Atlas14] Requested a 30-second walking preview, not live navigation. /atlas mtr off to clear."
                : "[Atlas14] MTR path query unavailable.");
        }
        catch (Exception ex) {
            preview.Clear();
            Service.Log.Debug(ex, "[Atlas14] MTR preview unavailable.");
            Chat.Print("[Atlas14] MTR preview unavailable.");
        }
    }

    private void Update(IFramework framework) {
        if (!preview.Active) return;
        try {
            var waiting = preview.Points.Length == 0;
            var flag = invalidated ? null : CurrentFlag();
            preview.Update(flag, Environment.TickCount64);
            if (flag != null && waiting && !preview.Active) Chat.Print("[Atlas14] No MTR walking path returned.");
        }
        catch (Exception ex) {
            preview.Clear();
            Service.Log.Debug(ex, "[Atlas14] MTR preview cleared.");
        }
    }

    public void Draw(MapRendererFrame frame) {
        if (preview.Points.Length == 0 || invalidated) return;
        preview.Update(CurrentFlag(), Environment.TickCount64);
        var list = ImGui.GetWindowDrawList();
        var origin = ImGui.GetWindowPos();
        var scale = MapDrawContext.Current.GlobalScale;
        var ink = ImGui.GetColorU32(new Vector4(.2f, .95f, .85f, .95f));
        var outline = ImGui.GetColorU32(new Vector4(.03f, .08f, .12f, .85f));
        Vector2? previous = null;
        foreach (var point in preview.Points) {
            var screen = frame.WorldToScreen(new(point.X, point.Z), origin);
            if (previous is { } start) {
                list.AddLine(start, screen, outline, 5 * scale);
                list.AddLine(start, screen, ink, 2.5f * scale);
            }
            previous = screen;
        }
    }

    public void Dispose() {
        Service.Framework.Update -= Update;
        Service.PluginInterface.ActivePluginsChanged -= PluginsChanged;
        System.CommandManager.RemoveCommand(command);
        preview.Dispose();
    }
}
