using System;

namespace SnowRush.Simulation
{
    /// <summary>Sons du jeu, calculés par <see cref="SoundSynth"/>.</summary>
    public enum SoundId
    {
        /// <summary>Boucle : la planche glisse sur la neige damée.</summary>
        Glide,
        /// <summary>Boucle : la carre racle la neige (virage serré, dérapage, freinage).</summary>
        Carve,
        /// <summary>Boucle : le vent de la vitesse.</summary>
        Wind,
        /// <summary>Saut : tape de la planche, gerbe de neige, élan.</summary>
        Jump,
        /// <summary>Réception propre : coup sourd et neige tassée.</summary>
        Land,
        /// <summary>Réception lourde (approximative) : plus grave, plus long.</summary>
        LandHard,
        /// <summary>Chute : culbute dans la neige.</summary>
        Crash,
        /// <summary>Pièce ramassée : « ding » à deux notes.</summary>
        Coin,
        /// <summary>Figure réussie : arpège montant.</summary>
        Trick,
        /// <summary>Compte à rebours : 3, 2, 1.</summary>
        Countdown,
        /// <summary>Départ.</summary>
        Go,
        /// <summary>Arrivée de la Descente : petite fanfare.</summary>
        Finish,
        /// <summary>Fin de partie du mode Sans fin : trois notes descendantes.</summary>
        GameOver,
        /// <summary>Bouton de l'interface.</summary>
        Click,
        /// <summary>Récompense reçue (cadeau, mission, palier, set) : « ta-da » brillant.</summary>
        Reward,
        /// <summary>Compteur qui défile (score de l'écran de fin) : petit « tic » aigu.</summary>
        Tick,
        /// <summary>Coffre qui s'ouvre : couvercle qui saute, souffle et accord scintillant.</summary>
        ChestOpen,
        /// <summary>Montée de niveau : fanfare montante et accord tenu.</summary>
        LevelUp,
        /// <summary>Nouveau record : coup de tampon et deux accords triomphants.</summary>
        Record,
        /// <summary>« Presque ! » : deux notes douces qui montent, pour encourager.</summary>
        Almost,
        /// <summary>Passage d'un écran à l'autre : souffle bref qui descend (la bande passe).</summary>
        Swipe,
        /// <summary>Rotation en l'air (vrille ou flip) : souffle bref, un par demi-tour.</summary>
        AirSwish,
        /// <summary>Mode Sans fin, nouveau niveau de difficulté : élan qui monte et trois notes vives.</summary>
        SpeedUp,
    }

    /// <summary>
    /// Sons provisoires calculés par code, sans aucun fichier audio ni licence tierce : bruits filtrés (neige, vent),
    /// coups sourds (planche, réception) et notes (pièces, figures, compte à rebours). Les boucles sont du bruit dont le
    /// spectre est tiré au hasard puis repassé en temps par FFT : elles bouclent sans raccord audible. Tout est
    /// déterministe (même son à chaque lancement), mono, entre -1 et 1, crête à 0,95 ; le mixage (volumes, hauteur
    /// selon la vitesse) est fait par le jeu (<c>SnowRush.Audio.GameAudio</c>).
    /// Pour les écouter sans Unity : <c>dotnet run --project Tools/SoundPreview -- dossier</c> (fichiers WAV).
    /// </summary>
    public static class SoundSynth
    {
        public const int SampleRate = 44100;
        private const float Peak = 0.95f;

        public static readonly SoundId[] All = (SoundId[])Enum.GetValues(typeof(SoundId));

        /// <summary>Vrai pour les sons joués en boucle (glisse, carre, vent).</summary>
        public static bool IsLoop(SoundId id) => id == SoundId.Glide || id == SoundId.Carve || id == SoundId.Wind;

