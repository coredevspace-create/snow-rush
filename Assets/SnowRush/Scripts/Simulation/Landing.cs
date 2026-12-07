using System;
using System.Numerics;

namespace SnowRush.Simulation
{
    public enum LandingQuality
    {
        /// <summary>Réception propre et dans l'axe : bonus de vitesse, le combo continue.</summary>
        Perfect = 0,
        /// <summary>Réception correcte.</summary>
        Good = 1,
        /// <summary>Réception approximative : perte de vitesse, le combo est perdu.</summary>
        Sloppy = 2,
        /// <summary>Chute.</summary>
        Crash = 3,
    }

    /// <summary>Description complète d'une réception, consommée par l'animation, la caméra, le son et les figures.</summary>
    public struct LandingResult
    {
        public LandingQuality Quality;
        public float AirTime;
        /// <summary>Spin réalisé, arrondi au demi-tour le plus proche (°), signé.</summary>
        public int SpinDegrees;
        /// <summary>Nombre de flips complets, signé (+ = backflip).</summary>
        public int Flips;
        public int GrabCount;
        public float GrabTime;
        /// <summary>Grab principal du vol (le plus long), qui donne son nom à la figure.</summary>
        public GrabKind Grab;
        public float SpinDeviation;
        public float FlipDeviation;
        /// <summary>Vitesse d'impact perpendiculaire au sol (m/s).</summary>
        public float ImpactSpeed;
        /// <summary>Vrai si le rider repart en switch (demi-tour impair).</summary>
        public bool Switch;
        /// <summary>Vrai si le saut était trop court pour compter comme une figure.</summary>
        public bool IsSmallHop;
        public bool WasGrabbingAtImpact;
    }

    /// <summary>Évalue la qualité d'une réception à partir de l'état des rotations et de l'impact.</summary>
    public static class LandingEvaluator
    {
        public static LandingResult Evaluate(AirRotationTracker air, float airTime, Vector3 velocity,
                                             Vector3 groundNormal, SnowboardPhysicsConfig cfg)
        {
            float flipDev = SimMath.DeviationFromMultiple(air.FlipAngle, 360f);
            float spinDev = SimMath.DeviationFromMultiple(air.SpinAngle, 180f);
            float impact = MathF.Max(0f, -Vector3.Dot(velocity, groundNormal));
            int halfTurns = (int)MathF.Round(air.SpinAngle / 180f);

            var result = new LandingResult
            {
                AirTime = airTime,
                SpinDegrees = halfTurns * 180,
                Flips = (int)MathF.Round(air.FlipAngle / 360f),
                GrabCount = air.GrabCount,
                GrabTime = air.GrabTime,
                Grab = air.MainGrab,
                SpinDeviation = spinDev,
                FlipDeviation = flipDev,
                ImpactSpeed = impact,
                Switch = (Math.Abs(halfTurns) % 2) == 1,
                IsSmallHop = airTime < cfg.MinTrickAirTime,
                WasGrabbingAtImpact = air.IsGrabbing,
            };

            if (flipDev > cfg.CrashFlipDeviation || spinDev > cfg.CrashSpinDeviation || impact > cfg.CrashImpactSpeed)
            {
                result.Quality = LandingQuality.Crash;
            }
            else if (flipDev <= cfg.PerfectFlipTolerance && spinDev <= cfg.PerfectSpinTolerance
                     && !air.IsGrabbing && impact < cfg.HardImpactSpeed)
            {
                result.Quality = LandingQuality.Perfect;
            }
            else if (flipDev <= cfg.GoodFlipTolerance && spinDev <= cfg.GoodSpinTolerance && !air.IsGrabbing)
            {
                result.Quality = LandingQuality.Good;
            }
            else
            {
                result.Quality = LandingQuality.Sloppy;
            }

            return result;
        }
    }
}
