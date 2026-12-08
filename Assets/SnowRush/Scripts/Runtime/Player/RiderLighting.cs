using System.Collections.Generic;
using SnowRush.CameraSystem;
using SnowRush.Core;
using SnowRush.Game;
using SnowRush.Level;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Garde le rider bien visible la nuit, en course comme dans les menus. La nuit, les projecteurs n'éclairent que la
    /// neige (calculés dans son shader) : sans aide, le rider n'a que la lune et devient une silhouette noire sur une
    /// neige claire. Ce composant ajoute :
    ///   - une lumière douce qui le suit, placée entre la caméra et lui (de face pour le joueur), qui n'éclaire que lui
    ///     (calque <see cref="RiderLayer"/>) ;
    ///   - un contour lumineux, bord de la silhouette (shader SnowRush/Rider Night Glow ajouté au corps) ;
    ///   - les bandes réfléchissantes de la tenue, qui s'allument (même shader, masque Riders/rider_reflective_mask),
    ///     et les sangles du sac à dos ;
    ///   - la lampe frontale, en option dans les paramètres : faisceau sur la neige devant lui (qualité MOYENNE et
    ///     HAUTE) et vitre allumée sur le casque.
    /// Dans les menus (vitrine), la lumière d'appoint éclaire aussi le rider de jour, doucement (aperçu lisible).
    /// En course de jour, tout est éteint : aucun coût.
    /// </summary>
    [DefaultExecutionOrder(200)] // après la caméra : les lumières se placent d'après sa position de l'image
    public sealed class RiderLighting : MonoBehaviour
    {
        /// <summary>Calque du rider si aucun calque « Rider » n'est nommé dans le projet.</summary>
        public const int DefaultRiderLayer = 30;

        private const string ShaderResource = "Shaders/RiderNightGlow";
        private const string MaskResource = "Riders/rider_reflective_mask";

        [Tooltip("Part de nuit (0 = jour, 0,5 = crépuscule, 1 = nuit) où les aides commencent à s'allumer (x) et où " +
                 "elles sont pleinement allumées (y).")]
        [SerializeField] private Vector2 nightRamp = new Vector2(0.35f, 0.7f);

        [Header("Lumière qui suit le rider (n'éclaire que lui)")]
        [SerializeField] private Color keyColor = new Color(0.86f, 0.9f, 1f);
        [Tooltip("Intensité la nuit.")]
        [SerializeField] private float keyNight = 5f;
        [Tooltip("Intensité de jour dans les menus (appoint de l'aperçu). En course de jour : éteinte.")]
        [SerializeField] private float keyShowcaseDay = 0.6f;
        [Tooltip("Place par rapport au buste : vers la caméra (z), au-dessus (y), sur le côté (x), en mètres.")]
        [SerializeField] private Vector3 keyOffset = new Vector3(0.5f, 0.9f, 1.8f);
        [SerializeField] private float keyRange = 6f;

        [Header("Contour lumineux et bandes réfléchissantes (la nuit)")]
        [SerializeField] private Color rimColor = new Color(0.42f, 0.68f, 1f);
        [SerializeField] private float rimIntensity = 1f;
        [Range(0.5f, 8f)] [SerializeField] private float rimPower = 3f;
        [SerializeField] private Color stripColor = new Color(0.92f, 0.96f, 1f);
        [Tooltip("Éclat des bandes (au-dessus de 1, le bloom les fait rayonner).")]
        [SerializeField] private float stripIntensity = 2f;

        [Header("Lampe frontale (option des paramètres, la nuit)")]
        [SerializeField] private Color headlampColor = new Color(1f, 0.95f, 0.86f);
        [SerializeField] private float headlampIntensity = 28f;
        [SerializeField] private float headlampRange = 30f;
        [SerializeField] private float headlampAngle = 64f;
        [Tooltip("Faisceau dirigé vers le bas (degrés) par rapport à la tête du rider.")]
        [SerializeField] private float headlampDown = 12f;
        [Tooltip("Éclat de la vitre allumée.")]
        [SerializeField] private float lensGlow = 6f;

        private static readonly int StripMaskId = Shader.PropertyToID("_StripMask");
        private static readonly int StripColorId = Shader.PropertyToID("_StripColor");
        private static readonly int StripFacingId = Shader.PropertyToID("_StripFacing");
        private static readonly int RimColorId = Shader.PropertyToID("_RimColor");
        private static readonly int RimPowerId = Shader.PropertyToID("_RimPower");

        private readonly List<Material> _materials = new List<Material>(4);
        private readonly List<Object> _owned = new List<Object>();
        private RiderRig _rig;
        private RiderOutfit _outfit;
        private RiderCameraController _camera;
        private Light _key, _spot;
        private Material _bodyGlow, _strapGlow, _lensGlow;
        private Renderer _bodyGlowOn, _strapGlowOn, _lensGlowOn;
        private bool _shaderMissing;
        private bool _cameraSearched;
        private bool _layersDirty = true;

        /// <summary>Calque des objets du rider : celui nommé « Rider » s'il existe, sinon <see cref="DefaultRiderLayer"/>.</summary>
        public static int RiderLayer
        {
            get
            {
                int named = LayerMask.NameToLayer("Rider");
                return named >= 0 ? named : DefaultRiderLayer;
            }
        }

        /// <summary>Part d'aide de nuit appliquée (0 = jour, 1 = nuit).</summary>
        public float Night { get; private set; }

        /// <summary>Ajoute le composant au rider s'il n'y est pas (scènes générées avant lui).</summary>
        public static RiderLighting EnsureFor(PlayerController player)
        {
            if (player == null) return null;
            var lighting = player.GetComponent<RiderLighting>();
            return lighting != null ? lighting : player.gameObject.AddComponent<RiderLighting>();
        }

        private void Awake()
        {
            _rig = GetComponentInChildren<RiderRig>(true);
            _outfit = GetComponent<RiderOutfit>();
        }

        private void OnEnable()
        {
            if (_outfit == null) _outfit = GetComponent<RiderOutfit>();
            if (_outfit != null) _outfit.Changed += OnOutfitChanged;
            _layersDirty = true;
        }

        private void OnDisable()
        {
            if (_outfit != null) _outfit.Changed -= OnOutfitChanged;
            if (_key != null) _key.enabled = false;
            if (_spot != null) _spot.enabled = false;
            ShowGlow(0f);
        }

        private void OnOutfitChanged()
        {
            _layersDirty = true;
            // Matériaux du corps remplacés par la nouvelle tenue : la lueur est remise à la prochaine image.
            _bodyGlowOn = _strapGlowOn = _lensGlowOn = null;
        }

        private void LateUpdate()
        {
            if (_outfit == null)
            {
                _outfit = GetComponent<RiderOutfit>();
                if (_outfit != null)
                {
                    _outfit.Changed += OnOutfitChanged;
                    _layersDirty = true;
                }
            }
            if (_layersDirty) ApplyLayers();

            var cycle = DayNightCycle.Current;
            float amount = cycle != null ? cycle.NightAmount : 0f;
            Night = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(nightRamp.x, Mathf.Max(nightRamp.y, nightRamp.x + 0.01f), amount));
            if (_camera == null && !_cameraSearched)
            {
                _cameraSearched = true;
                _camera = FindAnyObjectByType<RiderCameraController>();
            }
            bool showcase = _camera != null && _camera.Showcase;

            UpdateKey(showcase);
            ShowGlow(Night);
            UpdateHeadlamp();
        }

        // ------------------------------------------------------------------ Lumière qui suit le rider

        private void UpdateKey(bool showcase)
        {
            float intensity = Mathf.Lerp(showcase ? keyShowcaseDay : 0f, keyNight, Night);
            var cam = Camera.main;
            if (intensity <= 0.01f || cam == null)
            {
                if (_key != null) _key.enabled = false;
                return;
            }
            if (_key == null)
            {
                _key = NewLight("Lumière du rider", LightType.Point, transform);
                _key.cullingMask = 1 << RiderLayer;
            }
            Vector3 chest = Chest();
            Vector3 toCamera = cam.transform.position - chest;
            toCamera.y = 0f;
            toCamera = toCamera.sqrMagnitude > 1e-4f ? toCamera.normalized : -transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, toCamera); // à droite pour la caméra qui regarde le rider
            _key.transform.position = chest + toCamera * keyOffset.z + Vector3.up * keyOffset.y - side * keyOffset.x;
            _key.color = keyColor;
            _key.range = keyRange;
            _key.intensity = intensity;
            _key.enabled = true;
        }

        private Vector3 Chest()
        {
            var body = _outfit != null ? _outfit.Body : null;
            if (body != null && body.isVisible) return body.bounds.center + Vector3.up * 0.25f;
            return transform.position + Vector3.up * 1.15f;
        }

        // ------------------------------------------------------------------ Contour et bandes réfléchissantes

        private void ShowGlow(float night)
        {
            bool on = night > 0.01f && EnsureGlowMaterials();
            var body = _outfit != null ? _outfit.Body : null;
            var pack = _outfit != null ? _outfit.BackpackRenderer : null;
            SwapExtraMaterial(ref _bodyGlowOn, on ? body : null, _bodyGlow);
            SwapExtraMaterial(ref _strapGlowOn, on ? pack : null, _strapGlow);
            if (!on) return;

            // SetVector : couleurs linéaires transmises telles quelles (SetColor les convertirait, HDR compris).
            Vector4 strips = stripColor.linear * (stripIntensity * night);
            _bodyGlow.SetVector(StripColorId, strips);
            _bodyGlow.SetVector(RimColorId, rimColor.linear * (rimIntensity * night));
            _bodyGlow.SetFloat(RimPowerId, rimPower);
            _strapGlow.SetVector(StripColorId, strips * 0.6f);
        }

        private bool EnsureGlowMaterials()
        {
            if (_bodyGlow != null) return true;
            if (_shaderMissing) return false;
            var shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) shader = Shader.Find("SnowRush/Rider Night Glow");
            if (shader == null || !shader.isSupported)
            {
                _shaderMissing = true;
                Debug.LogWarning("[SnowRush] Shader de la lueur du rider introuvable (Resources/" + ShaderResource +
                                 ") : contour et bandes réfléchissantes désactivés, la lumière qui suit le rider reste.", this);
                return false;
            }
            var mask = Resources.Load<Texture2D>(MaskResource);
            if (mask == null)
                Debug.LogWarning("[SnowRush] Masque des bandes réfléchissantes introuvable (Resources/" + MaskResource +
                                 ") : contour seul (python Tools/ArtGen/generate_rider_outfits.py).", this);
            _bodyGlow = NewGlow(shader, "Lueur du rider", mask != null ? mask : Texture2D.blackTexture, 0.6f);
            _strapGlow = NewGlow(shader, "Lueur des sangles", Texture2D.whiteTexture, 0.5f);
            _lensGlow = NewGlow(shader, "Lueur de la lampe", Texture2D.whiteTexture, 0f);
            return true;
        }

        private Material NewGlow(Shader shader, string name, Texture mask, float facing)
        {
            var material = new Material(shader) { name = name };
            material.SetTexture(StripMaskId, mask);
            material.SetFloat(StripFacingId, facing);
            material.SetVector(StripColorId, Vector4.zero);
            material.SetVector(RimColorId, Vector4.zero);
            _owned.Add(material);
            return material;
        }

        /// <summary>
        /// Ajoute <paramref name="extra"/> aux matériaux de <paramref name="target"/> (il redessine son dernier
        /// sous-maillage par-dessus) et le retire de l'ancien porteur. Les tenues remplacent les matériaux : vérifié à
        /// chaque image, sans allocation tant que rien ne change.
        /// </summary>
        private void SwapExtraMaterial(ref Renderer current, Renderer target, Material extra)
        {
            if (extra == null) return;
            if (current != null && current != target) SetExtra(current, extra, false);
            if (target != null) SetExtra(target, extra, true);
            current = target;
        }

        private void SetExtra(Renderer renderer, Material extra, bool on)
        {
            renderer.GetSharedMaterials(_materials);
            int index = _materials.IndexOf(extra);
            if (on == index >= 0) return;
            if (on) _materials.Add(extra);
            else _materials.RemoveAt(index);
            renderer.sharedMaterials = _materials.ToArray();
        }

        // ------------------------------------------------------------------ Lampe frontale

        private void UpdateHeadlamp()
        {
            bool wanted = Night > 0.01f && ProfileStore.Profile.Headlamp;
            GameObject lamp = _outfit == null ? null : (wanted ? _outfit.EnsureHeadlamp() : _outfit.HeadlampObject);
            if (!wanted || lamp == null)
            {
                if (lamp != null && lamp.activeSelf) lamp.SetActive(false); // le faisceau, son enfant, s'éteint avec
                if (_spot != null) _spot.enabled = false;
                return;
            }
            if (!lamp.activeSelf)
            {
                lamp.SetActive(true);
                _layersDirty = true;
            }
            var lens = lamp.GetComponent<Renderer>();
            if (EnsureGlowMaterials())
            {
                SwapExtraMaterial(ref _lensGlowOn, lens, _lensGlow);
                _lensGlow.SetVector(StripColorId, headlampColor.linear * (lensGlow * Night));
            }
            else
            {
                _lensGlowOn = lens;
            }

            if (_spot == null)
            {
                _spot = NewLight("Faisceau de la lampe frontale", LightType.Spot, lamp.transform);
                _spot.transform.localPosition = new Vector3(0f, 0f, 0.02f);
                _spot.cullingMask = ~(1 << RiderLayer); // la neige et le décor, pas le rider lui-même
            }
            // Le boîtier est incliné vers le haut avec le casque : le faisceau est ramené vers la neige devant.
            _spot.transform.localRotation = Quaternion.Euler(_outfit.HeadlampTilt + headlampDown, 0f, 0f);
            _spot.color = headlampColor;
            _spot.range = headlampRange;
            _spot.spotAngle = headlampAngle;
            _spot.innerSpotAngle = headlampAngle * 0.5f;
            _spot.intensity = headlampIntensity * Night;
            // Au niveau BASSE, la lampe s'allume sans faisceau (une lumière de plus sur toute la neige coûte cher).
            _spot.enabled = GraphicsQuality.Current >= GraphicsQuality.Medium;
        }

        // ------------------------------------------------------------------ Outils

        private Light NewLight(string name, LightType type, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = type;
            light.shadows = LightShadows.None;
            light.renderMode = LightRenderMode.ForcePixel;
            light.bounceIntensity = 0f;
            light.enabled = false;
            return light;
        }

        /// <summary>Le rider (corps, planche, accessoires) passe sur son calque : la lumière qui le suit n'éclaire que lui.</summary>
        private void ApplyLayers()
        {
            _layersDirty = false;
            if (_rig == null) _rig = GetComponentInChildren<RiderRig>(true);
            if (_rig == null) return;
            int layer = RiderLayer;
            foreach (var t in _rig.GetComponentsInChildren<Transform>(true))
                if (t.GetComponent<Light>() == null) t.gameObject.layer = layer;
        }

        private void OnDestroy()
        {
            foreach (var o in _owned)
                if (o != null) Destroy(o);
            _owned.Clear();
        }
    }
}
