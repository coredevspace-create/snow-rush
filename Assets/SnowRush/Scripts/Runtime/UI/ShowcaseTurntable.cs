using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Aperçu 3D qu'on manipule au doigt (accueil, boutique, personnalisation), comme un visualiseur de personnage :
    /// <list type="bullet">
    /// <item>glisser à gauche ou à droite fait tourner le rider sur lui-même (tour complet, avec élan au lâcher) ;</item>
    /// <item>glisser vers le haut ou le bas fait monter ou descendre la caméra autour de lui (vue d'au-dessus jusqu'à
    /// 55°, légère contre-plongée) ;</item>
    /// <item>pincer à deux doigts, ou la molette, rapproche ou éloigne la caméra (gros plan sur la tenue) ;</item>
    /// <item>un double toucher le remet de face, à la distance normale.</item>
    /// </list>
    /// Les angles partent vers <see cref="IGameSession.PreviewYaw"/> et <see cref="IGameSession.PreviewOrbit"/>.
    /// </summary>
    public sealed class ShowcaseTurntable
    {
        /// <summary>Degrés par unité virtuelle de glissé : la largeur de la zone (environ 600) fait un demi-tour.</summary>
        public const float DegreesPerUnit = 0.3f;

        /// <summary>Degrés d'élévation de la caméra par unité virtuelle de glissé vertical.</summary>
        public const float PitchPerUnit = 0.16f;

        /// <summary>Élévation de la caméra (degrés) : légère contre-plongée en bas, vue plongeante en haut.</summary>
        public const float MinPitch = -8f, MaxPitch = 55f;

        /// <summary>Distance de la caméra, en part de la distance normale : gros plan à 0,55, recul à 1,45.</summary>
        public const float MinZoom = 0.55f, MaxZoom = 1.45f;

        /// <summary>Élan perdu par seconde (décroissance exponentielle), en lacet et en élévation.</summary>
        private const float Friction = 4.5f, PitchFriction = 9f;

        /// <summary>Vitesse de rotation la plus grande après un lancer (degrés par seconde).</summary>
        private const float MaxSpin = 720f, MaxPitchSpin = 240f;

        /// <summary>Double toucher : deux appuis brefs à moins de 0,35 s et de 60 unités l'un de l'autre.</summary>
        private const float DoubleTapTime = 0.35f, TapTravel = 14f, TapDuration = 0.25f, DoubleTapDistance = 60f;

        /// <summary>Angle de l'aperçu, en degrés, entre -180 et 180 (0 = de face).</summary>
        public float Yaw { get; private set; }

        /// <summary>Élévation de la caméra autour du rider (degrés, positif : vue d'au-dessus).</summary>
        public float Pitch { get; private set; }

        /// <summary>Distance de la caméra, en part de la distance normale (moins de 1 : plus près).</summary>
        public float Zoom { get; private set; } = 1f;

        /// <summary>Vrai dès que le joueur a manipulé l'aperçu sur cette page : l'aide s'efface.</summary>
        public bool Used { get; private set; }

        /// <summary>Vrai dès que le joueur a manipulé un aperçu une fois (toutes pages) : l'aide de l'accueil ne revient plus.</summary>
        public bool EverUsed { get; private set; }

        private float _velocity, _pitchVelocity;
        private float _hint = 1f;
        private bool _returning;
        private float _pressTime, _travel;
        private float _lastTapTime = -10f;
        private Vector2 _lastTapPosition, _pressPosition;

        /// <summary>Remet le rider de face, sans élan (en quittant la page).</summary>
        public void Reset()
        {
            Yaw = 0f;
            Pitch = 0f;
            Zoom = 1f;
            _velocity = _pitchVelocity = 0f;
            _returning = false;
            Used = false;
            _hint = 1f;
        }

        /// <summary>
        /// Lit les doigts posés sur <paramref name="area"/> et fait bouger l'aperçu, puis dessine l'aide en bas de la zone
        /// si <paramref name="showHint"/>. À appeler après les boutons de l'écran : ils gardent la priorité sur le doigt.
        /// </summary>
        public void Update(UiCanvas ui, Rect area, bool showHint = true)
        {
            float dt = Mathf.Max(ui.DeltaTime, 1e-4f);
            var drag = ui.Drag("showcase_turntable", area);
            if (drag.Began)
            {
                _pressTime = ui.Time;
                _pressPosition = drag.Position;
                _travel = 0f;
                _velocity = _pitchVelocity = 0f;
                _returning = false;
            }
            if (drag.Active || drag.Ended) _travel += drag.Delta.magnitude;
            if (drag.Ended) DetectDoubleTap(ui);

            if (drag.Active && drag.Fingers >= 2)
            {
                // Pincement : les doigts qui s'écartent rapprochent la caméra.
                if (drag.Pinch > 0.01f && Mathf.Abs(drag.Pinch - 1f) > 1e-4f)
                {
                    Zoom = Mathf.Clamp(Zoom / drag.Pinch, MinZoom, MaxZoom);
                    MarkUsed();
                }
                _velocity = _pitchVelocity = 0f;
            }
            else if (drag.Active)
            {
                // Glisser vers la droite fait passer l'avant du rider vers la droite (angle décroissant dans Unity) ;
                // glisser vers le bas montre le rider d'au-dessus.
                float yawStep = -drag.Delta.x * DegreesPerUnit;
                float pitchStep = drag.Delta.y * PitchPerUnit;
                Yaw += yawStep;
                Pitch = Mathf.Clamp(Pitch + pitchStep, MinPitch, MaxPitch);
                _velocity = Mathf.Lerp(_velocity, Mathf.Clamp(yawStep / dt, -MaxSpin, MaxSpin), 0.5f);
                _pitchVelocity = Mathf.Lerp(_pitchVelocity, Mathf.Clamp(pitchStep / dt, -MaxPitchSpin, MaxPitchSpin), 0.5f);
                if (Mathf.Abs(yawStep) > 0.01f || Mathf.Abs(pitchStep) > 0.01f) MarkUsed();
            }
            else if (!drag.Ended)
            {
                if (_returning)
                {
                    // Retour de face après un double toucher.
                    float k = 1f - Mathf.Exp(-9f * dt);
                    Yaw = Mathf.Lerp(Yaw, 0f, k); // angle gardé entre -180 et 180 : le plus court chemin
                    Pitch = Mathf.Lerp(Pitch, 0f, k);
                    Zoom = Mathf.Lerp(Zoom, 1f, k);
                    if (Mathf.Abs(Yaw) < 0.2f && Mathf.Abs(Pitch) < 0.2f && Mathf.Abs(Zoom - 1f) < 0.002f)
                    {
                        Yaw = Pitch = 0f;
                        Zoom = 1f;
                        _returning = false;
                    }
                }
                else
                {
                    Yaw += _velocity * dt;
                    _velocity *= Mathf.Exp(-Friction * dt);
                    if (Mathf.Abs(_velocity) < 4f) _velocity = 0f;
                    Pitch = Mathf.Clamp(Pitch + _pitchVelocity * dt, MinPitch, MaxPitch);
                    _pitchVelocity *= Mathf.Exp(-PitchFriction * dt);
                    if (Mathf.Abs(_pitchVelocity) < 2f || Pitch <= MinPitch || Pitch >= MaxPitch) _pitchVelocity = 0f;
                }
            }

            // Molette (ordinateur) : vers le haut, la caméra se rapproche.
            if (Mathf.Abs(ui.Scroll) > 1e-3f && ui.InputEnabled && (!ui.HasHover || area.Contains(ui.Hover)))
            {
                Zoom = Mathf.Clamp(Zoom * Mathf.Pow(0.88f, ui.Scroll), MinZoom, MaxZoom);
                _returning = false;
                MarkUsed();
            }

            Yaw = Mathf.Repeat(Yaw + 180f, 360f) - 180f;

            _hint = Mathf.MoveTowards(_hint, Used ? 0f : 1f, dt / 0.4f);
            if (showHint && _hint > 0.01f) DrawHint(ui, area, _hint);
        }

        private void MarkUsed()
        {
            Used = true;
            EverUsed = true;
        }

        /// <summary>Un appui bref sans glisser est un toucher ; deux touchers rapprochés remettent l'aperçu de face.</summary>
        private void DetectDoubleTap(UiCanvas ui)
        {
            bool tap = _travel < TapTravel && ui.Time - _pressTime < TapDuration;
            if (!tap) return;
            Vector2 at = _pressPosition;
            if (ui.Time - _lastTapTime < DoubleTapTime && Vector2.Distance(at, _lastTapPosition) < DoubleTapDistance)
            {
                _returning = true;
                _velocity = _pitchVelocity = 0f;
                _lastTapTime = -10f;
                return;
            }
            _lastTapTime = ui.Time;
            _lastTapPosition = at;
        }

        private static void DrawHint(UiCanvas ui, Rect area, float alpha)
        {
            const float size = 30f, h = 64f;
            string text = "Glisse pour faire tourner · pince pour zoomer";
            float w = ui.TextWidth(text, size, UiFont.Bold) + h + 40f;
            if (w > area.width)
            {
                text = "Glisse pour faire tourner";
                w = Mathf.Min(area.width, ui.TextWidth(text, size, UiFont.Bold) + h + 40f);
            }
            var r = new Rect(area.center.x - w * 0.5f, area.yMax - h - 12f, w, h);
            ui.Fill(r, new Color(0.01f, 0.03f, 0.09f, 0.62f * alpha), h * 0.5f);
            // Petit va-et-vient de l'icône : montre le geste.
            float sway = Mathf.Sin(ui.Time * 3f) * 8f;
            UiKit.Icon(ui, new Rect(r.x + 20f + sway, r.y + 10f, h - 20f, h - 20f), "swipe", UiCanvas.WithAlpha(UiTheme.Sky, alpha));
            ui.Text(new Rect(r.x + h + 18f, r.y, w - h - 18f, h), text, size, UiCanvas.WithAlpha(Color.white, alpha), UiFont.Bold);
        }
    }
}
