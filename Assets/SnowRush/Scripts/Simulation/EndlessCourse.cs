using System;
using System.Collections.Generic;
using System.Numerics;

namespace SnowRush.Simulation
{
    /// <summary>Réglages de la piste du mode Sans fin (distances en mètres, pentes en m/m).</summary>
    public sealed class EndlessCourseConfig
    {
        // ------------------------------------------------------------------ Découpage
        /// <summary>Longueur d'un segment de piste (maillage, collider et contenu générés ensemble).</summary>
        public float SegmentLength = 50f;
        /// <summary>Espacement des rangées de sommets d'un segment, dans le sens de la descente.</summary>
        public float RowSpacing = 2.5f;

        // ------------------------------------------------------------------ Profil en travers (u = écart à l'axe)
        /// <summary>Demi-largeur de la zone praticable au centre (plate, hors relief).</summary>
        public float RideHalfWidth = 40f;
        /// <summary>Demi-largeur au sommet des berges.</summary>
        public float TrackHalfWidth = 80f;
        /// <summary>Demi-largeur du maillage détaillé (avec collider) ; au-delà, le relief lointain seul.</summary>
        public float MeshHalfWidth = 100f;
        public float BankHeight = 18f;
        /// <summary>Pente du terrain au-delà des berges.</summary>
        public float OuterRise = 0.35f;

        // ------------------------------------------------------------------ Profil en long
        /// <summary>Pente au départ (tan 12°).</summary>
        public float StartGradient = 0.2126f;
        /// <summary>Pente vers laquelle tend la piste quand la difficulté est au maximum (tan 19°).</summary>
        public float EndGradient = 0.3443f;
        /// <summary>Alternance de passages plus raides et plus doux (amplitude de la pente).</summary>
        public float GradientWave = 0.035f;
        public float GradientWaveLength = 900f;
        /// <summary>Le départ est adouci sur cette longueur.</summary>
        public float StartEaseLength = 60f;
        /// <summary>Part de la pente retirée au tout début (0,65 = pente de départ à 35 %).</summary>
        public float StartEaseAmount = 0.65f;
        public float RollerAmplitude = 0.9f;
        public float RollerWavelength = 75f;
        public float NoiseAmplitude = 0.6f;
        public float NoiseScale = 0.025f;

        // ------------------------------------------------------------------ Piste dessinée
        /// <summary>
        /// Tracé dessiné (virages, lacets, murs, replats), à la place des méandres : la piste tourne vraiment, la neige
        /// descend dans le sens de la piste et sa largeur est mesurée en travers. Null : piste classique (méandres).
        /// </summary>
        public PisteLayout Layout;
        /// <summary>Niveau de la piste (couleur des balises) ; None : balises orange et noires.</summary>
        public PisteLevel Level;
        /// <summary>
        /// Anticipation du guidage (s) : le cap vers lequel le rider revient sans commande est pris à cette distance
        /// devant lui (vitesse × durée), pour suivre les virages d'une piste dessinée. 0 : cap de la piste sous le rider.
        /// </summary>
        public float GuidanceLookAhead;

        // ------------------------------------------------------------------ Virages
        public float MeanderAmplitudeA = 22f;
        public float MeanderWavelengthA = 640f;
        public float MeanderAmplitudeB = 30f;
        public float MeanderWavelengthB = 1450f;

        // ------------------------------------------------------------------ Difficulté
        /// <summary>Distance caractéristique : difficulté = 1 − exp(−distance / DifficultyDistance).</summary>
        public float DifficultyDistance = 2500f;
        public float StartSpeedKmh = 72f;
        public float MaxSpeedKmh = 100f;
        /// <summary>Aucun obstacle sur la piste avant cette distance.</summary>
        public float SafeStartLength = 150f;
        /// <summary>Les obstacles apparaissent progressivement sur cette longueur après le départ sûr.</summary>
        public float ObstacleRampLength = 200f;
        public float MinObstaclesPerSegment = 0.8f;
        public float MaxObstaclesPerSegment = 4.6f;
        /// <summary>Part des sapins parmi les obstacles de la piste (le reste : rochers).</summary>
        public float TreeObstacleShare = 0.6f;
        /// <summary>Demi-largeur du couloir toujours libre (au départ, puis au maximum de difficulté).</summary>
        public float CorridorStartHalfWidth = 10f;
        public float CorridorEndHalfWidth = 5.5f;
        /// <summary>Écart du couloir libre par rapport à l'axe de la piste.</summary>
        public float CorridorStartAmplitude = 3f;
        public float CorridorEndAmplitude = 13f;
        /// <summary>Probabilité d'un tremplin sur un segment pair.</summary>
        public float KickerStartChance = 0.7f;
        public float KickerEndChance = 0.9f;
        public float KickerStartHeight = 1.4f;
        public float KickerEndHeight = 3.6f;
        public float CoinLineStartChance = 0.85f;
        public float CoinLineEndChance = 0.65f;
        public int CoinsPerLine = 7;
        public float CoinSpacing = 4f;
        public int BankTreesPerSegment = 16;
        public int EdgeTreesPerSegment = 4;
        public float BankRocksPerSegment = 1.5f;

        // ------------------------------------------------------------------ Arrivée
        /// <summary>
        /// Ligne d'arrivée (distance depuis l'origine du parcours) : la piste continue au-delà (on y freine), mais sans
        /// obstacle, tremplin ni pièce à partir de <see cref="FinishClearance"/> m avant. 0 = parcours sans fin.
        /// </summary>
        public float FinishZ = 0f;
        /// <summary>Longueur dégagée avant l'arrivée (m) : aucun obstacle ni réception de tremplin sur la ligne.</summary>
        public float FinishClearance = 25f;

        // ------------------------------------------------------------------ Projecteurs
        /// <summary>Espacement des paires de mâts d'éclairage le long de la piste (0 = aucun mât).</summary>
        public float LightSpacing = 50f;
        /// <summary>Distance des mâts au bord de la zone praticable (côté berge).</summary>
        public float LightEdgeOffset = 3.2f;
        /// <summary>Distance du premier mât depuis l'origine du parcours.</summary>
        public float LightStart = 45f;

        // ------------------------------------------------------------------ Balises
        /// <summary>
        /// Balises orange et noires de bord de piste (comme la piste des Alpes) : écart entre deux balises d'un même côté,
        /// le long de la piste (0 = aucune). Elles défilent sur les côtés : repères de vitesse.
        /// </summary>
        public float MarkerSpacing = 25f;
        /// <summary>Distance des balises au-delà du bord de la zone praticable (côté berge).</summary>
        public float MarkerEdgeOffset = 0.8f;
        /// <summary>Distance de la première balise (côté gauche) depuis l'origine du parcours.</summary>
        public float MarkerStart = 20f;
        /// <summary>
        /// Flaques de lumière (rendu) : la lumière part d'un point situé à <see cref="LightReach"/> m du mât vers la piste,
        /// à <see cref="LightHeight"/> m de haut, et porte à <see cref="LightRange"/> m. Plus la portée est grande par
        /// rapport à l'espacement des mâts, moins il y a de pénombre entre deux paires.
        /// </summary>
        public float LightReach = 30f;
        public float LightHeight = 22f;
        public float LightRange = 45f;

