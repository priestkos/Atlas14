using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using Atlas14.Rendering;

namespace Atlas14.Classes;

public static partial class DrawHelpers {
    public static Vector2 GetMapOffsetVector() => GetRawMapOffsetVector() * GetMapScaleFactor();

    public static unsafe Vector2 GetRawMapOffsetVector() =>
        new(AgentMap.Instance()->SelectedOffsetX, AgentMap.Instance()->SelectedOffsetY);

    public static unsafe float GetMapScaleFactor() => MapDrawContext.Current.MapSizeFactor;

    public static Vector2 GetMapCenterOffsetVector() => new(1024.0f, 1024.0f);

    public static Vector2 GetCombinedOffsetVector() => -GetMapOffsetVector() + GetMapCenterOffsetVector();

}