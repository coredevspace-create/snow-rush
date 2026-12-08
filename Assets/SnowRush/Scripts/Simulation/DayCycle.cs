using System;

namespace SnowRush.Simulation
{
    /// <summary>Réglage « Jour / nuit » des paramètres.</summary>
    public enum TimeOfDayMode
    {
        /// <summary>Suit l'heure du téléphone : jour, crépuscule, nuit, puis l'aube.</summary>
        Auto = 0,
        /// <summary>Toujours en plein jour.</summary>
        Day = 1,
        /// <summary>Toujours de nuit (projecteurs allumés).</summary>
        Night = 2,
    }

    /// <summary>
    /// Heure du jour du décor. En automatique, la hauteur du soleil est calculée pour la date et l'heure locales du
    /// téléphone, à la latitude des Alpes (46° N) : la nuit tombe vers 17 h 30 en décembre et vers 22 h en juin, comme
    /// dehors. Aucune localisation n'est demandée : seules l'heure locale et l'heure d'été comptent.
    /// Logique pure (sans Unity) ; le composant DayNightCycle applique le résultat à la lumière et au ciel.
    /// </summary>
    public static class DayCycle
    {
        /// <summary>Latitude de référence (degrés nord) : les Alpes.</summary>
        public const float LatitudeDeg = 46f;
        /// <summary>Midi solaire à l'heure d'hiver d'Europe centrale (longitude des Alpes, environ 7° E).</summary>
        public const float SolarNoonStandard = 12.5f;
        /// <summary>Soleil au-dessus de cette hauteur (degrés) : plein jour.</summary>
        public const float DayElevation = 4f;
        /// <summary>Soleil sous cette hauteur (degrés) : fin du crépuscule, nuit noire.</summary>
        public const float NightElevation = -8f;

        private const float Deg2Rad = MathF.PI / 180f;

        /// <summary>
        /// Hauteur du soleil au-dessus de l'horizon (degrés) : déclinaison du jour de l'année (1..366) et angle horaire
        /// de l'heure locale (heures décimales), corrigée de l'heure d'été. Précision de l'ordre du degré : assez pour
        /// placer le crépuscule à quelques minutes près.
        /// </summary>
        public static float SunElevation(int dayOfYear, float localHours, bool daylightSaving)
        {
            float declination = -23.44f * MathF.Cos(2f * MathF.PI / 365f * (dayOfYear + 10));
            float solarHours = localHours - (daylightSaving ? 1f : 0f) - (SolarNoonStandard - 12f);
            float hourAngle = 15f * (solarHours - 12f);
            float lat = LatitudeDeg * Deg2Rad, dec = declination * Deg2Rad, h = hourAngle * Deg2Rad;
            float sin = MathF.Sin(lat) * MathF.Sin(dec) + MathF.Cos(lat) * MathF.Cos(dec) * MathF.Cos(h);
            return MathF.Asin(SimMath.Clamp(sin, -1f, 1f)) / Deg2Rad;
        }

        /// <summary>Part de nuit : 0 en plein jour, 1 la nuit, entre les deux au crépuscule et à l'aube (transition lissée).</summary>
        public static float NightAmount(float sunElevation)
        {
            float t = SimMath.InverseLerp(NightElevation, DayElevation, sunElevation);
            return 1f - t * t * (3f - 2f * t);
        }

        /// <summary>Part de nuit pour le réglage <paramref name="mode"/> (heure locale du téléphone en automatique).</summary>
        public static float NightAmount(TimeOfDayMode mode, DateTime local, bool daylightSaving)
        {
            switch (mode)
            {
                case TimeOfDayMode.Day: return 0f;
                case TimeOfDayMode.Night: return 1f;
                default:
                    float hours = local.Hour + local.Minute / 60f + local.Second / 3600f;
                    return NightAmount(SunElevation(local.DayOfYear, hours, daylightSaving));
            }
        }

        /// <summary>Moment de la journée pour une part de nuit donnée, en toutes lettres (affiché dans les paramètres).</summary>
        public static string Describe(float nightAmount, bool morning)
        {
            if (nightAmount <= 0.02f) return "jour";
            if (nightAmount >= 0.98f) return "nuit";
            return morning ? "aube" : "crépuscule";
        }

        /// <summary>Noms courts des réglages, dans l'ordre de <see cref="TimeOfDayMode"/>.</summary>
        public static readonly string[] ModeLabels = { "AUTO", "JOUR", "NUIT" };
    }
}
