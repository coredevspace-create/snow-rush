using System.Collections.Generic;
using SnowRush.Core;
using SnowRush.Simulation;
using UnityEngine;
using SVector3 = System.Numerics.Vector3;

namespace SnowRush.Player
{
    /// <summary>Détection du sol par raycast Unity pour la simulation de glisse.</summary>
    public sealed class UnityGroundProbe : IGroundProbe
    {
        private readonly RaycastHit[] _hits = new RaycastHit[12];
        // Ce que chaque collider représente (obstacle à ignorer, type de neige), lu une fois. Les objets recyclés de la
        // piste générée (segments, sapins, rochers, tremplins) gardent leurs composants : le cache reste juste.
        private readonly Dictionary<Collider, (bool ignore, SurfaceKind surface)> _colliderInfo = new Dictionary<Collider, (bool, SurfaceKind)>();

        public LayerMask Mask { get; set; }

        public UnityGroundProbe(LayerMask mask) => Mask = mask;

        public bool Cast(SVector3 origin, SVector3 direction, float maxDistance, out GroundHit hit)
        {
            hit = default;
            int count = Physics.RaycastNonAlloc(origin.ToUnity(), direction.ToUnity(), _hits, maxDistance, Mask,
                                                QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            int bestIndex = -1;
            SurfaceKind bestSurface = SurfaceKind.Groomed;
            for (int i = 0; i < count; i++)
            {
                var info = GetInfo(_hits[i].collider);
                if (info.ignore) continue;
                if (_hits[i].distance < best)
                {
                    best = _hits[i].distance;
                    bestIndex = i;
                    bestSurface = info.surface;
                }
            }
            if (bestIndex < 0) return false;

            var h = _hits[bestIndex];
            hit = new GroundHit
            {
                Point = h.point.ToNumerics(),
                Normal = h.normal.ToNumerics(),
                Distance = h.distance,
                Surface = bestSurface,
            };
            return true;
        }

        private (bool ignore, SurfaceKind surface) GetInfo(Collider c)
        {
            if (_colliderInfo.TryGetValue(c, out var info)) return info;
            var obstacle = c.GetComponentInParent<Obstacle>();
            var surface = c.GetComponentInParent<SnowSurface>();
            info = (obstacle != null && !obstacle.landable, surface != null ? surface.kind : SurfaceKind.Groomed);
            _colliderInfo[c] = info;
            return info;
        }
    }
}