        // ------------------------------------------------------------------ Relief lointain
        public float BackdropChunkLength = 600f;
        public float BackdropRowSpacing = 30f;
        public float BackdropHalfWidth = 3000f;
        public float BackdropCellWidth = 60f;
        /// <summary>Le relief lointain passe sous la piste détaillée de cette marge (il ne la traverse jamais).</summary>
        public float BackdropMargin = 3.2f;
    }

    public enum EndlessObstacleKind
    {
        Tree,
        Rock,
    }

    /// <summary>Obstacle ou élément de décor (coordonnées locales du parcours).</summary>
    public struct EndlessObstacle
    {
        public EndlessObstacleKind Kind;
        public float X;
        public float Z;
        /// <summary>Sapin : hauteur. Rocher : plus grande dimension horizontale.</summary>
        public float Size;
        /// <summary>Rayon d'encombrement au sol (feuillage, rocher), pour l'espacement et le couloir libre.</summary>
        public float Radius;
        /// <summary>Rotation autour de la verticale (degrés).</summary>
        public float Yaw;
        /// <summary>Choix du modèle (modulo le nombre de modèles disponibles).</summary>
        public int Variant;
        /// <summary>Valeurs 0..1 pour les petites variations (largeur d'un sapin, aplatissement et inclinaison d'un rocher).</summary>
        public float ShapeA;
        public float ShapeB;
        public float ShapeC;
        /// <summary>Sur les berges (décor, limites naturelles) plutôt que sur la piste.</summary>
        public bool OnBank;
    }

    /// <summary>Tremplin posé sur la piste, dans l'axe du couloir libre.</summary>
    public struct EndlessKicker
    {
        public float X;
        public float Z;
        public float Width;
        public float Length;
        public float Height;
        /// <summary>Cap du tremplin (radians, 0 = +Z).</summary>
        public float Heading;
        /// <summary>
        /// Mètres selon X par mètre en travers de l'axe du tremplin (1 / cos du cap) : la bande dégagée garde sa largeur
        /// réelle sur une piste dessinée qui part en biais. 0 : comme 1 (piste classique).
        /// </summary>
        public float CrossScale;

        /// <summary>Début et fin de la zone dégagée : élan, rampe et réception.</summary>
        public float ZoneStart => Z - 30f;
        public float ZoneEnd => Z + Length + 55f;
        /// <summary>Demi-largeur de la bande dégagée autour de l'axe du tremplin.</summary>
        public float LaneHalfWidth => Width * 0.5f + 9f;

        /// <summary>Axe du tremplin prolongé (élan et réception), à la distance <paramref name="z"/>.</summary>
        public float LaneX(float z) => X + MathF.Tan(Heading) * (z - Z);

        /// <summary>Vrai si un objet de rayon <paramref name="radius"/> en (x, z) gênerait l'élan ou la réception.</summary>
        public bool Blocks(float x, float z, float radius)
            => z >= ZoneStart && z <= ZoneEnd
               && MathF.Abs(x - LaneX(z)) < (LaneHalfWidth + radius) * (CrossScale > 0f ? CrossScale : 1f);
    }

    /// <summary>Mât d'éclairage au bord de la piste (projecteur tourné vers l'axe).</summary>
    public struct EndlessLight
    {
        public float X;
        public float Z;
        /// <summary>-1 : à gauche de l'axe, +1 : à droite.</summary>
        public int Side;
    }

    /// <summary>Balise de bord de piste : poteau fin orange et noir, sans collision (décor et repère de vitesse).</summary>
    public struct EndlessMarker
    {
        public float X;
        public float Z;
        /// <summary>-1 : à gauche de l'axe, +1 : à droite.</summary>
        public int Side;
    }

    /// <summary>Pièce au sol (la hauteur est celle du terrain, plus la hauteur des pièces).</summary>
    public struct EndlessCoin
    {
        public float X;
        public float Z;
    }

    /// <summary>Contenu d'un segment : tremplin éventuel, obstacles, décor des berges, mâts, balises, pièces.</summary>
    public sealed class EndlessSegment
    {
        public int Index { get; private set; }
        public float StartZ { get; private set; }
        public float EndZ { get; private set; }
        public bool HasKicker;
        public EndlessKicker Kicker;
        public readonly List<EndlessObstacle> Obstacles = new List<EndlessObstacle>(48);
        public readonly List<EndlessCoin> Coins = new List<EndlessCoin>(16);
        public readonly List<EndlessLight> Lights = new List<EndlessLight>(4);
        public readonly List<EndlessMarker> Markers = new List<EndlessMarker>(8);

        internal void Reset(int index, float startZ, float endZ)
        {
            Index = index;
            StartZ = startZ;
            EndZ = endZ;
            HasKicker = false;
            Kicker = default;
            Obstacles.Clear();
            Coins.Clear();
            Lights.Clear();
            Markers.Clear();
        }
    }

    /// <summary>
    /// Parcours du mode Sans fin : une seule fonction de hauteur, continue et lisse, découpée en segments par le jeu
    /// (aucun trou ni marche entre deux segments : ils échantillonnent la même fonction sur les mêmes colonnes).
    /// La piste serpente doucement (virages de plus en plus marqués), sa pente augmente avec la distance, ainsi que la
    /// densité d'obstacles, la taille des tremplins et la vitesse plafond. Un couloir sinueux reste toujours libre.
    /// Tout dépend de la graine et de l'indice du segment : un segment régénéré est identique, dans n'importe quel ordre.
    ///
    /// Repère local : Z = distance depuis le départ (sens de la descente), X latéral, Y vers le haut.
    /// Logique pure (sans Unity), testée hors moteur ; la piste Unity (EndlessTrack) en construit les maillages.
    ///
    /// Piste dessinée (<see cref="EndlessCourseConfig.Layout"/>) : l'axe suit le tracé (vrais virages) ; l'altitude d'un
    /// point est celle de l'axe au pied de la perpendiculaire (la neige descend dans le sens de la piste, à plat en
    /// travers) ; toutes les largeurs sont mesurées perpendiculairement à la piste (<see cref="Across"/>,
    /// <see cref="LateralX"/>) : sur une rangée (Z constant), un mètre en travers vaut environ <see cref="Scale"/> mètres
    /// selon X. Sur une piste classique, rien ne change.
    /// </summary>
    public sealed class EndlessCourse
    {
        /// <summary>Distance du départ du rider depuis l'origine du parcours (m), sur le replat du premier segment.</summary>
        public const float RiderStartZ = 8f;

        private const float TwoPi = 2f * MathF.PI;
        /// <summary>Distance à l'axe à partir de laquelle collines et montagnes s'ajoutent (hors du maillage détaillé).</summary>
        private const float ReliefStart = 110f;

        private readonly GradientNoise2D _snowNoise;
        private readonly GradientNoise2D _reliefNoise;
        private readonly float _phaseA, _phaseB, _phaseC1, _phaseC2;
        private readonly float _kA, _kB, _kC1, _kC2, _kWave, _kRoller;
        private readonly PisteLayout _layout;

        public EndlessCourse(int seed, EndlessCourseConfig config = null)
        {
            Seed = seed;
            Config = config ?? new EndlessCourseConfig();
            _snowNoise = new GradientNoise2D(seed);
            _reliefNoise = new GradientNoise2D(seed * 7919 + 13);
            var rnd = new HashRandom(seed, 0, 1);
            _phaseA = rnd.Range(0f, TwoPi);
            _phaseB = rnd.Range(0f, TwoPi);
            _phaseC1 = rnd.Range(0f, TwoPi);
            _phaseC2 = rnd.Range(0f, TwoPi);
            _kA = TwoPi / Config.MeanderWavelengthA;
            _kB = TwoPi / Config.MeanderWavelengthB;
            _kC1 = TwoPi / 460f;
            _kC2 = TwoPi / 210f;
            _kWave = TwoPi / Config.GradientWaveLength;
            _kRoller = TwoPi / Config.RollerWavelength;
            _layout = Config.Layout;
        }

