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
        foreach (var found in new[] { PinImportSources.WukLamark(configs.FullName, PlayerState.ContentId),
                     PinImportSources.Gratis(configs.FullName) }) {
            var here = found.Pins.Count(p => PinRules.ShowsHere(p, place));
            yield return found.Present ? $"{found.Summary} {here} for this world and character." : found.Summary;
            foreach (var reason in found.Skipped.Take(5))
                yield return "  skipped " + reason;
        }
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
            // read-only queries only: these move nothing
            var canChange = Controllers.LifestreamIpc.CanChangeInstance();
            var canError = Controllers.LifestreamIpc.LastError;
            var instances = Controllers.LifestreamIpc.Instances();
            var countError = Controllers.LifestreamIpc.LastError;
            var current = Controllers.LifestreamIpc.CurrentInstance();
            var currentError = Controllers.LifestreamIpc.LastError;
            string Answer(object value, string error) => error.Length > 0 ? $"no answer ({error})" : value.ToString()!;
            return $"{state}. {LifestreamBusy} answered {busy}: the IPC prefix is confirmed. CanChangeInstance "
                + $"{Answer(canChange, canError)}, GetNumberOfInstances {Answer(instances, countError)}, "
                + $"GetCurrentInstance {Answer(current, currentError)}. Buttons setting: "
                + $"{(System.SystemConfig.LifestreamButtons ? "on" : "off")}.";
        }
        catch (Exception error) {
            return $"{state}. {LifestreamBusy} did not answer ({error.GetType().Name}): the IPC prefix is not confirmed.";
        }
    }

    public void Dispose() => System.CommandManager.RemoveCommand(command);
}
