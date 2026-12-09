using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Aperçu 3D qu'on fait tourner au doigt (boutique et personnalisation) : le rider suit le doigt comme un plateau
    /// tournant, et garde un peu d'élan quand on le lâche. L'angle part vers <see cref="IGameSession.PreviewYaw"/>.
    /// </summary>
    public sealed class ShowcaseTurntable
    {
        /// <summary>Degrés par unité virtuelle de glissé : la largeur de la zone (environ 600) fait un demi-tour.</summary>
        public const float DegreesPerUnit = 0.3f;

        /// <summary>Élan perdu par seconde (décroissance exponentielle).</summary>
        private const float Friction = 4.5f;

        /// <summary>Vitesse de rotation la plus grande après un lancer (degrés par seconde).</summary>
        private const float MaxSpin = 720f;

        /// <summary>Angle de l'aperçu, en degrés, entre -180 et 180 (0 = de face).</summary>
        public float Yaw { get; private set; }

        /// <summary>Vrai dès que le joueur a fait tourner l'aperçu sur cette page : l'aide s'efface.</summary>
        public bool Used { get; private set; }

        private float _velocity;
        private float _hint = 1f;

        /// <summary>Remet le rider de face, sans élan (en quittant la page).</summary>
        public void Reset()
        {
            Yaw = 0f;
            _velocity = 0f;
            Used = false;
            _hint = 1f;
        }

        /// <summary>
        /// Lit le doigt posé sur <paramref name="area"/> et fait tourner l'aperçu, puis dessine l'aide « Glisse pour faire
        /// tourner » en bas de la zone. À appeler après les boutons de l'écran : ils gardent la priorité sur le doigt.
        /// </summary>
        public void Update(UiCanvas ui, Rect area)
        {
            float dt = Mathf.Max(ui.DeltaTime, 1e-4f);
            var drag = ui.Drag("showcase_turntable", area);
            if (drag.Active)
            {
                // Glisser vers la droite fait passer l'avant du rider vers la droite (angle décroissant dans Unity).
                float step = -drag.Delta.x * DegreesPerUnit;
                Yaw += step;
                _velocity = Mathf.Lerp(_velocity, Mathf.Clamp(step / dt, -MaxSpin, MaxSpin), 0.5f);
                if (Mathf.Abs(step) > 0.01f) Used = true;
            }
            else if (!drag.Ended)
            {
                Yaw += _velocity * dt;
                _velocity *= Mathf.Exp(-Friction * dt);
                if (Mathf.Abs(_velocity) < 4f) _velocity = 0f;
            }
            Yaw = Mathf.Repeat(Yaw + 180f, 360f) - 180f;

            _hint = Mathf.MoveTowards(_hint, Used ? 0f : 1f, dt / 0.4f);
            if (_hint > 0.01f) DrawHint(ui, area, _hint);
        }

        private static void DrawHint(UiCanvas ui, Rect area, float alpha)
        {
            const string text = "Glisse pour faire tourner";
            const float size = 30f, h = 64f;
            float w = ui.TextWidth(text, size, UiFont.Bold) + h + 40f;
            var r = new Rect(area.center.x - w * 0.5f, area.yMax - h - 12f, w, h);
            ui.Fill(r, new Color(0.01f, 0.03f, 0.09f, 0.62f * alpha), h * 0.5f);
            // Petit va-et-vient de l'icône : montre le geste.
            float sway = Mathf.Sin(ui.Time * 3f) * 8f;
            UiKit.Icon(ui, new Rect(r.x + 20f + sway, r.y + 10f, h - 20f, h - 20f), "swipe", UiCanvas.WithAlpha(UiTheme.Sky, alpha));
            ui.Text(new Rect(r.x + h + 18f, r.y, w - h - 18f, h), text, size, UiCanvas.WithAlpha(Color.white, alpha), UiFont.Bold);
        }
    }
}