        /// <summary>Calcule un son (quelques millisecondes ; jusqu'à une trentaine pour le vent, le plus long).</summary>
        public static float[] Generate(SoundId id, int rate = SampleRate)
        {
            var rng = new Rng(0x5EED0000u + (uint)id * 7919u);
            float[] s = id switch
            {
                SoundId.Glide => Glide(rate, rng),
                SoundId.Carve => Carve(rate, rng),
                SoundId.Wind => Wind(rate, rng),
                SoundId.Jump => Jump(rate, rng),
                SoundId.Land => Land(rate, rng, false),
                SoundId.LandHard => Land(rate, rng, true),
                SoundId.Crash => Crash(rate, rng),
                SoundId.Coin => Coin(rate),
                SoundId.Trick => Trick(rate, rng),
                SoundId.Countdown => Countdown(rate),
                SoundId.Go => Go(rate),
                SoundId.Finish => Finish(rate),
                SoundId.GameOver => GameOver(rate),
                SoundId.Click => Click(rate, rng),
                SoundId.Reward => RewardJingle(rate, rng),
                SoundId.Tick => TickBlip(rate),
                SoundId.ChestOpen => ChestOpenSound(rate, rng),
                SoundId.LevelUp => LevelUpFanfare(rate, rng),
                SoundId.Record => RecordFanfare(rate, rng),
                SoundId.Almost => AlmostChime(rate),
                SoundId.Swipe => SwipeWhoosh(rate, rng),
                SoundId.AirSwish => AirSwish(rate, rng),
                SoundId.SpeedUp => SpeedUpCue(rate, rng),
                _ => new float[1],
            };
            if (!IsLoop(id)) FadeEdges(s, rate);
            Normalize(s, Peak);
            return s;
        }

        // ------------------------------------------------------------------ Boucles

        private static float[] Glide(int rate, Rng rng)
        {
            int n = PowerOfTwo(1.5f * rate);
            // Souffle de la neige damée (bruit rose de 150 Hz à 2,4 kHz) et un léger grondement grave.
            var s = LoopNoise(n, rate, rng, f => Pink(f) * (HighPass(f, 150f) * LowPass(f, 2400f) + 0.6f * Band(f, 50f, 160f)));
            // Grain de la neige : petites variations irrégulières du volume.
            Modulate(s, LoopNoise(n, rate, rng, f => Band(f, 3f, 24f)), 0.35f);
            return s;
        }

        private static float[] Carve(int rate, Rng rng)
        {
            int n = PowerOfTwo(1.5f * rate);
            // Raclement de la carre : bruit clair (1,2 à 7 kHz), plus fort vers 3 kHz.
            var s = LoopNoise(n, rate, rng, f => Band(f, 1200f, 7000f) * (1f + 1.5f * Bump(f, 3000f, 0.6f)));
            // La carre accroche et lâche : variations rapides du volume (crissement).
            Modulate(s, LoopNoise(n, rate, rng, f => Band(f, 12f, 70f)), 0.6f);
            return s;
        }

        private static float[] Wind(int rate, Rng rng)
        {
            int n = PowerOfTwo(3f * rate);
            // Souffle grave (bruit brun de 50 à 900 Hz) et un sifflement discret vers 720 Hz.
            var s = LoopNoise(n, rate, rng, f => Brown(f) * Band(f, 50f, 900f) + 0.004f * Bump(f, 720f, 0.15f));
            // Rafales : variations lentes du volume.
            Modulate(s, LoopNoise(n, rate, rng, f => Band(f, 0.3f, 2f)), 0.35f);
            return s;
        }

        // ------------------------------------------------------------------ Glisse et chutes

        private static float[] Jump(int rate, Rng rng)
        {
            var s = Buffer(0.34f, rate);
            // Tape de la planche : coup sourd très bref.
            AddThump(s, rate, 0f, 170f, 95f, 0.02f, 0.03f, 0.7f);
            // Gerbe de neige projetée : souffle clair et bref.
            AddNoise(s, rate, rng, 0.004f, 0.006f, 0.06f, 0.5f, Biquad.BandPass(2600f, 0.7f, rate));
            // Élan : souffle qui monte en hauteur puis s'éteint.
            AddSwoosh(s, rate, rng, 0.02f, 0.28f, 0.4f, 500f, 1800f);
            return s;
        }

