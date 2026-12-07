using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>
    /// Marque un objet comme obstacle : le toucher provoque une chute.
    /// Les obstacles sont ignorés par la détection du sol (on ne peut pas "atterrir" sur un sapin)
    /// sauf si <see cref="landable"/> est coché (rocher plat, toit de chalet...).
    /// </summary>
    public sealed class Obstacle : MonoBehaviour
    {
        public bool landable;

        [Tooltip("La caméra se rapproche du rider plutôt que de traverser cet objet (rochers, murets). " +
                 "Décoché pour les sapins : la caméra passe dans les branches sans à-coup.")]
        public bool blocksCamera = true;
    }
}
