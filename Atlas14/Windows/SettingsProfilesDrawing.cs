using System;
using System.Numerics;
using Atlas14.Data;
using Atlas14.Rendering;
using Dalamud.Bindings.ImGui;
using KosLib;

namespace Atlas14.Windows;

public static class SettingsProfilesDrawing {
    private const double MessageSeconds = 6;
    private static SettingsProfileSet? owner;
    private static int selected;
    private static string name = "";
    private static string message = "";
    private static double messageUntil;
    private static bool revertArmed;
    private static readonly ArmedConfirm deleteConfirm = new();
    private static ProfileData? incoming;
    private static int incomingKnown;
    private static string incomingName = "";

    private static void Say(string text) {
        message = text;
        messageUntil = ImGui.GetTime() + MessageSeconds;
    }

    private static void Select(SettingsProfileSet set, int slot) {
        selected = slot;
        name = set.Find(slot)?.Name ?? "";
        message = "";
        deleteConfirm.Clear();
    }

    private static void SyncSelection(SettingsProfileSet set) {
        if (selected == 0 && set.Profiles.Count == 0)
            return;
        if (set.Find(selected) == null)
            Select(set, set.Profiles.Count > 0 ? set.Profiles[0].Slot : 0);
    }

    public static bool Draw(SystemConfig config) {
        var set = config.ProfileOptions;
        var scale = SettingsTheme.Scale;
        var changed = false;
        if (!ReferenceEquals(owner, set)) {
            owner = set;
            selected = 0;
            message = "";
            incoming = null;
            MappyImportPanel.Reset();
            revertArmed = false;
            deleteConfirm.Clear();
            name = "";
        }
        SyncSelection(set);
        if (message.Length > 0 && ImGui.GetTime() > messageUntil)
            message = "";
        var width = MathF.Max(1, ImGui.GetContentRegionAvail().X);
        var first = true;
        foreach (var profile in set.Profiles) {
            ImGui.PushID(profile.Slot);
            if (NameChip("##profile-chip", profile.Name, selected == profile.Slot, width, !first))
                Select(set, profile.Slot);
            ImGui.PopID();
            first = false;
        }
        if (set.Profiles.Count == 0)
            ImGui.TextDisabled("No profiles yet.");
        ImGui.BeginDisabled(set.FreeSlot() == 0);
        if (SecondaryControls.Button("Save current settings as profile", kind: MaterialButton.Filled)) {
            Select(set, ProfileManager.Save(config, ""));
            changed = true;
        }
        ImGui.EndDisabled();
        if (set.FreeSlot() == 0)
            ImGui.TextWrapped($"All {SettingsProfileSet.Limit} profile slots are used. Delete one to save another.");
        if (set.Find(selected) is { } profile2) {
            ImGui.SetNextItemWidth(width);
            ImGui.InputText("##profile-name", ref name, 80, ImGuiInputTextFlags.EnterReturnsTrue);
            if (ImGui.IsItemDeactivatedAfterEdit()) {
                if (name.Trim().Length > 0 && name != profile2.Name) {
                    if (ProfileManager.Rename(config, selected, name))
                        changed = true;
                    else
                        Say("Could not save that name. The original profile is unchanged.");
                }
                name = set.Find(selected)?.Name ?? "";
            }
            if (SecondaryControls.Button("Apply profile", kind: MaterialButton.Filled)) {
                var count = ProfileManager.Apply(config, selected);
                Say(count < 0 ? "That profile could not be read."
                    : count == 0 ? "Already matches your settings." : $"Applied {profile2.Name}: {count} settings changed.");
                deleteConfirm.Clear();
                changed |= count > 0;
            }
            var deleteKey = "delete:" + selected;
            var deleteLabel = deleteConfirm.IsArmed(deleteKey)
                ? "Confirm delete " + profile2.Name
                : "Delete";
            if (SecondaryControls.Button(deleteLabel, inline: true)
                && deleteConfirm.Click(deleteKey)) {
                ProfileManager.Delete(config, selected);
                changed = true;
            }
        }
        ImGui.BeginDisabled(set.Undo.Length == 0);
        if (SecondaryControls.Button("Undo last applied profile")) {
            Say(ProfileManager.Undo(config) ? "Restored your settings from before." : "Nothing to undo.");
            changed = true;
        }
        ImGui.EndDisabled();
        if (set.Undo.Length == 0)
            UnavailableDrawing.Control(UnavailableReason.Action(UnavailableAction.NoUndo), scale);
        if (revertArmed && !ProfileManager.HasUnsavedChanges(config))
            revertArmed = false;
        var inline = false;
        bool Quiet(string label) {
            var clicked = SecondaryControls.Button(label, inline);
            inline = true;
            return clicked;
        }
        if (set.Find(selected) != null && Quiet("Copy as text")) {
            ImGui.SetClipboardText(ProfileManager.Export(config, selected));
            Say("Copied. Paste it anywhere to share this profile.");
        }
        if (incoming == null && !MappyImportPanel.Open
            && Quiet("Import from clipboard")) {
            if (ProfileCodec.TryDecode(ImGui.GetClipboardText(), out var data, out var error)) {
                incoming = data;
                incomingName = data!.Name;
                incomingKnown = ProfileCodec.Recognised(data);
                message = "";
            }
            else
                Say(error);
        }
        if (incoming == null && !MappyImportPanel.Open) {
            var clicked = Quiet("Import from Mappy");
            MappyImportPanel.ButtonBounds = MappyImportPanel.ItemBounds();
            if (clicked) {
                message = "";
                MappyImportPanel.Scan(config);
            }
        }
        if (!revertArmed && Quiet("Revert to defaults")) {
            if (ProfileManager.HasUnsavedChanges(config)) {
                revertArmed = true;
                message = "";
            }
            else {
                var count = ProfileManager.RevertToDefaults(config);
                Say(count == 0 ? "Already on the defaults." : $"Reverted {count} settings to the defaults.");
                changed |= count > 0;
            }
        }
        var importVisible = incoming != null || MappyImportPanel.Open;
        if (incoming != null) {
            ImGui.TextWrapped($"Import {incomingKnown} settings from this profile? It is saved to a slot; nothing "
                + "changes until you apply it.");
            ImGui.SetNextItemWidth(width);
            ImGui.InputText("##profile-import-name", ref incomingName, 80);
            ImGui.BeginDisabled(set.FreeSlot() == 0);
            if (SecondaryControls.Button("Save imported profile", kind: MaterialButton.Filled)) {
                var slot = ProfileManager.Import(config, incoming, incomingName);
                if (slot == 0) {
                    Say("Could not save the imported profile. It may be too large. Try a shorter name.");
                } else {
                    Select(set, slot);
                    Say("Imported " + name + ". Apply it when you are ready.");
                    incoming = null;
                    changed = true;
                }
            }
            ImGui.EndDisabled();
            if (SecondaryControls.Button("Cancel", inline: true))
                incoming = null;
            if (set.FreeSlot() == 0)
                ImGui.TextDisabled("Delete a profile first to make room.");
        }
        changed |= MappyImportPanel.Draw(config, Say);
        if (revertArmed) {
            ImGui.PushStyleColor(ImGuiCol.Text, AtlasTheme.WarmAccent);
            ImGui.TextWrapped("Your current settings are not saved as a profile. Reverting replaces them. You can "
                + "undo once afterwards.");
            ImGui.PopStyleColor();
            ImGui.BeginDisabled(set.FreeSlot() == 0);
            if (SecondaryControls.Button("Save, then revert", kind: MaterialButton.Filled)) {
                Select(set, ProfileManager.Save(config, ""));
                var count = ProfileManager.RevertToDefaults(config);
                Say($"Saved {name}, then reverted {count} settings to the defaults.");
                revertArmed = false;
                changed = true;
            }
            ImGui.EndDisabled();
            if (set.FreeSlot() == 0)
                UnavailableDrawing.Control(UnavailableReason.Action(UnavailableAction.ProfilesFull), scale);
            if (SecondaryControls.Button("Revert anyway")) {
                var count = ProfileManager.RevertToDefaults(config);
                Say($"Reverted {count} settings to the defaults.");
                revertArmed = false;
                changed |= count > 0;
            }
            var cancel = importVisible ? "Cancel##profile-revert" : "Cancel";
            if (SecondaryControls.Button(cancel, inline: true))
                revertArmed = false;
            if (set.FreeSlot() == 0)
                ImGui.TextWrapped("All profile slots are used, so it cannot be saved first.");
        }
        if (message.Length > 0) {
            ImGui.PushStyleColor(ImGuiCol.Text, AtlasTheme.Secondary);
            ImGui.TextWrapped(message);
            ImGui.PopStyleColor();
        }
        return changed;
    }

