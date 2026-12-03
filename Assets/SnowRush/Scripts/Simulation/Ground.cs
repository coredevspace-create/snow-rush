using System.Numerics;

namespace SnowRush.Simulation
{
    /// <summary>Type de surface : modifie l'adhérence et le frottement (poudreuse, glace...).</summary>
    public enum SurfaceKind
    {
        Groomed = 0,
        Powder = 1,
        Ice = 2,
    }

    /// <summary>Résultat d'une requête de sol.</summary>
    public struct GroundHit
    {
        public Vector3 Point;
        public Vector3 Normal;
        public float Distance;
        public SurfaceKind Surface;
    }

    /// <summary>
    /// Abstraction de la détection du sol. Implémentée dans Unity par des raycasts
    /// (UnityGroundProbe) et dans les tests par des surfaces analytiques.
    /// </summary>
    public interface IGroundProbe
    {
        /// <summary>Lance un rayon depuis <paramref name="origin"/> dans <paramref name="direction"/> (normalisée).</summary>
        bool Cast(Vector3 origin, Vector3 direction, float maxDistance, out GroundHit hit);
    }
}
