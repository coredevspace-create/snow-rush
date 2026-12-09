using System.Collections.Generic;
using SnowRush.Simulation;
using UnityEngine;

namespace SnowRush.UI
{
    /// <summary>
    /// Page COLLECTION (ouverte depuis la personnalisation) : les compteurs par rayon (« 3/11 planches ») et les 7 sets
    /// assortis. Chaque set montre ses objets (ceux qui manquent grisés, avec un cadenas : un toucher ouvre la boutique
    /// sur leur rayon), le prochain objet à trouver et où le trouver, et son bonus, qui se récupère d'un toucher quand
    /// le set est complet.
    /// </summary>
    public sealed class CollectionScreen
    {
        private struct Family
        {
            public string Label, Icon;
            public ShopItem[] Items;
        }

        private static Family[] _families;
        private static readonly string[] Titles = new string[Collection.Sets.Length];
        private static readonly string[] ClaimIds = new string[Collection.Sets.Length];
        private static readonly string[][] ItemIds = new string[Collection.Sets.Length][];
        /// <summary>« Prochain : Bonnet Glacier » et « En boutique » (ou la route, ou le rider qui l'apporte), par objet.</summary>
        private static readonly Dictionary<string, (string Next, string Where)> Hints = new Dictionary<string, (string, string)>();

        /// <summary>Sets complets dont le bonus attend (pastille rouge sur PERSONNALISATION et sur la carte COLLECTION).</summary>
        public static int Pending(IGameSession s) => Collection.ToClaim(s.Profile);

        public void Draw(UiCanvas ui, IGameSession s, FrontEnd fe)
        {
            var safe = ui.Safe;
            var p = s.Profile;
            ui.Image(new Rect(0f, 0f, ui.W, ui.H), "bg_customize", Color.white, UiFit.Cover);
            ui.Fill(new Rect(0f, 0f, ui.W, ui.H), new Color(0.02f, 0.05f, 0.13f, 0.6f));
            if (UiKit.Header(ui, "COLLECTION", UiFormat.Ratio(Collection.Owned(p), Collection.All.Length))) fe.Back(s);
            fe.HandleTopBar(UiKit.TopBar(ui, p), s);

            float total = Mathf.Min(safe.width - 2f * UiKit.Margin, 1760f);
            float x0 = ui.W * 0.5f - total * 0.5f;
            var counters = new Rect(x0, safe.y + 146f, total, 112f);
            DrawCounters(ui, counters, p);

            // Les sets : 4 par ligne, la deuxième ligne centrée.
            const int columns = 4;
            const float gap = 20f;
            float top = counters.yMax + 20f;
            int count = Collection.Sets.Length;
            int rows = (count + columns - 1) / columns;
            float cardW = (total - (columns - 1) * gap) / columns;
            float cardH = Mathf.Min(400f, (safe.yMax - 26f - top - (rows - 1) * gap) / rows);
            for (int i = 0; i < count; i++)
            {
                int row = i / columns, col = i % columns;
                int inRow = Mathf.Min(columns, count - row * columns);
                float rowX = x0 + (total - (inRow * cardW + (inRow - 1) * gap)) * 0.5f;
                var card = new Rect(rowX + col * (cardW + gap), top + row * (cardH + gap), cardW, cardH);
                DrawSet(ui, s, fe, card, i);
            }
        }

        // ------------------------------------------------------------------ Compteurs

