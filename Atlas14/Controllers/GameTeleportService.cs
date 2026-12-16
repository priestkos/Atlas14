using System.Linq;
using Dalamud.Game.ClientState.Conditions;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace Atlas14.Controllers;

internal sealed class GameTeleportService {
    private readonly TeleportFare fare = new();
    public void ClearConfirmation() => fare.Clear();
    public static bool CanTeleport() => BlockedReason().Length == 0;
    public static unsafe string BlockedReason() {
        if (Service.ClientState.IsPvP)
            return "Teleport unavailable in PvP";
        if (!Service.ClientState.IsLoggedIn || Service.ObjectTable.LocalPlayer == null)
            return "Teleport unavailable";
        if (Service.Condition[ConditionFlag.BetweenAreas] || Service.Condition[ConditionFlag.BetweenAreas51])
            return "Changing areas";
        if (AgentMap.Instance()->IsPlayerMoving)
            return "Stop moving to teleport";
        if (Service.Condition[ConditionFlag.InCombat])
            return "In combat";
        if (Service.ObjectTable.LocalPlayer.IsCasting)
            return "Finish casting to teleport";
        if (Service.ClientState.IsPvP || ActionManager.Instance()->GetActionStatus(ActionType.Action, 5) != 0)
            return "Teleport unavailable here";
        return "";
    }

    public unsafe string Request(PlaceEntry place, bool confirmed, PlaceIndexGame index, bool enabled = true,
        bool requireQuote = false) {
        if (Service.ClientState.IsPvP) {
            ClearConfirmation();
            return "Teleport unavailable in PvP";
        }
        if (!System.SystemConfig.IsAtlas || !enabled || place.IsShard || place.Kind != PlaceKind.Aetheryte
            || place.AetheryteId == 0)
            return "This place is display-only.";
        if (!Service.ClientState.IsLoggedIn || !UIState.Instance()->IsAetheryteUnlocked(place.AetheryteId))
            return "Not attuned — show this place on the map.";
        var offered = index.Access(place).Cost;
        Telepo.Instance()->UpdateAetheryteList();
        var destination = Service.AetheryteList.FirstOrDefault(a => a.AetheryteId == place.AetheryteId
            && a.SubIndex == 0);
        if (destination == null) {
            ClearConfirmation();
            index.Invalidate();
            return "Teleport is unavailable for this destination.";
        }
        if (!CanTeleport())
            return "Unable to teleport now. Leave combat or finish your current action.";
        var threshold = requireQuote ? 0 : System.SystemConfig.TravelConfirmGil;
        var message = fare.Check(place, offered, destination.GilCost, threshold, confirmed);
        if (message == TeleportFare.Changed)
            index.Invalidate();
        if (message.Length != 0)
            return message;
        return Telepo.Instance()->Teleport(place.AetheryteId, 0) ? "Teleport requested."
            : "The game refused the teleport.";
    }
}