        public int Seed { get; }
        public EndlessCourseConfig Config { get; }
        public float SegmentLength => Config.SegmentLength;

        /// <summary>Vrai sur une piste dessinée (<see cref="EndlessCourseConfig.Layout"/>).</summary>
        public bool HasLayout => _layout != null;
        /// <summary>Tracé de la piste dessinée (null sur une piste classique).</summary>
        public PisteLayout Layout => _layout;

        /// <summary>Vrai si le parcours a une arrivée (<see cref="EndlessCourseConfig.FinishZ"/>).</summary>
        public bool HasFinish => Config.FinishZ > 0f;

        /// <summary>Vrai si du contenu (obstacle, pièce, tremplin et sa réception) peut se trouver en <paramref name="z"/>.</summary>
        public bool ContentAllowed(float z) => !HasFinish || z < Config.FinishZ - Config.FinishClearance;

        // ------------------------------------------------------------------ Difficulté

        /// <summary>Difficulté (0 au départ → 1), qui croît en douceur avec la distance.</summary>
        public float Difficulty(float z) => z <= 0f ? 0f : 1f - MathF.Exp(-z / Config.DifficultyDistance);

        /// <summary>Niveau affiché (1 → 10).</summary>
        public int Level(float z) => 1 + Math.Min(9, (int)(Difficulty(z) * 10f));

        /// <summary>Vitesse plafond (km/h), de plus en plus haute.</summary>
        public float SpeedCapKmh(float z) => SimMath.Lerp(Config.StartSpeedKmh, Config.MaxSpeedKmh, Difficulty(z));

        private float DifficultySlope(float z) => z <= 0f ? 0f : MathF.Exp(-z / Config.DifficultyDistance) / Config.DifficultyDistance;

        // ------------------------------------------------------------------ Tracé

        /// <summary>Position latérale de l'axe de la piste.</summary>
        public float CenterX(float z)
        {
            if (_layout != null) return _layout.CenterX(z);
            float m = Difficulty(z);
            if (m <= 0f) return 0f;
            return m * Meander(z);
        }

        /// <summary>Dérivée de <see cref="CenterX"/> (tangente de l'angle de l'axe).</summary>
        public float CenterSlope(float z)
        {
            if (_layout != null) return _layout.CenterSlope(z);
            if (z <= 0f) return 0f;
            var c = Config;
            float meanderSlope = c.MeanderAmplitudeA * _kA * MathF.Cos(_kA * z + _phaseA)
                               + c.MeanderAmplitudeB * _kB * MathF.Cos(_kB * z + _phaseB);
            return DifficultySlope(z) * Meander(z) + Difficulty(z) * meanderSlope;
        }

        /// <summary>Cap de l'axe de la piste (radians, 0 = +Z) : le rider y est guidé.</summary>
        public float Heading(float z) => _layout != null ? _layout.Heading(z) : MathF.Atan(CenterSlope(z));

        /// <summary>
        /// Cap vers lequel la glisse se réaligne d'elle-même (<see cref="SnowboardPhysics.TrackHeading"/>) : celui de la
        /// piste un peu plus loin (<see cref="EndlessCourseConfig.GuidanceLookAhead"/> secondes à cette vitesse), pour
        /// entamer les virages d'une piste dessinée comme un vrai rider ; celui de la piste ici sur les autres cartes.
        /// </summary>
        public float GuidanceHeading(float z, float speed) =>
            Heading(z + MathF.Max(0f, speed) * Config.GuidanceLookAhead);

        /// <summary>
        /// Mètres selon X par mètre en travers de la piste, sur la rangée <paramref name="z"/> (1 / cos du cap). Toujours
        /// 1 sur une piste classique (largeurs mesurées selon X, comme avant).
        /// </summary>
        public float Scale(float z)
        {
            if (_layout == null) return 1f;
            float s = _layout.CenterSlope(z);
            return MathF.Sqrt(1f + s * s);
        }

        /// <summary>
        /// Point de la rangée <paramref name="z"/> situé à <paramref name="across"/> m de l'axe, distance mesurée en
        /// travers de la piste (perpendiculairement à l'axe, courbure des virages comprise).
        /// </summary>
        public float LateralX(float z, float across)
        {
            if (_layout == null) return CenterX(z) + across;
            Bend(z, out _, out _, out float bend);
            return CenterX(z) + AcrossToQ(across, bend) * Scale(z);
        }

        /// <summary>Distance à l'axe (m, signée, mesurée en travers de la piste) d'un point du parcours.</summary>
        public float Across(float x, float z)
        {
            if (_layout == null) return x - CenterX(z);
            Bend(z, out _, out _, out float bend);
            return QToAcross((x - CenterX(z)) / Scale(z), bend);
        }

        // Piste dessinée : un point de la rangée z est repéré par q = écart selon X / Scale, égal à la distance à l'axe
        // en ligne droite. Dans un virage, l'intérieur se resserre : distance n = q − bend · q² (développement au second
        // ordre en q × courbure, assez précis sur la piste : rayon ≥ deux demi-largeurs), et le pied de la perpendiculaire
        // à l'axe n'est pas sur la rangée (FootZ). Au-delà des berges, la correction plafonne (BendSpan).

        /// <summary>Sinus et cosinus du cap, et « bend » = ½ × dcap/dz × sin² / cos (0 sur une piste classique).</summary>
        private void Bend(float z, out float sin, out float cos, out float bend)
        {
            float heading = _layout.Heading(z);
            sin = MathF.Sin(heading);
            cos = MathF.Cos(heading);
            bend = 0.5f * HeadingRate(z) * sin * sin / cos;
        }

        /// <summary>Variation du cap (rad par m selon Z), piste dessinée.</summary>
        private float HeadingRate(float z) => (_layout.Heading(z + 0.25f) - _layout.Heading(z - 0.25f)) * 2f;

        private float QToAcross(float q, float bend)
        {
            float b = BendSpan(q);
            return q - bend * b * b;
        }

        /// <summary>Inverse de <see cref="QToAcross"/> (Newton, deux pas suffisent : la correction est petite).</summary>
        private float AcrossToQ(float across, float bend)
        {
            float b = BendSpan(across);
            float q = across + bend * b * b;
            for (int i = 0; i < 2; i++)
            {
                b = BendSpan(q);
                float slope = 1f - 2f * bend * b * BendSpanSlope(q);
                q -= (q - bend * b * b - across) / slope;
            }
            return q;
        }

        /// <summary>Écart sur lequel joue la correction de courbure : exact jusqu'au sommet des berges, puis il plafonne.</summary>
        private float BendSpan(float q)
        {
            float q0 = Config.TrackHalfWidth;
            float a = MathF.Abs(q);
            if (a <= q0) return q;
            const float soft = 20f;
            return MathF.Sign(q) * (q0 + soft * MathF.Tanh((a - q0) / soft));
        }

        private float BendSpanSlope(float q)
        {
            float a = MathF.Abs(q) - Config.TrackHalfWidth;
            if (a <= 0f) return 1f;
            float t = MathF.Tanh(a / 20f);
            return 1f - t * t;
        }

