using System;
using System.Collections.Generic;

namespace SnowRush.Simulation
{
    /// <summary>Nature d'une récompense.</summary>
    public enum RewardKind
    {
        Coins = 0,
        Gems = 1,
        /// <summary>Un objet de la boutique (planche, rider, accessoire), offert.</summary>
        Item = 2,
        /// <summary>Un coffre gratuit : son contenu est tiré quand il est gagné et montré avant l'ouverture.</summary>
        Chest = 3,
    }

    /// <summary>
    /// Une récompense du jeu (cadeau du calendrier, mission, palier de la route, set de la collection) : pièces, gemmes,
    /// objet ou coffre. Tout se gagne en jouant : rien ne s'achète avec de l'argent réel.
    /// </summary>
    public readonly struct Reward
    {
        public readonly RewardKind Kind;
        /// <summary>Pièces ou gemmes.</summary>
        public readonly int Amount;
        /// <summary>Objet offert (<see cref="ShopItem.Key"/>).</summary>
        public readonly string Item;
        /// <summary>Rareté du coffre.</summary>
        public readonly Rarity ChestRarity;

        private Reward(RewardKind kind, int amount, string item, Rarity chest)
        {
            Kind = kind;
            Amount = amount;
            Item = item;
            ChestRarity = chest;
        }

        public static Reward Coins(int amount) => new Reward(RewardKind.Coins, amount, null, Rarity.Commune);
        public static Reward Gems(int amount) => new Reward(RewardKind.Gems, amount, null, Rarity.Commune);
        public static Reward ItemOf(ShopItemKind kind, string id) => new Reward(RewardKind.Item, 1, ShopItem.KeyOf(kind, id), Rarity.Commune);
        public static Reward Chest(Rarity rarity) => new Reward(RewardKind.Chest, 1, null, rarity);

        /// <summary>Texte court : « 150 pièces », « 8 gemmes », « Bonnet Neige », « Coffre rare ».</summary>
        public string Label => Kind switch
        {
            RewardKind.Coins => Amount + " pièces",
            RewardKind.Gems => Amount + (Amount > 1 ? " gemmes" : " gemme"),
            RewardKind.Item => Shop.Find(Item)?.Name ?? "Objet",
            _ => Chests.Name(ChestRarity),
        };

        /// <summary>Image de Resources/UI qui la représente.</summary>
        public string Image => Kind switch
        {
            RewardKind.Coins => "coin",
            RewardKind.Gems => "gem",
            RewardKind.Item => Shop.Find(Item)?.Image ?? "gift",
            _ => "chest_closed",
        };

        /// <summary>
        /// Valeur approchée en pièces (une gemme vaut environ 30 pièces) : sert à vérifier qu'une suite de cadeaux
        /// grandit.
        /// </summary>
        public int Worth => Kind switch
        {
            RewardKind.Coins => Amount,
            RewardKind.Gems => Amount * 30,
            RewardKind.Item => Shop.Find(Item) is { } item ? item.PriceCoins + item.PriceGems * 30 : 0,
            _ => Chests.Worth(ChestRarity),
        };
    }

    /// <summary>
    /// Un coffre gratuit gagné en jouant. Son contenu est fixé dès qu'il est gagné et affiché avant l'ouverture : on
    /// sait ce qu'on va recevoir. Il s'ouvre quand on veut, sans attente ; il n'y a jamais de coffre payant.
    /// </summary>
    [Serializable]
    public sealed class ChestData
    {
        /// <summary><see cref="Simulation.Rarity"/> du coffre.</summary>
        public int Tier;
        public int Coins;
        public int Gems;
        /// <summary>Objet offert (<see cref="ShopItem.Key"/>), "" s'il n'y en a pas.</summary>
        public string Item = "";
        /// <summary>D'où vient le coffre (« Calendrier, jour 7 »).</summary>
        public string Source = "";

        public Rarity Rarity => (Rarity)Math.Clamp(Tier, 0, 3);

        /// <summary>Objet du coffre, ou null.</summary>
        public ShopItem ItemDef => string.IsNullOrEmpty(Item) ? null : Shop.Find(Item);
    }

    /// <summary>Ce qu'une récompense a réellement donné, pour l'afficher (pièces, gemmes, objet, coffre ajouté).</summary>
    public sealed class RewardGrant
    {
        /// <summary>Pièces reçues (y compris celles d'un objet déjà possédé).</summary>
        public int Coins;
        /// <summary>Gemmes reçues (y compris celles d'un objet déjà possédé).</summary>
        public int Gems;
        /// <summary>Objet reçu (null : aucun).</summary>
        public ShopItem Item;
        /// <summary>L'objet était déjà au joueur : il est remplacé par <see cref="ConvertedCoins"/> et <see cref="ConvertedGems"/>.</summary>
        public bool ItemConverted;
        public int ConvertedCoins, ConvertedGems;
        /// <summary>Coffre gagné (rangé dans le profil, à ouvrir quand on veut).</summary>
        public ChestData NewChest;
        /// <summary>Coffre qui vient d'être ouvert.</summary>
        public ChestData OpenedChest;
        /// <summary>Multiplicateur de score avant et après (mission récupérée) ; égaux s'il n'a pas bougé.</summary>
        public float MultiplierFrom = 1f, MultiplierTo = 1f;
        public bool MultiplierUp => MultiplierTo > MultiplierFrom + 0.001f;
    }

