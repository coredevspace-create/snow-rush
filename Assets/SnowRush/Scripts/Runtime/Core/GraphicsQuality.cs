using System;
using UnityEngine;

namespace SnowRush.Core
{
    /// <summary>
    /// Les trois niveaux de qualité graphique du jeu (BASSE, MOYENNE, HAUTE), indépendants du nombre et des noms
    /// des niveaux de qualité Unity du projet.
    ///
    /// Chaque niveau du jeu choisit :
    ///   - un niveau de qualité Unity, donc un profil URP (résolution de rendu, ombres, anticrénelage, HDR),
    ///     associé par l'outil de configuration (Snow Rush > Setup) ;
    ///   - un volume de post-traitement (<see cref="QualityVolumes"/>) ;
    ///   - la densité des particules et les effets coûteux (neige scintillante, traces).
    /// Les composants concernés lisent <see cref="Current"/> et écoutent <see cref="Changed"/>.
    /// </summary>
    public static class GraphicsQuality
    {
        public const int Low = 0, Medium = 1, High = 2;
        public static readonly string[] Labels = { "BASSE", "MOYENNE", "HAUTE" };

        private static int _current = -1;

        /// <summary>Niveau actif (0..2). Avant le premier <see cref="Apply"/>, niveau par défaut de l'appareil.</summary>
        public static int Current => _current >= 0 ? _current : DefaultTier();

        /// <summary>Appelé après chaque changement de niveau (paramètre : nouveau niveau).</summary>
        public static event Action<int> Changed;

        /// <summary>Multiplicateur du nombre de particules (gerbes de neige, flocons, traits de vitesse).</summary>
        public static float ParticleDensity => Current == Low ? 0.45f : (Current == Medium ? 0.7f : 1f);

        /// <summary>Niveau conseillé : HAUTE sur ordinateur, MOYENNE sur téléphone (BASSE si peu de mémoire).</summary>
        public static int DefaultTier()
        {
            if (!Application.isMobilePlatform) return High;
            return SystemInfo.systemMemorySize > 0 && SystemInfo.systemMemorySize < 3500 ? Low : Medium;
        }

        /// <summary>Applique un niveau (-1 = automatique). Change le niveau Unity si nécessaire.</summary>
        public static void Apply(int tier)
        {
            tier = tier < 0 ? DefaultTier() : Mathf.Clamp(tier, Low, High);
            string[] names = QualitySettings.names;
            int unityLevel = UnityLevelForTier(names, tier);
            if (unityLevel >= 0 && QualitySettings.GetQualityLevel() != unityLevel)
                QualitySettings.SetQualityLevel(unityLevel, true);
            bool changed = tier != _current;
            _current = tier;
            if (changed) Changed?.Invoke(tier);
        }

        // ------------------------------------------------------------------ Correspondance avec les niveaux Unity

        /// <summary>
        /// Niveau du jeu associé à un niveau Unity. Si les noms parlent de « low / medium / high » (ou basse, moyenne,
        /// haute), ils décident ; sinon (par ex. « Mobile » et « PC »), la position dans la liste décide.
        /// Utilisé aussi par l'outil de configuration pour choisir le profil URP de chaque niveau Unity.
        /// </summary>
        public static int TierOfUnityLevel(string[] names, int index)
        {
            if (names == null || names.Length == 0 || index < 0 || index >= names.Length) return High;
            if (HasTierNames(names))
            {
                string n = names[index].ToLowerInvariant();
                if (n.Contains("low") || n.Contains("bas")) return Low;
                if (n.Contains("medium") || n.Contains("moy")) return Medium;
                return High;
            }
            if (names.Length == 1) return High;
            return Mathf.Clamp(Mathf.RoundToInt(index * 2f / (names.Length - 1)), Low, High);
        }

        /// <summary>Niveau Unity utilisé pour un niveau du jeu : nom exact de préférence, sinon le plus proche.</summary>
        public static int UnityLevelForTier(string[] names, int tier)
        {
            if (names == null || names.Length == 0) return -1;
            string exact = tier == Low ? "low" : (tier == Medium ? "medium" : "high");
            int best = -1, bestScore = int.MaxValue;
            for (int i = 0; i < names.Length; i++)
            {
                int score = Mathf.Abs(TierOfUnityLevel(names, i) - tier) * 100;
                if (!string.Equals(names[i].Trim(), exact, StringComparison.OrdinalIgnoreCase)) score += 10;
                // À égalité, le niveau le moins coûteux (indice le plus bas) l'emporte.
                if (score < bestScore) { best = i; bestScore = score; }
            }
            return best;
        }

        private static bool HasTierNames(string[] names)
        {
            foreach (var raw in names)
            {
                string n = raw.ToLowerInvariant();
                if (n.Contains("low") || n.Contains("medium") || n.Contains("bas") || n.Contains("moy")) return true;
            }
            return false;
        }
    }
}
