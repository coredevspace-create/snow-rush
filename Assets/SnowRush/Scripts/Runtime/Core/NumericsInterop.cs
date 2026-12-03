using UnityEngine;
using SVector3 = System.Numerics.Vector3;

namespace SnowRush.Core
{
    /// <summary>Conversions entre les vecteurs de la simulation (System.Numerics) et ceux de Unity.</summary>
    public static class NumericsInterop
    {
        public static Vector3 ToUnity(this SVector3 v) => new Vector3(v.X, v.Y, v.Z);
        public static SVector3 ToNumerics(this Vector3 v) => new SVector3(v.x, v.y, v.z);
    }
}
