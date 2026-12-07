using SnowRush.Data;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.CameraSystem
{
    /// <summary>
    /// Caméra de poursuite placée derrière le rider :
    /// - suit la direction de déplacement avec inertie (lissage critique, jamais rigide) ;
    /// - s'éloigne et élargit le champ de vision avec la vitesse (sensation de vitesse) ;
    /// - s'incline légèrement dans les virages ;
    /// - en l'air, monte et suit plus mollement la hauteur pour laisser voir la réception ;
    /// - secousse à la réception proportionnelle à l'impact, plus forte en cas de chute ;
    /// - évite de traverser le relief.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RiderCameraController : MonoBehaviour
    {
        [SerializeField] private PlayerController target;
        [SerializeField] private CameraSettings settings;

        private Camera _camera;
        private float _yaw, _yawVelocity;
        private float _focusY, _focusYVelocity;
        private Vector3 _positionVelocity;
        private float _roll;
        private float _airBlend;
        private float _speed01;
        private float _shakeTime, _shakeAmplitude, _shakeDuration;
        private float _fovKick;
        private bool _initialized;
        private float _showcaseBlend;
        private Vector3 _showcaseOffset = new Vector3(2.6f, 1.25f, 0.9f);
        private float _showcaseLookShift;

        /// <summary>Multiplie la distance et la hauteur de la caméra (réglage « proche / normale / large »).</summary>
        public float DistanceScale { get; set; } = 1f;

        /// <summary>
        /// Vue « vitrine » des menus : la caméra quitte la poursuite et se place face au rider, qui attend au départ.
        /// </summary>
        public bool Showcase { get; set; }

        /// <summary>
        /// Cadrage de la vitrine : position de la caméra par rapport au rider (x = côté vers lequel il regarde,
        /// y = haut, z = vers l'aval) et décalage latéral du point visé (positif = le rider apparaît plus à gauche).
        /// </summary>
        public void SetShowcaseFraming(Vector3 offset, float lookShift)
        {
            _showcaseOffset = offset;
            _showcaseLookShift = lookShift;
        }

        public PlayerController Target
        {
            get => target;
            set { Unsubscribe(); target = value; Subscribe(); _initialized = false; }
        }

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            if (settings == null) settings = ScriptableObject.CreateInstance<CameraSettings>();
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (target == null) return;
            target.Landed += OnLanded;
            target.Crashed += OnCrashed;
            target.Respawned += OnRespawned;
        }

        private void Unsubscribe()
        {
            if (target == null) return;
            target.Landed -= OnLanded;
            target.Crashed -= OnCrashed;
            target.Respawned -= OnRespawned;
        }

        private void OnLanded(LandingResult r)
        {
            if (r.IsSmallHop && r.ImpactSpeed < 5f) return;
            float strength = Mathf.Clamp01(r.ImpactSpeed / 18f);
            if (r.Quality == LandingQuality.Sloppy) strength = Mathf.Max(strength, 0.6f);
            AddShake(settings.landingShakeAmplitude * strength, settings.landingShakeDuration);
            if (r.Quality == LandingQuality.Perfect && !r.IsSmallHop) _fovKick = 5f; // petit "punch" satisfaisant
        }

        private void OnCrashed(CrashReason _) => AddShake(settings.crashShakeAmplitude, settings.landingShakeDuration * 1.5f);
        private void OnRespawned() => _initialized = false;

        public void AddShake(float amplitude, float duration)
        {
            if (amplitude <= _shakeAmplitude * (1f - _shakeTime / Mathf.Max(0.01f, _shakeDuration))) return;
            _shakeAmplitude = amplitude;
            _shakeDuration = duration;
            _shakeTime = 0f;
        }

        private void LateUpdate()
        {
            if (target == null || target.Simulation == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                if (!Showcase && _showcaseBlend <= 0f) return; // pause : la caméra ne bouge plus
                dt = Mathf.Max(Time.unscaledDeltaTime, 1e-4f);
            }
            var s = settings;
            var sim = target.Simulation;

            Vector3 riderPos = target.RenderPosition;
            Vector3 velocity = target.Velocity;
            Vector3 flatVel = new Vector3(velocity.x, 0f, velocity.z);
            bool air = sim.Phase == RiderPhase.Airborne;

            float desiredYaw = flatVel.sqrMagnitude > 1f
                ? Mathf.Atan2(flatVel.x, flatVel.z) * Mathf.Rad2Deg
                : sim.Heading * Mathf.Rad2Deg;

            if (!_initialized)
            {
                _yaw = desiredYaw;
                _focusY = riderPos.y + s.targetHeight;
                _yawVelocity = _focusYVelocity = 0f;
                _positionVelocity = Vector3.zero;
            }

            _speed01 = Mathf.Lerp(_speed01, Mathf.Clamp01(target.Speed / Mathf.Max(1f, s.referenceMaxSpeed)), 1f - Mathf.Exp(-3f * dt));
            _airBlend = Mathf.MoveTowards(_airBlend, air && sim.AirTime > 0.15f ? 1f : 0f, dt * (air ? 2f : 3f));

            // Orientation horizontale avec inertie.
            _yaw = Mathf.SmoothDampAngle(_yaw, desiredYaw, ref _yawVelocity, s.yawSmoothTime, Mathf.Infinity, dt);

            // Hauteur suivie : réactive au sol, souple en l'air.
            float verticalSmooth = Mathf.Lerp(s.verticalSmoothGround, s.verticalSmoothAir, _airBlend);
            _focusY = Mathf.SmoothDamp(_focusY, riderPos.y + s.targetHeight, ref _focusYVelocity, verticalSmooth, Mathf.Infinity, dt);
            Vector3 focus = new Vector3(riderPos.x, _focusY, riderPos.z);

            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 back = yawRot * Vector3.back;
            float scale = Mathf.Clamp(DistanceScale, 0.5f, 2f);
            float distance = (Mathf.Lerp(s.distance, s.distanceAtMaxSpeed, _speed01) + s.airExtraDistance * _airBlend) * scale;
            float height = (Mathf.Lerp(s.height, s.heightAtMaxSpeed, _speed01) + s.airExtraHeight * _airBlend) * Mathf.Lerp(1f, scale, 0.8f);

            // Sur une pente descendante, la caméra (en amont) est naturellement plus haute : on compense avec la pente du sol.
            Vector3 desired = focus + back * distance + Vector3.up * height;
            desired = ResolveCollisions(focus, desired);

            Vector3 pos = _initialized
                ? Vector3.SmoothDamp(transform.position, desired, ref _positionVelocity, s.positionSmoothTime, Mathf.Infinity, dt)
                : desired;
            _initialized = true;

            // Point visé : devant le rider, dans la direction de la caméra.
            Vector3 lookPoint = focus + (yawRot * Vector3.forward) * s.lookAhead - Vector3.up * (0.35f * s.targetHeight);

            // Roulis dans les virages.
            float targetRoll = air ? 0f : -sim.LeanAngle * Mathf.Rad2Deg / 50f * s.maxRoll;
            _roll = Mathf.Lerp(_roll, targetRoll, 1f - Mathf.Exp(-s.rollSmoothing * dt));

            Quaternion rot = Quaternion.LookRotation(lookPoint - pos, Vector3.up) * Quaternion.Euler(0f, 0f, _roll);

            // Secousse.
            Vector3 shakeOffset = Vector3.zero;
            if (_shakeAmplitude > 0f)
            {
                _shakeTime += dt;
                float k = 1f - Mathf.Clamp01(_shakeTime / Mathf.Max(0.01f, _shakeDuration));
                float a = _shakeAmplitude * k * k;
                float t = Time.time * 30f;
                shakeOffset = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, 0f) * (2f * a);
                if (k <= 0f) _shakeAmplitude = 0f;
            }

            // Vibration de vitesse : légère trépidation sur la neige, croissante avec la vitesse (nulle en l'air).
            if (s.speedRumble > 0f && !air)
            {
                float a = s.speedRumble * _speed01 * _speed01 * (0.6f + 0.4f * sim.CarveIntensity);
                float t = Time.time * s.speedRumbleFrequency;
                shakeOffset += new Vector3(Mathf.PerlinNoise(t, 7.3f) - 0.5f, Mathf.PerlinNoise(2.1f, t) - 0.5f, 0f) * (2f * a);
            }

            // Vitrine des menus : transition douce vers une vue de face du rider.
            _showcaseBlend = Mathf.MoveTowards(_showcaseBlend, Showcase ? 1f : 0f, Time.unscaledDeltaTime * 1.4f);
            float showcase = _showcaseBlend * _showcaseBlend * (3f - 2f * _showcaseBlend);
            if (showcase > 0f)
            {
                Quaternion heading = Quaternion.Euler(0f, sim.Heading * Mathf.Rad2Deg, 0f);
                Vector3 showPos = riderPos + heading * _showcaseOffset;
                Vector3 toRider = riderPos + Vector3.up * 0.95f - showPos;
                Vector3 side = Vector3.Cross(Vector3.up, toRider).normalized;
                Quaternion showRot = Quaternion.LookRotation(toRider + side * _showcaseLookShift, Vector3.up);
                pos = Vector3.Lerp(pos, showPos, showcase);
                rot = Quaternion.Slerp(rot, showRot, showcase);
                shakeOffset *= 1f - showcase;
                if (Showcase) _positionVelocity = Vector3.zero;
            }

            transform.SetPositionAndRotation(pos + rot * shakeOffset, rot);

            _fovKick = Mathf.MoveTowards(_fovKick, 0f, dt * 12f);
            float fov = Mathf.Lerp(Mathf.Lerp(s.fov, s.fovAtMaxSpeed, _speed01 * _speed01) + _fovKick, 42f, showcase);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, fov, 1f - Mathf.Exp(-6f * dt));
        }

        /// <summary>Rapproche la caméra si un relief s'interpose et la maintient au-dessus du sol.</summary>
        private Vector3 ResolveCollisions(Vector3 focus, Vector3 desired)
        {
            var s = settings;
            Vector3 toCam = desired - focus;
            float dist = toCam.magnitude;
            if (dist > 0.01f && Physics.SphereCast(focus, 0.25f, toCam / dist, out var hit, dist, s.collisionMask, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<Obstacle>() == null) // on ne se rapproche pas pour un simple sapin
                    desired = focus + toCam / dist * Mathf.Max(1.5f, hit.distance);
            }

            if (Physics.Raycast(desired + Vector3.up * 20f, Vector3.down, out var ground, 40f, s.collisionMask, QueryTriggerInteraction.Ignore))
            {
                float minY = ground.point.y + s.minHeightAboveGround;
                if (desired.y < minY) desired.y = minY;
            }
            return desired;
        }
    }
}
