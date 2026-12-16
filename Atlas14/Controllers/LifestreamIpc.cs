using System;
using System.Linq;

namespace Atlas14.Controllers;

/// <summary>
/// Lifestream over IPC (plan N6; his decision: buttons only). Every travel call starts from a button the player
/// pressed; Atlas14 never calls one on its own. Names and signatures are from NightmareXIV/Lifestream
/// <c>Lifestream/IPC/IPCProvider.cs</c> (main, read 2026-12-17); the <c>Lifestream.</c> prefix was confirmed in
/// game by <c>/atlas probe</c> (Lifestream 2.6.2.0 answered <c>Lifestream.IsBusy</c>). The other names are confirmed
/// only by reading that source, so every call is guarded and a failure is reported, not retried.
/// </summary>
internal static class LifestreamIpc {
    private const string Prefix = "Lifestream.";
    private static long checkedAt = long.MinValue;
    private static bool loaded;
    public static string LastError { get; private set; } = "";

    /// <summary>Lifestream installed and loaded (checked at most once a second) and the setting is on.</summary>
    public static bool Available {
        get {
            if (!System.SystemConfig.LifestreamButtons)
                return false;
            var now = Environment.TickCount64;
            if (now - checkedAt > 1000) {
                checkedAt = now;
                loaded = Service.PluginInterface.InstalledPlugins.Any(p => p.InternalName == "Lifestream" && p.IsLoaded);
            }
            return loaded;
        }
    }

    public static bool IsBusy() => Call(() => Service.PluginInterface.GetIpcSubscriber<bool>(Prefix + "IsBusy").InvokeFunc(), true);
    public static bool Abort() => Do(() => Service.PluginInterface.GetIpcSubscriber<object>(Prefix + "Abort").InvokeAction());

    /// <summary>Same or other data centre; Lifestream walks you to the aetheryte and visits the world.</summary>
    public static bool ChangeWorld(uint worldId) =>
        !IsBusy() && Call(() => Service.PluginInterface.GetIpcSubscriber<uint, bool>(Prefix + "ChangeWorldById").InvokeFunc(worldId), false);

    /// <summary>Aethernet trip by Aetheryte sheet row; you must already stand at an aetheryte or shard.</summary>
    public static bool AethernetTeleport(uint aetheryteId) =>
        !IsBusy() && Call(() => Service.PluginInterface.GetIpcSubscriber<uint, bool>(Prefix + "AethernetTeleportById").InvokeFunc(aetheryteId), false);

    public static bool CanChangeInstance() => Call(() => Service.PluginInterface.GetIpcSubscriber<bool>(Prefix + "CanChangeInstance").InvokeFunc(), false);
    public static int Instances() => Call(() => Service.PluginInterface.GetIpcSubscriber<int>(Prefix + "GetNumberOfInstances").InvokeFunc(), 0);
    public static int CurrentInstance() => Call(() => Service.PluginInterface.GetIpcSubscriber<int>(Prefix + "GetCurrentInstance").InvokeFunc(), 0);
    public static bool ChangeInstance(int number) =>
        !IsBusy() && Do(() => Service.PluginInterface.GetIpcSubscriber<int, object>(Prefix + "ChangeInstance").InvokeAction(number));

    private static T Call<T>(Func<T> call, T fallback) {
        try {
            LastError = "";
            return call();
        }
        catch (Exception error) {
            LastError = error.GetType().Name;
            Service.Log.Debug($"[Atlas14] Lifestream IPC failed: {error.GetType().Name}: {error.Message}");
            return fallback;
        }
    }

    private static bool Do(Action action) => Call(() => { action(); return true; }, false);
}
