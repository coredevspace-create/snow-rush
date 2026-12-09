using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Animation procédurale du rider, pilotée par l'état de la simulation :
    /// flexion des jambes (vitesse et recherche de vitesse, carving, dérapage, impulsion, amorti des réceptions
    /// et du relief), inclinaison et angulation dans les virages (côté pointes / côté talons), main qui frôle la
    /// neige en carving appuyé, contre-rotation du buste, regard qui anticipe, bras d'équilibre, mouvements en
    /// l'air (décollage, rotations groupées, grab), chute, et micro-mouvements pour que le rider ne soit jamais figé.
    /// Une couche de style (<see cref="RiderStyle"/>) ajoute des mouvements visuels : appuis sur le nez ou la queue,
    /// rebonds et coup d'œil en arrière en ligne droite, shifty, genoux groupés ou bras écartés pendant un saut sans
    /// figure, nez relevé à l'ollie, main posée aux grosses réceptions, célébration après une figure parfaite,
    /// charge sur les jambes en montant un tremplin, bras qui accompagnent les virages, vibrations à grande vitesse.
    ///
    /// Ce système restera utile avec des animations définitives (couche additive, IK des pieds sur la planche).
    /// </summary>
    /// <summary>
    /// Pose cible calculée à chaque frame, exprimée dans l'espace local de <see cref="RiderRig.bodyRoot"/>.
    /// Les segments provisoires l'utilisent directement ; un personnage humanoïde (Mixamo, modèle final)
    /// la reproduit avec ses propres os via <see cref="HumanoidRiderPose"/>.
    /// </summary>
    public struct RiderPoseTargets
    {
        /// <summary>Direction vers laquelle regarde la poitrine (horizontale).</summary>
        public Vector3 facing;
        /// <summary>Axe pointant vers le nez de la planche.</summary>
        public Vector3 frontAxis;
        public Vector3 hip;
        /// <summary>Direction bassin → épaules.</summary>
        public Vector3 spine;
        public Vector3 look;
        public Vector3 frontFoot, backFoot, kneeDir;
        public Vector3 frontHand, backHand, elbowDir;
        /// <summary>Rotation de la planche par rapport aux pieds (grabs « tweakés ») : les pieds la suivent.</summary>
        public Quaternion boardTweak;
        public bool valid;
    }

    [RequireComponent(typeof(RiderRig))]
    public sealed class RiderPoseAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        [Header("Flexion")]
        [SerializeField] private float standingHipHeight = 0.93f;
        [SerializeField] private float crouchDepth = 0.45f;
        [Tooltip("Flexion de base : genoux fléchis, posture athlétique.")]
        [SerializeField] private float baseCrouch = 0.32f;
        [SerializeField] private float carveCrouch = 0.3f;
        [SerializeField] private float grabCrouch = 0.85f;
        [Tooltip("Hauteur du bassin au-dessus de la planche pendant un grab (m) : genoux ramenés vers la poitrine.")]
        [SerializeField] private float grabHipHeight = 0.34f;
        [Tooltip("Flexion ajoutée à pleine vitesse (position de recherche de vitesse).")]
        [SerializeField] private float speedTuckCrouch = 0.22f;
        [Tooltip("Vitesses (km/h) entre lesquelles le rider se groupe progressivement.")]
        [SerializeField] private Vector2 tuckSpeedRange = new Vector2(45f, 95f);
        [Tooltip("Flexion ajoutée en dérapage (assis sur la carre).")]
        [SerializeField] private float skidCrouch = 0.15f;

        [Header("Amorti (ressort)")]
        [SerializeField] private float landingSpringStiffness = 180f;
        [SerializeField] private float landingSpringDamping = 16f;
        [SerializeField] private float landingCompressionPerImpact = 0.06f;
        [Tooltip("Absorption des bosses et des creux par les genoux (accélération verticale → compression).")]
        [SerializeField] private float terrainAbsorption = 1.4f;
        [Tooltip("Allègement (petite extension) au changement de carre.")]
        [SerializeField] private float edgeChangePop = 1f;

        [Header("Inclinaison")]
        [Tooltip("Part de l'inclinaison physique appliquée visuellement.")]
        [SerializeField] private float leanScale = 0.9f;
        [SerializeField] private float leanSmoothing = 12f;
        [SerializeField] private float airPitchScale = 0.45f;

        [Header("Buste et tête")]
        [SerializeField] private float shoulderOpenAngle = 28f;
        [SerializeField] private float counterRotation = 18f;
        [Tooltip("Déplacement du bassin vers l'intérieur du virage (m) à inclinaison maximale.")]
        [SerializeField] private float angulation = 0.09f;
        [Tooltip("Anticipation du regard dans les virages (secondes de rotation).")]
        [SerializeField] private float lookAhead = 0.3f;

        [Header("Freinage (planche en travers)")]
        [Tooltip("Rotation de la planche par rapport à la trajectoire pendant un freinage complet (°).")]
        [SerializeField] private float brakeYawAngle = 75f;
        [Tooltip("Bascule du corps vers l'amont, sur la carre côté talons (°).")]
        [SerializeField] private float brakeLeanBack = 16f;
        [SerializeField] private float brakeCrouch = 0.25f;

        [Header("Bras et vie")]
        [Tooltip("Main intérieure qui frôle la neige quand le carving est très appuyé.")]
        [SerializeField] private bool handDrag = true;
        [Tooltip("Amplitude des micro-mouvements (le rider n'est jamais figé). 0 = aucun.")]
        [Range(0f, 2f)] [SerializeField] private float liveliness = 1f;

        [Header("Style (mouvements visuels)")]
        [Tooltip("Mouvements de style purement visuels (la physique n'en sait rien) : appuis, rebonds, coup d'œil, " +
                 "shifty, main posée, célébration, charge avant un tremplin.")]
        [SerializeField] private bool styleMoves = true;
        [Tooltip("Inclinaison de la planche pendant un appui sur le nez ou la queue (°).")]
        [SerializeField] private float pressAngle = 9f;
        [Tooltip("Rotation de la planche sous le buste pendant un shifty (°).")]
        [SerializeField] private float shiftyAngle = 32f;
        [Tooltip("Nez relevé au décollage d'un ollie (°).")]
        [SerializeField] private float ollieTilt = 14f;
        [Tooltip("Vibrations du corps à grande vitesse (m). 0 = aucune.")]
        [SerializeField] private float speedChatter = 0.01f;

        [Header("Chute")]
        [Tooltip("Vitesse (m/s) au-delà de laquelle une chute à la réception fait culbuter le rider vers l'avant.")]
        [SerializeField] private float tumbleSpeed = 9f;
        [Tooltip("Durée de la culbute (s), avant de glisser sur le côté.")]
        [SerializeField] private float tumbleDuration = 0.8f;
        [Tooltip("Hauteur du rebond pendant la culbute (m).")]
        [SerializeField] private float tumbleBounce = 0.35f;

        private RiderRig _rig;
        private float _crouch;
        private float _landingOffset, _landingVelocity;
        private float _lean;
        private float _airPitch;
        private float _switchYaw;
        private float _crashBlend;
        private float _jumpPop;
        private float _grabBlend;
        private float _airBlend;
        private float _tuck, _skid, _drag, _idle, _brake, _brakeYaw;
        private float _takeoffArms, _landArms;
        private float _prevVy, _vertAccel;
        private bool _wasGrounded;
        private int _edge;
        private float _time;
        private RiderPoseTargets _targets;

        private GrabKind _grabKind = GrabKind.Indy;
        private Quaternion _boardTweak = Quaternion.identity;
        private Vector3 _boardRestPos, _leanRestPos;
        private Quaternion _boardRestRot = Quaternion.identity;
        private float _crashTime, _crashFall, _tumbleCurl;
        private int _tumble; // 1 = culbute vers l'avant, -1 = renvoyé en arrière (obstacle), 0 = chute sur le côté
        private Quaternion _crashStartTrick = Quaternion.identity;
        private float _wobble;

        /// <summary>Demi-longueur de la planche (m) : un appui la fait pivoter autour de l'extrémité restée sur la neige.</summary>
        private const float BoardHalfLength = 0.72f;
        private readonly RiderStyle _style = new RiderStyle();
        private Vector3 _boardTweakOffset;
        private float _shifty, _boardTilt, _olliePop;
        private float _press, _lookBack, _tuckKnees, _armsWide, _handTouch, _cheer, _preload, _chatter;

        /// <summary>Dernière pose calculée (espace local de BodyRoot).</summary>
        public RiderPoseTargets Targets => _targets;

        private void Awake()
        {
            _rig = GetComponent<RiderRig>();
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (_rig.board != null)
            {
                _boardRestPos = _rig.board.localPosition;
                _boardRestRot = _rig.board.localRotation;
            }
            if (_rig.leanRoot != null) _leanRestPos = _rig.leanRoot.localPosition;
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Landed += OnLanded;
            player.Jumped += OnJumped;
            player.Respawned += OnRespawned;
            player.Crashed += OnCrashed;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Landed -= OnLanded;
            player.Jumped -= OnJumped;
            player.Respawned -= OnRespawned;
            player.Crashed -= OnCrashed;
        }

        private void OnLanded(LandingResult r)
        {
            // L'impact comprime les jambes ; le ressort ramène ensuite la posture. Les bras s'écartent pour l'équilibre.
            _landingVelocity -= r.ImpactSpeed * landingCompressionPerImpact * 10f;
            if (r.Quality == LandingQuality.Sloppy)
            {
                _landingVelocity -= 1.2f;
                _wobble = 1f; // réception ratée : moulinets des bras et déséquilibre
            }
            _landArms = Mathf.Clamp01(0.35f + r.ImpactSpeed / 6f);
            _style.Landed(r);
        }

        private void OnCrashed(CrashReason reason)
        {
            _crashTime = 0f;
            _crashFall = 0f;
            _crashStartTrick = _rig.trickPivot != null ? _rig.trickPivot.localRotation : Quaternion.identity;
            // Obstacle : le choc renvoie le rider en arrière. Planche plantée à pleine vitesse : culbute vers l'avant.
            if (reason == CrashReason.Obstacle) _tumble = -1;
            else _tumble = player.Speed > tumbleSpeed ? 1 : 0;
            _style.Crashed();
        }

        private void OnJumped(JumpInfo info)
        {
            _jumpPop = info.IsOllie ? 1f : 0.5f;
            _takeoffArms = 1f;
            if (info.IsOllie) _olliePop = 1f; // la queue claque, le nez se lève
            _style.Jumped();
        }

        private void OnRespawned()
        {
            _crashBlend = 0f;
            _landingOffset = _landingVelocity = 0f;
            _takeoffArms = _landArms = 0f;
            _brake = _brakeYaw = 0f;
            _crashTime = _crashFall = _tumbleCurl = 0f;
            _tumble = 0;
            _wobble = 0f;
            _style.Reset();
            _shifty = _boardTilt = _olliePop = 0f;
        }

        /// <summary>Bruit doux dans [-1, 1] (micro-mouvements), propre à chaque canal.</summary>
        private float Noise(float frequency, float channel)
            => (Mathf.PerlinNoise(_time * frequency, channel * 7.31f) - 0.5f) * 2f;

        private static float Smooth01(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        private void LateUpdate()
        {
            if (player == null || player.Simulation == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _time += dt;

            var sim = player.Simulation;
            var input = player.LastInput;
            bool air = sim.Phase == RiderPhase.Airborne;
            bool crashed = sim.Phase == RiderPhase.Crashed;
            bool grounded = sim.Phase == RiderPhase.Grounded;
            float kmh = sim.Speed * 3.6f;

            // --- Relief : l'accélération verticale au sol (bosse, creux, rouleau) comprime ou détend les genoux.
            float vy = sim.Velocity.Y;
            float vertical = grounded && _wasGrounded ? Mathf.Clamp((vy - _prevVy) / dt, -30f, 30f) : 0f;
            _vertAccel = Mathf.Lerp(_vertAccel, vertical, 1f - Mathf.Exp(-20f * dt));
            _prevVy = vy;
            _wasGrounded = grounded;

            // --- Ressort d'amorti (réceptions, relief, changements de carre).
            float springForce = -landingSpringStiffness * _landingOffset - landingSpringDamping * _landingVelocity
                                - terrainAbsorption * _vertAccel;
            _landingVelocity += springForce * dt;
            _landingOffset += _landingVelocity * dt;
            _landingOffset = Mathf.Clamp(_landingOffset, -0.5f, 0.2f);

            _jumpPop = Mathf.MoveTowards(_jumpPop, 0f, dt * 4f);
            _takeoffArms = Mathf.MoveTowards(_takeoffArms, 0f, dt * 1.6f);
            _landArms = Mathf.MoveTowards(_landArms, 0f, dt * 2.2f);
            _grabBlend = Mathf.MoveTowards(_grabBlend, air && sim.Air.IsGrabbing ? 1f : 0f, dt * 9f);
            if (sim.Air.CurrentGrab != GrabKind.None) _grabKind = sim.Air.CurrentGrab; // gardé pendant le relâchement
            _wobble = Mathf.MoveTowards(_wobble, 0f, dt * 1.4f);
            if (crashed) _crashTime += dt;
            _crashBlend = Mathf.MoveTowards(_crashBlend, crashed ? 1f : 0f, dt * (crashed ? 3f : 6f));
            _airBlend = Mathf.MoveTowards(_airBlend, air ? 1f : 0f, dt * 6f);

            // --- Style : mouvements visuels cadencés par RiderStyle. Toute commande du joueur les relâche aussitôt.
            bool tricking = air && (sim.Air.IsGrabbing || Mathf.Abs(sim.Air.SpinRate) > 45f || Mathf.Abs(sim.Air.FlipRate) > 45f
                                    || input.Grab || Mathf.Abs(input.Spin) > 0.1f || Mathf.Abs(input.Flip) > 0.1f);
            _style.Step(new RiderStyleInput
            {
                Phase = sim.Phase, Speed = sim.Speed, Steer = input.Steer, Carve = sim.CarveIntensity,
                Skid = sim.SkidIntensity, Brake = sim.BrakeIntensity, VerticalSpeed = vy, Tricking = tricking,
            }, dt);
            float sw = styleMoves ? 1f : 0f;
            float glideW = _style.GlideWeight * sw * (1f - 0.7f * _tuck);
            _press = _style.Glide == GlideStyle.NosePress ? glideW : (_style.Glide == GlideStyle.TailPress ? -glideW : 0f);
            float bouncePulse = Mathf.Sin(2f * Mathf.PI * _style.GlideProgress);
            float bounce = _style.Glide == GlideStyle.Bounce ? glideW * bouncePulse * bouncePulse : 0f; // deux rebonds
            _lookBack = _style.Glide == GlideStyle.LookBack ? glideW : 0f;
            float airStyle = _style.AirWeight * sw;
            _tuckKnees = _style.Air == AirStyle.TuckKnees ? airStyle : 0f;
            _armsWide = _style.Air == AirStyle.ArmsWide ? airStyle : 0f;
            float shiftyTarget = _style.Air == AirStyle.Shifty ? airStyle * _style.AirSide * shiftyAngle : 0f;
            _shifty = Mathf.Lerp(_shifty, crashed ? 0f : shiftyTarget, 1f - Mathf.Exp(-18f * dt));
            _handTouch = _style.HandTouch * sw;
            _cheer = _style.CheerWeight * sw;
            _preload = _style.Preload * sw;
            _olliePop = Mathf.MoveTowards(_olliePop, 0f, dt * 3.5f);
            _chatter = grounded ? speedChatter * Smooth01(14f, 24f, sim.Speed) : 0f;

            // --- Inclinaison (avant la flexion : le côté du virage change la posture).
            float targetLean = crashed ? 0f : sim.LeanAngle * Mathf.Rad2Deg * leanScale;
            _lean = Mathf.Lerp(_lean, targetLean, 1f - Mathf.Exp(-leanSmoothing * dt));
            float maxLean = Mathf.Max(1f, sim.Config.MaxLeanAngle * leanScale);
            float leanNorm = Mathf.Clamp(_lean / maxLean, -1f, 1f);
            // > 0 : virage côté pointes (toeside), < 0 : côté talons (heelside), quel que soit le sens de glisse.
            float toeside = leanNorm * Mathf.Cos(_switchYaw * Mathf.Deg2Rad) * _rig.FacingSign;

            // Changement de carre : petit allègement au passage à plat, puis on s'enfonce dans le nouveau virage.
            if (grounded)
            {
                if (_edge != 0 && leanNorm * _edge < 0f) { _landingVelocity += edgeChangePop; _edge = 0; }
                if (Mathf.Abs(leanNorm) > 0.3f) _edge = leanNorm > 0f ? 1 : -1;
            }
            else _edge = 0;

            // --- États continus : vitesse (recherche de vitesse), dérapage, main au sol, arrêt.
            float tuck = grounded ? Smooth01(tuckSpeedRange.x, tuckSpeedRange.y, kmh) * (1f - 0.6f * sim.CarveIntensity) : 0f;
            _tuck = Mathf.Lerp(_tuck, tuck, 1f - Mathf.Exp(-3f * dt));
            _skid = Mathf.Lerp(_skid, grounded ? sim.SkidIntensity : 0f, 1f - Mathf.Exp(-8f * dt));
            _brake = Mathf.Lerp(_brake, grounded ? sim.BrakeIntensity : 0f, 1f - Mathf.Exp(-10f * dt));
            float drag = handDrag && grounded
                ? Smooth01(0.5f, 0.9f, sim.CarveIntensity) * Smooth01(0.45f, 0.8f, Mathf.Abs(leanNorm)) * (1f - 0.7f * _tuck) * (1f - _skid)
                : 0f;
            _drag = Mathf.Lerp(_drag, drag, 1f - Mathf.Exp(-6f * dt));
            _idle = Mathf.Lerp(_idle, grounded ? 1f - Smooth01(1f, 4f, sim.Speed) : 0f, 1f - Mathf.Exp(-4f * dt));

            // --- Flexion cible.
            float live = liveliness;
            float targetCrouch = baseCrouch + carveCrouch * sim.CarveIntensity + speedTuckCrouch * _tuck + skidCrouch * _skid
                                 + 0.08f * Mathf.Max(0f, -toeside)            // côté talons : on s'assoit davantage
                                 + 0.18f * _drag                              // main au sol : on descend vers la neige
                                 + brakeCrouch * _brake;                      // freinage : on s'assoit sur la carre
            targetCrouch = Mathf.Lerp(targetCrouch, baseCrouch * 0.7f, _idle);  // à l'arrêt : posture relâchée
            targetCrouch += live * (0.03f * Mathf.Sin(_time * 1.7f) * (1f - _tuck) + 0.035f * Noise(0.5f, 1f));
            // Style : appui, rebonds, charge avant le tremplin, main posée à la réception.
            targetCrouch += 0.1f * Mathf.Abs(_press) + 0.24f * bounce + 0.26f * _preload + 0.22f * _handTouch;
            if (air)
            {
                // Jambes repliées en montée, dépliées à l'approche du sol ; groupé pendant les rotations.
                float rising = Mathf.Clamp01(sim.Velocity.Y / 6f);
                targetCrouch = Mathf.Lerp(0.2f, 0.55f, rising);
                float spinning = Mathf.Clamp01(Mathf.Abs(sim.Air.SpinRate) / 540f);
                float flipping = Mathf.Clamp01(Mathf.Abs(sim.Air.FlipRate) / 360f);
                targetCrouch = Mathf.Lerp(targetCrouch, 0.78f, Mathf.Max(spinning * 0.5f, flipping));
                targetCrouch = Mathf.Lerp(targetCrouch, 0.88f, _tuckKnees);
                targetCrouch = Mathf.Lerp(targetCrouch, grabCrouch, _grabBlend);
            }
            targetCrouch -= _jumpPop * 0.3f;
            if (crashed)
            {
                // Groupé pendant la culbute, jambes à demi pliées une fois couché.
                targetCrouch = Mathf.Lerp(0.45f, 0.95f, _tumbleCurl);
            }
            _crouch = Mathf.Lerp(_crouch, Mathf.Clamp(targetCrouch, 0f, 0.95f), 1f - Mathf.Exp(-10f * dt));

            // --- Tangage en vol.
            float targetPitch = 0f;
            if (air)
            {
                var v = player.Velocity;
                float horizontal = new Vector2(v.x, v.z).magnitude;
                targetPitch = -Mathf.Atan2(v.y, Mathf.Max(1f, horizontal)) * Mathf.Rad2Deg * airPitchScale;
            }
            _airPitch = Mathf.Lerp(_airPitch, targetPitch, 1f - Mathf.Exp(-8f * dt));

            // --- Chute : culbute éventuelle, puis le rider bascule sur le côté et glisse.
            Quaternion crashTrick = Quaternion.identity;
            float crashLift = 0f;
            if (crashed)
            {
                float t = _crashTime;
                // L'orientation du vol (réception ratée en pleine rotation) se résorbe vite.
                Quaternion start = Quaternion.Slerp(_crashStartTrick, Quaternion.identity, Smooth01(0f, 0.25f, t));
                float fallStart = 0f;
                if (_tumble > 0)
                {
                    float u = Mathf.Clamp01((t - 0.05f) / Mathf.Max(0.2f, tumbleDuration));
                    float eased = u * u * (3f - 2f * u);
                    crashTrick = Quaternion.AngleAxis(360f * eased, Vector3.right); // vers l'avant, comme un frontflip
                    crashLift = tumbleBounce * Mathf.Sin(Mathf.PI * u);
                    _tumbleCurl = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 1.15f));
                    fallStart = tumbleDuration * 0.75f;
                }
                else if (_tumble < 0)
                {
                    float back = Smooth01(0f, 0.3f, t) * (1f - Smooth01(0.45f, 1.1f, t));
                    crashTrick = Quaternion.AngleAxis(-40f * back, Vector3.right);
                    _tumbleCurl = 0.5f * back;
                    fallStart = 0.2f;
                }
                else _tumbleCurl = 0f;
                crashTrick = start * crashTrick;
                _crashFall = Smooth01(fallStart, fallStart + 0.4f, t);
            }
            else
            {
                _crashFall = Mathf.MoveTowards(_crashFall, 0f, dt * 6f);
                _tumbleCurl = 0f;
            }
            float crashRoll = _crashFall * 80f * _rig.FacingSign;
            // Réception ratée : déséquilibre de côté qui s'amortit.
            float wobbleRoll = 12f * _wobble * Mathf.Sin(_time * 11f);
            // Main posée : le corps bascule vers la main (talons : en arrière, pointes : en avant).
            float faceX = _rig.FacingSign * Mathf.Cos(_switchYaw * Mathf.Deg2Rad);
            float touchRoll = -_style.HandTouchSide * faceX * 14f * _handTouch;
            // Grande vitesse : la neige fait vibrer la planche.
            float chatterRoll = _chatter * 60f * Noise(7f, 14f);
            // Freinage : la planche se met en travers sur sa carre côté talons, le rider bascule vers l'amont.
            _rig.leanRoot.localRotation = Quaternion.Euler(_airPitch - brakeLeanBack * _brake, 0f,
                                                           -_lean * (1f - 0.7f * _brake) + crashRoll + wobbleRoll
                                                           + touchRoll + chatterRoll);
            _rig.leanRoot.localPosition = _leanRestPos + Vector3.up * crashLift;

            // --- Spins et flips.
            Quaternion trick = Quaternion.identity;
            if (air)
            {
                trick = Quaternion.AngleAxis(sim.Air.SpinAngle, Vector3.up) * Quaternion.AngleAxis(-sim.Air.FlipAngle, Vector3.right);
            }
            if (crashed) _rig.trickPivot.localRotation = crashTrick;
            else _rig.trickPivot.localRotation = air ? trick : Quaternion.Slerp(_rig.trickPivot.localRotation, Quaternion.identity, 1f - Mathf.Exp(-25f * dt));

            // --- Grab « tweaké » : la planche tourne sous les pieds (nez ou queue relevés, Method de côté).
            float fs = _rig.FacingSign;
            Quaternion tweakTarget;
            switch (_grabKind)
            {
                case GrabKind.Mute: tweakTarget = Quaternion.AngleAxis(fs * 15f, Vector3.forward) * Quaternion.AngleAxis(-6f, Vector3.right); break;
                case GrabKind.Method: tweakTarget = Quaternion.AngleAxis(-fs * 45f, Vector3.forward) * Quaternion.AngleAxis(10f, Vector3.right); break;
                case GrabKind.Nose: tweakTarget = Quaternion.AngleAxis(-24f, Vector3.right); break;
                case GrabKind.Tail: tweakTarget = Quaternion.AngleAxis(24f, Vector3.right); break;
                default: tweakTarget = Quaternion.AngleAxis(fs * 15f, Vector3.forward) * Quaternion.AngleAxis(-8f, Vector3.right); break;
            }
            Quaternion boardRot = Quaternion.Slerp(Quaternion.identity, tweakTarget, crashed ? 0f : _grabBlend);
            Vector3 center = BoardPivot;
            Vector3 boardOffset = center - boardRot * center;
            // Appui sur le nez (+) ou la queue (-), nez relevé à l'ollie : la planche pivote autour de l'extrémité
            // qui reste sur la neige.
            float ollie = _olliePop > 0f ? Mathf.Sin(Mathf.PI * (1f - _olliePop)) : 0f;
            float tiltTarget = crashed ? 0f : pressAngle * _press - ollieTilt * ollie;
            _boardTilt = Mathf.Lerp(_boardTilt, tiltTarget, 1f - Mathf.Exp(-20f * dt));
            if (Mathf.Abs(_boardTilt) > 0.01f)
            {
                Vector3 contact = new Vector3(0f, 0f, _boardTilt > 0f ? BoardHalfLength : -BoardHalfLength);
                Quaternion tilt = Quaternion.AngleAxis(_boardTilt, Vector3.right);
                boardOffset = tilt * boardOffset + (contact - tilt * contact);
                boardRot = tilt * boardRot;
            }
            _boardTweak = boardRot;
            _boardTweakOffset = boardOffset;
            if (_rig.board != null)
            {
                _rig.board.localRotation = _boardTweak * _boardRestRot;
                _rig.board.localPosition = _boardTweak * _boardRestPos + _boardTweakOffset;
            }

            // --- Switch.
            float targetSwitch = sim.IsSwitch ? 180f : 0f;
            _switchYaw = Mathf.MoveTowardsAngle(_switchYaw, targetSwitch, 1440f * dt);
            // Freinage : poitrine tournée vers l'aval (quel que soit le sens de glisse).
            _brakeYaw = -brakeYawAngle * _brake * _rig.FacingSign * Mathf.Cos(_switchYaw * Mathf.Deg2Rad);
            // Shifty : la planche (et les jambes) pivotent sous le buste, qui reste presque face à la pente.
            _rig.bodyRoot.localRotation = Quaternion.Euler(0f, _switchYaw + _brakeYaw + _shifty, 0f);

            PoseBody(sim, input, air, toeside, leanNorm);
        }

        /// <summary>Place les segments du corps (espace local de BodyRoot) avec une IK à deux os.</summary>
        private void PoseBody(SnowboardPhysics sim, RiderInput input, bool air, float toeside, float leanNorm)
        {
            var r = _rig;
            float f = r.FacingSign;
            float steer = air ? 0f : input.Steer;
            float live = liveliness * (1f + _idle);
            // Sens de glisse dans l'espace de BodyRoot : +1 nez devant, -1 en switch (continu pendant le demi-tour).
            float switchRad = _switchYaw * Mathf.Deg2Rad;
            float travel = Mathf.Cos(switchRad);
            // Trajectoire réelle (planche éventuellement en travers au freinage), pour le regard.
            float pathRad = (_switchYaw + _brakeYaw + _shifty) * Mathf.Deg2Rad;
            Vector3 travelDir = new Vector3(-Mathf.Sin(pathRad), 0f, Mathf.Cos(pathRad));

            // Le buste s'ouvre vers l'avant (sens de glisse) et contre-tourne légèrement dans les virages.
            // Coup d'œil en arrière : le buste tourne vers l'arrière (la tête fait le reste).
            float open = (shoulderOpenAngle + steer * counterRotation * f * travel + 4f * live * Noise(0.35f, 2f)
                          - 40f * _lookBack) * Mathf.Deg2Rad;
            Vector3 facing = new Vector3(f * Mathf.Cos(open), 0f, travel * Mathf.Sin(open)).normalized;
            // Shifty : le buste reste presque face à la pente pendant que la planche pivote.
            if (Mathf.Abs(_shifty) > 0.01f) facing = Quaternion.AngleAxis(-0.8f * _shifty, Vector3.up) * facing;
            Vector3 frontAxis = Vector3.Cross(facing, Vector3.up) * f; // pointe vers le nez de la planche
            float g = _grabBlend;
            if (g > 0.001f)
            {
                // Le buste se tourne vers la partie de la planche attrapée.
                float twist = _grabKind == GrabKind.Tail ? -35f : (_grabKind == GrabKind.Nose ? 20f : (_grabKind == GrabKind.Method ? -10f : 0f));
                float a = twist * g * Mathf.Deg2Rad;
                facing = (facing * Mathf.Cos(a) + frontAxis * Mathf.Sin(a)).normalized;
                frontAxis = Vector3.Cross(facing, Vector3.up) * f;
            }

            // Bassin : plus bas quand on fléchit, en arrière quand on s'assoit, vers l'intérieur du virage (angulation),
            // un peu vers l'avant à grande vitesse, et jamais tout à fait immobile.
            float hipHeight = standingHipHeight - _crouch * crouchDepth + _landingOffset;
            hipHeight = Mathf.Max(0.42f, hipHeight);
            // Grab : genoux ramenés vers la poitrine (accroupi profond), la main peut atteindre la planche.
            hipHeight = Mathf.Lerp(hipHeight, 0.46f, _tuckKnees);              // genoux groupés (style en l'air)
            hipHeight = Mathf.Lerp(hipHeight, grabHipHeight, g);
            hipHeight += _chatter * Noise(9f, 13f);                               // vibrations à grande vitesse
            float hipSide = 0.04f - _crouch * 0.06f + angulation * toeside + 0.015f * live * Noise(0.45f, 3f);
            float hipFore = travel * 0.03f * _tuck + 0.02f * live * Noise(0.3f, 4f);
            // Nose / Tail grab : le bassin glisse vers l'extrémité attrapée.
            hipFore += g * (_grabKind == GrabKind.Nose ? 0.12f : (_grabKind == GrabKind.Tail ? -0.1f : 0f));
            // Appui : le bassin passe au-dessus du pied avant (nez) ou arrière (queue).
            hipFore += 0.13f * _press;
            Vector3 hip = new Vector3(f * hipSide, hipHeight, hipFore);

            // Buste : penché quand on fléchit et en recherche de vitesse ; droit en virage côté pointes,
            // poitrine vers l'avant côté talons pour contrebalancer l'assise.
            float bendDeg = Mathf.Lerp(8f, 34f, _crouch) + 12f * _tuck
                            - 8f * Mathf.Max(0f, toeside) + 10f * Mathf.Max(0f, -toeside) + 3f * live * Noise(0.4f, 5f)
                            + (toeside > 0f ? 14f * _drag : 0f);
            float bend = bendDeg * Mathf.Deg2Rad;
            Vector3 spine = (Vector3.up * Mathf.Cos(bend) + facing * Mathf.Sin(bend)).normalized;
            if (Mathf.Abs(_press) > 0.001f)
            {
                // Appui : le buste se penche vers l'extrémité appuyée.
                Vector3 towardEnd = new Vector3(0f, 0f, Mathf.Sign(_press));
                Vector3 pressSpine = (Vector3.up * 0.94f + towardEnd * 0.34f + facing * 0.15f).normalized;
                spine = Vector3.Slerp(spine, pressSpine, Mathf.Abs(_press) * 0.6f).normalized;
            }
            if (g > 0.001f)
            {
                // Grab : buste penché vers la main qui attrape (nez, queue, carre), cambré en Method.
                Vector3 toward; float grabBend;
                switch (_grabKind)
                {
                    case GrabKind.Nose: toward = (Vector3.forward * 0.85f + facing * 0.4f).normalized; grabBend = 58f; break;
                    case GrabKind.Tail: toward = (Vector3.back * 0.7f + facing * 0.5f).normalized; grabBend = 45f; break;
                    case GrabKind.Method: toward = -facing; grabBend = 30f; break;
                    default: toward = facing; grabBend = 55f; break;
                }
                float gb = grabBend * Mathf.Deg2Rad;
                Vector3 grabSpine = (Vector3.up * Mathf.Cos(gb) + toward * Mathf.Sin(gb)).normalized;
                spine = Vector3.Slerp(spine, grabSpine, g).normalized;
            }
            Vector3 chest = hip + spine * r.torsoLength;

            SetOrientedSegment(r.hips, hip, facing, Vector3.up);
            r.torso.localPosition = hip + spine * (r.torsoLength * 0.5f);
            r.torso.localRotation = Quaternion.LookRotation(Vector3.Cross(facing, spine), spine);

            // Tête : regarde dans le sens de glisse, anticipe le virage, cherche la réception en descente de saut.
            float yawAhead = Mathf.Clamp(sim.YawRate * Mathf.Rad2Deg * lookAhead, -30f, 30f) + 6f * live * Noise(0.25f, 6f);
            Vector3 lookTravel = Quaternion.Euler(0f, yawAhead, 0f) * travelDir;
            Vector3 look = Vector3.Slerp(facing, lookTravel, 0.75f).normalized;
            if (air) look = (look + Vector3.down * (0.6f * Mathf.Clamp01(-sim.Velocity.Y / 10f))).normalized;
            if (_lookBack > 0.001f)
            {
                // Coup d'œil en arrière, par-dessus l'épaule (vers la caméra).
                Vector3 back = (-travelDir * 0.8f + facing * 0.45f + Vector3.up * 0.08f).normalized;
                look = Vector3.Slerp(look, back, _lookBack * 0.9f).normalized;
            }
            if (_style.Cheer == Cheer.ArmsUp) look = (look + Vector3.up * (0.35f * _cheer)).normalized;
            r.head.localPosition = chest + spine * 0.2f;
            r.head.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(0f, -90f, 0f);

            // Jambes.
            Vector3 frontFoot = BoardPoint(new Vector3(0f, r.boardThickness + 0.05f, r.footOffset));
            Vector3 backFoot = BoardPoint(new Vector3(0f, r.boardThickness + 0.05f, -r.footOffset));
            Vector3 frontHip = hip + frontAxis * 0.1f;
            Vector3 backHip = hip - frontAxis * 0.1f;
            Vector3 kneeDir = (facing + Vector3.forward * 0.15f).normalized;
            PlaceTwoBone(r.frontShin, r.frontThigh, frontFoot, frontHip, r.shinLength, r.thighLength, kneeDir, r.limbRadius);
            PlaceTwoBone(r.backShin, r.backThigh, backFoot, backHip, r.shinLength, r.thighLength, kneeDir, r.limbRadius);

            // --- Bras : main "avant" = côté du sens de glisse (nez, ou queue en switch).
            bool noseLeads = travel >= 0f;
            Vector3 lead = noseLeads ? frontAxis : -frontAxis;
            Vector3 up = Vector3.up;
            Vector3 noseShoulder = chest - spine * 0.06f + frontAxis * r.shoulderHalfWidth;
            Vector3 tailShoulder = chest - spine * 0.06f - frontAxis * r.shoulderHalfWidth;
            Vector3 leadShoulder = noseLeads ? noseShoulder : tailShoulder;
            Vector3 trailShoulder = noseLeads ? tailShoulder : noseShoulder;

            // Posture de glisse : bras d'équilibre, plus hauts quand on tourne, mains vers l'avant côté talons.
            float lift = Mathf.Abs(steer) * 0.18f;
            float heel = Mathf.Max(0f, -toeside);
            Vector3 leadHand = leadShoulder + lead * 0.36f + up * (-0.26f + lift) + facing * (0.14f + 0.12f * heel);
            Vector3 trailHand = trailShoulder - lead * 0.26f + up * (-0.32f + lift) + facing * (0.02f + 0.1f * heel);
            // Les bras accompagnent le virage : côté pointes, ils « conduisent » devant soi vers la neige ;
            // côté talons, le bras arrière s'ouvre vers l'arrière et le bras avant se lève pour l'équilibre.
            float toeT = Mathf.Max(0f, toeside) * (1f - _tuck);
            float heelT = heel * (1f - _tuck);
            leadHand += facing * (0.1f * toeT) + lead * (0.06f * toeT) - up * (0.06f * toeT);
            trailHand += facing * (0.12f * toeT) - up * (0.03f * toeT);
            leadHand += up * (0.1f * heelT) + lead * (0.06f * heelT);
            trailHand += -facing * (0.12f * heelT) - lead * (0.06f * heelT) - up * (0.05f * heelT);
            // Montée d'un tremplin : bras en arrière, prêts à lancer le saut.
            if (_preload > 0.001f)
            {
                leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.2f - facing * 0.05f - up * 0.38f, _preload * 0.7f);
                trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.35f - facing * 0.1f - up * 0.3f, _preload * 0.7f);
            }

            // Recherche de vitesse : mains devant les genoux.
            leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.15f + up * -0.42f + facing * 0.25f, _tuck);
            trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.05f + up * -0.45f + facing * 0.18f, _tuck);

            // Dérapage : bras écartés.
            leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.45f + up * -0.05f + facing * 0.05f, 0.8f * _skid);
            trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.42f + up * -0.05f - facing * 0.05f, 0.8f * _skid);

            // Carving très appuyé : la main intérieure frôle la neige (devant les pointes, ou derrière les talons),
            // l'autre bras se lève pour l'équilibre. La neige "monte" côté intérieur quand le corps est incliné.
            if (_drag > 0.001f)
            {
                float side = toeside >= 0f ? 1f : -1f;
                float d = side > 0f ? 0.4f : 0.3f;
                float snowY = d * Mathf.Tan(Mathf.Min(60f, Mathf.Abs(_lean)) * Mathf.Deg2Rad);
                Vector3 touch = new Vector3(0f, Mathf.Clamp(snowY + 0.05f, 0.12f, 0.8f), 0f) + facing * (d * side)
                                + lead * (side > 0f ? 0.15f : -0.1f);
                Vector3 balance = (side > 0f ? trailShoulder - lead * 0.3f : leadShoulder + lead * 0.3f) + up * 0.18f - facing * (0.15f * side);
                if (side > 0f)
                {
                    leadHand = Vector3.Lerp(leadHand, touch, _drag);
                    trailHand = Vector3.Lerp(trailHand, balance, _drag * 0.8f);
                }
                else
                {
                    trailHand = Vector3.Lerp(trailHand, touch, _drag);
                    leadHand = Vector3.Lerp(leadHand, balance, _drag * 0.8f);
                }
            }

            // Réception : bras écartés et bas, le temps de retrouver l'équilibre.
            leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.45f + up * -0.15f + facing * 0.2f, _landArms);
            trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.45f + up * -0.15f + facing * 0.05f, _landArms);

            // Réception ratée : moulinets des bras pour rattraper l'équilibre.
            if (_wobble > 0.001f)
            {
                float w = _wobble * _wobble;
                leadHand += (up * Mathf.Sin(_time * 13f) * 0.3f + lead * Mathf.Cos(_time * 13f) * 0.12f) * w;
                trailHand += (up * Mathf.Sin(_time * 13f + Mathf.PI) * 0.3f - lead * Mathf.Cos(_time * 13f + 1f) * 0.12f) * w;
            }

            // À l'arrêt : bras relâchés.
            leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.12f + up * -0.48f + facing * 0.08f, _idle);
            trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.1f + up * -0.5f + facing * 0.03f, _idle);

            // Grosse réception : la main arrière se pose sur la neige (derrière soi, ou devant), l'autre bras s'ouvre.
            if (_handTouch > 0.001f)
            {
                float side = _style.HandTouchSide;
                Vector3 snow = hip + facing * (0.42f * side) - lead * 0.12f;
                snow.y = 0.12f;
                trailHand = Vector3.Lerp(trailHand, snow, _handTouch);
                leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.4f + up * 0.12f - facing * (0.1f * side), _handTouch * 0.8f);
            }

            // Célébration après une figure parfaite : poing levé, bras en V ou bras tendu vers la suite de la piste.
            if (_cheer > 0.001f)
            {
                float t = Mathf.Max(0f, _style.CheerTime);
                switch (_style.Cheer)
                {
                    case Cheer.FistPump:
                        float pump = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 1.8f)); // deux coups vers le ciel
                        trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.05f + facing * 0.12f + up * (0.28f + 0.2f * pump), _cheer);
                        break;
                    case Cheer.ArmsUp:
                        leadHand = Vector3.Lerp(leadHand, leadShoulder + lead * 0.22f + up * 0.5f + facing * 0.05f, _cheer);
                        trailHand = Vector3.Lerp(trailHand, trailShoulder - lead * 0.22f + up * 0.5f + facing * 0.05f, _cheer);
                        break;
                    case Cheer.Point:
                        leadHand = Vector3.Lerp(leadHand, leadShoulder + travelDir * 0.5f + up * 0.14f + facing * 0.08f, _cheer);
                        break;
                }
            }

            // En l'air : bras levés au décollage, ramenés contre le corps pour tourner, vers les genoux en flip.
            if (_airBlend > 0.001f)
            {
                float spinning = Mathf.Clamp01(Mathf.Abs(sim.Air.SpinRate) / 540f);
                float flipping = Mathf.Clamp01(Mathf.Abs(sim.Air.FlipRate) / 360f);
                Vector3 airLead = leadShoulder + lead * 0.35f + up * (-0.1f + 0.25f * _takeoffArms) + facing * 0.12f;
                Vector3 airTrail = trailShoulder - lead * 0.32f + up * (-0.15f + 0.2f * _takeoffArms);
                // Style sans figure : bras grands ouverts, ou mains vers les genoux groupés.
                airLead = Vector3.Lerp(airLead, leadShoulder + lead * 0.5f + up * 0.06f + facing * 0.06f, _armsWide);
                airTrail = Vector3.Lerp(airTrail, trailShoulder - lead * 0.5f + up * 0.04f - facing * 0.02f, _armsWide);
                airLead = Vector3.Lerp(airLead, hip + facing * 0.32f + up * 0.16f + lead * 0.14f, _tuckKnees * 0.8f);
                airTrail = Vector3.Lerp(airTrail, hip + facing * 0.3f + up * 0.14f - lead * 0.14f, _tuckKnees * 0.8f);
                airLead = Vector3.Lerp(airLead, chest + facing * 0.28f + lead * 0.08f - up * 0.12f, spinning * 0.7f);
                airTrail = Vector3.Lerp(airTrail, chest + facing * 0.25f - lead * 0.08f - up * 0.08f, spinning * 0.7f);
                airLead = Vector3.Lerp(airLead, hip + facing * 0.3f + up * 0.12f + lead * 0.12f, flipping);
                airTrail = Vector3.Lerp(airTrail, hip + facing * 0.3f + up * 0.1f - lead * 0.12f, flipping);
                leadHand = Vector3.Lerp(leadHand, airLead, _airBlend);
                trailHand = Vector3.Lerp(trailHand, airTrail, _airBlend);
            }

            // Micro-mouvements des mains.
            leadHand += new Vector3(Noise(0.7f, 7f), Noise(0.6f, 8f), Noise(0.5f, 9f)) * (0.035f * live);
            trailHand += new Vector3(Noise(0.7f, 10f), Noise(0.6f, 11f), Noise(0.5f, 12f)) * (0.035f * live);

            Vector3 frontHandTarget = noseLeads ? leadHand : trailHand;
            Vector3 backHandTarget = noseLeads ? trailHand : leadHand;
            Vector3 frontShoulder = noseShoulder;
            Vector3 backShoulder = tailShoulder;

            if (Mathf.Abs(_press) > 0.001f)
            {
                // Appui : la main du côté appuyé descend vers la planche, l'autre bras se lève pour l'équilibre.
                float pw = Mathf.Abs(_press);
                if (_press > 0f)
                {
                    frontHandTarget = Vector3.Lerp(frontHandTarget, hip + frontAxis * 0.42f + facing * 0.12f + Vector3.up * 0.05f, pw * 0.8f);
                    backHandTarget = Vector3.Lerp(backHandTarget, backShoulder - frontAxis * 0.32f + Vector3.up * 0.2f, pw * 0.8f);
                }
                else
                {
                    backHandTarget = Vector3.Lerp(backHandTarget, hip - frontAxis * 0.4f + facing * 0.1f + Vector3.up * 0.05f, pw * 0.8f);
                    frontHandTarget = Vector3.Lerp(frontHandTarget, frontShoulder + frontAxis * 0.34f + Vector3.up * 0.18f, pw * 0.8f);
                }
            }

            if (g > 0f)
            {
                // La main va chercher la planche (carre côté pointes ou talons, nez, queue) ; l'autre bras fait le style.
                float top = r.boardThickness + 0.03f;
                float edge = 0.135f + 0.03f;
                Vector3 frontFree = frontShoulder + frontAxis * 0.3f + Vector3.up * 0.25f;
                Vector3 backFree = backShoulder - frontAxis * 0.3f + Vector3.up * 0.28f;
                switch (_grabKind)
                {
                    case GrabKind.Mute:
                        frontHandTarget = Vector3.Lerp(frontHandTarget, BoardPoint(new Vector3(f * edge, top, 0.06f)), g);
                        backHandTarget = Vector3.Lerp(backHandTarget, backFree, g);
                        break;
                    case GrabKind.Method:
                        frontHandTarget = Vector3.Lerp(frontHandTarget, BoardPoint(new Vector3(-f * edge, top, 0.1f)), g);
                        backHandTarget = Vector3.Lerp(backHandTarget, backShoulder - frontAxis * 0.2f + Vector3.up * 0.42f - facing * 0.05f, g);
                        break;
                    case GrabKind.Nose:
                        frontHandTarget = Vector3.Lerp(frontHandTarget, BoardPoint(new Vector3(0f, top, 0.66f)), g);
                        backHandTarget = Vector3.Lerp(backHandTarget, backFree, g);
                        break;
                    case GrabKind.Tail:
                        backHandTarget = Vector3.Lerp(backHandTarget, BoardPoint(new Vector3(0f, top, -0.66f)), g);
                        frontHandTarget = Vector3.Lerp(frontHandTarget, frontFree, g);
                        break;
                    default: // Indy
                        backHandTarget = Vector3.Lerp(backHandTarget, BoardPoint(new Vector3(f * edge, top, -0.06f)), g);
                        frontHandTarget = Vector3.Lerp(frontHandTarget, frontFree, g);
                        break;
                }
            }
            if (_crashBlend > 0f)
            {
                // Bras en protection puis étendus sur la neige ; groupés (mains vers les genoux) pendant la culbute.
                frontHandTarget = Vector3.Lerp(frontHandTarget, frontShoulder + Vector3.up * 0.45f + frontAxis * 0.1f, _crashBlend);
                backHandTarget = Vector3.Lerp(backHandTarget, backShoulder + Vector3.up * 0.45f - frontAxis * 0.1f, _crashBlend);
                if (_tumbleCurl > 0.001f)
                {
                    frontHandTarget = Vector3.Lerp(frontHandTarget, hip + facing * 0.32f + Vector3.up * 0.08f + frontAxis * 0.12f, _tumbleCurl);
                    backHandTarget = Vector3.Lerp(backHandTarget, hip + facing * 0.3f + Vector3.up * 0.06f - frontAxis * 0.12f, _tumbleCurl);
                }
            }

            Vector3 elbowDir = (-Vector3.up - facing * 0.4f).normalized;
            PlaceTwoBone(r.frontUpperArm, r.frontForearm, frontShoulder, frontHandTarget, r.upperArmLength, r.forearmLength, elbowDir, r.armRadius, rootIsProximal: true);
            PlaceTwoBone(r.backUpperArm, r.backForearm, backShoulder, backHandTarget, r.upperArmLength, r.forearmLength, elbowDir, r.armRadius, rootIsProximal: true);
            _targets = new RiderPoseTargets
            {
                facing = facing, frontAxis = frontAxis, hip = hip, spine = spine, look = look,
                frontFoot = frontFoot, backFoot = backFoot, kneeDir = kneeDir,
                frontHand = frontHandTarget, backHand = backHandTarget, elbowDir = elbowDir,
                boardTweak = _boardTweak, valid = true,
            };
            if (r.frontHand != null) r.frontHand.localPosition = ClampReach(frontShoulder, frontHandTarget, r.upperArmLength + r.forearmLength);
            if (r.backHand != null) r.backHand.localPosition = ClampReach(backShoulder, backHandTarget, r.upperArmLength + r.forearmLength);
        }

        /// <summary>Centre de rotation de la planche pour les grabs tweakés (milieu de la planche).</summary>
        private Vector3 BoardPivot => new Vector3(0f, _rig.boardThickness * 0.5f, 0f);

        /// <summary>Point de la planche (espace de BodyRoot) après le tweak d'un grab, un appui ou l'ollie.</summary>
        private Vector3 BoardPoint(Vector3 p) => _boardTweak * p + _boardTweakOffset;

        private static Vector3 ClampReach(Vector3 root, Vector3 target, float reach)
        {
            Vector3 d = target - root;
            return d.magnitude > reach * 0.999f ? root + d.normalized * reach * 0.999f : target;
        }

        private static void SetOrientedSegment(Transform t, Vector3 pos, Vector3 xAxis, Vector3 yAxis)
        {
            if (t == null) return;
            t.localPosition = pos;
            t.localRotation = Quaternion.LookRotation(Vector3.Cross(xAxis, yAxis), yAxis);
        }

        /// <summary>
        /// IK analytique à deux segments : place l'articulation intermédiaire (genou, coude) dans
        /// le plan défini par <paramref name="bendDir"/>, puis aligne les deux capsules.
        /// </summary>
        private static void PlaceTwoBone(Transform segA, Transform segB, Vector3 start, Vector3 end,
                                         float lenA, float lenB, Vector3 bendDir, float radius, bool rootIsProximal = false)
        {
            Vector3 d = end - start;
            float dist = Mathf.Clamp(d.magnitude, 0.01f, (lenA + lenB) * 0.999f);
            Vector3 dir = d.normalized;
            end = start + dir * dist;

            float along = (lenA * lenA - lenB * lenB + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, lenA * lenA - along * along));
            Vector3 bend = Vector3.ProjectOnPlane(bendDir, dir);
            if (bend.sqrMagnitude < 1e-5f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            Vector3 joint = start + dir * along + bend.normalized * h;

            PlaceCapsule(segA, start, joint, radius);
            PlaceCapsule(segB, joint, end, radius * (rootIsProximal ? 0.9f : 1f));
        }

        /// <summary>Aligne une capsule Unity (hauteur 2, rayon 0.5 à l'échelle 1) entre deux points.</summary>
        private static void PlaceCapsule(Transform t, Vector3 a, Vector3 b, float radius)
        {
            if (t == null) return;
            Vector3 d = b - a;
            float len = d.magnitude;
            t.localPosition = (a + b) * 0.5f;
            t.localRotation = len > 1e-4f ? Quaternion.FromToRotation(Vector3.up, d / len) : Quaternion.identity;
            t.localScale = new Vector3(radius * 2f, (len + radius * 2f) * 0.5f, radius * 2f);
        }
    }
}
