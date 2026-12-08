using System;
using SnowRush.Core;
using SnowRush.Simulation;
using UnityEngine;
using SVector3 = System.Numerics.Vector3;

namespace SnowRush.Player
{
    /// <summary>
    /// Sol du rider : raycast Unity (<see cref="UnityGroundProbe"/>), avec en secours, sur la piste générée, la neige
    /// calculée par sa fonction de hauteur (<see cref="CourseGround"/>). Le résultat du raycast est gardé tant qu'il
    /// trouve la neige (ou un tremplin, plus près) ; si le rayon passe là où la neige devrait être sans rien toucher
    /// (collider de segment absent ou pas encore détectable), la neige calculée le remplace : le rider ne peut plus
    /// tomber à travers la piste. Chaque remplacement est compté, et signalé dans la Console (au plus une fois toutes les
    /// 20 s) avec l'état du segment concerné, pour trouver la cause.
    /// </summary>
    public sealed class RiderGroundProbe : IGroundProbe
    {
        /// <summary>Écart toléré (m, le long du rayon) entre la neige calculée et le maillage (interpolé entre ses sommets).</summary>
        private const float Tolerance = 0.3f;
        private const float ReportInterval = 20f;

        private readonly UnityGroundProbe _raycast;
        private IGroundProbe _fallback;
        private Func<Vector3, string> _describe;
        private float _lastReport = float.NegativeInfinity;
        private int _unreported;

        public RiderGroundProbe(LayerMask mask) => _raycast = new UnityGroundProbe(mask);

        /// <summary>Nombre de fois où la neige calculée a remplacé un raycast qui ne la trouvait pas.</summary>
        public int FallbackCount { get; private set; }

        /// <summary>Neige de secours (piste générée) ; null : raycast seul (piste faite à la main).</summary>
        public void SetFallback(IGroundProbe fallback, Func<Vector3, string> describe = null)
        {
            _fallback = fallback;
            _describe = describe;
        }

        public bool Cast(SVector3 origin, SVector3 direction, float maxDistance, out GroundHit hit)
        {
            bool rayHit = _raycast.Cast(origin, direction, maxDistance, out hit);
            if (_fallback == null || !_fallback.Cast(origin, direction, maxDistance, out var snow)) return rayHit;
            if (rayHit && hit.Distance <= snow.Distance + Tolerance) return true; // la neige du segment, ou un tremplin

            FallbackCount++;
            Report(origin, rayHit ? hit.Distance : -1f, snow);
            hit = snow;
            return true;
        }

        private void Report(SVector3 origin, float rayDistance, in GroundHit snow)
        {
            _unreported++;
            float now = Time.realtimeSinceStartup;
            if (now - _lastReport < ReportInterval) return;
            _lastReport = now;
            Vector3 point = snow.Point.ToUnity();
            string ray = rayDistance < 0f ? "le raycast n'a rien touché" : $"le raycast a touché {rayDistance - snow.Distance:0.00} m trop loin";
            Debug.LogWarning($"[SnowRush] Piste générée : neige de secours utilisée {_unreported} fois ({ray}) près de " +
                             $"({point.x:0.0}, {point.y:0.00}, {point.z:0.0}), depuis ({origin.X:0.0}, {origin.Y:0.00}, {origin.Z:0.0})." +
                             (_describe != null ? " " + _describe(point) : ""));
            _unreported = 0;
        }
    }
}