        private static float[] Land(int rate, Rng rng, bool hard)
        {
            var s = Buffer(hard ? 0.7f : 0.45f, rate);
            // Coup sourd de la planche qui retouche la neige.
            AddThump(s, rate, 0f, hard ? 95f : 110f, hard ? 42f : 55f, 0.04f, hard ? 0.09f : 0.06f, 1f);
            // Neige tassée : craquement granuleux.
            AddNoise(s, rate, rng, 0f, 0.003f, hard ? 0.17f : 0.1f, hard ? 0.85f : 0.7f,
                     Biquad.LowPass(2800f, 0.7f, rate), Biquad.HighPass(220f, 0.7f, rate), 0.8f);
            // Poudre qui retombe.
            AddNoise(s, rate, rng, 0.02f, 0.03f, hard ? 0.22f : 0.14f, hard ? 0.3f : 0.22f, Biquad.HighPass(2500f, 0.7f, rate));
            return s;
        }

        private static float[] Crash(int rate, Rng rng)
        {
            var s = Buffer(1.2f, rate);
            // Culbute : quatre chocs de plus en plus faibles...
            float[] at = { 0f, 0.27f, 0.52f, 0.71f };
            float[] amp = { 1f, 0.65f, 0.42f, 0.25f };
            for (int k = 0; k < at.Length; k++)
            {
                AddThump(s, rate, at[k], 90f - 8f * k, 40f, 0.04f, 0.09f, amp[k]);
                AddNoise(s, rate, rng, at[k], 0.003f, 0.14f, 0.8f * amp[k],
                         Biquad.LowPass(2400f, 0.7f, rate), Biquad.HighPass(180f, 0.7f, rate), 0.9f);
            }
            // ... et la glissade dans la neige entre deux.
            AddNoise(s, rate, rng, 0.05f, 0.08f, 0.45f, 0.35f, Biquad.BandPass(1100f, 0.5f, rate), null, 0.6f);
            return s;
        }

        // ------------------------------------------------------------------ Notes

        private static float[] Coin(int rate)
        {
            var s = Buffer(0.42f, rate);
            AddNote(s, rate, 0f, 987.77f, 0.05f, 0.6f, length: 0.075f); // si
            AddNote(s, rate, 0.07f, 1318.51f, 0.12f, 0.9f);             // mi, une quarte au-dessus
            return s;
        }

        private static float[] Trick(int rate, Rng rng)
        {
            var s = Buffer(0.7f, rate);
            AddNote(s, rate, 0f, 1046.5f, 0.16f, 0.6f);      // do
            AddNote(s, rate, 0.065f, 1318.51f, 0.16f, 0.6f); // mi
            AddNote(s, rate, 0.13f, 1567.98f, 0.22f, 0.75f); // sol
            // Scintillement.
            AddNoise(s, rate, rng, 0.13f, 0.01f, 0.18f, 0.12f, Biquad.HighPass(6000f, 0.7f, rate));
            return s;
        }

        private static float[] Countdown(int rate)
        {
            var s = Buffer(0.2f, rate);
            AddNote(s, rate, 0f, 880f, 0.09f, 0.8f, 0f, 0.25f, 0.14f); // la
            return s;
        }

        private static float[] Go(int rate)
        {
            var s = Buffer(0.55f, rate);
            AddNote(s, rate, 0f, 1318.51f, 0.25f, 0.8f, 0.2f, 0.25f, 0.38f); // mi
            AddNote(s, rate, 0f, 659.25f, 0.25f, 0.4f, 0.2f, 0.1f, 0.38f);   // mi grave
            return s;
        }

