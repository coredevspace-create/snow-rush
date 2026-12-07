using SnowRush.Core;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Effets de neige du rider :
    ///   - gerbe fine projetée vers l'extérieur des virages (et vers l'avant quand on freine sur la carre) ;
    ///   - nuage de poudreuse qui reste en suspension derrière les virages serrés, les freinages et les réceptions ;
    ///   - traces de planche persistantes (<see cref="BoardTrails"/>).
    /// Le nombre de particules suit la qualité graphique (<see cref="GraphicsQuality.ParticleDensity"/>).
    /// </summary>
    public sealed class RiderEffects : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private RiderRig rig;
        [SerializeField] private Material snowParticleMaterial;
        [Tooltip("Matériau des traces (shader SnowRush/Board Trail).")]
        [SerializeField] private Material trackMaterial;

        [Header("Gerbe fine")]
        [SerializeField] private int maxSprayParticles = 260;
        [Tooltip("Particules par seconde par m/s de vitesse, en virage appuyé.")]
        [SerializeField] private float sprayRatePerSpeed = 9f;
        [Tooltip("Particules par seconde par m/s de vitesse, en ligne droite.")]
        [SerializeField] private float cruiseSprayRate = 0.5f;
        [Tooltip("Supplément pendant un freinage (par m/s).")]
        [SerializeField] private float brakeSprayRate = 12f;
        [SerializeField] private int landingBurst = 45;

        [Header("Nuage de poudreuse")]
        [SerializeField] private int maxCloudParticles = 90;
        [Tooltip("Bouffées par seconde par m/s de vitesse, en virage appuyé.")]
        [SerializeField] private float cloudRatePerSpeed = 1.6f;
        [SerializeField] private float brakeCloudRate = 2.4f;
        [SerializeField] private int landingCloudBurst = 14;

        private ParticleSystem _spray, _cloud;
        private Transform _sprayTransform, _cloudTransform;
        private BoardTrails _trails;

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (rig == null) rig = GetComponentInChildren<RiderRig>();
            _spray = BuildSpray();
            _sprayTransform = _spray.transform;
            _cloud = BuildCloud();
            _cloudTransform = _cloud.transform;
            _trails = gameObject.AddComponent<BoardTrails>();
            _trails.Material = trackMaterial;
            ApplyQuality(GraphicsQuality.Current);
        }

        private void OnEnable()
        {
            GraphicsQuality.Changed += ApplyQuality;
            if (player == null) return;
            player.Landed += OnLanded;
        }

        private void OnDisable()
        {
            GraphicsQuality.Changed -= ApplyQuality;
            if (player == null) return;
            player.Landed -= OnLanded;
        }

        private void ApplyQuality(int tier)
        {
            float density = GraphicsQuality.ParticleDensity;
            var spray = _spray.main;
            spray.maxParticles = Mathf.Max(20, Mathf.RoundToInt(maxSprayParticles * density));
            var cloud = _cloud.main;
            cloud.maxParticles = Mathf.Max(10, Mathf.RoundToInt(maxCloudParticles * density));
        }

        private ParticleSystem BuildSpray()
        {
            var ps = NewSystem("SnowSpray");
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.34f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.95f);
            main.gravityModifier = 0.6f;
            main.maxParticles = maxSprayParticles;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 30f;
            shape.radius = 0.22f;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Fade(Color.white, new Color(0.86f, 0.91f, 1f), 0.95f, 0.6f));

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.9f));

            // Freinage dans l'air : la neige projetée ralentit vite au lieu de filer comme une balle.
            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 1.2f;
            drag.dampen = 0.12f;

            ps.Play();
            return ps;
        }

        private ParticleSystem BuildCloud()
        {
            var ps = NewSystem("PowderCloud");
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.55f, 1.3f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.97f, 0.98f, 1f, 0.5f);
            main.gravityModifier = 0.04f;
            main.maxParticles = maxCloudParticles;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var color = ps.colorOverLifetime;
            color.enabled = true;
            color.color = new ParticleSystem.MinMaxGradient(Fade(new Color(0.98f, 0.99f, 1f), new Color(0.88f, 0.92f, 1f), 0.55f, 0.35f));

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.7f, 1f, 2.7f));

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var drag = ps.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 0.3f;
            drag.dampen = 0.08f;

            ps.Play();
            return ps;
        }

        private ParticleSystem NewSystem(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = true;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sortingFudge = 1f;
            if (snowParticleMaterial != null) renderer.sharedMaterial = snowParticleMaterial;
            return ps;
        }

        private static Gradient Fade(Color start, Color end, float startAlpha, float midAlpha)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(start, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(midAlpha, 0.4f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        private void LateUpdate()
        {
            if (player == null || player.Simulation == null) return;
            var sim = player.Simulation;
            bool grounded = sim.Phase == RiderPhase.Grounded;

            Vector3 v = player.Velocity;
            float speed = v.magnitude;
            Vector3 travel = speed > 0.5f ? v / speed : transform.forward;
            Vector3 right = transform.right;
            float side = Mathf.Sign(sim.LeanAngle);
            float carve = sim.CarveIntensity;
            float brake = sim.BrakeIntensity;

            // Virage : vers l'extérieur, l'arrière et le haut. Freinage : la carre plantée pousse la neige vers l'aval.
            Vector3 turnDir = -travel * 0.45f + Vector3.up * 0.55f - right * side * carve * 0.85f;
            Vector3 brakeDir = travel * 0.55f + Vector3.up * 0.6f - right * side * 0.35f;
            Vector3 dir = Vector3.Lerp(turnDir, brakeDir, brake).normalized;
            Vector3 edge = transform.position + Vector3.up * 0.05f - right * side * carve * 0.18f;
            _sprayTransform.position = edge - transform.forward * 0.3f * (1f - brake);
            if (dir.sqrMagnitude > 1e-4f) _sprayTransform.rotation = Quaternion.LookRotation(dir);
            _cloudTransform.position = edge + Vector3.up * 0.25f;

            float surface = sim.Surface == SurfaceKind.Powder ? 2.2f : (sim.Surface == SurfaceKind.Ice ? 0.3f : 1f);
            float density = GraphicsQuality.ParticleDensity;
            float sprayRate = 0f, cloudRate = 0f;
            if (grounded)
            {
                sprayRate = (carve * speed * sprayRatePerSpeed + speed * cruiseSprayRate + brake * speed * brakeSprayRate) * surface;
                // Le nuage ne vient qu'avec les virages appuyés (carve au carré) et les freinages.
                cloudRate = (carve * carve * speed * cloudRatePerSpeed + brake * speed * brakeCloudRate) * surface;
            }
            var sprayEmission = _spray.emission;
            sprayEmission.rateOverTime = sprayRate * density;
            var cloudEmission = _cloud.emission;
            cloudEmission.rateOverTime = cloudRate * density;
        }

        private void OnLanded(LandingResult r)
        {
            if (r.IsSmallHop && r.ImpactSpeed < 4f) return;
            float k = Mathf.Clamp01(r.ImpactSpeed / 10f + 0.3f) * GraphicsQuality.ParticleDensity;
            var emit = new ParticleSystem.EmitParams
            {
                position = transform.position + Vector3.up * 0.1f,
                applyShapeToPosition = true,
            };
            _spray.Emit(emit, Mathf.RoundToInt(landingBurst * k));
            emit.position = transform.position + Vector3.up * 0.3f;
            _cloud.Emit(emit, Mathf.RoundToInt(landingCloudBurst * k));
        }
    }
}
