using System;
using System.Collections.Generic;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>Rayons de la boutique.</summary>
    public enum ShopTab
    {
        /// <summary>Trois objets à prix réduit, qui changent chaque jour.</summary>
        Offers,
        Riders,
        Boards,
        Hats,
        Packs,
    }

    /// <summary>
    /// Boutique : on y achète, uniquement avec les pièces et les gemmes gagnées en jeu (aucun argent réel).
    ///   - Offres du jour : trois objets à prix réduit, tirés chaque jour parmi ce que l'on peut acheter
    ///     (<see cref="DailyShop"/>). Pas de compte à rebours : elles changent simplement le lendemain ;
    ///   - Riders, Snowboards, Bonnets, Sacs à dos : tout ce qui est en vente, prix affichés, ce qui est déjà
    ///     à soi marqué « À TOI ».
    /// L'objet touché est essayé sur le rider au centre (aperçu 3D qu'on fait tourner au doigt) ; ACHETER demande une
    /// confirmation avec le prix. Équiper se fait dans la personnalisation ; un raccourci ÉQUIPER suit l'achat.
    /// </summary>
    public sealed class ShopScreen
    {
        private struct TabDef
        {
            public string Name, Title, Icon;
        }

        private static readonly TabDef[] Tabs =
        {
            new TabDef { Name = "Offres du jour", Title = "OFFRES DU JOUR", Icon = "sell" },
            new TabDef { Name = "Riders", Title = "RIDERS", Icon = "person" },
            new TabDef { Name = "Snowboards", Title = "SNOWBOARDS", Icon = "snowboard" },
            new TabDef { Name = "Bonnets", Title = "BONNETS", Icon = "beanie" },
            new TabDef { Name = "Sacs à dos", Title = "SACS À DOS", Icon = "backpack" },
        };

        // Identifiants des boutons, créés une fois (rien d'alloué à chaque image).
        private static readonly string[] TabIds = { "shop_tab_0", "shop_tab_1", "shop_tab_2", "shop_tab_3", "shop_tab_4" };
        private static readonly string[] OfferIds = { "shop_offer_0", "shop_offer_1", "shop_offer_2" };
        private static readonly string[] OfferButtonIds = { "shop_offer_buy_0", "shop_offer_buy_1", "shop_offer_buy_2" };

        private static readonly Color Dark = new Color(0.01f, 0.03f, 0.08f, 0.85f);
        private static readonly Color LockedTint = new Color(0.45f, 0.5f, 0.6f, 0.75f);

        private ShopTab _tab = ShopTab.Offers;
        /// <summary>Objet essayé et décrit en bas du panneau (rayons) ; null : rien de choisi.</summary>
        private ShopItem _selected;
        private int _selectedOffer = -1;
        /// <summary>Tenue et planche essayées (montrées sur le rider jusqu'à la sortie de la boutique).</summary>
        private RiderLook _look;
        private string _board;
        private List<DailyOffer> _offers = new List<DailyOffer>();
        private float _dayCheck;
        /// <summary>Dernier objet acheté : petit éclat doré sur sa case.</summary>
        private string _bought;
        private float _boughtTime = -10f;

        /// <summary>Rayon de la boutique qui vend cette famille d'objets.</summary>
        public static ShopTab TabOf(ShopItemKind kind, AccessorySlot slot = AccessorySlot.Hat) => kind switch
        {
            ShopItemKind.Rider => ShopTab.Riders,
            ShopItemKind.Board => ShopTab.Boards,
            _ => slot == AccessorySlot.Hat ? ShopTab.Hats : ShopTab.Packs,
        };

        private static ShopItem[] ItemsOf(ShopTab tab) => tab switch
        {
            ShopTab.Riders => Shop.ForSale(ShopItemKind.Rider),
            ShopTab.Boards => Shop.ForSale(ShopItemKind.Board),
            ShopTab.Hats => Shop.ForSale(ShopItemKind.Accessory, AccessorySlot.Hat),
            ShopTab.Packs => Shop.ForSale(ShopItemKind.Accessory, AccessorySlot.Pack),
            _ => Array.Empty<ShopItem>(),
        };

        /// <summary>Entrée dans la boutique : offres du jour à jour, essayage remis à zéro, rayon choisi.</summary>
        /// <summary>Ouvre la boutique sur un rayon ; <paramref name="focusKey"/> : objet à essayer tout de suite (s'il y est).</summary>
        public void Open(IGameSession s, ShopTab tab, string focusKey = null)
        {
            _look = s.Profile.Look;
            _board = s.Profile.EquippedBoard;
            _bought = null;
            RefreshOffers(s, true);
            s.PreviewLook(_look);
            s.PreviewBoard(_board);
            SelectTab(s, tab);
            if (focusKey == null || tab == ShopTab.Offers) return;
            foreach (var item in ItemsOf(tab))
            {
                if (item.Key != focusKey) continue;
                TryOn(s, item);
                break;
            }
        }

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var profile = s.Profile;
            if (_look.Rider == null) Open(s, _tab);
            if (float.IsNaN(_boughtTime)) _boughtTime = ui.Time;
            _dayCheck -= ui.DeltaTime;
            if (_dayCheck <= 0f)
            {
                _dayCheck = 5f;
                RefreshOffers(s, false); // minuit passé pendant qu'on regarde : nouvelles offres
            }

            UiKit.EdgeShade(ui, new Rect(0f, 0f, 560f + safe.x, ui.H), true, new Color(0.02f, 0.05f, 0.13f, 0.8f));
            if (UiKit.Header(ui, "BOUTIQUE")) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, profile), s);

            // Rayons.
            float cx = safe.x + UiKit.Margin, cy = safe.y + 150f, cw = 330f, ch = 84f, gap = 12f;
            int available = AvailableOffers(profile);
            for (int i = 0; i < Tabs.Length; i++)
            {
                var tab = (ShopTab)i;
                int badge = tab == ShopTab.Offers && _tab != ShopTab.Offers ? available : 0;
                if (UiKit.CategoryButton(ui, TabIds[i], new Rect(cx, cy + i * (ch + gap), cw, ch), Tabs[i].Icon, Tabs[i].Name, tab == _tab,
                                         true, null, badge) && tab != _tab)
                    SelectTab(s, tab);
            }
            float cardY = cy + Tabs.Length * (ch + gap) + 6f;
            UiKit.ProfileCard(ui, new Rect(cx, Mathf.Min(cardY, safe.yMax - 36f - 132f), cw + 70f, 132f), profile);

            // Panneau de droite : offres ou rayon.
            float pw = Mathf.Min(800f, safe.width * 0.44f);
            var panel = new Rect(safe.xMax - UiKit.Margin - pw, safe.y + 140f, pw, safe.yMax - 36f - (safe.y + 140f));
            UiKit.Panel(ui, panel, 32f);
            if (_tab == ShopTab.Offers) DrawOffers(ui, s, fe, panel);
            else DrawCatalog(ui, s, fe, panel);

            // Rider au centre : on le fait tourner au doigt (après les boutons, qui gardent la priorité).
            float ax = cx + cw + 20f;
            var area = new Rect(ax, safe.y + 130f, panel.x - 20f - ax, safe.yMax - 36f - (safe.y + 130f));
            DrawTryOnReset(ui, s, area);
            fe.Turntable.Update(ui, area);
        }

        // ------------------------------------------------------------------ Essayage

        private void SelectTab(IGameSession s, ShopTab tab)
        {
            _tab = tab;
            _selected = null;
            _selectedOffer = -1;
            var profile = s.Profile;
            if (tab == ShopTab.Offers)
            {
                // La première offre encore à prendre est essayée tout de suite.
                for (int i = 0; i < _offers.Count; i++)
                {
                    if (profile.Owns(_offers[i].Item)) continue;
                    TryOffer(s, i);
                    break;
                }
                return;
            }
            // Dans un rayon : le premier objet pas encore à soi (sinon le premier) est essayé tout de suite.
            var items = ItemsOf(tab);
            ShopItem first = items.Length > 0 ? items[0] : null;
            foreach (var item in items)
            {
                if (profile.Owns(item)) continue;
                first = item;
                break;
            }
            if (first != null) TryOn(s, first);
        }

        private void TryOffer(IGameSession s, int index)
        {
            _selectedOffer = index;
            TryOn(s, _offers[index].Item);
        }

        /// <summary>Montre l'objet sur le rider. Un rider essayé garde l'équipement réel (et met ses accessoires d'origine).</summary>
        private void TryOn(IGameSession s, ShopItem item)
        {
            _selected = item;
            switch (item.Kind)
            {
                case ShopItemKind.Rider:
                    _look = s.Profile.Look.WithRider(RiderCatalog.Get(item.Id));
                    s.PreviewLook(_look);
                    break;
                case ShopItemKind.Board:
                    _board = item.Id;
                    s.PreviewBoard(_board);
                    break;
                default:
                    var accessory = AccessoryCatalog.Find(item.Id);
                    if (accessory == null) break;
                    _look = _look.With(accessory);
                    s.PreviewLook(_look);
                    break;
            }
        }

        /// <summary>Petit bouton « MA TENUE » au-dessus du rider pendant un essayage : remet l'équipement réel.</summary>
        private void DrawTryOnReset(UiCanvas ui, IGameSession s, Rect area)
        {
            var profile = s.Profile;
            if (_look == profile.Look && _board == profile.EquippedBoard) return;
            const string label = "MA TENUE";
            float w = ui.TextWidth(label, 30f, UiFont.Black) + 100f;
            var r = new Rect(area.x + 10f, area.y + 6f, w, 64f); // à gauche : les messages courts passent au centre
            var state = ui.Button("shop_tryon_reset", r);
            var face = state.Pressed ? new Rect(r.x, r.y + 3f, r.width, r.height) : r;
            ui.Fill(face, new Color(0.02f, 0.05f, 0.13f, 0.82f), 32f);
            ui.Border(face, UiTheme.Stroke, 2f, 32f);
            UiKit.Icon(ui, new Rect(face.x + 22f, face.y + 14f, 36f, 36f), "restart", UiTheme.Sky);
            ui.Text(new Rect(face.x + 66f, face.y, face.width - 80f, face.height), label, 30f, Color.white, UiFont.Black);
            if (!state.Clicked) return;
            _look = profile.Look;
            _board = profile.EquippedBoard;
            s.PreviewLook(_look);
            s.PreviewBoard(_board);
        }

        // ------------------------------------------------------------------ Offres du jour

        private void RefreshOffers(IGameSession s, bool rebuild)
        {
            if (DailyShop.Refresh(s.Profile, DailyShop.DayNumber(DateTime.Now)))
            {
                s.SaveProfile();
                rebuild = true;
                _selectedOffer = -1;
            }
            if (rebuild) _offers = DailyShop.Offers(s.Profile);
        }

        private int AvailableOffers(PlayerProfile profile)
        {
            int count = 0;
            foreach (var offer in _offers)
                if (!profile.Owns(offer.Item)) count++;
            return count;
        }

        private void DrawOffers(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel)
        {
            var profile = s.Profile;
            float x = panel.x + 26f, w = panel.width - 52f;
            var title = new Rect(panel.x + 34f, panel.y + 18f, panel.width - 68f, 60f);
            ui.Text(title, "OFFRES DU JOUR", 50f, Color.white, UiFont.Black);
            ui.Text(title, "Nouvelles offres chaque jour", 28f, UiTheme.Sky, UiFont.Bold, UiAlign.Right);

            var note = new Rect(x, panel.yMax - 100f, w, 78f);
            DrawEarnedNote(ui, note);

            float top = panel.y + 92f;
            if (_offers.Count == 0)
            {
                // Rien à proposer : tout ce que le niveau permet est déjà à soi.
                bool everything = Shop.All.Length > 0;
                foreach (var item in Shop.All) everything &= profile.Owns(item);
                UiKit.Paragraph(ui, new Rect(x + 50f, top + 180f, w - 100f, 300f),
                                everything
                                    ? "Tu possèdes toute la boutique. Bravo, collection complète !"
                                    : "Tu as déjà tout ce que ton niveau permet d'acheter. D'autres objets se débloquent en montant de niveau.",
                                36f, UiTheme.TextDim, UiFont.SemiBold, UiAlign.Center);
                return;
            }

            const float gap = 14f;
            int count = Mathf.Min(_offers.Count, OfferIds.Length);
            float cardH = Mathf.Min(216f, (note.y - 16f - top - (DailyShop.OfferCount - 1) * gap) / DailyShop.OfferCount);
            for (int i = 0; i < count; i++)
                DrawOffer(ui, s, fe, new Rect(x, top + i * (cardH + gap), w, cardH), i);
        }

        private void DrawOffer(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, int index)
        {
            var profile = s.Profile;
            var offer = _offers[index];
            var item = offer.Item;
            bool owned = profile.Owns(item);
            bool featured = index == 0;
            Color rarity = UiTheme.RarityColor(item.Rarity);

            ui.Fill(new Rect(r.x, r.y + 6f, r.width, r.height), new Color(0f, 0.01f, 0.05f, 0.28f), 22f);
            ui.Fill(r, UiTheme.PanelLight, 22f);
            ui.Image(new Rect(r.x, r.y, r.width * 0.62f, r.height), "grad_h", UiCanvas.WithAlpha(rarity, 0.28f), UiFit.Stretch, 22f);
            if (featured) ui.Border(r, UiCanvas.WithAlpha(UiTheme.Yellow, 0.75f), 3f, 22f);

            // Image de l'objet.
            var box = new Rect(r.x + 14f, r.y + 14f, r.height - 28f, r.height - 28f);
            ui.Fill(box, new Color(0.02f, 0.05f, 0.12f, 0.9f), 18f);
            ui.Fill(box, UiCanvas.WithAlpha(rarity, 0.18f), 18f);
            ItemImage(ui, UiCanvas.Inset(box, 6f), item, Color.white);
            ui.Fill(new Rect(box.x + 14f, box.yMax - 9f, box.width - 28f, 4f), rarity, 2f);
            DrawBoughtFlash(ui, box, item, 18f);

            // Étiquettes et nom.
            float tx = box.xMax + 24f, tw = r.xMax - 22f - tx;
            float tagX = tx, tagY = r.y + 18f;
            if (featured) tagX += UiKit.Tag(ui, new Vector2(tagX, tagY), "VEDETTE", UiTheme.Yellow, UiTheme.Ink, 22f) + 8f;
            tagX += UiKit.Tag(ui, new Vector2(tagX, tagY), KindLabel(item), UiCanvas.WithAlpha(UiTheme.Sky, 0.2f), UiTheme.Sky, 22f) + 8f;
            UiKit.Tag(ui, new Vector2(tagX, tagY), RarityLabel(item.Rarity), UiCanvas.WithAlpha(rarity, 0.25f), rarity, 22f);
            UiKit.FitText(ui, new Rect(tx, r.y + 56f, tw, 58f), item.Name, 48f, Color.white);

            // Prix (l'ancien barré) et bouton.
            float rowH = Mathf.Min(66f, r.height - 140f);
            var button = new Rect(r.xMax - 22f - 210f, r.yMax - 18f - rowH, 210f, rowH);
            if (owned)
            {
                UiKit.Icon(ui, new Rect(tx, button.center.y - 18f, 36f, 36f), "check_circle", UiTheme.Green);
                ui.Text(new Rect(tx + 46f, button.y, button.x - tx - 50f, rowH), offer.Bought ? "ACHETÉ AUJOURD'HUI" : "DÉJÀ À TOI", 28f,
                        UiTheme.Green, UiFont.Black);
            }
            else
            {
                UiKit.Price(ui, new Vector2(tx, button.center.y), offer.Item.PaidInGems ? offer.PriceGems : offer.PriceCoins,
                            item.PaidInGems, 42f, item.PaidInGems ? item.PriceGems : item.PriceCoins);
                DiscountBadge(ui, new Vector2(box.x - 6f, box.y - 8f), offer.Discount);
            }
            DrawAction(ui, s, fe, OfferButtonIds[index], button, item, offer, true);

            // Toucher la carte : essayer l'objet (après le bouton, qui garde le doigt).
            if (ui.Button(OfferIds[index], r).Clicked && _selectedOffer != index) TryOffer(s, index);
            if (index == _selectedOffer) ui.Border(r, UiTheme.Sky, 4f, 22f);
        }

        private static void DiscountBadge(UiCanvas ui, Vector2 topLeft, int discount)
        {
            string text = UiFormat.Join("-", discount, " %");
            float w = ui.TextWidth(text, 30f, UiFont.Black) + 26f;
            var r = new Rect(topLeft.x, topLeft.y, w, 46f);
            ui.PushRotation(-8f, r.center);
            ui.Fill(new Rect(r.x, r.y + 4f, r.width, r.height), new Color(0.45f, 0.05f, 0.05f, 0.9f), 12f);
            ui.Fill(r, UiTheme.Red, 12f);
            ui.Text(r, text, 30f, Color.white, UiFont.Black, UiAlign.Center);
            ui.PopRotation();
        }

        /// <summary>Rappel en bas des offres : tout se paie avec ce que l'on gagne en jeu.</summary>
        private static void DrawEarnedNote(UiCanvas ui, Rect r)
        {
            ui.Fill(r, new Color(0.01f, 0.03f, 0.08f, 0.55f), 18f);
            const float icon = 44f;
            ui.Image(new Rect(r.x + 14f, r.center.y - icon * 0.5f, icon, icon), "coin", Color.white, UiFit.Contain);
            ui.Image(new Rect(r.x + 14f + icon - 4f, r.center.y - icon * 0.5f, icon, icon), "gem", Color.white, UiFit.Contain);
            float tx = r.x + 30f + 2f * icon, tw = r.xMax - 18f - tx, lh = r.height * 0.5f - 4f;
            UiKit.FitText(ui, new Rect(tx, r.y + 6f, tw, lh), "Pièces et gemmes se gagnent en jeu.", 28f, Color.white, UiFont.Bold);
            UiKit.FitText(ui, new Rect(tx, r.y + 4f + lh, tw, lh), "Aucun achat en argent réel.", 26f, UiTheme.TextDim, UiFont.Bold);
        }

        // ------------------------------------------------------------------ Rayons

        private void DrawCatalog(UiCanvas ui, IGameSession s, FrontEnd fe, Rect panel)
        {
            var profile = s.Profile;
            var items = ItemsOf(_tab);
            var title = new Rect(panel.x + 34f, panel.y + 18f, panel.width - 68f, 60f);
            ui.Text(title, Tabs[(int)_tab].Title, 50f, Color.white, UiFont.Black);
            string count = UiFormat.Ratio(Shop.Owned(profile, items), items.Length);
            float countW = ui.TextWidth(count, 40f, UiFont.Black);
            ui.Text(title, count, 40f, UiTheme.Sky, UiFont.Black, UiAlign.Right);
            ui.Text(new Rect(title.x, title.y, title.width - countW - 12f, title.height), "à toi", 28f, UiTheme.TextDim, UiFont.Bold,
                    UiAlign.Right);

            const float detailsH = 300f, gap = 14f;
            float gx = panel.x + 26f, gy = panel.y + 92f, gw = panel.width - 52f;
            var grid = new Vector2(gw, panel.yMax - detailsH - 18f - gy);
            bool riders = _tab == ShopTab.Riders, boards = _tab == ShopTab.Boards;
            int columns = UiCanvas.Grid(items.Length, grid, riders ? 1.4f : boards ? 1.7f : 1f, gap, boards ? 5 : 3, boards ? 6 : 4,
                                            out var c);
            int level = profile.Level;
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                var r = new Rect(gx + (i % columns) * (c.x + gap), gy + (i / columns) * (c.y + gap), c.x, c.y);
                if (ui.Button(item.Key, r).Clicked && _selected != item) TryOn(s, item);
                DrawCell(ui, r, item, profile, level, item == _selected);
            }

            DrawDetails(ui, s, fe, new Rect(gx, panel.yMax - detailsH, gw, detailsH - 22f), _selected);
        }

        private void DrawCell(UiCanvas ui, Rect r, ShopItem item, PlayerProfile profile, int level, bool selected)
        {
            bool owned = profile.Owns(item);
            bool locked = !owned && level < item.UnlockLevel;
            Color rarity = UiTheme.RarityColor(item.Rarity);
            ui.Fill(r, owned ? UiTheme.PanelLight : new Color(0.04f, 0.08f, 0.17f, 0.95f), 16f);
            ui.Fill(new Rect(r.x, r.y, r.width, r.height * 0.7f), UiCanvas.WithAlpha(rarity, 0.14f), 16f);

            const float bandH = 40f, nameH = 34f;
            var image = new Rect(r.x + 8f, r.y + 8f, r.width - 16f, r.height - bandH - nameH - 22f);
            ItemImage(ui, image, item, locked ? LockedTint : Color.white);
            UiKit.FitText(ui, new Rect(r.x + 6f, image.yMax + 2f, r.width - 12f, nameH), item.Name, 26f,
                          owned ? Color.white : UiTheme.TextDim, UiFont.Black, UiAlign.Center);

            var band = new Rect(r.x + 6f, r.yMax - bandH - 12f, r.width - 12f, bandH);
            if (owned)
            {
                ui.Fill(band, UiCanvas.WithAlpha(UiTheme.Green, 0.22f), 12f);
                const string text = "À TOI";
                float w = 30f + 6f + ui.TextWidth(text, 26f, UiFont.Black);
                float x = band.center.x - w * 0.5f;
                UiKit.Icon(ui, new Rect(x, band.center.y - 15f, 30f, 30f), "check_circle", UiTheme.Green);
                ui.Text(new Rect(x + 36f, band.y, w, band.height), text, 26f, UiTheme.Green, UiFont.Black);
            }
            else if (locked)
            {
                ui.Fill(band, Dark, 12f);
                string text = UiFormat.Join("NIV. ", item.UnlockLevel);
                float w = 28f + 6f + ui.TextWidth(text, 26f, UiFont.Black);
                float x = band.center.x - w * 0.5f;
                UiKit.Icon(ui, new Rect(x, band.center.y - 14f, 28f, 28f), "lock", Color.white);
                ui.Text(new Rect(x + 34f, band.y, w, band.height), text, 26f, Color.white, UiFont.Black);
            }
            else
            {
                ui.Fill(band, Dark, 12f);
                int price = item.PaidInGems ? item.PriceGems : item.PriceCoins;
                float w = UiKit.PriceWidth(ui, price, 26f);
                UiKit.Price(ui, new Vector2(band.center.x - w * 0.5f, band.center.y), price, item.PaidInGems, 26f);
            }
            ui.Fill(new Rect(r.x + 10f, r.yMax - 7f, r.width - 20f, 4f), rarity, 2f);
            if (selected) ui.Border(r, UiTheme.Sky, 4f, 16f);
            DrawBoughtFlash(ui, r, item, 16f);
        }

        private void DrawDetails(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, ShopItem item)
        {
            ui.Fill(r, new Color(1f, 1f, 1f, 0.05f), 22f);
            if (item == null)
            {
                ui.Text(r, "Touche un objet pour l'essayer sur ton rider.", 30f, UiTheme.TextDim, UiFont.SemiBold, UiAlign.Center);
                return;
            }
            float x = r.x + 26f, w = r.width - 52f;
            Color rarity = UiTheme.RarityColor(item.Rarity);
            string kind = KindLabel(item);
            float kindW = ui.TextWidth(kind, 28f, UiFont.Black);
            float nameW = Mathf.Min(ui.TextWidth(item.Name, 52f, UiFont.Black), w - kindW - 200f);
            UiKit.FitText(ui, new Rect(x, r.y + 12f, nameW + 4f, 64f), item.Name, 52f, Color.white);
            UiKit.Tag(ui, new Vector2(x + nameW + 20f, r.y + 26f), RarityLabel(item.Rarity), UiCanvas.WithAlpha(rarity, 0.25f), rarity, 24f);
            ui.Text(new Rect(x, r.y + 12f, w, 64f), kind, 28f, UiTheme.Sky, UiFont.Black, UiAlign.Right);

            float y = r.y + 82f;
            y += UiKit.Paragraph(ui, new Rect(x, y, w, 80f), item.Description, 28f, UiTheme.TextDim);
            if (item.Kind == ShopItemKind.Rider)
            {
                var rider = RiderCatalog.Get(item.Id);
                UiKit.Icon(ui, new Rect(x, y + 8f, 30f, 30f), "goggles", UiTheme.Sky);
                ui.Text(new Rect(x + 40f, y + 2f, w - 40f, 42f), rider.Gear, 26f, UiTheme.Sky, UiFont.Bold);
            }

            DrawAction(ui, s, fe, "shop_buy", new Rect(x, r.yMax - 104f, w, 90f), item, null, false);
        }

        // ------------------------------------------------------------------ Acheter, équiper

        /// <summary>
        /// Bouton d'action d'un objet : ACHETER (prix normal ou de l'offre), NIVEAU REQUIS, ou, s'il est déjà à soi,
        /// ÉQUIPER / ÉQUIPÉ. Sans assez de monnaie, le bouton reste touchable et dit combien il manque.
        /// </summary>
        private void DrawAction(UiCanvas ui, IGameSession s, FrontEnd fe, string id, Rect button, ShopItem item, DailyOffer offer, bool compact)
        {
            var profile = s.Profile;
            float textSize = compact ? 34f : 44f;
            if (profile.Owns(item))
            {
                if (IsEquipped(profile, item))
                    UiKit.DrawButton(ui, button, item.Kind == ShopItemKind.Board ? "ÉQUIPÉE" : "ÉQUIPÉ", "check_circle", UiButtonStyle.Secondary,
                                     false, false, textSize);
                else if (UiKit.Button(ui, id, button, "ÉQUIPER", "hanger", UiButtonStyle.Secondary, true, textSize))
                    Equip(s, fe, item);
                return;
            }

            bool gems = item.PaidInGems;
            int coinsPrice = offer?.PriceCoins ?? item.PriceCoins;
            int gemsPrice = offer?.PriceGems ?? item.PriceGems;
            int price = gems ? gemsPrice : coinsPrice;
            switch (profile.CanBuy(item, coinsPrice, gemsPrice))
            {
                case PlayerProfile.BuyResult.LevelTooLow:
                    UiKit.DrawButton(ui, button, compact ? UiFormat.Join("NIV. ", item.UnlockLevel) : UiFormat.Join("NIVEAU ", item.UnlockLevel, " REQUIS"),
                                     "lock", UiButtonStyle.Dark, false, false, textSize);
                    break;
                case PlayerProfile.BuyResult.NotEnoughCoins:
                case PlayerProfile.BuyResult.NotEnoughGems:
                    int missing = price - (gems ? profile.Gems : profile.Coins);
                    if (!compact)
                        ui.Text(new Rect(button.x, button.y - 40f, button.width, 36f),
                                UiFormat.Join("Il te manque ", missing, gems ? " gemmes" : " pièces"), 26f, UiTheme.Orange,
                                UiFont.Bold);
                    if (BuyButton(ui, id, button, price, gems, UiButtonStyle.Dark, compact, textSize))
                        fe.Toast(gems
                                     ? $"Il te manque {UiFormat.Number(missing)} gemmes : monte de niveau et réussis des succès"
                                     : $"Il te manque {UiFormat.Number(missing)} pièces : ramasse-les en descente");
                    break;
                case PlayerProfile.BuyResult.Bought:
                    if (BuyButton(ui, id, button, price, gems, UiButtonStyle.Primary, compact, textSize))
                        AskToBuy(fe, item, offer, coinsPrice, gemsPrice);
                    break;
            }
        }

        /// <summary>
        /// Demande de confirmer l'achat. Hors de <see cref="DrawAction"/> : une fonction anonyme qui garde les paramètres
        /// d'une méthode fait créer un objet à chaque appel de cette méthode, donc à chaque image, même sans toucher le bouton.
        /// </summary>
        private void AskToBuy(FrontEnd fe, ShopItem item, DailyOffer offer, int coinsPrice, int gemsPrice) =>
            fe.ConfirmPurchase(item, coinsPrice, gemsPrice, session => Buy(session, fe, item, offer));

        /// <summary>ACHETER, avec le prix dans le bouton quand il y a la place (fiche du bas).</summary>
        private static bool BuyButton(UiCanvas ui, string id, Rect r, int price, bool gems, UiButtonStyle style, bool compact, float textSize)
        {
            if (compact) return UiKit.Button(ui, id, r, "ACHETER", "cart", style, true, textSize);
            bool clicked = UiKit.Button(ui, id, r, UiFormat.Join("ACHETER  ", price), null, style, true, textSize);
            ui.Image(new Rect(r.xMax - 74f, r.y + 20f, 50f, 50f), gems ? "gem" : "coin", Color.white, UiFit.Contain);
            return clicked;
        }

        private void Buy(IGameSession s, FrontEnd fe, ShopItem item, DailyOffer offer)
        {
            var profile = s.Profile;
            var result = offer != null ? DailyShop.Buy(profile, offer) : profile.Buy(item);
            if (result != PlayerProfile.BuyResult.Bought)
            {
                fe.Toast(result == PlayerProfile.BuyResult.NotEnoughGems ? "Pas assez de gemmes" : "Achat impossible pour l'instant");
                return;
            }
            s.SaveProfile();
            _bought = item.Key;
            _boughtTime = float.NaN; // l'heure est prise à l'affichage
            var set = Collection.SetOf(item.Key);
            if (set != null && Collection.IsComplete(profile, set) && !Collection.IsClaimed(profile, set))
                fe.Toast("Set " + set.Name + " complet : bonus dans PERSONNALISATION > COLLECTION");
            else
                fe.Toast("Nouveau dans ta collection : " + item.Name);
            TryOn(s, item); // il reste sur le rider ; ÉQUIPER est à portée de doigt
        }

        private static void Equip(IGameSession s, FrontEnd fe, ShopItem item)
        {
            var profile = s.Profile;
            bool done = item.Kind switch
            {
                ShopItemKind.Rider => profile.EquipRider(item.Id),
                ShopItemKind.Board => profile.Equip(item.Id),
                _ => profile.EquipAccessory(item.Id),
            };
            if (!done) return;
            s.SaveProfile();
            fe.Toast("Équipé : " + item.Name);
        }

        /// <summary>Éclat doré qui s'efface sur la case de l'objet qu'on vient d'acheter.</summary>
        private void DrawBoughtFlash(UiCanvas ui, Rect r, ShopItem item, float radius)
        {
            if (_bought == null || _bought != item.Key) return;
            float age = ui.Time - _boughtTime;
            if (age < 0f || age > 1.2f) return;
            float t = age / 1.2f;
            ui.Border(UiCanvas.Inflate(r, 4f + 10f * t), UiCanvas.WithAlpha(UiTheme.Gold, 1f - t), 6f * (1f - t) + 2f, radius + 6f);
            ui.Fill(r, UiCanvas.WithAlpha(UiTheme.Gold, 0.25f * (1f - t)), radius);
        }

        // ------------------------------------------------------------------ Aides partagées avec la personnalisation

        internal static bool IsEquipped(PlayerProfile profile, ShopItem item) => item.Kind switch
        {
            ShopItemKind.Rider => profile.EquippedRider == item.Id,
            ShopItemKind.Board => profile.EquippedBoard == item.Id,
            _ => profile.EquippedIn(item.Slot) == item.Id,
        };

        /// <summary>Image de l'objet : portrait du rider (rogné), planche ou accessoire (entiers).</summary>
        internal static void ItemImage(UiCanvas ui, Rect r, ShopItem item, Color tint)
            => ui.Image(r, item.Image, tint, item.Kind == ShopItemKind.Rider ? UiFit.Cover : UiFit.Contain, 12f);

        internal static string KindLabel(ShopItem item) => item.Kind switch
        {
            ShopItemKind.Rider => "RIDER",
            ShopItemKind.Board => "PLANCHE",
            _ => item.Slot == AccessorySlot.Hat ? "BONNET" : "SAC À DOS",
        };

        internal static string RarityLabel(Rarity rarity) => rarity switch
        {
            Rarity.Commune => "COMMUNE",
            Rarity.Rare => "RARE",
            Rarity.Epique => "ÉPIQUE",
            _ => "LÉGENDAIRE",
        };
    }
}
