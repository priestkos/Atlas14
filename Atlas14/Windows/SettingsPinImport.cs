using System;
using System.Linq;
using Atlas14.Controllers;
using Atlas14.Pins;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;

namespace Atlas14.Windows;

/// <summary>
/// Settings > Markers > Pins: the one-time import of WukLamark and Gratis pins into Atlas14's own pin files.
/// Both plugins' files are only read. After the import Atlas14 never reads them again for pins (user decision
/// 2026-12-17: one import, then Atlas14's own format).
/// </summary>
internal static class PinImportPanel {
    private static ImportFound? wuk, gratis;
    private static int fresh;
    private static readonly ArmedConfirm travel = new();
    private static string status = "";
    private static string? ledgerProblem;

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
        if (wuk == null || gratis == null) {
            if (SecondaryControls.Button("Look for WukLamark and Gratis pins")) {
                var configs = Service.PluginInterface.ConfigDirectory.Parent?.FullName;
                if (configs == null)
                    status = "The plugin config folder was not found.";
                else {
                    wuk = PinImportSources.WukLamark(configs, Service.PlayerState.ContentId);
                    gratis = PinImportSources.Gratis(configs);
                    fresh = store.CountNew(wuk.Pins.Concat(gratis.Pins), out ledgerProblem);
                    status = "";
                }
            }
        }
        else {
            var all = wuk.Pins.Concat(gratis.Pins).ToList();
            ImGui.TextUnformatted($"WukLamark: {Found(wuk)}. Gratis: {Found(gratis)}.");
            if (wuk.Truncation is { } warning)
                ImGui.TextColored(AtlasTheme.WarmAccent, warning);
            if (all.Count > 0 && ledgerProblem == null)
                ImGui.TextUnformatted(fresh == 0 ? "All of them are already in Atlas14."
                    : $"{fresh} of them are new to Atlas14.");
            ImGui.BeginDisabled(fresh == 0);
            if (SecondaryControls.Button(fresh == 1 ? "Import 1 pin" : $"Import {fresh} pins", kind: KosLib.MaterialButton.Filled)) {
                var result = store.Import(all);
                ledgerProblem = result.LedgerError;
                status = $"Imported {result.Added} pins." + (result.Already > 0 ? $" {result.Already} were imported before." : "")
                    + (result.Failed > 0 ? $" {result.Failed} could not be saved ({store.LastError})." : "");
                wuk = gratis = null;
            }
            ImGui.EndDisabled();
            if (SecondaryControls.Button("Cancel", inline: true))
                wuk = gratis = null;
        }
        DrawLedgerProblem(store);
        if (status.Length > 0)
            ImGui.TextColored(AtlasTheme.Crystal, status);
        ImGui.TextDisabled("WukLamark and Gratis are only read, never changed. A pin you delete after the import "
            + "does not come back.");
        ImGui.PopTextWrapPos();
        return false;
    }

    /// <summary>The list of imported pins could not be saved or read: say so, and offer the way out.</summary>
    private static void DrawLedgerProblem(PinStore store) {
        if (store.LedgerUnsaved) {
            ImGui.TextColored(AtlasTheme.WarmAccent, $"The list of imported pins could not be saved"
                + (ledgerProblem == null ? ". " : $" ({ledgerProblem}). ")
                + "Until it is, a pin you delete could come back with a later import.");
            if (SecondaryControls.Button("Save the list again"))
                ledgerProblem = store.SaveLedger();
        }
        else if (ledgerProblem != null) {
            ImGui.TextColored(AtlasTheme.WarmAccent, $"The list of pins imported before could not be read ({ledgerProblem}), "
                + "so nothing can be imported. Try again later, or start a new list: the old file is kept, but pins you "
                + "imported and then deleted can be imported again.");
            if (SecondaryControls.Button("Start a new list")) {
                ledgerProblem = store.StartNewLedger();
                wuk = gratis = null;
                status = "";
            }
        }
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

    private static string Found(ImportFound found) => !found.Present ? "not installed"
        : (found.Pins.Count == 1 ? "1 pin" : $"{found.Pins.Count} pins")
            + (found.Skipped.Count > 0 ? $" ({found.Skipped.Count} skipped)" : "");
}
