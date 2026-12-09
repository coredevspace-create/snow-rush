using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Page CADEAUX : le calendrier des 7 cadeaux (un par jour, sans série à perdre, sans compte à rebours) et les
    /// coffres gagnés, dont le contenu est affiché avant l'ouverture. Les récompenses s'ouvrent dans
    /// <see cref="RewardOverlay"/>.
    /// </summary>
    public sealed class RewardsScreen
    {
        /// <summary>Nombre de choses à récupérer (pastille rouge) : le cadeau du jour et les coffres pas encore ouverts.</summary>
        public static int Pending(IGameSession s)
            => (DailyGifts.Available(s.Profile, s.Today) ? 1 : 0) + s.Profile.Chests.Count;

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            int today = s.Today;
            // Fond illustré opaque, par-dessus la vue 3D : la page est pleine, le rider n'a pas à transparaître.
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_rewards", Color.white, UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.5f));
            int claimed = DailyGifts.ClaimedThisWeek(p, today);
            if (UiKit.Header(ui, "CADEAUX", UiFormat.Ratio(claimed, DailyGifts.Days), "gift")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, p), s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1760f);
            float x0 = ui.W * 0.5f - total * 0.5f;
            var calendar = new Rect(x0, safe.y + 146f, total, 452f);
            DrawCalendar(ui, s, fe, calendar, today, claimed);
            var chests = new Rect(x0, calendar.yMax + 22f, total, Mathf.Max(300f, safe.yMax - 26f - (calendar.yMax + 22f)));
            DrawChests(ui, s, fe, chests);
        }

        // ------------------------------------------------------------------ Calendrier

        private static void DrawCalendar(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel, int today, int claimed)
        {
            var p = s.Profile;
            UiKit.Panel(ui, panel, 34f);
            ui.Text(new Rect(panel.x + 36f, panel.y + 18f, 600f, 48f), "CALENDRIER", 38f, Color.white, UiFont.Black);
            ui.Text(new Rect(panel.x + 36f, panel.y + 18f, panel.width - 72f, 48f),
                    "Un cadeau par jour · un jour manqué ne fait rien perdre", 28f, UiTheme.TextDim, UiFont.SemiBold, UiAlign.Right);

            bool available = DailyGifts.Available(p, today);
            int next = DailyGifts.NextIndex(p);
            float gap = 16f;
            float cardW = (panel.width - 72f - (DailyGifts.Days - 1) * gap) / DailyGifts.Days, cardH = 246f;
            float cy = panel.y + 84f;
            for (int i = 0; i < DailyGifts.Days; i++)
            {
                var reward = DailyGifts.Calendar[i];
                bool got = i < claimed;
                bool isToday = available && i == next && claimed < DailyGifts.Days;
                bool tomorrow = !available && i == next && claimed < DailyGifts.Days;
                var r = new Rect(panel.x + 36f + i * (cardW + gap), cy, cardW, cardH);
                if (isToday) r = UiCanvas.Scale(r, 1.04f + 0.015f * Mathf.Sin(ui.Time * 5f));
                bool last = i == DailyGifts.Days - 1;
                Color accent = last ? UiTheme.Gold : reward.Kind == RewardKind.Gems ? UiTheme.Gem : UiTheme.Sky;
                float alpha = got ? 0.55f : 1f;

                ui.Fill(new Rect(r.x, r.y + 6f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.3f), 22f);
                ui.Fill(r, isToday ? new Color(0.13f, 0.24f, 0.45f, 0.97f) : UiTheme.PanelLight, 22f);
                if (last) ui.Fill(r, new Color(1f, 0.78f, 0.2f, 0.12f), 22f);
                ui.Border(r, isToday ? UiTheme.Yellow : UiCanvas.WithAlpha(accent, last ? 0.8f : 0.35f), isToday ? 5f : 2f, 22f);

                ui.Text(new Rect(r.x, r.y + 10f, r.width, 40f), UiFormat.Join("JOUR ", i + 1), 30f, UiCanvas.WithAlpha(UiTheme.TextDim, alpha),
                        UiFont.Black, UiAlign.Center);
                bool chest = reward.Kind == RewardKind.Chest;
                float size = chest ? 124f : 96f;
                var imageRect = UiCanvas.Centered(new Vector2(r.center.x, r.y + 110f), size, size);
                if (isToday) ui.Image(UiCanvas.Scale(imageRect, 1.9f), "glow", new Color(1f, 0.85f, 0.4f, 0.5f), UiFit.Stretch);
                ui.Image(imageRect, reward.Image, UiCanvas.WithAlpha(Color.white, alpha), UiFit.Contain);
                string amount = reward.Kind switch
                {
                    RewardKind.Coins => UiFormat.Number(reward.Amount),
                    RewardKind.Gems => UiFormat.Number(reward.Amount),
                    _ => reward.Label,
                };
                Color amountColor = reward.Kind == RewardKind.Coins ? UiTheme.Gold
                    : reward.Kind == RewardKind.Gems ? UiTheme.Gem : UiTheme.RarityColor(reward.ChestRarity);
                UiKit.FitText(ui, new Rect(r.x + 10f, r.y + 168f, r.width - 20f, 44f), amount, 38f, UiCanvas.WithAlpha(amountColor, alpha),
                              UiFont.Black, UiAlign.Center);

                if (got)
                {
                    UiKit.Icon(ui, new Rect(r.xMax - 50f, r.y + 8f, 42f, 42f), "check_circle", UiTheme.Green);
                    ui.Text(new Rect(r.x, r.yMax - 40f, r.width, 34f), "REÇU", 26f, UiTheme.Green, UiFont.Black, UiAlign.Center);
                }
                else if (isToday)
                    ui.Text(new Rect(r.x, r.yMax - 40f, r.width, 34f), "AUJOURD'HUI", 26f, UiTheme.Yellow, UiFont.Black, UiAlign.Center);
                else if (tomorrow)
                    ui.Text(new Rect(r.x, r.yMax - 40f, r.width, 34f), "DEMAIN", 26f, UiTheme.Sky, UiFont.Black, UiAlign.Center);
            }

            // Action : récupérer le cadeau du jour, ou un mot calme pour la suite (jamais de minuteur).
            var button = new Rect(panel.center.x - 290f, cy + cardH + 22f, 580f, 92f);
            if (available)
            {
                float pulse = 1f + 0.025f * Mathf.Sin(ui.Time * 4.5f);
                if (UiKit.Button(ui, "gift_claim", UiCanvas.Scale(button, pulse), "RÉCUPÉRER", "gift", UiButtonStyle.Primary, true, 54f))
                {
                    int day = next + 1;
                    var grant = DailyGifts.Claim(p, s.Today);
                    if (grant != null)
                    {
                        s.SaveProfile();
                        fe.Rewards.ShowGrant(s, "CADEAU DU JOUR " + day, grant);
                    }
                }
            }
            else
            {
                string text = claimed >= DailyGifts.Days
                    ? "Semaine complète ! Une nouvelle semaine de cadeaux commence demain."
                    : "Cadeau du jour reçu. Le suivant t'attendra demain, ou au prochain jour où tu joues.";
                ui.Text(new Rect(panel.x, button.y, panel.width, button.height), text, 32f, UiTheme.TextDim, UiFont.Bold, UiAlign.Center);
            }
        }

        // ------------------------------------------------------------------ Coffres

        private static void DrawChests(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel)
        {
            var chests = s.Profile.Chests;
            UiKit.Panel(ui, panel, 34f);
            ui.Text(new Rect(panel.x + 36f, panel.y + 18f, 600f, 48f), "MES COFFRES", 38f, Color.white, UiFont.Black);
            ui.Text(new Rect(panel.x + 36f, panel.y + 18f, panel.width - 72f, 48f),
                    "Toujours gratuits · contenu affiché avant l'ouverture · ouverture immédiate", 28f, UiTheme.TextDim, UiFont.SemiBold,
                    UiAlign.Right);
            if (chests.Count == 0)
            {
                ui.Image(UiCanvas.Centered(new Vector2(panel.center.x, panel.y + panel.height * 0.5f + 10f), 150f, 150f), "chest_closed",
                         new Color(1f, 1f, 1f, 0.35f), UiFit.Contain);
                ui.Text(new Rect(panel.x, panel.yMax - 74f, panel.width, 44f),
                        "Pas de coffre pour l'instant : le calendrier en offre un aux jours 6 et 7.", 30f, UiTheme.TextDim, UiFont.Bold,
                        UiAlign.Center);
                return;
            }

            const int maxShown = 4;
            int shown = Mathf.Min(maxShown, chests.Count);
            float gap = 24f;
            float cardW = Mathf.Min(400f, (panel.width - 72f - (maxShown - 1) * gap) / maxShown);
            float cardH = panel.height - 96f;
            float x = panel.x + 36f, y = panel.y + 78f;
            for (int i = 0; i < shown; i++)
            {
                var chest = chests[i];
                var r = new Rect(x + i * (cardW + gap), y, cardW, cardH);
                var color = UiTheme.RarityColor(chest.Rarity);
                var state = ui.Button(UiFormat.Join("chest_card_", i), r);
                var face = state.Pressed ? new Rect(r.x, r.y + 4f, r.width, r.height) : r;
                ui.Fill(face, UiTheme.PanelLight, 24f);
                ui.Fill(face, UiCanvas.WithAlpha(color, 0.12f), 24f);
                ui.Border(face, UiCanvas.WithAlpha(color, 0.7f), 3f, 24f);
                float bob = Mathf.Sin(ui.Time * 2.4f + i) * 4f;
                var image = new Rect(face.x + 14f, face.y + 14f + bob, 150f, 150f);
                ui.Image(UiCanvas.Scale(image, 1.5f), "glow", UiCanvas.WithAlpha(color, 0.35f), UiFit.Stretch);
                ui.Image(image, "chest_closed", Color.white, UiFit.Contain);
                float tx = image.xMax + 10f, tw = face.xMax - 14f - tx;
                UiKit.FitText(ui, new Rect(tx, face.y + 14f, tw, 40f), Chests.Name(chest.Rarity), 32f, color);
                // Contenu, ligne par ligne.
                float ly = face.y + 60f;
                if (chest.Coins > 0) ly = ContentLine(ui, tx, ly, tw, "coin", UiFormat.Join("+", chest.Coins), UiTheme.Gold);
                if (chest.Gems > 0) ly = ContentLine(ui, tx, ly, tw, "gem", UiFormat.Join("+", chest.Gems), UiTheme.Gem);
                var item = chest.ItemDef;
                if (item != null)
                {
                    var itemRect = new Rect(face.x + 20f, face.y + 176f, face.width - 40f, 44f);
                    ui.Fill(itemRect, new Color(0f, 0.02f, 0.08f, 0.4f), 14f);
                    ui.Image(new Rect(itemRect.x + 6f, itemRect.y + 3f, 38f, 38f), item.Image, Color.white,
                             item.Kind == ShopItemKind.Rider ? UiFit.Cover : UiFit.Contain, 8f);
                    UiKit.FitText(ui, new Rect(itemRect.x + 52f, itemRect.y, itemRect.width - 60f, itemRect.height),
                                  UiFormat.Concat(UiFormat.Concat(item.KindName, " « "), UiFormat.Concat(item.Name, " »")), 26f, UiTheme.RarityColor(item.Rarity), UiFont.Bold);
                }
                var open = new Rect(face.x + 20f, face.yMax - 84f, face.width - 40f, 70f);
                UiKit.DrawButton(ui, open, "OUVRIR", "unlock", UiButtonStyle.Primary, state.Pressed, true, 40f);
                if (state.Clicked) fe.Rewards.PreviewChest(s, i);
            }
            if (chests.Count > shown)
                ui.Text(new Rect(panel.x, panel.yMax - 40f, panel.width - 36f, 34f), UiFormat.Join("+ ", chests.Count - shown, " autres coffres"), 28f,
                        UiTheme.TextDim, UiFont.Bold, UiAlign.Right);
        }

        private static float ContentLine(UiCanvas ui, float x, float y, float w, string image, string text, Color color)
        {
            ui.Image(new Rect(x, y, 42f, 42f), image, Color.white, UiFit.Contain);
            ui.Text(new Rect(x + 50f, y, w - 50f, 42f), text, 34f, color, UiFont.Black);
            return y + 50f;
        }
    }
}