    internal static bool NameChip(string id, string title, bool selected, float width, bool inline) {
        var size = new Vector2(MathF.Min(width, SecondaryControls.Width(title)), ImGui.GetFrameHeight());
        if (inline)
            SecondaryControls.ContinueRow(size.X);
        var label = ChromeControls.FitLabel(title, MathF.Max(1, size.X - 2 * ImGui.GetStyle().FramePadding.X));
        var min = ImGui.GetCursorScreenPos();
        var clicked = ChromeControls.Button(id, size);
        var list = ImGui.GetWindowDrawList();
        var radius = size.Y / 2;
        var fill = selected ? AtlasTheme.WarmAccent with { W = .2f } : AtlasTheme.Surface;
        list.AddRectFilled(min, min + size, ImGui.GetColorU32(fill), radius);
        list.AddRect(min, min + size, ImGui.GetColorU32(selected ? AtlasTheme.WarmAccent : AtlasTheme.Border), radius);
        ChromeControls.Feedback(list, min, min + size, selected, scale: SettingsTheme.Scale, radius: radius);
        list.AddText(min + (size - ImGui.CalcTextSize(label)) / 2, ImGui.GetColorU32(AtlasTheme.Primary), label);
        if (label != title)
            ChromeControls.Tooltip(title, scale: SettingsTheme.Scale);
        return clicked;
    }
}
