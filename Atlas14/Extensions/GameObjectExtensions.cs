using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Atlas14.Classes;

namespace Atlas14.Extensions;

public static class GameObjectExtensions {
    public static Vector2 GetMapPosition(this IGameObject obj) => new Vector2(obj.Position.X, obj.Position.Z)
        * DrawHelpers.GetMapScaleFactor();
}