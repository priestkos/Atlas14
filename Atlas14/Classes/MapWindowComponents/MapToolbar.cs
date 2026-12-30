using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Utility;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.Interop;
using Atlas14.Compat.Window;
using Lumina.Excel.Sheets;
using Atlas14.Windows;
using Atlas14.Rendering;

namespace Atlas14.Classes.MapWindowComponents;

public unsafe class MapToolbar {
    public void Draw() => Rendering.MapToolbarDrawing.Draw(Activate, DrawLayersContextMenu,
        System.MapWindow.PlacePalette.Overlay);

    internal static void OpenParent() => Activate(ToolbarAction.Parent);

    private static void ShowTool<T>() where T : Window, new() {
        if (System.WindowManager.GetWindow<T>() is { } existing)
            existing.UnCollapseOrShow();
        else
            System.WindowManager.AddWindow(new T(), WindowFlags.OpenImmediately | WindowFlags.RequireLoggedIn);
    }

    private static void Activate(Rendering.ToolbarAction action) {
        switch (action) {
            case ToolbarAction.Parent: {
                    using var valueArgs = new RentedAtkValues(1);
                    valueArgs[0].SetInt(5);

                    using var returnValue = new RentedAtkValues(1);
                    AgentMap.Instance()->ReceiveEvent(returnValue, valueArgs, 1, 0);
                    break;
                }
            case ToolbarAction.Layers: {
                    ImGui.OpenPopup("Atlas_Show_Layers");
                    break;
                }
            case ToolbarAction.Follow: {
                    System.SystemConfig.SetFollowPlayer(!System.SystemConfig.FollowingPlayer);
                    Data.SystemConfig.Save();

                    if (System.SystemConfig.FollowingPlayer) {
                        System.IntegrationsController.OpenOccupiedMap();
                    }
                    break;
                }
            case ToolbarAction.CenterPlayer: {
                    if (Service.ObjectTable.LocalPlayer is null)
                        return;
                    System.MapRenderer.LocatePlayer();

                    if (!System.SystemConfig.FollowingPlayer) {
                        System.IntegrationsController.OpenOccupiedMap();
                        System.MapRenderer.CenterOnGameObject(Service.ObjectTable.LocalPlayer);
                    }
                    break;
                }
            case ToolbarAction.CenterMap: {
                    System.SystemConfig.PauseFollow();
                    System.MapRenderer.DrawOffset = Vector2.Zero;
                    break;
                }
            case ToolbarAction.Search: {
                    if (System.SystemConfig.Palette) {
                        System.MapWindow.OpenPalette();
                        break;
                    }
                    System.WindowManager.AddWindow(new MapSelectionWindow {
                        SingleSelectionCallback = selection => {
                            if (selection?.Map != null) {
                                if (AgentMap.Instance()->SelectedMapId != selection.Map.RowId) {
                                    System.IntegrationsController.OpenMap(selection.Map.RowId);
                                }

                                if (selection.MarkerLocation is { } location) {
                                    System.SystemConfig.PauseFollow();
                                    System.MapRenderer.DrawOffset = -location + DrawHelpers.GetMapCenterOffsetVector();
                                }
                            }
                        },
                    }, WindowFlags.OpenImmediately | WindowFlags.RequireLoggedIn);
                    break;
                }
            case ToolbarAction.Fates:
                if (!MapDrawContext.Current.Fates.OpenOrRequested)
                    System.MapWindow.OpenFateList();
                break;
            case ToolbarAction.Quests:
                ShowTool<QuestListWindow>();
                break;
            case ToolbarAction.FlagHistory:
                ShowTool<FlagHistoryWindow>();
                break;
            case ToolbarAction.Settings: {
                    System.ConfigWindow.UnCollapseOrShow();
                    ImGui.SetWindowFocus(System.ConfigWindow.WindowName);
                    break;
                }
            case ToolbarAction.Close: {
                    System.MapWindow.Close();
                    break;
                }
        }
    }

    private void DrawLayersContextMenu() {
        using var contextMenu = ImRaii.Popup("Atlas_Show_Layers");
        if (!contextMenu)
            return;

        var currentMap = Service.DataManager.GetExcelSheet<Map>().GetRow(AgentMap.Instance()->SelectedMapId);
        if (currentMap.RowId is 0) {
            ImGui.TextUnformatted(UnavailableReason.Map(MapAvailability.NoFloor));
            return;
        }

        if (currentMap.MapType.RowId == 3) {
            foreach (var marker in AgentMap.Instance()->MapMarkers) {
                if (!DrawHelpers.IsRegionIcon(marker.MapMarker.IconId))
                    continue;

                var label = marker.MapMarker.Subtext.AsDalamudSeString();

                if (Rendering.ChromeControls.MenuItem(label.ToString())) {
                    System.IntegrationsController.OpenMap(marker.DataKey);
                    System.SystemConfig.PauseFollow();
                    System.MapRenderer.DrawOffset = Vector2.Zero;
                }
            }
        }

        else {
            var layers = Service.DataManager.GetExcelSheet<Map>().Where(eachMap =>
                eachMap.PlaceName.RowId == currentMap.PlaceName.RowId).Where(eachMap =>
                eachMap.MapIndex != 0).OrderBy(eachMap => eachMap.MapIndex).ToList();

            if (layers.Count is 0) {
                ImGui.Text("No layers for this map");
            }

            foreach (var layer in layers) {
                if (Rendering.ChromeControls.MenuItem(layer.PlaceNameSub.Value.Name.ExtractText(), "",
                    AgentMap.Instance()->SelectedMapId == layer.RowId)) {
                    System.IntegrationsController.OpenMap(layer.RowId);
                    System.SystemConfig.PauseFollow();
                    System.MapRenderer.DrawOffset = Vector2.Zero;
                }
            }
        }
    }
}