using NUnit.Framework;
using UnityEngine;

namespace SnowRush.UI.Tests
{
    /// <summary>
    /// Doigts de l'interface (<see cref="UiCanvas"/>) : zone qu'on fait glisser (aperçu 3D de la boutique et de la
    /// personnalisation), boutons superposés (bouton ACHETER posé sur une carte d'offre), grille qui s'adapte au nombre
    /// d'objets.
    /// </summary>
    public class UiCanvasInputTests
    {
        /// <summary>Surface d'essai : on lui donne les doigts de chaque image.</summary>
        private sealed class TouchCanvas : UiCanvas
        {
            public void Frame(params UiPointer[] pointers)
            {
                Pointers.Clear();
                Pointers.AddRange(pointers);
                BeginFrameInput();
            }

            public override void Fill(Rect r, Color color, float radius = 0f) { }
            public override void Border(Rect r, Color color, float width, float radius = 0f) { }
            public override void Image(Rect r, string texture, Color tint, UiFit fit = UiFit.Stretch, float radius = 0f) { }

            public override void Text(Rect r, string text, float size, Color color, UiFont font = UiFont.ExtraBold,
                                      UiAlign align = UiAlign.Left, UiTextFx fx = UiTextFx.None) { }

            public override float TextWidth(string text, float size, UiFont font = UiFont.ExtraBold) => text.Length * size * 0.5f;
            public override void PushRotation(float degrees, Vector2 pivot) { }
            public override void PopRotation() { }
        }

        private static UiPointer Down(int id, float x, float y) => new UiPointer { Id = id, Position = new Vector2(x, y), Began = true };
        private static UiPointer Move(int id, float x, float y) => new UiPointer { Id = id, Position = new Vector2(x, y) };
        private static UiPointer Up(int id, float x, float y) => new UiPointer { Id = id, Position = new Vector2(x, y), Ended = true };

        private static UiPointer Tap(int id, float x, float y)
            => new UiPointer { Id = id, Position = new Vector2(x, y), Began = true, Ended = true };

        [Test]
        public void Drag_FollowsTheFingerUntilItLifts_EvenOutsideTheZone()
        {
            var ui = new TouchCanvas();
            var zone = new Rect(0f, 0f, 100f, 100f);

            ui.Frame(Down(1, 50f, 50f));
            var drag = ui.Drag("zone", zone);
            Assert.IsTrue(drag.Began && drag.Active);
            Assert.AreEqual(0f, drag.Delta.x);

            ui.Frame(Move(1, 80f, 55f));
            drag = ui.Drag("zone", zone);
            Assert.IsTrue(drag.Active);
            Assert.AreEqual(30f, drag.Delta.x, 1e-4f);
            Assert.AreEqual(5f, drag.Delta.y, 1e-4f);

            ui.Frame(Move(1, 300f, 55f));
            drag = ui.Drag("zone", zone);
            Assert.IsTrue(drag.Active, "sorti de la zone, le doigt la fait encore tourner");
            Assert.AreEqual(220f, drag.Delta.x, 1e-4f);

            ui.Frame(Up(1, 300f, 55f));
            drag = ui.Drag("zone", zone);
            Assert.IsTrue(drag.Ended);
            Assert.IsFalse(drag.Active);

            ui.Frame();
            drag = ui.Drag("zone", zone);
            Assert.IsFalse(drag.Active || drag.Ended);
        }

        [Test]
        public void Drag_SecondFingerPinches_WithoutTurning_ThenTheFirstFingerTurnsAgain()
        {
            var ui = new TouchCanvas();
            var zone = new Rect(0f, 0f, 400f, 400f);

            ui.Frame(Down(1, 100f, 200f));
            var drag = ui.Drag("zone", zone);
            Assert.AreEqual(1, drag.Fingers);
            Assert.AreEqual(1f, drag.Pinch);

            // Un second doigt se pose à 100 unités du premier : il pince, le premier ne fait plus tourner.
            ui.Frame(Move(1, 100f, 200f), Down(2, 200f, 200f));
            drag = ui.Drag("zone", zone);
            Assert.AreEqual(2, drag.Fingers);
            Assert.AreEqual(Vector2.zero, drag.Delta);

            // Les doigts s'écartent à 150 unités : pincement de 1,5 ; le mouvement du premier doigt ne tourne pas.
            ui.Frame(Move(1, 75f, 200f), Move(2, 225f, 200f));
            drag = ui.Drag("zone", zone);
            Assert.AreEqual(2, drag.Fingers);
            Assert.AreEqual(1.5f, drag.Pinch, 1e-4f);
            Assert.AreEqual(Vector2.zero, drag.Delta);

            // Le second doigt se lève : le premier reprend la main, sans saut (il était déjà en 75).
            ui.Frame(Move(1, 75f, 200f), Up(2, 225f, 200f));
            drag = ui.Drag("zone", zone);
            Assert.AreEqual(1, drag.Fingers);
            Assert.AreEqual(1f, drag.Pinch);
            ui.Frame(Move(1, 95f, 200f));
            drag = ui.Drag("zone", zone);
            Assert.AreEqual(20f, drag.Delta.x, 1e-4f);

            // Un doigt posé hors de la zone (au-delà de la marge) ne pince pas.
            ui.Frame(Move(1, 95f, 200f), Down(3, 900f, 900f));
            drag = ui.Drag("zone", zone);
            Assert.AreEqual(1, drag.Fingers);
        }