        private static float[] Finish(int rate)
        {
            var s = Buffer(1.25f, rate);
            AddNote(s, rate, 0f, 783.99f, 0.12f, 0.6f, length: 0.1f);    // sol
            AddNote(s, rate, 0.1f, 1046.5f, 0.12f, 0.6f, length: 0.1f);  // do
            AddNote(s, rate, 0.2f, 1318.51f, 0.12f, 0.6f, length: 0.1f); // mi
            AddNote(s, rate, 0.3f, 1567.98f, 0.45f, 0.8f);               // sol aigu...
            AddNote(s, rate, 0.3f, 1046.5f, 0.45f, 0.5f);                // ... sur un do
            return s;
        }

        private static float[] GameOver(int rate)
        {
            var s = Buffer(1.3f, rate);
            AddNote(s, rate, 0f, 659.25f, 0.14f, 0.6f, 0.15f, 0.05f, 0.16f);   // mi
            AddNote(s, rate, 0.17f, 523.25f, 0.14f, 0.6f, 0.15f, 0.05f, 0.16f); // do
            AddNote(s, rate, 0.34f, 440f, 0.35f, 0.7f, 0.15f, 0.05f);           // la
            return s;
        }

        private static float[] Click(int rate, Rng rng)
        {
            var s = Buffer(0.05f, rate);
            AddNote(s, rate, 0f, 1500f, 0.008f, 0.6f, 0f, 0f);
            AddNoise(s, rate, rng, 0f, 0.0005f, 0.004f, 0.3f, Biquad.HighPass(3000f, 0.7f, rate));
            return s;
        }

        // ------------------------------------------------------------------ Interface : récompenses

        private static float[] RewardJingle(int rate, Rng rng)
        {
            var s = Buffer(0.95f, rate);
            AddNote(s, rate, 0f, 783.99f, 0.1f, 0.55f, length: 0.08f);     // sol
            AddNote(s, rate, 0.07f, 1046.5f, 0.1f, 0.55f, length: 0.08f);  // do
            AddNote(s, rate, 0.14f, 1318.51f, 0.1f, 0.55f, length: 0.08f); // mi
            AddNote(s, rate, 0.21f, 1567.98f, 0.4f, 0.8f);                 // sol aigu, tenu...
            AddNote(s, rate, 0.21f, 1046.5f, 0.4f, 0.4f);                  // ... sur un do
            AddNoise(s, rate, rng, 0.2f, 0.01f, 0.3f, 0.12f, Biquad.HighPass(6500f, 0.7f, rate)); // scintillement
            return s;
        }

        private static float[] TickBlip(int rate)
        {
            var s = Buffer(0.045f, rate);
            AddNote(s, rate, 0f, 2093f, 0.012f, 0.6f, 0.15f, 0f); // do très aigu, très bref
            return s;
        }

        private static float[] ChestOpenSound(int rate, Rng rng)
        {
            var s = Buffer(1.3f, rate);
            AddThump(s, rate, 0f, 150f, 80f, 0.02f, 0.06f, 0.9f);                                // le couvercle saute
            AddNoise(s, rate, rng, 0f, 0.002f, 0.05f, 0.4f, Biquad.BandPass(900f, 0.8f, rate));  // bois
            AddSwoosh(s, rate, rng, 0.02f, 0.35f, 0.35f, 700f, 3200f);                           // souffle qui monte
            AddNote(s, rate, 0.12f, 1046.5f, 0.5f, 0.45f);                                       // accord de do...
            AddNote(s, rate, 0.12f, 1318.51f, 0.5f, 0.4f);
            AddNote(s, rate, 0.12f, 1567.98f, 0.5f, 0.4f);
            AddNote(s, rate, 0.2f, 2093f, 0.45f, 0.3f);                                          // ... et le do aigu
            AddNoise(s, rate, rng, 0.12f, 0.02f, 0.45f, 0.15f, Biquad.HighPass(6000f, 0.7f, rate));
            return s;
        }

