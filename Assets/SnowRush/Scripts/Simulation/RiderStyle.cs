using System;

namespace SnowRush.Simulation
{
    /// <summary>Mouvement de style au sol, quand le rider file tout droit (purement visuel).</summary>
    public enum GlideStyle
    {
        None = 0,
        /// <summary>Appui sur le nez : la queue se lève, le poids passe sur le pied avant.</summary>
        NosePress = 1,
        /// <summary>Appui sur la queue : le nez se lève, le poids passe sur le pied arrière.</summary>
        TailPress = 2,
        /// <summary>Deux rebonds sur les genoux.</summary>
        Bounce = 3,
        /// <summary>Coup d'œil en arrière, par-dessus l'épaule.</summary>
        LookBack = 4,
    }

    /// <summary>Style pendant un saut sans figure (purement visuel).</summary>
    public enum AirStyle
    {
        None = 0,
        /// <summary>La planche pivote sous le buste puis revient dans l'axe avant la réception.</summary>
        Shifty = 1,
        /// <summary>Genoux ramenés vers la poitrine au sommet du saut, jambes tendues pour la réception.</summary>
        TuckKnees = 2,
        /// <summary>Bras grands ouverts pendant le vol.</summary>
        ArmsWide = 3,
    }

    /// <summary>Petite célébration après une figure réussie (purement visuelle).</summary>
    public enum Cheer
    {
        None = 0,
        /// <summary>Poing levé, deux fois.</summary>
        FistPump = 1,
        /// <summary>Les deux bras en V (grosses figures).</summary>
        ArmsUp = 2,
        /// <summary>Bras tendu vers la suite de la piste.</summary>
        Point = 3,
    }

    /// <summary>État du rider lu par la couche de style à chaque image.</summary>
    public struct RiderStyleInput
    {
        public RiderPhase Phase;
        /// <summary>Vitesse (m/s).</summary>
        public float Speed;
        /// <summary>Direction demandée par le joueur, -1 à 1.</summary>
        public float Steer;
        public float Carve;
        public float Skid;
        public float Brake;
        /// <summary>Vitesse verticale (m/s, + vers le haut).</summary>
        public float VerticalSpeed;
        /// <summary>Vrai si le joueur fait une figure en l'air (rotation, flip ou grab).</summary>
        public bool Tricking;
    }

    /// <summary>
    /// Couche de « style » du rider : choisit et cadence des mouvements visuels qui rendent la glisse vivante.
    /// <list type="bullet">
    /// <item>En ligne droite et au calme : appui sur le nez ou la queue, rebonds, coup d'œil en arrière.</item>
    /// <item>Pendant un saut sans figure : shifty, genoux groupés ou bras écartés.</item>
    /// <item>À la réception d'un gros saut, une main se pose sur la neige.</item>
    /// <item>Après une figure parfaite, une courte célébration.</item>
    /// <item>Sur un tremplin, le rider se charge sur ses jambes avant de décoller.</item>
    /// </list>
    /// Tout est déterministe et sans Unity : l'animation lit des poids (0 à 1) et des temps, la physique n'est
    /// jamais touchée. Une commande du joueur (virage, frein, figure) relâche aussitôt le mouvement en cours.
    /// </summary>
    public sealed class RiderStyle
    {
        /// <summary>Temps de ligne droite avant le premier mouvement de style (s).</summary>
        public const float FirstGlideDelay = 2.2f;
        /// <summary>Temps de ligne droite entre deux mouvements (s), tiré entre ces deux valeurs.</summary>
        public const float MinGlideDelay = 3f, MaxGlideDelay = 6f;
        /// <summary>Vitesses (m/s) entre lesquelles les mouvements de style au sol sont possibles.</summary>
        public const float MinGlideSpeed = 3f, MaxGlideSpeed = 24f;
        /// <summary>Durées d'entrée et de sortie d'un mouvement (s).</summary>
        public const float FadeIn = 0.25f, FadeOut = 0.3f;
        /// <summary>Temps (s) pour relâcher un mouvement quand le joueur reprend la main.</summary>
        public const float ReleaseTime = 0.2f;
        /// <summary>Calme exigé après une réception avant un mouvement au sol (s).</summary>
        public const float AfterLandingCalm = 1.2f;

