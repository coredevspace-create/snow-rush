namespace SnowRush.Simulation
{
    /// <summary>
    /// Intentions du joueur pour un pas de simulation, indépendantes du périphérique
    /// (tactile, clavier, manette, IA ou réseau plus tard).
    /// </summary>
    public struct RiderInput
    {
        /// <summary>Direction au sol, de -1 (gauche) à +1 (droite). Au-delà du seuil "virage serré", le rider dérape.</summary>
        public float Steer;

        /// <summary>Demande de saut (front montant). Mise en mémoire tampon par la simulation.</summary>
        public bool JumpPressed;

        /// <summary>Freinage au sol (0..1) : planche mise en travers, carre plantée dans la neige.</summary>
        public float Brake;

        /// <summary>Rotation horizontale en l'air (spin), de -1 à +1.</summary>
        public float Spin;

        /// <summary>
        /// Geste de flip en l'air, +1 = backflip, -1 = frontflip. Passer le seuil lance un tour complet engagé ;
        /// revenir au neutre puis repasser le seuil pendant le tour en enchaîne un autre.
        /// </summary>
        public float Flip;

        /// <summary>Grab maintenu (en l'air uniquement).</summary>
        public bool Grab;

        public static RiderInput None => default;
    }
}
