using System.Collections.Generic;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Récompenses : calendrier des cadeaux (jamais de punition), coffres gratuits au contenu connu d'avance.</summary>
    public class RewardsTests
    {
        private const int Today = 400;

        private static PlayerProfile AtLevel(int level)
        {
            var p = new PlayerProfile();
            while (p.Level < level) p.Xp += 200;
            return p;
        }

        // ------------------------------------------------------------------ Calendrier

        [Test]
        public void Calendar_FirstLaunch_HasAGift_OnlyOnePerDay()
        {
            var p = new PlayerProfile();
            Assert.IsTrue(DailyGifts.Available(p, Today), "un cadeau attend le joueur dès le premier lancement");
            var grant = DailyGifts.Claim(p, Today);
            Assert.IsNotNull(grant);
            Assert.AreEqual(100, grant.Coins);
            Assert.AreEqual(100, p.Coins);
            Assert.IsFalse(DailyGifts.Available(p, Today));
            Assert.IsNull(DailyGifts.Claim(p, Today), "un seul cadeau par jour");
            Assert.AreEqual(100, p.Coins);
            Assert.IsTrue(DailyGifts.Available(p, Today + 1), "le suivant est là le lendemain");
        }

        [Test]
        public void Calendar_MissedDays_LoseNothing_ItResumesWhereItStopped()
        {
            var p = new PlayerProfile();
            DailyGifts.Claim(p, Today);
            DailyGifts.Claim(p, Today + 1);
            Assert.AreEqual(2, DailyGifts.NextIndex(p));
            // Dix jours sans jouer : on reprend au jour 3, rien n'est remis à zéro.
            var grant = DailyGifts.Claim(p, Today + 11);
            Assert.AreEqual(7, grant.Gems, "jour 3 : des gemmes");
            Assert.AreEqual(3, DailyGifts.NextIndex(p));
            Assert.AreEqual(250, p.Coins);
        }

        [Test]
        public void Calendar_GiftsGrowEveryDay_AndEndWithChests()
        {
            for (int i = 1; i < DailyGifts.Days; i++)
                Assert.Greater(DailyGifts.Calendar[i].Worth, DailyGifts.Calendar[i - 1].Worth, "jour " + (i + 1));
            Assert.AreEqual(RewardKind.Chest, DailyGifts.Calendar[DailyGifts.Days - 1].Kind);
            Assert.AreEqual(Rarity.Epique, DailyGifts.Calendar[DailyGifts.Days - 1].ChestRarity);
        }

        [Test]
        public void Calendar_SevenDays_GiveAllGifts_ThenANewWeekStarts()
        {
            var p = new PlayerProfile();
            for (int day = 0; day < DailyGifts.Days; day++)
            {
                Assert.AreEqual(day, DailyGifts.ClaimedThisWeek(p, Today + day));
                Assert.IsNotNull(DailyGifts.Claim(p, Today + day));
            }
            Assert.AreEqual(100 + 150 + 300, p.Coins);
            Assert.AreEqual(7 + 12, p.Gems);
            Assert.AreEqual(2, p.Chests.Count, "jours 6 et 7 : un coffre rare et un coffre épique");
            Assert.AreEqual(Rarity.Rare, p.Chests[0].Rarity);
            Assert.AreEqual(Rarity.Epique, p.Chests[1].Rarity);
            Assert.AreEqual("Calendrier, jour 7", p.Chests[1].Source);
            Assert.AreEqual(DailyGifts.Days, DailyGifts.ClaimedThisWeek(p, Today + 6), "la semaine reste pleine le jour du 7e cadeau");
            Assert.AreEqual(0, DailyGifts.ClaimedThisWeek(p, Today + 7), "le lendemain, une nouvelle semaine");
            Assert.AreEqual(100, DailyGifts.Claim(p, Today + 7).Coins);
        }

        // ------------------------------------------------------------------ Coffres

        [Test]
        public void Chest_ContentIsFixedWhenEarned_AndOpeningGivesExactlyIt()
        {
            var p = AtLevel(3);
            var chest = Rewards.Grant(p, Reward.Chest(Rarity.Rare), "test").NewChest;
            Assert.IsNotNull(chest);
            Assert.AreEqual(1, p.Chests.Count);
            Assert.Greater(chest.Coins, 0);
            Assert.Greater(chest.Gems, 0);
            var item = chest.ItemDef;
            Assert.IsNotNull(item, "un coffre rare offre un objet qu'on n'a pas");
            Assert.AreEqual(Rarity.Commune, item.Rarity);
            Assert.IsFalse(p.Owns(item));

            int coins = p.Coins, gems = p.Gems;
            var grant = Chests.Open(p, 0);
            Assert.AreSame(chest, grant.OpenedChest);
            Assert.AreEqual(coins + chest.Coins, p.Coins);
            Assert.AreEqual(gems + chest.Gems, p.Gems);
            Assert.IsTrue(p.Owns(item));
            Assert.IsFalse(grant.ItemConverted);
            Assert.AreEqual(0, p.Chests.Count);
            Assert.AreEqual(1, p.ChestsOpened);
            Assert.IsNull(Chests.Open(p, 0), "plus de coffre à ouvrir");
        }

        [Test]
        public void Chest_ItemObtainedBeforeOpening_BecomesHalfItsPrice()
        {
            var p = AtLevel(3);
            var chest = Rewards.Grant(p, Reward.Chest(Rarity.Rare), "test").NewChest;
            var item = chest.ItemDef;
            Assert.IsTrue(p.Give(item), "obtenu entre-temps (boutique, autre récompense)");
            Rewards.DuplicateValue(item, out int extraCoins, out int extraGems);
            Assert.Greater(extraCoins + extraGems, 0);
            int coins = p.Coins, gems = p.Gems;
            var grant = Chests.Open(p, 0);
            Assert.IsTrue(grant.ItemConverted);
            Assert.AreEqual(coins + chest.Coins + extraCoins, p.Coins);
            Assert.AreEqual(gems + chest.Gems + extraGems, p.Gems);
        }

        [Test]
        public void Chest_UnopenedChests_NeverPromiseTheSameItem()
        {
            var p = AtLevel(5);
            var items = new HashSet<string>();
            for (int i = 0; i < 4; i++)
            {
                var chest = Rewards.Grant(p, Reward.Chest(Rarity.Rare), "test").NewChest;
                if (chest.Item != "") Assert.IsTrue(items.Add(chest.Item), chest.Item);
            }
            Assert.GreaterOrEqual(items.Count, 3);
        }

        [Test]
        public void Chest_EpicChest_OffersARareItem_WithinReachOfTheLevel()
        {
            var p = AtLevel(1);
            var chest = Rewards.Grant(p, Reward.Chest(Rarity.Epique), "test").NewChest;
            var item = chest.ItemDef;
            Assert.IsNotNull(item);
            Assert.AreEqual(Rarity.Rare, item.Rarity);
            Assert.LessOrEqual(item.UnlockLevel, p.Level + 2);
        }

        [Test]
        public void Chest_NothingLeftToOffer_GivesMoreCurrencyInstead()
        {
            var p = AtLevel(10);
            foreach (var item in Shop.All) p.Give(item);
            var rare = Chests.Roll(p, Rarity.Rare, 3);
            var epic = Chests.Roll(p, Rarity.Epique, 3);
            Assert.AreEqual("", rare.Item);
            Assert.AreEqual("", epic.Item);
            Assert.GreaterOrEqual(rare.Coins, 600);
            Assert.GreaterOrEqual(epic.Coins, 1200);
            Assert.GreaterOrEqual(epic.Gems, 25);
        }

        [Test]
        public void Chest_SameProfileAndSeed_SameContent()
        {
            var a = Chests.Roll(AtLevel(4), Rarity.Epique, 12);
            var b = Chests.Roll(AtLevel(4), Rarity.Epique, 12);
            Assert.AreEqual(a.Coins, b.Coins);
            Assert.AreEqual(a.Gems, b.Gems);
            Assert.AreEqual(a.Item, b.Item);
        }

        [Test]
        public void Reward_ItemAlreadyOwned_BecomesCurrency_NewItemIsGiven()
        {
            var p = new PlayerProfile();
            var board = Reward.ItemOf(ShopItemKind.Board, "smiley");
            var first = Rewards.Grant(p, board, "test");
            Assert.IsFalse(first.ItemConverted);
            Assert.IsTrue(p.Owns("smiley"));
            var second = Rewards.Grant(p, board, "test");
            Assert.IsTrue(second.ItemConverted);
            Assert.AreEqual(350, second.ConvertedCoins, "la moitié de 700 pièces");
            Assert.AreEqual(350, p.Coins);
        }

        [Test]
        public void Reward_RiderGift_ComesWithItsSignatureAccessory()
        {
            var p = new PlayerProfile();
            Rewards.Grant(p, Reward.ItemOf(ShopItemKind.Rider, "braise"), "test");
            Assert.IsTrue(p.OwnsRider("braise"));
            Assert.IsTrue(p.OwnsAccessory("bonnet_blaze"));
        }

        [Test]
        public void Sanitize_RepairsChestsAndCalendar()
        {
            var p = new PlayerProfile
            {
                Chests = new List<ChestData> { null, new ChestData { Tier = 9, Coins = -5, Item = "board:inconnue", Source = null } },
                GiftStep = 12,
                ChestsEarned = -3,
            };
            p.Sanitize();
            Assert.AreEqual(1, p.Chests.Count);
            Assert.AreEqual(3, p.Chests[0].Tier);
            Assert.AreEqual(0, p.Chests[0].Coins);
            Assert.AreEqual("", p.Chests[0].Item);
            Assert.AreEqual("", p.Chests[0].Source);
            Assert.AreEqual(0, p.GiftStep);
            Assert.AreEqual(0, p.ChestsEarned);

            var old = new PlayerProfile { Chests = null };
            old.Sanitize();
            Assert.IsNotNull(old.Chests);
        }
    }
}
