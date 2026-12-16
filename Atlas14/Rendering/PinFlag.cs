using System;
using System.Numerics;

namespace Atlas14.Rendering;

public enum PinFlagBlock { None, NotLoggedIn, Pvp, NoMapData, MapNotReady }

public interface IPinFlag {
    PinFlagBlock Check(UserPin pin);
    bool Place(UserPin pin);
}

public static class PinFlag {
    public const string Label = "Set flag here";
    public const string Done = "Flag set";

    public static IPinFlag Shared { get; set; } = new PinFlagService(() => false, () => false, _ => 0, () => false,
        (_, _, _) => false);

    public static string Reason(PinFlagBlock block) => block switch {
        PinFlagBlock.NotLoggedIn => "Log in to a character to set a flag.",
        PinFlagBlock.Pvp => "Flags can't be set during PvP.",
        PinFlagBlock.NoMapData => "The game has no map data for this pin's map.",
        PinFlagBlock.MapNotReady => "The map isn't ready yet.",
        _ => "",
    };
}

public sealed class PinFlagService(Func<bool> loggedIn, Func<bool> pvp, Func<uint, uint> territoryOf,
    Func<bool> mapReady, Func<uint, uint, Vector2, bool> place) : IPinFlag {
    public PinFlagBlock Check(UserPin pin) => Resolve(pin, out _);

    private PinFlagBlock Resolve(UserPin pin, out uint territory) {
        territory = 0;
        if (!loggedIn())
            return PinFlagBlock.NotLoggedIn;
        if (pvp())
            return PinFlagBlock.Pvp;
        if (!PinStore.Valid(pin))
            return PinFlagBlock.NoMapData;
        territory = territoryOf(pin.MapId);
        if (territory == 0)
            return PinFlagBlock.NoMapData;
        return mapReady() ? PinFlagBlock.None : PinFlagBlock.MapNotReady;
    }

    public bool Place(UserPin pin) => Resolve(pin, out var territory) == PinFlagBlock.None
        && place(territory, pin.MapId, pin.World);
}