        private static float[] LevelUpFanfare(int rate, Rng rng)
        {
            var s = Buffer(1.6f, rate);
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f }; // do mi sol do
            for (int i = 0; i < notes.Length; i++) AddNote(s, rate, i * 0.09f, notes[i], 0.12f, 0.55f, length: 0.085f);
            AddNote(s, rate, 0.36f, 1046.5f, 0.7f, 0.6f); // accord final tenu
            AddNote(s, rate, 0.36f, 1318.51f, 0.7f, 0.5f);
            AddNote(s, rate, 0.36f, 1567.98f, 0.7f, 0.5f);
            AddNote(s, rate, 0.36f, 523.25f, 0.7f, 0.35f);
            AddNoise(s, rate, rng, 0.36f, 0.02f, 0.5f, 0.14f, Biquad.HighPass(6000f, 0.7f, rate));
            return s;
        }

        private static float[] RecordFanfare(int rate, Rng rng)
        {
            var s = Buffer(1.8f, rate);
            AddThump(s, rate, 0f, 120f, 60f, 0.03f, 0.12f, 0.6f);       // coup de tampon
            AddNote(s, rate, 0f, 783.99f, 0.12f, 0.45f, length: 0.13f);  // « ta » : sol, si, ré
            AddNote(s, rate, 0f, 987.77f, 0.12f, 0.4f, length: 0.13f);
            AddNote(s, rate, 0f, 1174.66f, 0.12f, 0.4f, length: 0.13f);
            AddNote(s, rate, 0.16f, 1046.5f, 0.9f, 0.55f);               // « daaa » : do, mi, sol, do aigu, do grave
            AddNote(s, rate, 0.16f, 1318.51f, 0.9f, 0.45f);
            AddNote(s, rate, 0.16f, 1567.98f, 0.9f, 0.45f);
            AddNote(s, rate, 0.16f, 2093f, 0.7f, 0.3f);
            AddNote(s, rate, 0.16f, 523.25f, 0.9f, 0.35f);
            AddNoise(s, rate, rng, 0.16f, 0.02f, 0.6f, 0.16f, Biquad.HighPass(6000f, 0.7f, rate));
            return s;
        }

        private static float[] AlmostChime(int rate)
        {
            var s = Buffer(0.6f, rate);
            AddNote(s, rate, 0f, 659.25f, 0.12f, 0.5f, length: 0.12f); // mi
            AddNote(s, rate, 0.13f, 783.99f, 0.25f, 0.6f);             // sol : ça monte, on y est presque
            return s;
        }

        private static float[] SwipeWhoosh(int rate, Rng rng)
        {
            var s = Buffer(0.34f, rate);
            AddSwoosh(s, rate, rng, 0f, 0.32f, 1f, 1700f, 450f); // du clair au sourd : quelque chose passe devant
            return s;
        }

        private static float[] AirSwish(int rate, Rng rng)
        {
            var s = Buffer(0.26f, rate);
            AddSwoosh(s, rate, rng, 0f, 0.24f, 0.8f, 650f, 1500f);    // l'air fendu par la planche : clair, qui monte
            AddSwoosh(s, rate, rng, 0.01f, 0.22f, 0.35f, 260f, 420f); // le corps qui tourne : plus sourd
            return s;
        }

        private static float[] SpeedUpCue(int rate, Rng rng)
        {
            var s = Buffer(0.95f, rate);
            AddSwoosh(s, rate, rng, 0f, 0.46f, 0.45f, 400f, 2400f);        // élan : le souffle monte
            AddNote(s, rate, 0.28f, 659.25f, 0.1f, 0.4f, length: 0.08f); // mi, la, mi aigu : ça accélère
            AddNote(s, rate, 0.36f, 880f, 0.1f, 0.45f, length: 0.08f);
            AddNote(s, rate, 0.44f, 1318.51f, 0.32f, 0.55f);
            return s;
        }

