using System;
using System.Numerics;

namespace SnowRush.Simulation
{
    public enum RiderPhase
    {
        Grounded = 0,
        Airborne = 1,
        Crashed = 2,
    }

    public enum CrashReason
    {
        BadLanding = 0,
        Obstacle = 1,
        OutOfBounds = 2,
    }

    public struct JumpInfo
    {
        /// <summary>Vrai si le saut a été déclenché par le joueur (ollie), faux si le relief l'a fait décoller.</summary>
        public bool IsOllie;
        /// <summary>Vrai si le ollie a été déclenché au bord d'un tremplin (bonus).</summary>
        public bool IsLipPop;
        public Vector3 TakeoffVelocity;
    }

    /// <summary>
    /// Modèle physique du snowboarder. Simulation déterministe à pas fixe, sans dépendance à Unity.
    ///
    /// Principes :
    /// - Au sol, la gravité projetée sur la pente accélère le rider ; le frottement de la neige,
    ///   la traînée de l'air et le dérapage le ralentissent.
    /// - Le cap (orientation de la planche) tourne avec inertie vers la consigne du joueur.
    /// - La carre absorbe la vitesse latérale et la redirige en grande partie vers l'avant : c'est
    ///   ce qui donne la sensation de "carving". En virage serré, l'adhérence baisse : la planche
    ///   dérape et perd de la vitesse.
    /// - Le décollage est naturel : quand le sol "s'éloigne" (bord de tremplin, bosse), le rider part en l'air.
    /// - En l'air : trajectoire balistique, rotations pilotées par le joueur, évaluation de la réception.
    /// </summary>
    public sealed class SnowboardPhysics
    {
        private readonly IGroundProbe _probe;
        private SnowboardPhysicsConfig _cfg;

        private float _jumpBufferTimer;
        private float _timeSinceGrounded;
        private bool _lastGroundWasRamp;
        private float _ignoreGroundTimer;

        public SnowboardPhysics(SnowboardPhysicsConfig config, IGroundProbe probe)
        {
            _cfg = config ?? throw new ArgumentNullException(nameof(config));
            _probe = probe ?? throw new ArgumentNullException(nameof(probe));
            SpeedCap = _cfg.MaxSpeed;
        }

        // ------------------------------------------------------------------ État public

        public SnowboardPhysicsConfig Config
        {
            get => _cfg;
            set => _cfg = value ?? throw new ArgumentNullException(nameof(value));
        }

        public RiderPhase Phase { get; private set; } = RiderPhase.Airborne;
        public Vector3 Position { get; private set; }
        public Vector3 Velocity { get; private set; }
        public float Speed => Velocity.Length();

        /// <summary>Cap de déplacement de la planche (radians, 0 = +Z).</summary>
        public float Heading { get; private set; }
        /// <summary>Vitesse de rotation actuelle du cap (rad/s).</summary>
        public float YawRate { get; private set; }

        /// <summary>Normale du sol brute (dernier contact).</summary>
        public Vector3 GroundNormal { get; private set; } = SimMath.Up;
        /// <summary>Normale du sol lissée, pour l'orientation visuelle.</summary>
        public Vector3 SmoothedGroundNormal { get; private set; } = SimMath.Up;
        public SurfaceKind Surface { get; private set; }

        /// <summary>Inclinaison physique dans le virage (radians, positif = penché à droite).</summary>
        public float LeanAngle { get; private set; }
        /// <summary>Intensité du carving / dérapage (0..1) : pilote les gerbes de neige et le son.</summary>
        public float CarveIntensity { get; private set; }
        /// <summary>Intensité du dérapage (0..1), sous-ensemble de CarveIntensity.</summary>
        public float SkidIntensity { get; private set; }
        /// <summary>Freinage en cours (0..1, lissé) : planche en travers, carre plantée. Pilote l'animation.</summary>
        public float BrakeIntensity { get; private set; }

        public bool IsSwitch { get; private set; }
        public float TimeInPhase { get; private set; }
        public float AirTime => Phase == RiderPhase.Airborne ? TimeInPhase : 0f;
        public AirRotationTracker Air { get; } = new AirRotationTracker();
        public CrashReason LastCrashReason { get; private set; }

        /// <summary>
        /// Temps restant (s) pendant lequel le rider ne peut pas tomber (départ, réapparition) : voir
        /// <see cref="SnowboardPhysicsConfig.RespawnImmunity"/>.
        /// </summary>
        public float CrashImmunity { get; private set; }
        public bool IsImmune => CrashImmunity > 0f;

