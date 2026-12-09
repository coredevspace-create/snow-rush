using System;

namespace SnowRush.Simulation
{
    /// <summary>Cartes du jeu (enregistrées dans le profil par leur numéro : ne pas changer les valeurs).</summary>
    public enum MapId
    {
        Alpes = 0,
        Foret = 1,
        Nuit = 2,
        GrandSommet = 3,
        /// <summary>Piste verte « Les Marmottes ».</summary>
        Marmottes = 4,
        /// <summary>Piste bleue « Le Grand Lacet ».</summary>
        GrandLacet = 5,
        /// <summary>Piste rouge « La Combe aux Sapins ».</summary>
        CombeSapins = 6,
        /// <summary>Piste noire « Le Mur ».</summary>
        LeMur = 7,
    }

    /// <summary>
    /// Une carte : son nom, sa piste et ce qui est disponible. Sur ALPES, la Descente est la piste faite à la main
    /// (scène générée) ; sur les autres cartes, les deux modes se jouent sur une piste générée avec le profil de la
    /// carte : la Descente en est le début, jusqu'à une ligne d'arrivée, le Sans fin la continue sans limite.
    /// </summary>
    public sealed class MapDef
    {
        public MapId Id;
        /// <summary>Nom affiché (majuscules).</summary>
        public string Name;
        /// <summary>Image de la carte (Resources/UI).</summary>
        public string Image;
        /// <summary>Ligne de présentation, écran des cartes.</summary>
        public string Info;
        /// <summary>Niveau de la piste (verte, bleue, rouge, noire), comme dans les stations.</summary>
        public PisteLevel Level;
        /// <summary>Vrai pour une petite piste dessinée (virages, lacets, murs), faux pour les grandes cartes.</summary>
        public bool Designed;
        /// <summary>Faux : carte en préparation, marquée « BIENTÔT », impossible à choisir.</summary>
        public bool Available;
        /// <summary>La nuit tombe toujours sur cette carte, quel que soit le réglage Jour / nuit.</summary>
        public bool ForceNight;
        /// <summary>Graine de la piste générée.</summary>
        public int Seed;
        /// <summary>Longueur de la Descente (m, du départ à l'arrivée). 0 : piste faite à la main (ALPES).</summary>
        public float DescenteLength;
        /// <summary>Bonus de temps de la Descente : chaque seconde sous ce temps rapporte des points.</summary>
        public float ParTime = 100f;
        /// <summary>Réglages de la piste générée (Sans fin, et Descente si <see cref="DescenteLength"/> &gt; 0).</summary>
        public Func<EndlessCourseConfig> Course;

        /// <summary>Vrai si la Descente se joue sur la piste générée (et non sur la piste faite à la main).</summary>
        public bool GeneratedDescente => DescenteLength > 0f;

        /// <summary>
        /// Réglages de la piste pour un mode : avec <paramref name="descente"/> (et une Descente sur la piste générée),
        /// l'arrivée est placée <see cref="DescenteLength"/> mètres après le départ du rider.
        /// </summary>
        public EndlessCourseConfig CourseFor(bool descente)
        {
            var config = Course != null ? Course() : new EndlessCourseConfig();
            if (config.Level == PisteLevel.None) config.Level = Level; // balises aux couleurs du niveau
            if (descente && GeneratedDescente) config.FinishZ = EndlessCourse.RiderStartZ + DescenteLength;
            if (!descente && config.Layout != null) MapCatalog.RampForEndless(config);
            return config;
        }
    }

