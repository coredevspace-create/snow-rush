using NUnit.Framework;
using UnityEngine;

namespace SnowRush.UI.Tests
{
    /// <summary>
    /// Rider qu'on manipule au doigt (accueil, boutique, personnalisation) : il tourne sur lui-même, la caméra monte ou
    /// descend autour de lui, le pincement et la molette zooment, un double toucher le remet de face.
    /// </summary>
    public class ShowcaseTurntableTests
    {
        private const float Dt = 1f / 60f;

        /// <summary>Surface d'essai : doigts, molette et horloge donnés à chaque image.</summary>
        private sealed class TouchCanvas : UiCanvas
        {
            public void Frame(float scroll, params UiPointer[] pointers)
            {
                Time += Dt;
                DeltaTime = Dt;
                Scroll = scroll;
                Pointers.Clear();
                Pointers.AddRange(pointers);
                BeginFrameInput();
            }

            public void Frame(params UiPointer[] pointers) => Frame(0f, pointers);

            public override void Fill(Rect r, Color color, float radius = 0f) { }
            public override void Border(Rect r, Color color, float width, float radius = 0f) { }
            public override void Image(Rect r, string texture, Color tint, UiFit fit = UiFit.Stretch, float radius = 0f) { }

            public override void Text(Rect r, string text, float size, Color color, UiFont font = UiFont.ExtraBold,
                                      UiAlign align = UiAlign.Left, UiTextFx fx = UiTextFx.None) { }

            public override float TextWidth(string text, float size, UiFont font = UiFont.ExtraBold) => text.Length * size * 0.5f;
            public override void PushRotation(float degrees, Vector2 pivot) { }
            public override void PopRotation() { }
        }

        private static readonly Rect Area = new Rect(0f, 0f, 800f, 800f);

        private static UiPointer Down(int id, float x, float y) => new UiPointer { Id = id, Position = new Vector2(x, y), Began = true };
        private static UiPointer Move(int id, float x, float y) => new UiPointer { Id = id, Position = new Vector2(x, y) };
        private static UiPointer Up(int id, float x, float y) => new UiPointer { Id = id, Position = new Vector2(x, y), Ended = true };

        private static void Step(ShowcaseTurntable t, TouchCanvas ui, params UiPointer[] pointers)
        {
            ui.Frame(pointers);
            t.Update(ui, Area, false);
        }

        [Test]
        public void Dragging_TurnsTheRider_AndRaisesTheCamera_WithinItsLimits()
        {
            var ui = new TouchCanvas();
            var t = new ShowcaseTurntable();
            Step(t, ui, Down(1, 400f, 400f));
            Step(t, ui, Move(1, 300f, 400f)); // 100 unités vers la gauche : l'avant du rider part vers la gauche
            Assert.AreEqual(100f * ShowcaseTurntable.DegreesPerUnit, t.Yaw, 1e-3f);
            Assert.AreEqual(0f, t.Pitch, 1e-4f);
            Assert.IsTrue(t.Used && t.EverUsed);

            Step(t, ui, Move(1, 300f, 500f)); // 100 unités vers le bas : vue d'au-dessus
            Assert.AreEqual(100f * ShowcaseTurntable.PitchPerUnit, t.Pitch, 1e-3f);
            Step(t, ui, Move(1, 300f, 2500f));
            Assert.AreEqual(ShowcaseTurntable.MaxPitch, t.Pitch, 1e-4f, "vue plongeante bornée");
            Step(t, ui, Move(1, 300f, -3000f));
            Assert.AreEqual(ShowcaseTurntable.MinPitch, t.Pitch, 1e-4f, "contre-plongée bornée");
            Step(t, ui, Up(1, 300f, -3000f));
        }

        [Test]
        public void Release_KeepsSomeSpin_ThatFadesOut()
        {
            var ui = new TouchCanvas();
            var t = new ShowcaseTurntable();
            Step(t, ui, Down(1, 400f, 400f));
            for (int i = 1; i <= 5; i++) Step(t, ui, Move(1, 400f - 20f * i, 400f));
            Step(t, ui, Up(1, 300f, 400f));
            float released = t.Yaw;
            Step(t, ui);
            Assert.Greater(t.Yaw, released, "l'élan continue le mouvement");
            for (int i = 0; i < 180; i++) Step(t, ui);
            float settled = t.Yaw;
            Step(t, ui);
            Assert.AreEqual(settled, t.Yaw, 1e-4f, "l'élan s'éteint");
        }

        [Test]
        public void PinchAndWheel_Zoom_WithinLimits()
        {
            var ui = new TouchCanvas();
            var t = new ShowcaseTurntable();
            Step(t, ui, Down(1, 300f, 400f));
            Step(t, ui, Move(1, 300f, 400f), Down(2, 400f, 400f));
            Step(t, ui, Move(1, 250f, 400f), Move(2, 450f, 400f)); // écart doublé : la caméra se rapproche de moitié
            Assert.AreEqual(ShowcaseTurntable.MinZoom, t.Zoom, 1e-4f, "0,5 demandé, borné au gros plan");
            Assert.AreEqual(0f, t.Yaw, 1e-4f, "pincer ne fait pas tourner");
            Step(t, ui, Up(1, 250f, 400f), Up(2, 450f, 400f));

            var wheel = new ShowcaseTurntable();
            ui.Frame(-2f);
            wheel.Update(ui, Area, false);
            Assert.AreEqual(1f / (0.88f * 0.88f), wheel.Zoom, 1e-3f, "molette vers le bas : la caméra recule");
            for (int i = 0; i < 20; i++)
            {
                ui.Frame(-3f);
                wheel.Update(ui, Area, false);
            }
            Assert.AreEqual(ShowcaseTurntable.MaxZoom, wheel.Zoom, 1e-4f);
        }

        [Test]
        public void DoubleTap_BringsTheRiderBackToTheFront()
        {
            var ui = new TouchCanvas();
            var t = new ShowcaseTurntable();
            Step(t, ui, Down(1, 400f, 400f));
            Step(t, ui, Move(1, 200f, 500f));
            Step(t, ui, Up(1, 200f, 500f));
            for (int i = 0; i < 120; i++) Step(t, ui); // l'élan s'éteint
            Assert.AreNotEqual(0f, t.Yaw);
            Assert.AreNotEqual(0f, t.Pitch);

            Step(t, ui, Down(2, 500f, 500f));
            Step(t, ui, Up(2, 500f, 500f));
            Step(t, ui);
            Step(t, ui, Down(3, 505f, 502f));
            Step(t, ui, Up(3, 505f, 502f));
            for (int i = 0; i < 90; i++) Step(t, ui);
            Assert.AreEqual(0f, t.Yaw, 1e-3f);
            Assert.AreEqual(0f, t.Pitch, 1e-3f);
            Assert.AreEqual(1f, t.Zoom, 1e-3f);

            // Deux touchers très brefs (posés et levés dans la même image) comptent aussi.
            Step(t, ui, Down(4, 400f, 400f));
            Step(t, ui, Move(4, 250f, 400f));
            Step(t, ui, Up(4, 250f, 400f));
            for (int i = 0; i < 120; i++) Step(t, ui);
            Assert.AreNotEqual(0f, t.Yaw);
            Step(t, ui, new UiPointer { Id = 5, Position = new Vector2(500f, 500f), Began = true, Ended = true });
            Step(t, ui);
            Step(t, ui, new UiPointer { Id = 6, Position = new Vector2(500f, 500f), Began = true, Ended = true });
            for (int i = 0; i < 90; i++) Step(t, ui);
            Assert.AreEqual(0f, t.Yaw, 1e-3f);
        }
    }
}
