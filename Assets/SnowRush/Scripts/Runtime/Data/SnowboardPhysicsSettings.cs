using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Data
{
    /// <summary>
    /// Réglages de la glisse éditables dans l'inspecteur Unity. Chaque map ou mode peut avoir
    /// son propre asset (ex. glace plus glissante sur Frozen Peak). Les modifications en Play Mode
    /// sont appliquées en direct pour faciliter le réglage du "feeling".
    /// </summary>
    [CreateAssetMenu(menuName = "Snow Rush/Snowboard Physics Settings", fileName = "SnowboardPhysicsSettings")]
    public sealed class SnowboardPhysicsSettings : ScriptableObject
    {
        [SerializeField] private SnowboardPhysicsConfig config = new SnowboardPhysicsConfig();

        /// <summary>Copie indépendante de la configuration (pour ne pas modifier l'asset en jeu).</summary>
        public SnowboardPhysicsConfig CreateRuntimeConfig() => config.Clone();

        public SnowboardPhysicsConfig Config => config;
    }
}