        /// <summary>
        /// Cap de l'axe de la piste (radians, 0 = +Z). Le cap du rider est limité autour de cet axe
        /// et y revient doucement sans commande. Défini par le niveau / le segment de piste courant.
        /// </summary>
        public float TrackHeading { get; set; }

        /// <summary>Vitesse plafond actuelle ; les modes de jeu peuvent l'augmenter progressivement.</summary>
        public float SpeedCap { get; set; }

        /// <summary>Direction horizontale du cap.</summary>
        public Vector3 HeadingDirection => SimMath.HeadingToDirection(Heading);

        public event Action<JumpInfo> Jumped;
        public event Action<LandingResult> Landed;
        public event Action<CrashReason> Crashed;

        // ------------------------------------------------------------------ Contrôle

        /// <summary>Replace le rider (départ, réapparition). Il est collé au sol s'il en trouve un.</summary>
        public void Reset(Vector3 position, float headingRad, float initialSpeed = 0f)
        {
            Position = position;
            Heading = headingRad;
            YawRate = 0f;
            IsSwitch = false;
            Air.Reset();
            _jumpBufferTimer = 0f;
            _ignoreGroundTimer = 0f;
            _timeSinceGrounded = 0f;
            LeanAngle = CarveIntensity = SkidIntensity = BrakeIntensity = 0f;
            Velocity = HeadingDirection * initialSpeed;
            CrashImmunity = MathF.Max(0f, _cfg.RespawnImmunity);

            if (_probe.Cast(position + SimMath.Up * _cfg.ProbeHeight, -SimMath.Up, _cfg.ProbeHeight + 50f, out var hit))
            {
                Position = hit.Point;
                GroundNormal = SmoothedGroundNormal = hit.Normal;
                Surface = hit.Surface;
                Velocity = SimMath.ProjectOnPlane(Velocity, hit.Normal);
                SetPhase(RiderPhase.Grounded);
            }
            else
            {
                GroundNormal = SmoothedGroundNormal = SimMath.Up;
                SetPhase(RiderPhase.Airborne);
            }
        }

        /// <summary>
        /// Provoque une chute (collision avec un obstacle, sortie de piste...). Sans effet pendant l'immunité du départ ou
        /// d'une réapparition. Renvoie vrai si le rider tombe.
        /// </summary>
        public bool Crash(CrashReason reason)
        {
            if (Phase == RiderPhase.Crashed || IsImmune) return false;
            LastCrashReason = reason;
            if (reason == CrashReason.Obstacle)
            {
                // L'impact contre un obstacle absorbe l'essentiel de l'élan.
                Velocity *= 0.25f;
            }
            SetPhase(RiderPhase.Crashed);
            Crashed?.Invoke(reason);
            return true;
        }

        /// <summary>Mémorise une demande de saut (prise en compte au prochain pas).</summary>
        public void QueueJump() => _jumpBufferTimer = _cfg.JumpBufferTime;

        /// <summary>Avance la simulation d'un pas fixe.</summary>
        public void Step(in RiderInput input, float dt)
        {
            if (dt <= 0f) return;
            TimeInPhase += dt;
            if (CrashImmunity > 0f) CrashImmunity = MathF.Max(0f, CrashImmunity - dt);
            if (_ignoreGroundTimer > 0f) _ignoreGroundTimer -= dt;

            if (input.JumpPressed) _jumpBufferTimer = _cfg.JumpBufferTime;
            else if (_jumpBufferTimer > 0f) _jumpBufferTimer -= dt;

            switch (Phase)
            {
                case RiderPhase.Grounded:
                    _timeSinceGrounded = 0f;
                    StepGrounded(input, dt);
                    break;
                case RiderPhase.Airborne:
                    _timeSinceGrounded += dt;
                    StepAirborne(input, dt);
                    break;
                case RiderPhase.Crashed:
                    StepCrashed(dt);
                    break;
            }

            SmoothedGroundNormal = Vector3.Normalize(SimMath.Damp(SmoothedGroundNormal,
                Phase == RiderPhase.Airborne ? SimMath.Up : GroundNormal, _cfg.NormalSmoothing, dt));
        }

        // ------------------------------------------------------------------ Au sol