        /// <summary>
        /// Z du pied de la perpendiculaire à l'axe menée du point (rangée <paramref name="row"/>, écart q) ; et sa
        /// distance à l'axe. L'altitude de la piste est celle de l'axe à ce pied : la neige descend dans le sens de la
        /// piste et reste à plat en travers, même dans les virages serrés.
        /// </summary>
        private float FootZ(in Row row, float q, out float across)
        {
            float sin = row.HeadingSin, cos = row.HeadingCos, rate = row.HeadingRate;
            float b = BendSpan(q);
            float bent = b * b * rate * sin;
            across = q - 0.5f * bent * sin / cos;
            // Premier ordre : q × sin du cap (plafonné au loin, TiltSpan) ; second ordre : courbure.
            return row.Z + TiltSpan(q) * sin + bent * (cos - 0.5f * sin * sin / cos);
        }

        private float Meander(float z)
            => Config.MeanderAmplitudeA * MathF.Sin(_kA * z + _phaseA) + Config.MeanderAmplitudeB * MathF.Sin(_kB * z + _phaseB);

        /// <summary>Axe du couloir toujours libre (aucun obstacle à moins de <see cref="CorridorHalfWidth"/> + rayon).</summary>
        public float CorridorX(float z) => _layout != null
            ? LateralX(z, CorridorAmplitude(z) * CorridorWave(z))
            : CenterX(z) + CorridorAmplitude(z) * CorridorWave(z);

        public float CorridorSlope(float z)
        {
            if (_layout != null) return (CorridorX(z + 0.25f) - CorridorX(z - 0.25f)) * 2f;
            float waveSlope = _kC1 * MathF.Cos(_kC1 * z + _phaseC1) + 0.35f * _kC2 * MathF.Cos(_kC2 * z + _phaseC2);
            float ampSlope = (Config.CorridorEndAmplitude - Config.CorridorStartAmplitude) * DifficultySlope(z);
            return CenterSlope(z) + ampSlope * CorridorWave(z) + CorridorAmplitude(z) * waveSlope;
        }

        public float CorridorHalfWidth(float z)
            => SimMath.Lerp(Config.CorridorStartHalfWidth, Config.CorridorEndHalfWidth, Difficulty(z));

        private float CorridorAmplitude(float z)
            => SimMath.Lerp(Config.CorridorStartAmplitude, Config.CorridorEndAmplitude, Difficulty(z));

        private float CorridorWave(float z) => MathF.Sin(_kC1 * z + _phaseC1) + 0.35f * MathF.Sin(_kC2 * z + _phaseC2);

        // ------------------------------------------------------------------ Relief

        /// <summary>Valeurs communes à toute une rangée (même Z) : calculées une fois par rangée de sommets.</summary>
        public struct Row
        {
            public float Z;
            /// <summary>Altitude de l'axe (pente seule).</summary>
            public float Base;
            /// <summary>Bosses régulières (rouleaux).</summary>
            public float Roller;
            /// <summary>Position latérale de l'axe.</summary>
            public float Center;
            /// <summary>Dérivée de l'axe (dX/dZ).</summary>
            public float CenterSlope;
            /// <summary>Mètres selon X par mètre en travers (<see cref="EndlessCourse.Scale"/>) ; 1 sur une piste classique.</summary>
            public float Scale;
            /// <summary>Dérivée de <see cref="Scale"/> selon Z.</summary>
            public float ScaleSlope;
            /// <summary>Piste dessinée : sinus et cosinus du cap (0 et 1 sur une piste classique).</summary>
            public float HeadingSin, HeadingCos;
            /// <summary>Piste dessinée : variation du cap (rad par m selon Z) ; 0 sur une piste classique.</summary>
            public float HeadingRate;
        }

        public Row RowAt(float z)
        {
            var row = new Row
            {
                Z = z,
                Base = BaseHeight(z),
                Roller = Roller(z),
                Center = CenterX(z),
                CenterSlope = CenterSlope(z),
                Scale = 1f,
                HeadingCos = 1f,
            };
            if (_layout != null)
            {
                float s = row.CenterSlope;
                row.Scale = MathF.Sqrt(1f + s * s);
                row.ScaleSlope = (Scale(z + 0.25f) - Scale(z - 0.25f)) * 2f;
                float heading = _layout.Heading(z);
                row.HeadingSin = MathF.Sin(heading);
                row.HeadingCos = MathF.Cos(heading);
                row.HeadingRate = HeadingRate(z);
            }
            return row;
        }

        /// <summary>
        /// Altitude de l'axe, intégrale exacte de la pente : pente de départ adoucie, puis pente qui augmente avec la
        /// difficulté, plus une lente alternance de passages raides et doux. En amont du départ, le terrain remonte.
        /// </summary>
        public float BaseHeight(float z)
        {
            if (_layout != null) return _layout.BaseHeight(z);
            var c = Config;
            float g0 = c.StartGradient;
            if (z <= 0f) return -(1f - c.StartEaseAmount) * g0 * z;
            float L = c.DifficultyDistance;
            float difficultyIntegral = z - L * (1f - MathF.Exp(-z / L));
            float drop = g0 * z + (c.EndGradient - g0) * difficultyIntegral + c.GradientWave * (1f - MathF.Cos(_kWave * z)) / _kWave;
            // Départ adouci : on rend une partie de la pente sur les premiers mètres (raccord lisse, dérivée continue).
            float t = MathF.Min(1f, z / c.StartEaseLength);
            float ease = c.StartEaseLength * (t - t * t * t + 0.5f * t * t * t * t);
            return -drop + g0 * c.StartEaseAmount * ease;
        }

        /// <summary>Pente locale de l'axe (dY/dZ, négative en descente).</summary>
        public float BaseSlope(float z)
        {
            if (_layout != null) return _layout.BaseSlope(z);
            var c = Config;
            float g0 = c.StartGradient;
            if (z <= 0f) return -(1f - c.StartEaseAmount) * g0;
            float g = g0 + (c.EndGradient - g0) * Difficulty(z) + c.GradientWave * MathF.Sin(_kWave * z);
            float t = MathF.Min(1f, z / c.StartEaseLength);
            float easeSlope = 1f - 3f * t * t + 2f * t * t * t;
            return -g + g0 * c.StartEaseAmount * easeSlope;
        }

        private float Roller(float z)
        {
            if (z <= 0f) return 0f;
            if (_layout != null) // phase comptée le long de la piste : crêtes en travers de la piste, régulières en virage
                return _layout.Rollers(z) * MathF.Sin(_kRoller * _layout.ArcLength(z)) * SmoothStep(0f, Config.StartEaseLength, z);
            return Config.RollerAmplitude * MathF.Sin(_kRoller * z) * SmoothStep(0f, Config.StartEaseLength, z);
        }

