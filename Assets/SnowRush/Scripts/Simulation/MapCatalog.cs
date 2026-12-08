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
            if (descente && GeneratedDescente) config.FinishZ = EndlessCourse.RiderStartZ + DescenteLength;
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
                Id = MapId.Alpes, Name = "ALPES", Image = "map_alpine", Available = true,
                Info = "Piste du Rocher · 1,2 km · grands sauts",
                Seed = 20261208, DescenteLength = 0f, ParTime = 100f,
                Course = () => new EndlessCourseConfig(),
            },
            new MapDef
            {
                Id = MapId.Foret, Name = "FORÊT", Image = "map_forest", Available = true,
                Info = "Slalom entre les sapins · 1,4 km",
                Seed = 31415, DescenteLength = 1400f, ParTime = 125f,
                Course = ForestCourse,
            },
            new MapDef
            {
                Id = MapId.GrandSommet, Name = "GRAND SOMMET", Image = "map_peak", Available = false,
                Info = "Pente raide et poudreuse",
            },
            new MapDef
            {
                Id = MapId.Nuit, Name = "NUIT", Image = "map_night", Available = true, ForceNight = true,
                Info = "Sous les projecteurs · 1,5 km",
                Seed = 77012, DescenteLength = 1500f, ParTime = 115f,
                Course = NightCourse,
            },
        };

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
