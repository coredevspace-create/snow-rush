using System;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Sons calculés par code : niveaux, boucles sans raccord, aucun clic, timbres distincts.</summary>
    public class SoundSynthTests
    {
        private static readonly SoundId[] Loops = { SoundId.Glide, SoundId.Carve, SoundId.Wind };

        [Test]
        public void EverySound_IsFiniteAndNormalized()
        {
            foreach (var id in SoundSynth.All)
            {
                var s = SoundSynth.Generate(id);
                Assert.Greater(s.Length, SoundSynth.SampleRate / 50, id + " : trop court");
                float peak = 0f;
                foreach (float x in s)
                {
                    Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x), id + " : échantillon invalide");
                    peak = MathF.Max(peak, MathF.Abs(x));
                }
                Assert.That(peak, Is.InRange(0.9f, 1f), id + " : crête");
                if (!SoundSynth.IsLoop(id)) Assert.Less(s.Length, 2 * SoundSynth.SampleRate, id + " : un son bref reste bref");
            }
        }

        [Test]
        public void OneShots_StartAndEndInSilence()
        {
            foreach (var id in SoundSynth.All)
            {
                if (SoundSynth.IsLoop(id)) continue;
                var s = SoundSynth.Generate(id);
                Assert.Less(MathF.Abs(s[0]), 0.01f, id + " : clic au début");
                Assert.Less(MathF.Abs(s[s.Length - 1]), 0.01f, id + " : clic à la fin");
            }
        }

        [Test]
        public void Loops_WrapAroundWithoutAJump()
        {
            foreach (var id in Loops)
            {
                Assert.IsTrue(SoundSynth.IsLoop(id));
                var s = SoundSynth.Generate(id);
                Assert.AreEqual(0, s.Length & (s.Length - 1), id + " : longueur en puissance de deux");
                Assert.GreaterOrEqual(s.Length, SoundSynth.SampleRate, id + " : au moins une seconde");
                // Le pas entre la fin et le début de la boucle ressemble à n'importe quel pas entre deux échantillons.
                double sum = 0.0;
                float maxStep = 0f;
                for (int i = 1; i < s.Length; i++)
                {
                    float d = MathF.Abs(s[i] - s[i - 1]);
                    sum += d;
                    maxStep = MathF.Max(maxStep, d);
                }
                float wrap = MathF.Abs(s[0] - s[s.Length - 1]);
                Assert.LessOrEqual(wrap, maxStep, id + " : raccord");
                Assert.Less(wrap, 6.0 * sum / (s.Length - 1), id + " : raccord audible");
                // Volume régulier d'un bout à l'autre (ni creux ni fondu).
                float first = Rms(s, 0, s.Length / 4), last = Rms(s, 3 * s.Length / 4, s.Length);
                Assert.That(first / last, Is.InRange(0.6f, 1.6f), id + " : volume régulier");
            }
        }

        [Test]
        public void Generation_IsDeterministic()
        {
            foreach (var id in SoundSynth.All)
                CollectionAssert.AreEqual(SoundSynth.Generate(id), SoundSynth.Generate(id), id.ToString());
        }

        [Test]
        public void Timbres_AreDistinct()
        {
            // Fréquence moyenne estimée par le nombre de passages par zéro.
            float glide = MeanFrequency(SoundSynth.Generate(SoundId.Glide));
            float carve = MeanFrequency(SoundSynth.Generate(SoundId.Carve));
            float wind = MeanFrequency(SoundSynth.Generate(SoundId.Wind));
            Assert.Greater(carve, glide * 1.8f, $"la carre ({carve:0} Hz) est plus claire que la glisse ({glide:0} Hz)");
            Assert.Less(wind, glide * 0.5f, $"le vent ({wind:0} Hz) est plus grave que la glisse ({glide:0} Hz)");
        }

        [Test]
        public void Coin_RingsOnItsTwoNotes()
        {
            var s = SoundSynth.Generate(SoundId.Coin);
            int rate = SoundSynth.SampleRate;
            // Première note : si (988 Hz) ; seconde : mi (1 319 Hz), une quarte au-dessus.
            double si = Goertzel(s, 0, (int)(0.06f * rate), 987.77), siOff = Goertzel(s, 0, (int)(0.06f * rate), 1200.0);
            double mi = Goertzel(s, (int)(0.08f * rate), (int)(0.25f * rate), 1318.51);
            double miOff = Goertzel(s, (int)(0.08f * rate), (int)(0.25f * rate), 1100.0);
            Assert.Greater(si, siOff * 20.0, "première note");
            Assert.Greater(mi, miOff * 20.0, "seconde note");
        }

        [Test]
        public void Crash_IsAStringOfImpacts()
        {
            var s = SoundSynth.Generate(SoundId.Crash);
            int rate = SoundSynth.SampleRate, win = rate / 50;
            // Un choc à 0,27 s puis 0,52 s : le volume y remonte nettement par rapport à juste avant.
            foreach (float t in new[] { 0.27f, 0.52f })
            {
                int at = (int)(t * rate);
                Assert.Greater(Rms(s, at, at + win), 1.5f * Rms(s, at - win, at), $"choc à {t} s");
            }
        }

        [Test]
        public void ScreenSounds_GrowWithTheMoment()
        {
            // Plus le moment est grand, plus le son dure : tic du compteur < « presque » < récompense < niveau < record.
            int Len(SoundId id) => SoundSynth.Generate(id).Length;
            Assert.Less(Len(SoundId.Tick), SoundSynth.SampleRate / 15, "le tic reste un tic (il se répète vite)");
            Assert.Less(Len(SoundId.Tick), Len(SoundId.Almost));
            Assert.Less(Len(SoundId.Almost), Len(SoundId.Reward));
            Assert.Less(Len(SoundId.Reward), Len(SoundId.LevelUp));
            Assert.LessOrEqual(Len(SoundId.LevelUp), Len(SoundId.Record));
            // Le tic sonne sur son do aigu (2 093 Hz), pas sur du bruit.
            var tick = SoundSynth.Generate(SoundId.Tick);
            Assert.Greater(Goertzel(tick, 0, tick.Length, 2093.0), 20.0 * Goertzel(tick, 0, tick.Length, 1500.0), "note du tic");
        }

        [Test]
        public void AirSwish_IsAShortBreath_AndSpeedUpEndsOnItsHighNote()
        {
            // Souffle des rotations : bref (il revient à chaque demi-tour, environ toutes les 0,3 s), dans le médium.
            var swish = SoundSynth.Generate(SoundId.AirSwish);
            Assert.Less(swish.Length, SoundSynth.SampleRate * 3 / 10);
            Assert.That(MeanFrequency(swish), Is.InRange(300f, 2500f), "souffle, ni grondement ni sifflement");

            // Nouveau niveau du mode Sans fin : plus long que « presque », plus court que la montée de niveau du profil,
            // et il finit sur son mi aigu (1 318,5 Hz), une fois l'élan passé.
            int Len(SoundId id) => SoundSynth.Generate(id).Length;
            Assert.Greater(Len(SoundId.SpeedUp), Len(SoundId.Almost));
            Assert.Less(Len(SoundId.SpeedUp), Len(SoundId.LevelUp));
            var cue = SoundSynth.Generate(SoundId.SpeedUp);
            int from = (int)(0.47f * SoundSynth.SampleRate), to = (int)(0.7f * SoundSynth.SampleRate);
            Assert.Greater(Goertzel(cue, from, to, 1318.51), 10.0 * Goertzel(cue, from, to, 1100.0), "dernière note : mi aigu");
        }

        private static float Rms(float[] s, int from, int to)
        {
            double sum = 0.0;
            for (int i = from; i < to; i++) sum += s[i] * s[i];
            return (float)Math.Sqrt(sum / Math.Max(1, to - from));
        }

        private static float MeanFrequency(float[] s)
        {
            int crossings = 0;
            for (int i = 1; i < s.Length; i++)
                if ((s[i] >= 0f) != (s[i - 1] >= 0f)) crossings++;
            return crossings * (float)SoundSynth.SampleRate / s.Length * 0.5f;
        }

        /// <summary>Énergie de la fréquence <paramref name="f"/> (Hz) entre deux échantillons.</summary>
        private static double Goertzel(float[] s, int from, int to, double f)
        {
            double w = 2.0 * Math.PI * f / SoundSynth.SampleRate, c = 2.0 * Math.Cos(w), s1 = 0.0, s2 = 0.0;
            for (int i = from; i < to; i++)
            {
                double s0 = s[i] + c * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            return s1 * s1 + s2 * s2 - c * s1 * s2;
        }
    }
}
