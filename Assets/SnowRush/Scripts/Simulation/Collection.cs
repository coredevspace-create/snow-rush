using System;
using System.Collections.Generic;

namespace SnowRush.Simulation
{
    /// <summary>
    /// Un set de la collection : quelques objets assortis (un rider et sa tenue, des planches d'un même thème). Quand le
    /// joueur les a tous, une récompense bonus se récupère, une seule fois.
    /// </summary>
    public sealed class CollectionSet
    {
        public readonly string Id;
        /// <summary>Nom affiché après « SET » (« SET GLACIER »).</summary>
        public readonly string Name;
        /// <summary>Clés des objets (<see cref="ShopItem.Key"/>), dans l'ordre d'affichage.</summary>
        public readonly string[] Keys;
        public readonly Reward Reward;

        private ShopItem[] _items;

        public CollectionSet(string id, string name, Reward reward, params string[] keys)
        {
            Id = id;
            Name = name;
            Reward = reward;
            Keys = keys;
        }

        /// <summary>Les objets du set (gardés en mémoire : rien n'est créé à chaque image de l'écran).</summary>
        public ShopItem[] Items => _items ??= Array.ConvertAll(Keys, Collection.Find);
    }

    /// <summary>
    /// La collection : tous les riders, planches, bonnets et sacs du jeu (vendus ou non), comptés (« 3/11 planches ») et
    /// rangés en sets assortis. Chaque objet appartient à un set et à un seul ; un set complet donne une récompense bonus
    /// qui se récupère à la main. Rien ne se perd : un set reste complet, sa récompense attend.
    /// </summary>
    public static class Collection
    {
        /// <summary>Les sets, du plus facile (objets de départ et premiers achats) au plus rare.</summary>
        public static readonly CollectionSet[] Sets =
        {
            new CollectionSet("neige", "Neige", Reward.Coins(300), "board:mountain_vibes", "acc:bonnet_neige", "board:smiley"),
            new CollectionSet("foret", "Forêt", Reward.Gems(10), "rider:kaki", "board:forest", "acc:bonnet_sapin", "acc:sac_kaki"),
            new CollectionSet("glacier", "Glacier", Reward.Gems(20), "rider:glacier", "board:glacier", "acc:bonnet_glacier", "acc:sac_glacier"),
            new CollectionSet("braise", "Braise", Reward.Gems(20), "rider:braise", "acc:bonnet_blaze", "acc:sac_braise", "board:crossbones"),
            new CollectionSet("aurore", "Aurore", Reward.Gems(30), "rider:aurore", "acc:sac_nova", "acc:bonnet_aurore", "board:aurora"),
            new CollectionSet("neon", "Néon", Reward.Chest(Rarity.Epique), "board:toxic", "board:lightning", "board:midnight", "acc:sac_minuit"),
            new CollectionSet("or", "Or", Reward.Gems(50), "board:gold_rush", "board:royal", "acc:bonnet_or"),
        };

        private static ShopItem[] _all;

        /// <summary>Toute la collection, famille par famille : riders, planches, bonnets, sacs à dos.</summary>
        public static ShopItem[] All => _all ??= Build();

        private static ShopItem[] Build()
        {
            var items = new List<ShopItem>();
            items.AddRange(Shop.Collection(ShopItemKind.Rider));
            items.AddRange(Shop.Collection(ShopItemKind.Board));
            items.AddRange(Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Hat));
            items.AddRange(Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Pack));
            return items.ToArray();
        }

        /// <summary>Objet de la collection de cette clé (vendu ou non : rider de départ, bonnet de Blaze…), ou null.</summary>
        public static ShopItem Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            foreach (var item in All)
                if (item.Key == key) return item;
            return null;
        }

        /// <summary>Set de cet identifiant, ou null.</summary>
        public static CollectionSet FindSet(string id)
        {
            foreach (var set in Sets)
                if (set.Id == id) return set;
            return null;
        }

        /// <summary>Le set auquel appartient l'objet de cette clé, ou null.</summary>
        public static CollectionSet SetOf(string key)
        {
            foreach (var set in Sets)
                if (Array.IndexOf(set.Keys, key) >= 0) return set;
            return null;
        }

        /// <summary>Objets de la collection que le joueur possède.</summary>
        public static int Owned(PlayerProfile profile) => Shop.Owned(profile, All);

        /// <summary>Objets du set que le joueur possède.</summary>
        public static int OwnedIn(PlayerProfile profile, CollectionSet set) => Shop.Owned(profile, set.Items);

        public static bool IsComplete(PlayerProfile profile, CollectionSet set) => OwnedIn(profile, set) == set.Items.Length;

        public static bool IsClaimed(PlayerProfile profile, CollectionSet set) => profile.SetsClaimed.Contains(set.Id);

        /// <summary>Sets complets (récompense récupérée ou non).</summary>
        public static int Completed(PlayerProfile profile)
        {
            int n = 0;
            foreach (var set in Sets)
                if (IsComplete(profile, set)) n++;
            return n;
        }

        /// <summary>Sets complets dont la récompense attend (pastille rouge).</summary>
        public static int ToClaim(PlayerProfile profile)
        {
            int n = 0;
            foreach (var set in Sets)
                if (IsComplete(profile, set) && !IsClaimed(profile, set)) n++;
            return n;
        }

        /// <summary>Premier objet du set qui manque au joueur, ou null si le set est complet.</summary>
        public static ShopItem FirstMissing(PlayerProfile profile, CollectionSet set)
        {
            foreach (var item in set.Items)
                if (!profile.Owns(item)) return item;
            return null;
        }

        /// <summary>
        /// Récupère la récompense d'un set complet (une seule fois). Null si le set n'est pas complet ou déjà récupéré.
        /// </summary>
        public static RewardGrant Claim(PlayerProfile profile, CollectionSet set)
        {
            if (set == null || !IsComplete(profile, set) || IsClaimed(profile, set)) return null;
            profile.SetsClaimed.Add(set.Id);
            return Rewards.Grant(profile, set.Reward, "Set " + set.Name);
        }
    }
}
