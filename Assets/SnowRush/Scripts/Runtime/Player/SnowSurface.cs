using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.Player
{
    /// <summary>Indique le type de neige d'un collider (damée par défaut si absent).</summary>
    public sealed class SnowSurface : MonoBehaviour
    {
        public SurfaceKind kind = SurfaceKind.Groomed;
    }
}
