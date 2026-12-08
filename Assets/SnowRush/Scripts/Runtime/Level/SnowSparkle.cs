using SnowRush.Core;
using UnityEngine;

namespace SnowRush.Level
{
    /// <summary>
    /// Passe de neige ajoutée par-dessus le matériau habituel : le matériau « SnowRush/Snow Sparkle Overlay » devient le
    /// second matériau du rendu (la surface est redessinée en mode additif). Elle dessine :
    ///   - le scintillement de la neige, à partir du niveau de qualité <see cref="SparkleTier"/> (le terrain est dessiné
    ///     une fois de plus, ce qui coûte sur un petit téléphone) ;
    ///   - la nuit, les flaques de lumière des projecteurs (<see cref="Floodlights"/>), à tous les niveaux.
    /// Sans l'un ni l'autre (le jour en BASSE), la passe est retirée.
    /// Réglages du scintillement et de la blancheur sous les projecteurs : dans le matériau SnowSparkle.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class SnowSparkle : MonoBehaviour
    {
        /// <summary>Niveau de qualité à partir duquel la neige scintille (MOYENNE).</summary>
        public const int SparkleTier = GraphicsQuality.Medium;

        private static readonly int SparkleId = Shader.PropertyToID("_SnowRushSparkle");

        [SerializeField] private Material overlay;

        private MeshRenderer _renderer;
        private Material _base;

        public Material Overlay { get => overlay; set { overlay = value; Apply(); } }

        private void OnEnable()
        {
            _renderer = GetComponent<MeshRenderer>();
            if (_base == null) _base = _renderer.sharedMaterial;
            GraphicsQuality.Changed += OnQualityChanged;
            Floodlights.LitChanged += OnLitChanged;
            Apply();
        }

        private void OnDisable()
        {
            GraphicsQuality.Changed -= OnQualityChanged;
            Floodlights.LitChanged -= OnLitChanged;
            if (_renderer != null && _base != null) _renderer.sharedMaterials = new[] { _base };
        }

        private void OnQualityChanged(int tier) => Apply();
        private void OnLitChanged(bool lit) => Apply();

        private void Apply()
        {
            if (_renderer == null || _base == null) return;
            bool sparkle = GraphicsQuality.Current >= SparkleTier;
            // Interrupteur commun à toute la scène (même matériau partout) : paillettes ou projecteurs seuls.
            Shader.SetGlobalFloat(SparkleId, sparkle ? 1f : 0f);
            bool on = overlay != null && (sparkle || Floodlights.Lit);
            var current = _renderer.sharedMaterials;
            bool hasOverlay = current.Length == 2 && current[1] == overlay;
            if (on == hasOverlay && current.Length > 0 && current[0] == _base) return;
            _renderer.sharedMaterials = on ? new[] { _base, overlay } : new[] { _base };
        }
    }
}
