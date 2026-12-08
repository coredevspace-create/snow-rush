using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Un mât d'éclairage de piste. Tant qu'il est actif, il est connu du gestionnaire <see cref="Floodlights"/>, qui
    /// choisit chaque image les plus proches pour dessiner leurs flaques de lumière sur la neige et allume leur faisceau.
    ///
    /// La flaque ne part pas de la lampe : elle part d'un point de lumière (<see cref="lightPoint"/>) placé plus haut et
    /// au-dessus de la piste, pour une flaque large et douce centrée sur la piste (deux mâts face à face éclairent toute
    /// la largeur). Repère du mât : +Y vers le haut, +X vers la piste.
    /// </summary>
    public sealed class FloodlightMast : MonoBehaviour
    {
        /// <summary>Point de lumière par défaut : 30 m vers l'intérieur de la piste, 22 m au-dessus du sol.</summary>
        public static readonly Vector3 DefaultLightPoint = new Vector3(30f, 22f, 0f);

        [Tooltip("Point d'où part la lumière des flaques (repère du mât, +X vers la piste).")]
        public Vector3 lightPoint = DefaultLightPoint;
        [Tooltip("Portée de la lumière depuis ce point (m).")]
        public float range = 45f;
        [Tooltip("Faisceau (cône) : allumé la nuit sur les mâts proches, aux niveaux MOYENNE et HAUTE.")]
        [SerializeField] private Renderer beam;
        [Tooltip("Halo de la lampe : allumé la nuit.")]
        [SerializeField] private Renderer glow;

        /// <summary>Dernière image où ce mât faisait partie des projecteurs retenus (<see cref="Floodlights"/>).</summary>
        internal int SelectedFrame = -1;

        /// <summary>Point de lumière (monde, xyz) et portée (w), comme les attend le shader de la neige.</summary>
        public Vector4 WorldLight
        {
            get
            {
                Vector3 p = transform.TransformPoint(lightPoint);
                return new Vector4(p.x, p.y, p.z, range);
            }
        }

        public Renderer Beam => beam;
        public Renderer Glow => glow;

        /// <summary>
        /// Règle le point de lumière et la portée (repère du mât), et vise le faisceau vers le centre de la flaque
        /// (sol supposé à la hauteur du pied du mât). Le faisceau doit être un enfant direct du mât.
        /// </summary>
        public void Configure(Vector3 point, float lightRange)
        {
            lightPoint = point;
            range = lightRange;
            if (beam == null) return;
            Transform b = beam.transform;
            Vector3 dir = new Vector3(point.x, 0f, point.z) - b.localPosition;
            if (dir.sqrMagnitude > 1e-4f) b.localRotation = Quaternion.FromToRotation(Vector3.down, dir.normalized);
        }

        /// <summary>Renseigne le faisceau et le halo (mâts construits par code).</summary>
        public void SetParts(Renderer beamRenderer, Renderer glowRenderer)
        {
            beam = beamRenderer;
            glow = glowRenderer;
        }

        private void OnEnable() => Floodlights.Register(this);
        private void OnDisable() => Floodlights.Unregister(this);

        internal void Show(bool showGlow, bool showBeam)
        {
            if (glow != null && glow.enabled != showGlow) glow.enabled = showGlow;
            if (beam != null && beam.enabled != showBeam) beam.enabled = showBeam;
        }

        private void OnDrawGizmosSelected()
        {
            var l = WorldLight;
            Gizmos.color = new Color(1f, 0.9f, 0.6f, 0.8f);
            Gizmos.DrawWireSphere(l, 0.5f);
            Gizmos.DrawLine(transform.position, l);
            Gizmos.color = new Color(1f, 0.9f, 0.6f, 0.25f);
            Gizmos.DrawWireSphere(l, l.w);
        }
    }
}