        private static Family[] Families => _families ??= new[]
        {
            new Family { Label = "RIDERS", Icon = "person", Items = Shop.Collection(ShopItemKind.Rider) },
            new Family { Label = "PLANCHES", Icon = "snowboard", Items = Shop.Collection(ShopItemKind.Board) },
            new Family { Label = "BONNETS", Icon = "beanie", Items = Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Hat) },
            new Family { Label = "SACS À DOS", Icon = "backpack", Items = Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Pack) },
        };

        private static void DrawCounters(UiCanvas ui, Rect r, PlayerProfile p)
        {
            var families = Families;
            int tiles = families.Length + 1;
            const float gap = 16f;
            float w = (r.width - (tiles - 1) * gap) / tiles;
            for (int i = 0; i < tiles; i++)
            {
                var tile = new Rect(r.x + i * (w + gap), r.y, w, r.height);
                bool sets = i == families.Length;
                int owned = sets ? Collection.Completed(p) : Shop.Owned(p, families[i].Items);
                int all = sets ? Collection.Sets.Length : families[i].Items.Length;
                UiKit.Panel(ui, tile, 24f);
                var pastille = new Rect(tile.x + 16f, tile.y + 16f, 56f, 56f);
                ui.Fill(pastille, sets ? UiTheme.YellowDark : UiTheme.Blue, 16f);
                UiKit.Icon(ui, UiCanvas.Inset(pastille, 10f), sets ? "star" : families[i].Icon, Color.white);
                float tx = pastille.xMax + 14f, tw = tile.xMax - 16f - tx;
                UiKit.FitText(ui, new Rect(tx, tile.y + 12f, tw, 30f), sets ? "SETS COMPLETS" : families[i].Label, 24f, UiTheme.TextDim,
                              UiFont.Black);
                ui.Text(new Rect(tx, tile.y + 38f, tw, 48f), UiFormat.Ratio(owned, all), 42f, owned >= all ? UiTheme.Gold : Color.white,
                        UiFont.Black);
                UiKit.Bar(ui, new Rect(tile.x + 16f, tile.yMax - 24f, tile.width - 32f, 12f), all > 0 ? owned / (float)all : 0f,
                          sets ? UiTheme.Yellow : UiTheme.Sky);
            }
        }

        // ------------------------------------------------------------------ Sets

        private static void DrawSet(UiCanvas ui, IGameSession s, FrontEnd fe, Rect r, int index)
        {
            var p = s.Profile;
            var set = Collection.Sets[index];
            var items = set.Items;
            int owned = Collection.OwnedIn(p, set);
            bool complete = owned == items.Length;
            bool claimed = Collection.IsClaimed(p, set);
            bool ready = complete && !claimed;

            // Carte : dorée et vivante quand le bonus attend, verte une fois récupéré.
            if (ready) ui.Image(UiCanvas.Inflate(r, 30f), "glow", new Color(1f, 0.85f, 0.4f, 0.22f + 0.08f * Mathf.Sin(ui.Time * 3f)), UiFit.Stretch);
            UiKit.Panel(ui, r, 28f, ready ? new Color(0.12f, 0.17f, 0.3f, 0.95f) : (Color?)null);
            Color border = ready ? UiTheme.Yellow : claimed ? UiCanvas.WithAlpha(UiTheme.Green, 0.7f) : UiTheme.Stroke;
            ui.Border(r, border, ready ? 4f : 2f, 28f);

            // Titre, compteur et barre.
            float x = r.x + 22f, w = r.width - 44f;
            string ratio = UiFormat.Ratio(owned, items.Length);
            float ratioW = ui.TextWidth(ratio, 34f, UiFont.Black);
            UiKit.FitText(ui, new Rect(x, r.y + 14f, w - ratioW - 16f, 44f), TitleOf(index), 34f, Color.white, UiFont.Black);
            ui.Text(new Rect(x, r.y + 14f, w, 44f), ratio, 34f, complete ? UiTheme.Gold : UiTheme.Sky, UiFont.Black, UiAlign.Right);
            UiKit.Bar(ui, new Rect(x, r.y + 62f, w, 12f), owned / (float)items.Length, complete ? UiTheme.Gold : UiTheme.Sky);

            // Les objets du set : ceux qui manquent sont grisés, avec un cadenas ; un toucher ouvre leur rayon de la boutique.
            int n = items.Length;
            const float thumbGap = 12f;
            float size = Mathf.Min(96f, (w - (n - 1) * thumbGap) / n);
            float tx = x + (w - (n * size + (n - 1) * thumbGap)) * 0.5f, ty = r.y + 90f;
            var ids = ItemIds[index] ??= MakeIds(index, n);
            for (int k = 0; k < n; k++)
            {
                var item = items[k];
                var cell = new Rect(tx + k * (size + thumbGap), ty, size, size);
                bool has = p.Owns(item);
                if (!has && ui.Button(ids[k], cell).Clicked) fe.OpenShop(ShopTabOf(item), s, ShopKeyOf(item));
                ui.Fill(cell, has ? new Color(1f, 1f, 1f, 0.09f) : new Color(0.01f, 0.03f, 0.09f, 0.6f), 16f);
                ui.Border(cell, has ? UiCanvas.WithAlpha(UiTheme.RarityColor(item.Rarity), 0.7f) : UiTheme.Stroke, 2f, 16f);
                UiKit.ItemImage(ui, UiCanvas.Inset(cell, size * 0.12f), item,
                                has ? Color.white : new Color(0.45f, 0.52f, 0.65f, 0.45f));
                if (has)
                    UiKit.Icon(ui, new Rect(cell.xMax - 26f, cell.y - 6f, 30f, 30f), "check_circle", UiTheme.Green);
                else
                    UiKit.Icon(ui, UiCanvas.Centered(new Vector2(cell.xMax - 16f, cell.yMax - 16f), 26f, 26f), "lock", Color.white);
            }

            // Le prochain objet à trouver et où le trouver ; ou l'état du set.
            float ly = ty + size + 12f;
            var missing = Collection.FirstMissing(p, set);
            if (missing != null)
            {
                var (next, where) = HintOf(missing);
                UiKit.FitText(ui, new Rect(x, ly, w, 36f), next, 28f, Color.white, UiFont.Bold);
                UiKit.FitText(ui, new Rect(x, ly + 34f, w, 32f), where, 24f, UiTheme.TextDim, UiFont.SemiBold);
            }
            else
                UiKit.FitText(ui, new Rect(x, ly, w, 40f), claimed ? "Set complet, bonus récupéré" : "SET COMPLET !", claimed ? 28f : 34f,
                              claimed ? UiTheme.Green : UiTheme.Gold, UiFont.Black);

            // En bas : le bonus du set, et RÉCUPÉRER quand il attend.
            float by = r.yMax - 92f;
            float boxW = Mathf.Clamp(w * 0.42f, 130f, 190f);
            var box = new Rect(x, by, boxW, 74f);
            ui.Fill(box, new Color(0.01f, 0.03f, 0.09f, 0.55f), 18f);
            ui.Text(new Rect(box.x + 12f, box.y + 4f, box.width - 24f, 24f), "BONUS", 20f, UiTheme.TextDim, UiFont.Black);
            DrawReward(ui, new Rect(box.x + 10f, box.y + 26f, box.width - 20f, 44f), set.Reward, claimed ? 0.5f : 1f);
            var action = new Rect(box.xMax + 14f, by, x + w - (box.xMax + 14f), 74f);
            if (ready)
            {
                if (UiKit.Button(ui, ClaimIds[index] ??= "set_claim_" + index, action, "RÉCUPÉRER", null, UiButtonStyle.Primary, true, 32f))
                {
                    var grant = Collection.Claim(p, set);
                    if (grant != null)
                    {
                        s.SaveProfile();
                        fe.Rewards.ShowGrant(s, TitleOf(index) + " COMPLET !", grant, "Collection");
                    }
                }
            }
            else if (claimed)
            {
                UiKit.Icon(ui, new Rect(action.x + 8f, action.center.y - 20f, 40f, 40f), "check_circle", UiTheme.Green);
                UiKit.FitText(ui, new Rect(action.x + 56f, action.y, action.width - 56f, action.height), "RÉCUPÉRÉ", 30f, UiTheme.Green,
                              UiFont.Black);
            }
        }

        /// <summary>Bonus : pièces ou gemmes avec leur image, ou le coffre et sa rareté.</summary>
        private static void DrawReward(UiCanvas ui, Rect r, Reward reward, float alpha)
        {
            ui.Image(new Rect(r.x, r.y, r.height, r.height), reward.Image, UiCanvas.WithAlpha(Color.white, alpha), UiFit.Contain);
            var text = new Rect(r.x + r.height + 8f, r.y, r.width - r.height - 8f, r.height);
            switch (reward.Kind)
            {
                case RewardKind.Coins:
                    UiKit.FitText(ui, text, UiFormat.Number(reward.Amount), 34f, UiCanvas.WithAlpha(UiTheme.Gold, alpha), UiFont.Black);
                    break;
                case RewardKind.Gems:
                    UiKit.FitText(ui, text, UiFormat.Number(reward.Amount), 34f, UiCanvas.WithAlpha(UiTheme.Gem, alpha), UiFont.Black);
                    break;
                default:
                    UiKit.FitText(ui, text, BoardCatalog.RarityName(reward.ChestRarity), 28f,
                                  UiCanvas.WithAlpha(UiTheme.RarityColor(reward.ChestRarity), alpha), UiFont.Black);
                    break;
            }
        }

        private static string TitleOf(int index) => Titles[index] ??= "SET " + Collection.Sets[index].Name.ToUpperInvariant();

        private static string[] MakeIds(int set, int count)
        {
            var ids = new string[count];
            for (int k = 0; k < count; k++) ids[k] = "set_item_" + set + "_" + k;
            return ids;
        }

        /// <summary>Rayon de la boutique d'un objet ; un accessoire offert avec un rider s'obtient avec lui.</summary>
        private static ShopTab ShopTabOf(ShopItem item) => item.Kind switch
        {
            ShopItemKind.Board => ShopTab.Boards,
            ShopItemKind.Accessory when Shop.Find(item.Key) == null => ShopTab.Riders,
            ShopItemKind.Accessory => item.Slot == AccessorySlot.Hat ? ShopTab.Hats : ShopTab.Packs,
            _ => ShopTab.Riders,
        };

        /// <summary>Objet à essayer en boutique : lui-même, ou le rider qui apporte cet accessoire.</summary>
        private static string ShopKeyOf(ShopItem item)
        {
            if (item.Kind != ShopItemKind.Accessory || Shop.Find(item.Key) != null) return item.Key;
            var accessory = AccessoryCatalog.Find(item.Id);
            return accessory?.SignatureOf != null ? ShopItem.KeyOf(ShopItemKind.Rider, accessory.SignatureOf) : null;
        }

        /// <summary>« Prochain : Bonnet Glacier » et où le trouver : la route (si un palier le donne), sinon la boutique.</summary>
        private static (string Next, string Where) HintOf(ShopItem item)
        {
            if (Hints.TryGetValue(item.Key, out var hint)) return hint;
            string where = "En boutique";
            for (int i = 0; i < Road.Steps.Length; i++)
            {
                var reward = Road.Steps[i].Reward;
                if (reward.Kind == RewardKind.Item && reward.Item == item.Key)
                {
                    where = "Boutique ou route (palier " + (i + 1) + ")";
                    break;
                }
            }
            if (item.Kind == ShopItemKind.Accessory && Shop.Find(item.Key) == null)
            {
                var accessory = AccessoryCatalog.Find(item.Id);
                var rider = accessory != null ? RiderCatalog.Find(accessory.SignatureOf) : null;
                where = rider != null ? "Offert avec le rider " + rider.Name : "Offert avec un rider";
            }
            string name = item.Kind == ShopItemKind.Accessory ? item.Name : item.KindName + " " + item.Name;
            hint = ("Prochain : " + name, where);
            Hints[item.Key] = hint;
            return hint;
        }
    }
}
