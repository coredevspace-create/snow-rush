using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Appelle le dessin de l'interface depuis OnGUI quand <see cref="GameUi"/> utilise l'ancien rendu IMGUI (secours).
    /// Ajouté et retiré par <see cref="GameUi"/> : avec le rendu uGUI, aucun OnGUI ne tourne.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class ImguiHost : MonoBehaviour
    {
        internal GameUi Owner;

        private void Awake()
        {
            useGUILayout = false;
        }

        private void OnGUI()
        {
            if (Owner != null) Owner.DrawImgui();
        }
    }
}
