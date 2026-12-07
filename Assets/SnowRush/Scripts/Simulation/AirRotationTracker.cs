using System;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Suit les rotations effectuées pendant un vol : spin (axe vertical), flip (axe latéral) et grab.
    /// Fournit au système de figures les angles cumulés et à l'animation l'orientation à afficher.
    ///
    /// Spins : pilotés en continu (on tourne tant que le geste est maintenu ; relâché près d'un demi-tour,
    /// l'assistance termine la rotation).
    /// Flips : engagés. Un geste lance un tour complet qui va jusqu'au bout tout seul : on ne peut ni
    /// l'arrêter, ni le reprendre, ni l'inverser en cours de route. Un nouveau geste dans le même sens
    /// pendant le flip enchaîne un tour de plus (double, triple), dans la limite du réglage.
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
        /// <summary>Grab en cours (None si les mains sont libres).</summary>
        public GrabKind CurrentGrab { get; private set; }
        /// <summary>Grab tenu le plus longtemps pendant ce vol : c'est lui qui donne son nom à la figure.</summary>
        public GrabKind MainGrab { get; private set; }

        /// <summary>Spin (°) le plus grand atteint en valeur absolue, utile pour le score.</summary>
        public float MaxAbsSpin { get; private set; }
        public float MaxAbsFlip { get; private set; }

        /// <summary>Angle de flip visé (multiple de 360°) : les flips engagés tournent jusqu'à lui.</summary>
        public float FlipTarget => _flipTarget;
        /// <summary>Vrai tant qu'un flip lancé n'est pas terminé.</summary>
        public bool IsFlipping => MathF.Abs(_flipTarget - FlipAngle) > 0.01f;

        /// <summary>Intensité du geste de flip (0..1) qui lance un tour.</summary>
        public const float FlipTriggerThreshold = 0.5f;
        /// <summary>Le geste doit redescendre sous ce seuil avant de pouvoir lancer un nouveau tour.</summary>
        public const float FlipReleaseThreshold = 0.25f;

        private float _flipTarget;
        private bool _flipArmed;
        private float _currentGrabTime, _mainGrabTime;

        public void Reset()
        {
            SpinAngle = FlipAngle = SpinRate = FlipRate = GrabTime = MaxAbsSpin = MaxAbsFlip = 0f;
            GrabCount = 0;
            IsGrabbing = false;
            CurrentGrab = MainGrab = GrabKind.None;
            _currentGrabTime = _mainGrabTime = 0f;
            _flipTarget = 0f;
            // Un geste déjà maintenu au décollage (touche gardée enfoncée pour freiner, par exemple) ne lance
            // pas de flip : il faut un nouvel appui en l'air.
            _flipArmed = false;
        }

        public void Step(in RiderInput input, SnowboardPhysicsConfig cfg, float dt)
        {
            SpinRate = StepAxis(SpinAngle, SpinRate, input.Spin, cfg.SpinSpeed, 180f, cfg, dt);
            SpinAngle = AdvanceWithSnap(SpinAngle, SpinRate, 180f, input.Spin, dt);

            StepFlip(input.Flip, cfg, dt);

            MaxAbsSpin = MathF.Max(MaxAbsSpin, MathF.Abs(SpinAngle));
            MaxAbsFlip = MathF.Max(MaxAbsFlip, MathF.Abs(FlipAngle));

            if (input.Grab)
            {
                if (!IsGrabbing)
                {
                    GrabCount++;
                    CurrentGrab = ChooseGrab(input.Spin, input.Flip, FlipRate);
                    _currentGrabTime = 0f;
                }
                IsGrabbing = true;
                GrabTime += dt;
                _currentGrabTime += dt;
                if (MainGrab == GrabKind.None || _currentGrabTime > _mainGrabTime)
                {
                    MainGrab = CurrentGrab;
                    _mainGrabTime = _currentGrabTime;
                }
            }
            else
            {
                IsGrabbing = false;
                CurrentGrab = GrabKind.None;
            }
        }

        /// <summary>
        /// Choix du grab au moment où les mains vont chercher la planche :
        /// pendant un flip, Tail (backflip) ou Nose (frontflip) ; sinon selon le geste horizontal :
        /// vers la droite = Mute, vers la gauche = Method, neutre = Indy.
        /// </summary>
        public static GrabKind ChooseGrab(float spinInput, float flipInput, float flipRate)
        {
            float flip = MathF.Abs(flipRate) > 60f ? MathF.Sign(flipRate)
                       : (MathF.Abs(flipInput) >= FlipTriggerThreshold ? MathF.Sign(flipInput) : 0f);
            if (flip > 0f) return GrabKind.Tail;
            if (flip < 0f) return GrabKind.Nose;
            if (spinInput > 0.3f) return GrabKind.Mute;
            if (spinInput < -0.3f) return GrabKind.Method;
            return GrabKind.Indy;
        }

        /// <summary>
        /// Flip engagé : un appui lance un tour complet (nouvel appui dans le même sens pendant le tour = un tour
        /// de plus) ; la rotation accélère, puis ralentit juste avant de s'arrêter pile sur le tour complet.
        /// </summary>
        private void StepFlip(float axisInput, SnowboardPhysicsConfig cfg, float dt)
        {
            float magnitude = MathF.Abs(axisInput);
            if (magnitude <= FlipReleaseThreshold)
            {
                _flipArmed = true;
            }
            else if (_flipArmed && magnitude >= FlipTriggerThreshold)
            {
                _flipArmed = false;
                float dir = MathF.Sign(axisInput);
                float ahead = _flipTarget - FlipAngle;
                bool sameDirection = MathF.Abs(ahead) <= 0.01f || MathF.Sign(ahead) == dir;
                // Au plus un tour d'avance sur la rotation en cours, et un nombre de tours limité par saut.
                bool room = MathF.Abs(ahead) <= 360.5f
                            && MathF.Abs(_flipTarget + dir * 360f) <= Math.Max(1, cfg.MaxFlipsPerJump) * 360f + 0.5f;
                if (sameDirection && room) _flipTarget += dir * 360f;
            }

            float remaining = _flipTarget - FlipAngle;
            if (MathF.Abs(remaining) <= 0.01f)
            {
                FlipAngle = _flipTarget;
                FlipRate = 0f;
                return;
            }

            float sign = MathF.Sign(remaining);
            float speed = MathF.Max(cfg.FlipSpeed * 0.3f, MathF.Min(cfg.FlipSpeed, MathF.Abs(remaining) * cfg.FlipEaseOut));
            FlipRate = SimMath.Damp(FlipRate, sign * speed, cfg.AirRotationResponse * 1.5f, dt);
            if (FlipRate * sign < cfg.FlipSpeed * 0.15f) FlipRate = sign * cfg.FlipSpeed * 0.15f; // toujours vers la cible

            float next = FlipAngle + FlipRate * dt;
            if ((sign > 0f && next >= _flipTarget) || (sign < 0f && next <= _flipTarget))
            {
                FlipAngle = _flipTarget;
                FlipRate = 0f;
            }
            else
            {
                FlipAngle = next;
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
            _flipTarget = flipAngle;
            IsGrabbing = grabbing;
            CurrentGrab = grabbing ? GrabKind.Indy : GrabKind.None;
            if (grabbing && MainGrab == GrabKind.None) MainGrab = GrabKind.Indy;
        }

        /// <summary>Arrête net les rotations (une fois la position de réception atteinte par l'assistance).</summary>
        internal void SettleIfAligned()
        {
            if (SimMath.DeviationFromMultiple(SpinAngle, 180f) < 0.01f && MathF.Abs(SpinRate) > 0f) SpinRate = 0f;
            // Les flips engagés s'arrêtent d'eux-mêmes sur leur cible (voir StepFlip).
        }
    }

    /// <summary>Prises de planche en l'air (nommées comme en snowboard).</summary>
    public enum GrabKind
    {
        None = 0,
        /// <summary>Main arrière sur la carre côté pointes, entre les fixations.</summary>
        Indy = 1,
        /// <summary>Main avant sur la carre côté pointes.</summary>
        Mute = 2,
        /// <summary>Main avant sur la carre côté talons, planche relevée derrière le dos.</summary>
        Method = 3,
        /// <summary>Main avant sur le nez de la planche.</summary>
        Nose = 4,
        /// <summary>Main arrière sur la queue de la planche.</summary>
        Tail = 5,
    }
}
