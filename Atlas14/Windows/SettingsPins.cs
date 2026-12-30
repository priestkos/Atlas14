using System.Linq;
using Atlas14.Controllers;
using Atlas14.Pins;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

internal static class PinsPanel {
    private static readonly ArmedConfirm travel = new();
    private static string status = "";

    public static bool Draw() {
        var store = TravelIntegration.Assistance.PinLayer?.Store;
        if (store == null) {
            ImGui.TextDisabled("Pins are not ready yet.");
            return false;
        }
        ImGui.PushTextWrapPos(0);
        ImGui.TextUnformatted($"{store.Count:N0} saved pins.");
        if (store.LoadProblems.Count > 0)
            ImGui.TextColored(AtlasTheme.WarmAccent, $"{store.LoadProblems.Count} pin files could not be read: "
                + string.Join(", ", store.LoadProblems.Take(3)));
        if (store.MigrationProblem is { } migration)
            ImGui.TextColored(AtlasTheme.WarmAccent, migration);
        DrawOtherWorlds(store);
        if (status.Length > 0)
            ImGui.TextColored(AtlasTheme.Crystal, status);
        ImGui.PopTextWrapPos();
        return false;
    }

    /// <summary>Your This world pins on other worlds, with a Lifestream button (two clicks) to go there.</summary>
    private static void DrawOtherWorlds(PinStore store) {
        var here = store.Place;
        if (here.WorldId == 0)
            return;
        var away = store.All.Where(p => p.WorldScope == PinWorldScope.ThisWorld && p.WorldId != 0 && p.WorldId != here.WorldId
            && (p.Owner == PinOwner.Everyone || p.OwnerHash == here.CharacterHash)).OrderBy(p => p.WorldId).ThenBy(p => p.Title)
            .Take(50).ToList();
        if (away.Count == 0)
            return;
        ImGui.TextUnformatted(away.Count == 1 ? "1 pin is on another world:" : $"{away.Count} pins are on other worlds:");
        var lifestream = LifestreamIpc.Available;
        foreach (var pin in away) {
            ImGui.PushID(pin.Id.GetHashCode());
            ImGui.AlignTextToFramePadding();
            ImGui.BulletText($"{pin.Title} ({store.WorldName(pin.WorldId)})");
            if (lifestream) {
                var key = $"{pin.Id}:{pin.WorldId}:{here.WorldId}:{here.CharacterHash}";
                var label = travel.IsArmed(key) ? "Click again to travel" : $"Go to {store.WorldName(pin.WorldId)}";
                if (SecondaryControls.Button(label, inline: true)
                    && travel.Click(key)) {
                    status = LifestreamIpc.ChangeWorld(pin.WorldId)
                        ? $"Lifestream is taking you to {store.WorldName(pin.WorldId)}."
                        : LifestreamIpc.LastError.Length > 0 ? $"Lifestream did not answer ({LifestreamIpc.LastError})."
                        : "Lifestream is busy or cannot go to that world.";
                }
            }
            ImGui.PopID();
        }
        if (!lifestream)
            ImGui.TextDisabled("Install and load Lifestream to get a button that takes you to that world.");
    }
}
