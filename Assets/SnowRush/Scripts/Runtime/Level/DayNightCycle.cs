using System;
using SnowRush.Core;
using SnowRush.Game;
using SnowRush.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace SnowRush.Level
{
    /// <summary>Éclairage d'un moment de la journée : soleil (ou lune), ambiance, brouillard, reflets, effets.</summary>
    [Serializable]
    public struct LightingPreset
    {
        [Tooltip("Hauteur de l'astre au-dessus de l'horizon (degrés).")]
        public float elevation;
        [Tooltip("Cap de la lumière (degrés) : direction dans laquelle elle avance (0 = vers le bas de la piste).")]
        public float yaw;
        public Color lightColor;
        public float lightIntensity;
        [Range(0f, 1f)] public float shadowStrength;
        [Tooltip("Lumière ambiante : ciel, horizon, sol (couleurs sRGB, comme dans la fenêtre Lighting).")]
        public Color ambientSky;
        public Color ambientEquator;
        public Color ambientGround;
        public Color fogColor;
        public float fogStart;
        public float fogEnd;
        [Tooltip("Intensité des reflets du ciel (la neige brillante reflète le ciel du jour, calculé à la génération).")]
        [Range(0f, 1f)] public float reflections;
        [Tooltip("Teinte des effets non éclairés : flocons, gerbes de neige, traits de vitesse.")]
        public Color effectTint;

        public static LightingPreset Lerp(in LightingPreset a, in LightingPreset b, float t)
        {
            t = Mathf.Clamp01(t);
            return new LightingPreset
            {
                elevation = Mathf.Lerp(a.elevation, b.elevation, t),
                yaw = Mathf.LerpAngle(a.yaw, b.yaw, t),
                lightColor = Color.Lerp(a.lightColor, b.lightColor, t),
                lightIntensity = Mathf.Lerp(a.lightIntensity, b.lightIntensity, t),
                shadowStrength = Mathf.Lerp(a.shadowStrength, b.shadowStrength, t),
                ambientSky = Color.Lerp(a.ambientSky, b.ambientSky, t),
                ambientEquator = Color.Lerp(a.ambientEquator, b.ambientEquator, t),
                ambientGround = Color.Lerp(a.ambientGround, b.ambientGround, t),
                fogColor = Color.Lerp(a.fogColor, b.fogColor, t),
                fogStart = Mathf.Lerp(a.fogStart, b.fogStart, t),
                fogEnd = Mathf.Lerp(a.fogEnd, b.fogEnd, t),
                reflections = Mathf.Lerp(a.reflections, b.reflections, t),
                effectTint = Color.Lerp(a.effectTint, b.effectTint, t),
            };
        }

        /// <summary>Direction vers l'astre (opposée à celle de la lumière).</summary>
        public Vector3 TowardLight => -(Quaternion.Euler(elevation, yaw, 0f) * Vector3.forward);
    }

    /// <summary>
    /// Cycle jour/nuit du décor. Le réglage des paramètres (<see cref="TimeOfDayMode"/>) choisit : selon l'heure du
    /// téléphone (soleil calculé pour la date et l'heure locales, voir <see cref="DayCycle"/>), toujours le jour ou
    /// toujours la nuit. Une carte peut imposer la nuit (<see cref="ForceNight"/>).
    ///
    /// Le jour est l'éclairage de la scène tel que généré (soleil, ambiance, brouillard) ; le crépuscule et la nuit
    /// sont réglés ici. Entre les deux, tout est interpolé : soleil bas et orangé, puis lune bleutée, ciel étoilé
    /// (shader « SnowRush/Sky Day Night »), brouillard sombre, post-traitement de nuit, projecteurs allumés
    /// (<see cref="NightChanged"/>). En automatique, l'heure est relue toutes les <see cref="autoRefreshSeconds"/> s.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [Tooltip("Matériau du ciel (shader SnowRush/Sky Day Night). Une copie est utilisée en jeu.")]
        [SerializeField] private Material sky;
        [SerializeField] private QualityVolumes postProcess;
        [Tooltip("Matériaux non éclairés assombris la nuit (particules de neige...). Couleurs d'origine rendues à la fin du jeu.")]
        [SerializeField] private Material[] unlitEffects = new Material[0];
        [Tooltip("En automatique : intervalle de relecture de l'heure (s).")]
        [SerializeField] private float autoRefreshSeconds = 20f;
        [Tooltip("Réglage en jeu : force une part de nuit (0 = jour, 0,5 = crépuscule, 1 = nuit). -1 = désactivé.")]
        [Range(-1f, 1f)] [SerializeField] private float previewNight = -1f;

        [Header("Crépuscule et nuit (le jour = éclairage de la scène)")]
        [SerializeField] private LightingPreset dusk = new LightingPreset
        {
            elevation = 9f, yaw = 220f,
            lightColor = new Color(1f, 0.6f, 0.36f), lightIntensity = 0.85f, shadowStrength = 0.8f,
            ambientSky = new Color(0.42f, 0.42f, 0.62f), ambientEquator = new Color(0.66f, 0.5f, 0.5f),
            ambientGround = new Color(0.36f, 0.33f, 0.4f),
            fogColor = new Color(0.5f, 0.42f, 0.52f), fogStart = 100f, fogEnd = 2400f,
            reflections = 0.45f, effectTint = new Color(0.85f, 0.72f, 0.75f),
        };
        [SerializeField] private LightingPreset night = new LightingPreset
        {
            elevation = 30f, yaw = 70f,
            lightColor = new Color(0.55f, 0.66f, 1f), lightIntensity = 0.4f, shadowStrength = 0.6f,
            ambientSky = new Color(0.13f, 0.17f, 0.3f), ambientEquator = new Color(0.1f, 0.13f, 0.22f),
            ambientGround = new Color(0.08f, 0.1f, 0.16f),
            fogColor = new Color(0.045f, 0.06f, 0.11f), fogStart = 40f, fogEnd = 1100f,
            reflections = 0.12f, effectTint = new Color(0.32f, 0.38f, 0.52f),
        };

        private static readonly int NightId = Shader.PropertyToID("_Night");
        private static readonly int SunDirId = Shader.PropertyToID("_SunDir");
        private static readonly int MoonDirId = Shader.PropertyToID("_MoonDir");
        private static readonly int NightHorizonId = Shader.PropertyToID("_NightHorizon");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private LightingPreset _day;
        private Material _skyInstance;
        private Material _skyBefore;
        private Color[] _effectColors;
        private TimeOfDayMode _mode;
        private bool _forceNight;
        private bool _applied;
        private float _timer;

        /// <summary>Cycle de la scène (le dernier activé).</summary>
        public static DayNightCycle Current { get; private set; }

        /// <summary>Appelé après chaque changement d'éclairage, avec la part de nuit (0 = jour, 1 = nuit).</summary>
        public event Action<float> NightChanged;

        /// <summary>Part de nuit appliquée : 0 = plein jour, 1 = nuit.</summary>
        public float NightAmount { get; private set; }

        /// <summary>Nuit tombée : projecteurs allumés, post-traitement de nuit.</summary>
        public bool IsNight => NightAmount >= 0.5f;

        /// <summary>Réglage du joueur (paramètres).</summary>
        public TimeOfDayMode Mode
        {
            get => _mode;
            set
            {
                if (_mode == value) return;
                _mode = value;
                Refresh();
            }
        }

        /// <summary>Nuit imposée par la carte (map Nuit), quel que soit le réglage.</summary>
        public bool ForceNight
        {
            get => _forceNight;
            set
            {
                if (_forceNight == value) return;
                _forceNight = value;
                Refresh();
            }
        }

        /// <summary>Moment affiché dans les paramètres : « jour », « crépuscule », « nuit » ou « aube ».</summary>
        public string Moment => DayCycle.Describe(NightAmount, DateTime.Now.Hour < 12);

        private TimeOfDayMode EffectiveMode => _forceNight ? TimeOfDayMode.Night : _mode;

        private void Awake()
        {
            if (sun == null) sun = RenderSettings.sun;
            if (postProcess == null) postProcess = FindAnyObjectByType<QualityVolumes>();
            _day = CaptureScene();
            _mode = ProfileStore.Profile.DayNight;

            if (sky != null)
            {
                _skyBefore = RenderSettings.skybox;
                _skyInstance = new Material(sky) { name = sky.name + " (jeu)" };
                _skyInstance.SetVector(SunDirId, dusk.TowardLight);
                _skyInstance.SetVector(MoonDirId, night.TowardLight);
                _skyInstance.SetColor(NightHorizonId, night.fogColor);
                RenderSettings.skybox = _skyInstance;
            }

            if (unlitEffects == null) unlitEffects = new Material[0];
            _effectColors = new Color[unlitEffects.Length];
            for (int i = 0; i < unlitEffects.Length; i++)
                _effectColors[i] = unlitEffects[i] != null ? EffectColor(unlitEffects[i]) : Color.white;
        }

        private void OnEnable()
        {
            Current = this;
            Refresh();
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void OnDestroy()
        {
            // Les matériaux d'effets sont des assets : leurs couleurs d'origine sont rendues (sinon, dans l'éditeur, la
            // teinte de nuit resterait enregistrée après Play).
            if (unlitEffects != null && _effectColors != null)
                for (int i = 0; i < unlitEffects.Length && i < _effectColors.Length; i++)
                    if (unlitEffects[i] != null) SetEffectColor(unlitEffects[i], _effectColors[i]);
            if (_skyInstance != null)
            {
                if (RenderSettings.skybox == _skyInstance) RenderSettings.skybox = _skyBefore;
                Destroy(_skyInstance);
            }
        }

        private void OnValidate()
        {
            // Réglage dans l'inspecteur pendant le jeu : l'éclairage suit immédiatement.
            if (Application.isPlaying && _effectColors != null) Apply(ComputeNight());
        }

        private void Update()
        {
            if (EffectiveMode != TimeOfDayMode.Auto || previewNight >= 0f) return;
            _timer += Time.unscaledDeltaTime;
            if (_timer < autoRefreshSeconds) return;
            _timer = 0f;
            Refresh();
        }

        /// <summary>Recalcule le moment de la journée et l'applique s'il a changé.</summary>
        public void Refresh()
        {
            if (_effectColors == null) return; // pas encore initialisé (Awake)
            float n = ComputeNight();
            if (_applied && Mathf.Abs(n - NightAmount) < 1e-3f) return;
            Apply(n);
        }

        private float ComputeNight()
        {
            if (previewNight >= 0f) return previewNight;
            var now = DateTime.Now;
            bool dst = false;
            try
            {
                dst = TimeZoneInfo.Local.IsDaylightSavingTime(now);
            }
            catch (Exception)
            {
                // Fuseau horaire illisible sur l'appareil : heure d'hiver.
            }
            return DayCycle.NightAmount(EffectiveMode, now, dst);
        }

        private void Apply(float n)
        {
            n = Mathf.Clamp01(n);
            var p = n <= 0.5f ? LightingPreset.Lerp(_day, dusk, n * 2f) : LightingPreset.Lerp(dusk, night, n * 2f - 1f);
            if (sun != null)
            {
                sun.color = p.lightColor;
                sun.intensity = p.lightIntensity;
                sun.shadowStrength = p.shadowStrength;
                sun.transform.rotation = Quaternion.Euler(p.elevation, p.yaw, 0f);
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = p.ambientSky;
            RenderSettings.ambientEquatorColor = p.ambientEquator;
            RenderSettings.ambientGroundColor = p.ambientGround;
            RenderSettings.fogColor = p.fogColor;
            RenderSettings.fogStartDistance = p.fogStart;
            RenderSettings.fogEndDistance = p.fogEnd;
            RenderSettings.reflectionIntensity = p.reflections;
            if (_skyInstance != null) _skyInstance.SetFloat(NightId, n);
            if (postProcess != null) postProcess.Night = n >= 0.5f;
            for (int i = 0; i < unlitEffects.Length; i++)
                if (unlitEffects[i] != null) SetEffectColor(unlitEffects[i], _effectColors[i] * p.effectTint);

            NightAmount = n;
            _applied = true;
            NightChanged?.Invoke(n);
        }

        /// <summary>Le jour : l'éclairage de la scène générée (soleil, ambiance, brouillard, reflets).</summary>
        private LightingPreset CaptureScene()
        {
            var p = new LightingPreset
            {
                elevation = 48f, yaw = 220f,
                lightColor = Color.white, lightIntensity = 1f, shadowStrength = 0.85f,
                ambientSky = RenderSettings.ambientSkyColor,
                ambientEquator = RenderSettings.ambientEquatorColor,
                ambientGround = RenderSettings.ambientGroundColor,
                fogColor = RenderSettings.fogColor,
                fogStart = RenderSettings.fogStartDistance,
                fogEnd = RenderSettings.fogEndDistance,
                reflections = RenderSettings.reflectionIntensity,
                effectTint = Color.white,
            };
            if (sun != null)
            {
                var euler = sun.transform.rotation.eulerAngles;
                p.elevation = euler.x > 180f ? euler.x - 360f : euler.x;
                p.yaw = euler.y;
                p.lightColor = sun.color;
                p.lightIntensity = sun.intensity;
                p.shadowStrength = sun.shadowStrength;
            }
            return p;
        }

        private static Color EffectColor(Material m)
        {
            if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId);
            return m.HasProperty(ColorId) ? m.GetColor(ColorId) : Color.white;
        }

        private static void SetEffectColor(Material m, Color c)
        {
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
            else if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }
    }
}
