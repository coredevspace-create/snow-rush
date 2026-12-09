using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Écran de fin de partie : score (compteur animé), nouveau record, statistiques (temps et pièces de la Descente,
    /// distance et points de distance du mode Sans fin), expérience gagnée avec la barre de niveau, récompenses (pièces,
    /// gemmes, succès) et les boutons MENU et REJOUER.
    /// </summary>
    public sealed class ResultsScreen
    {
        /// <summary>Le rider freine après la ligne : l'écran apparaît un peu après l'arrivée.</summary>
        private const float RevealDelay = 1.1f;

        public void Reset() { }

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

            // Fond de l'arrivée (arche, chalet), en fondu sur la vue de la course, assombri pour la lecture.
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_results", UiCanvas.WithAlpha(Color.white, appear), UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.01f, 0.03f, 0.08f, 0.42f * appear));
            UiKit.EdgeShade(ui, new Rect(0f, 0f, ui.W, 260f), false, new Color(0.02f, 0.05f, 0.13f, 0f));

            ui.Image(new Rect(safe.x + 26f, safe.y + 8f, 300f, 184f), "logo", UiCanvas.WithAlpha(Color.white, appear), UiFit.Contain);
            fe.HandleTopBar(UiKit.TopBar(ui, profile, false), s);

            string title = endless ? "SANS FIN : " + UiFormat.Distance(report.Distance).ToUpperInvariant()
                : report.Finished ? "COURSE TERMINÉE !" : "PARTIE TERMINÉE !";
            ui.Text(new Rect(0f, safe.y + 96f - 30f * (1f - appear), ui.W, 120f), title,
                    100f, UiCanvas.WithAlpha(Color.white, appear), UiFont.Black, UiAlign.Center, UiTextFx.Outline);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1780f);
            float gap = 30f;
            float leftW = total * 0.54f, rightW = total - leftW - gap;
            float x0 = ui.W * 0.5f - total * 0.5f;
            float y0 = safe.y + 222f, h = 640f;
            var left = new Rect(x0 - 60f * (1f - appear), y0, leftW, h);
            var right = new Rect(x0 + leftW + gap + 60f * (1f - appear), y0, rightW, h);
            DrawScorePanel(ui, left, report, rewards, profile, age);
            DrawRewardsPanel(ui, right, profile, rewards, age);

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

        /// <summary>Bannière avant les résultats : « ARRIVÉE ! » (Descente) ou « FIN DE PARTIE » (Sans fin, plus de vies).</summary>
        private static void DrawArrival(UiCanvas ui, float t, bool endless)
        {
            float a = Mathf.Clamp01(t / 0.15f) * (1f - Mathf.Clamp01((t - 0.85f) / 0.25f));
            var r = UiCanvas.Scale(UiCanvas.Centered(new Vector2(ui.W * 0.5f, ui.H * 0.34f), 760f, 190f), HudScreen.PopScale(t));
            if (endless) UiKit.Banner(ui, r, "brush_red", "FIN DE PARTIE", null, Color.white, -3f, a);
            else UiKit.Banner(ui, r, "brush_yellow", "ARRIVÉE !", null, Color.white, -3f, a);
        }

        private static void DrawScorePanel(UiCanvas ui, Rect r, RunReport report, RunRewards rewards, PlayerProfile profile, float age)
        {
            UiKit.Panel(ui, r, 34f);
            float x = r.x + 40f, w = r.width - 80f;
            ui.Text(new Rect(x, r.y + 18f, w, 44f), "SCORE", 36f, UiTheme.TextDim, UiFont.Black);
            int shown = Mathf.RoundToInt(report.Score * Ease(Mathf.Clamp01(age / 1.2f)));
            string scoreText = UiFormat.Number(shown);
            ui.Text(new Rect(x, r.y + 46f, w, 130f), scoreText, 124f, Color.white, UiFont.Black, UiAlign.Left, UiTextFx.Shadow);

            float sw = ui.TextWidth(UiFormat.Number(report.Score), 124f, UiFont.Black);
            if (rewards.NewBestScore && age > 1.0f)
            {
                float pop = HudScreen.PopScale(age - 1.0f);
                var ribbon = UiCanvas.Scale(new Rect(x + sw + 34f, r.y + 62f, Mathf.Min(420f, r.xMax - 30f - (x + sw + 34f)), 96f), pop);
                UiKit.Banner(ui, ribbon, "brush_yellow", "NOUVEAU RECORD !", null, Color.white, -4f);
            }
            float tagX = x;
            if (report.MaxCombo > 1)
                tagX += UiKit.Tag(ui, new Vector2(tagX, r.y + 176f), "x" + report.MaxCombo + " COMBO MAX", UiTheme.Blue, Color.white, 30f) + 24f;
            if (report.TimeBonus > 0)
                tagX += UiKit.Tag(ui, new Vector2(tagX, r.y + 176f), "BONUS TEMPS +" + UiFormat.Number(report.TimeBonus), UiTheme.PanelLight,
                                  UiTheme.Yellow, 30f) + 24f;
            if (report.ScoreMultiplier > 1.01f)
            {
                // Multiplicateur permanent des missions (s'il y a la place sur la ligne).
                string mult = "SCORE " + UiFormat.Multiplier(report.ScoreMultiplier);
                if (tagX + ui.TextWidth(mult, 30f, UiFont.Black) + 33f <= r.xMax - 40f)
                    UiKit.Tag(ui, new Vector2(tagX, r.y + 176f), mult, UiTheme.Yellow, UiTheme.Ink, 30f);
            }

            float rowH = 56f, rowGap = 8f, y = r.y + 240f;
            string bestTrick = string.IsNullOrEmpty(report.BestTrickName)
                ? "--"
                : report.BestTrickName + "  +" + UiFormat.Number(report.BestTrickPoints);
            bool endless = report.Mode == GameMode.Endless;
            Row(ui, new Rect(x, y, w, rowH), "flag", "Distance parcourue", UiFormat.Distance(report.Distance), UiTheme.Sky,
                endless && rewards.NewBestDistance ? "RECORD" : null);
            if (endless)
                Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "trending", "Points de distance",
                    "+" + UiFormat.Number(report.DistancePoints), UiTheme.Sky, null);
            else
                Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "timer", "Temps", UiFormat.Time(report.Finished ? report.Time : 0f),
                    UiTheme.Sky, rewards.NewBestTime ? "RECORD" : null);
            string coinText = report.CoinsTotal > 0 ? $"{report.Coins} / {report.CoinsTotal}" : UiFormat.Number(report.Coins);
            Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "coin", "Pièces collectées", coinText, UiTheme.Gold, null);
            Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "fire", "Meilleur combo", "x" + Mathf.Max(1, report.MaxCombo),
                UiTheme.Orange, null);
            Row(ui, new Rect(x, y += rowH + rowGap, w, rowH), "star", "Meilleure figure", bestTrick, UiTheme.Yellow, null);
            Row(ui, new Rect(x, y + rowH + rowGap, w, rowH), "trophy", "Record personnel · " + MapCatalog.Get(report.Map).Name,
                UiFormat.Number(profile.BestScoreFor(report.Map, report.Mode)), UiTheme.Green, null);
        }

        private static void Row(UiCanvas ui, Rect r, string icon, string label, string value, Color color, string note)
            => UiKit.StatRow(ui, r, icon, label, value, color, note);

        private static void DrawRewardsPanel(UiCanvas ui, Rect r, PlayerProfile profile, RunRewards rewards, float age)
        {
            UiKit.Panel(ui, r, 34f);
            float x = r.x + 40f, w = r.width - 80f;

            // Expérience : la barre se remplit depuis l'XP d'avant la course.
            ui.Text(new Rect(x, r.y + 18f, w, 44f), "EXP GAGNÉE", 36f, UiTheme.TextDim, UiFont.Black);
            ui.Text(new Rect(x, r.y + 50f, w, 90f), "+" + UiFormat.Number(rewards.XpGained) + " EXP", 82f, UiTheme.Sky, UiFont.Black);
            float k = Ease(Mathf.Clamp01((age - 0.4f) / 1.4f));
            int xpBefore = Mathf.Max(0, profile.Xp - rewards.XpGained);
            int xpNow = Mathf.RoundToInt(Mathf.Lerp(xpBefore, profile.Xp, k));
            int level = Levels.LevelFromXp(xpNow, out int into, out int needed);
            UiKit.LevelBadge(ui, new Vector2(x + 52f, r.y + 196f), 110f, level);
            UiKit.Bar(ui, new Rect(x + 128f, r.y + 180f, w - 128f, 30f), into / (float)needed, UiTheme.Sky);
            ui.Text(new Rect(x + 128f, r.y + 214f, w - 128f, 40f), $"NIV. {level}   {UiFormat.Number(into)} / {UiFormat.Number(needed)}",
                    28f, UiTheme.TextDim, UiFont.Bold, UiAlign.Right);
            if (rewards.LevelUp && level > rewards.LevelBefore)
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
            int total = rewards.CompletedMissions.Count + (roadTiers > 0 ? 1 : 0) + rewards.NewAchievements.Count;
            int shown = 0;
            const string claim = "À RÉCUPÉRER";
            float tagW = ui.TextWidth(claim, 24f, UiFont.Black) + 24f * 1.1f;
            foreach (var mission in rewards.CompletedMissions)
            {
                if (shown == maxRows - 1 && total > maxRows) break;
                var row = new Rect(x, ay, w, 46f);
                UiKit.Icon(ui, new Rect(row.x, row.y + 4f, 38f, 38f), "check_circle", UiTheme.Green);
                UiKit.FitText(ui, new Rect(row.x + 50f, row.y, w - 50f - tagW - 16f, row.height), "Mission : " + mission.Text, 30f,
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
                ui.Text(new Rect(row.x + 50f, row.y, w - 200f, row.height), "Succès : " + achievement.Name, 30f, Color.white, UiFont.Bold);
                ui.Image(new Rect(row.xMax - 130f, row.y + 2f, 42f, 42f), "gem", Color.white, UiFit.Contain);
                ui.Text(new Rect(row.xMax - 84f, row.y, 84f, row.height), "+" + achievement.Gems, 30f, UiTheme.Gem, UiFont.Black, UiAlign.Right);
                ay += 52f;
                shown++;
            }
            if (shown < total)
                ui.Text(new Rect(x, ay, w, 40f), $"+ {total - shown} autres (missions et succès)", 28f, UiTheme.TextDim, UiFont.Bold);
            if (total == 0)
                UiKit.FitText(ui, new Rect(x, ay, w, 40f), "Les flocons font avancer la ROUTE des sommets.", 28f, UiTheme.TextDim,
                              UiFont.SemiBold);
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
