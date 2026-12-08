using System.Collections.Generic;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Fait suivre à un personnage humanoïde skinné (notre rider, ou un personnage Mixamo importé en "Humanoid")
    /// la pose procédurale calculée par <see cref="RiderPoseAnimator"/> : bassin, flexion du buste,
    /// contre-rotation des épaules, tête, jambes (IK deux os, pieds à plat sur la planche) et bras.
    ///
    /// Chaque frame, les os repartent de la pose de référence (pose de liaison du skin, en T ou en A) puis sont
    /// orientés : aucune dérive possible, et aucun Animator Controller n'est nécessaire. Quand le modèle final
    /// aura ses animations, cette couche servira d'IK de pieds et de couche additive.
    ///
    /// Le modèle garde sa taille réelle (notre rider : 1,78 m). Seul un modèle aux unités manifestement fausses
    /// (jambe hors de 0,55–1,10 m, ex. export en centimètres) est ramené au gabarit du rig provisoire.
    /// La physique et la caméra ne changent pas.
    /// </summary>
    [DefaultExecutionOrder(100)] // après RiderPoseAnimator (LateUpdate).
    public sealed class HumanoidRiderPose : MonoBehaviour
    {
        [SerializeField] private RiderRig rig;
        [SerializeField] private RiderPoseAnimator pose;
        [SerializeField] private Animator animator;
        [Tooltip("Masque le corps provisoire en primitives (la planche reste visible).")]
        [SerializeField] private bool hidePlaceholderBody = true;
        [Tooltip("Rotation des pieds sur la planche (degrés) : avant / arrière, comme les fixations.")]
        [SerializeField] private float frontFootAngle = 15f, backFootAngle = -10f;
        [Tooltip("Part de la contre-rotation portée par le haut du buste (le bassin garde le reste).")]
        [Range(0f, 1f)] [SerializeField] private float shoulderTwistShare = 0.6f;

        private sealed class Chain
        {
            public Transform upper, lower, end;
            public Vector3 poleLocal; // direction de l'articulation (genou/coude) dans l'espace de 'upper', en pose de référence
        }

        private readonly Dictionary<Transform, Quaternion> _bindLocal = new Dictionary<Transform, Quaternion>();
        private readonly Dictionary<HumanBodyBones, Transform> _bones = new Dictionary<HumanBodyBones, Transform>();
        private Transform _hips, _spine, _chest, _head;
        private Chain _leftLeg, _rightLeg, _leftArm, _rightArm;
        private Quaternion _hipsRel, _headRel, _leftFootRel, _rightFootRel;
        private float _hipsAboveLegs;
        private float _ankleLift;
        private bool _ready;

        /// <summary>Vrai quand le personnage est prêt à être animé (sinon le rig réaffiche le corps provisoire).</summary>
        public bool IsReady => _ready;

        /// <summary>Os du squelette relevé à l'initialisation (l'Animator est ensuite désactivé) ; null s'il manque.</summary>
        public Transform GetBone(HumanBodyBones bone) => _bones.TryGetValue(bone, out var t) ? t : null;

        /// <summary>Animator du personnage (désactivé : la pose est procédurale).</summary>
        public Animator Animator => animator;

        public void Configure(RiderRig riderRig, RiderPoseAnimator poseAnimator, Animator humanoid)
        {
            rig = riderRig;
            pose = poseAnimator;
            animator = humanoid;
        }

        private void Awake()
        {
            if (rig == null) rig = GetComponentInParent<RiderRig>();
            if (pose == null && rig != null) pose = rig.GetComponent<RiderPoseAnimator>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _ready = Initialize();
            if (_ready && hidePlaceholderBody) rig.SetPlaceholderBodyVisible(false, animator.transform);
            // Personnage inutilisable : on ne le laisse pas figé sur la planche ; RiderRig réaffiche le corps provisoire.
            // (Seulement s'il est sous le rig : la planche et le reste du rider ne sont jamais masqués.)
            if (!_ready && rig != null && transform != rig.transform && transform.IsChildOf(rig.transform))
                gameObject.SetActive(false);
        }

        private bool Initialize()
        {
            if (rig == null || pose == null || animator == null || !animator.isHuman)
            {
                Debug.LogWarning("[SnowRush] HumanoidRiderPose : il faut un RiderRig, un RiderPoseAnimator et un Animator " +
                                 "dont l'avatar est 'Humanoid' (réglage d'import du FBX : Rig > Animation Type = Humanoid).", this);
                return false;
            }

            bool hasMesh = false;
            foreach (var smr in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                hasMesh |= smr.sharedMesh != null;
            if (!hasMesh)
            {
                Debug.LogWarning("[SnowRush] HumanoidRiderPose : le personnage n'a pas de mesh (fichier du modèle supprimé ou renommé ?). " +
                                 "Relancez Snow Rush > Setup > 2. Générer la scène d'essai.", this);
                return false;
            }

            Transform B(HumanBodyBones b) => animator.GetBoneTransform(b);
            foreach (var b in new[] { HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest,
                                      HumanBodyBones.Neck, HumanBodyBones.Head, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg })
                _bones[b] = B(b);
            _hips = B(HumanBodyBones.Hips);
            _spine = B(HumanBodyBones.Spine);
            _chest = B(HumanBodyBones.UpperChest) ?? B(HumanBodyBones.Chest) ?? _spine;
            _head = B(HumanBodyBones.Head);
            var lUp = B(HumanBodyBones.LeftUpperLeg); var lLow = B(HumanBodyBones.LeftLowerLeg); var lFoot = B(HumanBodyBones.LeftFoot);
            var rUp = B(HumanBodyBones.RightUpperLeg); var rLow = B(HumanBodyBones.RightLowerLeg); var rFoot = B(HumanBodyBones.RightFoot);
            if (_hips == null || _spine == null || _head == null || lUp == null || lLow == null || lFoot == null || rUp == null || rLow == null || rFoot == null)
            {
                Debug.LogWarning("[SnowRush] HumanoidRiderPose : os manquants dans l'avatar.", this);
                return false;
            }

            // Plus d'animation Mecanim : la pose est entièrement procédurale.
            animator.enabled = false;
            Transform root = animator.transform;
            // Certains exports (ex. modèles riggés avec une animation incluse) enregistrent une image de
            // l'animation comme pose par défaut : on repart de la vraie pose de liaison du squelette.
            RestoreBindPose(root);

            // Taille réelle conservée ; correction seulement si les unités du modèle sont manifestement fausses.
            float legLength = Vector3.Distance(lUp.position, lLow.position) + Vector3.Distance(lLow.position, lFoot.position);
            float worldScale = rig.bodyRoot != null ? rig.bodyRoot.lossyScale.y : 1f;
            float naturalLeg = legLength / Mathf.Max(1e-4f, worldScale);
            if (legLength > 1e-3f && (naturalLeg < 0.55f || naturalLeg > 1.1f))
                root.localScale *= (rig.thighLength + rig.shinLength) * worldScale / legLength;

            foreach (var t in root.GetComponentsInChildren<Transform>(true)) _bindLocal[t] = t.localRotation;

            // Repère du personnage déduit de son squelette (indépendant des réglages d'axes à l'export) :
            // droite = hanche gauche → hanche droite, haut = bassin → tête.
            Vector3 up = (_head.position - _hips.position).normalized;
            Vector3 right = Vector3.ProjectOnPlane(rUp.position - lUp.position, up).normalized;
            Vector3 forward = Vector3.Cross(right, up).normalized;
            Quaternion modelFrame = Quaternion.LookRotation(forward, up);
            Quaternion rootInv = Quaternion.Inverse(modelFrame);
            _hipsRel = rootInv * _hips.rotation;
            _headRel = rootInv * _head.rotation;
            _leftFootRel = rootInv * lFoot.rotation;
            _rightFootRel = rootInv * rFoot.rotation;
            _hipsAboveLegs = Vector3.Dot(_hips.position - (lUp.position + rUp.position) * 0.5f, up) / Mathf.Max(1e-4f, worldScale);
            // Hauteur de la cheville au-dessus de la semelle (pose de référence, pieds au sol) : la semelle se pose sur la planche.
            float ankle = Vector3.Dot(lFoot.position - root.position, up) / Mathf.Max(1e-4f, worldScale);
            _ankleLift = Mathf.Clamp(ankle - 0.05f, 0f, 0.15f);

            _leftLeg = MakeChain(lUp, lLow, lFoot, forward);
            _rightLeg = MakeChain(rUp, rLow, rFoot, forward);
            _leftArm = MakeChain(B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.LeftLowerArm), B(HumanBodyBones.LeftHand), -forward);
            _rightArm = MakeChain(B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.RightLowerArm), B(HumanBodyBones.RightHand), -forward);
            return true;
        }

        /// <summary>Replace les os dans la pose de liaison (bind pose) enregistrée dans le mesh skinné.</summary>
        private static void RestoreBindPose(Transform root)
        {
            var rest = new Dictionary<Transform, Matrix4x4>();
            foreach (var smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bones = smr.bones;
                var bindposes = smr.sharedMesh.bindposes;
                for (int i = 0; i < bones.Length && i < bindposes.Length; i++)
                {
                    if (bones[i] == null || rest.ContainsKey(bones[i])) continue;
                    rest[bones[i]] = smr.transform.localToWorldMatrix * bindposes[i].inverse;
                }
            }
            // GetComponentsInChildren parcourt les parents avant leurs enfants.
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!rest.TryGetValue(t, out var m)) continue;
                t.SetPositionAndRotation(m.GetColumn(3), m.rotation);
            }
        }

        private static Chain MakeChain(Transform upper, Transform lower, Transform end, Vector3 poleWorld)
        {
            if (upper == null || lower == null || end == null) return null;
            return new Chain { upper = upper, lower = lower, end = end, poleLocal = Quaternion.Inverse(upper.rotation) * poleWorld };
        }

        private void LateUpdate()
        {
            if (!_ready || !pose.Targets.valid) return;
            var T = pose.Targets;
            Transform body = rig.bodyRoot;
            Quaternion bodyRot = body.rotation;
            float f = rig.FacingSign;

            foreach (var kv in _bindLocal) kv.Key.localRotation = kv.Value;

            // --- Bassin : orienté entre l'axe des pieds (perpendiculaire à la planche) et la direction du buste.
            Vector3 sideways = new Vector3(f, 0f, 0f);
            Vector3 hipsFacing = Vector3.Slerp(sideways, T.facing, 1f - shoulderTwistShare).normalized;
            _hips.position = body.TransformPoint(T.hip + Vector3.up * _hipsAboveLegs);
            _hips.rotation = bodyRot * Quaternion.LookRotation(hipsFacing, Vector3.up) * _hipsRel;

            // --- Buste : flexion vers l'avant répartie sur deux vertèbres, puis contre-rotation des épaules.
            Quaternion bend = Quaternion.FromToRotation(bodyRot * Vector3.up, bodyRot * T.spine);
            Quaternion half = Quaternion.Slerp(Quaternion.identity, bend, 0.5f);
            _spine.rotation = half * _spine.rotation;
            if (_chest != _spine) _chest.rotation = half * _chest.rotation;
            else _spine.rotation = half * _spine.rotation;
            Quaternion twist = Quaternion.FromToRotation(bodyRot * hipsFacing, bodyRot * T.facing);
            _chest.rotation = twist * _chest.rotation;

            // --- Tête : regarde vers le nez de la planche (sens de la descente).
            Vector3 look = T.look.sqrMagnitude > 1e-4f ? T.look : T.facing;
            _head.rotation = bodyRot * Quaternion.LookRotation(look, Vector3.up) * _headRel;

            // --- Jambes : pied avant = gauche en regular, droit en goofy.
            bool leftFront = rig.stance == Stance.Regular;
            Vector3 kneeHint = body.TransformDirection(T.kneeDir);
            Vector3 lift = Vector3.up * _ankleLift;
            Solve(leftFront ? _leftLeg : _rightLeg, body.TransformPoint(T.frontFoot + lift), kneeHint);
            Solve(leftFront ? _rightLeg : _leftLeg, body.TransformPoint(T.backFoot + lift), kneeHint);
            // Les pieds suivent la planche, y compris quand un grab la fait tourner (« tweak »).
            Quaternion boardRot = bodyRot * (T.boardTweak.w == 0f && T.boardTweak.x == 0f && T.boardTweak.y == 0f && T.boardTweak.z == 0f
                ? Quaternion.identity : T.boardTweak);
            OrientFoot(_leftLeg, leftFront ? frontFootAngle : backFootAngle, _leftFootRel, boardRot, sideways);
            OrientFoot(_rightLeg, leftFront ? backFootAngle : frontFootAngle, _rightFootRel, boardRot, sideways);

            // --- Bras : main avant du côté du nez.
            Vector3 elbowHint = body.TransformDirection(T.elbowDir);
            Solve(leftFront ? _leftArm : _rightArm, body.TransformPoint(T.frontHand), elbowHint);
            Solve(leftFront ? _rightArm : _leftArm, body.TransformPoint(T.backHand), elbowHint);
        }

        private static void OrientFoot(Chain leg, float angle, Quaternion rel, Quaternion bodyRot, Vector3 sideways)
        {
            if (leg == null) return;
            Vector3 toes = Quaternion.Euler(0f, angle, 0f) * sideways;
            leg.end.rotation = bodyRot * Quaternion.LookRotation(toes, Vector3.up) * rel;
        }

        /// <summary>IK analytique à deux os, avec alignement de l'articulation (genou/coude) sur l'indice de pliage.</summary>
        private static void Solve(Chain c, Vector3 target, Vector3 hint)
        {
            if (c == null) return;
            Vector3 a = c.upper.position, b = c.lower.position, e = c.end.position;
            float la = Vector3.Distance(a, b), lb = Vector3.Distance(b, e);
            if (la < 1e-4f || lb < 1e-4f) return;

            Vector3 d = target - a;
            float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(la - lb) + 1e-3f, (la + lb) * 0.999f);
            Vector3 dir = d.sqrMagnitude > 1e-8f ? d.normalized : Vector3.down;
            float along = (la * la - lb * lb + dist * dist) / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, la * la - along * along));
            Vector3 bendDir = Vector3.ProjectOnPlane(hint, dir);
            if (bendDir.sqrMagnitude < 1e-6f) bendDir = Vector3.ProjectOnPlane(b - a, dir);
            if (bendDir.sqrMagnitude < 1e-6f) bendDir = Vector3.ProjectOnPlane(Vector3.forward, dir);
            bendDir.Normalize();
            Vector3 joint = a + dir * along + bendDir * h;

            // Segment supérieur vers l'articulation, puis torsion pour que le genou/coude pointe du bon côté.
            c.upper.rotation = Quaternion.FromToRotation(b - a, joint - a) * c.upper.rotation;
            Vector3 axis = (joint - a).normalized;
            Vector3 pole = Vector3.ProjectOnPlane(c.upper.rotation * c.poleLocal, axis);
            Vector3 wanted = Vector3.ProjectOnPlane(bendDir, axis);
            if (pole.sqrMagnitude > 1e-6f && wanted.sqrMagnitude > 1e-6f)
                c.upper.rotation = Quaternion.FromToRotation(pole, wanted) * c.upper.rotation;

            // Segment inférieur vers la cible.
            b = c.lower.position;
            e = c.end.position;
            c.lower.rotation = Quaternion.FromToRotation(e - b, a + dir * dist - b) * c.lower.rotation;
        }
    }
}
