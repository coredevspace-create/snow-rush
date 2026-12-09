using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Rideau de passage d'un écran à l'autre, aux couleurs du jeu : une large bande bleu nuit inclinée avec des lignes de
    /// vitesse, précédée de bandes bleue et jaunes et suivie de deux liserés glace, logo au centre. Elle balaie l'écran :
    /// l'ancien écran s'en va sous la bande (sortie), le nouveau apparaît derrière elle (entrée).
    /// Entre deux pages du menu, la bande accélère, couvre l'écran (la page change à cette image, voir
    /// <see cref="Update"/>) et ressort en freinant : 0,28 s en tout. Au départ d'une course ou au retour au menu, elle
    /// part de l'écran déjà couvert (elle cache la coupe de caméra), laisse voir le logo un instant puis s'en va.
    /// </summary>
    public sealed class ScreenWipe
    {
        /// <summary>Entre deux pages : arrivée de la bande jusqu'à couvrir l'écran, puis sortie.</summary>
        public const float CoverTime = 0.13f, RevealTime = 0.15f;
        /// <summary>Depuis l'écran couvert : logo visible, puis départ en douceur.</summary>
        private const float HoldTime = 0.06f, SlowRevealTime = 0.3f;
        /// <summary>Inclinaison de la bande (degrés).</summary>
        private const float Tilt = -12f;

        private static readonly Color Band = new Color(0.045f, 0.09f, 0.2f);
        private static readonly Color Lines = new Color(0.16f, 0.32f, 0.62f, 0.55f);

        private float _time = -1f;
        private float _cover, _hold, _reveal;
        private bool _smooth;
        private float _dir = 1f;
        private bool _covered;

        /// <summary>Passage en cours : l'interface ne réagit pas aux doigts pendant ce temps (pas de double toucher).</summary>
        public bool Active => _time >= 0f;

        /// <summary>La bande arrive (l'écran n'a pas encore changé).</summary>
        public bool Covering => _time >= 0f && !_covered;

        /// <summary>
        /// Lance le rideau. <paramref name="forward"/> : la bande va de droite à gauche (on avance dans les menus), sinon de
        /// gauche à droite (retour). <paramref name="fromCovered"/> : la bande part de l'écran déjà couvert (l'écran a déjà
        /// changé : début de course, retour au menu) et ne fait que repartir.
        /// </summary>
        public void Start(bool forward, bool fromCovered)
        {
            _dir = forward ? 1f : -1f;
            _covered = fromCovered;
            _time = 0f;
            _cover = fromCovered ? 0f : CoverTime;
            _hold = fromCovered ? HoldTime : 0f;
            _reveal = fromCovered ? SlowRevealTime : RevealTime;
            _smooth = fromCovered;
            UiCanvas.PlaySound(UiSound.Swipe, forward ? 1f : 0.92f);
        }

        public void Stop() => _time = -1f;

        /// <summary>Avance le rideau ; vrai à l'image où il couvre l'écran (le moment de changer d'écran).</summary>
        public bool Update(float dt)
        {
            if (_time < 0f) return false;
            _time += dt;
            bool cover = !_covered && _time >= _cover;
            if (cover) _covered = true;
            if (_time >= _cover + _hold + _reveal) _time = -1f;
            return cover;
        }

        public void Draw(UiCanvas ui)
        {
            if (_time < 0f) return;
            // Position : -1 hors de l'écran du côté d'où elle vient, 0 couvre l'écran, 1 sortie de l'autre côté.
            float p;
            if (_time < _cover)
            {
                float u = _time / _cover;
                p = -1f + u * u; // elle accélère : l'ancien écran part vite
            }
            else
            {
                float u = Mathf.Clamp01((_time - _cover - _hold) / _reveal);
                p = _smooth ? u * u * (3f - 2f * u) : 1f - (1f - u) * (1f - u); // elle freine en sortant
            }
            // Assez large pour couvrir l'écran une fois inclinée, et assez loin pour en sortir entièrement (bandes comprises).
            float bandW = ui.W + 420f, bandH = ui.H * 1.7f;
            float travel = ui.W * 0.5f + bandW * 0.52f + 300f;
            var center = new Vector2(ui.W * 0.5f - _dir * p * travel, ui.H * 0.5f);

            ui.PushRotation(Tilt, center);
            var body = UiCanvas.Centered(center, bandW, bandH);
            float front = _dir > 0f ? body.x : body.xMax, back = _dir > 0f ? body.xMax : body.x;
            // Devant (dans le sens du mouvement) : bande bleue, puis jaune, puis un fil jaune.
            Stripe(ui, front, 0f, 90f, bandH, center.y, UiTheme.BlueDark);
            Stripe(ui, front, 104f, 36f, bandH, center.y, UiTheme.Yellow);
            Stripe(ui, front, 158f, 10f, bandH, center.y, UiTheme.Yellow);
            // Derrière : deux liserés glace.
            Stripe(ui, back, -14f, 20f, bandH, center.y, UiTheme.Ice);
            Stripe(ui, back, -52f, 7f, bandH, center.y, UiTheme.Ice);
            ui.Fill(body, Band);
            // Lignes de vitesse dans la bande.
            for (int i = 0; i < SpeedLines.Length; i++)
            {
                float x = center.x + SpeedLines[i] * bandW;
                ui.Fill(new Rect(x, body.y, LineWidths[i], bandH), Lines);
            }
            ui.PopRotation();

            ui.Image(UiCanvas.Centered(center, 560f, 344f), "logo", Color.white, UiFit.Contain);
        }

        private static readonly float[] SpeedLines = { -0.4f, -0.33f, -0.12f, 0.17f, 0.3f, 0.41f };
        private static readonly float[] LineWidths = { 10f, 4f, 6f, 4f, 12f, 5f };

        /// <summary>
        /// Bande verticale hors du corps : à <paramref name="gap"/> en avant du bord <paramref name="edge"/> si
        /// <paramref name="gap"/> ≥ 0 (côté où va la bande), en arrière sinon.
        /// </summary>
        private void Stripe(UiCanvas ui, float edge, float gap, float width, float height, float cy, Color color)
        {
            // En avant = vers la gauche quand la bande va vers la gauche (_dir > 0).
            float outward = gap >= 0f ? -_dir : _dir;
            float near = edge + outward * Mathf.Abs(gap);
            float x = outward < 0f ? near - width : near;
            ui.Fill(new Rect(x, cy - height * 0.5f, width, height), color);
        }
    }
}
