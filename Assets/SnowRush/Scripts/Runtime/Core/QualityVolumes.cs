using UnityEngine;

namespace SnowRush.Core
{
    /// <summary>
    /// Active le volume de post-traitement qui correspond au niveau de qualité du jeu
    /// (<see cref="GraphicsQuality"/>) : BASSE sans bloom ni HDR, MOYENNE avec un bloom léger, HAUTE avec un bloom
    /// plus fin et un léger flou de mouvement. Les volumes sont créés par la génération de la scène ;
    /// ce composant ne fait qu'allumer le bon objet (aucune dépendance à URP).
    /// </summary>
    public sealed class QualityVolumes : MonoBehaviour
    {
        [Tooltip("Un objet par niveau : BASSE, MOYENNE, HAUTE (chacun porte un Volume global).")]
        [SerializeField] private GameObject[] volumes = new GameObject[3];

        private void OnEnable()
        {
            GraphicsQuality.Changed += Apply;
            Apply(GraphicsQuality.Current);
        }

        private void OnDisable() => GraphicsQuality.Changed -= Apply;

        private void Apply(int tier)
        {
            if (volumes == null) return;
            for (int i = 0; i < volumes.Length; i++)
                if (volumes[i] != null) volumes[i].SetActive(i == Mathf.Clamp(tier, 0, volumes.Length - 1));
        }
    }
}
