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

        /// <summary>Rotation horizontale en l'air (spin), de -1 à +1.</summary>
        public float Spin;

        /// <summary>Rotation avant/arrière en l'air (flip), +1 = backflip, -1 = frontflip.</summary>
        public float Flip;

        /// <summary>Grab maintenu (en l'air uniquement).</summary>
        public bool Grab;

        public static RiderInput None => default;
    }
}
