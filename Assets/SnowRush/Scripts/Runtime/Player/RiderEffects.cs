using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Effets de neige du rider : gerbe de poudreuse dans les virages, nuage à la réception,
    /// traces de planche dans la neige. Les systèmes de particules sont créés par code avec un
    /// budget de particules réglable selon la qualité graphique (Phase 7 : profils par appareil).
    /// </summary>
    public sealed class RiderEffects : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private RiderRig rig;
        [SerializeField] private Material snowParticleMaterial;
        [SerializeField] private Material trackMaterial;

        [Header("Budget")]
        [SerializeField] private int maxSprayParticles = 220;
        [SerializeField] private float sprayRatePerSpeed = 7f;
        [SerializeField] private float cruiseSprayRate = 0.6f;
        [SerializeField] private int landingBurst = 40;

        [Header("Traces")]
        [SerializeField] private float trackLifetime = 3f;
        [SerializeField] private float trackWidth = 0.26f;

        private ParticleSystem _spray;
        private Transform _sprayTransform;
        private TrailRenderer _track;

        private void Awake()
        {
            if (player == null) player = GetComponentInParent<PlayerController>();
            if (rig == null) rig = GetComponentInChildren<RiderRig>();
            BuildSpray();
            BuildTrack();
        }

        private void OnEnable()
        {
            if (player == null) return;
            player.Landed += OnLanded;
            player.Respawned += OnRespawned;
        }

        private void OnDisable()
        {
            if (player == null) return;
            player.Landed -= OnLanded;
            player.Respawned -= OnRespawned;
        }

        private void BuildSpray()
        {
            var go = new GameObject("SnowSpray");
            go.transform.SetParent(transform, false);
            _sprayTransform = go.transform;
            _spray = go.AddComponent<ParticleSystem>();
            _spray.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _spray.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.42f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(1f, 1f, 1f, 0.9f);
            main.gravityModifier = 0.55f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxSprayParticles;
            main.playOnAwake = true;

            var emission = _spray.emission;
            emission.rateOverTime = 0f;

            var shape = _spray.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 28f;
            shape.radius = 0.18f;

            var color = _spray.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.85f, 0.9f, 1f), 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            var size = _spray.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (snowParticleMaterial != null) renderer.sharedMaterial = snowParticleMaterial;

            _spray.Play();
        }

        private void BuildTrack()
        {
            var go = new GameObject("BoardTrack");
            go.transform.SetParent(transform, false);
            // Le ruban est couché sur la neige : son axe Z local pointe vers le haut.
            go.transform.localPosition = new Vector3(0f, 0.02f, -0.2f);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            _track = go.AddComponent<TrailRenderer>();
            _track.alignment = LineAlignment.TransformZ;
            _track.time = trackLifetime;
            _track.minVertexDistance = 0.35f;
            _track.widthMultiplier = trackWidth;
            _track.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _track.receiveShadows = true;
            _track.numCapVertices = 0;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(new Color(0.72f, 0.8f, 0.93f), 0f), new GradientColorKey(new Color(0.8f, 0.86f, 0.96f), 1f) },
                new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0.4f, 0.7f), new GradientAlphaKey(0f, 1f) });
            _track.colorGradient = g;
            if (trackMaterial != null) _track.sharedMaterial = trackMaterial;
        }

        private void LateUpdate()
        {
            if (player == null || player.Simulation == null) return;
            var sim = player.Simulation;
            bool grounded = sim.Phase == RiderPhase.Grounded;

            _track.emitting = grounded;

            // Gerbe projetée vers l'extérieur du virage, vers l'arrière et vers le haut.
            Vector3 v = player.Velocity;
            float speed = v.magnitude;
            Vector3 right = transform.right;
            float side = Mathf.Sign(sim.LeanAngle);
            Vector3 dir = (-v.normalized * 0.45f + Vector3.up * 0.55f - right * side * sim.CarveIntensity * 0.8f).normalized;
            _sprayTransform.position = transform.position + Vector3.up * 0.05f - transform.forward * 0.35f;
            if (dir.sqrMagnitude > 1e-4f) _sprayTransform.rotation = Quaternion.LookRotation(dir);

            float surfaceBoost = sim.Surface == SurfaceKind.Powder ? 2.2f : (sim.Surface == SurfaceKind.Ice ? 0.3f : 1f);
            float rate = grounded ? (sim.CarveIntensity * speed * sprayRatePerSpeed + speed * cruiseSprayRate) * surfaceBoost : 0f;
            var emission = _spray.emission;
            emission.rateOverTime = rate;
        }

        private void OnLanded(LandingResult r)
        {
            if (r.IsSmallHop && r.ImpactSpeed < 4f) return;
            int count = Mathf.RoundToInt(landingBurst * Mathf.Clamp01(r.ImpactSpeed / 10f + 0.3f));
            var emit = new ParticleSystem.EmitParams
            {
                position = transform.position + Vector3.up * 0.1f,
                applyShapeToPosition = true,
            };
            _spray.Emit(emit, count);
        }

        private void OnRespawned() => _track.Clear();
    }
}
