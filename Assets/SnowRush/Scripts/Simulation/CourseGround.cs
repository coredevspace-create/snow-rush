using System;
using System.Numerics;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Neige d'une piste générée (<see cref="EndlessCourse"/>) calculée directement à partir de sa fonction de hauteur,
    /// sans maillage ni collider. Le jeu s'en sert de sol de secours : sous le rider, la neige de la piste générée ne
    /// peut jamais manquer, même si un collider de segment n'est pas encore (ou plus) détectable. Les tests s'en servent
    /// comme sol.
    /// </summary>
    public sealed class CourseGround : IGroundProbe
    {
        /// <summary>Pente maximale prise en compte pour avancer le rayon sans traverser la neige (berges comprises).</summary>
        private const float MaxGradient = 2f;
        private const float SurfaceEpsilon = 1e-3f;

        public CourseGround(EndlessCourse course, Vector3 origin)
        {
            Course = course ?? throw new ArgumentNullException(nameof(course));
            Origin = origin;
        }

        /// <summary>Piste dont on suit la neige (changée avec la carte ou le mode).</summary>
        public EndlessCourse Course { get; set; }

        /// <summary>Position, dans le monde, de l'origine du parcours (l'objet de la piste dans la scène).</summary>
        public Vector3 Origin { get; set; }

        public SurfaceKind Surface { get; set; } = SurfaceKind.Groomed;

        /// <summary>Altitude de la neige à la verticale d'un point du monde.</summary>
        public float HeightAt(float worldX, float worldZ)
            => Origin.Y + Course.Height(worldX - Origin.X, worldZ - Origin.Z);

        /// <summary>Normale de la neige à la verticale d'un point du monde.</summary>
        public Vector3 NormalAt(float worldX, float worldZ) => Course.Normal(worldX - Origin.X, worldZ - Origin.Z);

        /// <summary>Point de la neige à la verticale d'un point du monde.</summary>
        public Vector3 SurfaceAt(float worldX, float worldZ) => new Vector3(worldX, HeightAt(worldX, worldZ), worldZ);

        /// <summary>
        /// Rayon contre la neige. Comme un raycast Unity sur un maillage : un rayon qui part sous la neige ne la touche
        /// pas. Le rayon avance d'autant que sa hauteur au-dessus de la neige le permet (pente bornée), puis le contact est
        /// affiné par dichotomie : un rayon vertical touche en un ou deux calculs de hauteur.
        /// </summary>
        public bool Cast(Vector3 origin, Vector3 direction, float maxDistance, out GroundHit hit)
        {
            hit = default;
            if (!(maxDistance > 0f)) return false;
            float clearance = Clearance(origin);
            if (float.IsNaN(clearance) || clearance < 0f) return false;

            float horizontal = MathF.Sqrt(direction.X * direction.X + direction.Z * direction.Z);
            // Vitesse maximale à laquelle le rayon peut se rapprocher de la neige, par mètre parcouru.
            float approach = MathF.Max(1e-3f, -direction.Y + MaxGradient * horizontal);
            float t = 0f;
            for (int i = 0; i < 64 && clearance > SurfaceEpsilon; i++)
            {
                if (t >= maxDistance) return false;
                float next = MathF.Min(maxDistance, t + MathF.Max(clearance / approach, 0.005f));
                float c = Clearance(origin + direction * next);
                if (c < -SurfaceEpsilon)
                {
                    // Neige franchie entre t et next : dichotomie.
                    float lo = t, hi = next;
                    for (int k = 0; k < 16; k++)
                    {
                        float mid = 0.5f * (lo + hi);
                        if (Clearance(origin + direction * mid) < 0f) hi = mid; else lo = mid;
                    }
                    c = 0f;
                    next = hi;
                }
                t = next;
                clearance = MathF.Max(c, 0f);
            }
            if (clearance > SurfaceEpsilon) return false;

            Vector3 p = origin + direction * t;
            hit = new GroundHit
            {
                Point = SurfaceAt(p.X, p.Z),
                Normal = NormalAt(p.X, p.Z),
                Distance = t,
                Surface = Surface,
            };
            return true;
        }

        private float Clearance(Vector3 p) => p.Y - HeightAt(p.X, p.Z);
    }
}
