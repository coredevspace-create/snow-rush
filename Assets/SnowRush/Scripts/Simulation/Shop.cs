using System;
using System.Collections.Generic;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Ce que porte le rider : sa tenue (le rider choisi) et ses accessoires (null = aucun à cet emplacement).
    /// Sert à l'équipement du profil comme à l'essayage en boutique.
    /// </summary>
    public readonly struct RiderLook : IEquatable<RiderLook>
    {
        public readonly string Rider;
        public readonly string Hat;
        public readonly string Pack;

        public RiderLook(string rider, string hat, string pack)
        {
            Rider = rider;
            Hat = string.IsNullOrEmpty(hat) ? null : hat;
            Pack = string.IsNullOrEmpty(pack) ? null : pack;
        }

        /// <summary>Accessoire porté à cet emplacement (null = aucun).</summary>
        public string In(AccessorySlot slot) => slot == AccessorySlot.Hat ? Hat : Pack;

        /// <summary>Même tenue avec ce rider : ses accessoires d'origine remplacent ceux des mêmes emplacements.</summary>
        public RiderLook WithRider(RiderDef rider)
            => new RiderLook(rider.Id, rider.SignatureHat ?? Hat, rider.SignaturePack ?? Pack);

        /// <summary>Même tenue avec cet accessoire à son emplacement.</summary>
        public RiderLook With(AccessoryDef accessory)
            => accessory.Slot == AccessorySlot.Hat ? new RiderLook(Rider, accessory.Id, Pack) : new RiderLook(Rider, Hat, accessory.Id);

        /// <summary>Même tenue sans accessoire à cet emplacement.</summary>
        public RiderLook Without(AccessorySlot slot)
            => slot == AccessorySlot.Hat ? new RiderLook(Rider, null, Pack) : new RiderLook(Rider, Hat, null);

        public bool Equals(RiderLook other)
            => string.Equals(Rider, other.Rider, StringComparison.Ordinal) && string.Equals(Hat, other.Hat, StringComparison.Ordinal)
               && string.Equals(Pack, other.Pack, StringComparison.Ordinal);

        public override bool Equals(object obj) => obj is RiderLook other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                int h = Rider != null ? Rider.GetHashCode() : 0;
                h = h * 31 + (Hat != null ? Hat.GetHashCode() : 0);
                return h * 31 + (Pack != null ? Pack.GetHashCode() : 0);
            }
        }

        public static bool operator ==(RiderLook a, RiderLook b) => a.Equals(b);
        public static bool operator !=(RiderLook a, RiderLook b) => !a.Equals(b);

        public override string ToString() => $"{Rider} (bonnet : {Hat ?? "aucun"}, sac : {Pack ?? "aucun"})";
    }

    /// <summary>Famille d'un objet de la boutique.</summary>
    public enum ShopItemKind
    {
        Rider = 0,
        Board = 1,
        Accessory = 2,
    }

    /// <summary>
    /// Un objet de la boutique, quel que soit son catalogue (planche, rider, accessoire) : nom, rareté, prix, niveau.
    /// Tout se paie avec les pièces et les gemmes gagnées en jeu : aucun achat avec de l'argent réel.
    /// </summary>
    public sealed class ShopItem
    {
        public ShopItemKind Kind;
        public string Id;
        public string Name;
        public string Description;
        public Rarity Rarity;
        public int PriceCoins;
        public int PriceGems;
        public int UnlockLevel = 1;
        /// <summary>Emplacement d'un accessoire (sans objet pour les planches et les riders).</summary>
        public AccessorySlot Slot;
        /// <summary>Image dans Resources/UI (vignette du rider, dessin de la planche, vignette de l'accessoire).</summary>
        public string Image;

        /// <summary>Clé unique dans toute la boutique (« board:toxic », « rider:glacier », « acc:bonnet_or »).</summary>
        public string Key => _key ??= KeyOf(Kind, Id);

        private string _key;

        public bool PaidInGems => PriceGems > 0;

        /// <summary>Famille affichée (« Planche », « Rider », « Bonnet », « Sac à dos »).</summary>
        public string KindName => Kind switch
        {
            ShopItemKind.Board => "Planche",
            ShopItemKind.Rider => "Rider",
            _ => AccessoryCatalog.SlotName(Slot),
        };

        public static string KeyOf(ShopItemKind kind, string id) => kind switch
        {
            ShopItemKind.Board => "board:" + id,
            ShopItemKind.Rider => "rider:" + id,
            _ => "acc:" + id,
        };
    }

    /// <summary>Les objets vendus en boutique, rassemblés depuis les catalogues des planches, des riders et des accessoires.</summary>
    public static class Shop
    {
        private static ShopItem[] _all;

        /// <summary>
        /// Tout ce qui s'achète : planches et riders payants, accessoires vendus seuls (pas ceux offerts avec un rider).
        /// Dans l'ordre des catalogues.
        /// </summary>
        public static ShopItem[] All => _all ??= Build();

        private static ShopItem[] Build()
        {
            var items = new List<ShopItem>();
            foreach (var r in RiderCatalog.All)
                if (r.PriceCoins > 0) items.Add(Of(r));
            foreach (var b in BoardCatalog.All)
                if (b.PriceCoins + b.PriceGems > 0) items.Add(Of(b));
            foreach (var a in AccessoryCatalog.All)
                if (a.ForSale) items.Add(Of(a));
            return items.ToArray();
        }

        public static ShopItem Of(RiderDef r) => new ShopItem
        {
            Kind = ShopItemKind.Rider, Id = r.Id, Name = r.Name, Description = r.Description, Rarity = r.Rarity,
            PriceCoins = r.PriceCoins, UnlockLevel = r.UnlockLevel, Image = r.Portrait,
        };

        public static ShopItem Of(BoardDef b) => new ShopItem
        {
            Kind = ShopItemKind.Board, Id = b.Id, Name = b.Name, Description = b.Description, Rarity = b.Rarity,
            PriceCoins = b.PriceCoins, PriceGems = b.PriceGems, UnlockLevel = b.UnlockLevel, Image = "Boards/board_" + b.Id,
        };

        public static ShopItem Of(AccessoryDef a) => new ShopItem
        {
            Kind = ShopItemKind.Accessory, Id = a.Id, Name = a.Name, Description = a.Description, Rarity = a.Rarity,
            PriceCoins = a.PriceCoins, PriceGems = a.PriceGems, UnlockLevel = a.UnlockLevel, Slot = a.Slot, Image = a.Image,
        };

        /// <summary>Objet vendu de cette clé, ou null.</summary>
        public static ShopItem Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var item in All)
                if (item.Key == key) return item;
            return null;
        }

        /// <summary>Objets vendus d'une famille (et d'un emplacement pour les accessoires), dans l'ordre du catalogue.</summary>
        public static List<ShopItem> InCategory(ShopItemKind kind, AccessorySlot slot = AccessorySlot.Hat)
        {
            var list = new List<ShopItem>();
            foreach (var item in All)
                if (item.Kind == kind && (kind != ShopItemKind.Accessory || item.Slot == slot)) list.Add(item);
            return list;
        }

        private static ShopItem[][] _forSale;
        private static ShopItem[][] _collections;

        /// <summary>Comme <see cref="InCategory"/>, gardé en mémoire : rien n'est créé à chaque image de l'écran.</summary>
        public static ShopItem[] ForSale(ShopItemKind kind, AccessorySlot slot = AccessorySlot.Hat)
        {
            _forSale ??= new ShopItem[4][];
            int index = FamilyIndex(kind, slot);
            return _forSale[index] ??= InCategory(kind, slot).ToArray();
        }

        /// <summary>
        /// Toute la collection d'une famille, vendue ou non (rider et planche de départ, accessoires offerts avec un
        /// rider), dans l'ordre du catalogue. Gardée en mémoire.
        /// </summary>
        public static ShopItem[] Collection(ShopItemKind kind, AccessorySlot slot = AccessorySlot.Hat)
        {
            _collections ??= new ShopItem[4][];
            int index = FamilyIndex(kind, slot);
            if (_collections[index] != null) return _collections[index];
            var list = new List<ShopItem>();
            switch (kind)
            {
                case ShopItemKind.Rider:
                    foreach (var r in RiderCatalog.All) list.Add(Of(r));
                    break;
                case ShopItemKind.Board:
                    foreach (var b in BoardCatalog.All) list.Add(Of(b));
                    break;
                default:
                    foreach (var a in AccessoryCatalog.All)
                        if (a.Slot == slot) list.Add(Of(a));
                    break;
            }
            return _collections[index] = list.ToArray();
        }

        /// <summary>Nombre d'objets de la liste que le joueur possède.</summary>
        public static int Owned(PlayerProfile profile, ShopItem[] items)
        {
            int owned = 0;
            foreach (var item in items)
                if (profile.Owns(item)) owned++;
            return owned;
        }

        private static int FamilyIndex(ShopItemKind kind, AccessorySlot slot)
            => kind == ShopItemKind.Rider ? 0 : kind == ShopItemKind.Board ? 1 : slot == AccessorySlot.Hat ? 2 : 3;
    }

    /// <summary>Une offre du jour : un objet à prix réduit, achetable une fois.</summary>
    public sealed class DailyOffer
    {
        public ShopItem Item;
        /// <summary>Remise en pourcentage (sur le prix normal).</summary>
        public int Discount;
        /// <summary>Prix réduit (pièces ou gemmes, selon la monnaie de l'objet).</summary>
        public int PriceCoins, PriceGems;
        /// <summary>Déjà achetée aujourd'hui grâce à cette offre.</summary>
        public bool Bought;
    }

    /// <summary>
    /// Offres du jour de la boutique : trois objets à prix réduit, tirés au premier passage de la journée parmi ce que
    /// le joueur peut acheter (pas encore à lui, niveau atteint), si possible de familles différentes. Elles sont
    /// gardées dans le profil jusqu'au lendemain : en acheter une ne fait pas changer les autres.
    /// Aucun compte à rebours : elles changent simplement chaque jour, et rien n'est perdu à ne pas revenir.
    /// </summary>
    public static class DailyShop
    {
        public const int OfferCount = 3;

        /// <summary>Remises possibles : l'offre vedette (la première), puis les autres.</summary>
        private static readonly int[] FeaturedDiscounts = { 30, 35, 40 };
        private static readonly int[] OtherDiscounts = { 15, 20, 25 };

        private static readonly DateTime Epoch = new DateTime(2026, 1, 1);

        /// <summary>Numéro du jour (date locale du téléphone) : les offres changent à minuit.</summary>
        public static int DayNumber(DateTime localTime) => (int)Math.Floor((localTime.Date - Epoch).TotalDays);

        /// <summary>
        /// Tire les offres de <paramref name="day"/> si celles du profil sont d'un autre jour.
        /// Vrai si le profil a changé (à sauvegarder).
        /// </summary>
        public static bool Refresh(PlayerProfile profile, int day)
        {
            if (profile.OfferDay == day && profile.OfferItems.Count == profile.OfferDiscounts.Count) return false;
            profile.OfferDay = day;
            profile.OfferItems.Clear();
            profile.OfferDiscounts.Clear();
            profile.OffersBought.Clear();

            // Candidats : ce qui n'est pas encore au joueur et que son niveau permet d'acheter, dans un ordre propre au jour.
            int level = profile.Level;
            var candidates = new List<ShopItem>();
            foreach (var item in Shop.All)
                if (!profile.Owns(item) && item.UnlockLevel <= level) candidates.Add(item);
            candidates.Sort((a, b) =>
            {
                int c = Hash(day, a.Key).CompareTo(Hash(day, b.Key));
                return c != 0 ? c : string.CompareOrdinal(a.Key, b.Key);
            });

            // D'abord une famille différente par offre, puis on complète.
            var chosen = new List<ShopItem>(OfferCount);
            foreach (var item in candidates)
            {
                if (chosen.Count >= OfferCount) break;
                bool sameKind = false;
                foreach (var c in chosen) sameKind |= c.Kind == item.Kind;
                if (!sameKind) chosen.Add(item);
            }
            foreach (var item in candidates)
            {
                if (chosen.Count >= OfferCount) break;
                if (!chosen.Contains(item)) chosen.Add(item);
            }

            for (int i = 0; i < chosen.Count; i++)
            {
                var pool = i == 0 ? FeaturedDiscounts : OtherDiscounts;
                profile.OfferItems.Add(chosen[i].Key);
                profile.OfferDiscounts.Add(pool[(int)(Hash(day * 7 + i, chosen[i].Key) % (uint)pool.Length)]);
            }
            return true;
        }

        /// <summary>Offres du jour enregistrées dans le profil (celles d'un objet retiré du catalogue sont ignorées).</summary>
        public static List<DailyOffer> Offers(PlayerProfile profile)
        {
            var offers = new List<DailyOffer>(OfferCount);
            int count = Math.Min(profile.OfferItems.Count, profile.OfferDiscounts.Count);
            for (int i = 0; i < count; i++)
            {
                var item = Shop.Find(profile.OfferItems[i]);
                if (item == null) continue;
                int discount = Math.Clamp(profile.OfferDiscounts[i], 0, 90);
                offers.Add(new DailyOffer
                {
                    Item = item,
                    Discount = discount,
                    PriceCoins = Discounted(item.PriceCoins, discount, 10),
                    PriceGems = Discounted(item.PriceGems, discount, 1),
                    Bought = profile.OffersBought.Contains(item.Key),
                });
            }
            return offers;
        }

        /// <summary>Achète une offre du jour à son prix réduit.</summary>
        public static PlayerProfile.BuyResult Buy(PlayerProfile profile, DailyOffer offer)
        {
            var result = profile.Buy(offer.Item, offer.PriceCoins, offer.PriceGems);
            if (result == PlayerProfile.BuyResult.Bought)
            {
                offer.Bought = true;
                if (!profile.OffersBought.Contains(offer.Item.Key)) profile.OffersBought.Add(offer.Item.Key);
            }
            return result;
        }

        /// <summary>Prix après remise, arrondi au multiple de <paramref name="step"/> le plus proche (jamais gratuit).</summary>
        public static int Discounted(int price, int discount, int step)
        {
            if (price <= 0) return 0;
            double reduced = price * (100 - discount) / 100.0;
            int rounded = (int)Math.Round(reduced / step, MidpointRounding.AwayFromZero) * step;
            return Math.Clamp(rounded, Math.Min(step, price), price);
        }

        /// <summary>Hachage stable (même résultat sur toutes les plateformes, contrairement à string.GetHashCode).</summary>
        private static uint Hash(int day, string key)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)day;
                h *= 16777619u;
                foreach (char c in key)
                {
                    h ^= c;
                    h *= 16777619u;
                }
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return h;
            }
        }
    }
}
