using System.Numerics;

namespace Atlas14.Extensions;

public static class VectorExtensions {
    public static Vector2 AsMapVector(this Vector3 vector) => new(vector.X, vector.Z);
}