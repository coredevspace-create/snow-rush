using UnityEngine;

namespace SnowRush.Core
{
    /// <summary>
    /// Active le volume de post-traitement qui correspond au niveau de qualité du jeu
    /// (<see cref="GraphicsQuality"/>) : BASSE sans bloom ni HDR, MOYENNE avec un bloom léger, HAUTE avec un bloom
    /// plus fin et un léger flou de mouvement. Deux jeux de volumes : jour et nuit (<see cref="Night"/>, choisi par le
    /// cycle jour/nuit). Les volumes sont créés par la génération de la scène ; ce composant ne fait qu'allumer le bon
    /// objet (aucune dépendance à URP).
    /// </summary>
    public sealed class QualityVolumes : MonoBehaviour
    {
        [Tooltip("Un objet par niveau : BASSE, MOYENNE, HAUTE (chacun porte un Volume global).")]
        [SerializeField] private GameObject[] volumes = new GameObject[3];
        [Tooltip("Mêmes niveaux, ambiance de nuit. Vide : les volumes du jour servent aussi la nuit.")]
        [SerializeField] private GameObject[] nightVolumes = new GameObject[0];

        private bool _night;
        private bool _suspended;

        /// <summary>Ambiance de nuit (volumes de nuit, s'il y en a).</summary>
        public bool Night
        {
            get => _night;
            set
            {
                if (_night == value) return;
                _night = value;
                if (isActiveAndEnabled) Apply(GraphicsQuality.Current);
            }
        }

        /// <summary>
        /// Post-traitement coupé (aucun volume allumé) : la vitrine des menus montre un fond illustré, qui doit garder
        /// ses vraies couleurs (le tonemapping et l'étalonnage le terniraient).
        /// </summary>
        public bool Suspended
        {
            get => _suspended;
            set
            {
                if (_suspended == value) return;
                _suspended = value;
                if (isActiveAndEnabled) Apply(GraphicsQuality.Current);
            }
        }

        private void OnEnable()
        {
            GraphicsQuality.Changed += Apply;
            Apply(GraphicsQuality.Current);
        }

        private void OnDisable() => GraphicsQuality.Changed -= Apply;

        private void Apply(int tier)
        {
            bool night = _night && HasAny(nightVolumes);
            Activate(volumes, night || _suspended ? -1 : tier);
            Activate(nightVolumes, night && !_suspended ? tier : -1);
        }

        /// <summary>Allume l'objet du niveau <paramref name="tier"/> (aucun si -1) et éteint les autres.</summary>
        private static void Activate(GameObject[] list, int tier)
        {
            if (list == null) return;
            int on = tier < 0 ? -1 : Mathf.Clamp(tier, 0, list.Length - 1);
            for (int i = 0; i < list.Length; i++)
                if (list[i] != null) list[i].SetActive(i == on);
        }

        private static bool HasAny(GameObject[] list)
        {
            if (list == null) return false;
            foreach (var go in list)
                if (go != null) return true;
            return false;
        }
    }
}
