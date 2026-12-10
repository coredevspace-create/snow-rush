using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Écran de fin de partie : score (compteur animé), nouveau record, statistiques (temps et pièces de la Descente,
    /// distance et points de distance du mode Sans fin), expérience gagnée avec la barre de niveau, récompenses (pièces,
    /// gemmes, flocons, missions, succès) et les boutons MENU et REJOUER.
    /// Le « jus » : le score défile avec des tics, un nouveau record tombe comme un tampon (tremblement, confettis,
    /// fanfare), un record manqué de peu dit « PRESQUE ! », une montée de niveau fait éclater le badge et annonce ce qui
    /// se débloque. Rien de tout cela ne bloque REJOUER.
    /// </summary>
    public sealed class ResultsScreen
    {
        /// <summary>Le rider freine après la ligne : l'écran apparaît un peu après l'arrivée.</summary>
        private const float RevealDelay = 1.1f;
        /// <summary>Le score a fini de défiler : moment du record (ou du « presque »).</summary>
        private const float RecordAt = 1.25f;
        /// <summary>Durée du tampon NOUVEAU RECORD (et de celui de la montée de niveau) au centre de son panneau.</summary>
        private const float StampTime = 1.5f;
        /// <summary>Étoiles de la Descente : la première tombe à ce moment, les suivantes à intervalle régulier.</summary>
        private const float StarsAt = 0.4f, StarStep = 0.3f;
        private const float StarSlotW = 130f, StarGap = 10f, StarSize = 80f;

        private readonly UiParticles _particles = new UiParticles(200);
        private int _ticks;
        /// <summary>Étoiles déjà apparues (son et éclats une seule fois).</summary>
        private int _starsShown;
        private bool _checked, _recordFx, _almostFx, _levelFx;
        private float _levelTime;
        private string _recordValue, _almostText, _unlockText;

        public void Reset()
        {
            _particles.Clear();
            _ticks = 0;
            _starsShown = 0;
            _checked = _recordFx = _almostFx = _levelFx = false;
            _levelTime = 0f;
            _recordValue = _almostText = _unlockText = null;
        }

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            float t = s.PhaseTime;
            var report = s.LastReport;
            bool endless = report.Mode == GameMode.Endless;
            if (t < RevealDelay)
            {
                DrawArrival(ui, t, endless);
                return;
            }
            float age = t - RevealDelay;
            float appear = Ease(Mathf.Clamp01(age / 0.35f));
            var rewards = s.LastRewards ?? new RunRewards();
            var profile = s.Profile;
            var safe = ui.Safe;
            _particles.Update(ui.DeltaTime);
            bool record = endless ? rewards.NewBestScore || rewards.NewBestDistance : rewards.NewBestScore || rewards.NewBestTime;
            if (!_checked)
            {
                _checked = true;
                Prepare(report, rewards, profile, record);
            }

            // Le score défile : petits tics de plus en plus aigus.
            if (age < 1.2f && report.Score > 0)
            {
                int due = Mathf.Min(14, (int)(age / 0.085f));
                if (due > _ticks)
                {
                    _ticks = due;
                    UiCanvas.PlaySound(UiSound.Tick, 1f + 0.035f * due);
                }
            }

            // Fond de l'arrivée (arche, chalet), en fondu sur la vue de la course, assombri pour la lecture.
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_results", UiCanvas.WithAlpha(Color.white, appear), UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.01f, 0.03f, 0.08f, 0.42f * appear));
            UiKit.EdgeShade(ui, new Rect(0f, 0f, ui.W, 260f), false, new Color(0.02f, 0.05f, 0.13f, 0f));

            ui.Image(new Rect(safe.x + 26f, safe.y + 8f, 300f, 184f), "logo", UiCanvas.WithAlpha(Color.white, appear), UiFit.Contain);
            fe.HandleTopBar(UiKit.TopBar(ui, profile, false), s);

            string title = endless ? UiFormat.Concat("SANS FIN : ", UiFormat.Upper(UiFormat.Distance(report.Distance)))
                : report.Finished ? "COURSE TERMINÉE !" : "PARTIE TERMINÉE !";
            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1780f);
            float gap = 30f;
            float leftW = total * 0.54f, rightW = total - leftW - gap;
            float x0 = ui.W * 0.5f - total * 0.5f;
            if (endless)
                ui.Text(new Rect(0f, safe.y + 96f - 30f * (1f - appear), ui.W, 120f), title,
                        100f, UiCanvas.WithAlpha(Color.white, appear), UiFont.Black, UiAlign.Center, UiTextFx.Outline);
            else
            {
                // Descente : le titre entre le logo et les trois étoiles de la piste, qui tombent une à une sous la barre des monnaies.
                float starsW = 3f * StarSlotW + 2f * StarGap, starsX = x0 + total - starsW;
                float tx = safe.x + 340f;
                UiKit.FitText(ui, new Rect(tx, safe.y + 96f - 30f * (1f - appear), starsX - 30f - tx, 120f), title, 100f,
                              UiCanvas.WithAlpha(Color.white, appear), UiFont.Black, UiAlign.Center, UiTextFx.Outline);
                DrawStars(ui, new Vector2(starsX, safe.y + 100f), rewards, age, appear);
            }
            float y0 = safe.y + 222f, h = 640f;
            // Le tampon du record fait trembler les panneaux.
            var shake = Vector2.zero;
            if (record && age >= RecordAt && age < RecordAt + 0.6f)
            {
                float st = age - RecordAt, amp = 16f * Mathf.Exp(-st * 7f);
                shake = new Vector2(Mathf.Sin(st * 73f) * amp, Mathf.Cos(st * 61f) * amp * 0.6f);
            }
            var left = new Rect(x0 - 60f * (1f - appear) + shake.x, y0 + shake.y, leftW, h);
            var right = new Rect(x0 + leftW + gap + 60f * (1f - appear) + shake.x, y0 + shake.y, rightW, h);
            DrawScorePanel(ui, left, report, rewards, profile, age);
            DrawRewardsPanel(ui, right, profile, rewards, age, record);
            // Les particules passent derrière les tampons : les confettis jaillissent de derrière, le texte reste lisible.
            _particles.Draw(ui);

            if (record && age >= RecordAt)
            {
                if (!_recordFx)
                {
                    _recordFx = true;
                    UiCanvas.PlaySound(UiSound.Record);
                    var at = new Vector2(left.center.x, left.y + 260f);
                    _particles.Burst(at, 90, UiParticleShape.Confetti, 1350f, 130f);
                    _particles.Burst(at, 22, UiParticleShape.Sparkle, 750f, 360f, null, 100f, 1.1f);
                }
                if (age < RecordAt + StampTime)
                    Stamp(ui, new Vector2(left.center.x, left.y + 260f), left.width - 60f, "brush_yellow", "NOUVEAU RECORD !", _recordValue,
                          UiTheme.Ink, age - RecordAt);
            }
            else if (_almostText != null && age >= RecordAt && !_almostFx)
            {
                _almostFx = true;
                UiCanvas.PlaySound(UiSound.Almost);
            }
            if (_levelFx && age < _levelTime + StampTime)
                Stamp(ui, new Vector2(right.center.x, right.y + 400f), right.width - 40f, "brush_blue",
                      UiFormat.Join("NIVEAU ", rewards.LevelAfter, " !"), _unlockText != null ? "Nouveaux objets en boutique" : null,
                      UiTheme.Yellow, age - _levelTime);

            // REJOUER : le plus gros bouton de l'écran, un seul geste pour repartir (départ court : en course en 1 s).
            float by = Mathf.Min(safe.yMax - 168f, y0 + h + 18f);
            float menuW = 330f, replayW = 640f, replayH = 148f, pairGap = 26f;
            float bx = ui.W * 0.5f - (menuW + pairGap + replayW) * 0.5f;
            if (UiKit.Button(ui, "results_menu", new Rect(bx, by + 18f, menuW, 112f), "MENU", "home", UiButtonStyle.Dark)
                || ui.BackPressed)
                s.ReturnToMenu();
            float pulse = 1f + 0.03f * Mathf.Sin(ui.Time * 4.5f) * Mathf.Clamp01(age - 0.6f);
            var replay = UiCanvas.Scale(new Rect(bx + menuW + pairGap, by, replayW, replayH), pulse * (0.9f + 0.1f * appear));
            if (UiKit.Button(ui, "results_replay", replay, "REJOUER", "replay", UiButtonStyle.Primary, true, 86f))
                s.StartRun();
        }

        /// <summary>
        /// Les trois étoiles de la piste (arrivée, chrono, sans chute) : les places vides d'abord, puis chaque étoile gagnée
        /// tombe en tournant avec un son qui monte ; « NOUVELLE » sur celles gagnées pour la première fois.
        /// </summary>
        private void DrawStars(UiCanvas ui, Vector2 topLeft, RunRewards rewards, float age, float appear)
        {
            for (int i = 0; i < PisteStars.Bits.Length; i++)
            {
                int bit = PisteStars.Bits[i];
                bool earned = (rewards.Stars & bit) != 0;
                var slot = new Rect(topLeft.x + i * (StarSlotW + StarGap), topLeft.y, StarSlotW, 116f);
                var center = new Vector2(slot.center.x, slot.y + StarSize * 0.5f);
                // Place vide : étoile sombre.
                UiKit.Icon(ui, UiCanvas.Centered(center + new Vector2(0f, 4f), StarSize + 8f, StarSize + 8f), "star",
                           new Color(0.01f, 0.03f, 0.09f, 0.55f * appear));
                UiKit.Icon(ui, UiCanvas.Centered(center, StarSize, StarSize), "star", new Color(1f, 1f, 1f, 0.16f * appear));
                float at = StarsAt + i * StarStep, t = age - at;
                bool shown = earned && t >= 0f;
                if (shown)
                {
                    if (_starsShown <= i)
                    {
                        _starsShown = i + 1;
                        UiCanvas.PlaySound(UiSound.Reward, 1f + 0.14f * i);
                        _particles.Burst(center, 16, UiParticleShape.Sparkle, 560f, 360f, null, 56f, 0.8f);
                    }
                    float scale = t < 0.16f ? Mathf.Lerp(2.2f, 0.88f, Ease(t / 0.16f))
                        : t < 0.3f ? Mathf.Lerp(0.88f, 1f, (t - 0.16f) / 0.14f) : 1f;
                    float spin = Mathf.Lerp(-70f, 0f, Ease(Mathf.Clamp01(t / 0.3f)));
                    float shine = 0.5f + 0.5f * Mathf.Sin(ui.Time * 2.4f + i);
                    ui.Image(UiCanvas.Centered(center, 170f, 170f), "glow", new Color(1f, 0.82f, 0.3f, (0.3f + 0.2f * shine) * Mathf.Clamp01(t / 0.2f)),
                             UiFit.Stretch);
                    ui.PushRotation(spin, center);
                    UiKit.Icon(ui, UiCanvas.Centered(center, StarSize * scale, StarSize * scale), "star", UiTheme.Gold);
                    ui.PopRotation();
                    if ((rewards.NewStars & bit) != 0 && t > 0.3f)
                    {
                        // Gagnée pour la première fois : petite pastille penchée, collée en bas à droite de l'étoile.
                        const string fresh = "NOUVELLE";
                        var tag = new Vector2(center.x + 2f, center.y + 10f);
                        ui.PushRotation(-8f, tag + new Vector2(40f, 12f));
                        UiKit.Tag(ui, tag, fresh, UiTheme.Red, Color.white, 16f * HudScreen.PopScale(t - 0.3f));
                        ui.PopRotation();
                    }
                }
                UiKit.FitText(ui, new Rect(slot.x, slot.y + StarSize + 4f, slot.width, 32f), PisteStars.Name(bit), 25f,
                              UiCanvas.WithAlpha(shown ? Color.white : UiTheme.TextDim, appear), UiFont.Black, UiAlign.Center, UiTextFx.Shadow);
            }
        }

        /// <summary>
        /// Ce que l'écran annoncera, calculé une fois : valeur du record, « presque » (à moins de 20 % du record, sans
        /// l'avoir battu), objets que la montée de niveau débloque en boutique.
        /// </summary>
        private void Prepare(in RunReport report, RunRewards rewards, PlayerProfile profile, bool record)
        {
            bool endless = report.Mode == GameMode.Endless;
            if (record)
                _recordValue = rewards.NewBestScore ? UiFormat.Join(null, report.Score, " POINTS")
                    : endless ? UiFormat.Distance(report.Distance) : "TEMPS " + UiFormat.Time(report.Time);
            else if (endless)
            {
                float best = profile.BestDistanceFor(report.Map);
                if (best > 0f && report.Distance >= best * 0.8f && report.Distance < best)
                    _almostText = "à " + UiFormat.Distance(best - report.Distance) + " du record";
            }
            else
            {
                int best = profile.BestScoreFor(report.Map, report.Mode);
                if (best > 0 && report.Score >= best * 0.8f && report.Score < best)
                    _almostText = "à " + UiFormat.Number(best - report.Score) + " pts du record";
            }

            if (!rewards.LevelUp) return;
            var names = new System.Text.StringBuilder();
            int count = 0;
            foreach (var item in Shop.All)
            {
                if (item.UnlockLevel <= rewards.LevelBefore || item.UnlockLevel > rewards.LevelAfter || profile.Owns(item)) continue;
                if (count < 3) names.Append(count == 0 ? "" : ", ").Append(item.Kind == ShopItemKind.Accessory ? item.Name : item.KindName + " " + item.Name);
                count++;
            }
            if (count > 3) names.Append("…");
            if (count > 0) _unlockText = "Niveau " + rewards.LevelAfter + " : " + names;
        }

        /// <summary>
        /// Tampon au centre d'un panneau : tombe de haut (grand puis à sa taille), rebondit un peu, puis s'efface.
        /// <paramref name="t"/> : temps depuis son arrivée.
        /// </summary>
        private static void Stamp(UiCanvas ui, Vector2 center, float maxWidth, string brush, string title, string value, Color valueColor,
                                  float t)
        {
            float scale = t < 0.22f ? Mathf.Lerp(2.6f, 1f, Ease(t / 0.22f)) : 1f + 0.05f * Mathf.Exp(-(t - 0.22f) * 7f) * Mathf.Sin((t - 0.22f) * 38f);
            // Il s'en va en rapetissant pendant qu'il s'efface.
            float leave = Mathf.Clamp01((t - (StampTime - 0.3f)) / 0.3f);
            float alpha = Mathf.Clamp01(t / 0.08f) * (1f - leave);
            scale *= 1f - 0.2f * leave;
            float w = Mathf.Min(860f, maxWidth), hgt = value != null ? 210f : 170f;
            UiKit.Banner(ui, UiCanvas.Scale(UiCanvas.Centered(center, w, hgt), scale), brush, title, value, valueColor, -5f, alpha);
        }

        /// <summary>Bannière avant les résultats : « ARRIVÉE ! » (Descente) ou « FIN DE PARTIE » (Sans fin, plus de vies).</summary>
        private static void DrawArrival(UiCanvas ui, float t, bool endless)
        {
            float a = Mathf.Clamp01(t / 0.15f) * (1f - Mathf.Clamp01((t - 0.85f) / 0.25f));
            var r = UiCanvas.Scale(UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.34f), 760f, 190f), HudScreen.PopScale(t));
            if (endless) UiKit.Banner(ui, r, "brush_red", "FIN DE PARTIE", null, Color.white, -3f, a);
            else UiKit.Banner(ui, r, "brush_yellow", "ARRIVÉE !", null, Color.white, -3f, a);
        }

        private void DrawScorePanel(UiCanvas ui, Rect r, RunReport report, RunRewards rewards, PlayerProfile profile, float age)
        {
            UiKit.Panel(ui, r, 34f);
            float x = r.x + 40f, w = r.width - 80f;
            ui.Text(new Rect(x, r.y + 18f, w, 44f), "SCORE", 36f, UiTheme.TextDim, UiFont.Black);
            int shown = Mathf.RoundToInt(report.Score * Ease(Mathf.Clamp01(age / 1.2f)));
            string scoreText = UiFormat.Number(shown);
            ui.Text(new Rect(x, r.y + 46f, w, 130f), scoreText, 124f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Shadow);

            float sw = ui.TextWidth(UiFormat.Number(report.Score), 124f, UiFont.Black);
            var ribbonRect = new Rect(x + sw + 34f, r.y + 62f, Mathf.Min(420f, r.xMax - 30f - (x + sw + 34f)), 96f);
            // Le tampon du record se pose ensuite à côté du score, en ruban.
            float ribbonAt = RecordAt + StampTime - 0.15f;
            if (rewards.NewBestScore && age > ribbonAt)
                UiKit.Banner(ui, UiCanvas.Scale(ribbonRect, HudScreen.PopScale(age - ribbonAt)), "brush_yellow", "NOUVEAU RECORD !", null,
                             Color.white, -4f);
            else if (_almostText != null && age > RecordAt)
            {
                // Record manqué de peu : on encourage, avec ce qu'il manquait.
                var almost = new Rect(ribbonRect.x, ribbonRect.y - 6f, ribbonRect.width, 108f);
                UiKit.Banner(ui, UiCanvas.Scale(almost, HudScreen.PopScale(age - RecordAt)), "brush_blue", "PRESQUE !", _almostText,
                             UiTheme.Yellow, -4f);
            }
            float tagX = x;
            if (report.MaxCombo > 1)
                tagX += UiKit.Tag(ui, new Vector2(tagX, r.y + 176f), UiFormat.Join("x", report.MaxCombo, " COMBO MAX"), UiTheme.Blue, Color.white, 30f) + 24f;
            if (report.TimeBonus > 0)
                tagX += UiKit.Tag(ui, new Vector2(tagX, r.y + 176f), UiFormat.Join("BONUS TEMPS +", report.TimeBonus), UiTheme.PanelLight,
                                  UiTheme.Yellow, 30f) + 24f;
            if (report.ScoreMultiplier > 1.01f)
            {
                // Multiplicateur permanent des missions (s'il y a la place sur la ligne).
                string mult = UiFormat.Concat("SCORE ", UiFormat.Multiplier(report.ScoreMultiplier));
                if (tagX + ui.TextWidth(mult, 30f, UiFont.Black) + 33f <= r.xMax - 40f)
                    UiKit.Tag(ui, new Vector2(tagX, r.y + 176f), mult, UiTheme.Yellow, UiTheme.Ink, 30f);
            }

            float rowH = 56f, rowGap = 8f, y = r.y + 240f;
            string bestTrick = string.IsNullOrEmpty(report.BestTrickName)
                ? "--"
                : UiFormat.Concat(UiFormat.Concat(report.BestTrickName, "  +"), UiFormat.Number(report.BestTrickPoints));
            bool endless = report.Mode == GameMode.Endless;
            Row(ui, new Rect(x, y, w, rowH), "flag", "Distance parcourue", UiFormat.Distance(report.Distance), UiTheme.Sky,
                endless && rewards.NewBestDistance ? "RECORD" : null);
            if (endless)
                Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "trending", "Points de distance",
                    UiFormat.Join("+", report.DistancePoints), UiTheme.Sky, null);
            else
                Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "timer", "Temps", UiFormat.Time(report.Finished ? report.Time : 0f),
                    UiTheme.Sky, rewards.NewBestTime ? "RECORD" : null);
            string coinText = report.CoinsTotal > 0
                ? UiFormat.Concat(UiFormat.Concat(UiFormat.Number(report.Coins), " / "), UiFormat.Number(report.CoinsTotal))
                : UiFormat.Number(report.Coins);
            Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "coin", "Pièces collectées", coinText, UiTheme.Gold, null);
            Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "fire", "Meilleur combo", UiFormat.Join("x", Mathf.Max(1, report.MaxCombo)),
                UiTheme.Orange, null);
            Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "star", "Meilleure figure", bestTrick, UiTheme.Yellow, null);
            Row(ui, new Rect(x, y + rowH + rowGap, w, rowH), "trophy", UiFormat.Concat("Record personnel · ", MapCatalog.Get(report.Map).Name),
                UiFormat.Number(profile.BestScoreFor(report.Map, report.Mode)), UiTheme.Green, null);
        }

        private static void Row(UiCanvas ui, Rect r, string icon, string label, string value, Color color, string note)
            => UiKit.StatRow(ui, r, icon, label, value, color, note);

        private void DrawRewardsPanel(UiCanvas ui, Rect r, PlayerProfile profile, RunRewards rewards, float age, bool record)
        {
            UiKit.Panel(ui, r, 34f);
            float x = r.x + 40f, w = r.width - 80f;

            // Expérience : la barre se remplit depuis l'XP d'avant la course.
            ui.Text(new Rect(x, r.y + 18f, w, 44f), "EXP GAGNÉE", 36f, UiTheme.TextDim, UiFont.Black);
            ui.Text(new Rect(x, r.y + 50f, w, 90f), UiFormat.Join("+", rewards.XpGained, " EXP"), 82f, UiTheme.Sky, UiFont.Black);
            // Une fête à la fois : avec un record, la barre attend la fin du tampon ; avec une montée de niveau, la fin du
            // score qui défile.
            float fillStart = record ? RecordAt + 0.9f : rewards.LevelUp ? RecordAt + 0.3f : 0.4f;
            float k = Ease(Mathf.Clamp01((age - fillStart) / 1.4f));
            int xpBefore = Mathf.Max(0, profile.Xp - rewards.XpGained);
            int xpNow = Mathf.RoundToInt(Mathf.Lerp(xpBefore, profile.Xp, k));
            int level = Levels.LevelFromXp(xpNow, out int into, out int needed);
            var badge = new Vector2(x + 52f, r.y + 196f);
            if (rewards.LevelUp && level > rewards.LevelBefore && !_levelFx)
            {
                // La barre passe le niveau : le badge éclate, fanfare, tampon « NIVEAU 5 ! ».
                _levelFx = true;
                _levelTime = age;
                UiCanvas.PlaySound(UiSound.LevelUp);
                _particles.Burst(badge, 40, UiParticleShape.Confetti, 1100f, 140f);
                _particles.Burst(badge, 12, UiParticleShape.Sparkle, 650f, 360f, null, 64f, 0.9f);
            }
            float badgePop = _levelFx ? 1f + 0.45f * Mathf.Exp(-(age - _levelTime) * 5f) : 1f;
            if (_levelFx) ui.Image(UiCanvas.Centered(badge, 240f * badgePop, 240f * badgePop), "glow",
                                   new Color(0.47f, 0.78f, 1f, 0.6f * Mathf.Exp(-(age - _levelTime) * 1.5f)), UiFit.Stretch);
            UiKit.LevelBadge(ui, badge, 110f * badgePop, level);
            UiKit.Bar(ui, new Rect(x + 128f, r.y + 180f, w - 128f, 30f), into / (float)needed, UiTheme.Sky);
            bool levelTag = rewards.LevelUp && level > rewards.LevelBefore;
            // Avec l'étiquette « NIVEAU SUPÉRIEUR ! », le niveau est déjà dans le badge : seulement l'XP (place en 4:3).
            string xpText = UiFormat.Concat(UiFormat.Concat(UiFormat.Number(into), " / "), UiFormat.Number(needed));
            if (!levelTag) xpText = UiFormat.Concat(UiFormat.Join("NIV. ", level, "   "), xpText);
            ui.Text(new Rect(x + 128f, r.y + 214f, w - 128f, 40f), xpText, 28f, UiTheme.TextDim, UiFont.Bold, UiAlign.Right);
            if (levelTag)
                UiKit.Tag(ui, new Vector2(x + 128f, r.y + 216f), "NIVEAU SUPÉRIEUR !", UiTheme.Yellow, UiTheme.Ink, 26f);

            // Récompenses.
            ui.Text(new Rect(x, r.y + 272f, w, 44f), "RÉCOMPENSES", 36f, UiTheme.TextDim, UiFont.Black);
            // Pièces, gemmes et flocons de la route des sommets (l'EXP est déjà en grand au-dessus).
            float tileW = (w - 2f * 20f) / 3f, tileH = 140f, ty = r.y + 318f;
            Tile(ui, new Rect(x, ty, tileW, tileH), "coin", null, UiFormat.Join("+", rewards.CoinsGained), UiTheme.Gold);
            Tile(ui, new Rect(x + tileW + 20f, ty, tileW, tileH), "gem", null, UiFormat.Join("+", rewards.GemsGained), UiTheme.Gem);
            Tile(ui, new Rect(x + 2f * (tileW + 20f), ty, tileW, tileH), null, "snowflake", UiFormat.Join("+", rewards.FlakesGained, " flocons"),
                 UiTheme.Ice);

            // Missions terminées, paliers de la route atteints et succès débloqués pendant cette course (trois lignes au
            // plus ; au-delà, « + N autres »).
            float ay = ty + tileH + 18f;
            const int maxRows = 3;
            int roadTiers = Road.ReachedWith(profile.Flakes) - Road.ReachedWith(profile.Flakes - rewards.FlakesGained);
            bool unlocks = _unlockText != null && _levelFx;
            bool newStars = rewards.NewStars != 0;
            int total = (unlocks ? 1 : 0) + (newStars ? 1 : 0) + rewards.CompletedMissions.Count + (roadTiers > 0 ? 1 : 0)
                        + rewards.NewAchievements.Count;
            int shown = 0;
            const string claim = "À RÉCUPÉRER";
            float tagW = ui.TextWidth(claim, 24f, UiFont.Black) + 24f * 1.1f;
            if (newStars)
            {
                // Étoiles gagnées pour la première fois sur cette piste : des gemmes.
                var row = new Rect(x, ay, w, 46f);
                UiKit.Icon(ui, new Rect(row.x, row.y + 4f, 38f, 38f), "star", UiTheme.Gold);
                int count = PisteStars.Count(rewards.NewStars);
                string text = count == 1 ? UiFormat.Concat(UiFormat.Concat("Étoile ", PisteStars.Name(FirstBit(rewards.NewStars))), " gagnée")
                    : UiFormat.Join(null, count, " nouvelles étoiles");
                UiKit.FitText(ui, new Rect(row.x + 50f, row.y, w - 200f, row.height), text, 30f, Color.white, UiFont.Bold);
                ui.Image(new Rect(row.xMax - 130f, row.y + 2f, 42f, 42f), "gem", Color.white, UiFit.Contain);
                ui.Text(new Rect(row.xMax - 84f, row.y, 84f, row.height), UiFormat.Join("+", rewards.StarGems), 30f, UiTheme.Gem, UiFont.Black,
                        UiAlign.Right);
                ay += 52f;
                shown++;
            }
            if (unlocks)
            {
                // Montée de niveau : ce qui se débloque en boutique.
                var row = new Rect(x, ay, w, 46f);
                UiKit.Icon(ui, new Rect(row.x, row.y + 4f, 38f, 38f), "unlock", UiTheme.Sky);
                UiKit.FitText(ui, new Rect(row.x + 50f, row.y, w - 50f, row.height), _unlockText, 30f, Color.white, UiFont.Bold);
                ay += 52f;
                shown++;
            }
            foreach (var mission in rewards.CompletedMissions)
            {
                if (shown == maxRows - 1 && total > maxRows) break;
                var row = new Rect(x, ay, w, 46f);
                UiKit.Icon(ui, new Rect(row.x, row.y + 4f, 38f, 38f), "check_circle", UiTheme.Green);
                UiKit.FitText(ui, new Rect(row.x + 50f, row.y, w - 50f - tagW - 16f, row.height), UiFormat.Concat("Mission : ", mission.Text), 30f,
                              Color.white, UiFont.Bold);
                UiKit.Tag(ui, new Vector2(row.xMax - tagW, row.y + 5f), claim, UiTheme.Yellow, UiTheme.Ink, 24f);
                ay += 52f;
                shown++;
            }
            if (roadTiers > 0 && (total <= maxRows || shown < maxRows - 1))
            {
                var row = new Rect(x, ay, w, 46f);
                UiKit.Icon(ui, new Rect(row.x, row.y + 4f, 38f, 38f), "snowflake", UiTheme.Ice);
                string text = roadTiers == 1
                    ? UiFormat.Join("Route : palier ", Road.ReachedWith(profile.Flakes), " atteint")
                    : UiFormat.Join("Route : ", roadTiers, " paliers atteints");
                UiKit.FitText(ui, new Rect(row.x + 50f, row.y, w - 50f - tagW - 16f, row.height), text, 30f, Color.white, UiFont.Bold);
                UiKit.Tag(ui, new Vector2(row.xMax - tagW, row.y + 5f), claim, UiTheme.Yellow, UiTheme.Ink, 24f);
                ay += 52f;
                shown++;
            }
            foreach (var achievement in rewards.NewAchievements)
            {
                if (shown >= maxRows - 1 && total > maxRows) break;
                var row = new Rect(x, ay, w, 46f);
                UiKit.Icon(ui, new Rect(row.x, row.y + 4f, 38f, 38f), "trophy", UiTheme.Yellow);
                ui.Text(new Rect(row.x + 50f, row.y, w - 200f, row.height), UiFormat.Concat("Succès : ", achievement.Name), 30f, Color.white, UiFont.Bold);
                ui.Image(new Rect(row.xMax - 130f, row.y + 2f, 42f, 42f), "gem", Color.white, UiFit.Contain);
                ui.Text(new Rect(row.xMax - 84f, row.y, 84f, row.height), UiFormat.Join("+", achievement.Gems), 30f, UiTheme.Gem, UiFont.Black, UiAlign.Right);
                ay += 52f;
                shown++;
            }
            if (shown < total)
                ui.Text(new Rect(x, ay, w, 40f), UiFormat.Join("+ ", total - shown, " autres (missions et succès)"), 28f, UiTheme.TextDim, UiFont.Bold);
            if (total == 0)
                UiKit.FitText(ui, new Rect(x, ay, w, 40f), "Les flocons font avancer la ROUTE des sommets.", 28f, UiTheme.TextDim,
                              UiFont.SemiBold);
        }

        private static int FirstBit(int stars)
        {
            foreach (int bit in PisteStars.Bits)
                if ((stars & bit) != 0) return bit;
            return 0;
        }

        private static void Tile(UiCanvas ui, Rect r, string image, string icon, string value, Color color)
        {
            ui.Fill(r, new Color(1f, 1f, 1f, 0.06f), 22f);
            ui.Border(r, UiCanvas.WithAlpha(color, 0.35f), 2f, 22f);
            var iconRect = UiCanvas.Centered(new Vector2(r.center.x, r.y + 54f), 70f, 70f);
            if (image != null) ui.Image(iconRect, image, Color.white, UiFit.Contain);
            else UiKit.Icon(ui, iconRect, icon, color);
            UiKit.FitText(ui, new Rect(r.x + 10f, r.y + 90f, r.width - 20f, 46f), value, 36f, color, UiFont.Black, UiAlign.Center);
        }

        private static float Ease(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
