using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Game.Text.SeStringHandling.Payloads;
using Dalamud.IoC;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Rendering;
using Atlas14.Compat.CommandManager;
using Lumina.Excel.Sheets;

namespace Atlas14.Controllers;

internal sealed unsafe class CoordinateShareGame {
    [PluginService] private IChatGui Chat { get; set; } = null!;
    private static CoordinateShareGame? current;
    private static LinkCursor hovered;
    public static void Register() {
        if (current != null)
            return;
        current = new();
        Service.PluginInterface.Inject(current);
        System.CommandManager.RegisterCommand(new CommandHandler {
            ActivationPath = "/link",
            Delegate = args => current.Link(args)
        });
    }

    public static void Observe(Vector2 world, uint map, uint territory) =>
        hovered = new(world, map, territory, Environment.TickCount64);

    public static string Text(uint mapId, Vector2 world) {
        if (!float.IsFinite(world.X) || !float.IsFinite(world.Y)
            || Service.DataManager.GetExcelSheet<Map>().GetRowOrDefault(mapId) is not { SizeFactor: > 0 } map)
            return "";
        return CoordinateShare.Text(CoordinateShare.WorldToMap(world, new(map.OffsetX, map.OffsetY),
            map.SizeFactor / 100f),
            map.PlaceName.ValueNullable?.Name.ExtractText() ?? "Map");
    }

    public static void CopyPlayer() {
        var player = Service.ObjectTable.LocalPlayer;
        var agent = AgentMap.Instance();
        if (!System.SystemConfig.IsAtlas || player == null || agent == null)
            return;
        var text = Text(agent->CurrentMapId, new(player.Position.X, player.Position.Z));
        if (text.Length > 0)
            MapDrawContext.Current.ContextMenu.Copy(text);
    }

    private void Link(string[] args) {
        if (!System.SystemConfig.IsAtlas) {
            Chat.Print("[Atlas14] Map links are available in Atlas14 style.");
            return;
        }
        var agent = AgentMap.Instance();
        if (agent == null || !Service.ClientState.IsLoggedIn) {
            Chat.Print("[Atlas14] No map position is available.");
            return;
        }
        var sample = hovered;
        var source = sample.Select(args, agent->SelectedMapId, agent->SelectedTerritoryId, Environment.TickCount64);
        if (source == CoordinateLinkSource.Unavailable) {
            Chat.Print("[Atlas14] Hover the map and try the cursor link again.");
            return;
        }
        uint map, territory;
        Vector2 world;
        if (source == CoordinateLinkSource.Cursor) {
            map = sample.Map;
            territory = sample.Territory;
            world = sample.World;
        }
        else if (Service.ObjectTable.LocalPlayer is { } player) {
            map = agent->CurrentMapId;
            territory = agent->CurrentTerritoryId;
            world = new(player.Position.X, player.Position.Z);
        }
        else {
            Chat.Print("[Atlas14] No player position is available.");
            return;
        }
        var text = Text(map, world);
        if (map == 0 || territory == 0 || text.Length == 0) {
            Chat.Print("[Atlas14] No map position is available.");
            return;
        }
        var payload = new MapLinkPayload(territory, map, (int)MathF.Round(world.X * 1000),
            (int)MathF.Round(world.Y * 1000));
        var message = new SeStringBuilder().AddText("[Atlas14] ").Add(payload).AddText(text).Add(
            RawPayload.LinkTerminator).Build();
        Chat.Print(message);
        ImGui.SetClipboardText(text);
        MapDrawContext.Current.ContextMenu.Notify("Copied " + text);
    }
}
