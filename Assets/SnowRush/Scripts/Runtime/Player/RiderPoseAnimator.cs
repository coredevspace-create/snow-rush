using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Animation procédurale du rider, pilotée par l'état de la simulation :
    /// flexion des jambes (vitesse, carving, impulsion, amorti de réception), inclinaison dans les virages,
    /// contre-rotation du buste, bras d'équilibre, spins/flips, grab, chute.
    ///
    /// Ce système donne du poids et de l'expressivité au personnage provisoire et restera utile
    /// avec le modèle définitif (couche additive par-dessus les animations, IK des pieds sur la planche).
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
        public bool valid;
    }

    [RequireComponent(typeof(RiderRig))]
    public sealed class RiderPoseAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        [Header("Flexion")]
        [SerializeField] private float standingHipHeight = 0.93f;
        [SerializeField] private float crouchDepth = 0.4f;
        [SerializeField] private float baseCrouch = 0.22f;
        [SerializeField] private float carveCrouch = 0.35f;
        [SerializeField] private float grabCrouch = 0.85f;

        [Header("Amorti de réception (ressort)")]
        [SerializeField] private float landingSpringStiffness = 180f;
        [SerializeField] private float landingSpringDamping = 16f;
        [SerializeField] private float landingCompressionPerImpact = 0.06f;

        [Header("Inclinaison")]
        [Tooltip("Part de l'inclinaison physique appliquée visuellement.")]
        [SerializeField] private float leanScale = 0.9f;
        [SerializeField] private float leanSmoothing = 12f;
        [SerializeField] private float airPitchScale = 0.45f;

        [Header("Buste")]
        [SerializeField] private float shoulderOpenAngle = 28f;
        [SerializeField] private float counterRotation = 18f;

        private RiderRig _rig;
        private float _crouch;
        private float _landingOffset, _landingVelocity;
        private float _lean;
        private float _airPitch;
        private float _switchYaw;
        private float _crashBlend;
        private float _jumpPop;
        private float _grabBlend;
        private float _time;
        private RiderPoseTargets _targets;

        /// <summary>Dernière pose calculée (espace local de BodyRoot).</summary>
        public RiderPoseTargets Targets => _targets;

        private void Awake()
        {
            _rig = GetComponent<RiderRig>();
            if (player == null) player = GetComponentInParent<PlayerController>();
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Landed += OnLanded;
            player.Jumped += OnJumped;
            player.Respawned += OnRespawned;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Landed -= OnLanded;
            player.Jumped -= OnJumped;
            player.Respawned -= OnRespawned;
        }

        private void OnLanded(LandingResult r)
        {
            // L'impact comprime les jambes ; le ressort ramène ensuite la posture.
            _landingVelocity -= r.ImpactSpeed * landingCompressionPerImpact * 10f;
            if (r.Quality == LandingQuality.Sloppy) _landingVelocity -= 1.2f;
        }

        private void OnJumped(JumpInfo info) => _jumpPop = info.IsOllie ? 1f : 0.5f;

        private void OnRespawned()
        {
            _crashBlend = 0f;
            _landingOffset = _landingVelocity = 0f;
        }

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

            // --- Ressort d'amorti.
            float springForce = -landingSpringStiffness * _landingOffset - landingSpringDamping * _landingVelocity;
            _landingVelocity += springForce * dt;
            _landingOffset += _landingVelocity * dt;
            _landingOffset = Mathf.Clamp(_landingOffset, -0.5f, 0.2f);

            _jumpPop = Mathf.MoveTowards(_jumpPop, 0f, dt * 4f);
            _grabBlend = Mathf.MoveTowards(_grabBlend, air && sim.Air.IsGrabbing ? 1f : 0f, dt * 9f);
            _crashBlend = Mathf.MoveTowards(_crashBlend, crashed ? 1f : 0f, dt * (crashed ? 3f : 6f));

            // --- Flexion cible.
            float targetCrouch = baseCrouch + carveCrouch * sim.CarveIntensity;
            if (!air && Mathf.Abs(input.Steer) < 0.05f) targetCrouch += 0.04f * Mathf.Sin(_time * 1.7f); // respiration légère
            if (air)
            {
                // Jambes repliées en montée, dépliées à l'approche du sol pour amortir.
                float rising = Mathf.Clamp01(sim.Velocity.Y / 6f);
                targetCrouch = Mathf.Lerp(0.15f, 0.5f, rising);
                targetCrouch = Mathf.Lerp(targetCrouch, grabCrouch, _grabBlend);
            }
            targetCrouch -= _jumpPop * 0.3f;
            _crouch = Mathf.Lerp(_crouch, Mathf.Clamp01(targetCrouch), 1f - Mathf.Exp(-10f * dt));

            // --- Inclinaison et tangage.
            float targetLean = crashed ? 0f : sim.LeanAngle * Mathf.Rad2Deg * leanScale;
            _lean = Mathf.Lerp(_lean, targetLean, 1f - Mathf.Exp(-leanSmoothing * dt));

            float targetPitch = 0f;
            if (air)
            {
                var v = player.Velocity;
                float horizontal = new Vector2(v.x, v.z).magnitude;
                targetPitch = -Mathf.Atan2(v.y, Mathf.Max(1f, horizontal)) * Mathf.Rad2Deg * airPitchScale;
            }
            _airPitch = Mathf.Lerp(_airPitch, targetPitch, 1f - Mathf.Exp(-8f * dt));

            // Chute : le rider bascule sur le côté.
            float crashRoll = _crashBlend * 80f * _rig.FacingSign;
            _rig.leanRoot.localRotation = Quaternion.Euler(_airPitch, 0f, -_lean + crashRoll);

            // --- Spins et flips.
            Quaternion trick = Quaternion.identity;
            if (air)
            {
                trick = Quaternion.AngleAxis(sim.Air.SpinAngle, Vector3.up) * Quaternion.AngleAxis(-sim.Air.FlipAngle, Vector3.right);
            }
            _rig.trickPivot.localRotation = air ? trick : Quaternion.Slerp(_rig.trickPivot.localRotation, Quaternion.identity, 1f - Mathf.Exp(-25f * dt));

            // --- Switch.
            float targetSwitch = sim.IsSwitch ? 180f : 0f;
            _switchYaw = Mathf.MoveTowardsAngle(_switchYaw, targetSwitch, 1440f * dt);
            _rig.bodyRoot.localRotation = Quaternion.Euler(0f, _switchYaw, 0f);

            PoseBody(sim, input, air);
        }

        /// <summary>Place les segments du corps (espace local de BodyRoot) avec une IK à deux os.</summary>
        private void PoseBody(SnowboardPhysics sim, RiderInput input, bool air)
        {
            var r = _rig;
            float f = r.FacingSign;
            float steer = air ? 0f : input.Steer;

            // Le buste s'ouvre vers l'avant et contre-tourne légèrement dans les virages.
            float open = (shoulderOpenAngle + steer * counterRotation * f) * Mathf.Deg2Rad;
            Vector3 facing = new Vector3(f * Mathf.Cos(open), 0f, Mathf.Sin(open)).normalized;
            Vector3 frontAxis = Vector3.Cross(facing, Vector3.up) * f; // pointe vers le nez de la planche

            float hipHeight = standingHipHeight - _crouch * crouchDepth + _landingOffset;
            hipHeight = Mathf.Max(0.42f, hipHeight);
            Vector3 hip = new Vector3(f * (0.04f - _crouch * 0.06f), hipHeight, 0f);

            // Buste : penché vers l'avant quand on fléchit, et en grab.
            float bend = Mathf.Lerp(8f, 34f, _crouch) * Mathf.Deg2Rad;
            Vector3 spine = (Vector3.up * Mathf.Cos(bend) + facing * Mathf.Sin(bend)).normalized;
            Vector3 chest = hip + spine * r.torsoLength;

            SetOrientedSegment(r.hips, hip, facing, Vector3.up);
            r.torso.localPosition = hip + spine * (r.torsoLength * 0.5f);
            r.torso.localRotation = Quaternion.LookRotation(Vector3.Cross(facing, spine), spine);

            // Tête : regarde vers l'avant de la planche (direction de déplacement).
            Vector3 look = Vector3.Slerp(facing, Vector3.forward, 0.7f).normalized;
            r.head.localPosition = chest + spine * 0.2f;
            r.head.localRotation = Quaternion.LookRotation(look) * Quaternion.Euler(0f, -90f, 0f);

            // Jambes.
            Vector3 frontFoot = new Vector3(0f, r.boardThickness + 0.05f, r.footOffset);
            Vector3 backFoot = new Vector3(0f, r.boardThickness + 0.05f, -r.footOffset);
            Vector3 frontHip = hip + frontAxis * 0.1f;
            Vector3 backHip = hip - frontAxis * 0.1f;
            Vector3 kneeDir = (facing + Vector3.forward * 0.15f).normalized;
            PlaceTwoBone(r.frontShin, r.frontThigh, frontFoot, frontHip, r.shinLength, r.thighLength, kneeDir, r.limbRadius);
            PlaceTwoBone(r.backShin, r.backThigh, backFoot, backHip, r.shinLength, r.thighLength, kneeDir, r.limbRadius);

            // Bras.
            Vector3 frontShoulder = chest - spine * 0.06f + frontAxis * r.shoulderHalfWidth;
            Vector3 backShoulder = chest - spine * 0.06f - frontAxis * r.shoulderHalfWidth;
            float armLift = Mathf.Abs(steer) * 0.15f + (air ? 0.15f : 0f);

            Vector3 frontHandTarget = frontShoulder + frontAxis * 0.38f + Vector3.up * (-0.22f + armLift) + facing * 0.12f;
            Vector3 backHandTarget = backShoulder - frontAxis * 0.32f + Vector3.up * (-0.3f + armLift) - facing * 0.05f;

            if (_grabBlend > 0f)
            {
                // Grab côté pointes (type "indy") : main arrière sur la carre, main avant en équilibre.
                Vector3 grabPoint = new Vector3(f * 0.14f, r.boardThickness + 0.02f, -0.05f);
                backHandTarget = Vector3.Lerp(backHandTarget, grabPoint, _grabBlend);
                frontHandTarget = Vector3.Lerp(frontHandTarget, frontShoulder + frontAxis * 0.3f + Vector3.up * 0.25f, _grabBlend);
            }
            if (_crashBlend > 0f)
            {
                frontHandTarget = Vector3.Lerp(frontHandTarget, frontShoulder + Vector3.up * 0.45f + frontAxis * 0.1f, _crashBlend);
                backHandTarget = Vector3.Lerp(backHandTarget, backShoulder + Vector3.up * 0.45f - frontAxis * 0.1f, _crashBlend);
            }

            Vector3 elbowDir = (-Vector3.up - facing * 0.4f).normalized;
            PlaceTwoBone(r.frontUpperArm, r.frontForearm, frontShoulder, frontHandTarget, r.upperArmLength, r.forearmLength, elbowDir, r.armRadius, rootIsProximal: true);
            PlaceTwoBone(r.backUpperArm, r.backForearm, backShoulder, backHandTarget, r.upperArmLength, r.forearmLength, elbowDir, r.armRadius, rootIsProximal: true);
            _targets = new RiderPoseTargets
            {
                facing = facing, frontAxis = frontAxis, hip = hip, spine = spine, look = look,
                frontFoot = frontFoot, backFoot = backFoot, kneeDir = kneeDir,
                frontHand = frontHandTarget, backHand = backHandTarget, elbowDir = elbowDir, valid = true,
            };
            if (r.frontHand != null) r.frontHand.localPosition = ClampReach(frontShoulder, frontHandTarget, r.upperArmLength + r.forearmLength);
            if (r.backHand != null) r.backHand.localPosition = ClampReach(backShoulder, backHandTarget, r.upperArmLength + r.forearmLength);
        }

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
