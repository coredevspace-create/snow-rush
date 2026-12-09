using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Interface de course : pause, score, combo et record en haut à gauche ; distance, pièces et caméra en haut à
    /// droite, avec l'avancement vers l'arrivée (Descente) ou les vies et le niveau (Sans fin) ; vitesse en bas au
    /// centre ; bouton figure en bas à droite ; joystick sous le doigt qui dirige ; bannières de figures, de combo, de
    /// chute et de niveau ; compte à rebours ; menu pause.
    /// </summary>
    public sealed class HudScreen
    {
        private const float BannerLife = 1.9f;

        private int _trickSerial;
        private int _crashSerial;
        private float _trickTime = -100f;
        private float _crashTime = -100f;
        private TrickAward _trick;
        private string _trickTitle = string.Empty;
        private int _comboShown = 1;
        private float _comboPulseTime = -100f;
        private float _scoreShown;
        private int _levelShown;
        private float _levelTime = -100f;
        private float _lifeLostTime = -100f;

        private float _trickDownTime;
        private bool _trickBeganInAir;
        private float _pauseTime;
        private string _pauseStats;
        private int _pauseScore;
        private string _pauseDistance, _pauseRunTime;

        private static readonly string[] CameraNames = { "normale", "proche", "large" };

        /// <summary>Rappel des commandes pendant le compte à rebours.</summary>
        private static readonly string[,] ControlsHelp =
        {
            { "DIRIGER", "glisse le doigt à gauche ou à droite" },
            { "SAUTER", "glisse vite vers le haut, ou bouton SAUT" },
            { "FREINER", "glisse vers le bas et garde le doigt" },
            { "EN L'AIR", "glisse pour tourner ou flipper, tiens pour un grab" },
        };

        public void Reset(IGameSession s)
        {
            _trickSerial = s.TrickSerial;
            _crashSerial = s.CrashSerial;
            _trickTime = _crashTime = _comboPulseTime = _levelTime = _lifeLostTime = -100f;
            _comboShown = 1;
            _scoreShown = 0f;
            _levelShown = s.DifficultyLevel;
        }

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            float now = ui.Time;
            if (s.TrickSerial != _trickSerial)
            {
                _trickSerial = s.TrickSerial;
                _trick = s.LastTrick;
                _trickTitle = _trick.Name != null ? _trick.Name.ToUpperInvariant() : string.Empty;
                _trickTime = now;
            }
            if (s.CrashSerial != _crashSerial)
            {
                _crashSerial = s.CrashSerial;
                _crashTime = now;
                if (s.MaxLives > 0) _lifeLostTime = now;
            }
            int level = s.DifficultyLevel;
            if (level > _levelShown && s.Phase == SessionPhase.Running && _levelShown > 0)
            {
                _levelTime = now;
                UiCanvas.PlaySound(UiSound.SpeedUp); // avec la bannière « NIVEAU N »
            }
            _levelShown = level;
            var score = s.Score;
            if (score.Combo > _comboShown) _comboPulseTime = now;
            _comboShown = score.Combo;
            _scoreShown = Mathf.MoveTowards(_scoreShown, score.Score, Mathf.Max(60f, Mathf.Abs(score.Score - _scoreShown) * 6f) * ui.DeltaTime);

            bool paused = s.Paused;
            bool inputWas = ui.InputEnabled;
            if (paused) ui.InputEnabled = false;

            DrawSteerStick(ui, s);
            DrawTopLeft(ui, s);
            DrawTopRight(ui, s, fe);
            DrawSpeed(ui, s);
            DrawTrickButton(ui, s);
            DrawBanners(ui, s, now);
            if (s.Phase == SessionPhase.Countdown) DrawCountdown(ui, s);
            else if (s.PhaseTime < 0.9f) DrawGo(ui, s.PhaseTime);

            if (paused)
            {
                ui.InputEnabled = inputWas;
                DrawPause(ui, s);
            }
            else
            {
                _pauseTime = 0f;
                if (ui.BackPressed) s.SetPaused(true);
            }
        }

        // ------------------------------------------------------------------ Haut gauche : pause, score, combo, record

        private void DrawTopLeft(UiCanvas ui, IGameSession s)
        {
            var safe = ui.Safe;
            float x = safe.x + UiKit.Margin, y = safe.y + 28f;
            if (UiKit.IconButton(ui, "hud_pause", new Rect(x, y, 100f, 100f), "pause")) s.SetPaused(true);

            float sx = x + 128f;
            var score = s.Score;
            ui.Text(new Rect(sx, y - 6f, 300f, 40f), "SCORE", 30f, UiTheme.TextDim, UiFont.ExtraBold, UiAlign.Left, UiTextFx.Outline);
            if (score.ScoreMultiplier > 1.01f)
            {
                // Multiplicateur permanent (missions), à côté du libellé.
                float lw = ui.TextWidth("SCORE", 30f, UiFont.ExtraBold);
                UiKit.Tag(ui, new Vector2(sx + lw + 12f, y - 3f), UiFormat.Multiplier(score.ScoreMultiplier), UiTheme.Yellow, UiTheme.Ink, 22f);
            }
            string scoreText = UiFormat.Number(Mathf.RoundToInt(_scoreShown));
            ui.Text(new Rect(sx, y + 22f, 600f, 92f), scoreText, 84f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Outline);

            if (score.Combo > 1)
            {
                float w = ui.TextWidth(scoreText, 84f, UiFont.Black);
                float pulse = PopScale(ui.Time - _comboPulseTime);
                var badge = UiCanvas.Scale(new Rect(sx + w + 22f, y + 34f, 104f, 68f), pulse);
                ui.Fill(new Rect(badge.x, badge.y + 5f, badge.width, badge.height), UiTheme.YellowDark, 16f);
                ui.Fill(badge, UiTheme.Yellow, 16f);
                ui.Text(badge, UiFormat.Join("x", score.Combo), 50f, UiTheme.Ink, UiFont.Black, UiAlign.Center);
                float left = Mathf.Clamp01(score.ComboTimeLeft / Mathf.Max(0.1f, score.ComboWindow));
                UiKit.Bar(ui, new Rect(badge.x, badge.yMax + 10f, badge.width, 10f), left, UiTheme.Yellow);
            }

            int best = Mathf.Max(s.Profile.BestScoreFor(s.Map, s.Mode), 0);
            ui.Text(new Rect(sx, y + 112f, 600f, 40f), UiFormat.Join("RECORD : ", best), 30f, UiTheme.Gold, UiFont.ExtraBold,
                    UiAlign.Left, UiTextFx.Outline);
        }

        // ------------------------------------------------------------------ Haut droite : distance, pièces, caméra

        private void DrawTopRight(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            float h = 76f, y = safe.y + 28f;
            var cam = new Rect(safe.xMax - UiKit.Margin - 96f, y - 10f, 96f, 96f);
            if (UiKit.IconButton(ui, "hud_camera", cam, "videocam"))
            {
                var p = s.Profile;
                p.CameraView = (p.CameraView + 1) % 3;
                s.ApplySettings();
                s.SaveProfile();
                fe.Toast("Caméra " + CameraNames[p.CameraView]);
            }

            string dist = UiFormat.Distance(s.Distance);
            string coins = UiFormat.Number(s.Score.Coins);
            const float size = 44f;
            float wd = ui.TextWidth(dist, size, UiFont.Black);
            float wc = ui.TextWidth(coins, size, UiFont.Black);
            float icon = 46f, pad = 22f, gap = 10f;
            float width = pad + icon + gap + wd + 26f + 2f + 26f + icon + gap + wc + pad + 6f;
            var pill = new Rect(cam.x - 20f - width, y, width, h);
            ui.Fill(pill, new Color(0.02f, 0.05f, 0.12f, 0.72f), h * 0.5f);
            ui.Border(pill, UiTheme.Stroke, 2f, h * 0.5f);

            float x = pill.x + pad;
            UiKit.Icon(ui, new Rect(x, pill.center.y - icon * 0.5f, icon, icon), "place", UiTheme.Sky);
            x += icon + gap;
            ui.Text(new Rect(x, pill.y, wd + 10f, h), dist, size, Color.white, UiFont.Black);
            x += wd + 26f;
            ui.Fill(new Rect(x, pill.y + 16f, 2f, h - 32f), new Color(1f, 1f, 1f, 0.25f));
            x += 28f;
            ui.Image(new Rect(x - 4f, pill.center.y - icon * 0.6f, icon * 1.2f, icon * 1.2f), "coin", Color.white, UiFit.Contain);
            x += icon + gap;
            ui.Text(new Rect(x, pill.y, wc + 10f, h), coins, size, UiTheme.Gold, UiFont.Black);

            if (s.MaxLives > 0)
            {
                DrawEndlessStatus(ui, s, pill);
                return;
            }

            // Avancement vers l'arrivée, avec le temps de course.
            float t = Mathf.Clamp01(s.Distance / Mathf.Max(1f, s.FinishDistance));
            var bar = new Rect(pill.x + 18f, pill.yMax + 14f, pill.width - 36f, 12f);
            UiKit.Bar(ui, bar, t, UiTheme.Sky, new Color(0.02f, 0.05f, 0.12f, 0.6f));
            UiKit.Icon(ui, new Rect(bar.xMax - 2f, bar.center.y - 22f, 36f, 36f), "finish", Color.white);
            string time = UiFormat.Time(s.RunTime);
            ui.Text(new Rect(bar.x, bar.yMax + 4f, bar.width, 40f), time, 32f, Color.white, UiFont.ExtraBold, UiAlign.Right, UiTextFx.Outline);
            UiKit.Icon(ui, new Rect(bar.xMax - ui.TextWidth(time, 32f) - 42f, bar.yMax + 8f, 32f, 32f), "timer", Color.white);
        }

        /// <summary>Mode Sans fin, sous la distance et les pièces : niveau, vies (cœurs) et temps de course.</summary>
        private void DrawEndlessStatus(UiCanvas ui, IGameSession s, Rect pill)
        {
            float y = pill.yMax + 12f;
            const float heart = 46f, heartGap = 8f;
            int max = s.MaxLives, lives = Mathf.Clamp(s.Lives, 0, max);
            float x = pill.xMax - 14f - max * heart - (max - 1) * heartGap;
            for (int i = 0; i < max; i++)
            {
                var r = new Rect(x + i * (heart + heartGap), y, heart, heart);
                bool alive = i < lives;
                // Le cœur qui vient d'être perdu tremble et grossit un instant.
                float lostAge = ui.Time - _lifeLostTime;
                if (i == lives && lostAge >= 0f && lostAge < 0.6f)
                {
                    float k = 1f - lostAge / 0.6f;
                    r = UiCanvas.Scale(r, 1f + 0.5f * k);
                    r.x += Mathf.Sin(lostAge * 60f) * 6f * k;
                }
                UiKit.Icon(ui, new Rect(r.x + 2f, r.y + 3f, r.width, r.height), alive ? "favorite" : "heart_broken",
                           new Color(0f, 0.02f, 0.08f, 0.55f));
                UiKit.Icon(ui, r, alive ? "favorite" : "heart_broken", alive ? UiTheme.Red : new Color(1f, 1f, 1f, 0.35f));
            }

            string levelText = UiFormat.Join("NIVEAU ", Mathf.Max(1, s.DifficultyLevel));
            UiKit.Tag(ui, new Vector2(pill.x + 8f, y + 2f), levelText, UiTheme.Blue, Color.white, 28f);

            string time = UiFormat.Time(s.RunTime);
            float ty = y + heart + 6f;
            ui.Text(new Rect(pill.x, ty, pill.width - 14f, 40f), time, 32f, Color.white, UiFont.ExtraBold, UiAlign.Right, UiTextFx.Outline);
            UiKit.Icon(ui, new Rect(pill.xMax - 14f - ui.TextWidth(time, 32f) - 42f, ty + 4f, 32f, 32f), "timer", Color.white);
        }

        // ------------------------------------------------------------------ Bas : vitesse, bouton figure, joystick

        private static void DrawSpeed(UiCanvas ui, IGameSession s)
        {
            var safe = ui.Safe;
            string kmh = UiFormat.Number(Mathf.RoundToInt(s.SpeedKmh));
            const float big = 104f, small = 40f;
            float w1 = ui.TextWidth(kmh, big, UiFont.Black), w2 = ui.TextWidth("KM/H", small, UiFont.Black);
            float x = ui.W * 0.5f - (w1 + 14f + w2) * 0.5f;
            float y = safe.yMax - 150f;
            ui.Text(new Rect(x, y, w1 + 10f, 120f), kmh, big, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Outline);
            ui.Text(new Rect(x + w1 + 14f, y + 44f, w2 + 10f, 60f), "KM/H", small, UiTheme.Sky, UiFont.Black, UiAlign.Left, UiTextFx.Outline);
        }

        private void DrawTrickButton(UiCanvas ui, IGameSession s)
        {
            var safe = ui.Safe;
            const float d = 190f;
            var r = new Rect(safe.xMax - UiKit.Margin - 10f - d, safe.yMax - 40f - d, d, d);
            bool running = s.Phase == SessionPhase.Running && !s.Paused;
            var b = ui.Button("hud_trick", r, running, silent: true);
            bool air = s.Airborne;
            if (b.Down)
            {
                _trickDownTime = ui.Time;
                _trickBeganInAir = air;
            }
            // Au sol : un appui = un saut. En l'air : garder le doigt = grab (après un court délai si l'appui a lancé le saut).
            bool grab = b.Pressed && air && (_trickBeganInAir || ui.Time - _trickDownTime > 0.22f);
            if (running) s.TrickButton(b.Down && !air, grab);

            var face = b.Pressed ? UiCanvas.Scale(r, 0.94f) : r;
            ui.Fill(new Rect(face.x, face.y + 8f, face.width, face.height), new Color(0f, 0.01f, 0.05f, 0.3f), d * 0.5f);
            ui.Fill(face, grab ? UiTheme.Blue : new Color(0.03f, 0.08f, 0.18f, 0.72f), face.width * 0.5f);
            ui.Border(face, UiCanvas.WithAlpha(UiTheme.Sky, 0.85f), 6f, face.width * 0.5f);
            UiKit.Icon(ui, UiCanvas.Centered(face.center - new Vector2(0f, 16f), 100f, 100f), "snowboard", Color.white);
            ui.Text(new Rect(face.x, face.center.y + 30f, face.width, 50f), air ? "GRAB" : "SAUT", 34f, UiTheme.Sky, UiFont.Black,
                    UiAlign.Center);
        }

        private static void DrawSteerStick(UiCanvas ui, IGameSession s)
        {
            if (s.Paused || s.Phase != SessionPhase.Running) return;
            if (!s.TryGetSteerFinger(out var anchorPx, out var fingerPx)) return;
            Vector2 anchor = ui.FromScreen(anchorPx), finger = ui.FromScreen(fingerPx);
            float range = Mathf.Clamp(s.SteerRangePixels / ui.PixelsPerUnit, 110f, 220f);
            var ring = UiCanvas.Centered(anchor, range * 2f, range * 2f);
            ui.Fill(ring, new Color(0.02f, 0.06f, 0.15f, 0.22f), range);
            ui.Border(ring, new Color(1f, 1f, 1f, 0.45f), 5f, range);
            Vector2 d = finger - anchor;
            d.x = Mathf.Clamp(d.x, -range, range);
            d.y = Mathf.Clamp(d.y, -range * 0.6f, range * 0.6f);
            var knob = UiCanvas.Centered(anchor + d, 120f, 120f);
            ui.Fill(knob, new Color(1f, 1f, 1f, 0.55f), 60f);
            ui.Border(knob, new Color(1f, 1f, 1f, 0.9f), 4f, 60f);
        }

        // ------------------------------------------------------------------ Bannières

        private void DrawBanners(UiCanvas ui, IGameSession s, float now)
        {
            float age = now - _trickTime;
            if (age >= 0f && age < BannerLife)
            {
                float a = FadeAlpha(age, BannerLife);
                float pop = PopScale(age);
                float slide = (1f - Mathf.Clamp01(age / 0.18f)) * 120f;
                int trickPoints = _trick.Combo > 1 ? _trick.Points / _trick.Combo : _trick.Points;
                var right = UiCanvas.Scale(new Rect(ui.Safe.xMax - 40f - 640f + slide, ui.H * 0.27f, 640f, 150f), pop);
                UiKit.Banner(ui, right, "brush_dark", _trickTitle, UiFormat.Join("+", trickPoints), UiTheme.Yellow, 3f, a);

                string quality = null;
                Color qColor = Color.white;
                switch (_trick.Quality)
                {
                    case LandingQuality.Perfect: quality = "RÉCEPTION PARFAITE !"; qColor = UiTheme.Green; break;
                    case LandingQuality.Sloppy: quality = "RÉCEPTION RATÉE : COMBO PERDU"; qColor = UiTheme.Orange; break;
                }
                if (quality != null)
                    ui.Text(new Rect(right.x, right.yMax + 6f, right.width, 50f), quality, 38f, UiCanvas.WithAlpha(qColor, a), UiFont.Black,
                            UiAlign.Center, UiTextFx.Outline);

                if (_trick.Combo > 1)
                {
                    float comboAge = age - 0.12f;
                    if (comboAge > 0f)
                    {
                        float slideLeft = (1f - Mathf.Clamp01(comboAge / 0.18f)) * 120f;
                        var left = UiCanvas.Scale(new Rect(ui.Safe.x + 30f - slideLeft, ui.H * 0.36f, 580f, 140f), PopScale(comboAge));
                        UiKit.Banner(ui, left, "brush_blue", UiFormat.Join("COMBO X", _trick.Combo), UiFormat.Join("+", _trick.Points),
                                     Color.white, -3f, FadeAlpha(comboAge, BannerLife - 0.12f));
                    }
                }
            }

            float crashAge = now - _crashTime;
            if (crashAge >= 0f && crashAge < 1.6f)
            {
                var r = UiCanvas.Scale(UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.3f), 620f, 150f), PopScale(crashAge));
                UiKit.Banner(ui, r, "brush_red", "CHUTE !", CrashSubtitle(s), Color.white, -2f, FadeAlpha(crashAge, 1.6f));
            }

            // Mode Sans fin : nouveau niveau de difficulté (plus rapide, plus d'obstacles).
            float levelAge = now - _levelTime;
            if (levelAge >= 0f && levelAge < BannerLife && crashAge > 1.6f)
            {
                var r = UiCanvas.Scale(UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.2f), 600f, 140f), PopScale(levelAge));
                string sub = UiFormat.Join("JUSQU'À ", Mathf.RoundToInt(s.SpeedCapKmh), " KM/H");
                UiKit.Banner(ui, r, "brush_blue", UiFormat.Join("NIVEAU ", _levelShown), sub, Color.white, 2f, FadeAlpha(levelAge, BannerLife));
            }
        }

        /// <summary>Sous-titre de la bannière de chute : le combo perdu, ou les vies qui restent (mode Sans fin).</summary>
        private static string CrashSubtitle(IGameSession s)
        {
            if (s.MaxLives <= 0) return "COMBO PERDU";
            if (s.Lives <= 0) return "FIN DE PARTIE";
            return s.Lives == 1 ? "DERNIÈRE VIE !" : UiFormat.Join("ENCORE ", s.Lives, " VIES");
        }

        // ------------------------------------------------------------------ Départ

        private static void DrawCountdown(UiCanvas ui, IGameSession s)
        {
            float left = Mathf.Max(0f, s.CountdownLeft);
            int n = Mathf.Max(1, Mathf.CeilToInt(left));
            float frac = n - left; // 0 → 1 pendant chaque seconde
            float scale = 1.35f - 0.35f * Mathf.Clamp01(frac * 5f);
            float a = 1f - Mathf.Clamp01((frac - 0.7f) / 0.3f);
            var r = UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.38f), 400f, 340f);
            ui.Text(r, UiFormat.Number(n), 300f * scale, UiCanvas.WithAlpha(Color.white, a), UiFont.Black, UiAlign.Center, UiTextFx.Outline);

            // Piste au départ : niveau (pastille de couleur) et nom, comme le panneau en haut d'une piste.
            var map = MapCatalog.Get(s.Map);
            if (map.Level != PisteLevel.None)
            {
                const float tagSize = 30f, nameSize = 46f;
                float lw = UiKit.LevelTagWidth(ui, map.Level, tagSize);
                float nw = ui.TextWidth(map.Name, nameSize, UiFont.Black);
                float x = ui.W * 0.5f - (lw + 20f + nw) * 0.5f, y = ui.Safe.y + 120f;
                var plate = new Rect(x - 28f, y - 16f, lw + 20f + nw + 56f, tagSize * 1.5f + 32f);
                UiKit.Panel(ui, plate, plate.height * 0.5f);
                UiKit.LevelTag(ui, new Vector2(x, y), map.Level, tagSize);
                ui.Text(new Rect(x + lw + 20f, y - 10f, nw + 10f, tagSize * 1.5f + 20f), map.Name, nameSize, Color.white, UiFont.Black);
            }

            // Rappel des commandes pendant l'attente (pas pour rejouer : départ court, on les connaît déjà).
            if (s.CountdownDuration < 2f) return;
            float w = 1060f, h = 236f;
            var panel = new Rect(ui.W * 0.5f - w * 0.5f, ui.Safe.yMax - 210f - h, w, h);
            UiKit.Panel(ui, panel, 28f);
            for (int i = 0; i < ControlsHelp.GetLength(0); i++)
            {
                float y = panel.y + 18f + i * 50f;
                ui.Text(new Rect(panel.x + 36f, y, 220f, 50f), ControlsHelp[i, 0], 34f, UiTheme.Yellow, UiFont.Black);
                ui.Text(new Rect(panel.x + 250f, y, w - 280f, 50f), ControlsHelp[i, 1], 34f, Color.white, UiFont.SemiBold);
            }
        }

        private static void DrawGo(UiCanvas ui, float age)
        {
            float a = 1f - Mathf.Clamp01((age - 0.5f) / 0.4f);
            float scale = PopScale(age) * (1f + age * 0.3f);
            var r = UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.38f), 700f, 340f);
            ui.Text(r, "GO !", 260f * scale, UiCanvas.WithAlpha(UiTheme.Yellow, a), UiFont.Black, UiAlign.Center, UiTextFx.Outline);
        }

        // ------------------------------------------------------------------ Pause

        private void DrawPause(UiCanvas ui, IGameSession s)
        {
            _pauseTime += ui.DeltaTime;
            float appear = Mathf.Clamp01(_pauseTime / 0.15f);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), UiCanvas.WithAlpha(UiTheme.Dim, appear * 1.15f));

            var panel = UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.5f), 760f, 760f);
            UiKit.Panel(ui, panel, 40f, UiTheme.PanelSolid);
            ui.Text(new Rect(panel.x, panel.y + 30f, panel.width, 120f), "PAUSE", 110f, Color.white, UiFont.Black, UiAlign.Center);
            ui.Text(new Rect(panel.x, panel.y + 150f, panel.width, 50f), PauseStats(s), 36f, UiTheme.TextDim, UiFont.Bold, UiAlign.Center);

            float bw = 560f, bh = 112f, x = panel.center.x - bw * 0.5f, y = panel.y + 236f;
            if (UiKit.Button(ui, "pause_resume", new Rect(x, y, bw, bh), "REPRENDRE", "play", UiButtonStyle.Primary) || ui.BackPressed)
                s.SetPaused(false);
            if (UiKit.Button(ui, "pause_restart", new Rect(x, y + 140f, bw, bh), "RECOMMENCER", "restart"))
                s.StartRun();
            if (UiKit.Button(ui, "pause_menu", new Rect(x, y + 280f, bw, bh), "MENU", "home", UiButtonStyle.Dark))
                s.ReturnToMenu();
            ui.Text(new Rect(panel.x, panel.yMax - 76f, panel.width, 44f), "Les pièces ramassées sont gardées si tu quittes.", 28f,
                    UiTheme.TextDim, UiFont.SemiBold, UiAlign.Center);
        }

        /// <summary>« 12 450 pts · 850 m · 1:42,3 », refait seulement quand une des valeurs change.</summary>
        private string PauseStats(IGameSession s)
        {
            int score = s.Score.Score;
            string distance = UiFormat.Distance(s.Distance), time = UiFormat.Time(s.RunTime);
            if (_pauseStats == null || score != _pauseScore || distance != _pauseDistance || time != _pauseRunTime)
            {
                _pauseStats = UiFormat.Number(score) + " pts  ·  " + distance + "  ·  " + time;
                _pauseScore = score;
                _pauseDistance = distance;
                _pauseRunTime = time;
            }
            return _pauseStats;
        }

        // ------------------------------------------------------------------ Animations

        /// <summary>Grossit puis se pose : 0,6 → 1,1 → 1 en un quart de seconde.</summary>
        public static float PopScale(float age)
        {
            if (age < 0f) return 0.6f;
            if (age < 0.12f) return Mathf.Lerp(0.6f, 1.1f, age / 0.12f);
            if (age < 0.24f) return Mathf.Lerp(1.1f, 1f, (age - 0.12f) / 0.12f);
            return 1f;
        }

        public static float FadeAlpha(float age, float life)
        {
            if (age < 0f || age > life) return 0f;
            return Mathf.Clamp01(age / 0.08f) * Mathf.Clamp01((life - age) / 0.3f);
        }
    }
}