        // ------------------------------------------------------------------ Briques

        private static float[] Buffer(float seconds, int rate) => new float[Math.Max(1, (int)(seconds * rate))];

        /// <summary>Puissance de deux la plus proche de <paramref name="samples"/> (taille de FFT).</summary>
        private static int PowerOfTwo(float samples) => 1 << Math.Max(8, (int)Math.Round(Math.Log(Math.Max(256f, samples), 2)));

        private static float Attack(float t, float attack) => attack <= 0f || t >= attack ? 1f : t / attack;

        /// <summary>Coup sourd : sinusoïde amortie dont la fréquence glisse de <paramref name="f0"/> à <paramref name="f1"/>.</summary>
        private static void AddThump(float[] s, int rate, float start, float f0, float f1, float glide, float decay, float amp)
        {
            int i0 = (int)(start * rate);
            double phase = 0.0;
            for (int i = i0; i < s.Length; i++)
            {
                float t = (i - i0) / (float)rate;
                float env = Attack(t, 0.002f) * MathF.Exp(-t / decay);
                if (t > decay && env < 1e-4f) break;
                float f = f1 + (f0 - f1) * MathF.Exp(-t / glide);
                phase += 2.0 * Math.PI * f / rate;
                s[i] += amp * env * (float)Math.Sin(phase);
            }
        }

        /// <summary>
        /// Note : fondamentale et deux harmoniques, attaque de 3 ms, extinction exponentielle ; coupée en 5 ms après
        /// <paramref name="length"/> secondes si elle est positive.
        /// </summary>
        private static void AddNote(float[] s, int rate, float start, float freq, float decay, float amp, float h2 = 0.3f,
                                    float h3 = 0.12f, float length = -1f)
        {
            int i0 = (int)(start * rate);
            double w = 2.0 * Math.PI * freq / rate;
            for (int i = i0; i < s.Length; i++)
            {
                float t = (i - i0) / (float)rate;
                float env = Attack(t, 0.003f) * MathF.Exp(-t / decay);
                if (length > 0f && t > length) env *= MathF.Max(0f, 1f - (t - length) / 0.005f);
                if (t > 0.01f && env < 1e-4f) break;
                double p = w * (i - i0);
                s[i] += amp * env * (float)(Math.Sin(p) + h2 * Math.Sin(2.0 * p) + h3 * Math.Sin(3.0 * p));
            }
        }

        /// <summary>
        /// Bruit filtré (crête à <paramref name="amp"/>) avec attaque et extinction ; <paramref name="grain"/> &gt; 0 :
        /// volume qui varie au hasard toutes les 4 ms (craquement de la neige).
        /// </summary>
        private static void AddNoise(float[] s, int rate, Rng rng, float start, float attack, float decay, float amp, Biquad a,
                                     Biquad b = null, float grain = 0f)
        {
            int i0 = (int)(start * rate);
            if (i0 >= s.Length) return;
            var part = new float[s.Length - i0];
            int block = Math.Max(1, rate / 250);
            float g0 = 1f, g1 = 1f;
            for (int i = 0; i < part.Length; i++)
            {
                if (grain > 0f && i % block == 0)
                {
                    g0 = g1;
                    g1 = MathF.Max(0f, 1f + grain * rng.Signed());
                }
                float t = i / (float)rate;
                float env = Attack(t, attack) * MathF.Exp(-t / decay);
                float x = a.Process(rng.Signed());
                if (b != null) x = b.Process(x);
                float g = grain > 0f ? g0 + (g1 - g0) * (i % block) / block : 1f;
                part[i] = env * g * x;
            }
            Normalize(part, amp);
            for (int i = 0; i < part.Length; i++) s[i0 + i] += part[i];
        }

