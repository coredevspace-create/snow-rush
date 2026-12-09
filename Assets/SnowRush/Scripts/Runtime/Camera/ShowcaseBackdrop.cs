using System.Collections.Generic;
using SnowRush.Core;
using SnowRush.Player;
using UnityEngine;

namespace SnowRush.CameraSystem
{
    /// <summary>
    /// Fond illustré de la vitrine des menus (accueil, boutique, personnalisation) : une image de Resources/UI remplit
    /// l'écran derrière le rider, qui reste le vrai rider 3D (tenue, planche, rotation au doigt). Tant qu'il est
    /// affiché :
    /// <list type="bullet">
    /// <item>la caméra ne rend que le calque du rider (<see cref="RiderLighting.RiderLayer"/>) : le décor 3D, caché, ne
    /// coûte rien ;</item>
    /// <item>l'image est une plaque attachée à la caméra, loin derrière le rider, cadrée en remplissage ; elle
    /// glisse (et grossit un peu si le fond le permet) pour que son point d'appui (sol, estrade) tombe sous les pieds
    /// du rider ;</item>
    /// <item>une ombre douce sous la planche pose le rider sur le sol de l'image ;</item>
    /// <item>le post-traitement est coupé (<see cref="QualityVolumes.Suspended"/>) : l'image garde ses vraies couleurs.</item>
    /// </list>
    /// Tout est rétabli à la sortie. Sans le shader (Resources/Shaders/ShowcaseBackdrop), le décor 3D reste affiché.
    /// </summary>
    [DefaultExecutionOrder(300)] // après la caméra et la rotation de l'aperçu (LateUpdate) : cadrage de l'image finale
    public sealed class ShowcaseBackdrop : MonoBehaviour
    {
        private const string ShaderResource = "Shaders/ShowcaseBackdrop";
        private const float ShadowAlpha = 0.5f;

        /// <summary>Point d'appui du fond (fraction de l'image depuis le coin haut gauche) et grossissement permis.</summary>
        private struct Framing
        {
            public Vector2 Anchor;
            public float Zoom;
        }

        private Camera _camera;
        private RiderRig _rig;
        private QualityVolumes _volumes;
        private Material _plateMaterial, _shadowMaterial;
        private Transform _plate, _shadow;
        private Mesh _quad;
        private Texture2D _shadowTexture;
        private string _image;
        private Framing _framing;
        private int _savedMask;
        private CameraClearFlags _savedClear;
        private Color _savedBackground;
        private bool _active;
        private bool _failed;
        private float _layerCheck;
        private readonly List<Renderer> _riderRenderers = new List<Renderer>();

        /// <summary>Image affichée (nom dans Resources/UI) ; null : le décor 3D.</summary>
        public string Image => _active ? _image : null;

        /// <summary>Fond de la caméra <paramref name="camera"/> (créé au premier appel) pour le rider <paramref name="rig"/>.</summary>
        public static ShowcaseBackdrop For(Camera camera, RiderRig rig)
        {
            if (camera == null || rig == null) return null;
            var backdrop = camera.GetComponent<ShowcaseBackdrop>();
            if (backdrop == null) backdrop = camera.gameObject.AddComponent<ShowcaseBackdrop>();
            backdrop._camera = camera;
            backdrop._rig = rig;
            return backdrop;
        }

        /// <summary>
        /// Cadrage de chaque fond : point d'appui (où se posent les pieds du rider) et grossissement permis pour l'y
        /// amener. L'estrade de la personnalisation est sous le rider, qui est à gauche de l'écran (grille à droite).
        /// </summary>
        private static Framing FramingOf(string image)
        {
            switch (image)
            {
                case "bg_customize": return new Framing { Anchor = new Vector2(0.5f, 0.79f), Zoom = 1.2f };
                case "bg_shop": return new Framing { Anchor = new Vector2(0.45f, 0.9f), Zoom = 1f };
                default: return new Framing { Anchor = new Vector2(0.5f, 0.84f), Zoom = 1f };
            }
        }

