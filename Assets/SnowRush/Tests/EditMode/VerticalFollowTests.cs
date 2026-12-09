using System;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Hauteur suivie par la caméra : souple sur les petits mouvements, mais le rider ne sort jamais du cadre quand il
    /// retombe vite après un tremplin.
    /// </summary>
    public class VerticalFollowTests
    {
        private const float Dt = 1f / 60f;
        private const float GroundSmooth = 0.06f, AirSmooth = 0.3f;
        private const float GroundLag = 0.35f, AirLag = 0.6f;

        /// <summary>
        /// Descente de 1 s, puis tremplin : départ à +5 m/s, gravité de 12 m/s², réception 8 m plus bas que le bord
        /// (près de 15 m/s de chute à l'arrivée), puis 1 s de descente. Rend l'écart le plus grand entre la hauteur
        /// suivie et le rider.
        /// </summary>
        private static float WorstLagOverAJump(bool bounded, out float worstStep, out float worstTargetStep)
        {
            var follow = new VerticalFollow();
            float y = 0f;
            follow.Reset(y);
            float worst = 0f, step = 0f, targetStep = 0f;

            void Advance(float newY, bool air)
            {
                float before = follow.Value;
                targetStep = MathF.Max(targetStep, MathF.Abs(newY - y));
                y = newY;
                follow.Step(y, air ? AirSmooth : GroundSmooth, bounded ? (air ? AirLag : GroundLag) : -1f, Dt);
                worst = MathF.Max(worst, MathF.Abs(follow.Value - y));
                step = MathF.Max(step, MathF.Abs(follow.Value - before));
            }

            for (int i = 0; i < 60; i++) Advance(y - 6f * Dt, false);
            float lip = y, vy = 5f;
            while (true)
            {
                vy -= 12f * Dt;
                float next = y + vy * Dt;
                if (next <= lip - 8f) break;
                Advance(next, true);
            }
            for (int i = 0; i < 60; i++) Advance(y - 6f * Dt, false);
            worstStep = step;
            worstTargetStep = targetStep;
            return worst;
        }

        [Test]
        public void FallAfterAKicker_KeepsTheRiderWithinTheBound()
        {
            float unbounded = WorstLagOverAJump(false, out _, out _);
            Assert.Greater(unbounded, 2.5f, "sans borne, le retard de l'ancienne caméra dépassait 2,5 m (rider hors cadre)");

            float bounded = WorstLagOverAJump(true, out float worstStep, out float worstTargetStep);
            Assert.LessOrEqual(bounded, AirLag + 1e-4f, "le rider reste à moins de 0,6 m de la hauteur suivie");
            // Aucun à-coup : la caméra ne bouge jamais d'un coup plus vite que le rider lui-même.
            Assert.LessOrEqual(worstStep, worstTargetStep * 1.05f + 1e-4f);
        }

        [Test]
        public void SmallBumps_StaySmoothed()
        {
            // Bosses de 20 cm à 2 Hz : la borne ne joue pas, le lissage garde la caméra calme.
            var follow = new VerticalFollow();
            follow.Reset(0f);
            float minV = float.MaxValue, maxV = float.MinValue;
            for (int i = 0; i < 600; i++)
            {
                float t = i * Dt;
                float target = 0.2f * MathF.Sin(2f * MathF.PI * 2f * t);
                follow.Step(target, AirSmooth, AirLag, Dt);
                Assert.Less(MathF.Abs(follow.Value - target), AirLag, "la borne ne doit pas raidir les petits mouvements");
                if (i > 120)
                {
                    minV = MathF.Min(minV, follow.Value);
                    maxV = MathF.Max(maxV, follow.Value);
                }
            }
            Assert.Less(maxV - minV, 0.4f * 0.5f, "amplitude au moins divisée par deux");
        }

        [Test]
        public void SmoothDamp_ReachesTheTargetWithoutOvershoot()
        {
            foreach (float dt in new[] { 1f / 30f, 1f / 60f, 1f / 120f })
            {
                float v = 0f, x = 0f;
                for (float t = 0f; t < 1.2f; t += dt)
                {
                    x = SimMath.SmoothDamp(x, 1f, ref v, 0.3f, dt);
                    Assert.LessOrEqual(x, 1f, "jamais au-delà de la cible");
                }
                Assert.Greater(x, 0.99f, "cible atteinte en quatre fois le temps de lissage");
            }
        }
    }
}