        /// <summary>Souffle : bruit dans une bande qui monte de <paramref name="f0"/> à <paramref name="f1"/> Hz, en cloche.</summary>
        private static void AddSwoosh(float[] s, int rate, Rng rng, float start, float length, float amp, float f0, float f1)
        {
            int i0 = (int)(start * rate), count = Math.Min(s.Length - i0, (int)(length * rate));
            if (count <= 0) return;
            var part = new float[count];
            var filter = Biquad.BandPass(f0, 1.2f, rate);
            for (int i = 0; i < count; i++)
            {
                float u = i / (float)count;
                if (i % 32 == 0) filter.SetBandPass(f0 * MathF.Pow(f1 / f0, u), 1.2f, rate);
                part[i] = MathF.Sin(MathF.PI * u) * filter.Process(rng.Signed());
            }
            Normalize(part, amp);
            for (int i = 0; i < count; i++) s[i0 + i] += part[i];
        }

        /// <summary>
        /// Bruit périodique (boucle parfaite) de <paramref name="n"/> échantillons dont l'amplitude spectrale suit
        /// <paramref name="gain"/>(fréquence en Hz) : amplitudes de Rayleigh et phases au hasard, puis FFT inverse.
        /// </summary>
        private static float[] LoopNoise(int n, int rate, Rng rng, Func<float, float> gain)
        {
            var re = new double[n];
            var im = new double[n];
            for (int k = 1; k < n / 2; k++)
            {
                float g = gain(k * (float)rate / n);
                double u = rng.Next(), v = rng.Next();
                if (g <= 0f) continue;
                double amp = g * Math.Sqrt(-2.0 * Math.Log(Math.Max(1e-9, u)));
                double phase = 2.0 * Math.PI * v;
                re[k] = amp * Math.Cos(phase);
                im[k] = amp * Math.Sin(phase);
                re[n - k] = re[k];
                im[n - k] = -im[k];
            }
            Fft(re, im, true);
            var s = new float[n];
            for (int i = 0; i < n; i++) s[i] = (float)re[i];
            Normalize(s, 1f);
            return s;
        }

        /// <summary>Volume variable : <c>s *= 1 + depth × m</c> (m entre -1 et 1), jamais négatif.</summary>
        private static void Modulate(float[] s, float[] m, float depth)
        {
            for (int i = 0; i < s.Length; i++) s[i] *= MathF.Max(0f, 1f + depth * m[i]);
        }

        // Formes de spectre (amplitude selon la fréquence en Hz).
        private static float Pink(float f) => 1f / MathF.Sqrt(MathF.Max(f, 20f));
        private static float Brown(float f) => 1f / MathF.Max(f, 20f);
        private static float HighPass(float f, float fc) { float r = (f / fc) * (f / fc); return r / MathF.Sqrt(1f + r * r); }
        private static float LowPass(float f, float fc) { float r = (f / fc) * (f / fc); return 1f / MathF.Sqrt(1f + r * r); }
        private static float Band(float f, float low, float high) => HighPass(f, low) * LowPass(f, high);

        /// <summary>Bosse en cloche autour de <paramref name="center"/>, large de <paramref name="octaves"/> octaves.</summary>
        private static float Bump(float f, float center, float octaves)
        {
            float d = MathF.Log(MathF.Max(f, 1f) / center, 2f) / octaves;
            return MathF.Exp(-d * d);
        }

        private static void FadeEdges(float[] s, int rate)
        {
            int fadeIn = Math.Min(s.Length / 4, rate / 500), fadeOut = Math.Min(s.Length / 4, rate * 3 / 100);
            for (int i = 0; i < fadeIn; i++) s[i] *= i / (float)fadeIn;
            for (int i = 0; i < fadeOut; i++) s[s.Length - 1 - i] *= i / (float)fadeOut;
        }

        private static void Normalize(float[] s, float peak)
        {
            float max = 0f;
            foreach (float x in s) max = MathF.Max(max, MathF.Abs(x));
            if (max <= 1e-12f) return;
            float k = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= k;
        }