        /// <summary>Affiche le fond <paramref name="image"/> derrière le rider ; null le retire (décor 3D).</summary>
        public void Show(string image)
        {
            if (string.IsNullOrEmpty(image)) image = null;
            if (image == _image) return;
            _image = image;
            if (image == null || _failed || !EnsureBuilt())
            {
                Deactivate();
                return;
            }
            var texture = Resources.Load<Texture2D>("UI/" + image);
            if (texture == null)
            {
                Debug.LogWarning("[SnowRush] Fond des menus introuvable : Resources/UI/" + image, this);
                Deactivate();
                return;
            }
            _plateMaterial.mainTexture = texture;
            _framing = FramingOf(image);
            Activate();
        }

        private void Activate()
        {
            if (!_active)
            {
                _active = true;
                _savedMask = _camera.cullingMask;
                _savedClear = _camera.clearFlags;
                _savedBackground = _camera.backgroundColor;
                if (_volumes == null) _volumes = FindAnyObjectByType<QualityVolumes>();
                _layerCheck = 0f;
            }
            // Ni décor ni ciel : seulement le rider, sur le fond.
            _camera.cullingMask = 1 << RiderLighting.RiderLayer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.62f, 0.72f, 0.84f, 1f);
            if (_volumes != null) _volumes.Suspended = true;
            _plate.gameObject.SetActive(true);
            _shadow.gameObject.SetActive(true);
            Place();
        }

