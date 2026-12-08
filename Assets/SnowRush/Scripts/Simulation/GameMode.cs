namespace SnowRush.Simulation
{
    /// <summary>Modes de jeu disponibles (les autres cartes du menu restent marquées « BIENTÔT »).</summary>
    public enum GameMode
    {
        /// <summary>Descente de 1,2 km jusqu'à la ligne d'arrivée, avec bonus de temps.</summary>
        Descente = 0,
        /// <summary>Piste sans fin, de plus en plus rapide et chargée ; la partie s'arrête à la troisième chute.</summary>
        Endless = 1,
    }
}