    public static class Rewards
    {
        /// <summary>
        /// Donne une récompense au joueur. Un objet qu'il a déjà devient de la monnaie (la moitié de son prix) ; un coffre
        /// est rangé dans le profil, son contenu tiré tout de suite.
        /// </summary>
        public static RewardGrant Grant(PlayerProfile profile, Reward reward, string source)
        {
            var grant = new RewardGrant();
            switch (reward.Kind)
            {
                case RewardKind.Coins:
                    profile.Coins += Math.Max(0, reward.Amount);
                    grant.Coins = Math.Max(0, reward.Amount);
                    break;
                case RewardKind.Gems:
                    profile.Gems += Math.Max(0, reward.Amount);
                    grant.Gems = Math.Max(0, reward.Amount);
                    break;
                case RewardKind.Item:
                    GiveItem(profile, Shop.Find(reward.Item), grant);
                    break;
                default:
                    grant.NewChest = Chests.Add(profile, reward.ChestRarity, source);
                    break;
            }
            return grant;
        }

        /// <summary>Donne un objet ; s'il est déjà au joueur, la moitié de son prix à la place.</summary>
        internal static void GiveItem(PlayerProfile profile, ShopItem item, RewardGrant grant)
        {
            if (item == null) return;
            grant.Item = item;
            if (profile.Give(item)) return;
            DuplicateValue(item, out int coins, out int gems);
            grant.ItemConverted = true;
            grant.ConvertedCoins = coins;
            grant.ConvertedGems = gems;
            grant.Coins += coins;
            grant.Gems += gems;
            profile.Coins += coins;
            profile.Gems += gems;
        }

        /// <summary>Ce que vaut un objet déjà possédé reçu en récompense : la moitié de son prix, dans sa monnaie.</summary>
        public static void DuplicateValue(ShopItem item, out int coins, out int gems)
        {
            coins = item.PriceCoins > 0 ? Math.Max(10, item.PriceCoins / 20 * 10) : 0;
            gems = item.PriceGems > 0 ? Math.Max(1, item.PriceGems / 2) : 0;
            if (coins == 0 && gems == 0) coins = 100;
        }

        /// <summary>Hachage stable (identique sur toutes les plateformes).</summary>
        internal static uint Hash(int a, int b)
        {
            unchecked
            {
                uint h = 2166136261u ^ (uint)a;
                h *= 16777619u;
                h ^= (uint)b;
                h *= 16777619u;
                h ^= h >> 16;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return h;
            }
        }
    }

    /// <summary>Les coffres gratuits : tirage du contenu (dès qu'un coffre est gagné) et ouverture.</summary>
    public static class Chests
    {
        public static string Name(Rarity rarity) => rarity switch
        {
            Rarity.Commune => "Coffre commun",
            Rarity.Rare => "Coffre rare",
            Rarity.Epique => "Coffre épique",
            _ => "Coffre légendaire",
        };

        /// <summary>Valeur moyenne d'un coffre en pièces (une gemme vaut environ 30 pièces, un objet son prix).</summary>
        public static int Worth(Rarity rarity) => rarity switch
        {
            Rarity.Commune => 200 + 2 * 30,
            Rarity.Rare => 375 + 6 * 30 + 600,
            _ => 700 + 15 * 30 + 1500,
        };

        /// <summary>
        /// Tire le contenu d'un nouveau coffre et le range dans le profil. Le tirage dépend du nombre de coffres déjà
        /// gagnés : le même profil reçoit toujours le même contenu, et il est montré avant l'ouverture.
        /// </summary>
        public static ChestData Add(PlayerProfile profile, Rarity rarity, string source)
        {
            var chest = Roll(profile, rarity, profile.ChestsEarned);
            chest.Source = source ?? "";
            profile.ChestsEarned++;
            profile.Chests.Add(chest);
            return chest;
        }