        /// <summary>Délai (s) entre la réception et la célébration, et durée de la célébration.</summary>
        public const float CheerDelay = 0.3f, CheerDuration = 1.15f;
        /// <summary>Main posée : vitesse d'impact (m/s) ou temps de vol (s) à partir desquels elle apparaît.</summary>
        public const float HandTouchImpact = 4.5f, HandTouchAirTime = 1.2f;
        /// <summary>Main posée : montée, maintien et fin (s depuis la réception).</summary>
        public const float HandTouchIn = 0.12f, HandTouchHold = 0.35f, HandTouchDuration = 0.7f;
        /// <summary>Shifty : début (s de vol) et durée de l'aller-retour (s).</summary>
        public const float ShiftyStart = 0.12f, ShiftyDuration = 0.75f;

        public GlideStyle Glide { get; private set; }
        /// <summary>Poids du mouvement au sol (0 à 1).</summary>
        public float GlideWeight { get; private set; }
        /// <summary>Temps écoulé depuis le début du mouvement au sol (s).</summary>
        public float GlideTime { get; private set; }
        /// <summary>Avancement du mouvement au sol (0 à 1).</summary>
        public float GlideProgress => Glide == GlideStyle.None ? 0f : Clamp01(GlideTime / Duration(Glide));

        public AirStyle Air { get; private set; }
        /// <summary>Poids du style en l'air (0 à 1).</summary>
        public float AirWeight { get; private set; }
        /// <summary>Sens du shifty : +1 ou -1, alterné d'un saut à l'autre.</summary>
        public int AirSide { get; private set; } = 1;

        public Cheer Cheer { get; private set; }
        /// <summary>Poids de la célébration (0 à 1).</summary>
        public float CheerWeight { get; private set; }
        /// <summary>Temps écoulé depuis le début de la célébration (s ; négatif pendant le délai).</summary>
        public float CheerTime { get; private set; }

        /// <summary>Main posée sur la neige après une grosse réception (0 à 1).</summary>
        public float HandTouch { get; private set; }
        /// <summary>Côté de la main posée : -1 côté talons (derrière le rider), +1 côté pointes (devant).</summary>
        public int HandTouchSide { get; private set; } = -1;

        /// <summary>Charge sur les jambes en montant un tremplin (0 à 1).</summary>
        public float Preload { get; private set; }

        private static readonly GlideStyle[] GlideChoices =
            { GlideStyle.NosePress, GlideStyle.Bounce, GlideStyle.LookBack, GlideStyle.TailPress };
        private static readonly AirStyle[] AirChoices = { AirStyle.Shifty, AirStyle.TuckKnees, AirStyle.ArmsWide };
        private static readonly Cheer[] SmallCheers = { Cheer.FistPump, Cheer.Point };

        private uint _seed;
        private float _calmTime;
        private float _nextGlideDelay = FirstGlideDelay;
        private bool _glideReleased;
        private int _lastGlide = -1, _lastAir = -1, _lastCheer = -1;
        private float _airTime;
        private bool _airCancelled;
        private bool _cheerFading;
        private float _handTime = -1f;
        private float _sinceLanding = AfterLandingCalm;
        private int _landings;

        public RiderStyle(uint seed = 0x5EED5u)
        {
            _seed = seed == 0u ? 1u : seed;
        }

        /// <summary>Durée d'un mouvement au sol (s).</summary>
        public static float Duration(GlideStyle g)
        {
            switch (g)
            {
                case GlideStyle.NosePress:
                case GlideStyle.TailPress: return 1.4f;
                case GlideStyle.Bounce: return 1.1f;
                case GlideStyle.LookBack: return 1.6f;
                default: return 1f;
            }
        }

        /// <summary>Vrai si la réception mérite une célébration : figure réelle (ou très gros saut) posée parfaitement.</summary>
        public static bool DeservesCheer(in LandingResult r)
        {
            if (r.Quality != LandingQuality.Perfect || r.IsSmallHop) return false;
            return Math.Abs(r.SpinDegrees) >= 360 || r.Flips != 0 || r.GrabTime >= 0.3f || r.AirTime >= 1.3f;
        }

        /// <summary>Vrai si la réception est assez rude pour poser une main (réception ratée : moulinets à la place).</summary>
        public static bool DeservesHandTouch(in LandingResult r)
        {
            if (r.Quality != LandingQuality.Perfect && r.Quality != LandingQuality.Good) return false;
            if (r.IsSmallHop) return false;
            return r.ImpactSpeed >= HandTouchImpact || r.AirTime >= HandTouchAirTime;
        }

