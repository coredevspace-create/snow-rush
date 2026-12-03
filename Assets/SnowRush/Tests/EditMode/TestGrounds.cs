using System;
using System.Numerics;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Sol analytique défini par une fonction de hauteur h(x, z). Le rayon avance par petits pas
    /// puis affine l'intersection par dichotomie. Suffisant et fiable pour les tests.
    /// </summary>
    public sealed class HeightfieldProbe : IGroundProbe
    {
        private readonly Func<float, float, float> _height;
        public SurfaceKind Surface = SurfaceKind.Groomed;

        public HeightfieldProbe(Func<float, float, float> height) => _height = height;

        public float Height(float x, float z) => _height(x, z);

        public bool Cast(Vector3 origin, Vector3 direction, float maxDistance, out GroundHit hit)
        {
            hit = default;
            const float step = 0.02f;
            float prevT = 0f;
            if (Below(origin)) return false; // origine sous le sol : pas de contact valide
            for (float t = step; t <= maxDistance + step; t += step)
            {
                float tt = MathF.Min(t, maxDistance);
                if (Below(origin + direction * tt))
                {
                    float lo = prevT, hi = tt;
                    for (int i = 0; i < 20; i++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (Below(origin + direction * mid)) hi = mid; else lo = mid;
                    }
                    Vector3 p = origin + direction * hi;
                    hit = new GroundHit { Point = new Vector3(p.X, _height(p.X, p.Z), p.Z), Normal = NormalAt(p.X, p.Z), Distance = hi, Surface = Surface };
                    return true;
                }
                prevT = tt;
                if (tt >= maxDistance) break;
            }
            return false;
        }

        private bool Below(Vector3 p) => p.Y <= _height(p.X, p.Z);

        public Vector3 NormalAt(float x, float z)
        {
            const float e = 0.01f;
            float dx = (_height(x + e, z) - _height(x - e, z)) / (2 * e);
            float dz = (_height(x, z + e) - _height(x, z - e)) / (2 * e);
            return Vector3.Normalize(new Vector3(-dx, 1f, -dz));
        }

        /// <summary>Pente uniforme descendant vers +Z.</summary>
        public static HeightfieldProbe Slope(float degrees)
        {
            float k = MathF.Tan(degrees * SimMath.Deg2Rad);
            return new HeightfieldProbe((x, z) => -z * k);
        }

        /// <summary>
        /// Pente avec un tremplin : montée en courbe de <paramref name="start"/> sur <paramref name="length"/> mètres
        /// jusqu'à <paramref name="height"/> mètres au-dessus de la pente, puis chute verticale.
        /// </summary>
        public static HeightfieldProbe SlopeWithKicker(float degrees, float start, float length, float height)
        {
            float k = MathF.Tan(degrees * SimMath.Deg2Rad);
            return new HeightfieldProbe((x, z) =>
            {
                float baseH = -z * k;
                if (z < start || z > start + length) return baseH;
                float u = (z - start) / length;
                return baseH + height * u * u; // profil concave : l'angle augmente jusqu'au bord
            });
        }
    }
}
