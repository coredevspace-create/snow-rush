namespace SnowRush.Simulation
{
    /// <summary>
    /// Étoiles d'une carte en mode Descente, gagnées une fois pour toutes : arriver en bas, arriver avant le temps de
    /// référence (<see cref="MapDef.ParTime"/>), arriver sans chute. Chacune se gagne seule : on peut viser le chrono une
    /// fois, le sans-faute une autre. Rangées en bits (1, 2, 4) dans le profil ; elles ne se perdent jamais.
    /// </summary>
    public static class PisteStars
    {
        public const int Finish = 1;
        public const int UnderPar = 2;
        public const int NoCrash = 4;
        public const int All = Finish | UnderPar | NoCrash;
        /// <summary>Étoiles d'une carte.</summary>
        public const int PerMap = 3;
        /// <summary>Gemmes offertes pour chaque étoile gagnée la première fois.</summary>
        public const int GemsPerStar = 5;

        /// <summary>Les trois étoiles, dans l'ordre de l'écran.</summary>
        public static readonly int[] Bits = { Finish, UnderPar, NoCrash };

        /// <summary>Nom court de l'étoile (« ARRIVÉE », « CHRONO », « SANS CHUTE »).</summary>
        public static string Name(int bit) => bit switch
        {
            Finish => "ARRIVÉE",
            UnderPar => "CHRONO",
            NoCrash => "SANS CHUTE",
            _ => "",
        };

        /// <summary>Temps de référence d'une descente : celui du jeu s'il l'a donné, sinon celui de la carte.</summary>
        public static float ParTimeOf(in RunReport run) => run.ParTime > 0f ? run.ParTime : MapCatalog.Get(run.Map).ParTime;

        /// <summary>Étoiles que vaut cette partie (0 hors Descente ou sans arrivée).</summary>
        public static int Earned(in RunReport run)
        {
            if (run.Mode != GameMode.Descente || !run.Finished) return 0;
            int stars = Finish;
            float par = ParTimeOf(run);
            if (par > 0f && run.Time > 0f && run.Time <= par) stars |= UnderPar;
            if (run.Crashes == 0) stars |= NoCrash;
            return stars;
        }

        /// <summary>Nombre d'étoiles dans un jeu de bits.</summary>
        public static int Count(int stars)
        {
            stars &= All;
            int n = 0;
            for (; stars != 0; stars &= stars - 1) n++;
            return n;
        }

        /// <summary>Étoiles qu'on peut gagner en tout : trois par carte jouable.</summary>
        public static int MaxTotal
        {
            get
            {
                int maps = 0;
                foreach (var map in MapCatalog.All)
                    if (map.Available) maps++;
                return maps * PerMap;
            }
        }
    }
}