        private void StepGrounded(in RiderInput input, float dt)
        {
            Vector3 n = GroundNormal;
            float speed = Velocity.Length();

            // --- Direction : la consigne de rotation est atteinte avec inertie.
            float steer = SimMath.Clamp(input.Steer, -1f, 1f);
            float absSteer = MathF.Abs(steer);
            float hard = absSteer > _cfg.HardTurnThreshold
                ? SimMath.InverseLerp(_cfg.HardTurnThreshold, 1f, absSteer)
                : 0f;

            // --- Freinage : la planche se met en travers progressivement, la carre racle la neige.
            BrakeIntensity = SimMath.Damp(BrakeIntensity, SimMath.Clamp01(input.Brake), _cfg.BrakeResponse, dt);
            float brake = BrakeIntensity;

            float speed01 = SimMath.Clamp01(speed / MathF.Max(1f, _cfg.MaxSpeed));
            float maxYaw = SimMath.Lerp(_cfg.YawRateLowSpeed, _cfg.YawRateHighSpeed, speed01) * SimMath.Deg2Rad;
            float targetYawRate = steer * maxYaw * (1f + hard * (_cfg.HardTurnYawMultiplier - 1f))
                                  * (1f - brake * (1f - _cfg.BrakeSteerFactor));

            float trackHeading = TrackHeading;
            float rel = SimMath.DeltaAngleRad(trackHeading, Heading);
            if (absSteer < 0.05f) targetYawRate -= rel * _cfg.AutoAlignStrength;

            YawRate = SimMath.Damp(YawRate, targetYawRate, _cfg.SteerResponse, dt);
            Heading += YawRate * dt;

            float limit = _cfg.MaxHeadingAngle * SimMath.Deg2Rad;
            rel = SimMath.DeltaAngleRad(trackHeading, Heading);
            if (MathF.Abs(rel) > limit)
            {
                Heading = trackHeading + MathF.Sign(rel) * limit;
                if (MathF.Sign(YawRate) == MathF.Sign(rel)) YawRate = 0f;
            }

            // --- Gravité projetée sur la pente.
            var gravity = new Vector3(0f, -_cfg.GroundGravity, 0f);
            Vector3 v = Velocity + SimMath.ProjectOnPlane(gravity, n) * dt;
            v = SimMath.ProjectOnPlane(v, n);

            // --- Carre : la vitesse latérale est absorbée et redirigée vers l'avant.
            Vector3 fwd = SimMath.SafeNormalize(SimMath.ProjectOnPlane(HeadingDirection, n), HeadingDirection);
            Vector3 right = Vector3.Normalize(Vector3.Cross(n, fwd));
            float vf = Vector3.Dot(v, fwd);
            float vl = Vector3.Dot(v, right);

            float grip = _cfg.EdgeGrip * _cfg.GripMultiplier(Surface) * (1f - hard * (1f - _cfg.HardTurnGripFactor));
            float vlNew = vl * MathF.Exp(-grip * dt);
            float redirected = MathF.Abs(vl - vlNew) * _cfg.CarveEfficiency;
            vf += vf >= 0f ? redirected : -redirected;
            v = fwd * vf + right * vlNew;

            // --- Pertes : frottement, traînée, dérapage.
            float newSpeed = v.Length();
            float normalLoad = _cfg.GroundGravity * MathF.Max(n.Y, 0f);
            float decel = _cfg.SnowFriction * _cfg.FrictionMultiplier(Surface) * normalLoad
                          + _cfg.AirDrag * newSpeed * newSpeed
                          + hard * _cfg.HardTurnScrub * newSpeed
                          + brake * _cfg.BrakeDeceleration;
            Vector3 dir = SimMath.SafeNormalize(v, fwd);
            float beforeLosses = newSpeed;
            newSpeed = MathF.Max(0f, newSpeed - decel * dt);

            if (brake > 0.2f)
            {
                // En freinant, on peut descendre sous la vitesse de croisière, mais jamais s'arrêter net.
                newSpeed = MathF.Max(newSpeed, MathF.Min(beforeLosses, _cfg.BrakeMinSpeed));
            }
            else if (newSpeed < _cfg.CruiseSpeed)
            {
                // --- Descente automatique : on ne reste jamais bloqué.
                newSpeed = MathF.Min(_cfg.CruiseSpeed, newSpeed + _cfg.PushAcceleration * dt);
            }

            // --- Plafond de vitesse doux.
            if (newSpeed > SpeedCap)
                newSpeed = SimMath.Damp(newSpeed, SpeedCap, _cfg.OverSpeedDamping, dt);

            Velocity = dir * newSpeed;

            // --- Indicateurs pour l'animation, la caméra et les effets.
            float lateralAccel = YawRate * newSpeed;
            float maxLean = _cfg.MaxLeanAngle * SimMath.Deg2Rad;
            LeanAngle = SimMath.Clamp(MathF.Atan(lateralAccel / _cfg.LeanReferenceAcceleration), -maxLean, maxLean);
            SkidIntensity = MathF.Max(hard * SimMath.Clamp01(newSpeed / 8f), brake * SimMath.Clamp01(newSpeed / 6f));
            float carve = SimMath.Clamp01(MathF.Abs(lateralAccel) / _cfg.LeanReferenceAcceleration);
            CarveIntensity = MathF.Max(carve, SkidIntensity);

            // --- Saut.
            if (_jumpBufferTimer > 0f)
            {
                DoOllie(n, lipPop: false);
                return;
            }

            Position += Velocity * dt;
            FollowGround();
        }