        private void Deactivate()
        {
            if (!_active) return;
            _active = false;
            if (_camera != null)
            {
                _camera.cullingMask = _savedMask;
                _camera.clearFlags = _savedClear;
                _camera.backgroundColor = _savedBackground;
            }
            if (_volumes != null) _volumes.Suspended = false;
            if (_plate != null) _plate.gameObject.SetActive(false);
            if (_shadow != null) _shadow.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!_active) return;
            if (_camera == null || _rig == null)
            {
                Deactivate();
                return;
            }
            // Objets ajoutés au rider depuis (planche, accessoire) : sur son calque, sinon la caméra ne les verrait pas.
            _layerCheck -= Time.unscaledDeltaTime;
            if (_layerCheck <= 0f)
            {
                _layerCheck = 0.25f;
                int layer = RiderLighting.RiderLayer;
                _rig.GetComponentsInChildren(true, _riderRenderers);
                foreach (var r in _riderRenderers)
                    if (r.gameObject.layer != layer) r.gameObject.layer = layer;
            }
            Place();
        }

        /// <summary>Plaque à la taille du champ de la caméra, image cadrée sur les pieds du rider ; ombre sous la planche.</summary>
        private void Place()
        {
            float near = _camera.nearClipPlane, far = _camera.farClipPlane;
            float distance = Mathf.Clamp(far * 0.5f, near * 4f, 200f);
            float height = _camera.orthographic
                ? 2f * _camera.orthographicSize
                : 2f * distance * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            _plate.localPosition = new Vector3(0f, 0f, distance);
            _plate.localRotation = Quaternion.identity;
            _plate.localScale = new Vector3(height * _camera.aspect * 1.02f, height * 1.02f, 1f);

            // Remplissage : part visible de l'image (largeur, hauteur), puis décalage pour amener le point d'appui
            // sous les pieds, dans la limite de l'image.
            var texture = _plateMaterial.mainTexture;
            float imageAspect = texture != null && texture.height > 0 ? texture.width / (float)texture.height : 16f / 9f;
            float screenAspect = Mathf.Max(0.1f, _camera.aspect);
            float zoom = Mathf.Max(1f, _framing.Zoom);
            float visibleW = screenAspect >= imageAspect ? 1f : screenAspect / imageAspect;
            float visibleH = screenAspect >= imageAspect ? imageAspect / screenAspect : 1f;
            visibleW /= zoom;
            visibleH /= zoom;
            Vector3 feet = _rig.board != null ? _rig.board.position : _rig.transform.position;
            Vector3 view = _camera.WorldToViewportPoint(feet);
            float fx = view.z > 0f ? Mathf.Clamp01(view.x) : 0.5f;
            float fy = view.z > 0f ? 1f - Mathf.Clamp01(view.y) : 0.8f; // depuis le haut
            float left = Mathf.Clamp(_framing.Anchor.x - fx * visibleW, 0f, 1f - visibleW);
            float top = Mathf.Clamp(_framing.Anchor.y - fy * visibleH, 0f, 1f - visibleH);
            _plateMaterial.mainTextureScale = new Vector2(visibleW, visibleH);
            _plateMaterial.mainTextureOffset = new Vector2(left, 1f - top - visibleH);

            // Ombre de contact : ellipse douce dans le plan de la planche, juste dessous.
            var board = _rig.board != null ? _rig.board : _rig.transform;
            _shadow.position = board.position - board.up * (_rig.boardThickness * 0.5f + 0.012f);
            _shadow.rotation = board.rotation * Quaternion.Euler(90f, 0f, 0f);
            _shadow.localScale = new Vector3(0.95f, 2.1f, 1f);
        }

        private bool EnsureBuilt()
        {
            if (_plateMaterial != null) return true;
            if (_camera == null || _rig == null) return false;
            var shader = Resources.Load<Shader>(ShaderResource);
            if (shader == null) shader = Shader.Find("SnowRush/Showcase Backdrop");
            if (shader == null || !shader.isSupported)
            {
                _failed = true;
                Debug.LogWarning("[SnowRush] Shader du fond des menus introuvable (Resources/" + ShaderResource +
                                 ") : les menus gardent le décor 3D derrière le rider.", this);
                return false;
            }

            _quad = BuildQuad();
            int layer = RiderLighting.RiderLayer;

            _plateMaterial = new Material(shader) { name = "Fond des menus", renderQueue = 2501 };
            _plate = NewQuadObject("Fond des menus", _camera.transform, _plateMaterial, layer);

            _shadowTexture = BuildShadowTexture();
            _shadowMaterial = new Material(shader) { name = "Ombre du rider (menus)", renderQueue = 2502, mainTexture = _shadowTexture };
            _shadowMaterial.color = new Color(0f, 0.02f, 0.06f, ShadowAlpha);
            _shadowMaterial.SetFloat("_ZWrite", 0f);
            _shadowMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _shadowMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _shadow = NewQuadObject("Ombre du rider (menus)", _camera.transform, _shadowMaterial, layer);
            return true;
        }

        private Transform NewQuadObject(string name, Transform parent, Material material, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quad;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            go.SetActive(false);
            return go.transform;
        }

        /// <summary>Carré de côté 1 centré (plan XY, face vers -Z), UV de 0 à 1.</summary>
        private static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "SnowRush_BackdropQuad" };
            mesh.vertices = new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f),
            };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1f, 1f, 0.01f));
            return mesh;
        }

        /// <summary>Ombre ronde et douce : opaque au centre, nulle au bord (étirée en ellipse par la plaque).</summary>
        private static Texture2D BuildShadowTexture()
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SnowRush_ContactShadow",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = (1f - d * d) * (1f - d * d);
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDisable() => Deactivate();

        private void OnDestroy()
        {
            Deactivate();
            if (_plate != null) Destroy(_plate.gameObject);
            if (_shadow != null) Destroy(_shadow.gameObject);
            if (_plateMaterial != null) Destroy(_plateMaterial);
            if (_shadowMaterial != null) Destroy(_shadowMaterial);
            if (_shadowTexture != null) Destroy(_shadowTexture);
            if (_quad != null) Destroy(_quad);
        }
    }
}
