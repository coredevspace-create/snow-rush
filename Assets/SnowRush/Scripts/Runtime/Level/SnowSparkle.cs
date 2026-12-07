using SnowRush.Core;
using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Scintillement de la neige : ajoute le matériau « SnowRush/Snow Sparkle Overlay » comme second matériau du
    /// rendu (la surface est redessinée par-dessus en mode additif). Seulement à partir du niveau de qualité
    /// <see cref="minimumTier"/> : le terrain est dessiné une fois de plus, ce qui coûte sur un petit téléphone.
    /// Réglages du scintillement : directement dans le matériau SnowSparkle (intensité, finesse, distance).
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class SnowSparkle : MonoBehaviour
    {
        [SerializeField] private Material overlay;
        [Tooltip("Niveau de qualité minimal (0 = BASSE, 1 = MOYENNE, 2 = HAUTE).")]
        [Range(0, 2)] [SerializeField] private int minimumTier = GraphicsQuality.Medium;

        private MeshRenderer _renderer;
        private Material _base;

        public Material Overlay { get => overlay; set { overlay = value; Apply(GraphicsQuality.Current); } }

        private void OnEnable()
        {
            _renderer = GetComponent<MeshRenderer>();
            if (_base == null) _base = _renderer.sharedMaterial;
            GraphicsQuality.Changed += Apply;
            Apply(GraphicsQuality.Current);
        }

        private void OnDisable()
        {
            GraphicsQuality.Changed -= Apply;
            if (_renderer != null && _base != null) _renderer.sharedMaterials = new[] { _base };
        }

        private void Apply(int tier)
        {
            if (_renderer == null || _base == null) return;
            bool on = overlay != null && tier >= minimumTier;
            _renderer.sharedMaterials = on ? new[] { _base, overlay } : new[] { _base };
        }
    }
}
