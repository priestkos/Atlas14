using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Atlas14.Compat.CommandManager;
using Atlas14.Pins;
using Dalamud.IoC;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Atlas14.Classes;

/// <summary>
/// <c>/atlas probe</c>: read-only checks for the features that rest on something outside Atlas14 (plan milestone 1).
/// It prints what Lifestream answers over IPC and what a WukLamark or Gratis pin import would find. It writes
/// nothing, calls no Lifestream action, and reads the other plugins' files without changing them.
/// </summary>
internal sealed class ProbeCommand : IDisposable {
    // Lifestream registers its IPC with ECommons EzIPC.Init(this), whose prefix is the plugin's internal name: that
    // is inferred from the ECommons default, which is why the probe calls one harmless query to confirm it.
    internal const string LifestreamBusy = "Lifestream.IsBusy";
    private const int MaxFiles = 5000;

    [PluginService] private IChatGui ChatGui { get; set; } = null!;
    [PluginService] private IPlayerState PlayerState { get; set; } = null!;
    private readonly CommandHandler command;

    public ProbeCommand() {
        Service.PluginInterface.Inject(this);
        command = new CommandHandler { ActivationPath = "/probe", Delegate = _ => Run() };
        System.CommandManager.RegisterCommand(command);
    }

    private void Run() {
        foreach (var line in Lines())
            ChatGui.Print("[Atlas14 probe] " + line);
    }

    private IEnumerable<string> Lines() {
        var place = CurrentPlace();
        yield return $"Here: territory {place.TerritoryId}, world {place.WorldId}, ward {place.WardId}, "
            + $"character {(place.CharacterHash == null ? "not logged in" : "known")}.";
        yield return Lifestream();
        var configs = Service.PluginInterface.ConfigDirectory.Parent;
        if (configs == null) {
            yield return "Plugin config folder not found.";
            yield break;
        }
        foreach (var line in WukLamark(new DirectoryInfo(Path.Combine(configs.FullName, "WukLamark")), place, PlayerState.ContentId))
            yield return line;
        yield return Gratis(new FileInfo(Path.Combine(configs.FullName, "Gratis", "System.config.json")));
    }

    private unsafe PinPlace CurrentPlace() {
        var housing = HousingManager.Instance();
        var ward = housing != null ? housing->GetCurrentWard() : (sbyte)-1;
        var world = PlayerState.IsLoaded ? PlayerState.CurrentWorld.RowId : 0;
        return new PinPlace(Service.ClientState.TerritoryType, world, ward, CharacterHash.Of(PlayerState.ContentId));
    }

    private static string Lifestream() {
        var plugin = Service.PluginInterface.InstalledPlugins.FirstOrDefault(p => p.InternalName == "Lifestream");
        if (plugin == null)
            return "Lifestream: not installed. The travel buttons would stay hidden.";
        var state = $"Lifestream {plugin.Version}: {(plugin.IsLoaded ? "loaded" : "installed, not loaded")}";
        if (!plugin.IsLoaded)
            return state + ". The travel buttons would stay hidden.";
        try {
            var busy = Service.PluginInterface.GetIpcSubscriber<bool>(LifestreamBusy).InvokeFunc();
            return $"{state}. {LifestreamBusy} answered {busy}: the IPC prefix is confirmed.";
        }
        catch (Exception error) {
            return $"{state}. {LifestreamBusy} did not answer ({error.GetType().Name}): the IPC prefix is not confirmed.";
        }
    }

    private static IEnumerable<string> WukLamark(DirectoryInfo root, PinPlace place, ulong contentId) {
        if (!root.Exists) {
            yield return "WukLamark: no config folder, nothing to import.";
            yield break;
        }
        var markers = ReadAll(new DirectoryInfo(Path.Combine(root.FullName, "markers")));
        var templates = ReadAll(new DirectoryInfo(Path.Combine(root.FullName, "templates")));
        var defaultFile = new FileInfo(Path.Combine(root.Parent!.FullName, "WukLamark.json"));
        var scan = WukLamarkImport.Scan(markers, templates, contentId, ReadDefaultTemplate(defaultFile));
        var here = scan.Pins.Count(p => PinVisibility.Shows(p, place));
        yield return $"WukLamark: {markers.Count} marker files, {templates.Count} template files -> {scan.Pins.Count} pins "
            + $"({scan.ThisWorld} this world, {scan.AllWorlds} all worlds; {scan.Everyone} everyone, {scan.Mine} one character), "
            + $"{here} would show here, {scan.Skipped.Count} skipped.";
        foreach (var reason in scan.Skipped.Take(5))
            yield return "  skipped " + reason;
    }

    /// <summary>WukLamark's own config (Newtonsoft) holds a user-edited Default template under DefaultTemplate.</summary>
    private static string? ReadDefaultTemplate(FileInfo file) {
        if (!file.Exists || file.Length > WukLamarkImport.MaxFileBytes)
            return null;
        try {
            using var doc = global::System.Text.Json.JsonDocument.Parse(File.ReadAllText(file.FullName));
            return doc.RootElement.TryGetProperty("DefaultTemplate", out var t) ? t.GetRawText() : null;
        }
        catch (Exception) {
            return null;
        }
    }

    private static string Gratis(FileInfo file) {
        if (!file.Exists)
            return "Gratis: no settings file, nothing to import.";
        if (file.Length > 8 * 1024 * 1024)
            return "Gratis: settings file is larger than 8 MB, not read.";
        try {
            var count = GratisPinImport.CountPins(File.ReadAllText(file.FullName));
            return count < 0 ? "Gratis: settings file is not readable." : $"Gratis: {count} saved pins (map coordinates only, no world).";
        }
        catch (Exception error) {
            return $"Gratis: settings file could not be read ({error.GetType().Name}).";
        }
    }

    private static List<(string Name, string Json)> ReadAll(DirectoryInfo dir) {
        var files = new List<(string, string)>();
        if (!dir.Exists)
            return files;
        foreach (var file in dir.EnumerateFiles("*.json").Take(MaxFiles)) {
            try {
                files.Add((file.Name, file.Length > WukLamarkImport.MaxFileBytes ? new string(' ', WukLamarkImport.MaxFileBytes + 1)
                    : File.ReadAllText(file.FullName)));
            }
            catch (IOException) {
                files.Add((file.Name, ""));
            }
            catch (UnauthorizedAccessException) {
                files.Add((file.Name, ""));
            }
        }
        return files;
    }

    public void Dispose() => System.CommandManager.RemoveCommand(command);
}
