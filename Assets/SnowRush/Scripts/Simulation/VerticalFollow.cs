using System;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Hauteur suivie par la caméra de poursuite (calcul pur, testé hors de Unity) : lissée par un ressort critique,
    /// mais jamais à plus de <c>maxLag</c> mètres du rider.
    /// <para>
    /// Sans cette borne, le lissage souple voulu en l'air (0,3 s) laissait la caméra loin derrière un rider qui retombe
    /// vite : à 8 à 14 m/s de chute après un tremplin, le retard atteignait 2,5 à 4 m et le rider sortait par le bas de
    /// l'écran. Avec la borne, la caméra garde sa souplesse sur les petits mouvements et accompagne la chute dès que
    /// l'écart atteint la borne : le rider reste cadré.
    /// </para>
    /// </summary>
    public struct VerticalFollow
    {
        /// <summary>Hauteur suivie (m).</summary>
        public float Value;

        /// <summary>Vitesse verticale du ressort (m/s).</summary>
        public float Velocity;

        /// <summary>Vitesse (m/s) à laquelle l'écart se resserre quand la borne diminue d'un coup (réception).</summary>
        public const float CatchUpSpeed = 2f;

        private float _lastTarget;
        private float _lastLag;
        private bool _hasTarget;

        /// <summary>Repart de <paramref name="target"/>, sans élan (départ, réapparition).</summary>
        public void Reset(float target)
        {
            Value = target;
            Velocity = 0f;
            _lastTarget = target;
            _lastLag = 0f;
            _hasTarget = true;
        }

        /// <summary>
        /// Avance d'un pas de <paramref name="dt"/> secondes vers <paramref name="target"/> : lissage en
        /// <paramref name="smoothTime"/> secondes, puis écart borné à <paramref name="maxLag"/> mètres de part et d'autre.
        /// Quand la borne retient la hauteur, le ressort prend la vitesse du rider : aucun à-coup en la quittant. Si la
        /// borne diminue d'un coup, l'écart se resserre à <see cref="CatchUpSpeed"/> au plus : aucun saut de caméra.
        /// </summary>
        public float Step(float target, float smoothTime, float maxLag, float dt)
        {
            if (!_hasTarget)
            {
                Reset(target);
                return Value;
            }
            if (!(dt > 0f)) return Value;

            float targetVelocity = (target - _lastTarget) / dt;
            _lastTarget = target;
            Value = SimMath.SmoothDamp(Value, target, ref Velocity, smoothTime, dt);

            float lag = Value - target;
            if (maxLag >= 0f && MathF.Abs(lag) > maxLag)
            {
                float allowed = MathF.Max(maxLag, MathF.Min(MathF.Abs(lag), MathF.Abs(_lastLag) - CatchUpSpeed * dt));
                if (MathF.Abs(lag) > allowed)
                {
                    Value = target + MathF.Sign(lag) * allowed;
                    Velocity = targetVelocity;
                }
            }
            _lastLag = Value - target;
            return Value;
        }
    }
}
