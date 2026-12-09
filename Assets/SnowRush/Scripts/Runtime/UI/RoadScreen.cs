using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Page ROUTE : la route des sommets. En haut, le prochain palier (sa récompense, la barre de flocons qui s'en
    /// approche) et le barème des flocons ; en dessous, la route palier par palier, toutes les récompenses visibles
    /// d'avance. Les paliers atteints se récupèrent dans l'ordre, dans <see cref="RewardOverlay"/>.
    /// </summary>
    public sealed class RoadScreen
    {
        /// <summary>Paliers visibles à la fois sur la route.</summary>
        private const int Visible = 6;

        private static readonly string[] Labels = new string[Road.Steps.Length];
        private static readonly (string Text, string Value)[] Rules =
        {
            ("Descente terminée", "+" + Road.FinishFlakes),
            ("Sans chute", "+" + Road.CleanFlakes),
            (Road.TricksPerFlake + " figures", "+1"),
            ("Combo x" + Road.ComboForFlakes, "+" + Road.ComboFlakes),
            ("Nouveau record", "+" + Road.RecordFlakes),
            ("Sans fin : " + Road.MetersPerFlake + " m", "+1"),
        };

        /// <summary>Premier palier affiché ; -1 : à placer sur le palier qui compte (à l'ouverture de la page).</summary>
        private int _first = -1;

        /// <summary>Paliers atteints dont la récompense attend (pastille rouge de la tuile ROUTE).</summary>
        public static int Pending(IGameSession s) => Road.ToClaim(s.Profile);

        public void Open() => _first = -1;

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_rewards", Color.white, UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.5f));
            int reached = Road.Reached(p);
            if (UiKit.Header(ui, "ROUTE", UiFormat.Ratio(reached, Road.Steps.Length), "trophy")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, p), s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1760f);
            float x0 = ui.W * 0.5f - total * 0.5f;
            var next = new Rect(x0, safe.y + 146f, total, 246f);
            DrawNext(ui, next, p, reached);
            float top = next.yMax + 22f;
            DrawRoad(ui, s, fe, new Rect(x0, top, total, Mathf.Max(400f, safe.yMax - 26f - top)), reached);
        }

        // ------------------------------------------------------------------ Prochain palier

        private static void DrawNext(UiCanvas ui, Rect r, PlayerProfile p, int reached)
        {
            UiKit.Panel(ui, r, 34f);
            int next = reached < Road.Steps.Length ? reached : -1;
            var tile = new Rect(r.x + 26f, r.y + 20f, r.height - 40f, r.height - 40f);
            ui.Fill(tile, new Color(0.01f, 0.03f, 0.09f, 0.55f), 28f);
            float rulesW = Mathf.Clamp(r.width * 0.34f, 520f, 600f);
            float x = tile.xMax + 30f, w = r.xMax - rulesW - 56f - x;
            DrawRules(ui, new Rect(r.xMax - rulesW - 26f, r.y + 18f, rulesW, r.height - 36f));

            if (next < 0)
            {
                // Sommet atteint : la dernière récompense, et la suite annoncée sans rien promettre de faux.
                DrawRewardImage(ui, UiCanvas.Scale(tile, 0.8f), Road.Steps[Road.Steps.Length - 1].Reward, 1f);
                ui.Text(new Rect(x, r.y + 24f, w, 40f), "ROUTE DES SOMMETS", 30f, UiTheme.TextDim, UiFont.Black);
                UiKit.FitText(ui, new Rect(x, r.y + 64f, w, 70f), "SOMMET ATTEINT !", 64f, UiTheme.Gold, UiFont.Black);
                UiKit.FitText(ui, new Rect(x, r.y + 150f, w, 44f), "Suite de la route : BIENTÔT", 34f, UiTheme.TextDim, UiFont.Bold);
                return;
            }

            var step = Road.Steps[next];
            ui.Image(UiCanvas.Scale(tile, 1.25f), "glow", new Color(1f, 0.85f, 0.45f, 0.35f + 0.1f * Mathf.Sin(ui.Time * 3f)), UiFit.Stretch);
            DrawRewardImage(ui, UiCanvas.Scale(tile, 0.8f), step.Reward, 1f);
            ui.Text(new Rect(x, r.y + 20f, w, 40f), UiFormat.Join("PROCHAIN PALIER : ", next + 1), 30f, UiTheme.TextDim, UiFont.Black);
            if (Owned(p, step.Reward))
            {
                float tw = ui.TextWidth(OwnedText, 24f, UiFont.Black) + 24f * 1.1f;
                UiKit.Tag(ui, new Vector2(x + w - tw, r.y + 22f), OwnedText, UiTheme.Green, UiTheme.Ink, 24f);
            }
            UiKit.FitText(ui, new Rect(x, r.y + 56f, w, 66f), LabelOf(next), 58f, ColorOf(step.Reward), UiFont.Black);

            // La barre de flocons qui s'approche du palier.
            int from = Road.StartOf(next), to = step.Flakes;
            var bar = new Rect(x, r.y + 136f, w, 40f);
            UiKit.Bar(ui, bar, Road.ProgressToNext(p), UiTheme.Ice);
            float iy = bar.yMax + 12f;
            UiKit.Icon(ui, new Rect(x, iy, 40f, 40f), "snowflake", UiTheme.Ice);
            string have = UiFormat.Number(Mathf.Max(p.Flakes, from));
            float hw = ui.TextWidth(have, 36f, UiFont.Black);
            ui.Text(new Rect(x + 48f, iy - 4f, hw + 8f, 48f), have, 36f, Color.white, UiFont.Black);
            ui.Text(new Rect(x + 56f + hw, iy - 2f, 260f, 48f), UiFormat.Join("/ ", to), 30f, UiTheme.TextDim, UiFont.Black);
            ui.Text(new Rect(x, iy - 4f, w, 48f), UiFormat.Join("encore ", Mathf.Max(0, to - p.Flakes), " flocons"), 30f, UiTheme.TextDim,
                    UiFont.Bold, UiAlign.Right);
        }

        private static void DrawRules(UiCanvas ui, Rect r)
        {
            ui.Fill(r, new Color(0.01f, 0.03f, 0.09f, 0.4f), 22f);
            ui.Text(new Rect(r.x + 20f, r.y + 10f, r.width - 40f, 36f), "GAGNER DES FLOCONS", 26f, UiTheme.TextDim, UiFont.Black);
            float colW = (r.width - 40f - 20f) * 0.5f, rowH = (r.height - 56f) / 3f;
            for (int i = 0; i < Rules.Length; i++)
            {
                float cx = r.x + 20f + (i / 3) * (colW + 20f), cy = r.y + 48f + (i % 3) * rowH;
                var (text, value) = Rules[i];
                UiKit.FitText(ui, new Rect(cx, cy, colW - 70f, rowH), text, 25f, Color.white, UiFont.Bold);
                UiKit.Icon(ui, new Rect(cx + colW - 26f, cy + rowH * 0.5f - 12f, 24f, 24f), "snowflake", UiTheme.Ice);
                ui.Text(new Rect(cx + colW - 96f, cy, 66f, rowH), value, 26f, UiTheme.Ice, UiFont.Black, UiAlign.Right);
            }
        }

        // ------------------------------------------------------------------ La route

        private void DrawRoad(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, int reached)
        {
            var p = s.Profile;
            int count = Road.Steps.Length;
            UiKit.Panel(ui, r, 34f);
            ui.Text(new Rect(r.x + 32f, r.y + 16f, 700f, 48f), "ROUTE DES SOMMETS", 38f, Color.white, UiFont.Black);
            ui.Text(new Rect(r.x + 32f, r.y + 20f, r.width - 64f, 44f), "Les flocons ne se perdent jamais", 27f, UiTheme.TextDim,
                    UiFont.SemiBold, UiAlign.Right);

            if (_first < 0)
            {
                // À l'ouverture : le palier à récupérer (ou le prochain), avec le précédent à sa gauche.
                int focus = Mathf.Min(p.RoadClaimed, reached);
                _first = Mathf.Clamp(focus - 1, 0, count - Visible);
            }
            _first = Mathf.Clamp(_first, 0, count - Visible);

            const float arrowW = 80f;
            var area = new Rect(r.x + 24f + arrowW + 10f, r.y + 76f, r.width - 2f * (24f + arrowW + 10f), r.height - 92f);
            float slot = area.width / Visible;
            float cardW = Mathf.Min(250f, slot - 20f), cardH = Mathf.Clamp(area.height - 220f, 220f, 330f);
            // Une planche est dessinée couchée, 1,45 fois plus large que l'image : elle doit tenir dans la carte.
            float imageSize = Mathf.Min(140f, Mathf.Min(cardH * 0.44f, (cardW - 24f) / 1.45f));
            float trackY = area.y + cardH + 44f;

            var prev = new Rect(r.x + 24f, area.y + cardH * 0.5f - 48f, arrowW, 96f);
            var nextArrow = new Rect(r.xMax - 24f - arrowW, prev.y, arrowW, 96f);
            if (_first > 0 && UiKit.IconButton(ui, "road_prev", prev, "chevron_left")) _first = Mathf.Max(0, _first - (Visible - 1));
            if (_first + Visible < count && UiKit.IconButton(ui, "road_next", nextArrow, "chevron_right"))
                _first = Mathf.Min(count - Visible, _first + (Visible - 1));

            // Le chemin sous les cartes, rempli de flocons jusqu'à la position du joueur.
            float x0 = area.x - 10f, x1 = area.xMax + 10f;
            ui.Fill(new Rect(x0, trackY - 9f, x1 - x0, 18f), new Color(0.01f, 0.03f, 0.09f, 0.75f), 9f);
            // Position du joueur en paliers : 3,4 = entre le 4e et le 5e ; avant le premier palier, le chemin part de son début.
            float pos = reached >= count ? count - 1 : reached - 1 + Road.ProgressToNext(p);
            float fillX = area.x + slot * (pos - _first + 0.5f);
            if (pos < 0f) fillX = Mathf.Lerp(x0, area.x + slot * (0.5f - _first), pos + 1f);
            fillX = Mathf.Clamp(fillX, x0, x1);
            if (fillX > x0 + 1f) ui.Fill(new Rect(x0, trackY - 9f, fillX - x0, 18f), UiTheme.Ice, 9f);

            for (int k = 0; k < Visible; k++)
            {
                var card = new Rect(area.x + slot * k + (slot - cardW) * 0.5f, area.y, cardW, cardH);
                DrawStep(ui, s, fe, card, _first + k, reached, imageSize, trackY);
            }

            // Repère « tu es ici » sur le chemin (quand il est dans la partie visible).
            bool start = pos <= -1f && _first == 0;
            if (reached < count && (start || fillX > x0 && fillX < x1))
            {
                var marker = UiCanvas.Centered(new Vector2(Mathf.Max(fillX, x0 + 28f), trackY), 56f, 56f);
                ui.Image(UiCanvas.Scale(marker, 1.8f), "glow", new Color(0.66f, 0.93f, 1f, 0.45f), UiFit.Stretch);
                ui.Fill(marker, UiTheme.Ink, 28f);
                ui.Border(marker, UiTheme.Ice, 4f, 28f);
                UiKit.Icon(ui, UiCanvas.Scale(marker, 0.64f), "snowflake", UiTheme.Ice);
            }
        }

        private static void DrawStep(UiCanvas ui, IGameSession s, FrontEnd fe, Rect card, int i, int reached, float imageSize, float trackY)
        {
            var p = s.Profile;
            var step = Road.Steps[i];
            bool summit = i == Road.Steps.Length - 1;
            bool claimed = i < p.RoadClaimed;
            bool done = i < reached;
            bool claimNow = done && i == p.RoadClaimed;
            bool isNext = i == reached;
            float alpha = claimed ? 0.55f : 1f;
            Color border = claimNow ? UiTheme.Yellow : isNext ? UiTheme.Ice : summit ? UiTheme.Gold
                : done ? UiCanvas.WithAlpha(UiTheme.Yellow, 0.6f) : UiTheme.Stroke;

            // Attache de la carte au chemin, et le nœud du palier sur le chemin.
            ui.Fill(new Rect(card.center.x - 3f, card.yMax - 4f, 6f, trackY - card.yMax), done ? UiTheme.Ice : new Color(0.01f, 0.03f, 0.09f, 0.75f));
            var node = UiCanvas.Centered(new Vector2(card.center.x, trackY), 40f, 40f);
            if (claimNow) ui.Image(UiCanvas.Scale(node, 2.2f), "glow", new Color(1f, 0.85f, 0.4f, 0.6f), UiFit.Stretch);
            ui.Fill(node, claimNow ? UiTheme.Yellow : done ? UiTheme.Ice : UiTheme.Ink, 20f);
            ui.Border(node, done ? Color.white : border, 3f, 20f);
            if (claimed) UiKit.Icon(ui, UiCanvas.Scale(node, 0.7f), "check_circle", UiTheme.Ink);
            else if (claimNow) UiKit.Icon(ui, UiCanvas.Scale(node, 0.66f), "gift", UiTheme.Ink);

            if (claimNow) card = UiCanvas.Scale(card, 1.03f + 0.015f * Mathf.Sin(ui.Time * 5f));
            ui.Fill(new Rect(card.x, card.y + 6f, card.width, card.height), new Color(0f, 0.01f, 0.05f, 0.3f), 24f);
            ui.Fill(card, claimNow ? new Color(0.13f, 0.24f, 0.45f, 0.98f) : new Color(0.07f, 0.13f, 0.27f, 0.97f), 24f);
            if (summit) ui.Fill(card, new Color(1f, 0.78f, 0.2f, 0.12f), 24f);
            ui.Border(card, border, claimNow ? 5f : isNext || summit ? 3f : 2f, 24f);

            ui.Text(new Rect(card.x, card.y + 8f, card.width, 34f), summit ? "SOMMET" : UiFormat.Join("PALIER ", i + 1), 26f,
                    UiCanvas.WithAlpha(summit ? UiTheme.Gold : UiTheme.TextDim, alpha), UiFont.Black, UiAlign.Center);
            var image = UiCanvas.Centered(new Vector2(card.center.x, card.y + 44f + imageSize * 0.5f), imageSize, imageSize);
            if (claimNow || summit)
                ui.Image(UiCanvas.Scale(image, 1.7f), "glow", new Color(1f, 0.85f, 0.4f, claimNow ? 0.5f : 0.3f), UiFit.Stretch);
            DrawRewardImage(ui, image, step.Reward, alpha);
            UiKit.FitText(ui, new Rect(card.x + 12f, image.yMax + 8f, card.width - 24f, 40f), LabelOf(i), 30f,
                          UiCanvas.WithAlpha(ColorOf(step.Reward), alpha), UiFont.Black, UiAlign.Center);

            // Flocons du palier.
            string flakes = UiFormat.Number(step.Flakes);
            float fw = ui.TextWidth(flakes, 30f, UiFont.Black) + 34f;
            float fx = card.center.x - fw * 0.5f, fy = card.yMax - 48f;
            UiKit.Icon(ui, new Rect(fx, fy + 6f, 28f, 28f), "snowflake", UiCanvas.WithAlpha(UiTheme.Ice, alpha));
            ui.Text(new Rect(fx + 34f, fy, fw, 40f), flakes, 30f, UiCanvas.WithAlpha(done ? UiTheme.Ice : Color.white, alpha), UiFont.Black);

            if (claimed)
            {
                // Sceau « récupéré » sur le coin de la carte.
                var seal = UiCanvas.Centered(new Vector2(card.xMax - 12f, card.y + 12f), 42f, 42f);
                ui.Fill(UiCanvas.Scale(seal, 0.78f), Color.white, 16f);
                UiKit.Icon(ui, seal, "check_circle", UiTheme.Green);
            }
            else if (Owned(p, step.Reward))
            {
                // Objet déjà gagné ailleurs (coffre, boutique) : il deviendra de la monnaie, comme partout.
                float tw = ui.TextWidth(OwnedText, 20f, UiFont.Black) + 20f * 1.1f;
                UiKit.Tag(ui, new Vector2(card.center.x - tw * 0.5f, image.yMax - 30f), OwnedText, UiTheme.Green, UiTheme.Ink, 20f);
            }

            // Sous le chemin : RÉCUPÉRER (le palier suivant dans l'ordre), ATTEINT ou ce qu'il manque.
            var below = new Rect(card.center.x - 125f, trackY + 36f, 250f, 82f);
            if (claimNow)
            {
                if (UiKit.Button(ui, "road_claim", below, "RÉCUPÉRER", null, UiButtonStyle.Primary, true, 34f))
                {
                    var grant = Road.ClaimNext(p);
                    if (grant != null)
                    {
                        s.SaveProfile();
                        fe.Rewards.ShowGrant(s, summit ? "SOMMET ATTEINT !" : UiFormat.Join("PALIER ", i + 1, " !"), grant, "Route des sommets");
                    }
                }
            }
            else if (done && !claimed)
                ui.Text(new Rect(below.x, below.y, below.width, 50f), "ATTEINT", 28f, UiTheme.Yellow, UiFont.Black, UiAlign.Center);
            else if (isNext)
                ui.Text(new Rect(below.x, below.y, below.width, 50f), UiFormat.Join("encore ", Mathf.Max(0, step.Flakes - p.Flakes)), 28f,
                        UiTheme.Ice, UiFont.Black, UiAlign.Center);
        }

        // ------------------------------------------------------------------ Récompenses

        /// <summary>Image d'une récompense : pièce, gemme, coffre fermé, ou l'objet (planche couchée, rider en vignette).</summary>
        public static void DrawRewardImage(UiCanvas ui, Rect r, Reward reward, float alpha)
        {
            var white = UiCanvas.WithAlpha(Color.white, alpha);
            if (reward.Kind != RewardKind.Item)
            {
                ui.Image(r, reward.Image, white, UiFit.Contain);
                return;
            }
            var item = Shop.Find(reward.Item);
            if (item == null) return;
            switch (item.Kind)
            {
                case ShopItemKind.Board:
                    ui.PushRotation(-70f, r.center);
                    ui.Image(UiCanvas.Centered(r.center, r.width * 0.42f, r.width * 1.45f), item.Image, white, UiFit.Contain);
                    ui.PopRotation();
                    break;
                case ShopItemKind.Rider:
                    ui.Image(r, item.Image, white, UiFit.Cover, r.width * 0.16f);
                    break;
                default:
                    ui.Image(r, item.Image, white, UiFit.Contain);
                    break;
            }
        }

        private const string OwnedText = "DÉJÀ À TOI";

        /// <summary>Objet de la route que le joueur a déjà (il sera changé en pièces ou gemmes).</summary>
        private static bool Owned(PlayerProfile p, Reward reward)
            => reward.Kind == RewardKind.Item && Shop.Find(reward.Item) is { } item && p.Owns(item);

        /// <summary>« 150 pièces », « Coffre rare », « Planche Smile », « Rider Skye », « Bonnet Neige ».</summary>
        private static string LabelOf(int index)
        {
            if (Labels[index] != null) return Labels[index];
            var reward = Road.Steps[index].Reward;
            string label = reward.Kind switch
            {
                RewardKind.Coins => UiFormat.Number(reward.Amount) + " pièces",
                RewardKind.Item => Shop.Find(reward.Item) is { } item
                    ? item.Kind == ShopItemKind.Accessory ? item.Name : item.KindName + " " + item.Name
                    : reward.Label,
                _ => reward.Label,
            };
            return Labels[index] = label;
        }

        private static Color ColorOf(Reward reward) => reward.Kind switch
        {
            RewardKind.Coins => UiTheme.Gold,
            RewardKind.Gems => UiTheme.Gem,
            RewardKind.Chest => UiTheme.RarityColor(reward.ChestRarity),
            _ => Shop.Find(reward.Item) is { } item ? UiTheme.RarityColor(item.Rarity) : Color.white,
        };
    }
}
