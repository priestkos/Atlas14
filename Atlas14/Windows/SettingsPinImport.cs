using System;
using System.Linq;
using Atlas14.Controllers;
using Atlas14.Data;
using Atlas14.Pins;
using Atlas14.Rendering;
#if ATLAS14_PREVIEW
using ImGuiNET;
#else
using Dalamud.Bindings.ImGui;
#endif

namespace Atlas14.Windows;

/// <summary>
/// Settings > Markers > Pins: the one-time import of WukLamark and Gratis pins into Atlas14's own pin files.
/// Both plugins' files are only read. After the import Atlas14 never reads them again for pins (user decision
/// 2026-12-17: one import, then Atlas14's own format).
/// </summary>
internal static class PinImportPanel {
    private static ImportFound? wuk, gratis;
    private static int fresh;
    private static string status = "";

    public static bool Draw(SystemConfig config) {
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
        if (wuk == null || gratis == null) {
            if (ImGui.Button("Look for pins to import")) {
                var configs = Service.PluginInterface.ConfigDirectory.Parent?.FullName;
                if (configs == null)
                    status = "The plugin config folder was not found.";
                else {
                    wuk = PinImportSources.WukLamark(configs, Service.PlayerState.ContentId);
                    gratis = PinImportSources.Gratis(configs);
                    fresh = store.CountNew(wuk.Pins.Concat(gratis.Pins));
                    status = "";
                }
            }
        }
        else {
            var all = wuk.Pins.Concat(gratis.Pins).ToList();
            ImGui.TextUnformatted($"WukLamark: {Found(wuk)}. Gratis: {Found(gratis)}.");
            if (all.Count > 0)
                ImGui.TextUnformatted(fresh == 0 ? "All of them are already in Atlas14."
                    : $"{fresh} of them are new to Atlas14.");
            ImGui.BeginDisabled(fresh == 0);
            if (ImGui.Button(fresh == 1 ? "Import 1 pin" : $"Import {fresh} pins")) {
                var (added, already, failed) = store.Import(all);
                status = $"Imported {added} pins." + (already > 0 ? $" {already} were imported before." : "")
                    + (failed > 0 ? $" {failed} could not be saved ({store.LastError})." : "");
                wuk = gratis = null;
            }
            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.Button("Cancel"))
                wuk = gratis = null;
        }
        if (status.Length > 0)
            ImGui.TextColored(AtlasTheme.Crystal, status);
        ImGui.TextDisabled("WukLamark and Gratis are only read, never changed. A pin you delete after the import "
            + "does not come back.");
        ImGui.PopTextWrapPos();
        return false;
    }

    private static string Found(ImportFound found) => !found.Present ? "not installed"
        : (found.Pins.Count == 1 ? "1 pin" : $"{found.Pins.Count} pins")
            + (found.Skipped.Count > 0 ? $" ({found.Skipped.Count} skipped)" : "");
}
