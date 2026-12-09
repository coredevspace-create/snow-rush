using System;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Personnalisation : on y équipe ce que l'on possède, sans rien acheter (les achats se font en boutique).
    ///   - Riders, Snowboards, Bonnets, Sacs à dos : seulement les objets à soi (rider et planche de départ, achats de la
    ///     boutique, accessoires offerts avec un rider). Toucher un objet l'équipe tout de suite ; « AUCUN » retire le
    ///     bonnet ou le sac ;
    ///   - compteur de collection par rayon (« 3/6 ») et au total, et une case « + N en boutique » pour le reste ;
    ///   - Effets et Poses n'existent pas encore : marqués BIENTÔT.
    /// Le rider au centre porte l'équipement ; on le fait tourner au doigt pour le voir sous tous les angles.
    /// </summary>
    public sealed class CustomizeScreen
    {
        private enum Tab
        {
            Riders,
            Boards,
            Hats,
            Packs,
            Effects,
            Poses,
        }

        private struct TabDef
        {
            public string Name, Title, Icon;
            public bool Available;
        }

        private static readonly TabDef[] Tabs =
        {
            new TabDef { Name = "Riders", Title = "RIDERS", Icon = "person", Available = true },
            new TabDef { Name = "Snowboards", Title = "SNOWBOARDS", Icon = "snowboard", Available = true },
            new TabDef { Name = "Bonnets", Title = "BONNETS", Icon = "beanie", Available = true },
            new TabDef { Name = "Sacs à dos", Title = "SACS À DOS", Icon = "backpack", Available = true },
            new TabDef { Name = "Effets", Title = "EFFETS", Icon = "effects" },
            new TabDef { Name = "Poses", Title = "POSES", Icon = "pose" },
        };

        private static readonly string[] TabIds = { "custom_tab_0", "custom_tab_1", "custom_tab_2", "custom_tab_3", "custom_tab_4", "custom_tab_5" };

        private Tab _tab = Tab.Riders;
        /// <summary>Objet qu'on vient d'équiper : petit rebond de sa case.</summary>
        private string _pop;
        private float _popTime = -10f;

        private static ShopItem[] ItemsOf(Tab tab) => tab switch
        {
            Tab.Riders => Shop.Collection(ShopItemKind.Rider),
            Tab.Boards => Shop.Collection(ShopItemKind.Board),
            Tab.Hats => Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Hat),
            Tab.Packs => Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Pack),
            _ => Array.Empty<ShopItem>(),
        };

        private static ShopTab ShopTabOf(Tab tab) => tab switch
        {
            Tab.Boards => ShopTab.Boards,
            Tab.Hats => ShopTab.Hats,
            Tab.Packs => ShopTab.Packs,
            _ => ShopTab.Riders,
        };

        /// <summary>Entrée dans la personnalisation : le rider porte son équipement réel.</summary>
        public void Open(IGameSession s)
        {
            _pop = null;
            s.PreviewLook(s.Profile.Look);
            s.PreviewBoard(null);
        }

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var profile = s.Profile;
            if (float.IsNaN(_popTime)) _popTime = ui.Time;

            UiKit.EdgeShade(ui, new Rect(0f, 0f, 560f + safe.x, ui.H), true, new Color(0.02f, 0.05f, 0.13f, 0.8f));
            if (UiKit.Header(ui, "PERSONNALISATION")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, profile), s);

            // Rayons, avec le compteur de collection de chacun.
            float cx = safe.x + UiKit.Margin, cy = safe.y + 150f, cw = 330f, ch = 84f, gap = 12f;
            int ownedTotal = 0, total = 0;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var def = Tabs[i];
                var items = ItemsOf((Tab)i);
                int owned = Shop.Owned(profile, items);
                ownedTotal += owned;
                total += items.Length;
                string note = def.Available ? UiFormat.Ratio(owned, items.Length) : null;
                if (!UiKit.CategoryButton(ui, TabIds[i], new Rect(cx, cy + i * (ch + gap), cw, ch), def.Icon, def.Name, i == (int)_tab,
                                          def.Available, note))
                    continue;
                if (!def.Available) fe.Toast(def.Name + " : bientôt disponible");
                else _tab = (Tab)i;
            }
            float cardY = cy + Tabs.Length * (ch + gap) + 6f;
            if (DrawCollection(ui, s, new Rect(cx, Mathf.Min(cardY, safe.yMax - 36f - 132f), cw + 70f, 132f), ownedTotal, total))
                fe.Navigate(MenuPage.Collection, s);

            float pw = Mathf.Min(800f, safe.width * 0.44f);
            var panel = new Rect(safe.xMax - UiKit.Margin - pw, safe.y + 140f, pw, safe.yMax - 36f - (safe.y + 140f));
            UiKit.Panel(ui, panel, 32f);
            DrawOwned(ui, s, fe, panel);

            // Rider au centre : on le fait tourner au doigt (après les boutons, qui gardent la priorité).
            float ax = cx + cw + 20f;
            fe.Turntable.Update(ui, new Rect(ax, safe.y + 130f, panel.x - 20f - ax, safe.yMax - 36f - (safe.y + 130f)));
        }

        /// <summary>
        /// Carte COLLECTION : objets possédés sur le total et sets complets ; un toucher ouvre la page des sets (pastille
        /// rouge quand un bonus de set attend).
        /// </summary>
        private static bool DrawCollection(UiCanvas ui, IGameSession s, Rect r, int owned, int total)
        {
            var state = ui.Button("custom_collection", r);
            var face = state.Pressed ? new Rect(r.x, r.y + 4f, r.width, r.height) : r;
            int pending = CollectionScreen.Pending(s);
            UiKit.Panel(ui, face, 26f, state.Pressed ? UiTheme.PanelLight : (Color?)null);
            ui.Border(face, pending > 0 ? UiCanvas.WithAlpha(UiTheme.Yellow, 0.8f) : UiTheme.Stroke, pending > 0 ? 3f : 2f, 26f);
            var line = new Rect(face.x + 24f, face.y + 10f, face.width - 48f - 44f, 48f);
            UiKit.Icon(ui, new Rect(line.x, line.y + 8f, 32f, 32f), "star", UiTheme.Gold);
            ui.Text(new Rect(line.x + 42f, line.y, line.width - 42f, line.height), "COLLECTION", 34f, Color.white, UiFont.Black);
            ui.Text(line, UiFormat.Ratio(owned, total), 34f, UiTheme.Gold, UiFont.Black, UiAlign.Right);
            UiKit.Bar(ui, new Rect(face.x + 24f, face.y + 64f, line.width, 16f), total > 0 ? owned / (float)total : 0f, UiTheme.Gold);
            ui.Text(new Rect(face.x + 24f, face.y + 86f, line.width, 36f),
                    UiFormat.Join("SETS COMPLETS : ", Collection.Completed(s.Profile), SetsSuffix), 26f, UiTheme.Sky, UiFont.Black);
            UiKit.Icon(ui, new Rect(face.xMax - 58f, face.center.y - 22f, 44f, 44f), "chevron_right", UiTheme.Sky);
            if (pending > 0) UiKit.Badge(ui, new Vector2(face.xMax - 10f, face.y + 10f), pending);
            return state.Clicked;
        }

        private static readonly string SetsSuffix = "/" + Collection.Sets.Length;

        // ------------------------------------------------------------------ Objets possédés

        private void DrawOwned(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel)
        {
            var profile = s.Profile;
            var items = ItemsOf(_tab);
            int owned = Shop.Owned(profile, items);
            var title = new Rect(panel.x + 34f, panel.y + 18f, panel.width - 68f, 60f);
            ui.Text(title, Tabs[(int)_tab].Title, 50f, Color.white, UiFont.Black);
            ui.Text(title, UiFormat.Ratio(owned, items.Length), 40f, UiTheme.Sky, UiFont.Black, UiAlign.Right);

            bool accessory = _tab == Tab.Hats || _tab == Tab.Packs;
            var slot = _tab == Tab.Hats ? AccessorySlot.Hat : AccessorySlot.Pack;
            int missing = items.Length - owned;
            int cells = owned + (accessory ? 1 : 0) + (missing > 0 ? 1 : 0);
            const float detailsH = 250f, gap = 14f;
            float gx = panel.x + 26f, gy = panel.y + 92f, gw = panel.width - 52f;
            var grid = new Vector2(gw, panel.yMax - detailsH - 18f - gy);
            bool riders = _tab == Tab.Riders, boards = _tab == Tab.Boards;
            int columns = UiCanvas.Grid(cells, grid, riders ? 1.4f : boards ? 2f : 1f, gap, boards ? 4 : 3, boards ? 6 : 4, out var cell);
            float cellW = cell.x, cellH = cell.y;

            int index = 0;
            if (accessory)
            {
                var r = Cell(index++, columns, gx, gy, cellW, cellH, gap);
                bool bare = string.IsNullOrEmpty(profile.EquippedIn(slot));
                string id = slot == AccessorySlot.Hat ? "custom_no_hat" : "custom_no_pack";
                if (ui.Button(id, r).Clicked && !bare)
                {
                    profile.Unequip(slot);
                    Equipped(s, id);
                }
                DrawNoneCell(ui, r, bare, Pop(ui, id));
            }
            foreach (var item in items)
            {
                if (!profile.Owns(item)) continue;
                var r = Cell(index++, columns, gx, gy, cellW, cellH, gap);
                bool equipped = ShopScreen.IsEquipped(profile, item);
                if (ui.Button(item.Key, r).Clicked && !equipped && Equip(profile, item)) Equipped(s, item.Key);
                DrawCell(ui, r, item, equipped, Pop(ui, item.Key));
            }
            if (missing > 0)
            {
                var r = Cell(index, columns, gx, gy, cellW, cellH, gap);
                var state = ui.Button("custom_more", r);
                DrawMoreCell(ui, r, missing, state.Pressed);
                if (state.Clicked) fe.OpenShop(ShopTabOf(_tab), s);
            }

            DrawEquipped(ui, profile, new Rect(gx, panel.yMax - detailsH, gw, detailsH - 22f), accessory, slot);
        }

        private static Rect Cell(int index, int columns, float x, float y, float w, float h, float gap)
            => new Rect(x + (index % columns) * (w + gap), y + (index / columns) * (h + gap), w, h);

        private static bool Equip(PlayerProfile profile, ShopItem item) => item.Kind switch
        {
            ShopItemKind.Rider => profile.EquipRider(item.Id),
            ShopItemKind.Board => profile.Equip(item.Id),
            _ => profile.EquipAccessory(item.Id),
        };

        /// <summary>Après un changement d'équipement : sauvegarde, rider rhabillé, rebond de la case touchée.</summary>
        private void Equipped(IGameSession s, string key)
        {
            s.SaveProfile();
            s.PreviewLook(s.Profile.Look);
            s.PreviewBoard(null);
            _pop = key;
            _popTime = float.NaN; // l'heure est prise à l'affichage
        }

        /// <summary>Échelle du rebond de la case qu'on vient d'équiper (1 sinon).</summary>
        private float Pop(UiCanvas ui, string key)
        {
            if (_pop == null || _pop != key || float.IsNaN(_popTime)) return 1f;
            float t = (ui.Time - _popTime) / 0.35f;
            return t < 0f || t >= 1f ? 1f : 1f + 0.08f * Mathf.Sin(t * Mathf.PI);
        }

        private static void DrawCell(UiCanvas ui, Rect r, ShopItem item, bool equipped, float pop)
        {
            r = UiCanvas.Scale(r, pop);
            Color rarity = UiTheme.RarityColor(item.Rarity);
            ui.Fill(r, UiTheme.PanelLight, 16f);
            ui.Fill(new Rect(r.x, r.y, r.width, r.height * 0.7f), UiCanvas.WithAlpha(rarity, 0.14f), 16f);
            const float nameH = 38f;
            ShopScreen.ItemImage(ui, new Rect(r.x + 7f, r.y + 7f, r.width - 14f, r.height - nameH - 18f), item, Color.white);
            UiKit.FitText(ui, new Rect(r.x + 6f, r.yMax - nameH - 10f, r.width - 12f, nameH), item.Name, 28f, Color.white, UiFont.Black,
                          UiAlign.Center);
            ui.Fill(new Rect(r.x + 10f, r.yMax - 7f, r.width - 20f, 4f), rarity, 2f);
            if (equipped) EquippedMark(ui, r);
        }

        /// <summary>Case « AUCUN » : retire le bonnet ou le sac.</summary>
        private static void DrawNoneCell(UiCanvas ui, Rect r, bool equipped, float pop)
        {
            r = UiCanvas.Scale(r, pop);
            ui.Fill(r, new Color(0.04f, 0.08f, 0.17f, 0.95f), 16f);
            float icon = Mathf.Min(r.width, r.height) * 0.36f;
            UiKit.Icon(ui, UiCanvas.Centered(new Vector2(r.center.x, r.center.y - 18f), icon, icon), "close", UiTheme.TextDim);
            ui.Text(new Rect(r.x, r.yMax - 48f, r.width, 38f), "AUCUN", 28f, UiTheme.TextDim, UiFont.Black, UiAlign.Center);
            if (equipped) EquippedMark(ui, r);
        }

        /// <summary>Case « + N en boutique » : ce qui manque à la collection de ce rayon.</summary>
        private static void DrawMoreCell(UiCanvas ui, Rect r, int missing, bool pressed)
        {
            var face = pressed ? new Rect(r.x, r.y + 4f, r.width, r.height) : r;
            ui.Fill(face, UiCanvas.WithAlpha(UiTheme.Blue, pressed ? 0.35f : 0.22f), 16f);
            ui.Border(face, UiCanvas.WithAlpha(UiTheme.Sky, 0.55f), 3f, 16f);
            float icon = Mathf.Min(face.width, face.height) * 0.3f;
            UiKit.Icon(ui, UiCanvas.Centered(new Vector2(face.center.x, face.center.y - icon * 0.9f), icon, icon), "cart", UiTheme.Sky);
            ui.Text(new Rect(face.x, face.center.y - 20f, face.width, 52f), UiFormat.Join("+", missing), 46f, Color.white, UiFont.Black,
                    UiAlign.Center);
            UiKit.FitText(ui, new Rect(face.x + 6f, face.center.y + 32f, face.width - 12f, 34f), "EN BOUTIQUE", 24f, UiTheme.Sky,
                          UiFont.Black, UiAlign.Center);
        }

        private static void EquippedMark(UiCanvas ui, Rect r)
        {
            ui.Border(r, UiTheme.Gold, 5f, 16f);
            var check = new Rect(r.xMax - 40f, r.y - 8f, 46f, 46f);
            ui.Fill(check, UiTheme.Gold, 23f);
            UiKit.Icon(ui, UiCanvas.Inset(check, 6f), "check_circle", UiTheme.Ink);
        }

        // ------------------------------------------------------------------ Fiche de l'objet porté

        private static readonly System.Collections.Generic.Dictionary<string, string> GiftTexts =
            new System.Collections.Generic.Dictionary<string, string>();

        /// <summary>« Offert avec Blaze » (gardé : rien d'alloué à chaque image).</summary>
        private static string GiftText(string riderId)
        {
            if (!GiftTexts.TryGetValue(riderId, out var text))
                GiftTexts[riderId] = text = "Offert avec " + RiderCatalog.Get(riderId).Name;
            return text;
        }

        private void DrawEquipped(UiCanvas ui, PlayerProfile profile, Rect r, bool accessory, AccessorySlot slot)
        {
            ui.Fill(r, new Color(1f, 1f, 1f, 0.05f), 22f);
            float x = r.x + 26f, w = r.width - 52f;
            string name, description, extra = null;
            Rarity rarity;
            switch (_tab)
            {
                case Tab.Riders:
                    var rider = RiderCatalog.Get(profile.EquippedRider);
                    (name, description, rarity, extra) = (rider.Name, rider.Description, rider.Rarity, rider.Gear);
                    break;
                case Tab.Boards:
                    var board = BoardCatalog.Get(profile.EquippedBoard);
                    (name, description, rarity) = (board.Name, board.Description, board.Rarity);
                    break;
                default:
                    var worn = accessory ? AccessoryCatalog.Find(profile.EquippedIn(slot)) : null;
                    if (worn == null)
                    {
                        ui.Text(new Rect(x, r.y + 12f, w, 64f), slot == AccessorySlot.Hat ? "Pas de bonnet" : "Pas de sac à dos", 52f,
                                Color.white, UiFont.Black);
                        ui.Text(new Rect(x, r.y + 82f, w, 44f),
                                slot == AccessorySlot.Hat ? "Touche un bonnet pour le mettre." : "Touche un sac pour le mettre.", 30f,
                                UiTheme.TextDim, UiFont.SemiBold);
                        return;
                    }
                    (name, description, rarity) = (worn.Name, worn.Description, worn.Rarity);
                    if (worn.SignatureOf != null) extra = GiftText(worn.SignatureOf);
                    break;
            }

            Color color = UiTheme.RarityColor(rarity);
            string status = _tab == Tab.Boards ? "ÉQUIPÉE" : "ÉQUIPÉ";
            float statusW = ui.TextWidth(status, 26f, UiFont.Black) + 64f;
            float nameW = Mathf.Min(ui.TextWidth(name, 52f, UiFont.Black), w - statusW - 190f);
            UiKit.FitText(ui, new Rect(x, r.y + 12f, nameW + 4f, 64f), name, 52f, Color.white);
            UiKit.Tag(ui, new Vector2(x + nameW + 20f, r.y + 26f), ShopScreen.RarityLabel(rarity), UiCanvas.WithAlpha(color, 0.25f), color, 24f);
            var chip = new Rect(r.xMax - 26f - statusW, r.y + 22f, statusW, 44f);
            ui.Fill(chip, UiCanvas.WithAlpha(UiTheme.Gold, 0.2f), 22f);
            UiKit.Icon(ui, new Rect(chip.x + 12f, chip.y + 7f, 30f, 30f), "check_circle", UiTheme.Gold);
            ui.Text(new Rect(chip.x + 48f, chip.y, chip.width - 54f, chip.height), status, 26f, UiTheme.Gold, UiFont.Black);

            float y = r.y + 82f;
            y += UiKit.Paragraph(ui, new Rect(x, y, w, 80f), description, 30f, UiTheme.TextDim);
            if (extra == null) return;
            UiKit.Icon(ui, new Rect(x, y + 10f, 30f, 30f), _tab == Tab.Riders ? "goggles" : "gift", UiTheme.Sky);
            ui.Text(new Rect(x + 40f, y + 4f, w - 40f, 42f), extra, 28f, UiTheme.Sky, UiFont.Bold);
        }
    }
}
