using System.Collections.Generic;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Tenue du rider choisie en personnalisation (<see cref="RiderLook"/> : rider, bonnet, sac à dos) :
    ///   - texture de la tenue sur le corps 3D (même modèle, autres couleurs : Resources/Riders, <see cref="RiderCatalog"/>) ;
    ///   - accessoires modélisés en jeu (<see cref="RiderAccessoryMeshes"/>), aux couleurs de <see cref="AccessoryCatalog"/> :
    ///     bonnet sur le casque, sac à dos ;
    ///   - lampe frontale à l'avant du casque (créée à la demande de <see cref="RiderLighting"/>, la nuit).
    /// Les accessoires sont placés d'après la pose de liaison du squelette (bind pose), donc au bon endroit quelle que
    /// soit la pose du moment, puis suivent les os : la tête pour le bonnet, le haut du dos pour le sac.
    /// Les tenues sont faites pour notre rider : un personnage d'essai (Art/Characters) ou le corps provisoire
    /// garde son apparence (message dans la console).
    /// </summary>
    [DefaultExecutionOrder(110)] // après HumanoidRiderPose (LateUpdate) : le sac suit le dos déjà posé.
    public sealed class RiderOutfit : MonoBehaviour
    {
        /// <summary>Distance bassin → base de la tête de notre rider (m) : donne l'échelle du modèle.</summary>
        private const float HipsToHead = 0.6f;

        [Tooltip("Rider à habiller (trouvé automatiquement dans les enfants si vide).")]
        [SerializeField] private RiderRig rig;

        // Positions dans le repère du personnage, en mètres depuis le bassin : x à sa droite, y en haut, z devant lui.
        // Modifiables en Play Mode (la place se met à jour aussitôt).
        [Header("Bonnet (m depuis le bassin : x droite, y haut, z devant)")]
        [SerializeField] private Vector3 beanieOffset = new Vector3(0f, 0.73f, 0.02f);
        [SerializeField] private float beanieScale = 1f;
        [Header("Sac à dos (m depuis le bassin : x droite, y haut, z devant)")]
        [SerializeField] private Vector3 backpackOffset = new Vector3(0f, 0.24f, -0.238f);
        [Tooltip("Inclinaison (degrés) : le haut du sac vient vers les omoplates, comme le dos.")]
        [SerializeField] private float backpackTilt = 5.3f;
        [SerializeField] private float backpackScale = 1f;
        [Header("Lampe frontale (m depuis le bassin : x droite, y haut, z devant)")]
        [SerializeField] private Vector3 headlampOffset = new Vector3(0f, 0.785f, 0.152f);
        [Tooltip("Avec le bonnet, la lampe est posée sur son revers : un peu plus en avant (m).")]
        [SerializeField] private float headlampBeanieForward = 0.016f;
        [Tooltip("Inclinaison du boîtier vers le haut (degrés) : il épouse l'avant du casque.")]
        [SerializeField] private float headlampTilt = 18f;

        private HumanoidRiderPose _model;
        private SkinnedMeshRenderer _body;
        private Material _bodyMaterial;
        private Texture _originalTexture;
        private Texture _loadedTexture;
        private RiderLook _look;
        private bool _hasLook;
        private bool _warned;

        private GameObject _beanie, _backpack, _headlamp;
        private bool _beanieOn;
        private Material[] _beanieMaterials, _backpackMaterials;
        private Transform _head, _packLower, _packUpper;
        private Matrix4x4 _packInLower, _packInUpper;
        private Texture2D _knit;
        private readonly List<Object> _owned = new List<Object>();

        /// <summary>Rider actuellement affiché.</summary>
        /// <summary>Rider affiché (null avant la première tenue).</summary>
        public string Current => _hasLook ? _look.Rider : null;

        /// <summary>Tenue affichée : rider, bonnet et sac à dos.</summary>
        public RiderLook CurrentLook => _look;

        /// <summary>Corps 3D de notre rider (null : corps provisoire ou personnage d'essai, que les tenues n'habillent pas).</summary>
        public SkinnedMeshRenderer Body => _body;

        /// <summary>Sac à dos affiché (null si le rider n'en porte pas).</summary>
        public Renderer BackpackRenderer => _backpack != null && _backpack.activeSelf ? _backpack.GetComponent<Renderer>() : null;

        /// <summary>Lampe frontale déjà créée (null sinon), allumée ou non.</summary>
        public GameObject HeadlampObject => _headlamp;

        /// <summary>Inclinaison du boîtier de la lampe frontale vers le haut (degrés).</summary>
        public float HeadlampTilt => headlampTilt;

        /// <summary>Appelé après un changement de tenue : matériaux du corps et accessoires ont pu être remplacés.</summary>
        public event System.Action Changed;

        /// <summary>Habille le rider : tenue du rider choisi et accessoires (null = aucun). Rien ne change si c'est déjà fait.</summary>
        public void Apply(RiderLook look)
        {
            var rider = RiderCatalog.Get(look.Rider);
            var hat = AccessoryCatalog.Find(look.Hat);
            if (hat != null && hat.Slot != AccessorySlot.Hat) hat = null;
            var pack = AccessoryCatalog.Find(look.Pack);
            if (pack != null && pack.Slot != AccessorySlot.Pack) pack = null;
            var wanted = new RiderLook(rider.Id, hat?.Id, pack?.Id);
            if ((_hasLook && wanted == _look) || !EnsureModel()) return;
            if (!_hasLook || _look.Rider != rider.Id) ApplyTexture(rider);
            ApplyAccessories(hat, pack);
            _look = wanted;
            _hasLook = true;
            PlaceHeadlamp();
            Changed?.Invoke();
        }

        /// <summary>Habille le rider avec sa tenue et ses accessoires d'origine.</summary>
        public void Apply(string riderId) => Apply(new RiderLook(riderId, null, null).WithRider(RiderCatalog.Get(riderId)));

        // ------------------------------------------------------------------ Corps

        private bool EnsureModel()
        {
            if (_body != null) return true;
            if (rig == null) rig = GetComponentInChildren<RiderRig>(true);
            _model = rig != null ? rig.GetComponentInChildren<HumanoidRiderPose>(true) : null;
            if (_model == null || !_model.IsReady)
            {
                Warn("pas de personnage 3D (corps provisoire)");
                return false;
            }
            foreach (var smr in _model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh != null && IsOurRider(smr.sharedMaterial))
                {
                    _body = smr;
                    break;
                }
            }
            if (_body == null)
            {
                Warn("les tenues sont faites pour notre rider (SnowRushRider), pas pour un personnage d'essai");
                return false;
            }
            _bodyMaterial = new Material(_body.sharedMaterial) { name = _body.sharedMaterial.name + " (tenue)" };
            _owned.Add(_bodyMaterial);
            _originalTexture = MainTexture(_bodyMaterial);
            _body.sharedMaterial = _bodyMaterial;
            return true;
        }

        private static bool IsOurRider(Material material)
        {
            if (material == null) return false;
            if (material.name.StartsWith("Rider_Body", System.StringComparison.Ordinal)) return true;
            var texture = MainTexture(material);
            return texture != null && texture.name.StartsWith("SnowRushRider", System.StringComparison.Ordinal);
        }

        private static Texture MainTexture(Material material)
            => material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : material.mainTexture;

        private void ApplyTexture(RiderDef rider)
        {
            Texture texture = _originalTexture;
            Texture loaded = null;
            if (rider.TextureResource != null)
            {
                loaded = Resources.Load<Texture2D>(rider.TextureResource);
                if (loaded != null) texture = loaded;
                else Debug.LogWarning("[SnowRush] Tenue introuvable : Resources/" + rider.TextureResource +
                                      " (python Tools/ArtGen/generate_rider_outfits.py).", this);
            }
            if (_bodyMaterial.HasProperty("_BaseMap")) _bodyMaterial.SetTexture("_BaseMap", texture);
            if (_bodyMaterial.HasProperty("_MainTex")) _bodyMaterial.SetTexture("_MainTex", texture);
            // L'ancienne tenue n'est plus affichée : sa texture peut quitter la mémoire.
            if (_loadedTexture != null && _loadedTexture != loaded) Resources.UnloadAsset(_loadedTexture);
            _loadedTexture = loaded;
        }

        // ------------------------------------------------------------------ Accessoires

        private void ApplyAccessories(AccessoryDef hat, AccessoryDef pack)
        {
            bool hatOn = hat != null && EnsureBeanie();
            if (hatOn)
            {
                SetColor(_beanieMaterials[0], hat.MainColor);   // laine
                SetColor(_beanieMaterials[1], hat.AccentColor); // revers
                SetColor(_beanieMaterials[2], hat.DetailColor); // pompon
            }
            if (_beanie != null) _beanie.SetActive(hatOn);
            _beanieOn = hatOn;

            bool packOn = pack != null && EnsureBackpack();
            if (packOn)
            {
                SetColor(_backpackMaterials[0], pack.MainColor);   // corps
                SetColor(_backpackMaterials[1], pack.AccentColor); // rabat et poche
                SetColor(_backpackMaterials[2], pack.DetailColor); // sangles
            }
            if (_backpack != null) _backpack.SetActive(packOn);
        }

        private bool EnsureBeanie()
        {
            if (_beanie != null) return true;
            _head = _model.GetBone(HumanBodyBones.Head);
            if (_head == null || !BindFrame(out _)) return false;
            if (_knit == null) _knit = KnitTexture();
            _beanieMaterials = new[] { NewMaterial("Bonnet", 0.1f, _knit), NewMaterial("Bonnet_Revers", 0.1f, _knit), NewMaterial("Bonnet_Pompon", 0.02f, null) };
            var mesh = RiderAccessoryMeshes.Beanie();
            _owned.Add(mesh);
            _beanie = NewAccessory("Bonnet", mesh, _beanieMaterials, _head);
            PlaceBeanie();
            return true;
        }

        private bool EnsureBackpack()
        {
            if (_backpack != null) return true;
            var spine = _model.GetBone(HumanBodyBones.Spine);
            var chest = _model.GetBone(HumanBodyBones.Chest);
            var upper = _model.GetBone(HumanBodyBones.UpperChest);
            // Le sac couvre le milieu du dos : il suit la moyenne des deux vertèbres qui l'entourent.
            _packLower = chest != null ? chest : spine;
            _packUpper = upper != null ? upper : null;
            if (_packLower == null || !BindFrame(out _)) return false;
            _backpackMaterials = new[] { NewMaterial("Sac", 0.28f, null), NewMaterial("Sac_Rabat", 0.32f, null), NewMaterial("Sac_Sangles", 0.2f, null) };
            var mesh = RiderAccessoryMeshes.Backpack();
            _owned.Add(mesh);
            _backpack = NewAccessory("Sac à dos", mesh, _backpackMaterials, _packLower);
            PlaceBackpack();
            return true;
        }

        /// <summary>
        /// Lampe frontale (boîtier et vitre), créée au premier appel et attachée à la tête. Null si le personnage n'est
        /// pas notre rider (sa place est mesurée sur notre casque).
        /// </summary>
        public GameObject EnsureHeadlamp()
        {
            if (_headlamp != null) return _headlamp;
            if (!EnsureModel()) return null;
            if (_head == null) _head = _model.GetBone(HumanBodyBones.Head);
            if (_head == null || !BindFrame(out _)) return null;
            var materials = new[] { NewMaterial("Lampe_Boitier", 0.45f, null), NewMaterial("Lampe_Vitre", 0.9f, null) };
            SetColor(materials[0], 0x1E2024);
            SetColor(materials[1], 0xD4D8DE);
            var mesh = RiderAccessoryMeshes.Headlamp();
            _owned.Add(mesh);
            _headlamp = NewAccessory("Lampe frontale", mesh, materials, _head);
            PlaceHeadlamp();
            return _headlamp;
        }

        private void PlaceHeadlamp()
        {
            if (_headlamp == null || !BindFrame(out var frame)) return;
            Vector3 offset = headlampOffset + (_beanieOn ? new Vector3(0f, 0f, headlampBeanieForward) : Vector3.zero);
            var tilt = Quaternion.Euler(-headlampTilt, 0f, 0f); // vers le haut : le boîtier suit la courbe du casque
            SetLocal(_headlamp.transform, BindMatrix(_head).inverse * frame.World(offset, tilt, 1f));
        }

        private void PlaceBeanie()
        {
            if (_beanie == null || !BindFrame(out var frame)) return;
            SetLocal(_beanie.transform, BindMatrix(_head).inverse * frame.World(beanieOffset, Quaternion.identity, beanieScale));
        }

        private void PlaceBackpack()
        {
            if (_backpack == null || !BindFrame(out var frame)) return;
            var world = frame.World(backpackOffset, Quaternion.AngleAxis(backpackTilt, Vector3.right), backpackScale);
            _packInLower = BindMatrix(_packLower).inverse * world;
            if (_packUpper != null) _packInUpper = BindMatrix(_packUpper).inverse * world;
            SetLocal(_backpack.transform, _packInLower);
        }

        private void OnValidate()
        {
            // Réglage en Play Mode depuis l'inspecteur : les accessoires changent de place tout de suite.
            if (!Application.isPlaying || _body == null) return;
            PlaceBeanie();
            PlaceBackpack();
            PlaceHeadlamp();
        }

        private void LateUpdate()
        {
            if (_backpack == null || _packUpper == null || !_backpack.activeSelf) return;
            Matrix4x4 a = _packLower.localToWorldMatrix * _packInLower;
            Matrix4x4 b = _packUpper.localToWorldMatrix * _packInUpper;
            _backpack.transform.SetPositionAndRotation(Vector3.Lerp(a.GetColumn(3), b.GetColumn(3), 0.5f),
                                                       Quaternion.Slerp(a.rotation, b.rotation, 0.5f));
        }

        /// <summary>Repère du personnage dans la pose de liaison : origine au bassin, échelle du modèle.</summary>
        private struct Frame
        {
            public Vector3 Origin;
            public Quaternion Rotation;
            public float Scale;

            public Matrix4x4 World(Vector3 anchorMeters, Quaternion localRotation, float size)
                => Matrix4x4.TRS(Origin + Rotation * (anchorMeters * Scale), Rotation * localRotation, Vector3.one * (Scale * size));
        }

        private bool BindFrame(out Frame frame)
        {
            frame = default;
            var hips = _model.GetBone(HumanBodyBones.Hips);
            var head = _model.GetBone(HumanBodyBones.Head);
            var leftLeg = _model.GetBone(HumanBodyBones.LeftUpperLeg);
            var rightLeg = _model.GetBone(HumanBodyBones.RightUpperLeg);
            if (hips == null || head == null || leftLeg == null || rightLeg == null) return false;
            Vector3 origin = BindMatrix(hips).GetColumn(3);
            Vector3 up = (Vector3)BindMatrix(head).GetColumn(3) - origin;
            float length = up.magnitude;
            if (length < 1e-4f) return false;
            up /= length;
            // Même repère que HumanoidRiderPose : droite = hanche gauche → hanche droite, haut = bassin → tête.
            Vector3 right = Vector3.ProjectOnPlane((Vector3)BindMatrix(rightLeg).GetColumn(3) - (Vector3)BindMatrix(leftLeg).GetColumn(3), up).normalized;
            Vector3 forward = Vector3.Cross(right, up).normalized;
            if (forward.sqrMagnitude < 0.5f) return false;
            frame.Origin = origin;
            frame.Rotation = Quaternion.LookRotation(forward, up);
            frame.Scale = length / HipsToHead;
            return true;
        }

        /// <summary>Matrice monde de l'os dans la pose de liaison du skin (sinon : sa pose actuelle).</summary>
        private Matrix4x4 BindMatrix(Transform bone)
        {
            var bones = _body.bones;
            int index = System.Array.IndexOf(bones, bone);
            var bindposes = _body.sharedMesh.bindposes;
            if (index >= 0 && index < bindposes.Length) return _body.transform.localToWorldMatrix * bindposes[index].inverse;
            return bone.localToWorldMatrix;
        }

        private static GameObject NewAccessory(string name, Mesh mesh, Material[] materials, Transform bone)
        {
            var go = new GameObject(name);
            go.layer = bone.gameObject.layer;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            go.transform.SetParent(bone, false);
            return go;
        }

        private static void SetLocal(Transform t, Matrix4x4 local)
        {
            t.localPosition = local.GetColumn(3);
            t.localRotation = local.rotation;
            t.localScale = local.lossyScale;
        }

        private Material NewMaterial(string name, float smoothness, Texture texture)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Material material;
            if (shader != null)
            {
                material = new Material(shader);
            }
            else
            {
                // Sans URP Lit dans le build : copie du matériau du corps, sans ses textures.
                material = new Material(_bodyMaterial);
                material.DisableKeyword("_METALLICSPECGLOSSMAP");
                material.DisableKeyword("_NORMALMAP");
                if (material.HasProperty("_MetallicGlossMap")) material.SetTexture("_MetallicGlossMap", null);
            }
            material.name = name + " (rider)";
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", texture);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", texture);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            _owned.Add(material);
            return material;
        }

        private static void SetColor(Material material, uint rgb)
        {
            var color = (Color)new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        }

        /// <summary>Maille côtelée (gris clair, multipliée par la couleur) : côtes verticales et rangs de mailles.</summary>
        private Texture2D KnitTexture()
        {
            const int width = 32, height = 16;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true) { name = "Maille (rider)", wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float rib = 0.5f + 0.5f * Mathf.Cos(x / 8f * Mathf.PI * 2f);                // 4 côtes par motif
                    float stitch = 0.5f + 0.5f * Mathf.Cos((y / 4f + (x / 8 % 2) * 0.5f) * Mathf.PI * 2f);
                    float value = 0.74f + 0.2f * rib + 0.06f * stitch;
                    byte b = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(value));
                    pixels[y * width + x] = new Color32(b, b, b, 255);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            _owned.Add(texture);
            return texture;
        }

        private void Warn(string reason)
        {
            if (_warned) return;
            _warned = true;
            Debug.Log("[SnowRush] Tenue du rider non appliquée : " + reason + ".", this);
        }

        private void OnDestroy()
        {
            foreach (var o in _owned)
                if (o != null) Destroy(o);
            _owned.Clear();
        }
    }
}
