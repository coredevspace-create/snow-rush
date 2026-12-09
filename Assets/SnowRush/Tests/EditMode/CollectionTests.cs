using System.Collections.Generic;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>
    /// Collection : tous les objets comptés, rangés en sets assortis (chaque objet dans un seul set) ; un set complet
    /// donne une récompense bonus, une seule fois.
    /// </summary>
    public class CollectionTests
    {
        private static void GiveAll(PlayerProfile p, CollectionSet set)
        {
            foreach (var item in set.Items) p.Give(item);
        }

        [Test]
        public void Sets_CoverTheWholeCollection_OncePerItem()
        {
            int families = Shop.Collection(ShopItemKind.Rider).Length + Shop.Collection(ShopItemKind.Board).Length
                           + Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Hat).Length
                           + Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Pack).Length;
            Assert.AreEqual(families, Collection.All.Length);

            var seen = new HashSet<string>();
            var ids = new HashSet<string>();
            foreach (var set in Collection.Sets)
            {
                Assert.IsTrue(ids.Add(set.Id), "identifiant de set en double : " + set.Id);
                Assert.GreaterOrEqual(set.Keys.Length, 3, set.Id);
                Assert.Greater(set.Reward.Worth, 0, set.Id);
                foreach (var key in set.Keys)
                {
                    Assert.IsNotNull(Collection.Find(key), "objet inconnu : " + key);
                    Assert.IsTrue(seen.Add(key), key + " est dans deux sets");
                }
            }
            foreach (var item in Collection.All)
                Assert.IsTrue(seen.Contains(item.Key), item.Key + " n'est dans aucun set");
        }

        [Test]
        public void NewProfile_AlreadyHasTheStartingItems()
        {
            var p = new PlayerProfile();
            Assert.AreEqual(2, Collection.Owned(p), "planche et rider de départ");
            Assert.AreEqual(1, Collection.OwnedIn(p, Collection.FindSet("neige")));
            Assert.AreEqual(1, Collection.OwnedIn(p, Collection.FindSet("foret")));
            Assert.AreEqual(0, Collection.Completed(p));
            Assert.AreEqual(0, Collection.ToClaim(p));
            Assert.IsNull(Collection.Claim(p, Collection.FindSet("neige")), "un set incomplet ne donne rien");
            Assert.AreEqual("Bonnet Neige", Collection.FirstMissing(p, Collection.FindSet("neige")).Name);
        }

        [Test]
        public void CompleteSet_GivesItsBonusOnce()
        {
            var p = new PlayerProfile();
            var neige = Collection.FindSet("neige");
            GiveAll(p, neige);
            Assert.IsTrue(Collection.IsComplete(p, neige));
            Assert.IsNull(Collection.FirstMissing(p, neige));
            Assert.AreEqual(1, Collection.ToClaim(p));

            int coins = p.Coins;
            var grant = Collection.Claim(p, neige);
            Assert.IsNotNull(grant);
            Assert.AreEqual(300, grant.Coins);
            Assert.AreEqual(coins + 300, p.Coins);
            Assert.IsTrue(Collection.IsClaimed(p, neige));
            Assert.AreEqual(0, Collection.ToClaim(p));
            Assert.AreEqual(1, Collection.Completed(p));

            Assert.IsNull(Collection.Claim(p, neige), "une seule fois");
            Assert.AreEqual(coins + 300, p.Coins);
        }

        [Test]
        public void Rider_BringsItsSignatureAccessory_IntoItsSet()
        {
            var p = new PlayerProfile();
            p.Give(Collection.Find("rider:braise"));
            Assert.AreEqual(2, Collection.OwnedIn(p, Collection.FindSet("braise")), "Blaze arrive avec son bonnet");
        }

        [Test]
        public void ChestSet_StoresAnEpicChest()
        {
            var p = new PlayerProfile();
            var neon = Collection.FindSet("neon");
            GiveAll(p, neon);
            var grant = Collection.Claim(p, neon);
            Assert.IsNotNull(grant.NewChest);
            Assert.AreEqual(Rarity.Epique, grant.NewChest.Rarity);
            Assert.Contains(grant.NewChest, p.Chests);
        }

        [Test]
        public void SetOf_FindsTheSetOfAnItem()
        {
            Assert.AreEqual("glacier", Collection.SetOf("board:glacier").Id);
            Assert.AreEqual("braise", Collection.SetOf("acc:bonnet_blaze").Id);
            Assert.IsNull(Collection.SetOf("board:inconnue"));
            Assert.IsNull(Collection.FindSet("inconnu"));
        }

        [Test]
        public void Sanitize_DropsUnknownAndDuplicateSets()
        {
            var p = new PlayerProfile { SetsClaimed = new List<string> { "glacier", "inconnu", "glacier", "or" } };
            p.Sanitize();
            CollectionAssert.AreEqual(new[] { "glacier", "or" }, p.SetsClaimed);

            var old = new PlayerProfile { SetsClaimed = null };
            old.Sanitize();
            Assert.IsNotNull(old.SetsClaimed);
        }
    }
}
