namespace Atlas14.Rendering;

public static class MapVisibilityRules {
    public static bool NeedsShow(bool allowed, bool nativeOpen, bool keepOpen) =>
        allowed && !nativeOpen && !keepOpen;

    public static MarkerVisibilityState Preset(MarkerIconFamily family, MarkerVisibilityState state,
        bool automatic, MarkerVisibilityState? manual) =>
        manual ?? (automatic && state == MarkerVisibilityState.Quiet
            && family is MarkerIconFamily.Aetheryte or MarkerIconFamily.Aethernet
            ? MarkerVisibilityState.Normal : state);

    public static bool AllowUi(bool uiHidden, bool nameplatesHidden, bool targeting, bool nodeVisible) =>
        !uiHidden && (nodeVisible || (!nameplatesHidden && !targeting));
}
