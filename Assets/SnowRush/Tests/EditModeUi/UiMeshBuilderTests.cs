using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace SnowRush.UI.Tests
{
    /// <summary>Géométrie du rendu uGUI de l'interface (<see cref="UiMeshBuilder"/>) : formes, textes, images, lots.</summary>
    public class UiMeshBuilderTests
    {
        /// <summary>Police d'essai : chaque lettre avance d'une demi-taille, encre de 1 px à l'avance − 1, haute de 0,7 em.</summary>
        private sealed class FakeGlyphs : IUiGlyphSource
        {
            public readonly List<char> Log = new List<char>();

            public void Request(UiFont font, string text, int pixelSize) => Log.Add('R');

            public bool TryGetGlyph(UiFont font, char c, int pixelSize, out UiGlyph glyph)
            {
                Log.Add('G');
                glyph = default;
                if (c == '#') return false; // absent de la police
                float advance = pixelSize * 0.5f;
                glyph.Advance = advance;
                if (c == ' ') return true;
                glyph.MinX = 1f;
                glyph.MaxX = advance - 1f;
                glyph.MinY = 0f;
                glyph.MaxY = pixelSize * 0.7f;
                glyph.UvTopLeft = new Vector2(0f, 1f);
                glyph.UvTopRight = new Vector2(1f, 1f);
                glyph.UvBottomRight = new Vector2(1f, 0f);
                glyph.UvBottomLeft = new Vector2(0f, 0f);
                return true;
            }

            public void LineMetrics(UiFont font, int pixelSize, out float ascent, out float lineHeight)
            {
                ascent = pixelSize;
                lineHeight = pixelSize * 1.2f;
            }
        }

        /// <summary>« wide » : 200 × 100 px ; « square » : 100 × 100 px ; le reste est introuvable.</summary>
        private sealed class FakeTextures : IUiTextureSource
        {
            public bool TryGetTexture(string name, out int index, out int width, out int height)
            {
                index = name == "wide" ? 0 : 1;
                width = name == "wide" ? 200 : 100;
                height = 100;
                return name == "wide" || name == "square";
            }
        }

        private FakeGlyphs _glyphs;

        private UiMeshBuilder NewBuilder(float pixelsPerUnit = 1f)
        {
            _glyphs = new FakeGlyphs();
            var builder = new UiMeshBuilder(_glyphs, new FakeTextures());
            builder.Begin(pixelsPerUnit);
            return builder;
        }

        [Test]
        public void StraightRect_IsOneSharpQuad_InScreenPixels()
        {
            var b = NewBuilder(2f);
            b.Fill(new Rect(10f, 20f, 30f, 40f), Color.white, 0f);
            b.Fill(new Rect(0f, 0f, 10f, 10f), new Color(1f, 1f, 1f, 0f), 0f); // invisible : ignoré
            b.Build();
            Assert.AreEqual(1, b.BatchCount);
            var batch = b.Batches[0];
            Assert.AreEqual(UiMeshBuilder.WhiteTexture, batch.Texture);
            Assert.AreEqual(4, batch.Positions.Count);
            Assert.AreEqual(6, batch.Indices.Count);
            Assert.AreEqual(new Rect(20f, 40f, 60f, 80f), batch.Bounds, "unités virtuelles × pixels par unité");
        }

        [Test]
        public void RoundedRect_HasRoundCorners_AndAOnePixelSoftEdge()
        {
            var b = NewBuilder();
            var r = new Rect(100f, 100f, 200f, 80f);
            b.Fill(r, Color.white, 20f);
            b.Build();
            var batch = b.Batches[0];
            int opaque = 0, clear = 0;
            for (int i = 0; i < batch.Positions.Count; i++)
            {
                var p = batch.Positions[i];
                Assert.That(p.x >= r.x - 0.501f && p.x <= r.xMax + 0.501f && p.y >= r.y - 0.501f && p.y <= r.yMax + 0.501f,
                            "sommet hors du rectangle et de son liseré : " + p);
                Assert.IsFalse(p.x < r.x + 3f && p.y < r.y + 3f, "sommet dans le coin vif : " + p);
                if (batch.Colors[i].a == 255) opaque++;
                else if (batch.Colors[i].a == 0) clear++;
            }
            Assert.Greater(clear, 0, "bord extérieur transparent (anticrénelage)");
            Assert.AreEqual(clear + 1, opaque, "anneau intérieur opaque et centre, anneau extérieur transparent");
        }

        [Test]
        public void Border_StaysInsideTheRect()
        {
            var b = NewBuilder();
            var r = new Rect(0f, 0f, 100f, 50f);
            b.Border(r, Color.white, 4f, 12f);
            b.Build();
            foreach (var p in b.Batches[0].Positions)
                Assert.That(p.x >= -0.501f && p.x <= 100.501f && p.y >= -0.501f && p.y <= 50.501f, "contour hors du rectangle : " + p);
            Assert.AreEqual(new Rect(-0.5f, -0.5f, 101f, 51f), b.Batches[0].Bounds);
        }

        [Test]
        public void Batching_KeepsTheVisibleOrder_AndMergesWhatDoesNotOverlap()
        {
            var b = NewBuilder();
            b.Fill(new Rect(0f, 0f, 100f, 50f), Color.white, 0f); // fond
            b.Text(new Rect(0f, 0f, 100f, 50f), "AB", 20f, Color.white, UiFont.Bold, UiAlign.Left, UiTextFx.None); // texte sur le fond
            b.Fill(new Rect(500f, 0f, 100f, 50f), Color.white, 0f); // loin du texte : rejoint le premier lot
            b.Fill(new Rect(10f, 10f, 20f, 20f), Color.white, 0f); // par-dessus le texte : lot suivant
            b.Build();
            Assert.AreEqual(3, b.BatchCount);
            Assert.AreEqual(UiMeshBuilder.WhiteTexture, b.Batches[0].Texture);
            Assert.AreEqual(8, b.Batches[0].Positions.Count, "les deux fonds dans le même lot");
            Assert.AreEqual(UiMeshBuilder.FontTexture(UiFont.Bold), b.Batches[1].Texture);
            Assert.AreEqual(UiMeshBuilder.WhiteTexture, b.Batches[2].Texture);
            Assert.AreEqual(4, b.Batches[2].Positions.Count);
        }

        [Test]
        public void Text_IsMeasuredAligned_AndSnappedToPixels()
        {
            var b = NewBuilder();
            Assert.AreEqual(30f, b.TextWidth("ABC", 20f, UiFont.Bold), 1e-4f);
            Assert.AreEqual(20f, b.TextWidth("A#B", 20f, UiFont.Bold), 1e-4f, "lettre absente de la police ignorée");
            b.Text(new Rect(0f, 0f, 101f, 40f), "ABC", 20f, Color.white, UiFont.Bold, UiAlign.Right, UiTextFx.None);
            b.Build();
            var batch = b.Batches[0];
            Assert.AreEqual(12, batch.Positions.Count, "un quadrilatère par lettre");
            float maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in batch.Positions)
            {
                Assert.AreEqual(Mathf.Round(p.x), p.x, 1e-4f, "calé sur les pixels");
                Assert.AreEqual(Mathf.Round(p.y), p.y, 1e-4f, "calé sur les pixels");
                maxX = Mathf.Max(maxX, p.x);
                minY = Mathf.Min(minY, p.y);
                maxY = Mathf.Max(maxY, p.y);
            }
            Assert.AreEqual(100f, maxX, 1e-4f, "aligné à droite : fin de la dernière avance au bord du rectangle");
            // Ligne de 24 px centrée dans 40 px, ligne de base à 8 + 20 = 28, lettres de 14 px.
            Assert.AreEqual(28f, maxY, 1e-4f);
            Assert.AreEqual(14f, minY, 1e-4f);
        }

        [Test]
        public void TextEffects_AddOutlineAndShadowCopiesUnderTheText()
        {
            var b = NewBuilder();
            b.Text(new Rect(0f, 0f, 200f, 40f), "AB", 20f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Outline);
            b.Text(new Rect(0f, 100f, 200f, 40f), "AB", 20f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Shadow);
            b.Build();
            var batch = b.Batches[0];
            Assert.AreEqual((9 + 2) * 2 * 4, batch.Positions.Count, "8 copies de contour + le texte, 1 ombre + le texte");
            Assert.AreEqual(255, batch.Colors[batch.Colors.Count - 1].r, "le texte blanc est dessiné en dernier, par-dessus");
            Assert.Less(batch.Colors[0].r, 20, "le contour est sombre");
        }

        [Test]
        public void AllTextsAreRequestedFromTheAtlas_BeforeAnyGlyphIsRead()
        {
            var b = NewBuilder();
            b.Text(new Rect(0f, 0f, 100f, 40f), "AB", 20f, Color.white, UiFont.Bold, UiAlign.Left, UiTextFx.None);
            b.Text(new Rect(0f, 50f, 100f, 40f), "CD", 30f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.None);
            _glyphs.Log.Clear();
            b.Build();
            int lastRequest = _glyphs.Log.LastIndexOf('R');
            int firstRead = _glyphs.Log.IndexOf('G');
            Assert.AreEqual(1, lastRequest, "deux demandes, une par texte");
            Assert.Greater(firstRead, lastRequest, "un atlas qui grandit pendant les demandes ne fausse aucun glyphe déjà lu");
        }

        [Test]
        public void Rotation_TurnsClockwiseOnScreen_AroundThePivot()
        {
            var b = NewBuilder();
            b.PushRotation(90f, new Vector2(50f, 50f));
            b.Fill(new Rect(60f, 45f, 20f, 10f), Color.white, 0f); // à droite du pivot
            b.PopRotation();
            b.Build();
            var bounds = b.Batches[0].Bounds;
            // À droite du pivot → en dessous (y vers le bas), largeur et hauteur échangées, liseré d'un demi-pixel.
            Assert.AreEqual(50f, bounds.center.x, 1e-3f);
            Assert.AreEqual(70f, bounds.center.y, 1e-3f);
            Assert.AreEqual(11f, bounds.width, 1e-3f);
            Assert.AreEqual(21f, bounds.height, 1e-3f);
        }

        [Test]
        public void Images_CoverCrops_ContainKeepsWhole_MissingIsSkipped()
        {
            var b = NewBuilder();
            b.Image(new Rect(0f, 0f, 100f, 100f), "wide", Color.white, UiFit.Cover, 0f);
            b.Build();
            var batch = b.Batches[0];
            Assert.AreEqual(UiMeshBuilder.ImageTexture(0), batch.Texture);
            Assert.AreEqual(new Vector2(0.25f, 1f), batch.Uvs[0], "haut gauche : moitié centrale de l'image, haut de l'image");
            Assert.AreEqual(new Vector2(0.75f, 0f), batch.Uvs[2], "bas droite");

            b.Begin(1f);
            b.Image(new Rect(0f, 0f, 100f, 100f), "wide", Color.white, UiFit.Contain, 0f);
            b.Build();
            Assert.AreEqual(new Rect(0f, 25f, 100f, 50f), b.Batches[0].Bounds, "image entière, centrée");

            b.Begin(1f);
            b.Image(new Rect(0f, 0f, 10f, 10f), "absente", Color.white, UiFit.Stretch, 0f);
            b.Build();
            Assert.AreEqual(0, b.BatchCount);
        }

        [Test]
        public void Hash_IsStableForTheSameFrame_AndChangesWithTheContent()
        {
            var b = NewBuilder();
            void Frame(Color c)
            {
                b.Begin(1f);
                b.Fill(new Rect(0f, 0f, 10f, 10f), c, 4f);
                b.Text(new Rect(0f, 0f, 100f, 20f), "12", 16f, c, UiFont.Black, UiAlign.Center, UiTextFx.Outline);
                b.Build();
            }

            Frame(Color.white);
            ulong fill = b.Batches[0].Hash, text = b.Batches[1].Hash;
            Frame(Color.white);
            Assert.AreEqual(fill, b.Batches[0].Hash, "image identique : rien à renvoyer au Canvas");
            Assert.AreEqual(text, b.Batches[1].Hash);
            Frame(new Color(1f, 0f, 0f, 1f));
            Assert.AreNotEqual(fill, b.Batches[0].Hash);
            Assert.AreNotEqual(text, b.Batches[1].Hash);
        }
    }
}
