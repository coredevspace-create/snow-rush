using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Personnalisation : catégories à gauche, rider au centre (scène 3D), grille à droite avec la fiche de l'objet
    /// choisi (rareté, description, ÉQUIPER ou ACHETER avec la monnaie gagnée en jeu).
    ///   - Riders : tenues (couleurs, casque, masque) et accessoires (bonnet, sac à dos), débloqués avec les pièces ;
    ///   - Snowboards : designs de planche.
    /// L'objet touché est essayé sur le rider ; en quittant l'écran, le rider reprend son équipement.
    /// Les autres catégories ne sont pas encore faites : elles restent marquées BIENTÔT.
    /// </summary>
    public sealed class CustomizeScreen
    {
        private struct Category
        {
            public string Name, Icon;
            public bool Available;
        }

        private const int RidersCategory = 0, BoardsCategory = 1;

        private static readonly Category[] Categories =
        {
            new Category { Name = "Riders", Icon = "person", Available = true },
            new Category { Name = "Snowboards", Icon = "snowboard", Available = true },
            new Category { Name = "Accessoires", Icon = "goggles" },
            new Category { Name = "Sac à dos", Icon = "backpack" },
            new Category { Name = "Effets", Icon = "effects" },
            new Category { Name = "Poses", Icon = "pose" },
        };

        private int _category = RidersCategory;
        private string _board;
        private string _rider;

        public void Open(IGameSession s)
        {
            _board = s.Profile.EquippedBoard;
            _rider = s.Profile.EquippedRider;
            s.PreviewBoard(_board);
            s.PreviewLook(s.Profile.Look.WithRider(RiderCatalog.Get(_rider)));
        }

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var profile = s.Profile;
            if (string.IsNullOrEmpty(_board) || string.IsNullOrEmpty(_rider)) Open(s);

            UiKit.EdgeShade(ui, new Rect(0f, 0f, 560f + safe.x, ui.H), true, new Color(0.02f, 0.05f, 0.13f, 0.8f));
            if (UiKit.Header(ui, "PERSONNALISATION")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, profile), s);

            // Catégories.
            float cx = safe.x + UiKit.Margin, cy = safe.y + 150f, cw = 330f, chH = 84f, cgap = 12f;
            for (int i = 0; i < Categories.Length; i++)
            {
                var c = Categories[i];
                var r = new Rect(cx, cy + i * (chH + cgap), cw, chH);
                var state = ui.Button("cat_" + i, r);
                bool active = i == _category;
                ui.Fill(r, active ? UiTheme.Blue : (state.Pressed ? UiTheme.PanelLight : UiTheme.Panel), 20f);
                if (!active) ui.Border(r, UiTheme.Stroke, 2f, 20f);
                Color label = active ? Color.white : (c.Available ? new Color(0.9f, 0.94f, 1f) : UiTheme.TextDim);
                UiKit.Icon(ui, new Rect(r.x + 18f, r.y + 18f, chH - 36f, chH - 36f), c.Icon, c.Available ? Color.white : UiTheme.TextDim);
                ui.Text(new Rect(r.x + chH + 4f, r.y, cw - chH - 10f, chH), c.Name, 36f, label, UiFont.Black);
                if (!c.Available)
                {
                    float tagW = ui.TextWidth("BIENTÔT", 20f, UiFont.Black) + 22f;
                    UiKit.Tag(ui, new Vector2(r.xMax - tagW - 10f, r.y - 10f), "BIENTÔT", UiTheme.Orange, UiTheme.Ink, 20f);
                    if (state.Clicked) fe.Toast(c.Name + " : bientôt disponible");
                }
                else if (state.Clicked && !active)
                {
                    _category = i;
                }
            }

            float cardY = cy + Categories.Length * (chH + cgap) + 6f;
            UiKit.ProfileCard(ui, new Rect(cx, Mathf.Min(cardY, safe.yMax - 36f - 132f), cw + 120f, 132f), profile);

            float pw = Mathf.Min(800f, safe.width * 0.44f);
            var panel = new Rect(safe.xMax - UiKit.Margin - pw, safe.y + 140f, pw, safe.yMax - 36f - (safe.y + 140f));
            UiKit.Panel(ui, panel, 32f);
            if (_category == RidersCategory) DrawRiders(ui, s, fe, panel);
            else DrawBoards(ui, s, fe, panel);
        }

        // ------------------------------------------------------------------ Riders

        private void DrawRiders(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel)
        {
            var profile = s.Profile;
            var riders = RiderCatalog.All;
            int owned = 0;
            foreach (var r in riders) if (profile.OwnsRider(r.Id)) owned++;
            float pw = panel.width;
            ui.Text(new Rect(panel.x + 34f, panel.y + 18f, pw - 68f, 60f), "RIDERS", 50f, Color.white, UiFont.Black);
            ui.Text(new Rect(panel.x + 34f, panel.y + 18f, pw - 68f, 60f), $"{owned}/{riders.Length}", 40f, UiTheme.Sky, UiFont.Black,
                    UiAlign.Right);

            const int columns = 4;
            float gx = panel.x + 26f, gy = panel.y + 92f, gw = pw - 52f, gap = 14f;
            float cellW = (gw - (columns - 1) * gap) / columns;
            float detailsH = 360f;
            int rows = (riders.Length + columns - 1) / columns;
            float cellH = Mathf.Min(cellW * 1.6f, (panel.yMax - detailsH - gy - (rows - 1) * gap - 60f) / rows);
            int level = profile.Level;
            for (int i = 0; i < riders.Length; i++)
            {
                var rider = riders[i];
                var r = new Rect(gx + (i % columns) * (cellW + gap), gy + (i / columns) * (cellH + gap), cellW, cellH);
                if (ui.Button("rider_" + rider.Id, r).Clicked && _rider != rider.Id)
                {
                    _rider = rider.Id;
                    s.PreviewLook(s.Profile.Look.WithRider(rider));
                }
                DrawRiderCell(ui, r, rider, profile, level, rider.Id == _rider);
            }
            float hintY = gy + rows * (cellH + gap);
            ui.Text(new Rect(gx, hintY, gw, 44f), "Touche un rider pour l'essayer.", 28f, UiTheme.TextDim, UiFont.SemiBold, UiAlign.Center);

            DrawRiderDetails(ui, s, fe, new Rect(panel.x + 26f, panel.yMax - detailsH, pw - 52f, detailsH - 22f), RiderCatalog.Get(_rider));
        }

        private static void DrawRiderCell(UiCanvas ui, Rect r, RiderDef rider, PlayerProfile profile, int level, bool selected)
        {
            bool owned = profile.OwnsRider(rider.Id);
            bool equipped = profile.EquippedRider == rider.Id;
            bool levelLocked = !owned && level < rider.UnlockLevel;
            Color rarity = UiTheme.RarityColor(rider.Rarity);

            ui.Fill(r, owned ? UiTheme.PanelLight : new Color(0.04f, 0.08f, 0.17f, 0.95f), 16f);
            ui.Fill(new Rect(r.x, r.y, r.width, r.height * 0.7f), UiCanvas.WithAlpha(rarity, 0.14f), 16f);
            // Portrait (Resources/UI/Riders, rendu par Tools/ArtGen/generate_rider_outfits.py --portraits).
            float nameH = 40f;
            var portrait = new Rect(r.x + 6f, r.y + 6f, r.width - 12f, r.height - nameH - 12f);
            ui.Image(portrait, "Riders/rider_" + rider.Id, levelLocked ? new Color(0.45f, 0.5f, 0.6f, 0.75f) : Color.white, UiFit.Cover, 12f);
            ui.Text(new Rect(r.x, r.yMax - nameH - 4f, r.width, nameH), rider.Name.ToUpperInvariant(), 30f,
                    owned ? Color.white : UiTheme.TextDim, UiFont.Black, UiAlign.Center);
            ui.Fill(new Rect(r.x + 10f, r.yMax - 8f, r.width - 20f, 4f), rarity, 2f);

            if (!owned)
            {
                var band = new Rect(r.x + 8f, portrait.yMax - 48f, r.width - 16f, 42f);
                ui.Fill(band, new Color(0.01f, 0.03f, 0.08f, 0.85f), 12f);
                if (levelLocked)
                {
                    UiKit.Icon(ui, new Rect(band.x + 8f, band.y + 7f, 28f, 28f), "lock", Color.white);
                    ui.Text(new Rect(band.x + 30f, band.y, band.width - 32f, band.height), "NIV. " + rider.UnlockLevel, 28f, Color.white,
                            UiFont.Black, UiAlign.Center);
                }
                else
                {
                    ui.Image(new Rect(band.x + 4f, band.y + 4f, 34f, 34f), "coin", Color.white, UiFit.Contain);
                    ui.Text(new Rect(band.x + 34f, band.y, band.width - 36f, band.height), ShortPrice(rider.PriceCoins), 28f,
                            UiTheme.Gold, UiFont.Black, UiAlign.Center);
                }
            }

            if (equipped) ui.Border(r, UiTheme.Gold, 5f, 16f);
            else if (selected) ui.Border(r, UiTheme.Sky, 4f, 16f);
            if (equipped)
            {
                var check = new Rect(r.xMax - 40f, r.y - 8f, 46f, 46f);
                ui.Fill(check, UiTheme.Gold, 23f);
                UiKit.Icon(ui, UiCanvas.Inset(check, 6f), "check_circle", UiTheme.Ink);
            }
        }

        private static void DrawRiderDetails(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, RiderDef rider)
        {
            var profile = s.Profile;
            ui.Fill(r, new Color(1f, 1f, 1f, 0.05f), 22f);
            float x = r.x + 26f, w = r.width - 52f;
            ui.Text(new Rect(x, r.y + 12f, w, 64f), rider.Name, 56f, Color.white, UiFont.Black);
            float nameW = ui.TextWidth(rider.Name, 56f, UiFont.Black);
            Color rarity = UiTheme.RarityColor(rider.Rarity);
            UiKit.Tag(ui, new Vector2(x + nameW + 22f, r.y + 24f), BoardCatalog.RarityName(rider.Rarity).ToUpperInvariant(),
                      UiCanvas.WithAlpha(rarity, 0.25f), rarity, 26f);
            // Couleurs de la tenue.
            for (int i = 0; i < 2; i++)
            {
                var dot = new Rect(x + w - 92f + i * 48f, r.y + 22f, 40f, 40f);
                ui.Fill(dot, Color.white, 20f);
                ui.Fill(UiCanvas.Inset(dot, 3f), Rgb(i == 0 ? rider.AccentColor : rider.BaseColor), 17f);
            }
            ui.Text(new Rect(x, r.y + 76f, w, 44f), rider.Description, 30f, UiTheme.TextDim, UiFont.SemiBold);
            UiKit.Icon(ui, new Rect(x, r.y + 126f, 34f, 34f), "goggles", UiTheme.Sky);
            ui.Text(new Rect(x + 44f, r.y + 120f, w - 44f, 44f), rider.Gear, 28f, UiTheme.Sky, UiFont.Bold);

            var button = new Rect(x, r.yMax - 106f, w, 92f);
            if (profile.OwnsRider(rider.Id))
            {
                if (profile.EquippedRider == rider.Id)
                {
                    UiKit.DrawButton(ui, button, "ÉQUIPÉ", "check_circle", UiButtonStyle.Secondary, false, false, 44f);
                }
                else if (UiKit.Button(ui, "rider_equip", button, "ÉQUIPER", null, UiButtonStyle.Primary, true, 48f))
                {
                    profile.EquipRider(rider.Id);
                    s.SaveProfile();
                    s.PreviewLook(s.Profile.Look.WithRider(rider));
                    fe.Toast(rider.Name + " équipé");
                }
                return;
            }

            string price = UiFormat.Number(rider.PriceCoins);
            switch (profile.CanBuy(rider))
            {
                case PlayerProfile.BuyResult.LevelTooLow:
                    UiKit.DrawButton(ui, button, "NIVEAU " + rider.UnlockLevel + " REQUIS", "lock", UiButtonStyle.Dark, false, false, 42f);
                    break;
                case PlayerProfile.BuyResult.NotEnoughCoins:
                    UiKit.DrawButton(ui, button, "DÉBLOQUER " + price, null, UiButtonStyle.Primary, false, false, 44f);
                    ui.Image(new Rect(button.xMax - 74f, button.y + 22f, 48f, 48f), "coin", new Color(1f, 1f, 1f, 0.6f), UiFit.Contain);
                    ui.Text(new Rect(x, button.y - 40f, w, 36f), "Pas assez de pièces : ramasse-en en descente", 26f, UiTheme.Orange, UiFont.Bold);
                    break;
                default:
                    if (UiKit.Button(ui, "rider_buy", button, "DÉBLOQUER " + price, null, UiButtonStyle.Primary, true, 46f)
                        && profile.Buy(rider) == PlayerProfile.BuyResult.Bought)
                    {
                        profile.EquipRider(rider.Id);
                        s.SaveProfile();
                        s.PreviewLook(s.Profile.Look.WithRider(rider));
                        fe.Toast(rider.Name + " débloqué et équipé !");
                    }
                    ui.Image(new Rect(button.xMax - 74f, button.y + 22f, 48f, 48f), "coin", Color.white, UiFit.Contain);
                    break;
            }
        }

        private static Color Rgb(uint rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        // ------------------------------------------------------------------ Snowboards

        private void DrawBoards(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel)
        {
            var profile = s.Profile;
            var boards = BoardCatalog.All;
            int owned = 0;
            foreach (var b in boards) if (profile.Owns(b.Id)) owned++;
            float pw = panel.width;
            ui.Text(new Rect(panel.x + 34f, panel.y + 18f, pw - 68f, 60f), "SNOWBOARDS", 50f, Color.white, UiFont.Black);
            ui.Text(new Rect(panel.x + 34f, panel.y + 18f, pw - 68f, 60f), $"{owned}/{boards.Length}", 40f, UiTheme.Sky, UiFont.Black,
                    UiAlign.Right);

            const int columns = 6;
            float gx = panel.x + 26f, gy = panel.y + 92f, gw = pw - 52f, gap = 12f;
            float cellW = (gw - (columns - 1) * gap) / columns;
            float detailsH = 250f;
            int rows = (boards.Length + columns - 1) / columns;
            float cellH = Mathf.Min(cellW * 2.3f, (panel.yMax - detailsH - gy - (rows - 1) * gap - 14f) / rows);
            int level = profile.Level;
            for (int i = 0; i < boards.Length; i++)
            {
                var b = boards[i];
                var r = new Rect(gx + (i % columns) * (cellW + gap), gy + (i / columns) * (cellH + gap), cellW, cellH);
                if (ui.Button("board_" + b.Id, r).Clicked && _board != b.Id)
                {
                    _board = b.Id;
                    s.PreviewBoard(b.Id);
                }
                DrawBoardCell(ui, r, b, profile, level, b.Id == _board);
            }

            DrawBoardDetails(ui, s, fe, new Rect(panel.x + 26f, panel.yMax - detailsH, pw - 52f, detailsH - 22f), BoardCatalog.Get(_board));
        }

        private static void DrawBoardCell(UiCanvas ui, Rect r, BoardDef b, PlayerProfile profile, int level, bool selected)
        {
            bool owned = profile.Owns(b.Id);
            bool equipped = profile.EquippedBoard == b.Id;
            bool levelLocked = !owned && level < b.UnlockLevel;
            Color rarity = UiTheme.RarityColor(b.Rarity);

            ui.Fill(r, owned ? UiTheme.PanelLight : new Color(0.04f, 0.08f, 0.17f, 0.95f), 16f);
            ui.Fill(new Rect(r.x, r.y, r.width, r.height * 0.6f), UiCanvas.WithAlpha(rarity, 0.12f), 16f);
            float bh = r.height - (owned ? 22f : 56f);
            float bw = bh * (200f / 720f);
            ui.Image(new Rect(r.center.x - bw * 0.5f, r.y + 10f, bw, bh - 10f), "Boards/board_" + b.Id,
                     levelLocked ? new Color(0.45f, 0.5f, 0.6f, 0.7f) : Color.white, UiFit.Contain);
            ui.Fill(new Rect(r.x + 10f, r.yMax - 8f, r.width - 20f, 4f), rarity, 2f);

            if (!owned)
            {
                var band = new Rect(r.x + 4f, r.yMax - 52f, r.width - 8f, 40f);
                ui.Fill(band, new Color(0.01f, 0.03f, 0.08f, 0.85f), 12f);
                if (levelLocked)
                {
                    UiKit.Icon(ui, new Rect(band.x + 6f, band.y + 6f, 28f, 28f), "lock", Color.white);
                    ui.Text(new Rect(band.x + 30f, band.y, band.width - 32f, band.height), "NIV. " + b.UnlockLevel, 26f, Color.white,
                            UiFont.Black, UiAlign.Center);
                }
                else
                {
                    bool gems = b.PriceGems > 0;
                    ui.Image(new Rect(band.x + 2f, band.y + 3f, 34f, 34f), gems ? "gem" : "coin", Color.white, UiFit.Contain);
                    ui.Text(new Rect(band.x + 34f, band.y, band.width - 36f, band.height), ShortPrice(gems ? b.PriceGems : b.PriceCoins), 26f,
                            gems ? UiTheme.Gem : UiTheme.Gold, UiFont.Black, UiAlign.Center);
                }
            }

            if (equipped) ui.Border(r, UiTheme.Gold, 5f, 16f);
            else if (selected) ui.Border(r, UiTheme.Sky, 4f, 16f);
            if (equipped)
            {
                var check = new Rect(r.xMax - 40f, r.y - 8f, 46f, 46f);
                ui.Fill(check, UiTheme.Gold, 23f);
                UiKit.Icon(ui, UiCanvas.Inset(check, 6f), "check_circle", UiTheme.Ink);
            }
        }

        private static string ShortPrice(int price) => price >= 10000 ? (price / 1000) + "k" : UiFormat.Number(price);

        private static void DrawBoardDetails(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, BoardDef b)
        {
            var profile = s.Profile;
            ui.Fill(r, new Color(1f, 1f, 1f, 0.05f), 22f);
            float x = r.x + 26f, w = r.width - 52f;
            ui.Text(new Rect(x, r.y + 12f, w, 64f), b.Name, 56f, Color.white, UiFont.Black);
            float nameW = ui.TextWidth(b.Name, 56f, UiFont.Black);
            Color rarity = UiTheme.RarityColor(b.Rarity);
            UiKit.Tag(ui, new Vector2(x + nameW + 22f, r.y + 24f), BoardCatalog.RarityName(b.Rarity).ToUpperInvariant(),
                      UiCanvas.WithAlpha(rarity, 0.25f), rarity, 26f);
            ui.Text(new Rect(x, r.y + 76f, w, 44f), b.Description, 30f, UiTheme.TextDim, UiFont.SemiBold);

            var button = new Rect(x, r.yMax - 106f, w, 92f);
            bool owned = profile.Owns(b.Id);
            if (owned)
            {
                if (profile.EquippedBoard == b.Id)
                {
                    UiKit.DrawButton(ui, button, "ÉQUIPÉE", "check_circle", UiButtonStyle.Secondary, false, false, 44f);
                }
                else if (UiKit.Button(ui, "board_equip", button, "ÉQUIPER", null, UiButtonStyle.Primary, true, 48f))
                {
                    profile.Equip(b.Id);
                    s.SaveProfile();
                    s.PreviewBoard(b.Id);
                    fe.Toast(b.Name + " équipée");
                }
                return;
            }

            var check = profile.CanBuy(b);
            bool gems = b.PriceGems > 0;
            string price = UiFormat.Number(gems ? b.PriceGems : b.PriceCoins);
            switch (check)
            {
                case PlayerProfile.BuyResult.LevelTooLow:
                    UiKit.DrawButton(ui, button, "NIVEAU " + b.UnlockLevel + " REQUIS", "lock", UiButtonStyle.Dark, false, false, 42f);
                    break;
                case PlayerProfile.BuyResult.NotEnoughCoins:
                case PlayerProfile.BuyResult.NotEnoughGems:
                    UiKit.DrawButton(ui, button, "ACHETER " + price, null, UiButtonStyle.Primary, false, false, 44f);
                    ui.Image(new Rect(button.xMax - 74f, button.y + 22f, 48f, 48f), gems ? "gem" : "coin", new Color(1f, 1f, 1f, 0.6f),
                             UiFit.Contain);
                    ui.Text(new Rect(x, button.y - 40f, w, 36f),
                            gems ? "Pas assez de gemmes : monte de niveau et réussis des succès" : "Pas assez de pièces : ramasse-en en descente",
                            26f, UiTheme.Orange, UiFont.Bold);
                    break;
                default:
                    if (UiKit.Button(ui, "board_buy", button, "ACHETER " + price, null, UiButtonStyle.Primary, true, 46f))
                    {
                        if (profile.Buy(b) == PlayerProfile.BuyResult.Bought)
                        {
                            profile.Equip(b.Id);
                            s.SaveProfile();
                            s.PreviewBoard(b.Id);
                            fe.Toast(b.Name + " achetée et équipée !");
                        }
                    }
                    ui.Image(new Rect(button.xMax - 74f, button.y + 22f, 48f, 48f), gems ? "gem" : "coin", Color.white, UiFit.Contain);
                    break;
            }
        }
    }
}