        /// <summary>
        /// Profil en travers à la distance <paramref name="d"/> de l'axe : plat au centre, berges en cuvette, puis le
        /// terrain continue de monter (raccord lisse au sommet des berges).
        /// </summary>
        public float BankProfile(float d)
        {
            var c = Config;
            if (d <= c.RideHalfWidth) return 0f;
            float span = c.TrackHalfWidth - c.RideHalfWidth;
            if (d <= c.TrackHalfWidth)
            {
                float t = (d - c.RideHalfWidth) / span;
                return c.BankHeight * t * t;
            }
            // Au sommet, la pente des berges (2 × hauteur / largeur) rejoint OuterRise sur 20 m.
            float e = d - c.TrackHalfWidth;
            float topSlope = 2f * c.BankHeight / span;
            const float blend = 20f;
            float s = MathF.Min(1f, e / blend);
            float easeIntegral = blend * (s - s * s * s + 0.5f * s * s * s * s);
            return c.BankHeight + c.OuterRise * e + (topSlope - c.OuterRise) * easeIntegral;
        }

        /// <summary>Altitude du terrain (piste, berges, puis collines et montagnes au loin).</summary>
        public float Height(in Row row, float x)
        {
            if (_layout != null)
            {
                // Piste dessinée : altitude et bosses de l'axe au pied de la perpendiculaire, berges selon la distance à
                // l'axe mesurée en travers.
                float zf = FootZ(row, (x - row.Center) / row.Scale, out float across);
                float dq = MathF.Abs(across);
                float hq = _layout.BaseHeight(zf) + Roller(zf) + SnowNoise(x, row.Z) + BankProfile(dq);
                if (dq > ReliefStart) hq += Relief(x, row.Z, dq);
                return hq;
            }
            float d = MathF.Abs(x - row.Center);
            float h = row.Base + row.Roller + SnowNoise(x, row.Z) + BankProfile(d);
            if (d > ReliefStart) h += Relief(x, row.Z, d);
            return h;
        }

        /// <summary>
        /// Écart en travers qui décale le pied de la perpendiculaire le long de l'axe (piste dessinée) : exact sur la piste
        /// détaillée et un peu au-delà, puis il plafonne en douceur (le relief lointain ne se met pas à pencher sur des
        /// kilomètres).
        /// </summary>
        private float TiltSpan(float q)
        {
            float q0 = Config.MeshHalfWidth + 40f;
            float a = MathF.Abs(q);
            if (a <= q0) return q;
            const float soft = 120f;
            return MathF.Sign(q) * (q0 + soft * MathF.Tanh((a - q0) / soft));
        }

        public float Height(float x, float z) => Height(RowAt(z), x);

        /// <summary>Normale du terrain (différences finies sur la fonction de hauteur : aucune couture entre segments).</summary>
        public Vector3 Normal(float x, float z)
        {
            const float e = 0.25f;
            float dx = Height(x + e, z) - Height(x - e, z);
            float dz = Height(x, z + e) - Height(x, z - e);
            return Vector3.Normalize(new Vector3(-dx, 2f * e, -dz));
        }

        private float SnowNoise(float x, float z)
            => Config.NoiseAmplitude * _snowNoise.Sample(x * Config.NoiseScale + 17.3f, z * Config.NoiseScale + 3.1f);

        /// <summary>Collines près de la piste, puis vrais sommets plus loin (même esprit que le décor de la Descente).</summary>
        private float Relief(float x, float z, float d)
        {
            float hills = 70f * SmoothStep(ReliefStart, 450f, d) * _reliefNoise.Sample01(x * 0.004f + 31.7f, z * 0.004f);
            float amp = 560f * SmoothStep(260f, 1600f, d) * (0.6f + 0.4f * _reliefNoise.Sample01(x * 0.0006f + 7f, z * 0.0006f));
            return amp > 0f ? hills + amp * Ridged(x, z) : hills;
        }

        private float Ridged(float x, float z)
        {
            float sum = 0f, norm = 0f, amp = 1f, freq = 1f / 950f, weight = 1f;
            for (int o = 0; o < 5; o++)
            {
                float n = _reliefNoise.Sample01(x * freq + 13.7f + o * 31.1f, z * freq + 7.3f + o * 17.9f);
                float r = 1f - MathF.Abs(n * 2f - 1f);
                r *= r;
                sum += r * amp * weight;
                norm += amp;
                weight = SimMath.Clamp01(r * 1.6f);
                amp *= 0.45f;
                freq *= 2.05f;
            }
            return sum / norm * 1.4f;
        }

        /// <summary>
        /// Relief lointain (maillage grossier, sans collider) : exact loin de la piste ; sous la piste détaillée, une
        /// version sans bosses ni bruit abaissée de <see cref="EndlessCourseConfig.BackdropMargin"/>, pour qu'il ne la
        /// traverse jamais malgré ses grandes mailles. Au-delà de la piste détaillée, il prolonge la vallée.
        /// </summary>
        public float BackdropHeight(in Row row, float x)
        {
            var c = Config;
            float d, baseHeight;
            if (_layout != null)
            {
                baseHeight = _layout.BaseHeight(FootZ(row, (x - row.Center) / row.Scale, out float across));
                d = MathF.Abs(across);
            }
            else
            {
                baseHeight = row.Base;
                d = MathF.Abs(x - row.Center);
            }
            float inner = c.MeshHalfWidth;
            float outer = c.MeshHalfWidth + 40f;
            if (d >= outer) return Height(row, x);
            float safe = baseHeight + BankProfile(d) - c.BackdropMargin;
            if (d <= inner) return safe;
            return safe + (Height(row, x) - safe) * SmoothStep(inner, outer, d);
        }

        public float BackdropHeight(float x, float z) => BackdropHeight(RowAt(z), x);

        // ------------------------------------------------------------------ Maillages

        /// <summary>
        /// Colonnes (écart à l'axe) des segments détaillés : 2 m sur la zone praticable, 4 m sur les berges, 5 m au-delà.
        /// Les mêmes pour tous les segments : leurs bords se raccordent sommet à sommet.
        /// </summary>
        public float[] MeshColumns()
        {
            var c = Config;
            var list = new List<float>();
            AddSpan(list, 0f, c.RideHalfWidth, 2f);
            AddSpan(list, c.RideHalfWidth, c.TrackHalfWidth, 4f);
            AddSpan(list, c.TrackHalfWidth, c.MeshHalfWidth, 5f);
            return Mirror(list);
        }

        /// <summary>Colonnes du relief lointain : serrées près de la piste (sommets aux cassures des berges), larges au loin.</summary>
        public float[] BackdropColumns()
        {
            var c = Config;
            var list = new List<float> { 0f };
            if (c.RideHalfWidth > 20f + 1e-3f) list.Add(20f); // colonnes croissantes, même pour une piste étroite
            list.Add(c.RideHalfWidth);
            if (_layout != null)
            {
                // Piste dessinée : berges courtes et raides, virages serrés : des sommets sur la berge et à son sommet,
                // sinon les grandes mailles du fond traverseraient la berge entre deux sommets.
                AddSpan(list, c.RideHalfWidth, c.TrackHalfWidth, 5f);
                AddSpan(list, c.TrackHalfWidth, c.MeshHalfWidth, 10f);
            }
            else AddSpan(list, c.RideHalfWidth, c.MeshHalfWidth, 15f);
            AddSpan(list, c.MeshHalfWidth, c.MeshHalfWidth + 40f, 20f);
            AddSpan(list, c.MeshHalfWidth + 40f, c.BackdropHalfWidth, c.BackdropCellWidth);
            return Mirror(list);
        }

        private static void AddSpan(List<float> list, float from, float to, float step)
        {
            int n = Math.Max(1, (int)MathF.Ceiling((to - from) / step - 1e-4f));
            for (int i = 1; i <= n; i++)
            {
                float v = i == n ? to : from + i * (to - from) / n;
                if (list.Count == 0 || v > list[list.Count - 1] + 1e-3f) list.Add(v);
            }
        }