    /// <summary>Catalogue des cartes. GRAND SOMMET reste « BIENTÔT » : aucune piste n'existe encore pour elle.</summary>
    public static class MapCatalog
    {
        public static readonly MapDef[] All =
        {
            new MapDef
            {
                Id = MapId.Alpes, Name = "ALPES", Image = "map_alpine", Available = true, Level = PisteLevel.Rouge,
                Info = "Piste du Rocher · 1,2 km · grands sauts",
                Seed = 20261208, DescenteLength = 0f, ParTime = 100f,
                Course = () => new EndlessCourseConfig(),
            },
            new MapDef
            {
                Id = MapId.Foret, Name = "FORÊT", Image = "map_forest", Available = true, Level = PisteLevel.Bleue,
                Info = "Slalom entre les sapins · 1,4 km",
                Seed = 31415, DescenteLength = 1400f, ParTime = 125f,
                Course = ForestCourse,
            },
            new MapDef
            {
                Id = MapId.GrandSommet, Name = "GRAND SOMMET", Image = "map_peak", Available = false, Level = PisteLevel.Noire,
                Info = "Pente raide et poudreuse",
            },
            new MapDef
            {
                Id = MapId.Nuit, Name = "NUIT", Image = "map_night", Available = true, ForceNight = true, Level = PisteLevel.Rouge,
                Info = "Sous les projecteurs · 1,5 km",
                Seed = 77012, DescenteLength = 1500f, ParTime = 115f,
                Course = NightCourse,
            },
            new MapDef
            {
                Id = MapId.Marmottes, Name = "LES MARMOTTES", Image = "map_alpine", Available = true, Designed = true,
                Level = PisteLevel.Verte, Info = "Grands virages tranquilles · 900 m",
                Seed = 4101, DescenteLength = 852f, ParTime = 95f,
                Course = MarmottesCourse,
            },
            new MapDef
            {
                Id = MapId.GrandLacet, Name = "LE GRAND LACET", Image = "map_alpine", Available = true, Designed = true,
                Level = PisteLevel.Bleue, Info = "Un grand S et ses tremplins · 1,1 km",
                Seed = 4202, DescenteLength = 932f, ParTime = 95f,
                Course = GrandLacetCourse,
            },
            new MapDef
            {
                Id = MapId.CombeSapins, Name = "LA COMBE AUX SAPINS", Image = "map_forest", Available = true, Designed = true,
                Level = PisteLevel.Rouge, Info = "Virages serrés sous les sapins · 1,1 km",
                Seed = 4303, DescenteLength = 942f, ParTime = 85f,
                Course = CombeSapinsCourse,
            },
            new MapDef
            {
                Id = MapId.LeMur, Name = "LE MUR", Image = "map_peak", Available = true, Designed = true,
                Level = PisteLevel.Noire, Info = "Pente raide, virages secs et bosses · 1,2 km",
                Seed = 4404, DescenteLength = 1042f, ParTime = 85f,
                Course = LeMurCourse,
            },
        };

        /// <summary>Les petites pistes dessinées, de la verte à la noire.</summary>
        public static readonly MapId[] Pistes = { MapId.Marmottes, MapId.GrandLacet, MapId.CombeSapins, MapId.LeMur };

        /// <summary>Carte demandée ; ALPES si elle n'existe pas.</summary>
        public static MapDef Get(MapId id)
        {
            foreach (var m in All)
                if (m.Id == id) return m;
            return All[0];
        }

        /// <summary>Carte jouable : la carte demandée si elle est disponible, sinon ALPES.</summary>
        public static MapDef Playable(int id)
        {
            foreach (var m in All)
                if ((int)m.Id == id && m.Available) return m;
            return All[0];
        }

        // ------------------------------------------------------------------ Petites pistes dessinées
        // Tronçons : longueur (m selon Z), cap en fin de tronçon (°), pente (m/m), tremplins (probabilité), obstacles,
        // forêt, bosses (m). Les virages sont assez longs pour un rayon d'au moins deux demi-largeurs de piste (berges
        // comprises) : longueur ≥ 1,5 × écart de cap (rad) × rayon. Le dernier tronçon revient dans l'axe. L'arrivée de la
        // Descente est 30 m après la fin du tracé, dans la ligne droite du départ du tour suivant (le tracé se répète en
        // Sans fin) : DescenteLength = longueur du tracé + 30 − RiderStartZ. Temps de référence : environ 1,6 × le temps
        // d'un rider qui suit l'axe sans figure, comme FORÊT et NUIT.

