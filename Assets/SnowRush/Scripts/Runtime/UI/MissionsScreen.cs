using System.Collections.Generic;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Page MISSIONS : le multiplicateur de score permanent (et ce qui le fait monter), les 3 missions du jour et les 3
    /// de la semaine avec leur progression. Une mission terminée se récupère d'un toucher (pièces, gemmes, +0,1 au
    /// multiplicateur) dans <see cref="RewardOverlay"/>. Jamais de compte à rebours : « nouvelles missions chaque jour ».
    /// </summary>
    public sealed class MissionsScreen
    {
        private static readonly string[] DailyClaimIds = Ids("mission_claim_d");
        private static readonly string[] WeeklyClaimIds = Ids("mission_claim_w");

        private static readonly string[] StepTexts = new string[Missions.MaxSteps + 1];

        /// <summary>Missions de la période en cours.</summary>
        private readonly List<MissionState> _daily = new List<MissionState>(6);
        private readonly List<MissionState> _weekly = new List<MissionState>(6);
        /// <summary>Missions des jours (semaines) passés, terminées, dont la récompense attend.</summary>
        private readonly List<MissionState> _dailyOld = new List<MissionState>(6);
        private readonly List<MissionState> _weeklyOld = new List<MissionState>(6);
        /// <summary>Textes de progression déjà écrits (« 60 / 100 ») : pas de nouveau texte à chaque image.</summary>
        private readonly Dictionary<long, string> _progressTexts = new Dictionary<long, string>();

        /// <summary>Missions terminées dont la récompense attend (pastille rouge de la tuile MISSIONS).</summary>
        public static int Pending(IGameSession s) => Missions.ToClaim(s.Profile);

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            // Fond illustré opaque, comme la page CADEAUX.
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_rewards", Color.white, UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.55f));
            if (UiKit.Header(ui, "MISSIONS", UiFormat.Multiplier(p.ScoreMultiplier), "missions")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, p), s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1760f);
            float x0 = ui.W * 0.5f - total * 0.5f;
            var banner = new Rect(x0, safe.y + 146f, total, 168f);
            DrawMultiplier(ui, banner, p);

            _daily.Clear();
            _weekly.Clear();
            _dailyOld.Clear();
            _weeklyOld.Clear();
            int today = s.Today, week = Missions.WeekOf(today);
            foreach (var m in p.ActiveMissions)
            {
                bool current = m.Period == (m.Weekly ? week : today);
                if (current) (m.Weekly ? _weekly : _daily).Add(m);
                else if (m.Done && !m.Claimed) (m.Weekly ? _weeklyOld : _dailyOld).Add(m);
            }

            float gap = 24f, top = banner.yMax + 22f;
            float colW = (total - gap) * 0.5f, colH = Mathf.Max(420f, safe.yMax - 26f - top);
            DrawColumn(ui, s, fe, new Rect(x0, top, colW, colH), false, _daily, _dailyOld);
            DrawColumn(ui, s, fe, new Rect(x0 + colW + gap, top, colW, colH), true, _weekly, _weeklyOld);
        }

        // ------------------------------------------------------------------ Multiplicateur

        private static void DrawMultiplier(UiCanvas ui, Rect r, PlayerProfile p)
        {
            UiKit.Panel(ui, r, 34f);
            int steps = p.MultiplierSteps;
            bool max = steps >= Missions.MaxSteps;

            // À gauche : le multiplicateur actuel, en grand.
            var big = new Rect(r.x + 30f, r.y + 14f, 300f, r.height - 28f);
            ui.Fill(big, new Color(1f, 0.79f, 0.15f, 0.12f), 26f);
            ui.Border(big, UiCanvas.WithAlpha(UiTheme.Yellow, 0.55f), 3f, 26f);
            ui.Text(new Rect(big.x, big.y + 8f, big.width, 36f), "MULTIPLICATEUR", 26f, UiTheme.TextDim, UiFont.Black, UiAlign.Center);
            ui.Text(new Rect(big.x, big.y + 40f, big.width, 96f), UiFormat.Multiplier(p.ScoreMultiplier), 92f, UiTheme.Yellow, UiFont.Black,
                    UiAlign.Center, UiTextFx.Shadow);

            // À droite : les 20 crans, de x1 à x3.
            float bx = big.xMax + 40f, bw = r.xMax - 36f - bx;
            UiKit.FitText(ui, new Rect(bx, r.y + 16f, bw, 44f),
                          max ? "Multiplicateur au maximum ! Tes missions rapportent toujours leurs pièces."
                              : "Chaque mission récupérée : +0,1 à tous tes points, pour toujours.",
                          32f, Color.white, UiFont.ExtraBold);
            float segGap = 6f, segH = 34f, segY = r.y + 72f;
            float segW = (bw - (Missions.MaxSteps - 1) * segGap) / Missions.MaxSteps;
            for (int i = 0; i < Missions.MaxSteps; i++)
            {
                var seg = new Rect(bx + i * (segW + segGap), segY, segW, segH);
                bool on = i < steps;
                ui.Fill(seg, on ? UiTheme.Yellow : new Color(0.01f, 0.03f, 0.09f, 0.7f), 8f);
                if (on) ui.Fill(new Rect(seg.x + 2f, seg.y + 2f, seg.width - 4f, seg.height * 0.4f), new Color(1f, 1f, 1f, 0.25f), 6f);
                else if (i == steps)
                    ui.Border(seg, UiCanvas.WithAlpha(UiTheme.Yellow, 0.5f + 0.4f * Mathf.Sin(ui.Time * 4f)), 2f, 8f);
            }
            float ly = segY + segH + 6f;
            ui.Text(new Rect(bx, ly, 120f, 36f), "x1", 26f, UiTheme.TextDim, UiFont.Black);
            ui.Text(new Rect(bx + bw * 0.5f - 60f, ly, 120f, 36f), "x2", 26f, UiTheme.TextDim, UiFont.Black, UiAlign.Center);
            ui.Text(new Rect(bx + bw - 120f, ly, 120f, 36f), "x3", 26f, max ? UiTheme.Yellow : UiTheme.TextDim, UiFont.Black, UiAlign.Right);
        }

        // ------------------------------------------------------------------ Colonnes

        private void DrawColumn(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel, bool weekly, List<MissionState> list,
                                List<MissionState> old)
        {
            UiKit.Panel(ui, panel, 34f);
            ui.Text(new Rect(panel.x + 32f, panel.y + 16f, 500f, 48f), weekly ? "DE LA SEMAINE" : "DU JOUR", 38f, Color.white, UiFont.Black);
            ui.Text(new Rect(panel.x + 32f, panel.y + 20f, panel.width - 64f, 44f),
                    weekly ? "Nouvelles missions chaque lundi" : "Nouvelles missions chaque jour", 27f, UiTheme.TextDim, UiFont.SemiBold,
                    UiAlign.Right);

            float gap = 12f, top = panel.y + 78f;
            if (old.Count > 0)
            {
                // Missions passées terminées : une seule bande, tout se récupère d'un toucher (rien n'est perdu).
                DrawOld(ui, s, fe, new Rect(panel.x + 22f, top, panel.width - 44f, 96f), weekly, old);
                top += 96f + gap;
            }
            if (list.Count == 0) return;
            float avail = panel.yMax - 20f - top;
            float h = Mathf.Min(196f, (avail - (list.Count - 1) * gap) / list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                var r = new Rect(panel.x + 22f, top + i * (h + gap), panel.width - 44f, h);
                DrawMission(ui, s, fe, r, list[i], i);
            }
        }

        private static void DrawOld(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, bool weekly, List<MissionState> old)
        {
            var p = s.Profile;
            r = UiCanvas.Scale(r, 1f + 0.01f * Mathf.Sin(ui.Time * 5f));
            ui.Fill(new Rect(r.x, r.y + 5f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.3f), 22f);
            ui.Fill(r, new Color(0.13f, 0.24f, 0.45f, 0.97f), 22f);
            ui.Border(r, UiTheme.Yellow, 4f, 22f);
            var icon = new Rect(r.x + 18f, r.center.y - 30f, 60f, 60f);
            ui.Image(UiCanvas.Scale(icon, 1.8f), "glow", new Color(1f, 0.85f, 0.4f, 0.4f), UiFit.Stretch);
            UiKit.Icon(ui, icon, "check_circle", UiTheme.Yellow);

            int coins = 0, gems = 0;
            foreach (var m in old)
            {
                Missions.RewardOf(m, out int c, out int g);
                coins += c;
                gems += g;
            }
            float bw = 250f, x = icon.xMax + 18f;
            var button = new Rect(r.xMax - 16f - bw, r.y + 12f, bw, r.height - 26f);
            float titleW = button.x - 16f - x;
            string title = old.Count == 1 ? UiFormat.Concat("Terminée : ", old[0].Text)
                : UiFormat.Join(null, old.Count, weekly ? " missions terminées la semaine passée" : " missions terminées les jours passés");
            if (old.Count > 1 && ui.TextWidth(title, 30f, UiFont.Black) > titleW * 1.2f)
                title = UiFormat.Join(null, old.Count, " missions terminées"); // écran étroit : version courte, lisible
            UiKit.FitText(ui, new Rect(x, r.y + 8f, titleW, 42f), title, 30f, Color.white, UiFont.Black);
            float right = DrawCoins(ui, new Vector2(x, r.y + 50f), 38f, coins, gems, 1f);
            int steps = Mathf.Min(old.Count, Missions.MaxSteps - p.MultiplierSteps);
            if (steps > 0) DrawStep(ui, new Vector2(right, r.y + 50f), 38f, 1f, button.x - 12f, steps);

            if (UiKit.Button(ui, weekly ? "mission_claim_old_w" : "mission_claim_old_d", button, "RÉCUPÉRER", null, UiButtonStyle.Primary,
                             true, 36f))
            {
                int count = old.Count;
                string subtitle = count == 1 ? old[0].Text : count + " missions";
                var grant = Missions.ClaimAll(p, old);
                if (grant != null)
                {
                    s.SaveProfile();
                    fe.Rewards.ShowGrant(s, count > 1 ? "MISSIONS RÉUSSIES !" : weekly ? "MISSION DE LA SEMAINE !" : "MISSION RÉUSSIE !", grant,
                                         subtitle);
                }
            }
        }

        private void DrawMission(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, MissionState m, int index)
        {
            var def = m.Def;
            if (def == null) return;
            bool ready = m.Done && !m.Claimed;
            float k = r.height / 196f;
            // Textes : jamais plus petits que 86 % (cartes serrées sur les écrans bas).
            float kt = Mathf.Max(k, 0.86f);
            float alpha = m.Claimed ? 0.5f : 1f;
            bool canStep = s.Profile.MultiplierSteps < Missions.MaxSteps || m.Claimed;

            if (ready) r = UiCanvas.Scale(r, 1f + 0.012f * Mathf.Sin(ui.Time * 5f + index));
            ui.Fill(new Rect(r.x, r.y + 5f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.3f), 24f);
            ui.Fill(r, ready ? new Color(0.13f, 0.24f, 0.45f, 0.97f) : UiTheme.PanelLight, 24f);
            ui.Border(r, ready ? UiTheme.Yellow : m.Claimed ? UiCanvas.WithAlpha(UiTheme.Green, 0.5f) : UiTheme.Stroke, ready ? 4f : 2f, 24f);

            // Icône du type de mission.
            float iconBox = 104f * k;
            var box = new Rect(r.x + 20f, r.center.y - iconBox * 0.5f, iconBox, iconBox);
            ui.Fill(box, new Color(0.01f, 0.03f, 0.09f, 0.55f), iconBox * 0.5f);
            if (ready) ui.Image(UiCanvas.Scale(box, 1.7f), "glow", new Color(1f, 0.85f, 0.4f, 0.45f), UiFit.Stretch);
            UiKit.IconOrImage(ui, UiCanvas.Scale(box, 0.62f), def.Icon, UiCanvas.WithAlpha(ready ? UiTheme.Yellow : UiTheme.Sky, alpha));

            float x = box.xMax + 22f, w = r.xMax - 22f - x;
            UiKit.FitText(ui, new Rect(x, r.y + 14f * k, w, 52f * k), m.Text, 36f * kt, UiCanvas.WithAlpha(Color.white, alpha), UiFont.Black);

            // Récompense : pièces (et gemmes), +0,1 au multiplicateur.
            Missions.RewardOf(m, out int coins, out int gems);
            float lineH = 44f * k;
            if (ready)
            {
                // Terminée : la récompense sur deux lignes, grand bouton RÉCUPÉRER à droite.
                float limit = r.xMax - 20f - 200f - 24f; // place gardée pour le bouton
                float right = DrawCoins(ui, new Vector2(x, r.y + 80f * k), lineH, coins, gems, 1f);
                if (canStep) right = Mathf.Max(right, DrawStep(ui, new Vector2(x, r.y + 132f * k), lineH, 1f, limit));
                float bw = Mathf.Clamp(r.xMax - 20f - (right + 24f), 200f, 340f);
                var button = new Rect(r.xMax - 20f - bw, r.y + 76f * k, bw, r.height - 92f * k);
                var ids = m.Weekly ? WeeklyClaimIds : DailyClaimIds;
                if (UiKit.Button(ui, ids[Mathf.Min(index, ids.Length - 1)], button, "RÉCUPÉRER", null, UiButtonStyle.Primary, true, 42f * k))
                {
                    var grant = Missions.Claim(s.Profile, m);
                    if (grant != null)
                    {
                        s.SaveProfile();
                        fe.Rewards.ShowGrant(s, m.Weekly ? "MISSION DE LA SEMAINE !" : "MISSION RÉUSSIE !", grant, m.Text);
                    }
                }
                return;
            }
            float rowY = r.y + r.height - 58f * k;
            float after = DrawCoins(ui, new Vector2(x, rowY), lineH, coins, gems, alpha);
            if (canStep) DrawStep(ui, new Vector2(after, rowY), lineH, alpha, r.xMax - 20f);
            if (m.Claimed)
            {
                UiKit.Icon(ui, new Rect(r.xMax - 70f, r.y + 76f * k, 46f * k, 46f * k), "check_circle", UiTheme.Green);
                ui.Text(new Rect(x, r.y + 72f * k, w - 62f, 52f * k), "RÉCUPÉRÉE", 30f * kt, UiTheme.Green, UiFont.Black, UiAlign.Right);
                return;
            }

            // En cours : barre de progression et compte.
            var bar = new Rect(x, r.y + 84f * k, w - 230f, 26f * k);
            UiKit.Bar(ui, bar, m.Progress / (float)Mathf.Max(1, m.Target), UiTheme.Sky);
            ui.Text(new Rect(bar.xMax + 12f, bar.center.y - 22f * k, 218f, 44f * k), ProgressText(m, def.Goal), 30f * kt, Color.white,
                    UiFont.Black, UiAlign.Right);
        }

        /// <summary>Pièces (et gemmes) posées à partir de <paramref name="at"/> ; renvoie où poser la suite.</summary>
        private static float DrawCoins(UiCanvas ui, Vector2 at, float h, int coins, int gems, float alpha)
        {
            float x = at.x, size = h * 0.72f;
            Color white = UiCanvas.WithAlpha(Color.white, alpha);
            ui.Image(new Rect(x, at.y, h, h), "coin", white, UiFit.Contain);
            x += h + 6f;
            string coinText = UiFormat.Number(coins);
            ui.Text(new Rect(x, at.y, 200f, h), coinText, size, UiCanvas.WithAlpha(UiTheme.Gold, alpha), UiFont.Black);
            x += ui.TextWidth(coinText, size, UiFont.Black) + 22f;
            if (gems > 0)
            {
                ui.Image(new Rect(x, at.y, h, h), "gem", white, UiFit.Contain);
                x += h + 6f;
                string gemText = UiFormat.Number(gems);
                ui.Text(new Rect(x, at.y, 200f, h), gemText, size, UiCanvas.WithAlpha(UiTheme.Gem, alpha), UiFont.Black);
                x += ui.TextWidth(gemText, size, UiFont.Black) + 22f;
            }
            return x;
        }

        /// <summary>
        /// « +0,1 multiplicateur » (ou « +0,1 » s'il n'y a pas la place avant <paramref name="maxRight"/>), posé à partir
        /// de <paramref name="at"/> ; renvoie le bord droit.
        /// </summary>
        private static float DrawStep(UiCanvas ui, Vector2 at, float h, float alpha, float maxRight, int steps = 1)
        {
            float size = h * 0.72f, x = at.x;
            UiKit.Icon(ui, new Rect(x, at.y + h * 0.1f, h * 0.8f, h * 0.8f), "trending", UiCanvas.WithAlpha(UiTheme.Yellow, alpha));
            x += h * 0.8f + 6f;
            steps = Mathf.Clamp(steps, 1, Missions.MaxSteps);
            string shortText = StepTexts[steps] ??= "+" + steps / 10 + "," + steps % 10;
            string step = steps == 1 ? "+0,1 multiplicateur" : UiFormat.Concat(shortText, " multiplicateur");
            float width = ui.TextWidth(step, size, UiFont.Black);
            if (x + width > maxRight)
            {
                step = shortText;
                width = ui.TextWidth(step, size, UiFont.Black);
            }
            ui.Text(new Rect(x, at.y, width + 8f, h), step, size, UiCanvas.WithAlpha(UiTheme.Yellow, alpha), UiFont.Black);
            return x + width;
        }

        private static string[] Ids(string prefix)
        {
            var ids = new string[8];
            for (int i = 0; i < ids.Length; i++) ids[i] = prefix + i;
            return ids;
        }

        /// <summary>« 60 / 100 », « 1,2 km / 3,5 km », « 52 / 78 km/h » ; gardé tant que la progression ne change pas.</summary>
        private string ProgressText(MissionState m, MissionGoal goal)
        {
            long key = ((long)goal << 52) | ((long)(m.Progress & 0x3FFFFFF) << 26) | (uint)(m.Target & 0x3FFFFFF);
            if (_progressTexts.TryGetValue(key, out var text)) return text;
            if (_progressTexts.Count > 128) _progressTexts.Clear();
            switch (goal)
            {
                case MissionGoal.Distance:
                case MissionGoal.EndlessDistance:
                    text = UiFormat.Distance(m.Progress) + " / " + UiFormat.Distance(m.Target);
                    break;
                case MissionGoal.Speed:
                    text = m.Progress + " / " + m.Target + " km/h";
                    break;
                case MissionGoal.Spin:
                    text = m.Progress + "° / " + m.Target + "°";
                    break;
                case MissionGoal.Combo:
                    text = "x" + Mathf.Max(1, m.Progress) + " / x" + m.Target;
                    break;
                default:
                    text = UiFormat.Number(m.Progress) + " / " + UiFormat.Number(m.Target);
                    break;
            }
            _progressTexts[key] = text;
            return text;
        }
    }
}
