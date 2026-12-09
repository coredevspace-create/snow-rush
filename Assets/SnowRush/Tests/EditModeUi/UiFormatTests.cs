using System.Text;
using NUnit.Framework;
using UnityEngine;

namespace SnowRush.UI.Tests
{
    /// <summary>
    /// Formats des nombres de l'interface (<see cref="UiFormat"/>) et découpage des paragraphes (<see cref="UiTextWrap"/>) :
    /// les textes justes, et gardés en cache (rien de recréé à chaque image tant que la valeur ne change pas).
    /// </summary>
    public class UiFormatTests
    {
        /// <summary>Surface d'essai : chaque caractère mesure une demi-taille ; compte les mesures.</summary>
        private sealed class MonoCanvas : UiCanvas
        {
            public int Measures;

            public void SetScale(float pixelsPerUnit) => PixelsPerUnit = pixelsPerUnit;

            public override void Fill(Rect r, Color color, float radius = 0f) { }
            public override void Border(Rect r, Color color, float width, float radius = 0f) { }
            public override void Image(Rect r, string texture, Color tint, UiFit fit = UiFit.Stretch, float radius = 0f) { }

            public override void Text(Rect r, string text, float size, Color color, UiFont font = UiFont.ExtraBold,
                                      UiAlign align = UiAlign.Left, UiTextFx fx = UiTextFx.None) { }

            public override float TextWidth(string text, float size, UiFont font = UiFont.ExtraBold)
            {
                Measures++;
                return text.Length * size * 0.5f;
            }

            public override void PushRotation(float degrees, Vector2 pivot) { }
            public override void PopRotation() { }
        }

        [Test]
        public void Number_GroupsThousandsWithSpaces()
        {
            Assert.AreEqual("0", UiFormat.Number(0));
            Assert.AreEqual("7", UiFormat.Number(7));
            Assert.AreEqual("999", UiFormat.Number(999));
            Assert.AreEqual("1 000", UiFormat.Number(1000));
            Assert.AreEqual("12 450", UiFormat.Number(12450));
            Assert.AreEqual("1 234 567", UiFormat.Number(1234567));
            Assert.AreEqual("-1 234", UiFormat.Number(-1234));
            Assert.AreEqual("-2 147 483 648", UiFormat.Number(int.MinValue));
            Assert.AreEqual("2 147 483 647", UiFormat.Number(int.MaxValue));
        }

        [Test]
        public void Distance_InMetersThenKilometers()
        {
            Assert.AreEqual("0 m", UiFormat.Distance(0f));
            Assert.AreEqual("0 m", UiFormat.Distance(-5f));
            Assert.AreEqual("0 m", UiFormat.Distance(float.NaN));
            Assert.AreEqual("12 m", UiFormat.Distance(12.4f));
            Assert.AreEqual("999 m", UiFormat.Distance(999.4f));
            Assert.AreEqual("1,0 km", UiFormat.Distance(999.6f), "jamais « 1000 m »");
            Assert.AreEqual("1,0 km", UiFormat.Distance(1000f));
            Assert.AreEqual("1,2 km", UiFormat.Distance(1240f));
            Assert.AreEqual("12,3 km", UiFormat.Distance(12345f));
        }

        [Test]
        public void Time_InMinutesSecondsAndTenths()
        {
            Assert.AreEqual("--", UiFormat.Time(0f));
            Assert.AreEqual("--", UiFormat.Time(-3f));
            Assert.AreEqual("--", UiFormat.Time(float.NaN));
            Assert.AreEqual("0:05,0", UiFormat.Time(5.04f));
            Assert.AreEqual("1:42,3", UiFormat.Time(102.3f));
            Assert.AreEqual("1:00,0", UiFormat.Time(59.96f));
            Assert.AreEqual("10:00,0", UiFormat.Time(600f));
        }

        [Test]
        public void Join_AddsPrefixAndSuffix()
        {
            Assert.AreEqual("RECORD : 12 450", UiFormat.Join("RECORD : ", 12450));
            Assert.AreEqual("x3", UiFormat.Join("x", 3));
            Assert.AreEqual("ENCORE 2 VIES", UiFormat.Join("ENCORE ", 2, " VIES"));
            Assert.AreEqual("5 flips", UiFormat.Flips(5));
            Assert.AreEqual("Double", UiFormat.Flips(2));
        }

        [Test]
        public void Ratio_ShowsCountOverTotal_AndIsKept()
        {
            Assert.AreEqual("3/12", UiFormat.Ratio(3, 12));
            Assert.AreEqual("0/5", UiFormat.Ratio(0, 5));
            Assert.AreSame(UiFormat.Ratio(7, 26), UiFormat.Ratio(7, 26), "compteur de collection : pas de texte recréé à chaque image");
            Assert.AreEqual("2/1", UiFormat.Ratio(2, 1));
            Assert.AreEqual("1/2", UiFormat.Ratio(1, 2));
        }

        [Test]
        public void SameValue_GivesTheSameTextWithoutRebuildingIt()
        {
            Assert.AreSame(UiFormat.Number(4321), UiFormat.Number(4321));
            Assert.AreSame(UiFormat.Distance(321.2f), UiFormat.Distance(320.8f), "même mètre affiché");
            Assert.AreSame(UiFormat.Time(12.34f), UiFormat.Time(12.31f), "même dixième affiché");
            Assert.AreSame(UiFormat.Join("RECORD : ", 99), UiFormat.Join("RECORD : ", 99));
        }

