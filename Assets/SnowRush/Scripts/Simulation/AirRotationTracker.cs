using System;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Suit les rotations effectuées pendant un vol : spin (axe vertical), flip (axe latéral) et grab.
    /// Fournit au système de figures les angles cumulés et à l'animation l'orientation à afficher.
    /// </summary>
    public sealed class AirRotationTracker
    {
        /// <summary>Angle de spin cumulé depuis le décollage (°), signé : positif = vers la droite.</summary>
        public float SpinAngle { get; private set; }
        /// <summary>Angle de flip cumulé depuis le décollage (°), signé : positif = backflip.</summary>
        public float FlipAngle { get; private set; }
        public float SpinRate { get; private set; }
        public float FlipRate { get; private set; }
        public bool IsGrabbing { get; private set; }
        /// <summary>Durée totale de grab pendant ce vol.</summary>
        public float GrabTime { get; private set; }
        /// <summary>Nombre de grabs distincts pendant ce vol.</summary>
        public int GrabCount { get; private set; }

        /// <summary>Spin (°) le plus grand atteint en valeur absolue, utile pour le score.</summary>
        public float MaxAbsSpin { get; private set; }
        public float MaxAbsFlip { get; private set; }

        public void Reset()
        {
            SpinAngle = FlipAngle = SpinRate = FlipRate = GrabTime = MaxAbsSpin = MaxAbsFlip = 0f;
            GrabCount = 0;
            IsGrabbing = false;
        }

        public void Step(in RiderInput input, SnowboardPhysicsConfig cfg, float dt)
        {
            SpinRate = StepAxis(SpinAngle, SpinRate, input.Spin, cfg.SpinSpeed, 180f, cfg, dt);
            FlipRate = StepAxis(FlipAngle, FlipRate, input.Flip, cfg.FlipSpeed, 360f, cfg, dt);

            SpinAngle = AdvanceWithSnap(SpinAngle, SpinRate, 180f, input.Spin, dt);
            FlipAngle = AdvanceWithSnap(FlipAngle, FlipRate, 360f, input.Flip, dt);

            MaxAbsSpin = MathF.Max(MaxAbsSpin, MathF.Abs(SpinAngle));
            MaxAbsFlip = MathF.Max(MaxAbsFlip, MathF.Abs(FlipAngle));

            if (input.Grab)
            {
                if (!IsGrabbing) GrabCount++;
                IsGrabbing = true;
                GrabTime += dt;
            }
            else
            {
                IsGrabbing = false;
            }
        }

        /// <summary>
        /// Calcule la vitesse de rotation sur un axe. Quand le joueur relâche, si l'angle est proche
        /// de la prochaine position de réception, la rotation continue jusqu'à elle (assistance) ;
        /// sinon elle s'amortit naturellement.
        /// </summary>
        private static float StepAxis(float angle, float rate, float axisInput, float maxSpeed, float step,
                                      SnowboardPhysicsConfig cfg, float dt)
        {
            float target = SimMath.Clamp(axisInput, -1f, 1f) * maxSpeed;

            if (MathF.Abs(axisInput) < 0.1f && MathF.Abs(rate) > 30f)
            {
                float dir = MathF.Sign(rate);
                float next = dir > 0 ? MathF.Ceiling(angle / step) * step : MathF.Floor(angle / step) * step;
                float remaining = MathF.Abs(next - angle);
                if (remaining > 0.01f && remaining <= cfg.RotationAssistWindow)
                {
                    // On garde au moins une vitesse confortable pour finir la rotation.
                    float keep = MathF.Max(MathF.Abs(rate), maxSpeed * 0.45f);
                    return dir * keep;
                }
            }

            return SimMath.Damp(rate, target, cfg.AirRotationResponse, dt);
        }

        /// <summary>Avance l'angle ; une rotation assistée s'arrête exactement sur la position cible.</summary>
        private static float AdvanceWithSnap(float angle, float rate, float step, float axisInput, float dt)
        {
            float next = angle + rate * dt;
            if (MathF.Abs(axisInput) < 0.1f && MathF.Abs(rate) > 0f)
            {
                float boundary = rate > 0 ? MathF.Ceiling(angle / step) * step : MathF.Floor(angle / step) * step;
                bool crossed = rate > 0 ? (angle < boundary && next >= boundary) : (angle > boundary && next <= boundary);
                if (crossed) return boundary;
            }
            return next;
        }

        /// <summary>Force les angles (tests et rejeu uniquement).</summary>
        internal void ForceState(float spinAngle, float flipAngle, bool grabbing)
        {
            SpinAngle = spinAngle;
            FlipAngle = flipAngle;
            IsGrabbing = grabbing;
        }

        /// <summary>Arrête net les rotations (une fois la position de réception atteinte par l'assistance).</summary>
        internal void SettleIfAligned()
        {
            if (SimMath.DeviationFromMultiple(SpinAngle, 180f) < 0.01f && MathF.Abs(SpinRate) > 0f) SpinRate = 0f;
            if (SimMath.DeviationFromMultiple(FlipAngle, 360f) < 0.01f && MathF.Abs(FlipRate) > 0f) FlipRate = 0f;
        }
    }
}