        /// <summary>
        /// Piste verte « Les Marmottes » : large, douce, trois grands virages, petits tremplins dans les lignes droites,
        /// presque aucun obstacle sur la piste, beaucoup de pièces. 55 km/h au plus.
        /// </summary>
        public static EndlessCourseConfig MarmottesCourse() => Designed(PisteLevel.Verte, new PisteLayout(
            new PisteLeg(70f, 0f, 0.12f, obstacles: 0f, forest: 0.4f, rollers: 0.3f),
            new PisteLeg(110f, 26f, 0.17f, obstacles: 0.2f, forest: 0.5f, rollers: 0.4f),
            new PisteLeg(90f, 26f, 0.17f, kickers: 1f, obstacles: 0f, forest: 0.4f, rollers: 0.3f),
            new PisteLeg(160f, -28f, 0.19f, obstacles: 0.3f, forest: 0.6f, rollers: 0.5f),
            new PisteLeg(100f, -28f, 0.18f, kickers: 1f, obstacles: 0f, forest: 0.5f, rollers: 0.4f),
            new PisteLeg(130f, 20f, 0.2f, obstacles: 0.3f, forest: 0.8f, rollers: 0.6f),
            new PisteLeg(80f, 20f, 0.16f, kickers: 1f, obstacles: 0f, forest: 0.5f, rollers: 0.3f),
            new PisteLeg(90f, 0f, 0.12f, obstacles: 0f, forest: 0.4f, rollers: 0.3f)), c =>
        {
            c.RideHalfWidth = 24f;
            c.TrackHalfWidth = 46f;
            c.MeshHalfWidth = 66f;
            c.BankHeight = 9f;
            c.StartSpeedKmh = c.MaxSpeedKmh = 55f;
            c.MinObstaclesPerSegment = c.MaxObstaclesPerSegment = 0.8f;
            c.CorridorStartHalfWidth = c.CorridorEndHalfWidth = 9f;
            c.CorridorStartAmplitude = c.CorridorEndAmplitude = 4f;
            c.KickerStartHeight = c.KickerEndHeight = 1.2f;
            c.CoinLineStartChance = c.CoinLineEndChance = 0.95f;
            c.BankTreesPerSegment = 14;
            c.EdgeTreesPerSegment = 3;
            c.BankRocksPerSegment = 0.6f;
        });

        /// <summary>
        /// Piste bleue « Le Grand Lacet » : un grand S (de 40° à droite à 42° à gauche) entre deux lignes droites à
        /// tremplins, des bosses avant l'arrivée, quelques sapins sur la piste. 66 km/h au plus.
        /// </summary>
        public static EndlessCourseConfig GrandLacetCourse() => Designed(PisteLevel.Bleue, new PisteLayout(
            new PisteLeg(70f, 0f, 0.16f, obstacles: 0f, forest: 0.6f, rollers: 0.4f),
            new PisteLeg(110f, 40f, 0.22f, obstacles: 0.5f, forest: 0.8f, rollers: 0.5f),
            new PisteLeg(80f, 40f, 0.22f, kickers: 1f, obstacles: 0.3f, forest: 0.8f, rollers: 0.4f),
            new PisteLeg(200f, -42f, 0.24f, obstacles: 0.6f, forest: 1f, rollers: 0.6f),
            new PisteLeg(80f, -42f, 0.24f, kickers: 1f, obstacles: 0.4f, forest: 0.8f, rollers: 0.5f),
            new PisteLeg(170f, 35f, 0.25f, obstacles: 0.7f, forest: 1f, rollers: 0.7f),
            new PisteLeg(90f, 35f, 0.22f, kickers: 1f, obstacles: 0.4f, forest: 0.8f, rollers: 0.6f),
            new PisteLeg(110f, 0f, 0.16f, obstacles: 0f, forest: 0.6f, rollers: 0.4f)), c =>
        {
            c.RideHalfWidth = 20f;
            c.TrackHalfWidth = 40f;
            c.MeshHalfWidth = 62f;
            c.BankHeight = 11f;
            c.StartSpeedKmh = c.MaxSpeedKmh = 66f;
            c.MinObstaclesPerSegment = c.MaxObstaclesPerSegment = 1.6f;
            c.CorridorStartHalfWidth = c.CorridorEndHalfWidth = 7f;
            c.CorridorStartAmplitude = c.CorridorEndAmplitude = 5f;
            c.KickerStartHeight = c.KickerEndHeight = 1.9f;
            c.CoinLineStartChance = c.CoinLineEndChance = 0.85f;
            c.BankTreesPerSegment = 18;
            c.EdgeTreesPerSegment = 5;
        });