        [Test]
        public void Drag_SeesAVeryShortTap_UnlessAButtonTookIt()
        {
            var ui = new TouchCanvas();
            var zone = new Rect(0f, 0f, 200f, 200f);
            var button = new Rect(10f, 10f, 50f, 50f);

            ui.Frame(Tap(1, 100f, 100f));
            var drag = ui.Drag("zone", zone);
            Assert.IsTrue(drag.Began && drag.Ended && !drag.Active, "posé et levé dans la même image : un toucher");
            Assert.AreEqual(new Vector2(100f, 100f), drag.Position);

            ui.Frame(Tap(2, 20f, 20f));
            Assert.IsTrue(ui.Button("button", button).Clicked);
            drag = ui.Drag("zone", zone);
            Assert.IsFalse(drag.Began || drag.Ended, "le bouton garde son toucher");
        }

        [Test]
        public void Drag_LeavesFingersTakenByAButton_AndFingersPosedOutside()
        {
            var ui = new TouchCanvas();
            var zone = new Rect(0f, 0f, 200f, 200f);
            var button = new Rect(10f, 10f, 50f, 50f);

            ui.Frame(Down(1, 20f, 20f), Down(2, 150f, 150f), Down(3, 500f, 500f));
            Assert.IsTrue(ui.Button("button", button).Pressed);
            Assert.IsTrue(ui.Drag("zone", zone).Began, "le doigt 2, libre et dans la zone, la fait glisser");

            ui.Frame(Move(1, 40f, 20f), Move(2, 160f, 150f), Move(3, 900f, 500f));
            ui.Button("button", button);
            Assert.AreEqual(10f, ui.Drag("zone", zone).Delta.x, 1e-4f, "seul le doigt 2 compte");
        }

        [Test]
        public void Drag_LetsGoWhenTheZoneIsNoLongerDrawn()
        {
            var ui = new TouchCanvas();
            var zone = new Rect(0f, 0f, 100f, 100f);
            ui.Frame(Down(1, 50f, 50f));
            ui.Drag("zone", zone);
            ui.Frame(Move(1, 60f, 50f)); // page changée : la zone n'est plus dessinée
            ui.Frame(Move(1, 70f, 50f));
            Assert.IsFalse(ui.Drag("zone", zone).Active, "le doigt doit se reposer pour faire tourner la nouvelle page");

            ui.Frame(Down(2, 50f, 50f));
            ui.InputEnabled = false; // fenêtre ouverte par-dessus
            Assert.IsFalse(ui.Drag("zone", zone).Active);
        }

        [Test]
        public void QuickTap_ClicksOnlyTheButtonReadFirst()
        {
            var ui = new TouchCanvas();
            var buy = new Rect(10f, 10f, 20f, 20f);
            var card = new Rect(0f, 0f, 100f, 100f);

            ui.Frame(Tap(1, 15f, 15f));
            Assert.IsTrue(ui.Button("buy", buy).Clicked);
            Assert.IsFalse(ui.Button("card", card).Clicked, "la carte sous le bouton ne clique pas en même temps");

            ui.Frame(Tap(1, 80f, 80f));
            Assert.IsFalse(ui.Button("buy", buy).Clicked);
            Assert.IsTrue(ui.Button("card", card).Clicked, "à côté du bouton, la carte répond");
        }

        [Test]
        public void Grid_GivesBigCellsToSmallCollections_AndShrinksToFit()
        {
            var area = new Vector2(748f, 494f);
            Assert.AreEqual(3, UiCanvas.Grid(3, area, 1.4f, 14f, 3, 4, out var cell), "peu d'objets : grandes cases");
            Assert.AreEqual(240f, cell.x, 0.01f);
            Assert.AreEqual(336f, cell.y, 0.01f, "une rangée : proportions gardées");

            Assert.AreEqual(4, UiCanvas.Grid(8, area, 1.4f, 14f, 3, 4, out cell), "trop haut sur trois colonnes");
            Assert.LessOrEqual(2f * cell.y + 14f, area.y + 0.01f);

            Assert.AreEqual(4, UiCanvas.Grid(40, area, 1.4f, 14f, 3, 4, out cell), "jamais plus de colonnes que le maximum");
            Assert.LessOrEqual(10f * cell.y + 9f * 14f, area.y + 0.01f, "cases écrasées pour tenir dans la hauteur");

            Assert.AreEqual(3, UiCanvas.Grid(0, area, 1f, 14f, 3, 4, out cell), "grille vide : une case de place");
            Assert.Greater(cell.y, 0f);
        }
    }
}