        [Test]
        public void Cache_StaysRightWhenValuesShareASlot()
        {
            // Bien plus de valeurs que de cases : chaque texte reste juste, même après remplacement dans le cache.
            for (int pass = 0; pass < 2; pass++)
                for (int v = -3000; v <= 30000; v += 7)
                    Assert.AreEqual(Reference(v), UiFormat.Number(v));
            // Même valeur, préfixes ou suffixes différents : textes différents.
            Assert.AreEqual("A1", UiFormat.Join("A", 1));
            Assert.AreEqual("B1", UiFormat.Join("B", 1));
            Assert.AreEqual("1 m", UiFormat.Distance(1f));
            Assert.AreEqual("A1", UiFormat.Join("A", 1));
            Assert.AreEqual("1 flips", UiFormat.Join(null, 1, " flips"));
        }

        [Test]
        public void Wrap_BreaksBetweenWordsWithinTheWidth()
        {
            var ui = new MonoCanvas();
            // Taille 10 : 5 unités par caractère ; largeur 60 : 12 caractères par ligne.
            CollectionAssert.AreEqual(new[] { "un deux", "trois quatre", "cinq" },
                                      UiTextWrap.Lines(ui, "un deux trois quatre\ncinq", 10f, UiFont.SemiBold, 60f));
            // Un mot trop long reste entier, seul sur sa ligne.
            CollectionAssert.AreEqual(new[] { "a", "anticonstitutionnellement", "b" },
                                      UiTextWrap.Lines(ui, "a anticonstitutionnellement b", 10f, UiFont.SemiBold, 60f));
            CollectionAssert.AreEqual(new[] { "" }, UiTextWrap.Lines(ui, null, 10f, UiFont.SemiBold, 60f));
        }

        [Test]
        public void Wrap_IsKeptUntilTheTextTheWidthOrTheScreenChanges()
        {
            const string text = "Figures et pièces jusqu'à la ligne d'arrivée";
            var ui = new MonoCanvas();
            var first = UiTextWrap.Lines(ui, text, 10f, UiFont.SemiBold, 60f);
            int measures = ui.Measures;
            Assert.Greater(measures, 0);
            Assert.AreSame(first, UiTextWrap.Lines(ui, text, 10f, UiFont.SemiBold, 60f));
            Assert.AreSame(first, UiTextWrap.Lines(ui, new StringBuilder(text).ToString(), 10f, UiFont.SemiBold, 60f),
                           "même contenu, autre objet");
            Assert.AreEqual(measures, ui.Measures, "aucune nouvelle mesure");

            Assert.AreNotSame(first, UiTextWrap.Lines(ui, text, 10f, UiFont.SemiBold, 80f), "autre largeur");
            Assert.AreNotSame(first, UiTextWrap.Lines(ui, text, 12f, UiFont.SemiBold, 60f), "autre taille");

            ui.SetScale(2f);
            var rescaled = UiTextWrap.Lines(ui, text, 10f, UiFont.SemiBold, 60f);
            Assert.AreNotSame(first, rescaled, "écran redimensionné : nouvelle mesure");
            CollectionAssert.AreEqual(first, rescaled);

            var other = new MonoCanvas();
            Assert.AreNotSame(rescaled, UiTextWrap.Lines(other, text, 10f, UiFont.SemiBold, 60f), "autre surface");
            Assert.Greater(other.Measures, 0);
        }

        [Test]
        public void ConcatAndUpper_AreKeptForTheSameTexts()
        {
            const string label = "Meilleur temps : ";
            string time = UiFormat.Time(98.4f);
            string first = UiFormat.Concat(label, time);
            Assert.AreEqual("Meilleur temps : 1:38,4", first);
            Assert.AreSame(first, UiFormat.Concat(label, UiFormat.Time(98.4f)), "mêmes textes : rien de recréé");
            Assert.AreEqual("Meilleur temps : 1:38,5", UiFormat.Concat(label, UiFormat.Time(98.5f)), "autre temps");
            // Même contenu mais autre objet : texte juste (recalculé).
            string copy = new string(time.ToCharArray());
            Assert.AreEqual(first, UiFormat.Concat(label, copy));
            Assert.AreEqual("abc", UiFormat.Concat(null, "abc"));
            Assert.AreEqual("abc", UiFormat.Concat("abc", ""));

            const string option = "Basse";
            string upper = UiFormat.Upper(option);
            Assert.AreEqual("BASSE", upper);
            Assert.AreSame(upper, UiFormat.Upper(option));
            Assert.AreEqual("", UiFormat.Upper(null));
        }

        [Test]
        public void TwoTextsOfTheSameSet_DoNotEvictEachOther()
        {
            // Même hachage que UiFormat (Fibonacci, 128 ensembles) : cherche un second nombre qui tombe dans l'ensemble
            // du premier, comme deux valeurs affichées sur le même écran.
            static int SetOf(int value) => (int)(unchecked((uint)value * 2654435761u) >> 25);
            const int first = 4321;
            int second = first + 1;
            while (SetOf(second) != SetOf(first)) second++;

            string a = UiFormat.Number(first);
            string b = UiFormat.Number(second);
            Assert.AreEqual("4 321", a);
            Assert.AreEqual(UiFormat.Number(second), b);
            for (int frame = 0; frame < 3; frame++)
            {
                Assert.AreSame(a, UiFormat.Number(first), "image " + frame + " : premier nombre gardé");
                Assert.AreSame(b, UiFormat.Number(second), "image " + frame + " : second nombre gardé");
            }
        }

        /// <summary>Format d'origine, sans cache.</summary>
        private static string Reference(int value)
        {
            string digits = System.Math.Abs((long)value).ToString();
            var sb = new StringBuilder();
            for (int i = 0; i < digits.Length; i++)
            {
                if (i > 0 && (digits.Length - i) % 3 == 0) sb.Append(' ');
                sb.Append(digits[i]);
            }
            return value < 0 ? "-" + sb : sb.ToString();
        }
    }
}