        /// <summary>
        /// Piste rouge « La Combe aux Sapins » : plus raide et plus étroite, deux S serrés dans une forêt dense, des sapins
        /// sur la piste, deux tremplins. 76 km/h au plus.
        /// </summary>
        public static EndlessCourseConfig CombeSapinsCourse() => Designed(PisteLevel.Rouge, new PisteLayout(
            new PisteLeg(60f, 0f, 0.2f, obstacles: 0f, forest: 1.2f, rollers: 0.5f),
            new PisteLeg(100f, -35f, 0.3f, obstacles: 0.8f, forest: 1.4f, rollers: 0.7f),
            new PisteLeg(160f, 38f, 0.33f, obstacles: 1f, forest: 1.5f, rollers: 0.8f),
            new PisteLeg(70f, 38f, 0.33f, kickers: 1f, obstacles: 0.6f, forest: 1.3f, rollers: 0.6f),
            new PisteLeg(170f, -42f, 0.36f, obstacles: 1f, forest: 1.5f, rollers: 0.9f),
            new PisteLeg(70f, -42f, 0.34f, kickers: 1f, obstacles: 0.6f, forest: 1.3f, rollers: 0.8f),
            new PisteLeg(130f, 25f, 0.32f, obstacles: 1f, forest: 1.5f, rollers: 0.9f),
            new PisteLeg(60f, 25f, 0.3f, kickers: 1f, obstacles: 0.6f, forest: 1.3f, rollers: 0.6f),
            new PisteLeg(100f, 0f, 0.2f, obstacles: 0f, forest: 1f, rollers: 0.5f)), c =>
        {
            c.RideHalfWidth = 16f;
            c.TrackHalfWidth = 34f;
            c.MeshHalfWidth = 56f;
            c.BankHeight = 11f;
            c.StartSpeedKmh = c.MaxSpeedKmh = 76f;
            c.MinObstaclesPerSegment = c.MaxObstaclesPerSegment = 2.6f;
            c.TreeObstacleShare = 0.9f;
            c.CorridorStartHalfWidth = c.CorridorEndHalfWidth = 5.5f;
            c.CorridorStartAmplitude = c.CorridorEndAmplitude = 6f;
            c.KickerStartHeight = c.KickerEndHeight = 2.6f;
            c.CoinLineStartChance = c.CoinLineEndChance = 0.75f;
            c.BankTreesPerSegment = 22;
            c.EdgeTreesPerSegment = 8;
            c.BankRocksPerSegment = 0.8f;
        });

        /// <summary>
        /// Piste noire « Le Mur » : très raide (jusqu'à 55 %, environ 29°), étroite, une épingle, un mur droit couvert de
        /// bosses, des rochers sur la piste, deux gros tremplins. 86 km/h au plus.
        /// </summary>
        public static EndlessCourseConfig LeMurCourse() => Designed(PisteLevel.Noire, new PisteLayout(
            new PisteLeg(60f, 0f, 0.25f, obstacles: 0f, forest: 0.5f, rollers: 0.6f),
            new PisteLeg(100f, 42f, 0.38f, obstacles: 0.8f, forest: 0.6f, rollers: 1f),
            new PisteLeg(160f, -45f, 0.45f, obstacles: 1f, forest: 0.6f, rollers: 1.2f),
            new PisteLeg(70f, -45f, 0.45f, kickers: 1f, obstacles: 0.6f, forest: 0.5f, rollers: 1f),
            new PisteLeg(130f, 0f, 0.55f, obstacles: 1.2f, forest: 0.4f, rollers: 1.4f),
            new PisteLeg(90f, 0f, 0.5f, kickers: 1f, obstacles: 0.8f, forest: 0.4f, rollers: 1f),
            new PisteLeg(120f, 48f, 0.45f, obstacles: 1f, forest: 0.6f, rollers: 1.2f),
            new PisteLeg(70f, 48f, 0.42f, kickers: 1f, obstacles: 0.6f, forest: 0.5f, rollers: 1f),
            new PisteLeg(130f, -20f, 0.4f, obstacles: 1f, forest: 0.6f, rollers: 1.1f),
            new PisteLeg(90f, 0f, 0.22f, obstacles: 0f, forest: 0.5f, rollers: 0.6f)), c =>
        {
            c.RideHalfWidth = 13f;
            c.TrackHalfWidth = 30f;
            c.MeshHalfWidth = 52f;
            c.BankHeight = 10f;
            c.StartSpeedKmh = c.MaxSpeedKmh = 86f;
            c.MinObstaclesPerSegment = c.MaxObstaclesPerSegment = 2.4f;
            c.TreeObstacleShare = 0.3f;
            c.CorridorStartHalfWidth = c.CorridorEndHalfWidth = 5f;
            c.CorridorStartAmplitude = c.CorridorEndAmplitude = 5f;
            c.KickerStartHeight = c.KickerEndHeight = 3.4f;
            c.CoinLineStartChance = c.CoinLineEndChance = 0.7f;
            c.BankTreesPerSegment = 10;
            c.EdgeTreesPerSegment = 3;
            c.BankRocksPerSegment = 2.5f;
        });

