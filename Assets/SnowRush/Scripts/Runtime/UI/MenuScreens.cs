using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Menus : accueil, choix du mode, cartes, records, succès, paramètres et crédits. Ce qui n'existe pas encore est
    /// affiché « BIENTÔT » et explique pourquoi, sans jamais simuler un achat ou une fonction absente. Les records
    /// affichés sont ceux de la carte choisie (<see cref="MapCatalog"/>).
    /// </summary>
    public sealed class MenuScreens
    {
        private static readonly Color Shade = new Color(0.02f, 0.05f, 0.13f, 0.88f);

        // ------------------------------------------------------------------ Accueil

        public void DrawMain(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var profile = s.Profile;
            float m = UiKit.Margin;
            float appear = Ease(Mathf.Clamp01(fe.PageTime / 0.3f));

            UiKit.EdgeShade(ui, new Rect(0f, 0f, 1000f + safe.x, ui.H), true, Shade);
            UiKit.EdgeShade(ui, new Rect(0f, ui.H - 360f, ui.W, 360f), false, new Color(0.02f, 0.05f, 0.13f, 0.75f));

            ui.Image(new Rect(safe.x + m - 14f, safe.y + 6f, 460f, 282f), "logo", Color.white, UiFit.Contain);
            fe.HandleTopBar(UiKit.TopBar(ui, profile), s);

            // Colonne de gauche.
            float slide = (1f - appear) * -80f;
            float x = safe.x + m + slide, y = safe.y + 304f, bw = 480f, bh = 100f, gap = 18f;
            if (MenuButton(ui, "main_maps", new Rect(x, y, bw, bh), "map", "MAPS")) fe.Navigate(MenuPage.Maps, s);
            if (MenuButton(ui, "main_shop", new Rect(x, y + (bh + gap), bw, bh), "cart", "BOUTIQUE")) fe.Navigate(MenuPage.Shop, s);
            if (MenuButton(ui, "main_custom", new Rect(x, y + 2f * (bh + gap), bw, bh), "hanger", "PERSONNALISATION",
                           CollectionScreen.Pending(s)))
                fe.Navigate(MenuPage.Customize, s);
            if (MenuButton(ui, "main_friends", new Rect(x, y + 3f * (bh + gap), bw, bh), "groups", "AMIS"))
                fe.ComingSoon("AMIS", "Défier tes amis et comparer vos records arrivera avec les comptes en ligne. " +
                                      "Pour l'instant, tes records sont gardés sur cet appareil.", "groups");

            UiKit.ProfileCard(ui, new Rect(x, safe.yMax - 36f - 132f, bw, 132f), profile);

            // Colonne de droite : mode et carte choisis, JOUER.
            var selected = ModeOf(s.Mode);
            var map = MapCatalog.Get(s.Map);
            float rw = 480f;
            float rx = safe.xMax - m - rw - slide;
            var card = new Rect(rx, safe.y + 304f, rw, 316f);
            var cardButton = ui.Button("main_mode", card);
            var face = cardButton.Pressed ? new Rect(card.x, card.y + 4f, card.width, card.height) : card;
            ui.Fill(new Rect(face.x, face.y + 8f, face.width, face.height), new Color(0f, 0.01f, 0.05f, 0.3f), 30f);
            ui.Image(face, selected.Wide, Color.white, UiFit.Cover, 30f);
            ui.Image(new Rect(face.x, face.y + face.height * 0.38f, face.width, face.height * 0.62f), "grad_v",
                     new Color(0.02f, 0.05f, 0.13f, 0.95f), UiFit.Stretch, 30f);
            ui.Border(face, new Color(1f, 1f, 1f, 0.35f), 3f, 30f);
            float modeTag = UiKit.Tag(ui, new Vector2(face.x + 22f, face.y + 20f), "MODE", UiTheme.Blue, Color.white, 26f);
            // Carte choisie : nom (raccourci si long) et pastille du niveau de la piste.
            float levelW = UiKit.LevelTagWidth(ui, map.Level, 24f);
            float mapRoom = face.width - 44f - modeTag - 12f - (levelW > 0f ? levelW + 10f : 0f);
            string mapText = UiFormat.Concat("CARTE ", map.Name);
            float mapSize = 26f;
            if (ui.TextWidth(mapText, mapSize, UiFont.Black) + mapSize * 1.1f > mapRoom) mapText = map.Name;
            float textW = ui.TextWidth(mapText, mapSize, UiFont.Black);
            if (textW + mapSize * 1.1f > mapRoom && textW > 0f) mapSize = Mathf.Max(18f, mapSize * (mapRoom - mapSize * 1.1f) / textW);
            float mapTag = UiKit.Tag(ui, new Vector2(face.x + 22f + modeTag + 12f, face.y + 20f), mapText, new Color(0.02f, 0.05f, 0.13f, 0.82f),
                                     UiTheme.Sky, mapSize);
            if (levelW > 0f)
                UiKit.LevelTag(ui, new Vector2(face.x + 22f + modeTag + 12f + mapTag + 10f, face.y + 20f + (mapSize * 1.5f - 36f) * 0.5f),
                               map.Level, 24f);
            ui.Text(new Rect(face.x + 26f, face.yMax - 142f, face.width - 52f, 76f), selected.Name, 70f, Color.white, UiFont.Black,
                    UiAlign.Left, UiTextFx.Shadow);
            ui.Text(new Rect(face.x + 26f, face.yMax - 74f, face.width - 52f, 46f),
                    UiFormat.Join("Record : ", profile.BestScoreFor(s.Map, s.Mode)), 32f, UiTheme.Gold, UiFont.ExtraBold);
            ui.Text(new Rect(face.x + 26f, face.yMax - 74f, face.width - 52f, 46f), "CHANGER", 30f, UiTheme.Sky, UiFont.Black, UiAlign.Right);
            if (cardButton.Clicked) fe.Navigate(MenuPage.Modes, s);

            // Au-dessus de la carte du mode : ce qui se récupère (pastille rouge quand quelque chose attend).
            float tileW = (rw - 2f * 18f) / 3f, tileY = card.y - 186f;
            if (EventTile(ui, "main_gifts", new Rect(rx, tileY, tileW, 168f), "gift", "CADEAUX", RewardsScreen.Pending(s)))
                fe.Navigate(MenuPage.Gifts, s);
            if (EventTile(ui, "main_missions", new Rect(rx + tileW + 18f, tileY, tileW, 168f), "missions", "MISSIONS",
                          MissionsScreen.Pending(s)))
                fe.Navigate(MenuPage.Missions, s);
            if (EventTile(ui, "main_road", new Rect(rx + 2f * (tileW + 18f), tileY, tileW, 168f), "trophy", "ROUTE", RoadScreen.Pending(s)))
                fe.Navigate(MenuPage.Road, s);

            var play = new Rect(rx, safe.yMax - 36f - 160f, rw, 160f);
            float pulse = 1f + 0.025f * Mathf.Sin(ui.Time * 4f);
            if (UiKit.Button(ui, "main_play", UiCanvas.Scale(play, pulse), "JOUER", "play", UiButtonStyle.Primary, true, 84f))
                s.StartRun();

            // Rangée du bas : records, succès, Premium.
            float bx0 = x + bw + 40f, bx1 = rx - 40f;
            float rowW = bx1 - bx0;
            float by = safe.yMax - 36f - 100f;
            bool compact = rowW < 3f * 210f + 2f * 22f;
            float itemW = compact ? 100f : Mathf.Min(300f, (rowW - 2f * 22f) / 3f);
            float startX = bx0 + (rowW - (3f * itemW + 2f * 22f)) * 0.5f;
            if (SmallButton(ui, "main_records", new Rect(startX, by, itemW, 100f), "leaderboard", compact ? null : "RECORDS"))
                fe.Navigate(MenuPage.Records, s);
            if (SmallButton(ui, "main_achievements", new Rect(startX + itemW + 22f, by, itemW, 100f), "trophy", compact ? null : "SUCCÈS"))
                fe.Navigate(MenuPage.Achievements, s);
            if (SmallButton(ui, "main_premium", new Rect(startX + 2f * (itemW + 22f), by, itemW, 100f), "premium", compact ? null : "PREMIUM"))
                fe.HandleTopBar(UiKit.TopBarAction.Premium, s);

            // Prochaine planche à viser : donne un objectif.
            var goal = NextGoal(profile);
            if (goal != null && !compact)
            {
                var r = new Rect(bx0 + (rowW - 520f) * 0.5f, by - 82f, 520f, 62f);
                ui.Fill(r, new Color(0.02f, 0.05f, 0.12f, 0.66f), 31f);
                ui.Text(r, goal, 28f, Color.white, UiFont.Bold, UiAlign.Center);
            }

            // Le rider, au centre : on le fait tourner au doigt dans tous les sens, on zoome (après les boutons, qui
            // gardent la priorité). L'aide ne s'affiche qu'au début, tant qu'on n'a jamais touché à un aperçu.
            float areaX0 = safe.x + m + bw + 24f, areaX1 = safe.xMax - m - rw - 24f;
            float areaY0 = safe.y + 150f, areaY1 = by - 96f;
            if (areaX1 - areaX0 > 120f && areaY1 - areaY0 > 200f)
                fe.Turntable.Update(ui, new Rect(areaX0, areaY0, areaX1 - areaX0, areaY1 - areaY0),
                                    !fe.Turntable.EverUsed && fe.PageTime > 1.5f);
        }

        private BoardDef _goalBoard;
        private int _goalMissing = int.MinValue;
        private string _goalText;

        /// <summary>Prochaine planche à viser (la moins chère qu'on n'a pas) ; texte gardé tant qu'il ne change pas.</summary>
        private string NextGoal(PlayerProfile profile)
        {
            BoardDef next = null;
            foreach (var b in BoardCatalog.All)
            {
                if (profile.Owns(b.Id) || b.PriceCoins <= 0) continue;
                if (next == null || b.PriceCoins < next.PriceCoins) next = b;
            }
            if (next == null) return null;
            int missing = Mathf.Max(0, next.PriceCoins - profile.Coins);
            if (next == _goalBoard && missing == _goalMissing) return _goalText;
            _goalBoard = next;
            _goalMissing = missing;
            return _goalText = missing > 0
                ? $"Encore {UiFormat.Number(missing)} pièces pour la planche « {next.Name} »"
                : $"Planche « {next.Name} » disponible en boutique !";
        }

        /// <summary>Grand bouton de menu : pastille d'icône bleue et libellé.</summary>
        private static bool MenuButton(UiCanvas ui, string id, Rect r, string icon, string label, int badge = 0)
        {
            var state = ui.Button(id, r);
            var face = state.Pressed ? new Rect(r.x + 6f, r.y + 4f, r.width, r.height) : r;
            ui.Fill(new Rect(face.x, face.y + 7f, face.width, face.height), new Color(0f, 0.01f, 0.05f, 0.3f), 24f);
            ui.Fill(face, state.Pressed ? UiTheme.PanelLight : UiTheme.Panel, 24f);
            ui.Border(face, UiTheme.Stroke, 2f, 24f);
            var pastille = new Rect(face.x + 14f, face.y + 14f, face.height - 28f, face.height - 28f);
            ui.Fill(pastille, UiTheme.Blue, 18f);
            UiKit.Icon(ui, UiCanvas.Inset(pastille, 13f), icon, Color.white);
            float room = face.xMax - 64f - (pastille.xMax + 22f);
            float size = Mathf.Min(46f, 46f * room / Mathf.Max(1f, ui.TextWidth(label, 46f, UiFont.Black)));
            ui.Text(new Rect(pastille.xMax + 22f, face.y, room, face.height), label, size, Color.white, UiFont.Black);
            UiKit.Icon(ui, new Rect(face.xMax - 54f, face.center.y - 20f, 40f, 40f), "chevron_right", UiTheme.Sky);
            if (badge > 0) UiKit.Badge(ui, new Vector2(face.xMax - 10f, face.y + 10f), badge);
            return state.Clicked;
        }

        /// <summary>
        /// Tuile illustrée de l'accueil (cadeaux, missions, route) : image, libellé et pastille rouge avec le nombre de choses
        /// à récupérer ; l'image se balance doucement quand quelque chose attend.
        /// </summary>
        private static bool EventTile(UiCanvas ui, string id, Rect r, string image, string label, int badge)
        {
            var state = ui.Button(id, r);
            var face = state.Pressed ? new Rect(r.x, r.y + 4f, r.width, r.height) : r;
            ui.Fill(new Rect(face.x, face.y + 7f, face.width, face.height), new Color(0f, 0.01f, 0.05f, 0.3f), 24f);
            ui.Fill(face, state.Pressed ? UiTheme.PanelLight : UiTheme.Panel, 24f);
            ui.Border(face, badge > 0 ? UiCanvas.WithAlpha(UiTheme.Yellow, 0.7f) : UiTheme.Stroke, badge > 0 ? 3f : 2f, 24f);
            var imageRect = UiCanvas.Centered(new Vector2(face.center.x, face.y + 66f), 104f, 104f);
            if (badge > 0)
            {
                ui.Image(UiCanvas.Scale(imageRect, 1.5f), "glow", new Color(1f, 0.85f, 0.4f, 0.35f), UiFit.Stretch);
                ui.PushRotation(Mathf.Sin(ui.Time * 6f) * 7f * Mathf.Max(0f, Mathf.Sin(ui.Time * 1.6f)), imageRect.center);
            }
            ui.Image(imageRect, image, Color.white, UiFit.Contain);
            if (badge > 0) ui.PopRotation();
            UiKit.FitText(ui, new Rect(face.x + 8f, face.yMax - 50f, face.width - 16f, 40f), label, 30f, Color.white, UiFont.Black,
                          UiAlign.Center);
            if (badge > 0) UiKit.Badge(ui, new Vector2(face.xMax - 10f, face.y + 10f), badge);
            return state.Clicked;
        }

        private static bool SmallButton(UiCanvas ui, string id, Rect r, string icon, string label)
            => UiKit.Button(ui, id, r, label, icon, UiButtonStyle.Dark, true, 36f);

        // ------------------------------------------------------------------ Choix du mode

        private struct ModeInfo
        {
            /// <summary>Image de l'écran des modes (presque carrée) et sa version large pour la carte de l'accueil.</summary>
            public string Name, Image, Wide, Description;
            public bool Available;
            /// <summary>Mode de jeu correspondant (modes disponibles seulement).</summary>
            public GameMode Mode;
        }

        private static readonly ModeInfo[] Modes =
        {
            new ModeInfo { Name = "DESCENTE", Image = "card_descente", Wide = "card_descente_wide",
                           Description = "Figures et pièces jusqu'à la ligne d'arrivée", Available = true, Mode = GameMode.Descente },
            new ModeInfo { Name = "SANS FIN", Image = "card_endless", Wide = "card_endless_wide",
                           Description = "Une piste infinie, de plus en plus rapide. 3 vies.", Available = true, Mode = GameMode.Endless },
            new ModeInfo { Name = "SNOWPARK", Image = "card_snowpark", Wide = "card_snowpark_wide",
                           Description = "Modules, rails et sauts à enchaîner" },
            new ModeInfo { Name = "FREERIDE", Image = "card_freeride", Wide = "card_freeride_wide",
                           Description = "Hors-piste en poudreuse, zones à explorer" },
        };

        private static ModeInfo ModeOf(GameMode mode)
        {
            foreach (var m in Modes)
                if (m.Available && m.Mode == mode) return m;
            return Modes[0];
        }

        /// <summary>Choisit un mode ; prévient si la scène ne le contient pas (scène générée avant ce mode).</summary>
        private static bool TrySelect(IGameSession s, FrontEnd fe, ModeInfo mode)
        {
            if (s.SelectMode(mode.Mode)) return true;
            fe.Toast("Mode " + mode.Name + " absent de cette scène : relancez Snow Rush > Setup > 2 dans Unity");
            return false;
        }

        public void DrawModes(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.72f));
            if (UiKit.Header(ui, "CHOISIR UN MODE", UiFormat.Concat("CARTE ", MapCatalog.Get(s.Map).Name))) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, s.Profile), s);

            float gap = 30f;
            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1780f);
            float cw = (total - 3f * gap) / 4f;
            float ch = Mathf.Min(cw * 1.75f, safe.yMax - 156f - (safe.y + 160f));
            float x0 = ui.W * 0.5f - total * 0.5f, y0 = safe.y + 156f;
            for (int i = 0; i < Modes.Length; i++)
            {
                var mode = Modes[i];
                float appear = Ease(Mathf.Clamp01((fe.PageTime - i * 0.06f) / 0.3f));
                var r = new Rect(x0 + i * (cw + gap), y0 + 50f * (1f - appear), cw, ch);
                DrawModeCard(ui, s, fe, r, mode);
            }

            if (UiKit.Button(ui, "modes_settings", new Rect(safe.x + UiKit.Margin, safe.yMax - 36f - 96f, 380f, 96f), "PARAMÈTRES",
                             "settings", UiButtonStyle.Dark, true, 38f))
                fe.Navigate(MenuPage.Settings, s);
        }

        private static void DrawModeCard(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, ModeInfo mode)
        {
            // Le bouton JOUER est dans la carte : la zone qui choisit le mode s'arrête au-dessus (sinon la carte capte
            // l'appui et JOUER ne répond jamais).
            var play = new Rect(r.x + 24f, r.yMax - 102f, r.width - 48f, 80f);
            var hit = mode.Available ? new Rect(r.x, r.y, r.width, play.y - 8f - r.y) : r;
            var state = ui.Button(UiFormat.Concat("mode_", mode.Name), hit);
            bool selected = mode.Available && s.Mode == mode.Mode;
            UiKit.Panel(ui, r, 30f, UiTheme.PanelSolid);
            float imageH = r.height * 0.5f;
            var image = new Rect(r.x + 10f, r.y + 10f, r.width - 20f, imageH);
            ui.Image(image, mode.Image, mode.Available ? Color.white : new Color(0.55f, 0.6f, 0.7f), UiFit.Cover, 24f);
            if (selected)
            {
                ui.Border(r, UiTheme.Yellow, 4f, 30f);
                UiKit.Tag(ui, new Vector2(image.x + 16f, image.y + 16f), "SÉLECTIONNÉ", UiTheme.Yellow, UiTheme.Ink, 26f);
            }
            else if (mode.Available)
            {
                UiKit.Tag(ui, new Vector2(image.x + 16f, image.y + 16f), "DISPONIBLE", UiTheme.Green, UiTheme.Ink, 26f);
            }
            else
            {
                UiKit.Tag(ui, new Vector2(image.x + 16f, image.y + 16f), "BIENTÔT", UiTheme.PanelLight, Color.white, 26f);
                var lockR = UiCanvas.Centered(image.center, 96f, 96f);
                ui.Fill(lockR, new Color(0.02f, 0.05f, 0.12f, 0.75f), 48f);
                UiKit.Icon(ui, UiCanvas.Inset(lockR, 22f), "lock", Color.white);
            }

            float x = r.x + 24f, w = r.width - 48f, y = image.yMax + 10f;
            ui.Text(new Rect(x, y, w, 64f), mode.Name, 56f, Color.white, UiFont.Black);
            y += 60f;
            y += UiKit.Paragraph(ui, new Rect(x, y, w, 0f), mode.Description, 28f, UiTheme.TextDim);
            if (mode.Available)
            {
                var p = s.Profile;
                ui.Text(new Rect(x, y + 4f, w, 38f), UiFormat.Join("Record : ", p.BestScoreFor(s.Map, mode.Mode)), 30f, UiTheme.Gold,
                        UiFont.ExtraBold);
                string second = mode.Mode == GameMode.Endless
                    ? UiFormat.Concat("Plus longue distance : ", BestDistanceText(p.BestDistanceFor(s.Map)))
                    : UiFormat.Concat("Meilleur temps : ", UiFormat.Time(p.BestTimeFor(s.Map)));
                ui.Text(new Rect(x, y + 40f, w, 38f), second, 30f, Color.white, UiFont.Bold);
                if (UiKit.Button(ui, UiFormat.Concat("mode_play_", mode.Name), play, "JOUER", "play", UiButtonStyle.Primary, true, 44f))
                {
                    if (TrySelect(s, fe, mode)) s.StartRun();
                }
                else if (state.Clicked && TrySelect(s, fe, mode))
                {
                    if (!selected) fe.Toast("Mode " + mode.Name + " choisi");
                    fe.Back(s);
                }
            }
            else if (state.Clicked)
            {
                fe.Toast("Le mode " + mode.Name + " est en préparation");
            }
        }

        // ------------------------------------------------------------------ Cartes

        public void DrawMaps(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.72f));
            if (UiKit.Header(ui, "MAPS")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, s.Profile), s);

            var maps = MapCatalog.All;
            // Deux colonnes jusqu'à 4 cartes, puis quatre (grandes cartes en haut, petites pistes dessinées en dessous).
            int columns = maps.Length > 4 ? 4 : 2, rows = (maps.Length + columns - 1) / columns;
            float gap = columns > 2 ? 24f : 34f;
            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, columns > 2 ? 1760f : 1500f);
            float cw = (total - gap * (columns - 1)) / columns;
            float x0 = ui.W * 0.5f - total * 0.5f, y0 = safe.y + 170f;
            float ch = Mathf.Min(cw * 0.6f + 96f, (safe.yMax - 40f - y0 - gap * (rows - 1)) / rows);
            for (int i = 0; i < maps.Length; i++)
            {
                float appear = Ease(Mathf.Clamp01((fe.PageTime - i * 0.05f) / 0.3f));
                var r = new Rect(x0 + (i % columns) * (cw + gap), y0 + (i / columns) * (ch + gap) + 40f * (1f - appear), cw, ch);
                DrawMapCard(ui, s, fe, r, maps[i]);
            }
        }

        /// <summary>Carte : image, nom, présentation, record du mode choisi ; « BIENTÔT » si elle n'existe pas encore.</summary>
        private static void DrawMapCard(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, MapDef map)
        {
            var state = ui.Button(UiFormat.Join("map_", (int)map.Id), r);
            bool selected = map.Available && s.Map == map.Id;
            // Tailles de texte à l'échelle de la carte (deux ou quatre colonnes).
            float k = Mathf.Clamp(r.width / 733f, 0.55f, 1f);
            float tagSize = Mathf.Max(21f, 26f * k);
            UiKit.Panel(ui, r, 28f, UiTheme.PanelSolid);
            var image = new Rect(r.x + 10f, r.y + 10f, r.width - 20f, r.height - 106f);
            ui.Image(image, map.Image, map.Available ? Color.white : new Color(0.55f, 0.6f, 0.7f), UiFit.Cover, 22f);
            float x = r.x + 28f * k, w = r.width - 56f * k;
            UiKit.FitText(ui, new Rect(x, image.yMax + 6f, w, 54f), map.Name, Mathf.Max(34f, 48f * k), Color.white);
            UiKit.FitText(ui, new Rect(x, image.yMax + 52f, w, 40f), map.Info, Mathf.Max(22f, 28f * k), UiTheme.TextDim,
                          UiFont.SemiBold);
            // Niveau de la piste, en haut à droite de l'image.
            if (map.Level != PisteLevel.None)
            {
                float lw = UiKit.LevelTagWidth(ui, map.Level, tagSize);
                UiKit.LevelTag(ui, new Vector2(image.xMax - 16f - lw, image.y + 16f), map.Level, tagSize);
            }

            if (!map.Available)
            {
                UiKit.Tag(ui, new Vector2(image.x + 16f, image.y + 16f), "BIENTÔT", UiTheme.PanelLight, Color.white, tagSize);
                var lockR = UiCanvas.Centered(image.center, 90f, 90f);
                ui.Fill(lockR, new Color(0.02f, 0.05f, 0.12f, 0.75f), 45f);
                UiKit.Icon(ui, UiCanvas.Inset(lockR, 21f), "lock", Color.white);
                if (state.Clicked) fe.Toast("Cette carte est en préparation");
                return;
            }

            float tag = selected
                ? UiKit.Tag(ui, new Vector2(image.x + 16f, image.y + 16f), "SÉLECTIONNÉE", UiTheme.Yellow, UiTheme.Ink, tagSize)
                : UiKit.Tag(ui, new Vector2(image.x + 16f, image.y + 16f), "DISPONIBLE", UiTheme.Green, UiTheme.Ink, tagSize);
            if (map.ForceNight && k > 0.8f) // cartes étroites : la ligne de présentation le dit déjà
                UiKit.Tag(ui, new Vector2(image.x + 16f + tag + 10f, image.y + 16f), "TOUJOURS DE NUIT", new Color(0.02f, 0.05f, 0.13f, 0.85f),
                          UiTheme.Sky, tagSize);
            if (selected) ui.Border(r, UiTheme.Yellow, 4f, 28f);

            // Record de la carte dans le mode choisi, en bas de l'image.
            var p = s.Profile;
            bool endless = s.Mode == GameMode.Endless;
            int best = p.BestScoreFor(map.Id, s.Mode);
            string second = endless ? BestDistanceText(p.BestDistanceFor(map.Id)) : UiFormat.Time(p.BestTimeFor(map.Id));
            ui.Image(new Rect(image.x, image.yMax - 76f, image.width, 76f), "grad_v", new Color(0.02f, 0.05f, 0.13f, 0.9f),
                     UiFit.Stretch, 22f);
            float recordSize = Mathf.Max(20f, 30f * k);
            ui.Text(new Rect(image.x + 18f, image.yMax - 62f, image.width - 36f, 50f),
                    best > 0 ? UiFormat.Join(endless ? "SANS FIN  Record : " : "DESCENTE  Record : ", best)
                        : endless ? "SANS FIN  Record : --" : "DESCENTE  Record : --", recordSize,
                    UiTheme.Gold, UiFont.ExtraBold);
            ui.Text(new Rect(image.x + 18f, image.yMax - 62f, image.width - 36f, 50f), second, recordSize, Color.white, UiFont.Bold,
                    UiAlign.Right);

            if (!state.Clicked) return;
            if (s.SelectMap(map.Id))
            {
                if (!selected) fe.Toast("Carte " + map.Name + " choisie");
                fe.Back(s);
            }
            else
            {
                fe.Toast("Carte " + map.Name + " absente de cette scène : relancez Snow Rush > Setup > 2 dans Unity");
            }
        }

        private static string BestDistanceText(float meters) => meters > 0f ? UiFormat.Distance(meters) : "--";

        private readonly (string icon, string label, string value, Color color)[] _recordRows = new (string, string, string, Color)[14];

        // ------------------------------------------------------------------ Records

        public void DrawRecords(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.72f));
            if (UiKit.Header(ui, "RECORDS", UiFormat.Concat("CARTE ", MapCatalog.Get(s.Map).Name))) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, p), s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1600f);
            var panel = new Rect(ui.W * 0.5f - total * 0.5f, safe.y + 160f, total, Mathf.Min(720f, safe.yMax - 40f - (safe.y + 160f)));
            UiKit.Panel(ui, panel, 34f);
            float colW = (panel.width - 3f * 36f) / 2f, rowH = 76f, gap = 14f;
            string bestTrick = string.IsNullOrEmpty(p.BestTrickName) ? "--" : p.BestTrickName;
            // Lignes réécrites à chaque image dans le même tableau (rien d'alloué) ; valeurs tirées des caches de UiFormat.
            var rows = _recordRows;
            rows[0] = ("trophy", "Record Descente", UiFormat.Number(p.BestScoreFor(s.Map, GameMode.Descente)), UiTheme.Yellow);
            rows[1] = ("timer", "Meilleur temps", UiFormat.Time(p.BestTimeFor(s.Map)), UiTheme.Sky);
            rows[2] = ("all_inclusive", "Record Sans fin", UiFormat.Number(p.BestScoreFor(s.Map, GameMode.Endless)), UiTheme.Yellow);
            rows[3] = ("trending", "Plus longue distance", BestDistanceText(p.BestDistanceFor(s.Map)), UiTheme.Sky);
            rows[4] = ("fire", "Meilleur combo", UiFormat.Join("x", Mathf.Max(1, p.BestCombo)), UiTheme.Orange);
            rows[5] = ("star", "Meilleure figure", bestTrick, UiTheme.Yellow);
            rows[6] = ("restart", "Plus grande rotation", p.BestSpin > 0 ? UiFormat.Join(null, p.BestSpin, "°") : "--", UiTheme.Sky);
            rows[7] = ("replay", "Plus de flips", UiFormat.Flips(p.BestFlips), UiTheme.Gem);
            rows[8] = ("speed", "Vitesse max", UiFormat.Join(null, Mathf.RoundToInt(p.BestSpeedKmh), " km/h"), UiTheme.Red);
            rows[9] = ("finish", "Descentes terminées", UiFormat.Number(p.RunsFinished), UiTheme.Green);
            rows[10] = ("coin", "Pièces ramassées", UiFormat.Number(p.TotalCoins), UiTheme.Gold);
            rows[11] = ("bolt", "Figures réussies", UiFormat.Number(p.TotalTricks), UiTheme.Sky);
            rows[12] = ("place", "Distance totale", UiFormat.Distance(p.TotalDistance), UiTheme.Sky);
            rows[13] = ("medal", "Niveau", UiFormat.Number(Levels.LevelFromXp(p.Xp)), UiTheme.Blue);
            int perCol = (rows.Length + 1) / 2;
            rowH = Mathf.Min(rowH, (panel.height - 72f - (perCol - 1) * gap) / perCol);
            for (int i = 0; i < rows.Length; i++)
            {
                int col = i / perCol, row = i % perCol;
                var r = new Rect(panel.x + 36f + col * (colW + 36f), panel.y + 36f + row * (rowH + gap), colW, rowH);
                UiKit.StatRow(ui, r, rows[i].icon, rows[i].label, rows[i].value, rows[i].color);
            }
            ui.Text(new Rect(panel.x, panel.yMax + 10f, panel.width, 40f),
                    "4 premiers records : carte choisie dans MAPS · gardés sur cet appareil · classement en ligne bientôt", 28f,
                    UiTheme.TextDim, UiFont.SemiBold, UiAlign.Center);
        }

        // ------------------------------------------------------------------ Succès

        public void DrawAchievements(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.72f));
            var all = Achievements.All;
            if (UiKit.Header(ui, "SUCCÈS", UiFormat.Ratio(p.UnlockedAchievements.Count, all.Length), "trophy")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, p), s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1720f);
            float colGap = 28f, gap = 12f;
            float colW = (total - colGap) / 2f;
            int perCol = (all.Length + 1) / 2;
            float top = safe.y + 150f;
            float rowH = Mathf.Min(104f, (safe.yMax - 30f - top - (perCol - 1) * gap) / perCol);
            float x0 = ui.W * 0.5f - total * 0.5f;
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                bool done = p.UnlockedAchievements.Contains(a.Id);
                int progress = Mathf.Min(a.Progress(p), a.Target);
                var r = new Rect(x0 + (i / perCol) * (colW + colGap), top + (i % perCol) * (rowH + gap), colW, rowH);
                ui.Fill(r, done ? new Color(0.1f, 0.24f, 0.2f, 0.88f) : UiTheme.Panel, 22f);
                ui.Border(r, done ? UiCanvas.WithAlpha(UiTheme.Green, 0.6f) : UiTheme.Stroke, 2f, 22f);
                var circle = new Rect(r.x + 12f, r.y + 12f, rowH - 24f, rowH - 24f);
                ui.Fill(circle, done ? UiTheme.Green : UiTheme.BlueDark, circle.height * 0.5f);
                UiKit.IconOrImage(ui, UiCanvas.Inset(circle, circle.height * 0.22f), a.Icon, Color.white);

                float tx = circle.xMax + 18f, tw = r.xMax - tx - 150f;
                ui.Text(new Rect(tx, r.y + 6f, tw, rowH * 0.46f), a.Name, rowH * 0.34f, Color.white, UiFont.Black);
                ui.Text(new Rect(tx, r.y + rowH * 0.42f, tw, rowH * 0.32f), a.Description, rowH * 0.25f, UiTheme.TextDim, UiFont.SemiBold);
                if (!done)
                {
                    UiKit.Bar(ui, new Rect(tx, r.yMax - 20f, tw - 110f, 10f), progress / (float)a.Target, UiTheme.Sky);
                    ui.Text(new Rect(tx + tw - 104f, r.yMax - 32f, 104f, 34f),
                            UiFormat.Concat(UiFormat.Concat(ShortNumber(progress), "/"), ShortNumber(a.Target)), 24f,
                            UiTheme.TextDim, UiFont.Bold, UiAlign.Right);
                }
                ui.Image(new Rect(r.xMax - 136f, r.center.y - 24f, 48f, 48f), "gem", done ? new Color(1f, 1f, 1f, 0.5f) : Color.white,
                         UiFit.Contain);
                ui.Text(new Rect(r.xMax - 86f, r.y, 70f, rowH), UiFormat.Join("+", a.Gems), 34f, UiTheme.Gem, UiFont.Black, UiAlign.Right);
                if (done) UiKit.Icon(ui, new Rect(circle.xMax - 30f, circle.yMax - 30f, 36f, 36f), "check_circle", UiTheme.Yellow);
            }
        }

        private static string ShortNumber(int n) => n >= 10000 ? UiFormat.Join(null, n / 1000, "k") : UiFormat.Number(n);

        // ------------------------------------------------------------------ Paramètres

        public void DrawSettings(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.78f));
            if (UiKit.Header(ui, "PARAMÈTRES")) fe.Back(s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1280f);
            var names = s.QualityNames;
            bool hasQuality = names != null && names.Length > 0;
            int rows = hasQuality ? 8 : 7;
            // Hauteur des lignes : tout tient à l'écran avec les boutons du bas (1080 unités de haut).
            float rowH = Mathf.Min(104f, (safe.height - 150f - 60f - 30f - 96f - 60f) / rows);
            float panelH = 2f * 30f + rowH * rows;
            var panel = new Rect(ui.W * 0.5f - total * 0.5f, safe.y + 150f, total, panelH);
            UiKit.Panel(ui, panel, 34f);
            float x = panel.x + 44f, labelW = 470f, cx = x + labelW, cw = panel.xMax - 44f - cx;
            float y = panel.y + 30f;
            bool changed = false;

            // Qualité graphique.
            if (hasQuality)
            {
                Label(ui, x, y, rowH, "Qualité graphique");
                int current = p.Quality >= 0 && p.Quality < names.Length ? p.Quality : Mathf.Clamp(s.QualityLevel, 0, names.Length - 1);
                int pick = Segmented(ui, "set_quality", new Rect(cx, y + 14f, cw, rowH - 28f), names, current);
                if (pick != current)
                {
                    p.Quality = pick;
                    changed = true;
                }
                y += rowH;
            }

            Label(ui, x, y, rowH, "Sensibilité de la direction");
            int percent = Mathf.RoundToInt(p.Sensitivity * 100f);
            var minus = new Rect(cx, y + 14f, rowH - 28f, rowH - 28f);
            var plus = new Rect(cx + cw - (rowH - 28f), y + 14f, rowH - 28f, rowH - 28f);
            if (UiKit.IconButton(ui, "set_sens_minus", minus, "chevron_left") && percent > 50) { p.Sensitivity = (percent - 10) / 100f; changed = true; }
            if (UiKit.IconButton(ui, "set_sens_plus", plus, "chevron_right") && percent < 200) { p.Sensitivity = (percent + 10) / 100f; changed = true; }
            var track = new Rect(minus.xMax + 24f, y + rowH * 0.5f - 9f, plus.x - minus.xMax - 48f, 18f);
            UiKit.Bar(ui, track, (p.Sensitivity - 0.5f) / 1.5f, UiTheme.Sky);
            ui.Text(new Rect(track.x, y - 4f, track.width, 40f), UiFormat.Join(null, Mathf.RoundToInt(p.Sensitivity * 100f), " %"), 30f, Color.white,
                    UiFont.Black, UiAlign.Center);
            y += rowH;

            // Jour / nuit : selon l'heure du téléphone, ou toujours l'un des deux.
            string moment = s.DayMoment;
            Label(ui, x, y, rowH, "Jour / nuit", moment != null ? UiFormat.Concat("Maintenant : ", moment) : null);
            int dayNight = (int)p.DayNight;
            int dayPick = Segmented(ui, "set_daynight", new Rect(cx, y + 14f, cw, rowH - 28f), DayCycle.ModeLabels, dayNight);
            if (dayPick != dayNight) { p.DayNight = (TimeOfDayMode)dayPick; changed = true; }
            y += rowH;

            Label(ui, x, y, rowH, "Volume des sons");
            int sound = Mathf.Clamp(p.SoundLevel, 0, SoundLabels.Length - 1);
            int soundPick = Segmented(ui, "set_sound", new Rect(cx, y + 14f, cw, rowH - 28f), SoundLabels, sound);
            if (soundPick != sound) { p.SoundLevel = soundPick; changed = true; }
            y += rowH;

            Label(ui, x, y, rowH, "Caméra");
            int view = Segmented(ui, "set_camera", new Rect(cx, y + 14f, cw, rowH - 28f), CameraLabels, p.CameraView);
            if (view != p.CameraView) { p.CameraView = view; changed = true; }
            y += rowH;

            Label(ui, x, y, rowH, "Inverser les flips (avant / arrière)");
            if (Toggle(ui, "set_invert", new Rect(cx, y + 18f, 150f, rowH - 36f), p.InvertFlip)) { p.InvertFlip = !p.InvertFlip; changed = true; }
            y += rowH;

            Label(ui, x, y, rowH, "Lampe frontale", "La nuit, devant le rider");
            if (Toggle(ui, "set_headlamp", new Rect(cx, y + 18f, 150f, rowH - 36f), p.Headlamp)) { p.Headlamp = !p.Headlamp; changed = true; }
            y += rowH;

            Label(ui, x, y, rowH, "Afficher les FPS");
            if (Toggle(ui, "set_fps", new Rect(cx, y + 18f, 150f, rowH - 36f), p.ShowFps)) { p.ShowFps = !p.ShowFps; changed = true; }

            if (changed)
            {
                s.ApplySettings();
                s.SaveProfile();
            }

            float by = panel.yMax + 30f;
            if (UiKit.Button(ui, "set_credits", new Rect(panel.x, by, 360f, 96f), "CRÉDITS", "info", UiButtonStyle.Dark, true, 38f))
                fe.Navigate(MenuPage.Credits, s);
            if (UiKit.Button(ui, "set_reset", new Rect(panel.xMax - 460f, by, 460f, 96f), "RÉINITIALISER", "restart", UiButtonStyle.Danger,
                             true, 38f))
                fe.ConfirmReset();
            ui.Text(new Rect(panel.x + 380f, by, panel.width - 860f, 96f), UiFormat.Concat("Snow Rush ", s.Version), 28f, UiTheme.TextDim,
                    UiFont.SemiBold,
                    UiAlign.Center);
        }

        /// <summary>Niveaux de <see cref="PlayerProfile.SoundLevel"/>.</summary>
        private static readonly string[] SoundLabels = { "COUPÉ", "FAIBLE", "MOYEN", "FORT" };

        /// <summary>Vues de <see cref="PlayerProfile.CameraView"/>.</summary>
        private static readonly string[] CameraLabels = { "NORMALE", "PROCHE", "LARGE" };

        private static void Label(UiCanvas ui, float x, float y, float h, string text, string hint = null)
        {
            if (string.IsNullOrEmpty(hint))
            {
                ui.Text(new Rect(x, y, 470f, h), text, 36f, Color.white, UiFont.Bold);
                return;
            }
            ui.Text(new Rect(x, y + h * 0.12f, 470f, h * 0.5f), text, 36f, Color.white, UiFont.Bold);
            ui.Text(new Rect(x, y + h * 0.56f, 470f, h * 0.34f), hint, 26f, UiTheme.TextDim, UiFont.SemiBold);
        }

        /// <summary>Choix exclusif (segments) ; renvoie l'index choisi.</summary>
        private static int Segmented(UiCanvas ui, string id, Rect r, string[] options, int current)
        {
            int n = Mathf.Min(options.Length, 6);
            float w = r.width / n;
            ui.Fill(r, new Color(0.01f, 0.03f, 0.09f, 0.75f), r.height * 0.3f);
            int result = current;
            for (int i = 0; i < n; i++)
            {
                var cell = new Rect(r.x + i * w + 4f, r.y + 4f, w - 8f, r.height - 8f);
                var state = ui.Button(UiFormat.Join(UiFormat.Concat(id, "_"), i), cell);
                bool on = i == current;
                if (on) ui.Fill(cell, UiTheme.Blue, cell.height * 0.28f);
                else if (state.Pressed) ui.Fill(cell, UiTheme.PanelLight, cell.height * 0.28f);
                string label = UiFormat.Upper(options[i]);
                float size = Mathf.Min(30f, cell.height * 0.42f);
                float tw = ui.TextWidth(label, size, UiFont.Black);
                if (tw > cell.width - 16f) size *= (cell.width - 16f) / tw;
                ui.Text(cell, label, size, on ? Color.white : UiTheme.TextDim, UiFont.Black, UiAlign.Center);
                if (state.Clicked) result = i;
            }
            return result;
        }

        /// <summary>Interrupteur ; renvoie vrai quand il est touché.</summary>
        private static bool Toggle(UiCanvas ui, string id, Rect r, bool on)
        {
            var state = ui.Button(id, r);
            ui.Fill(r, on ? UiTheme.Green : new Color(0.2f, 0.25f, 0.34f), r.height * 0.5f);
            float k = r.height - 10f;
            var knob = new Rect(on ? r.xMax - 5f - k : r.x + 5f, r.y + 5f, k, k);
            ui.Fill(knob, Color.white, k * 0.5f);
            ui.Text(new Rect(r.xMax + 20f, r.y, 200f, r.height), on ? "OUI" : "NON", 32f, on ? UiTheme.Green : UiTheme.TextDim, UiFont.Black);
            return state.Clicked;
        }

        // ------------------------------------------------------------------ Crédits

        public void DrawCredits(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.82f));
            if (UiKit.Header(ui, "CRÉDITS")) fe.Back(s);
            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1400f);
            var panel = new Rect(ui.W * 0.5f - total * 0.5f, safe.y + 160f, total, Mathf.Min(720f, safe.yMax - 40f - (safe.y + 160f)));
            UiKit.Panel(ui, panel, 34f);
            // Liste faite une fois (la version ne change pas pendant le jeu) : rien de recréé à chaque image.
            _credits ??= new[]
            {
                ("Snow Rush", "Jeu de snowboard en développement. Version " + s.Version + "."),
                ("Rider", "Modèle 3D du rider créé avec Meshy (meshy.ai), CC BY 4.0."),
                ("Police", "Barlow Condensed, par Jeremy Tribby, SIL Open Font License 1.1."),
                ("Icônes", "Material Icons, par Google, licence Apache 2.0."),
                ("Illustrations", "Logo, fonds d'écran, cartes, icônes illustrées et trois planches : créés pour le projet."),
                ("Ciel et textures", "Poly Haven (polyhaven.com), CC0."),
                ("Sons", "Calculés par le jeu au lancement : aucun enregistrement extérieur."),
            };
            float y = panel.y + 28f;
            foreach (var (title, text) in _credits)
            {
                ui.Text(new Rect(panel.x + 50f, y, panel.width - 100f, 46f), title, 36f, UiTheme.Yellow, UiFont.Black);
                y += 42f;
                y += UiKit.Paragraph(ui, new Rect(panel.x + 50f, y, panel.width - 100f, 0f), text, 30f, Color.white) + 14f;
            }
        }

        private (string title, string text)[] _credits;

        private static float Ease(float t) => 1f - (1f - t) * (1f - t) * (1f - t);
    }
}
