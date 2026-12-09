using SnowRush.Data;
using SnowRush.Player;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.CameraSystem
{
    /// <summary>
    /// Caméra de poursuite placée derrière le rider :
    /// - suit la direction de déplacement avec inertie (lissage critique, jamais rigide) ;
    /// - garde le rider vu de dos dans le bas de l'écran (<see cref="CameraSettings.riderScreenY"/>), sans retard
    ///   qui grandirait avec la vitesse : le lissage porte sur la position autour du rider, pas dans le monde ;
    /// - s'éloigne un peu et élargit le champ de vision avec la vitesse (sensation de vitesse) ;
    /// - s'incline légèrement dans les virages, regarde un peu dans la pente ;
    /// - en l'air, recule et monte un peu, garde le rider près du centre de l'écran et l'accompagne quand il retombe
    ///   (retard vertical borné, <see cref="VerticalFollow"/>) : on voit ses figures et la réception ;
    /// - à la chute, garde son cap, recule et regarde le rider glisser (caméra de chute) ;
    /// - ne traverse ni le relief, ni les rochers, ni les tremplins (sphère de collision, rapprochement immédiat,
    ///   retour progressif) et reste au-dessus du sol. Les sapins ne la rapprochent qu'à l'arrêt après une chute.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RiderCameraController : MonoBehaviour
    {
        [SerializeField] private PlayerController target;
        [SerializeField] private CameraSettings settings;

        private Camera _camera;
        private float _yaw, _yawVelocity;
        private VerticalFollow _focus;
        private Vector3 _offset, _offsetVelocity;
        private float _boom = -1f, _boomVelocity;
        private float _pitch;
        private float _roll;
        private float _airBlend;
        private float _crashBlend;
        private float _speed01;
        private float _shakeTime, _shakeAmplitude, _shakeDuration;
        private float _fovKick;
        private bool _initialized;
        private float _showcaseBlend;
        private Vector3 _showcaseOffset = new Vector3(2.6f, 1.25f, 0.9f);
        private float _showcaseLookShift;
        private float _orbitPitchTarget, _orbitZoomTarget = 1f, _orbitPitch, _orbitZoom = 1f;
        private readonly RaycastHit[] _hits = new RaycastHit[16];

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

        /// <summary>
        /// Caméra de la vitrine déplacée au doigt : <paramref name="pitch"/> degrés d'élévation autour du rider (positif :
        /// vue d'au-dessus) et distance multipliée par <paramref name="zoom"/> (moins de 1 : gros plan). Lissé.
        /// </summary>
        public void SetShowcaseOrbit(float pitch, float zoom)
        {
            _orbitPitchTarget = Mathf.Clamp(pitch, -20f, 70f);
            _orbitZoomTarget = Mathf.Clamp(zoom, 0.4f, 2f);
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
            bool crashed = sim.Phase == RiderPhase.Crashed;

            float desiredYaw = flatVel.sqrMagnitude > 1f
                ? Mathf.Atan2(flatVel.x, flatVel.z) * Mathf.Rad2Deg
                : sim.Heading * Mathf.Rad2Deg;

            bool first = !_initialized;
            if (first)
            {
                _yaw = desiredYaw;
                _focus.Reset(riderPos.y + s.targetHeight);
                _yawVelocity = _boomVelocity = 0f;
                _offsetVelocity = Vector3.zero;
                _boom = -1f;
                _crashBlend = crashed ? 1f : 0f;
            }

            _speed01 = Mathf.Lerp(_speed01, crashed ? 0f : Mathf.Clamp01(target.Speed / Mathf.Max(1f, s.referenceMaxSpeed)),
                                  1f - Mathf.Exp(-3f * dt));
            _airBlend = Mathf.MoveTowards(_airBlend, air && sim.AirTime > 0.15f ? 1f : 0f, dt * (air ? 2f : 3f));
            _crashBlend = Mathf.MoveTowards(_crashBlend, crashed ? 1f : 0f, dt / Mathf.Max(0.05f, s.crashBlendTime));
            float crash = _crashBlend * _crashBlend * (3f - 2f * _crashBlend);

            // Orientation horizontale avec inertie. Pendant une chute, le cap est gelé : le rider qui tourne sur
            // lui-même ou rebondit ne fait pas pivoter la caméra.
            if (crashed) _yawVelocity = 0f;
            else _yaw = Mathf.SmoothDampAngle(_yaw, desiredYaw, ref _yawVelocity, s.yawSmoothTime, Mathf.Infinity, dt);

            // Hauteur suivie : réactive au sol, souple en l'air, posée pendant la chute ; jamais à plus de quelques
            // dizaines de centimètres du rider (sinon, en retombant vite d'un tremplin, il sortait par le bas de l'écran).
            float verticalSmooth = Mathf.Lerp(Mathf.Lerp(s.verticalSmoothGround, s.verticalSmoothAir, _airBlend), s.crashVerticalSmooth, crash);
            float maxLag = Mathf.Lerp(Mathf.Lerp(s.maxVerticalLagGround, s.maxVerticalLagAir, _airBlend), s.crashMaxVerticalLag, crash);
            float focusHeight = Mathf.Lerp(s.targetHeight, s.crashTargetHeight, crash);
            float riderFocusY = riderPos.y + focusHeight;
            float focusY = _focus.Step(riderFocusY, verticalSmooth, maxLag, dt);
            Vector3 focus = new Vector3(riderPos.x, focusY, riderPos.z);

            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            float scale = Mathf.Clamp(DistanceScale, 0.5f, 2f);
            float heightScale = Mathf.Lerp(1f, scale, 0.8f);
            float distance = Mathf.Lerp(Mathf.Lerp(s.distance, s.distanceAtMaxSpeed, _speed01) + s.airExtraDistance * _airBlend,
                                        s.crashDistance, crash) * scale;
            float height = Mathf.Lerp(Mathf.Lerp(s.height, s.heightAtMaxSpeed, _speed01) + s.airExtraHeight * _airBlend,
                                      s.crashHeight, crash) * heightScale;

            // Position autour du rider, lissée en relatif : aucun retard proportionnel à la vitesse.
            Vector3 wantOffset = yawRot * Vector3.back * distance + Vector3.up * height;
            _offset = first
                ? wantOffset
                : Vector3.SmoothDamp(_offset, wantOffset, ref _offsetVelocity, s.positionSmoothTime, Mathf.Infinity, dt);

            // Collisions : la caméra se rapproche aussitôt d'un relief ou d'un rocher qui s'interpose, puis reprend
            // sa distance en douceur.
            float length = _offset.magnitude;
            Vector3 dir = length > 1e-3f ? _offset / length : Vector3.up;
            float allowed = AllowedDistance(focus, dir, length, crashed);
            if (_boom < 0f || allowed < _boom) { _boom = allowed; _boomVelocity = 0f; }
            else _boom = Mathf.SmoothDamp(_boom, allowed, ref _boomVelocity, s.releaseSmoothTime, Mathf.Infinity, dt);
            Vector3 pos = focus + dir * _boom;
            if (GroundHeight(pos, out float groundY)) pos.y = Mathf.Max(pos.y, groundY + s.minHeightAboveGround);
            _initialized = true;

            // Regard : le point suivi est placé à la hauteur voulue de l'écran, plus une part de la pente. En l'air, on
            // vise le rider lui-même (et non la hauteur suivie, lissée) et on le remonte vers le centre de l'écran : il
            // reste à sa place pendant tout le saut, on voit ce qu'il fait.
            float airAim = _airBlend * (1f - crash);
            Vector3 aim = new Vector3(focus.x, Mathf.Lerp(focusY, riderFocusY, airAim), focus.z);
            Vector3 toFocus = aim - pos;
            float horizontal = new Vector2(toFocus.x, toFocus.z).magnitude;
            float focusPitch = Mathf.Atan2(-toFocus.y, Mathf.Max(0.1f, horizontal)) * Mathf.Rad2Deg; // + = vers le bas
            float anchor = Mathf.Lerp(Mathf.Lerp(s.riderScreenY, s.airScreenY, _airBlend), s.crashScreenY, crash);
            float halfTan = Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float anchorPitch = Mathf.Atan((anchor - 0.5f) * 2f * halfTan) * Mathf.Rad2Deg;
            float slopePitch = 0f;
            if (!air && !crashed)
            {
                Vector3 along = Vector3.ProjectOnPlane(yawRot * Vector3.forward, target.transform.up);
                if (along.sqrMagnitude > 1e-4f) slopePitch = Mathf.Asin(Mathf.Clamp(-along.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            }
            float wantPitch = focusPitch - anchorPitch + s.slopeLookDown * Mathf.Clamp(slopePitch, -10f, 35f);
            float pitchRate = s.pitchSmoothing * (1f + 0.8f * airAim); // en l'air, le regard suit le rider de plus près
            _pitch = first ? wantPitch : Mathf.LerpAngle(_pitch, wantPitch, 1f - Mathf.Exp(-pitchRate * dt));
            float lookYaw = horizontal > 0.3f ? Mathf.Atan2(toFocus.x, toFocus.z) * Mathf.Rad2Deg : _yaw;

            // Roulis dans les virages.
            float targetRoll = air || crashed ? 0f : -sim.LeanAngle * Mathf.Rad2Deg / 50f * s.maxRoll;
            _roll = Mathf.Lerp(_roll, targetRoll, 1f - Mathf.Exp(-s.rollSmoothing * dt));

            Quaternion rot = Quaternion.Euler(_pitch, lookYaw, 0f) * Quaternion.Euler(0f, 0f, _roll);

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
            if (s.speedRumble > 0f && !air && !crashed)
            {
                float a = s.speedRumble * _speed01 * _speed01 * (0.6f + 0.4f * sim.CarveIntensity);
                float t = Time.time * s.speedRumbleFrequency;
                shakeOffset += new Vector3(Mathf.PerlinNoise(t, 7.3f) - 0.5f, Mathf.PerlinNoise(2.1f, t) - 0.5f, 0f) * (2f * a);
            }

            // Vitrine des menus : transition douce vers une vue de face du rider.
            _showcaseBlend = Mathf.MoveTowards(_showcaseBlend, Showcase ? 1f : 0f, Time.unscaledDeltaTime * 1.4f);
            float showcase = _showcaseBlend * _showcaseBlend * (3f - 2f * _showcaseBlend);
            float orbitK = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
            _orbitPitch = Mathf.Lerp(_orbitPitch, Showcase ? _orbitPitchTarget : 0f, orbitK);
            _orbitZoom = Mathf.Lerp(_orbitZoom, Showcase ? _orbitZoomTarget : 1f, orbitK);
            if (showcase > 0f)
            {
                Quaternion heading = Quaternion.Euler(0f, sim.Heading * Mathf.Rad2Deg, 0f);
                // Point visé : le bassin, ou plus haut en gros plan (buste et visage).
                float closeUp = Mathf.InverseLerp(1f, 0.55f, _orbitZoom);
                Vector3 pivot = riderPos + Vector3.up * Mathf.Lerp(0.95f, 1.25f, closeUp);
                Vector3 arm = riderPos + heading * _showcaseOffset - pivot;
                // Orbite demandée au doigt : la caméra monte ou descend autour du rider, puis s'approche ou recule.
                Vector3 axis = Vector3.Cross(arm, Vector3.up);
                if (Mathf.Abs(_orbitPitch) > 0.01f && axis.sqrMagnitude > 1e-6f)
                    arm = Quaternion.AngleAxis(_orbitPitch, axis.normalized) * arm;
                Vector3 showPos = pivot + arm * _orbitZoom;
                Vector3 toRider = pivot - showPos;
                Vector3 side = Vector3.Cross(Vector3.up, toRider).normalized;
                Quaternion showRot = Quaternion.LookRotation(toRider + side * (_showcaseLookShift * _orbitZoom), Vector3.up);
                pos = Vector3.Lerp(pos, showPos, showcase);
                rot = Quaternion.Slerp(rot, showRot, showcase);
                shakeOffset *= 1f - showcase;
            }

            transform.SetPositionAndRotation(pos + rot * shakeOffset, rot);

            _fovKick = Mathf.MoveTowards(_fovKick, 0f, dt * 12f);
            float fov = Mathf.Lerp(Mathf.Lerp(s.fov, s.fovAtMaxSpeed, _speed01 * _speed01) + _fovKick, 42f, showcase);
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, fov, 1f - Mathf.Exp(-6f * dt));
        }

        /// <summary>
        /// Distance possible le long de <paramref name="dir"/> avant de toucher le relief, un rocher ou un tremplin.
        /// Les sapins (obstacles qui ne bloquent pas la caméra) ne comptent qu'une fois le rider tombé.
        /// </summary>
        private float AllowedDistance(Vector3 origin, Vector3 dir, float length, bool includeSoftDecor)
        {
            var s = settings;
            float best = length;
            int n = Physics.SphereCastNonAlloc(origin, s.collisionRadius, dir, _hits, length, s.collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var hit = _hits[i];
                if (hit.distance <= 0f) continue; // la sphère part déjà dans ce volume (rider contre un rocher)
                if (IsRider(hit.collider) || (!includeSoftDecor && IsSoftDecor(hit.collider))) continue;
                if (hit.distance < best) best = hit.distance;
            }
            return Mathf.Clamp(best, Mathf.Min(s.minDistance, length), length);
        }

        /// <summary>Hauteur du sol (relief, rocher, tremplin) sous la caméra ; les sapins ne comptent pas.</summary>
        private bool GroundHeight(Vector3 p, out float y)
        {
            y = float.MinValue;
            bool found = false;
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 2f, Vector3.down, _hits, 60f, settings.collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var hit = _hits[i];
                if (IsRider(hit.collider) || IsSoftDecor(hit.collider)) continue;
                if (hit.point.y > y) { y = hit.point.y; found = true; }
            }
            // Piste générée : la neige calculée compte aussi (la caméra ne descend jamais sous la piste).
            if (target != null && target.GroundFallback is CourseGround snow)
            {
                float h = snow.HeightAt(p.x, p.z);
                if (!found || h > y) { y = h; found = true; }
            }
            return found;
        }

        private bool IsRider(Collider c) => c.transform.IsChildOf(target.transform);

        private static bool IsSoftDecor(Collider c)
        {
            var obstacle = c.GetComponentInParent<Obstacle>();
            return obstacle != null && !obstacle.blocksCamera;
        }
    }
}
