using SnowRush.Player;
using UnityEngine;

namespace SnowRush.CameraSystem
{
    /// <summary>
    /// Traits de vitesse : de fines particules immobiles dans le monde sont semées devant la caméra, autour de l'axe
    /// de visée (jamais au centre, où se trouve le rider). La caméra fonce dessus : elles filent vers les bords de
    /// l'écran, étirées selon la vitesse de la caméra. Rien sous <see cref="startSpeed"/>, plein effet au plafond.
    /// Coût : quelques dizaines de particules, une seule matière.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class SpeedStreaks : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Material material;
        [Tooltip("Vitesse (m/s) à partir de laquelle les traits apparaissent.")]
        [SerializeField] private float startSpeed = 14f;
        [Tooltip("Vitesse (m/s) de l'effet maximal (plafond de la descente).")]
        [SerializeField] private float fullSpeed = 23.5f;
        [SerializeField] private float maxRate = 60f;
        [Tooltip("Longueur des traits par m/s de la caméra.")]
        [SerializeField] private float stretch = 0.07f;
        [SerializeField] private int maxParticles = 120;

        private ParticleSystem _ps;
        private ParticleSystem.EmitParams _emit;
        private float _pending;

        /// <summary>Intensité réglable (0 = désactivé, option de confort).</summary>
        public float Intensity { get; set; } = 1f;

        public void Configure(PlayerController target, Material mat)
        {
            player = target;
            material = mat;
            if (_ps != null && mat != null) _ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
        }

        private void Awake()
        {
            var go = new GameObject("SpeedStreaks");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.9f;
            main.startSpeed = 0f;
            main.maxParticles = maxParticles;
            var emission = _ps.emission;
            emission.enabled = false; // émission manuelle (Emit), selon la vitesse

            var fade = _ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                             new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 2f;
            r.velocityScale = 0f;
            r.cameraVelocityScale = stretch;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (material != null) r.sharedMaterial = material;
            _ps.Play();
        }

        private void LateUpdate()
        {
            if (player == null || Time.deltaTime <= 0f) return;
            float k = player.IsCrashed ? 0f : Mathf.Clamp01(Mathf.InverseLerp(startSpeed, fullSpeed, player.Speed)) * Mathf.Clamp01(Intensity);
            _pending += maxRate * k * k * SnowRush.Core.GraphicsQuality.ParticleDensity * Time.deltaTime;
            while (_pending >= 1f)
            {
                _pending -= 1f;
                EmitOne(k);
            }
        }

        private void EmitOne(float k)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float radius = Mathf.Lerp(1.8f, 5.5f, Random.value);
            float ahead = Mathf.Lerp(9f, 24f, Random.value);
            var local = new Vector3(Mathf.Cos(angle) * radius * 1.5f, Mathf.Sin(angle) * radius * 0.9f, ahead);
            _emit.position = transform.TransformPoint(local);
            _emit.startSize = Random.Range(0.02f, 0.045f);
            _emit.startColor = new Color(1f, 1f, 1f, 0.25f + 0.4f * k);
            _emit.startLifetime = Random.Range(0.6f, 1f);
            _ps.Emit(_emit, 1);
        }
    }
}