        /// <summary>Remet tout au repos (nouveau départ, réapparition).</summary>
        public void Reset()
        {
            Glide = GlideStyle.None;
            GlideWeight = GlideTime = 0f;
            _glideReleased = false;
            _calmTime = 0f;
            _nextGlideDelay = FirstGlideDelay;
            Air = AirStyle.None;
            AirWeight = 0f;
            _airTime = 0f;
            _airCancelled = false;
            Cheer = Cheer.None;
            CheerWeight = CheerTime = 0f;
            _cheerFading = false;
            HandTouch = 0f;
            _handTime = -1f;
            Preload = 0f;
            _sinceLanding = AfterLandingCalm;
        }

        /// <summary>Le rider décolle (ollie ou tremplin) : choix du style de vol, fin des mouvements au sol.</summary>
        public void Jumped()
        {
            _glideReleased = Glide != GlideStyle.None;
            if (Cheer != Cheer.None) _cheerFading = true;
            _handTime = -1f;
            HandTouch = 0f;
            _lastAir = PickIndex(AirChoices.Length, _lastAir);
            Air = AirChoices[_lastAir];
            AirSide = -AirSide;
            AirWeight = 0f;
            _airTime = 0f;
            _airCancelled = false;
        }

        /// <summary>Réception : main posée et célébration éventuelles.</summary>
        public void Landed(in LandingResult r)
        {
            _sinceLanding = 0f;
            _landings++;
            bool hand = DeservesHandTouch(r);
            if (hand)
            {
                _handTime = 0f;
                // Le plus souvent derrière soi (côté talons), parfois devant.
                HandTouchSide = _landings % 3 == 0 ? 1 : -1;
            }
            if (DeservesCheer(r))
            {
                bool big = Math.Abs(r.SpinDegrees) >= 720 || r.Flips != 0;
                if (big) Cheer = Cheer.ArmsUp;
                else
                {
                    _lastCheer = PickIndex(SmallCheers.Length, _lastCheer);
                    Cheer = SmallCheers[_lastCheer];
                }
                CheerTime = -(hand ? HandTouchDuration - 0.15f : CheerDelay);
                CheerWeight = 0f;
                _cheerFading = false;
            }
        }

        /// <summary>Chute : tout s'arrête net.</summary>
        public void Crashed()
        {
            Glide = GlideStyle.None;
            GlideWeight = GlideTime = 0f;
            _glideReleased = false;
            _calmTime = 0f;
            AirWeight = 0f;
            Air = AirStyle.None;
            Cheer = Cheer.None;
            CheerWeight = 0f;
            HandTouch = 0f;
            _handTime = -1f;
            Preload = 0f;
        }

        public void Step(in RiderStyleInput i, float dt)
        {
            if (!(dt > 0f)) return;
            if (i.Phase == RiderPhase.Crashed)
            {
                Crashed();
                return;
            }
            bool grounded = i.Phase == RiderPhase.Grounded;
            bool air = i.Phase == RiderPhase.Airborne;
            _sinceLanding += dt;

            // --- Tremplin : on se charge sur les jambes en montant, on se détend au décollage.
            float preload = grounded ? Clamp01((i.VerticalSpeed - 1.5f) / 3.5f) : 0f;
            Preload = MoveTowards(Preload, preload, dt * (grounded ? 5f : 10f));

            StepHandTouch(air, dt);
            StepCheer(grounded, dt);
            StepAir(i, air, dt);
            StepGlide(i, grounded, dt);
        }

        private void StepHandTouch(bool air, float dt)
        {
            if (_handTime < 0f) return;
            _handTime += dt;
            if (air || _handTime >= HandTouchDuration)
            {
                _handTime = -1f;
                HandTouch = 0f;
                return;
            }
            float t = _handTime;
            HandTouch = t < HandTouchIn ? Smooth(t / HandTouchIn)
                : t < HandTouchHold ? 1f
                : 1f - Smooth((t - HandTouchHold) / (HandTouchDuration - HandTouchHold));
        }

        private void StepCheer(bool grounded, float dt)
        {
            if (Cheer == Cheer.None) return;
            if (!grounded) _cheerFading = true;
            CheerTime += dt;
            if (_cheerFading)
            {
                CheerWeight = MoveTowards(CheerWeight, 0f, dt / 0.15f);
                if (CheerWeight <= 0f) EndCheer();
                return;
            }
            if (CheerTime < 0f)
            {
                CheerWeight = 0f;
                return;
            }
            if (CheerTime >= CheerDuration)
            {
                EndCheer();
                return;
            }
            CheerWeight = Envelope(CheerTime, CheerDuration, 0.18f, 0.3f);
        }

