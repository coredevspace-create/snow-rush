using System;
using System.Numerics;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Petites fonctions mathématiques utilisées par la simulation.
    /// La simulation n'utilise volontairement pas UnityEngine afin de pouvoir être
    /// compilée et testée hors de Unity (voir Tools/SimulationTests).
    /// Convention d'axes identique à Unity : Y vers le haut, Z vers l'avant (sens de la descente).
    /// </summary>
    public static class SimMath
    {
        public const float Deg2Rad = (float)(Math.PI / 180.0);
        public const float Rad2Deg = (float)(180.0 / Math.PI);
        public static readonly Vector3 Up = new Vector3(0f, 1f, 0f);

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float InverseLerp(float a, float b, float v)
        {
            if (Math.Abs(b - a) < 1e-6f) return 0f;
            return Clamp01((v - a) / (b - a));
        }

        /// <summary>Lissage exponentiel indépendant du framerate : rapproche <paramref name="current"/> de <paramref name="target"/>.</summary>
        public static float Damp(float current, float target, float rate, float dt)
            => current + (target - current) * (1f - MathF.Exp(-rate * dt));

        public static Vector3 Damp(Vector3 current, Vector3 target, float rate, float dt)
            => current + (target - current) * (1f - MathF.Exp(-rate * dt));

        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 planeNormal)
            => v - planeNormal * Vector3.Dot(v, planeNormal);

        public static Vector3 SafeNormalize(Vector3 v, Vector3 fallback)
        {
            float len = v.Length();
            return len > 1e-5f ? v / len : fallback;
        }

        /// <summary>Plus petit écart signé entre deux angles en radians, dans ]-PI, PI].</summary>
        public static float DeltaAngleRad(float from, float to)
        {
            float d = (to - from) % (2f * MathF.PI);
            if (d > MathF.PI) d -= 2f * MathF.PI;
            if (d <= -MathF.PI) d += 2f * MathF.PI;
            return d;
        }

        /// <summary>Distance (en degrés, positive) entre un angle et le multiple de <paramref name="step"/> le plus proche.</summary>
        public static float DeviationFromMultiple(float angleDeg, float step)
        {
            float nearest = MathF.Round(angleDeg / step) * step;
            return MathF.Abs(angleDeg - nearest);
        }

        /// <summary>Direction horizontale correspondant à un cap (0 = +Z, PI/2 = +X).</summary>
        public static Vector3 HeadingToDirection(float headingRad)
            => new Vector3(MathF.Sin(headingRad), 0f, MathF.Cos(headingRad));

        public static float DirectionToHeading(Vector3 dir) => MathF.Atan2(dir.X, dir.Z);

        public static float MoveTowards(float current, float target, float maxDelta)
        {
            if (MathF.Abs(target - current) <= maxDelta) return target;
            return current + MathF.Sign(target - current) * maxDelta;
        }

        /// <summary>
        /// Ressort critique vers <paramref name="target"/> (même calcul que <c>Mathf.SmoothDamp</c> de Unity, sans vitesse
        /// maximale) : arrive en <paramref name="smoothTime"/> secondes environ, sans jamais dépasser la cible.
        /// </summary>
        public static float SmoothDamp(float current, float target, ref float velocity, float smoothTime, float dt)
        {
            smoothTime = MathF.Max(1e-4f, smoothTime);
            if (!(dt > 0f)) return current;
            float omega = 2f / smoothTime;
            float x = omega * dt;
            float exp = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
            float change = current - target;
            float temp = (velocity + omega * change) * dt;
            velocity = (velocity - omega * temp) * exp;
            float output = target + (change + temp) * exp;
            if (target - current > 0f == output > target)
            {
                output = target;
                velocity = 0f;
            }
            return output;
        }
    }
}