        /// <summary>Recolle le rider au sol ou le fait décoller si le relief s'éloigne.</summary>
        private void FollowGround()
        {
            Vector3 n = GroundNormal;
            Vector3 origin = Position + n * _cfg.ProbeHeight;
            if (_probe.Cast(origin, -n, _cfg.ProbeHeight + _cfg.SnapDistance, out var hit))
            {
                float separation = Vector3.Dot(Velocity, hit.Normal);
                if (separation > _cfg.LaunchSeparationSpeed)
                {
                    // Bord de tremplin ou bosse franchie vite : la vitesse quitte la surface.
                    _lastGroundWasRamp = true;
                    TakeOff(new JumpInfo { IsOllie = false, TakeoffVelocity = Velocity });
                    return;
                }

                // Transition (creux, entrée de tremplin) : on conserve la norme de la vitesse.
                float speed = Velocity.Length();
                Vector3 projected = SimMath.ProjectOnPlane(Velocity, hit.Normal);
                Velocity = SimMath.SafeNormalize(projected, HeadingDirection) * speed;

                _lastGroundWasRamp = Vector3.Dot(hit.Normal, GroundNormal) < 0.995f && hit.Normal.Y < n.Y;
                Position = hit.Point;
                GroundNormal = hit.Normal;
                Surface = hit.Surface;
            }
            else
            {
                // Le sol a disparu sous la planche (bord de tremplin, falaise).
                TakeOff(new JumpInfo { IsOllie = false, TakeoffVelocity = Velocity });
            }
        }

        private void DoOllie(Vector3 groundNormal, bool lipPop)
        {
            _jumpBufferTimer = 0f;
            float power = _cfg.OllieSpeed * (lipPop ? _cfg.LipPopBonus : 1f);
            // Impulsion surtout perpendiculaire au sol, légèrement redressée vers la verticale.
            Vector3 impulseDir = Vector3.Normalize(groundNormal * 0.75f + SimMath.Up * 0.25f);
            Velocity += impulseDir * power;
            Position += Velocity * 0.001f;
            TakeOff(new JumpInfo { IsOllie = true, IsLipPop = lipPop, TakeoffVelocity = Velocity });
            _wasOllieThisFlight = true;
        }

        private void TakeOff(JumpInfo info)
        {
            Air.Reset();
            _ignoreGroundTimer = 0.08f;
            YawRate = 0f;
            CarveIntensity = SkidIntensity = BrakeIntensity = 0f;
            SetPhase(RiderPhase.Airborne);
            Jumped?.Invoke(info);
        }

        // ------------------------------------------------------------------ En l'air

        private void StepAirborne(in RiderInput input, float dt)
        {
            // Ollie tardif : autorisé juste après avoir quitté le sol (pop au bord du tremplin).
            if (_jumpBufferTimer > 0f && TimeInPhase <= _cfg.CoyoteTime && !_wasOllieThisFlight)
            {
                _wasOllieThisFlight = true;
                _jumpBufferTimer = 0f;
                float power = _cfg.OllieSpeed * (_lastGroundWasRamp ? _cfg.LipPopBonus : 1f) * 0.85f;
                Velocity += SimMath.Up * power;
                Jumped?.Invoke(new JumpInfo { IsOllie = true, IsLipPop = _lastGroundWasRamp, TakeoffVelocity = Velocity });
            }

            Vector3 v = Velocity;
            v.Y -= _cfg.AirGravity * dt;
            float speed = v.Length();
            v -= v * (_cfg.FlightDrag * speed * dt);
            Velocity = v;

            // Le cap suit la trajectoire horizontale ; le spin visuel est porté par Air.SpinAngle.
            var horizontal = new Vector3(v.X, 0f, v.Z);
            if (horizontal.LengthSquared() > 0.25f) Heading = SimMath.DirectionToHeading(horizontal);

            Air.Step(input, _cfg, dt);
            Air.SettleIfAligned();
            LeanAngle = SimMath.Damp(LeanAngle, 0f, 6f, dt);

            Vector3 previous = Position;
            Position += Velocity * dt;

            if (_ignoreGroundTimer > 0f) return;
            TryLand(previous, input);
        }

        private bool _wasOllieThisFlight;

