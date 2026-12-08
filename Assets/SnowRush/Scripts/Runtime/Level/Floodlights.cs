using System;
using System.Collections.Generic;
using SnowRush.Core;
using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Projecteurs de piste : ils s'allument quand la nuit tombe (<see cref="DayNightCycle.NightChanged"/>) et
    /// s'éteignent le jour.
    ///
    /// Aucune lumière temps réel (trop coûteux sur téléphone avec des dizaines de mâts) : chaque image, les
    /// <see cref="MaxLights"/> mâts les plus proches de ce que regarde la caméra sont transmis au shader de la neige
    /// (variables globales _FloodLights, _FloodTints, _FloodCount), qui calcule les flaques de lumière par sommet.
    /// Les mâts en limite de sélection s'estompent (pas de flaque qui apparaît d'un coup).
    /// La nuit, les halos de toutes les lampes sont affichés ; les faisceaux (cônes) seulement sur les mâts retenus,
    /// aux niveaux MOYENNE et HAUTE ; la vitre des lampes s'allume. Le faisceau et le halo prennent la couleur
    /// globale _FloodColor (noire le jour).
    /// </summary>
    [DefaultExecutionOrder(40)]
    public sealed class Floodlights : MonoBehaviour
    {
        /// <summary>Projecteurs qui éclairent la neige en même temps (= FLOOD_MAX du shader SnowSparkleOverlay).</summary>
        public const int MaxLights = 16;

        [SerializeField] private DayNightCycle cycle;
        [Tooltip("Couleur des projecteurs (sRGB) : blanc chaud.")]
        [SerializeField] private Color color = new Color(1f, 0.88f, 0.7f);
        [Tooltip("Intensité des flaques de lumière sur la neige.")]
        [SerializeField] private float intensity = 1.6f;
        [Tooltip("Part de nuit (0 = jour, 0,5 = crépuscule, 1 = nuit) où les projecteurs commencent à s'allumer (x) " +
                 "et où ils sont pleinement allumés (y).")]
        [SerializeField] private Vector2 switchOn = new Vector2(0.3f, 0.6f);
        [Tooltip("Les mâts retenus sont les plus proches d'un point situé à cette distance devant la caméra (m).")]
        [SerializeField] private float lookAhead = 80f;
        [Tooltip("Fondu des mâts en limite de sélection (m).")]
        [SerializeField] private float selectionFade = 40f;
        [Tooltip("Vitre des lampes (matériau non éclairé commun à tous les mâts). Couleur d'origine rendue à la fin du jeu.")]
        [SerializeField] private Material lensMaterial;
        [Tooltip("Vitre éteinte (sRGB).")]
        [SerializeField] private Color lensOff = new Color(0.3f, 0.32f, 0.35f);
        [Tooltip("Éclat de la vitre allumée (au-dessus de 1, le bloom la fait rayonner).")]
        [SerializeField] private float lensOnIntensity = 6f;
        [Tooltip("Test : projecteurs allumés même en plein jour.")]
        [SerializeField] private bool alwaysOn;

        private static readonly List<FloodlightMast> Masts = new List<FloodlightMast>(128);
        private static readonly int LightsId = Shader.PropertyToID("_FloodLights");
        private static readonly int TintsId = Shader.PropertyToID("_FloodTints");
        private static readonly int CountId = Shader.PropertyToID("_FloodCount");
        private static readonly int ColorId = Shader.PropertyToID("_FloodColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly Vector4[] _lights = new Vector4[MaxLights];
        private readonly Vector4[] _tints = new Vector4[MaxLights];
        private readonly Vector4[] _candidates = new Vector4[MaxLights + 1];
        private readonly int[] _best = new int[MaxLights + 1];
        private readonly float[] _bestDistance = new float[MaxLights + 1];
        private DayNightCycle _cycle;
        private Color _lensBefore;
        private bool _lensSaved;
        private float _level = -1f;

        /// <summary>Vrai quand les projecteurs sont allumés (même partiellement, au crépuscule).</summary>
        public static bool Lit { get; private set; }

        /// <summary>Appelé quand les projecteurs s'allument ou s'éteignent.</summary>
        public static event Action<bool> LitChanged;

        /// <summary>Mâts actifs dans la scène.</summary>
        public static int MastCount => Masts.Count;

        /// <summary>Niveau d'allumage (0 = éteints, 1 = pleinement allumés).</summary>
        public float Level => Mathf.Max(_level, 0f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            // Rechargement du domaine désactivé dans l'éditeur : rien ne doit rester de la partie précédente.
            Masts.Clear();
            Lit = false;
            LitChanged = null;
        }

        internal static void Register(FloodlightMast mast)
        {
            Masts.Add(mast);
            mast.Show(Lit, false); // le faisceau arrive avec la sélection suivante
        }

        internal static void Unregister(FloodlightMast mast)
        {
            Masts.Remove(mast);
            mast.Show(false, false);
        }

        // ------------------------------------------------------------------ Cycle de vie

        private void OnEnable()
        {
            _cycle = cycle != null ? cycle : (DayNightCycle.Current != null ? DayNightCycle.Current : FindAnyObjectByType<DayNightCycle>());
            if (_cycle != null) _cycle.NightChanged += OnNightChanged;
            if (lensMaterial != null && !_lensSaved)
            {
                _lensBefore = lensMaterial.GetColor(BaseColorId);
                _lensSaved = true;
            }
            _level = -1f;
            OnNightChanged(_cycle != null ? _cycle.NightAmount : 0f);
        }

        private void OnDisable()
        {
            if (_cycle != null) _cycle.NightChanged -= OnNightChanged;
            SetLevel(0f);
            if (lensMaterial != null && _lensSaved) lensMaterial.SetColor(BaseColorId, _lensBefore);
        }

        private void OnValidate()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            _level = -1f;
            OnNightChanged(_cycle != null ? _cycle.NightAmount : 0f);
        }

        private void OnNightChanged(float night)
        {
            float t = Mathf.InverseLerp(switchOn.x, Mathf.Max(switchOn.y, switchOn.x + 0.01f), night);
            SetLevel(alwaysOn ? 1f : Mathf.SmoothStep(0f, 1f, t));
        }

        private void SetLevel(float level)
        {
            level = Mathf.Clamp01(level);
            if (Mathf.Abs(level - _level) < 1e-4f) return;
            _level = level;
            bool lit = level > 1e-3f;

            // Faisceaux et halos : couleur globale (non éclairés, additifs : noirs = invisibles).
            Shader.SetGlobalVector(ColorId, (Vector4)(color.linear * level));
            if (lensMaterial != null)
            {
                // SetVector : valeurs linéaires transmises telles quelles (SetColor les convertirait, HDR compris).
                Color on = color.linear * lensOnIntensity;
                lensMaterial.SetVector(BaseColorId, (Vector4)Color.Lerp(lensOff.linear, on, level));
            }
            if (!lit) Shader.SetGlobalFloat(CountId, 0f);

            if (lit == Lit) return;
            Lit = lit;
            foreach (var mast in Masts) mast.Show(lit, false);
            LitChanged?.Invoke(lit);
        }

        // ------------------------------------------------------------------ Sélection des mâts proches

        private void LateUpdate()
        {
            if (!Lit) return;
            var cam = Camera.main;
            if (cam == null) return;
            Transform ct = cam.transform;
            Vector3 forward = ct.forward;
            forward.y = 0f;
            Vector3 focus = ct.position + (forward.sqrMagnitude > 1e-6f ? forward.normalized * lookAhead : Vector3.zero);

            // Les MaxLights + 1 plus proches, triés (le suivant des retenus donne la limite du fondu).
            int found = 0;
            for (int i = 0; i < Masts.Count; i++)
            {
                Vector4 l = Masts[i].WorldLight;
                float dx = l.x - focus.x, dz = l.z - focus.z;
                float d = dx * dx + dz * dz;
                if (found < MaxLights + 1) found++;
                else if (d >= _bestDistance[MaxLights]) continue;
                int j = found - 1;
                while (j > 0 && _bestDistance[j - 1] > d)
                {
                    _bestDistance[j] = _bestDistance[j - 1];
                    _best[j] = _best[j - 1];
                    _candidates[j] = _candidates[j - 1];
                    j--;
                }
                _bestDistance[j] = d;
                _best[j] = i;
                _candidates[j] = l;
            }

            int count = Mathf.Min(found, MaxLights);
            bool fade = found > MaxLights;
            float limit = fade ? Mathf.Sqrt(_bestDistance[MaxLights]) : 0f;
            float fadeLength = Mathf.Max(selectionFade, 0.01f);
            Vector4 tint = (Vector4)(color.linear * (intensity * _level));
            int frame = Time.frameCount;
            for (int k = 0; k < count; k++)
            {
                float w = fade ? Mathf.Clamp01((limit - Mathf.Sqrt(_bestDistance[k])) / fadeLength) : 1f;
                _lights[k] = _candidates[k];
                _tints[k] = tint * w;
                Masts[_best[k]].SelectedFrame = frame;
            }
            for (int k = count; k < MaxLights; k++)
            {
                _lights[k] = Vector4.zero;
                _tints[k] = Vector4.zero;
            }
            Shader.SetGlobalVectorArray(LightsId, _lights);
            Shader.SetGlobalVectorArray(TintsId, _tints);
            Shader.SetGlobalFloat(CountId, count);

            // Faisceaux : mâts retenus seulement (le shader du cône les efface bien avant la limite de sélection).
            bool beams = GraphicsQuality.Current >= GraphicsQuality.Medium;
            foreach (var mast in Masts) mast.Show(true, beams && mast.SelectedFrame == frame);
        }
    }
}
