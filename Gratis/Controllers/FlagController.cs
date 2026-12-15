using System;
using Dalamud.Hooking;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Gratis.Compat.Classes;
using Gratis.Data;

namespace Gratis.Controllers;

public unsafe class FlagController : IDisposable {
    private readonly Hook<AgentMap.Delegates.SetFlagMapMarker>? setFlagMapMarkerHook;
    private readonly FlagArrivalGame arrival = new();
    private bool restoring;

    public FlagController() {
        setFlagMapMarkerHook ??= Service.Hooker.HookFromAddress<AgentMap.Delegates.SetFlagMapMarker>(
            AgentMap.MemberFunctionPointers.SetFlagMapMarker, OnSetFlagMapMarker);

        if (Service.ClientState is { IsPvP: false }) {
            EnableIntegrations();
        }
    }

    public void Dispose() {
        arrival.Dispose();
        setFlagMapMarkerHook?.Dispose();
    }

    public void EnableIntegrations() {
        setFlagMapMarkerHook?.Enable();
    }

    public void DisableIntegrations() {
        setFlagMapMarkerHook?.Disable();
    }

    internal void RestoreFlag(AgentMap* agent, ArrivalFlag previous, uint iconId) {
        var prior = restoring;
        restoring = true;
        try {
            agent->SetFlagMapMarker(previous.Territory, previous.Map, previous.World.X, previous.World.Y, iconId);
        }
        finally { restoring = prior; }
    }

    private void OnSetFlagMapMarker(AgentMap* thisPtr, uint territoryId, uint mapId, float x, float y, uint iconId) =>
        HookSafety.ExecuteSafe(() => {
            var newFlagData = new Flag(territoryId, mapId, x, y, iconId);
            var dataFile = System.FlagConfig;
            var gratis = System.SystemConfig.IsGratis;
            Rendering.FlagHistoryRetention.TrackPlacement(gratis, restoring,
                () => setFlagMapMarkerHook!.Original.Invoke(thisPtr, territoryId, mapId, x, y, iconId),
                newFlagData.IsFlagSet, arrival.FlagSet, () => {
                    if (!gratis && dataFile.FlagHistory.Contains(newFlagData))
                        return;
                    dataFile.FlagHistory.Remove(newFlagData);
                    dataFile.FlagHistory.AddFirst(newFlagData);
                    Rendering.FlagHistoryRetention.Trim(dataFile.FlagHistory, dataFile.HistoryLimit);
                    dataFile.Save();
                });
        }, Service.Log, "Exception during OnSetFlagMapMarker");
}
