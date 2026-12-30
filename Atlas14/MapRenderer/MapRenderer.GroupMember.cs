using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Classes;
using Lumina.Excel.Sheets;

namespace Atlas14.MapRenderer;

public unsafe partial class MapRenderer {
    private void DrawGroupMembers() {
        var localId = Service.ObjectTable.LocalPlayer?.EntityId;
        var selectedTerritory = AgentMap.Instance()->SelectedTerritoryId;
        foreach (var partyMember in GroupManager.Instance(
            )->MainGroup.PartyMembers[..GroupManager.Instance()->MainGroup.MemberCount]) {
            if (partyMember.EntityId is 0xE0000000 || Service.ClientState.IsPvP && partyMember.EntityId == 0)
                continue;
            if (partyMember.EntityId == localId)
                continue;
            if (partyMember.TerritoryType != selectedTerritory)
                continue;

            DrawHelpers.DrawMapMarker(new MarkerInfo {
                Source = Rendering.MapMarkerSource.Party,
                Position = (new Vector2(partyMember.Position.X, partyMember.Position.Z)
                    * DrawHelpers.GetMapScaleFactor() - DrawHelpers.GetMapOffsetVector()
                    + DrawHelpers.GetMapCenterOffsetVector())
                    * Scale,
                Offset = DrawPosition,
                Scale = Scale,
                IconId = 60421,
                PrimaryText = () => partyMember.NameString,
                SecondaryText = () => $"{Service.DataManager.GetExcelSheet<ClassJob>().GetRow(partyMember.ClassJob).Abbreviation.ExtractText()}\t"
                    + $"Lv. {partyMember.Level}",
            });
        }

        if (!GroupManager.Instance()->MainGroup.IsAlliance)
            return;
        foreach (var allianceMember in GroupManager.Instance()->MainGroup.AllianceMembers) {
            if (allianceMember.EntityId is 0xE0000000 or 0)
                continue;
            if (!Rendering.GroupTerritory.Matches(allianceMember.TerritoryType, selectedTerritory))
                continue;
            if (Service.ClientState.IsPvP && (allianceMember.Flags & 1) == 0)
                continue;
            if (allianceMember.EntityId == localId
                || GroupManager.Instance()->MainGroup.IsEntityIdInParty(allianceMember.EntityId))
                continue;
            if (AgentMap.Instance()->SelectedMapId != AgentMap.Instance()->CurrentMapId)
                continue;

            DrawHelpers.DrawMapMarker(new MarkerInfo {
                Source = Rendering.MapMarkerSource.Alliance,
                Position = (new Vector2(allianceMember.Position.X, allianceMember.Position.Z)
                    * DrawHelpers.GetMapScaleFactor() - DrawHelpers.GetMapOffsetVector()
                    + DrawHelpers.GetMapCenterOffsetVector())
                    * Scale,
                Offset = DrawPosition,
                Scale = Scale,
                IconId = 60403,
                PrimaryText = () => allianceMember.NameString,
                SecondaryText = () => $"{Service.DataManager.GetExcelSheet<ClassJob>().GetRow(allianceMember.ClassJob).Abbreviation.ExtractText()}\t"
                    + $"Lv. {allianceMember.Level}",
            });
        }
    }
}