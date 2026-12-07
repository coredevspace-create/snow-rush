using SnowRush.Core;
using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Légère chute de neige autour de la caméra (particules en espace monde : les flocons
    /// défilent quand on avance, ce qui renforce la sensation de vitesse). Budget réglable, réduit selon la
    /// qualité graphique (<see cref="GraphicsQuality.ParticleDensity"/>).
    /// </summary>
    public sealed class AmbientSnowfall : MonoBehaviour
    {
        [SerializeField] private Transform follow;
        [SerializeField] private Material flakeMaterial;
        [SerializeField] private float rate = 140f;
        [SerializeField] private int maxParticles = 600;
        [SerializeField] private Vector3 area = new Vector3(45f, 70f, 1f); // boîte tournée de 90° : X = largeur, Y = profondeur
        [SerializeField] private float heightAbove = 14f;
        [SerializeField] private float forwardOffset = 25f;

        private ParticleSystem _ps;

        private void Awake()
        {
            if (follow == null && Camera.main != null) follow = Camera.main.transform;
            _ps = gameObject.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _ps.main;
            main.duration = 5f;
            main.loop = true;
            main.startLifetime = 6f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
            main.startColor = new Color(1f, 1f, 1f, 0.85f);
            main.gravityModifier = 0.08f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;

            var emission = _ps.emission;
            emission.rateOverTime = rate;

            var shape = _ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
            shape.rotation = new Vector3(90f, 0f, 0f);

            var noise = _ps.noise;
            noise.enabled = true;
            noise.strength = 0.4f;
            noise.frequency = 0.3f;

            // Les flocons s'étirent avec la vitesse de la caméra : à 80 km/h ils filent en traits.
            var r = GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch;
            r.lengthScale = 1f;
            r.velocityScale = 0f;
            r.cameraVelocityScale = 0.025f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (flakeMaterial != null) r.sharedMaterial = flakeMaterial;
            ApplyQuality(GraphicsQuality.Current);
            _ps.Play();
        }

        private void OnEnable() => GraphicsQuality.Changed += ApplyQuality;
        private void OnDisable() => GraphicsQuality.Changed -= ApplyQuality;

        private void ApplyQuality(int tier)
        {
            if (_ps == null) return;
            float density = GraphicsQuality.ParticleDensity;
            var main = _ps.main;
            main.maxParticles = Mathf.Max(50, Mathf.RoundToInt(maxParticles * density));
            var emission = _ps.emission;
            emission.rateOverTime = rate * density;
            var noise = _ps.noise;
            noise.enabled = tier > GraphicsQuality.Low; // le bruit coûte du processeur sur un petit téléphone
        }

        private void LateUpdate()
        {
            if (follow == null) return;
            Vector3 fwd = Vector3.ProjectOnPlane(follow.forward, Vector3.up).normalized;
            transform.position = follow.position + Vector3.up * heightAbove + fwd * forwardOffset;
            transform.rotation = Quaternion.LookRotation(fwd.sqrMagnitude > 0f ? fwd : Vector3.forward);
        }
    }
}