        private static float[] Mirror(List<float> positive)
        {
            if (positive.Count == 0 || positive[0] > 1e-4f) positive.Insert(0, 0f);
            var result = new float[positive.Count * 2 - 1];
            int mid = positive.Count - 1;
            for (int i = 0; i < positive.Count; i++)
            {
                result[mid + i] = positive[i];
                result[mid - i] = -positive[i];
            }
            return result;
        }

        // ------------------------------------------------------------------ Contenu des segments

        public static int SegmentIndex(float z, float segmentLength) => (int)MathF.Floor(z / segmentLength);

        /// <summary>
        /// Tremplin du segment <paramref name="segment"/>, s'il y en a un : seulement sur les segments pairs (jamais deux à
        /// la suite), le premier toujours au segment 2 ; posé sur le couloir libre, plus haut avec la difficulté. Sur une
        /// piste dessinée, seulement au début des tronçons à tremplin (lignes droites), jamais dans un virage.
        /// </summary>
        public bool TryGetKicker(int segment, out EndlessKicker kicker)
        {
            kicker = default;
            var c = Config;
            var rnd = new HashRandom(Seed, segment, 101);
            float start = segment * c.SegmentLength;
            float z;
            if (_layout != null)
            {
                // Piste dessinée : un tremplin au début de chaque tronçon qui en prévoit un (lignes droites), selon sa
                // probabilité ; aucun ailleurs.
                if (!TryFindKickerLeg(start, start + c.SegmentLength, out z, out float chance)) return false;
                if (rnd.Next01() > chance) return false;
                z += rnd.Range(-3f, 3f);
            }
            else
            {
                if (segment < 2 || (segment & 1) != 0) return false;
                float chance = SimMath.Lerp(c.KickerStartChance, c.KickerEndChance, Difficulty(start));
                if (rnd.Next01() > chance && segment != 2) return false;
                z = start + 10f + rnd.Next01() * 20f;
            }

            float height = SimMath.Lerp(c.KickerStartHeight, c.KickerEndHeight, Difficulty(z)) * rnd.Range(0.85f, 1.15f);
            float width = 4.5f + height;
            float limit = c.RideHalfWidth - width * 0.5f - 2f;
            float heading = MathF.Atan(CorridorSlope(z));
            var k = new EndlessKicker
            {
                X = LateralX(z, SimMath.Clamp(Across(CorridorX(z), z), -limit, limit)),
                Z = z,
                Width = width,
                Length = 2.2f * height + 2.6f,
                Height = height,
                Heading = heading,
                CrossScale = _layout != null ? 1f / MathF.Cos(heading) : 0f,
            };
            // Parcours avec arrivée : la réception d'un tremplin ne déborde jamais sur la ligne.
            if (!ContentAllowed(k.ZoneEnd)) return false;
            // Piste dessinée : pas de tremplin dont la réception partirait dans un virage.
            if (_layout != null && MathF.Abs(Heading(k.ZoneEnd) - Heading(k.ZoneStart)) > 10f * SimMath.Deg2Rad) return false;
            kicker = k;
            return true;
        }

        /// <summary>Distance entre le début d'un tronçon à tremplin et le tremplin (piste dessinée).</summary>
        public const float KickerLegOffset = 16f;

