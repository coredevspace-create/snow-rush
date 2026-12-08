using System;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Tous les réglages de la glisse. Classe sérialisable : elle est exposée dans Unity
    /// via le ScriptableObject SnowboardPhysicsSettings pour être ajustée par le game design
    /// sans toucher au code. Les valeurs par défaut correspondent au réglage "arcade" de référence.
    /// Unités : mètres, secondes, degrés (sauf mention contraire).
    /// </summary>
    [Serializable]
    public class SnowboardPhysicsConfig
    {
        // ---------------------------------------------------------------- Gravité
        /// <summary>Gravité appliquée au sol (pilote l'accélération dans les pentes).</summary>
        public float GroundGravity = 14f;
        /// <summary>Gravité en l'air. Plus forte que la réalité pour des sauts nerveux et lisibles.</summary>
        public float AirGravity = 20f;

        // ---------------------------------------------------------------- Vitesse
        /// <summary>Coefficient de frottement de la neige (proportionnel à la charge normale).</summary>
        public float SnowFriction = 0.035f;
        /// <summary>
        /// Traînée aérodynamique au sol : décélération = k * v². Réglée pour que la vitesse d'équilibre sur la pente
        /// moyenne de la piste (14°) soit proche du plafond : on s'en approche en douceur au lieu de le heurter.
        /// </summary>
        public float AirDrag = 0.0052f;
        /// <summary>Traînée aérodynamique en vol.</summary>
        public float FlightDrag = 0.002f;
        /// <summary>Vitesse plafond par défaut (m/s) : 23,5 m/s ≈ 85 km/h. Les modes de jeu peuvent la faire évoluer.</summary>
        public float MaxSpeed = 23.5f;
        /// <summary>Rapidité avec laquelle une vitesse supérieure au plafond est ramenée au plafond.</summary>
        public float OverSpeedDamping = 3f;
        /// <summary>
        /// À la réception, la vitesse ne dépasse pas le plafond multiplié par ce facteur (petite relance d'une belle
        /// réception, puis retour au plafond) : une grosse chute ne se transforme plus en 130 km/h.
        /// </summary>
        public float LandingMaxOverspeed = 1.1f;
        /// <summary>En dessous de cette vitesse, le rider "pousse" pour ne jamais rester bloqué (descente automatique).</summary>
        public float CruiseSpeed = 7f;
        /// <summary>Accélération de la poussée automatique.</summary>
        public float PushAcceleration = 4f;

        // ---------------------------------------------------------------- Direction
        /// <summary>Angle maximal entre le cap du rider et l'axe de la pente.</summary>
        public float MaxHeadingAngle = 75f;
        /// <summary>Vitesse de rotation maximale (°/s) à basse vitesse.</summary>
        public float YawRateLowSpeed = 115f;
        /// <summary>Vitesse de rotation maximale (°/s) à vitesse maximale : on tourne plus large quand on va vite.</summary>
        public float YawRateHighSpeed = 70f;
        /// <summary>Réactivité de la rotation (1/s). Plus bas = plus d'inertie dans les changements de direction.</summary>
        public float SteerResponse = 7f;
        /// <summary>Retour progressif vers l'axe de la pente quand le joueur ne dirige pas (1/s). 0 = désactivé.</summary>
        public float AutoAlignStrength = 0.6f;

        // ---------------------------------------------------------------- Carre / dérapage
        /// <summary>Adhérence de la carre : vitesse à laquelle la vitesse latérale est absorbée (1/s).</summary>
        public float EdgeGrip = 9f;
        /// <summary>Part de la vitesse latérale absorbée qui est redirigée vers l'avant (carving efficace).</summary>
        public float CarveEfficiency = 0.88f;
        /// <summary>Au-delà de cette intensité de direction (0..1), le virage devient serré (dérapage).</summary>
        public float HardTurnThreshold = 0.8f;
        /// <summary>Multiplicateur de rotation en virage serré.</summary>
        public float HardTurnYawMultiplier = 1.6f;
        /// <summary>Facteur d'adhérence en virage serré (la planche dérape davantage).</summary>
        public float HardTurnGripFactor = 0.55f;
        /// <summary>
        /// Accélération latérale (m/s²) correspondant à une intensité de carving de 1 et sert de référence
        /// à l'inclinaison visuelle : plus haut = le rider se penche moins pour un même virage.
        /// </summary>
        public float LeanReferenceAcceleration = 24f;
        /// <summary>Inclinaison maximale (degrés).</summary>
        public float MaxLeanAngle = 50f;
        /// <summary>Perte de vitesse liée au dérapage : décélération = k * vitesse (à intensité maximale).</summary>
        public float HardTurnScrub = 0.9f;

        // ---------------------------------------------------------------- Freinage (planche en travers, carre plantée)
        /// <summary>Décélération (m/s²) d'un freinage complet, en plus des frottements.</summary>
        public float BrakeDeceleration = 12f;
        /// <summary>Vitesse en dessous de laquelle le freinage ne fait plus ralentir (on ne s'arrête jamais net).</summary>
        public float BrakeMinSpeed = 2.5f;
        /// <summary>Rapidité de mise en travers de la planche (1/s).</summary>
        public float BrakeResponse = 9f;
        /// <summary>Part de la direction conservée pendant un freinage complet.</summary>
        public float BrakeSteerFactor = 0.55f;

        // ---------------------------------------------------------------- Contact avec le sol
        /// <summary>Hauteur au-dessus du rider d'où part le rayon de détection du sol.</summary>
        public float ProbeHeight = 0.6f;
        /// <summary>Distance sous la planche dans laquelle le rider reste "collé" au sol.</summary>
        public float SnapDistance = 0.35f;
        /// <summary>Si la vitesse s'éloignant de la nouvelle surface dépasse ce seuil, le rider décolle (bosse, bord de tremplin).</summary>
        public float LaunchSeparationSpeed = 1.6f;
        /// <summary>Lissage de la normale du sol (1/s), pour l'orientation visuelle.</summary>
        public float NormalSmoothing = 14f;

        // ---------------------------------------------------------------- Saut
        /// <summary>Impulsion du ollie, le long de la normale du sol (m/s).</summary>
        public float OllieSpeed = 6.2f;
        /// <summary>Temps après avoir quitté le sol pendant lequel un saut reste possible ("pop" au bord du tremplin).</summary>
        public float CoyoteTime = 0.14f;
        /// <summary>Durée pendant laquelle une demande de saut anticipée est conservée.</summary>
        public float JumpBufferTime = 0.15f;
        /// <summary>Bonus d'impulsion quand le saut est déclenché juste au bord d'un tremplin.</summary>
        public float LipPopBonus = 1.25f;

        // ---------------------------------------------------------------- Rotations aériennes
        /// <summary>Vitesse de spin maximale (°/s).</summary>
        public float SpinSpeed = 620f;
        /// <summary>Vitesse de flip maximale (°/s).</summary>
        public float FlipSpeed = 430f;
        /// <summary>Réactivité des rotations aériennes (1/s).</summary>
        public float AirRotationResponse = 9f;
        /// <summary>Fenêtre (°) dans laquelle un spin relâché est terminé automatiquement jusqu'à la position de réception.</summary>
        public float RotationAssistWindow = 70f;
        /// <summary>Nombre maximal de flips enchaînés pendant un même saut (un geste = un tour complet).</summary>
        public int MaxFlipsPerJump = 3;
        /// <summary>Freinage en fin de flip (1/s) : la vitesse de rotation suit l'angle restant × ce facteur.</summary>
        public float FlipEaseOut = 9f;

        // ---------------------------------------------------------------- Réception
        /// <summary>Temps de vol minimal pour qu'un saut compte comme une figure.</summary>
        public float MinTrickAirTime = 0.35f;
        /// <summary>Écarts tolérés (°) pour une réception parfaite.</summary>
        public float PerfectFlipTolerance = 14f;
        public float PerfectSpinTolerance = 18f;
        /// <summary>Écarts tolérés (°) pour une bonne réception.</summary>
        public float GoodFlipTolerance = 30f;
        public float GoodSpinTolerance = 35f;
        /// <summary>Au-delà de ces écarts (°), c'est la chute.</summary>
        public float CrashFlipDeviation = 55f;
        public float CrashSpinDeviation = 60f;
        /// <summary>Vitesse d'impact (perpendiculaire au sol) au-delà de laquelle la réception est dure.</summary>
        public float HardImpactSpeed = 21f;
        /// <summary>Vitesse d'impact au-delà de laquelle la chute est inévitable.</summary>
        public float CrashImpactSpeed = 30f;
        /// <summary>Part de la vitesse d'impact convertie en vitesse de glisse (réception dans une pente).</summary>
        public float LandingSpeedRetention = 0.35f;
        /// <summary>Multiplicateurs de vitesse appliqués selon la qualité de réception.</summary>
        public float PerfectLandingBoost = 1.08f;
        public float SloppyLandingPenalty = 0.75f;

        // ---------------------------------------------------------------- Chute
        /// <summary>Décélération (1/s) pendant la glissade après une chute.</summary>
        public float CrashSlideDamping = 2.5f;
        /// <summary>
        /// Après un départ ou une réapparition, durée (s) pendant laquelle le rider ne peut pas tomber : une réception
        /// ratée devient une réception approximative, les chocs (obstacle, sortie de piste) sont ignorés.
        /// </summary>
        public float RespawnImmunity = 1.5f;

        // ---------------------------------------------------------------- Surfaces
        public float PowderFrictionMultiplier = 2.2f;
        public float PowderGripMultiplier = 0.8f;
        public float IceFrictionMultiplier = 0.45f;
        public float IceGripMultiplier = 0.45f;

        public SnowboardPhysicsConfig Clone() => (SnowboardPhysicsConfig)MemberwiseClone();

        public float FrictionMultiplier(SurfaceKind s) => s switch
        {
            SurfaceKind.Powder => PowderFrictionMultiplier,
            SurfaceKind.Ice => IceFrictionMultiplier,
            _ => 1f,
        };

        public float GripMultiplier(SurfaceKind s) => s switch
        {
            SurfaceKind.Powder => PowderGripMultiplier,
            SurfaceKind.Ice => IceGripMultiplier,
            _ => 1f,
        };
    }
}