        /// <summary>FFT complexe en place (n puissance de deux), sans facteur 1/n.</summary>
        private static void Fft(double[] re, double[] im, bool inverse)
        {
            int n = re.Length;
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    (re[i], re[j]) = (re[j], re[i]);
                    (im[i], im[j]) = (im[j], im[i]);
                }
            }
            var cos = new double[n / 2];
            var sin = new double[n / 2];
            double sign = inverse ? 1.0 : -1.0;
            for (int k = 0; k < n / 2; k++)
            {
                cos[k] = Math.Cos(2.0 * Math.PI * k / n);
                sin[k] = sign * Math.Sin(2.0 * Math.PI * k / n);
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                int half = len >> 1, step = n / len;
                for (int i = 0; i < n; i += len)
                {
                    for (int k = 0; k < half; k++)
                    {
                        double wr = cos[k * step], wi = sin[k * step];
                        int a = i + k, b = a + half;
                        double xr = re[b] * wr - im[b] * wi, xi = re[b] * wi + im[b] * wr;
                        re[b] = re[a] - xr;
                        im[b] = im[a] - xi;
                        re[a] += xr;
                        im[a] += xi;
                    }
                }
            }
        }

        /// <summary>Tirage pseudo-aléatoire (xorshift) : déterministe, identique sur toutes les plateformes.</summary>
        private sealed class Rng
        {
            private uint _state;

            public Rng(uint seed) => _state = seed == 0u ? 0x9E3779B9u : seed;

            /// <summary>Entre 0 (inclus) et 1 (exclu).</summary>
            public double Next()
            {
                _state ^= _state << 13;
                _state ^= _state >> 17;
                _state ^= _state << 5;
                return _state / 4294967296.0;
            }

            /// <summary>Entre -1 et 1.</summary>
            public float Signed() => (float)(Next() * 2.0 - 1.0);
        }

        /// <summary>Filtre du second ordre (formules RBJ), calculé en double précision.</summary>
        private sealed class Biquad
        {
            private double _b0, _b1, _b2, _a1, _a2, _x1, _x2, _y1, _y2;

            public static Biquad LowPass(float f, float q, int rate)
            {
                var bq = new Biquad();
                double w = 2.0 * Math.PI * f / rate, c = Math.Cos(w), alpha = Math.Sin(w) / (2.0 * q);
                bq.Set((1 - c) / 2, 1 - c, (1 - c) / 2, 1 + alpha, -2 * c, 1 - alpha);
                return bq;
            }

            public static Biquad HighPass(float f, float q, int rate)
            {
                var bq = new Biquad();
                double w = 2.0 * Math.PI * f / rate, c = Math.Cos(w), alpha = Math.Sin(w) / (2.0 * q);
                bq.Set((1 + c) / 2, -(1 + c), (1 + c) / 2, 1 + alpha, -2 * c, 1 - alpha);
                return bq;
            }

            /// <summary>Passe-bande de gain 1 à la fréquence centrale.</summary>
            public static Biquad BandPass(float f, float q, int rate)
            {
                var bq = new Biquad();
                bq.SetBandPass(f, q, rate);
                return bq;
            }

            /// <summary>Change la fréquence centrale en gardant l'état du filtre (balayage sans clic).</summary>
            public void SetBandPass(float f, float q, int rate)
            {
                double w = 2.0 * Math.PI * f / rate, c = Math.Cos(w), alpha = Math.Sin(w) / (2.0 * q);
                Set(alpha, 0, -alpha, 1 + alpha, -2 * c, 1 - alpha);
            }

            private void Set(double b0, double b1, double b2, double a0, double a1, double a2)
            {
                _b0 = b0 / a0;
                _b1 = b1 / a0;
                _b2 = b2 / a0;
                _a1 = a1 / a0;
                _a2 = a2 / a0;
            }

            public float Process(float x)
            {
                double y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return (float)y;
            }
        }
    }
}
