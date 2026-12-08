using System;
using SnowRush.Controls;
using SnowRush.Core;
using SnowRush.Data;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Relie la simulation de glisse (pure C#) à Unity :
    /// - lit les commandes, fait avancer la simulation à pas fixe (120 Hz par défaut) et interpole
    ///   le rendu pour une image parfaitement fluide quel que soit le framerate (30/60/120 FPS) ;
    /// - oriente le rider sur la pente ;
    /// - détecte les collisions avec les obstacles ;
    /// - relaie les événements (saut, réception, chute) vers la caméra, l'animation, les effets, le score.
    ///
    /// Le transform de cet objet est placé au point de contact planche/neige.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerController : MonoBehaviour
    {
        [Header("Réglages")]
        [SerializeField] private SnowboardPhysicsSettings physicsSettings;
        [SerializeField] private RiderInputRouter input;
        [Tooltip("Fréquence de la simulation (Hz). 120 garantit des réceptions précises même à grande vitesse.")]
        [SerializeField] private float simulationRate = 120f;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField] private float startSpeed = 10f;

        [Header("Obstacles")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        [SerializeField] private float bodyRadius = 0.3f;
        [SerializeField] private float bodyHeight = 1.5f;

        [Header("Chute et réapparition")]
        [Tooltip("Réapparition automatique après une chute (terrain d'essai). Les modes de jeu le désactivent.")]
        [SerializeField] private bool autoRespawn = true;
        [SerializeField] private float respawnDelay = 1.6f;
        [Tooltip("En dessous de cette altitude, le rider est considéré hors piste.")]
        [SerializeField] private float killHeight = -2000f;

        private SnowboardPhysics _sim;
        private RiderGroundProbe _probe;
        private float _accumulator;
        private Vector3 _prevSimPos, _currSimPos;
        private readonly Collider[] _overlaps = new Collider[8];

        private Vector3 _safePosition;
        private float _safeHeading;
        private float _safeRecordTimer;
        private Vector3 _pendingSafePosition;
        private float _pendingSafeHeading;

        /// <summary>Simulation sous-jacente (état complet du rider).</summary>
        public SnowboardPhysics Simulation => _sim;
        public RiderInputRouter InputRouter => input;
        public RiderInput LastInput { get; private set; }
        public bool AutoRespawn { get => autoRespawn; set => autoRespawn = value; }
        /// <summary>
        /// Altitude sous laquelle le rider est hors piste (chute). Le mode Sans fin descend sans limite : il la désactive
        /// (<see cref="float.NegativeInfinity"/>) et surveille lui-même la sortie de piste.
        /// </summary>
        public float KillHeight { get => killHeight; set => killHeight = value; }

        /// <summary>Position interpolée utilisée pour le rendu (caméra, effets).</summary>
        public Vector3 RenderPosition => transform.position;
        public Vector3 Velocity => _sim.Velocity.ToUnity();
        public float Speed => _sim.Speed;
        public bool IsGrounded => _sim.Phase == RiderPhase.Grounded;
        public bool IsAirborne => _sim.Phase == RiderPhase.Airborne;
        public bool IsCrashed => _sim.Phase == RiderPhase.Crashed;
        /// <summary>Juste après un départ ou une réapparition : le rider ne peut pas tomber.</summary>
        public bool IsImmune => _sim.IsImmune;
        /// <summary>Nombre de fois où la neige calculée de la piste générée a remplacé un raycast qui ne la trouvait pas.</summary>
        public int GroundFallbackCount => _probe.FallbackCount;

        public event Action<JumpInfo> Jumped;
        public event Action<LandingResult> Landed;
        public event Action<CrashReason> Crashed;
        public event Action Respawned;
        /// <summary>Nouveau départ de partie (<see cref="RestartAt"/>) : traces effacées, etc. Suivi de <see cref="Respawned"/>.</summary>
        public event Action Restarted;

        private void Awake()
        {
            if (input == null) input = GetComponent<RiderInputRouter>();
#if UNITY_EDITOR
            // Filet de sécurité en éditeur : référence vide dans la scène → asset par défaut du projet.
            if (physicsSettings == null)
                physicsSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<SnowboardPhysicsSettings>(
                    "Assets/SnowRush/Settings/Gameplay/SnowboardPhysics_Default.asset");
#endif
            if (physicsSettings == null)
            {
                Debug.LogWarning("[SnowRush] PlayerController sans SnowboardPhysicsSettings : réglages par défaut utilisés.", this);
                physicsSettings = ScriptableObject.CreateInstance<SnowboardPhysicsSettings>();
            }

            _probe = new RiderGroundProbe(groundMask);
#if UNITY_EDITOR
            // En éditeur, on travaille directement sur l'asset : les réglages modifiés en Play Mode s'appliquent en direct.
            var cfg = physicsSettings.Config;
#else
            var cfg = physicsSettings.CreateRuntimeConfig();
#endif
            _sim = new SnowboardPhysics(cfg, _probe);
            _sim.Jumped += OnSimJumped;
            _sim.Landed += OnSimLanded;
            _sim.Crashed += OnSimCrashed;

            Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            float heading = Mathf.Atan2(fwd.x, fwd.z);
            _sim.TrackHeading = heading;
            ResetAt(transform.position, heading, startSpeed);
        }

        /// <summary>Replace le rider (début de partie, réapparition, multijoueur).</summary>
        public void ResetAt(Vector3 position, float headingRad, float speed)
        {
            Physics.SyncTransforms(); // garantit que les colliders créés ce frame (terrain généré) sont détectables
            _sim.Reset(position.ToNumerics(), headingRad, speed);
            _prevSimPos = _currSimPos = _sim.Position.ToUnity();
            _safePosition = _pendingSafePosition = _currSimPos;
            _safeHeading = _pendingSafeHeading = headingRad;
            _accumulator = 0f;
            transform.position = _currSimPos;
            ApplyRotation(1f);
        }

        /// <summary>
        /// Nouveau départ (début de partie) : replace le rider comme <see cref="ResetAt"/> et prévient la caméra,
        /// l'animation et les effets (traces effacées), comme après une chute.
        /// </summary>
        public void RestartAt(Vector3 position, float headingRad, float speed)
        {
            ResetAt(position, headingRad, speed);
            Restarted?.Invoke();
            Respawned?.Invoke();
        }

        /// <summary>
        /// Neige de secours sous le rider (piste générée : <see cref="CourseGround"/>) ; null sur la piste faite à la main.
        /// <paramref name="describe"/> décrit, pour la Console, l'état de la piste là où le raycast a manqué la neige.
        /// </summary>
        public void SetGroundFallback(IGroundProbe fallback, Func<Vector3, string> describe = null)
        {
            GroundFallback = fallback;
            _probe.SetFallback(fallback, describe);
        }

        /// <summary>Neige de secours en cours (voir <see cref="SetGroundFallback"/>) ; null sur la piste faite à la main.</summary>
        public IGroundProbe GroundFallback { get; private set; }

        /// <summary>Plafond de vitesse : utilisé par les modes de jeu pour la difficulté progressive.</summary>
        public void SetSpeedCap(float metersPerSecond) => _sim.SpeedCap = metersPerSecond;

        private void Update()
        {
            float stepDt = 1f / Mathf.Max(30f, simulationRate);
            bool airborne = _sim.Phase == RiderPhase.Airborne;
            RiderInput frameInput = input != null ? input.Sample(airborne) : RiderInput.None;
            if (_sim.Phase == RiderPhase.Crashed) frameInput = RiderInput.None;
            LastInput = frameInput;

            _accumulator += Mathf.Min(Time.deltaTime, 0.1f);
            bool first = true;
            while (_accumulator >= stepDt)
            {
                var stepInput = frameInput;
                stepInput.JumpPressed = first && frameInput.JumpPressed; // front montant : une seule fois
                first = false;

                _prevSimPos = _sim.Position.ToUnity();
                _sim.Step(stepInput, stepDt);
                _currSimPos = _sim.Position.ToUnity();
                _accumulator -= stepDt;

                CheckObstacles();
                if (_currSimPos.y < killHeight) _sim.Crash(CrashReason.OutOfBounds);
            }

            // Un saut demandé pendant une frame sans pas de simulation est conservé pour la suivante.
            if (first && frameInput.JumpPressed) _sim.QueueJump();

            float alpha = _accumulator / stepDt;
            transform.position = Vector3.LerpUnclamped(_prevSimPos, _currSimPos, alpha);
            ApplyRotation(Time.deltaTime);

            UpdateSafePoint(Time.deltaTime);
            if (autoRespawn && _sim.Phase == RiderPhase.Crashed && _sim.TimeInPhase >= respawnDelay) Respawn();
        }

        /// <summary>Orientation de base : cap de la planche posé sur la normale lissée du sol.</summary>
        private void ApplyRotation(float dt)
        {
            Vector3 up = _sim.SmoothedGroundNormal.ToUnity();
            Vector3 fwd = Vector3.ProjectOnPlane(_sim.HeadingDirection.ToUnity(), up);
            if (fwd.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.LookRotation(fwd, up);
        }

        private void CheckObstacles()
        {
            if (_sim.Phase == RiderPhase.Crashed || _sim.IsImmune) return;
            Vector3 up = Vector3.up;
            Vector3 p0 = _currSimPos + up * (bodyRadius + 0.15f);
            Vector3 p1 = _currSimPos + up * Mathf.Max(bodyRadius + 0.2f, bodyHeight - bodyRadius);
            int n = Physics.OverlapCapsuleNonAlloc(p0, p1, bodyRadius, _overlaps, obstacleMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var obstacle = _overlaps[i].GetComponentInParent<Obstacle>();
                if (obstacle != null && !obstacle.landable)
                {
                    _sim.Crash(CrashReason.Obstacle);
                    return;
                }
            }
        }

        /// <summary>
        /// Mémorise régulièrement une position sûre (au sol, stable) pour la réapparition.
        /// On garde la position d'il y a une période pour ne pas réapparaître juste devant l'obstacle.
        /// </summary>
        private void UpdateSafePoint(float dt)
        {
            _safeRecordTimer += dt;
            if (_safeRecordTimer < 1f) return;
            _safeRecordTimer = 0f;
            if (_sim.Phase != RiderPhase.Grounded || _sim.TimeInPhase < 0.5f) return;
            _safePosition = _pendingSafePosition;
            _safeHeading = _pendingSafeHeading;
            _pendingSafePosition = _currSimPos;
            _pendingSafeHeading = _sim.TrackHeading;
        }

        public void Respawn()
        {
            ResetAt(_safePosition + Vector3.up * 0.5f, _safeHeading, startSpeed);
            Respawned?.Invoke();
        }

        private void OnSimJumped(JumpInfo info)
        {
            input?.NotifyTakeoff();
            Jumped?.Invoke(info);
        }

        private void OnSimLanded(LandingResult result)
        {
            input?.NotifyLanding();
            Landed?.Invoke(result);
        }

        private void OnSimCrashed(CrashReason reason) => Crashed?.Invoke(reason);

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * (bodyRadius + 0.15f), bodyRadius);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * (bodyHeight - bodyRadius), bodyRadius);
            if (_sim != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, transform.position + Velocity * 0.25f);
            }
        }
#endif
    }
}