        private void EndCheer()
        {
            Cheer = Cheer.None;
            CheerWeight = CheerTime = 0f;
            _cheerFading = false;
        }

        private void StepAir(in RiderStyleInput i, bool air, float dt)
        {
            if (!air)
            {
                AirWeight = MoveTowards(AirWeight, 0f, dt * 8f);
                if (AirWeight <= 0f) Air = AirStyle.None;
                return;
            }
            _airTime += dt;
            if (i.Tricking) _airCancelled = true;
            float target = 0f;
            if (!_airCancelled)
            {
                switch (Air)
                {
                    case AirStyle.Shifty:
                        float u = (_airTime - ShiftyStart) / ShiftyDuration;
                        target = u > 0f && u < 1f ? MathF.Sin(MathF.PI * u) : 0f;
                        break;
                    case AirStyle.TuckKnees:
                        // Genoux groupés en montée et au sommet ; jambes tendues vers la neige en redescendant.
                        target = i.VerticalSpeed > -4f ? SmoothRange(0.08f, 0.3f, _airTime) : 0f;
                        break;
                    case AirStyle.ArmsWide:
                        target = SmoothRange(0.1f, 0.4f, _airTime);
                        break;
                }
            }
            float rate = target > AirWeight ? 6f : (_airCancelled ? 8f : 5f);
            AirWeight = MoveTowards(AirWeight, target, dt * rate);
        }

        private void StepGlide(in RiderStyleInput i, bool grounded, float dt)
        {
            bool calm = grounded
                        && MathF.Abs(i.Steer) < 0.2f && i.Carve < 0.35f && i.Skid < 0.3f && i.Brake < 0.05f
                        && i.Speed >= MinGlideSpeed && i.Speed <= MaxGlideSpeed
                        && Preload < 0.05f && _sinceLanding >= AfterLandingCalm
                        && _handTime < 0f && Cheer == Cheer.None;

            if (Glide != GlideStyle.None)
            {
                GlideTime += dt;
                if (!calm) _glideReleased = true;
                float duration = Duration(Glide);
                if (_glideReleased)
                {
                    GlideWeight = MoveTowards(GlideWeight, 0f, dt / ReleaseTime);
                }
                else
                {
                    GlideWeight = GlideTime >= duration ? 0f : Envelope(GlideTime, duration, FadeIn, FadeOut);
                }
                if (GlideWeight <= 0f && (_glideReleased || GlideTime >= duration))
                {
                    Glide = GlideStyle.None;
                    GlideWeight = GlideTime = 0f;
                    _glideReleased = false;
                    _calmTime = 0f;
                    _nextGlideDelay = MinGlideDelay + (MaxGlideDelay - MinGlideDelay) * NextFloat();
                }
                return;
            }

            _calmTime = calm ? _calmTime + dt : 0f;
            if (_calmTime < _nextGlideDelay) return;
            _lastGlide = PickIndex(GlideChoices.Length, _lastGlide);
            Glide = GlideChoices[_lastGlide];
            GlideTime = 0f;
            GlideWeight = 0f;
            _glideReleased = false;
        }

        /// <summary>Enveloppe douce : montée en <paramref name="fadeIn"/>, maintien, descente en <paramref name="fadeOut"/>.</summary>
        public static float Envelope(float t, float duration, float fadeIn, float fadeOut)
        {
            if (t <= 0f || t >= duration) return 0f;
            float a = Smooth(Clamp01(t / fadeIn));
            float b = Smooth(Clamp01((duration - t) / fadeOut));
            return MathF.Min(a, b);
        }

        /// <summary>Tirage déterministe d'un indice parmi <paramref name="count"/>, jamais deux fois le même de suite.</summary>
        private int PickIndex(int count, int previous)
        {
            if (count <= 1) return 0;
            if (previous < 0 || previous >= count) return (int)(NextFloat() * count) % count;
            int i = (int)(NextFloat() * (count - 1)) % (count - 1);
            return i >= previous ? i + 1 : i;
        }

        private float NextFloat()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return (_seed >> 8) / 16777216f;
        }

        private static float Clamp01(float x) => x < 0f ? 0f : (x > 1f ? 1f : x);
        private static float Smooth(float x) { x = Clamp01(x); return x * x * (3f - 2f * x); }
        private static float SmoothRange(float a, float b, float x) => Smooth((x - a) / (b - a));

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (MathF.Abs(target - current) <= maxDelta) return target;
            return current + MathF.Sign(target - current) * maxDelta;
        }
    }
}
