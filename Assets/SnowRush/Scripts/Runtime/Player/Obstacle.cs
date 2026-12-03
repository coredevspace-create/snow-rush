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
    }
}