        private void TryLand(Vector3 previous, in RiderInput input)
        {
            float drop = MathF.Max(0f, previous.Y - Position.Y);
            Vector3 origin = new Vector3(Position.X, MathF.Max(previous.Y, Position.Y) + _cfg.ProbeHeight, Position.Z);
            if (!_probe.Cast(origin, -SimMath.Up, _cfg.ProbeHeight + drop + 0.05f, out var hit)) return;
            if (hit.Point.Y < Position.Y - 0.02f) return;              // le sol est encore sous le rider
            if (Vector3.Dot(Velocity, hit.Normal) >= 0f) return;       // on s'éloigne de la surface

            var result = LandingEvaluator.Evaluate(Air, TimeInPhase, Velocity, hit.Normal, _cfg);
            // Juste après un départ ou une réapparition, une réception ratée ne fait pas tomber.
            if (result.Quality == LandingQuality.Crash && IsImmune) result.Quality = LandingQuality.Sloppy;

            // Conversion de la vitesse : on garde la composante tangente plus une partie de l'impact
            // (une réception dans la pente "relance" le rider).
            float impact = MathF.Max(0f, -Vector3.Dot(Velocity, hit.Normal));
            Vector3 tangent = SimMath.ProjectOnPlane(Velocity, hit.Normal);
            // Facteur de pente : 0 sur le plat, 1 à partir d'environ 25° de pente.
            float slope01 = SimMath.Clamp01((1f - hit.Normal.Y) / 0.1f);
            float speed = tangent.Length() + impact * _cfg.LandingSpeedRetention * slope01;
            Vector3 dir = SimMath.SafeNormalize(tangent, SimMath.ProjectOnPlane(HeadingDirection, hit.Normal));

            switch (result.Quality)
            {
                case LandingQuality.Perfect:
                    if (!result.IsSmallHop) speed *= _cfg.PerfectLandingBoost;
                    break;
                case LandingQuality.Sloppy:
                    speed *= _cfg.SloppyLandingPenalty;
                    break;
            }
            speed = MathF.Min(speed, MathF.Max(SpeedCap, 8f) * _cfg.LandingMaxOverspeed);

            Position = hit.Point;
            GroundNormal = hit.Normal;
            Surface = hit.Surface;
            Velocity = dir * speed;
            var horizontal = new Vector3(dir.X, 0f, dir.Z);
            if (horizontal.LengthSquared() > 1e-4f) Heading = SimMath.DirectionToHeading(horizontal);
            if (result.Switch) IsSwitch = !IsSwitch;
            _wasOllieThisFlight = false;

            if (result.Quality == LandingQuality.Crash)
            {
                LastCrashReason = CrashReason.BadLanding;
                SetPhase(RiderPhase.Crashed);
                Landed?.Invoke(result);
                Crashed?.Invoke(CrashReason.BadLanding);
            }
            else
            {
                SetPhase(RiderPhase.Grounded);
                Landed?.Invoke(result);
            }
        }

        // ------------------------------------------------------------------ Chute

        private void StepCrashed(float dt)
        {
            Vector3 v = Velocity;
            Vector3 previous = Position;
            bool onGround = _probe.Cast(Position + SimMath.Up * _cfg.ProbeHeight, -SimMath.Up,
                                        _cfg.ProbeHeight + _cfg.SnapDistance, out var hit);
            if (onGround)
            {
                v = SimMath.ProjectOnPlane(v, hit.Normal);
                v *= MathF.Exp(-_cfg.CrashSlideDamping * dt);
                Position = hit.Point + v * dt;
                GroundNormal = hit.Normal;
            }
            else
            {
                v.Y -= _cfg.AirGravity * dt;
                Position += v * dt;
                float drop = MathF.Max(0f, previous.Y - Position.Y);
                if (_probe.Cast(new Vector3(Position.X, previous.Y + _cfg.ProbeHeight, Position.Z), -SimMath.Up,
                                _cfg.ProbeHeight + drop + 0.05f, out var land) && land.Point.Y >= Position.Y)
                {
                    Position = land.Point;
                    v = SimMath.ProjectOnPlane(v, land.Normal) * 0.5f;
                    GroundNormal = land.Normal;
                }
            }
            Velocity = v;
            LeanAngle = SimMath.Damp(LeanAngle, 0f, 4f, dt);
            CarveIntensity = SkidIntensity = BrakeIntensity = 0f;
        }

        private void SetPhase(RiderPhase phase)
        {
            Phase = phase;
            TimeInPhase = 0f;
            if (phase != RiderPhase.Airborne) _wasOllieThisFlight = false;
        }
    }
}