        /// <summary>Réglages communs des pistes dessinées, puis ceux de la piste.</summary>
        private static EndlessCourseConfig Designed(PisteLevel level, PisteLayout layout, Action<EndlessCourseConfig> tune)
        {
            var c = new EndlessCourseConfig
            {
                Layout = layout,
                Level = level,
                GuidanceLookAhead = 0.8f,
                SafeStartLength = 100f,
                ObstacleRampLength = 60f,
                MarkerSpacing = 20f,
                MarkerStart = 14f,
                RollerWavelength = 60f,
                // Virages serrés : rangées du relief lointain deux fois plus serrées, pour qu'il reste sous les berges.
                BackdropRowSpacing = 15f,
            };
            tune(c);
            return c;
        }

        /// <summary>
        /// Sans fin sur une piste dessinée : le tracé se répète et, comme sur les autres cartes, la piste se charge avec la
        /// distance (plus d'obstacles, couloir plus étroit, tremplins plus hauts, vitesse plafond plus haute).
        /// </summary>
        internal static void RampForEndless(EndlessCourseConfig c)
        {
            c.MaxObstaclesPerSegment = c.MinObstaclesPerSegment * 2f + 0.6f;
            c.CorridorEndHalfWidth = MathF.Max(4.5f, c.CorridorStartHalfWidth * 0.75f);
            c.KickerEndHeight = c.KickerStartHeight * 1.35f;
            c.MaxSpeedKmh = c.StartSpeedKmh + 14f;
        }

        /// <summary>
        /// FORÊT : piste étroite qui serpente sous les sapins, couloir libre plus sinueux, beaucoup de sapins sur la
        /// piste (slalom) et une forêt dense sur les berges ; moins de tremplins, plus bas ; un peu moins rapide.
        /// La nuit, des lampadaires plus bas qu'en station, en flaques séparées.
        /// </summary>
        public static EndlessCourseConfig ForestCourse() => new EndlessCourseConfig
        {
            RideHalfWidth = 24f,
            TrackHalfWidth = 50f,
            MeshHalfWidth = 70f,
            BankHeight = 12f,
            StartGradient = 0.19f,
            EndGradient = 0.3f,
            MeanderAmplitudeA = 26f,
            MeanderWavelengthA = 420f,
            MeanderAmplitudeB = 30f,
            MeanderWavelengthB = 1100f,
            StartSpeedKmh = 66f,
            MaxSpeedKmh = 92f,
            SafeStartLength = 110f,
            ObstacleRampLength = 150f,
            MinObstaclesPerSegment = 2.4f,
            MaxObstaclesPerSegment = 6f,
            TreeObstacleShare = 0.92f,
            CorridorStartHalfWidth = 7f,
            CorridorEndHalfWidth = 4.5f,
            CorridorStartAmplitude = 6f,
            CorridorEndAmplitude = 12f,
            KickerStartChance = 0.45f,
            KickerEndChance = 0.6f,
            KickerStartHeight = 1.2f,
            KickerEndHeight = 2.8f,
            BankTreesPerSegment = 28,
            EdgeTreesPerSegment = 10,
            BankRocksPerSegment = 0.8f,
            LightSpacing = 45f,
            LightReach = 19f,
            LightHeight = 18f,
            LightRange = 36f,
        };

        /// <summary>
        /// NUIT : piste un peu moins large que les Alpes, toujours de nuit, projecteurs plus serrés (tous les 40 m :
        /// la piste est éclairée presque partout), davantage de tremplins.
        /// </summary>
        public static EndlessCourseConfig NightCourse() => new EndlessCourseConfig
        {
            RideHalfWidth = 34f,
            TrackHalfWidth = 70f,
            MeshHalfWidth = 92f,
            BankHeight = 16f,
            KickerStartChance = 0.8f,
            KickerEndChance = 0.95f,
            LightSpacing = 40f,
            LightStart = 35f,
            LightReach = 26f,
            LightRange = 42f,
        };
    }
}