        /// <summary>
        /// Contenu d'un coffre : des pièces, des gemmes et, à partir du coffre rare, un objet qu'on n'a pas encore (planche,
        /// rider ou accessoire, d'une rareté de moins que le coffre, jusqu'à deux niveaux au-dessus du sien). Sans objet
        /// à offrir, plus de monnaie.
        /// </summary>
        public static ChestData Roll(PlayerProfile profile, Rarity rarity, int seed)
        {
            uint h = Rewards.Hash(seed * 4 + (int)rarity, 0x5eed);
            var chest = new ChestData { Tier = (int)rarity };
            switch (rarity)
            {
                case Rarity.Commune:
                    chest.Coins = 150 + 25 * (int)(h % 5u);
                    chest.Gems = 2;
                    return chest;
                case Rarity.Rare:
                    chest.Coins = 300 + 50 * (int)(h % 4u);
                    chest.Gems = 6;
                    break;
                default:
                    chest.Coins = 600 + 50 * (int)(h % 5u);
                    chest.Gems = 15;
                    break;
            }
            var item = PickItem(profile, rarity == Rarity.Rare ? Rarity.Commune : Rarity.Rare, h)
                       ?? PickItem(profile, Rarity.Commune, h);
            if (item != null) chest.Item = item.Key;
            else
            {
                // Plus rien à offrir à ce niveau : plus de monnaie à la place.
                chest.Coins += rarity == Rarity.Rare ? 300 : 600;
                chest.Gems += rarity == Rarity.Rare ? 4 : 10;
            }
            return chest;
        }

        /// <summary>Un objet pas encore possédé (ni promis par un autre coffre) de cette rareté, ou null.</summary>
        private static ShopItem PickItem(PlayerProfile profile, Rarity rarity, uint h)
        {
            int maxLevel = profile.Level + 2;
            var candidates = new List<ShopItem>();
            foreach (var item in Shop.All)
            {
                if (item.Rarity != rarity || item.UnlockLevel > maxLevel || profile.Owns(item)) continue;
                bool promised = false;
                foreach (var c in profile.Chests) promised |= c.Item == item.Key;
                if (!promised) candidates.Add(item);
            }
            return candidates.Count == 0 ? null : candidates[(int)(h % (uint)candidates.Count)];
        }

        /// <summary>
        /// Ouvre le coffre n° <paramref name="index"/> du profil, tout de suite et gratuitement : son contenu va au joueur
        /// (un objet obtenu entre-temps devient de la monnaie). Null si ce coffre n'existe pas.
        /// </summary>
        public static RewardGrant Open(PlayerProfile profile, int index)
        {
            if (index < 0 || index >= profile.Chests.Count) return null;
            var chest = profile.Chests[index];
            profile.Chests.RemoveAt(index);
            var grant = new RewardGrant { OpenedChest = chest, Coins = chest.Coins, Gems = chest.Gems };
            profile.Coins += chest.Coins;
            profile.Gems += chest.Gems;
            Rewards.GiveItem(profile, chest.ItemDef, grant);
            profile.ChestsOpened++;
            return grant;
        }
    }

    /// <summary>
    /// Calendrier des cadeaux : 7 cadeaux de plus en plus beaux, un par jour (date du téléphone). Un jour manqué ne
    /// fait rien perdre : le calendrier reprend où on l'a laissé. Après le 7e cadeau, une nouvelle semaine commence.
    /// Aucun compte à rebours : le cadeau suivant est simplement là le lendemain.
    /// </summary>
    public static class DailyGifts
    {
        public const int Days = 7;

        /// <summary>Les 7 cadeaux, dans l'ordre (leur valeur grandit chaque jour).</summary>
        public static readonly Reward[] Calendar =
        {
            Reward.Coins(100),
            Reward.Coins(150),
            Reward.Gems(7),
            Reward.Coins(300),
            Reward.Gems(12),
            Reward.Chest(Rarity.Rare),
            Reward.Chest(Rarity.Epique),
        };

        /// <summary>Un cadeau attend le joueur aujourd'hui (<paramref name="today"/> : <see cref="DailyShop.DayNumber"/>).</summary>
        public static bool Available(PlayerProfile profile, int today) => profile.GiftDay != today;

        /// <summary>Jour (0 à 6) du prochain cadeau à recevoir.</summary>
        public static int NextIndex(PlayerProfile profile) => Math.Clamp(profile.GiftStep, 0, Days - 1);

        /// <summary>Cadeaux déjà reçus dans la semaine affichée (0 à 7 : la semaine reste pleine le jour du 7e cadeau).</summary>
        public static int ClaimedThisWeek(PlayerProfile profile, int today)
            => !Available(profile, today) && NextIndex(profile) == 0 && profile.GiftsClaimed > 0 ? Days : NextIndex(profile);

        /// <summary>Reçoit le cadeau du jour (null s'il a déjà été reçu aujourd'hui).</summary>
        public static RewardGrant Claim(PlayerProfile profile, int today)
        {
            if (!Available(profile, today)) return null;
            int index = NextIndex(profile);
            var grant = Rewards.Grant(profile, Calendar[index], "Calendrier, jour " + (index + 1));
            profile.GiftStep = (index + 1) % Days;
            profile.GiftDay = today;
            profile.GiftsClaimed++;
            return grant;
        }
    }
}
