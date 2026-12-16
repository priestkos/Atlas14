using System;
using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Atlas14.Rendering;

namespace Atlas14.Controllers;

public sealed partial class QuestLogGame {
    private sealed record AbandonCheck(uint Quest, uint[] Before, long Deadline);
    private AbandonCheck? abandonCheck;

    public unsafe bool Abandon(QuestLogQuest quest) {
        const uint offset = 65536;
        if (!quest.CanAbandon || quest.Bucket == QuestBucket.Scenario || quest.RowId < offset
            || quest.RowId - offset > ushort.MaxValue)
            return false;
        if (!Service.ClientState.IsLoggedIn || Service.ClientState.IsPvP || !System.SystemConfig.IsAtlas)
            return false;
        var manager = QuestManager.Instance();
        var journal = Journal.Instance();
        var id = (ushort)(quest.RowId - offset);
        if (manager == null || journal == null || !manager->IsQuestAccepted(id))
            return false;
        var before = Snapshot.Quests.Select(q => q.RowId).ToArray();
        Service.Log.Information($"[QuestLog] Abandoning quest {id} ({quest.Name}) at the player's request");
        journal->AbandonQuest(Journal.QuestType.NormalQuest, id);
        abandonCheck = new(quest.RowId, before, Environment.TickCount64 + 4000);
        nextRead = 0;
        return true;
    }

    private void CheckAbandon(long now, IReadOnlyDictionary<uint, byte> accepted) {
        if (abandonCheck is not { } check || now < check.Deadline)
            return;
        abandonCheck = null;
        var gone = check.Before.Where(id => !accepted.ContainsKey(id)).ToArray();
        if (gone.Length == 1 && gone[0] == check.Quest)
            Service.Log.Information($"[QuestLog] Abandon confirmed: quest {check.Quest - 65536u} left the accepted list");
        else
            Service.Log.Warning($"[QuestLog] Abandon of quest {check.Quest - 65536u} did not match what the game did; "
                + $"quests no longer accepted: [{string.Join(", ", gone.Select(id => id - 65536u))}]");
    }
}