        /// <summary>
        /// Piste dessinée : tremplin prévu dans [<paramref name="from"/>, <paramref name="to"/>[ : <see cref="KickerLegOffset"/>
        /// après le début d'un tronçon dont <see cref="PisteLeg.Kickers"/> est positif, à chaque tour du tracé.
        /// </summary>
        private bool TryFindKickerLeg(float from, float to, out float z, out float chance)
        {
            z = 0f;
            chance = 0f;
            if (to <= 0f) return false;
            float period = _layout.Period;
            int firstLap = Math.Max(0, (int)MathF.Floor((from - KickerLegOffset) / period));
            for (int lap = firstLap; lap <= firstLap + 1; lap++)
            {
                for (int i = 0; i < _layout.LegCount; i++)
                {
                    float k = _layout.Leg(i).Kickers;
                    if (k <= 0f) continue;
                    float at = lap * period + _layout.LegStart(i) + KickerLegOffset;
                    if (at < from || at >= to) continue;
                    z = at;
                    chance = k;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Nombre de pièces du départ jusqu'à l'arrivée (parcours avec arrivée) : pièces au sol, plus
        /// <paramref name="coinsPerKicker"/> par tremplin (celles de la rampe et du saut, posées par le jeu).
        /// </summary>
        public int CountCoins(int coinsPerKicker, EndlessSegment scratch = null)
        {
            if (!HasFinish) return 0;
            scratch ??= new EndlessSegment();
            int total = 0;
            int last = SegmentIndex(Config.FinishZ, Config.SegmentLength);
            for (int i = 0; i <= last; i++)
            {
                Generate(i, scratch);
                total += scratch.Coins.Count;
                if (scratch.HasKicker) total += coinsPerKicker;
            }
            return total;
        }

        /// <summary>Remplit <paramref name="output"/> avec le contenu du segment (toujours le même pour un même indice).</summary>
        public void Generate(int segment, EndlessSegment output)
        {
            var c = Config;
            float start = segment * c.SegmentLength;
            float end = start + c.SegmentLength;
            output.Reset(segment, start, end);
            if (TryGetKicker(segment, out var kicker))
            {
                output.HasKicker = true;
                output.Kicker = kicker;
            }

            // Tremplins voisins : leur élan et leur réception restent dégagés.
            Span<EndlessKicker> kickers = stackalloc EndlessKicker[4];
            int kickerCount = 0;
            for (int j = segment - 2; j <= segment + 1; j++)
                if (TryGetKicker(j, out var k)) kickers[kickerCount++] = k;

            PlaceLights(output, start, end);
            var rnd = new HashRandom(Seed, segment, 202);
            PlaceTrackObstacles(ref rnd, output, start, end, kickers.Slice(0, kickerCount));
            PlaceBankDecor(ref rnd, output, start, end, kickers.Slice(0, kickerCount));
            PlaceMarkers(output, start, end);
            PlaceCoins(ref rnd, output, segment, start);
        }

        /// <summary>Rayon d'une balise (m), pour l'écarter du décor.</summary>
        public const float MarkerRadius = 0.05f;

        /// <summary>
        /// Balises de bord de piste en quinconce : une tous les <see cref="EndlessCourseConfig.MarkerSpacing"/> m de chaque
        /// côté, la droite décalée d'un demi-écart (comme la piste des Alpes), juste au-delà de la zone praticable. Posées
        /// après le décor : une balise qui tomberait dans un sapin, un rocher ou un mât est sautée. Avec une arrivée, elles
        /// s'arrêtent un peu après l'arche. Aucun tirage au hasard : le reste du contenu ne change pas.
        /// </summary>
        private void PlaceMarkers(EndlessSegment output, float start, float end)
        {
            var c = Config;
            if (c.MarkerSpacing <= 0f) return;
            float last = HasFinish ? c.FinishZ + 40f : float.MaxValue;
            float d = c.RideHalfWidth + c.MarkerEdgeOffset;
            if (_layout != null)
            {
                PlaceMarkersAlongTrack(output, start, end, last, d);
                return;
            }
            for (int side = -1; side <= 1; side += 2)
            {
                float origin = c.MarkerStart + (side > 0 ? c.MarkerSpacing * 0.5f : 0f);
                int first = Math.Max(0, (int)MathF.Ceiling((start - origin) / c.MarkerSpacing - 1e-4f));
                for (int k = first; ; k++)
                {
                    float z = origin + k * c.MarkerSpacing;
                    if (z >= end || z > last) break;
                    if (z < start) continue;
                    float x = CenterX(z) + side * d;
                    if (TooClose(output.Obstacles, x, z, MarkerRadius, 0.3f) || NearLight(output.Lights, x, z, MarkerRadius)) continue;
                    output.Markers.Add(new EndlessMarker { X = x, Z = z, Side = side });
                }
            }
        }

        /// <summary>
        /// Balises d'une piste dessinée : même quinconce, mais l'écart est compté le long de la piste (longueur parcourue),
        /// pour qu'elles restent régulières dans les virages, et elles sont posées en travers de l'axe.
        /// </summary>
        private void PlaceMarkersAlongTrack(EndlessSegment output, float start, float end, float last, float d)
        {
            var c = Config;
            float a0 = _layout.ArcLength(start), a1 = _layout.ArcLength(end);
            for (int side = -1; side <= 1; side += 2)
            {
                float origin = c.MarkerStart + (side > 0 ? c.MarkerSpacing * 0.5f : 0f);
                int first = Math.Max(0, (int)MathF.Ceiling((a0 - origin) / c.MarkerSpacing - 1e-4f));
                for (int k = first; ; k++)
                {
                    float a = origin + k * c.MarkerSpacing;
                    if (a >= a1) break;
                    float z = _layout.ZAtArcLength(a);
                    if (z >= end || z > last) break;
                    if (z < start) continue;
                    float x = LateralX(z, side * d);
                    if (TooClose(output.Obstacles, x, z, MarkerRadius, 0.3f) || NearLight(output.Lights, x, z, MarkerRadius)) continue;
                    output.Markers.Add(new EndlessMarker { X = x, Z = z, Side = side });
                }
            }
        }

        /// <summary>
        /// Mâts d'éclairage par paires (un de chaque côté), tous les <see cref="EndlessCourseConfig.LightSpacing"/> mètres,
        /// juste au-delà de la zone praticable : jamais sur la trajectoire.
        /// </summary>
        private void PlaceLights(EndlessSegment output, float start, float end)
        {
            var c = Config;
            if (c.LightSpacing <= 0f) return;
            int first = Math.Max(0, (int)MathF.Ceiling((start - c.LightStart) / c.LightSpacing - 1e-4f));
            for (int k = first; ; k++)
            {
                float z = c.LightStart + k * c.LightSpacing;
                if (z >= end) break;
                if (z < start) continue;
                float d = c.RideHalfWidth + c.LightEdgeOffset;
                output.Lights.Add(new EndlessLight { X = LateralX(z, -d), Z = z, Side = -1 });
                output.Lights.Add(new EndlessLight { X = LateralX(z, d), Z = z, Side = 1 });
            }
        }

        /// <summary>Vrai si un objet de rayon <paramref name="radius"/> en (x, z) toucherait un mât d'éclairage.</summary>
        private static bool NearLight(List<EndlessLight> lights, float x, float z, float radius)
        {
            foreach (var l in lights)
            {
                float dx = l.X - x, dz = l.Z - z, r = radius + 2f;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        private void PlaceTrackObstacles(ref HashRandom rnd, EndlessSegment output, float start, float end,
                                         ReadOnlySpan<EndlessKicker> kickers)
        {
            var c = Config;
            if (start < c.SafeStartLength) return;
            float mid = (start + end) * 0.5f;
            float ramp = SmoothStep(c.SafeStartLength, c.SafeStartLength + c.ObstacleRampLength, mid);
            float expected = SimMath.Lerp(c.MinObstaclesPerSegment, c.MaxObstaclesPerSegment, Difficulty(mid)) * ramp;
            if (_layout != null) expected *= MathF.Max(0f, _layout.LegAt(mid).Obstacles);
            int count = (int)expected + (rnd.Next01() < expected - (int)expected ? 1 : 0);

            int placed = 0;
            for (int attempt = 0; attempt < count * 10 && placed < count; attempt++)
            {
                var o = new EndlessObstacle
                {
                    Kind = rnd.Next01() < c.TreeObstacleShare ? EndlessObstacleKind.Tree : EndlessObstacleKind.Rock,
                    Z = rnd.Range(start + 2f, end - 2f),
                    Yaw = rnd.Range(0f, 360f),
                    Variant = rnd.Next(1024),
                    ShapeA = rnd.Next01(),
                    ShapeB = rnd.Next01(),
                    ShapeC = rnd.Next01(),
                };
                SizeObstacle(ref o, ref rnd, onBank: false);
                o.X = LateralX(o.Z, rnd.Range(-c.RideHalfWidth + 1.5f, c.RideHalfWidth - 1.5f));

                if (!ContentAllowed(o.Z)) continue;
                if (BlocksKicker(kickers, o.X, o.Z, o.Radius)) continue;
                if (MathF.Abs(Across(o.X, o.Z) - Across(CorridorX(o.Z), o.Z)) < CorridorHalfWidth(o.Z) + o.Radius) continue;
                if (TooClose(output.Obstacles, o.X, o.Z, o.Radius, 4f)) continue;
                output.Obstacles.Add(o);
                placed++;
            }
        }

        /// <summary>Forêt sur les berges, sapins de lisière et rochers : décor et limites naturelles (on y chute aussi).</summary>
        private void PlaceBankDecor(ref HashRandom rnd, EndlessSegment output, float start, float end,
                                    ReadOnlySpan<EndlessKicker> kickers)
        {
            var c = Config;
            int bankTrees = c.BankTreesPerSegment;
            int edgeTrees = c.EdgeTreesPerSegment;
            if (_layout != null)
            {
                // Piste dessinée : alpage dégagé ou forêt dense selon le tronçon.
                float forest = MathF.Max(0f, _layout.LegAt(0.5f * (start + end)).Forest);
                bankTrees = (int)MathF.Round(bankTrees * forest);
                edgeTrees = (int)MathF.Round(edgeTrees * forest);
            }
            int rocks = (int)c.BankRocksPerSegment + (rnd.Next01() < c.BankRocksPerSegment - (int)c.BankRocksPerSegment ? 1 : 0);
            int total = bankTrees + edgeTrees + rocks;
            for (int i = 0, attempts = 0; i < total && attempts < total * 4; attempts++)
            {
                bool rock = i >= bankTrees + edgeTrees;
                bool edge = !rock && i >= bankTrees;
                var o = new EndlessObstacle
                {
                    Kind = rock ? EndlessObstacleKind.Rock : EndlessObstacleKind.Tree,
                    Z = rnd.Range(start + 0.5f, end - 0.5f),
                    Yaw = rnd.Range(0f, 360f),
                    Variant = rnd.Next(1024),
                    ShapeA = rnd.Next01(),
                    ShapeB = rnd.Next01(),
                    ShapeC = rnd.Next01(),
                    OnBank = true,
                };
                float side = rnd.Next01() < 0.5f ? -1f : 1f;
                float d;
                if (rock)
                {
                    o.Size = SimMath.Lerp(1.4f, 5f, rnd.Next01());
                    o.Radius = o.Size * 0.5f;
                    d = SimMath.Lerp(c.RideHalfWidth + 3f, c.MeshHalfWidth - 6f, rnd.Next01());
                }
                else if (edge)
                {
                    o.Size = SimMath.Lerp(4.5f, 10f, rnd.Next01());
                    o.Radius = 0.3f * o.Size;
                    d = SimMath.Lerp(c.RideHalfWidth + 6.5f, c.RideHalfWidth + 14f, rnd.Next01());
                }
                else
                {
                    o.Size = SimMath.Lerp(7f, 15f, rnd.Next01());
                    o.Radius = 0.3f * o.Size;
                    d = SimMath.Lerp(c.RideHalfWidth + 5f, c.MeshHalfWidth - 3f, MathF.Sqrt(rnd.Next01()));
                }
                o.X = LateralX(o.Z, side * d);
                if (TooClose(output.Obstacles, o.X, o.Z, o.Radius * 0.5f, 0.5f)) continue;
                if (NearLight(output.Lights, o.X, o.Z, o.Radius * 0.5f)) continue;
                // Piste dessinée étroite : l'élan et la réception d'un tremplin débordent sur les berges, gardées dégagées.
                if (_layout != null && BlocksKicker(kickers, o.X, o.Z, o.Radius)) continue;
                output.Obstacles.Add(o);
                i++;
            }
        }

        private void PlaceCoins(ref HashRandom rnd, EndlessSegment output, int segment, float start)
        {
            var c = Config;
            if (segment < 1) return;
            if (output.HasKicker)
            {
                // Trois pièces sur l'élan, dans l'axe du tremplin (les pièces de la rampe et du saut sont posées par le jeu).
                var k = output.Kicker;
                float slope = MathF.Tan(k.Heading);
                for (int i = 3; i >= 1; i--)
                {
                    float z = k.Z - 8f * i;
                    TryAddCoin(output, k.X - slope * (k.Z - z), z);
                }
                return;
            }
            float chance = SimMath.Lerp(c.CoinLineStartChance, c.CoinLineEndChance, Difficulty(start));
            if (rnd.Next01() > chance) return;

            // Ligne de pièces le long du couloir libre : droite, en S ou en diagonale.
            int pattern = rnd.Next(4);
            float z0 = start + 6f;
            for (int i = 0; i < c.CoinsPerLine; i++)
            {
                float u = i / (float)Math.Max(1, c.CoinsPerLine - 1);
                float offset;
                switch (pattern)
                {
                    case 1: offset = 3f * MathF.Sin(u * TwoPi); break;
                    case 2: offset = SimMath.Lerp(-3.5f, 3.5f, u); break;
                    case 3: offset = SimMath.Lerp(3.5f, -3.5f, u); break;
                    default: offset = 0f; break;
                }
                float z = z0 + i * c.CoinSpacing;
                TryAddCoin(output, CorridorX(z) + offset * Scale(z), z);
            }
        }

        private void TryAddCoin(EndlessSegment output, float x, float z)
        {
            if (!ContentAllowed(z)) return;
            foreach (var o in output.Obstacles)
            {
                float dx = o.X - x, dz = o.Z - z, r = o.Radius + 1.5f;
                if (dx * dx + dz * dz < r * r) return;
            }
            output.Coins.Add(new EndlessCoin { X = x, Z = z });
        }

        private static void SizeObstacle(ref EndlessObstacle o, ref HashRandom rnd, bool onBank)
        {
            if (o.Kind == EndlessObstacleKind.Tree)
            {
                o.Size = SimMath.Lerp(6f, 11f, rnd.Next01());
                o.Radius = 0.3f * o.Size;
            }
            else
            {
                o.Size = SimMath.Lerp(1.9f, 4.2f, rnd.Next01());
                o.Radius = o.Size * 0.5f;
            }
            o.OnBank = onBank;
        }

        private static bool BlocksKicker(ReadOnlySpan<EndlessKicker> kickers, float x, float z, float radius)
        {
            foreach (var k in kickers)
                if (k.Blocks(x, z, radius)) return true;
            return false;
        }

        private static bool TooClose(List<EndlessObstacle> placed, float x, float z, float radius, float gap)
        {
            foreach (var o in placed)
            {
                float dx = o.X - x, dz = o.Z - z, r = o.Radius + radius + gap;
                if (dx * dx + dz * dz < r * r) return true;
            }
            return false;
        }

        /// <summary>smoothstep GLSL (0 en dessous de <paramref name="e0"/>, 1 au-dessus de <paramref name="e1"/>).</summary>
        public static float SmoothStep(float e0, float e1, float x)
        {
            float t = SimMath.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>Générateur pseudo-aléatoire sans allocation (SplitMix64), reproductible à partir de (graine, indice, sel).</summary>
    public struct HashRandom
    {
        private ulong _state;

        public HashRandom(int seed, int index, int salt)
        {
            _state = (ulong)(uint)seed * 0x9E3779B97F4A7C15UL
                     ^ (ulong)(uint)index * 0xC2B2AE3D27D4EB4FUL
                     ^ (ulong)(uint)salt * 0x165667B19E3779F9UL;
            NextULong();
        }

        public ulong NextULong()
        {
            ulong z = _state += 0x9E3779B97F4A7C15UL;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>Nombre dans [0, 1[.</summary>
        public float Next01() => (NextULong() >> 40) * (1f / 16777216f);

        public float Range(float min, float max) => min + (max - min) * Next01();

        /// <summary>Entier dans [0, <paramref name="count"/>[.</summary>
        public int Next(int count) => count <= 1 ? 0 : (int)((NextULong() >> 33) % (ulong)count);
    }

    /// <summary>Bruit de gradient 2D (Perlin amélioré), reproductible à partir d'une graine. Sortie dans [-1, 1].</summary>
    public sealed class GradientNoise2D
    {
        private readonly int[] _perm = new int[512];

        public GradientNoise2D(int seed)
        {
            var p = new int[256];
            for (int i = 0; i < 256; i++) p[i] = i;
            var rnd = new HashRandom(seed, 0, 7);
            for (int i = 255; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (p[i], p[j]) = (p[j], p[i]);
            }
            for (int i = 0; i < 512; i++) _perm[i] = p[i & 255];
        }

        public float Sample(float x, float y)
        {
            float fx = MathF.Floor(x), fy = MathF.Floor(y);
            int xi = (int)fx & 255, yi = (int)fy & 255;
            float xf = x - fx, yf = y - fy;
            float u = Fade(xf), v = Fade(yf);
            int a = _perm[xi] + yi, b = _perm[xi + 1] + yi;
            float x1 = Lerp(Grad(_perm[a], xf, yf), Grad(_perm[b], xf - 1f, yf), u);
            float x2 = Lerp(Grad(_perm[a + 1], xf, yf - 1f), Grad(_perm[b + 1], xf - 1f, yf - 1f), u);
            return Lerp(x1, x2, v);
        }

        /// <summary>Même bruit ramené dans [0, 1] (comme Mathf.PerlinNoise).</summary>
        public float Sample01(float x, float y) => SimMath.Clamp01(0.5f + 0.5f * Sample(x, y));

        private static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static float Grad(int hash, float x, float y)
        {
            switch (hash & 7)
            {
                case 0: return x + y;
                case 1: return -x + y;
                case 2: return x - y;
                case 3: return -x - y;
                case 4: return x;
                case 5: return -x;
                case 6: return y;
                default: return -y;
            }
        }
    }
}
