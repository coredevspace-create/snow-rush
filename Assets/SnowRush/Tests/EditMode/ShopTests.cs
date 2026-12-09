using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SnowRush.Simulation.Tests
{
    /// <summary>Boutique : accessoires, tenue complète du rider, objets vendus et offres du jour.</summary>
    public class ShopTests
    {
        /// <summary>Profil au niveau 10, assez riche pour tout acheter.</summary>
        private static PlayerProfile Rich()
        {
            var p = new PlayerProfile { Coins = 100000, Gems = 10000 };
            while (p.Level < 10) p.Xp += 1000;
            return p;
        }

        // ------------------------------------------------------------------ Catalogues

        [Test]
        public void Riders_HaveAmericanDisplayNames_AndKeepTheirIds()
        {
            Assert.AreEqual("Chase", RiderCatalog.Get("kaki").Name);
            Assert.AreEqual("Skye", RiderCatalog.Get("glacier").Name);
            Assert.AreEqual("Blaze", RiderCatalog.Get("braise").Name);
            Assert.AreEqual("Nova", RiderCatalog.Get("aurore").Name);
            Assert.AreEqual("kaki", RiderCatalog.DefaultRider, "les sauvegardes gardent l'identifiant d'origine");
        }

        [Test]
        public void AccessoryCatalog_HasUniqueIds_SignaturesThatMatchTheirRider_AndPrices()
        {
            var ids = new HashSet<string>();
            foreach (var a in AccessoryCatalog.All)
            {
                Assert.IsTrue(ids.Add(a.Id), a.Id);
                Assert.IsFalse(string.IsNullOrEmpty(a.Name), a.Id);
                Assert.AreEqual("Accessories/acc_" + a.Id, a.Image);
                if (a.SignatureOf != null)
                {
                    var rider = RiderCatalog.Find(a.SignatureOf);
                    Assert.IsNotNull(rider, a.Id + " : rider inconnu");
                    Assert.AreEqual(a.Id, rider.Signature(a.Slot), a.Id + " doit être l'accessoire d'origine de " + rider.Id);
                    Assert.IsFalse(a.ForSale);
                    continue;
                }
                Assert.IsTrue(a.PriceCoins > 0 ^ a.PriceGems > 0, a.Id + " : un seul prix, en pièces ou en gemmes");
            }
            foreach (var r in RiderCatalog.All)
            {
                foreach (AccessorySlot slot in Enum.GetValues(typeof(AccessorySlot)))
                {
                    string id = r.Signature(slot);
                    if (id == null) continue;
                    var a = AccessoryCatalog.Find(id);
                    Assert.IsNotNull(a, r.Id + " : accessoire d'origine inconnu " + id);
                    Assert.AreEqual(slot, a.Slot, id);
                    Assert.AreEqual(r.Id, a.SignatureOf, id);
                }
            }
            Assert.IsNull(AccessoryCatalog.Find(""));
            Assert.IsNull(AccessoryCatalog.Find(null));
            Assert.IsNull(AccessoryCatalog.Find("inconnu"));
        }

        // ------------------------------------------------------------------ Accessoires et tenue

        [Test]
        public void BuyingARider_GivesItsAccessory_AndEquippingHimPutsItOn()
        {
            var p = Rich();
            var blaze = RiderCatalog.Get("braise");
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, p.Buy(blaze));
            Assert.IsTrue(p.OwnsAccessory("bonnet_blaze"), "le bonnet de Blaze est offert avec lui");
            Assert.AreEqual("", p.EquippedHat, "acheter n'équipe rien");

            Assert.IsTrue(p.EquipRider("braise"));
            Assert.AreEqual("bonnet_blaze", p.EquippedHat);
            Assert.AreEqual(new RiderLook("braise", "bonnet_blaze", null), p.Look);

            // Un autre rider garde le bonnet (les accessoires se portent avec tout rider).
            Assert.IsTrue(p.EquipRider("kaki"));
            Assert.AreEqual("bonnet_blaze", p.EquippedHat);
            p.Unequip(AccessorySlot.Hat);
            Assert.AreEqual("", p.EquippedHat);
            Assert.AreEqual(new RiderLook("kaki", null, null), p.Look);
        }

        [Test]
        public void SignatureAccessories_AreNotSoldAlone()
        {
            var p = Rich();
            Assert.AreEqual(PlayerProfile.BuyResult.NotForSale, p.CanBuy(AccessoryCatalog.Find("bonnet_blaze")));
            Assert.AreEqual(PlayerProfile.BuyResult.NotForSale, p.Buy(AccessoryCatalog.Find("sac_nova")));
            Assert.IsFalse(p.OwnsAccessory("sac_nova"));
            Assert.IsFalse(p.EquipAccessory("sac_nova"), "on n'équipe que ce qu'on possède");
        }

        [Test]
        public void Accessories_AreBoughtWithEarnedCurrency_AndWornPerSlot()
        {
            var p = new PlayerProfile { Coins = 900 };
            var neige = AccessoryCatalog.Find("bonnet_neige");
            var kaki = AccessoryCatalog.Find("sac_kaki");
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, p.Buy(neige));
            Assert.AreEqual(900 - neige.PriceCoins, p.Coins);
            Assert.AreEqual(PlayerProfile.BuyResult.AlreadyOwned, p.Buy(neige));
            Assert.AreEqual(PlayerProfile.BuyResult.NotEnoughCoins, p.Buy(kaki), "plus assez de pièces");

            Assert.IsTrue(p.EquipAccessory("bonnet_neige"));
            Assert.AreEqual("bonnet_neige", p.EquippedHat);
            Assert.AreEqual("", p.EquippedPack, "chaque accessoire a son emplacement");

            var or = AccessoryCatalog.Find("bonnet_or");
            Assert.AreEqual(PlayerProfile.BuyResult.LevelTooLow, p.CanBuy(or));
            var rich = Rich();
            rich.Gems = or.PriceGems - 1;
            Assert.AreEqual(PlayerProfile.BuyResult.NotEnoughGems, rich.CanBuy(or));
            rich.Gems = or.PriceGems;
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, rich.Buy(or));
            Assert.AreEqual(0, rich.Gems);
        }

        [Test]
        public void RiderLook_WithRider_PutsOnItsAccessories_AndKeepsTheOthers()
        {
            var look = new RiderLook("kaki", "bonnet_neige", "sac_kaki");
            Assert.AreEqual(new RiderLook("braise", "bonnet_blaze", "sac_kaki"), look.WithRider(RiderCatalog.Get("braise")));
            Assert.AreEqual(new RiderLook("glacier", "bonnet_neige", "sac_kaki"), look.WithRider(RiderCatalog.Get("glacier")));
            Assert.AreEqual(new RiderLook("kaki", "bonnet_neige", "sac_glacier"), look.With(AccessoryCatalog.Find("sac_glacier")));
            Assert.AreEqual(new RiderLook("kaki", null, "sac_kaki"), look.Without(AccessorySlot.Hat));
            Assert.AreEqual(new RiderLook("kaki", "", ""), new RiderLook("kaki", null, null), "vide et null : aucun accessoire");
            Assert.IsNull(new RiderLook("kaki", "", null).In(AccessorySlot.Hat));
            Assert.AreEqual("sac_kaki", look.In(AccessorySlot.Pack));
        }

        // ------------------------------------------------------------------ Sauvegardes

        [Test]
        public void Sanitize_MigratesAnOldSave_TheRiderKeepsHisAccessory()
        {
            var p = new PlayerProfile { Version = 1, EquippedRider = "braise", OwnedAccessories = null, EquippedHat = null, EquippedPack = null };
            p.OwnedRiders.Add("braise");
            p.Sanitize();
            Assert.AreEqual(PlayerProfile.CurrentVersion, p.Version);
            Assert.IsTrue(p.OwnsAccessory("bonnet_blaze"), "accessoire offert avec un rider déjà débloqué");
            Assert.AreEqual("bonnet_blaze", p.EquippedHat, "Blaze garde son bonnet après la mise à jour");
            Assert.AreEqual("", p.EquippedPack);

            // Profil à jour : un bonnet retiré par le joueur le reste.
            var q = new PlayerProfile { EquippedRider = "braise" };
            q.OwnedRiders.Add("braise");
            q.Sanitize();
            Assert.IsTrue(q.OwnsAccessory("bonnet_blaze"));
            Assert.AreEqual("", q.EquippedHat);
        }

        [Test]
        public void Sanitize_RemovesUnknownWrongSlotOrUnownedAccessories()
        {
            var p = new PlayerProfile { EquippedHat = "sac_kaki", EquippedPack = "inconnu" };
            p.OwnedAccessories.AddRange(new[] { "sac_kaki", "inconnu" });
            p.Sanitize();
            CollectionAssert.AreEqual(new[] { "sac_kaki" }, p.OwnedAccessories);
            Assert.AreEqual("", p.EquippedHat, "un sac ne se porte pas comme bonnet");
            Assert.AreEqual("", p.EquippedPack);

            var q = new PlayerProfile { EquippedHat = "bonnet_or" };
            q.Sanitize();
            Assert.AreEqual("", q.EquippedHat, "accessoire non possédé");
        }

        // ------------------------------------------------------------------ Objets vendus

        [Test]
        public void Shop_SellsEverythingExceptFreeItemsAndSignatures_WithUniqueKeys()
        {
            var keys = new HashSet<string>();
            foreach (var item in Shop.All)
            {
                Assert.IsTrue(keys.Add(item.Key), item.Key);
                Assert.AreSame(item, Shop.Find(item.Key));
                Assert.Greater(item.PriceCoins + item.PriceGems, 0, item.Key);
                Assert.IsFalse(string.IsNullOrEmpty(item.Image), item.Key);
            }
            Assert.IsNull(Shop.Find("board:" + BoardCatalog.DefaultBoard), "la planche de départ est offerte");
            Assert.IsNull(Shop.Find("rider:" + RiderCatalog.DefaultRider), "le rider de départ est offert");
            Assert.IsNull(Shop.Find("acc:bonnet_blaze"), "offert avec Blaze, pas vendu seul");

            int accessoriesForSale = 0;
            foreach (var a in AccessoryCatalog.All) if (a.ForSale) accessoriesForSale++;
            Assert.AreEqual(BoardCatalog.All.Length - 1, Shop.InCategory(ShopItemKind.Board).Count);
            Assert.AreEqual(RiderCatalog.All.Length - 1, Shop.InCategory(ShopItemKind.Rider).Count);
            Assert.AreEqual(accessoriesForSale,
                            Shop.InCategory(ShopItemKind.Accessory, AccessorySlot.Hat).Count
                            + Shop.InCategory(ShopItemKind.Accessory, AccessorySlot.Pack).Count);
            foreach (var hat in Shop.InCategory(ShopItemKind.Accessory, AccessorySlot.Hat))
                Assert.AreEqual(AccessorySlot.Hat, hat.Slot);
        }

        [Test]
        public void Collection_HoldsEveryItem_SoldOrGiven_AndCountsWhatThePlayerOwns()
        {
            var riders = Shop.Collection(ShopItemKind.Rider);
            var boards = Shop.Collection(ShopItemKind.Board);
            var hats = Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Hat);
            var packs = Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Pack);
            Assert.AreEqual(RiderCatalog.All.Length, riders.Length);
            Assert.AreEqual(BoardCatalog.All.Length, boards.Length);
            Assert.AreEqual(AccessoryCatalog.All.Length, hats.Length + packs.Length);
            Assert.AreSame(hats, Shop.Collection(ShopItemKind.Accessory, AccessorySlot.Hat), "gardée en mémoire");
            Assert.AreEqual("bonnet_blaze", hats[0].Id, "le bonnet offert avec Blaze fait partie de la collection");
            foreach (var pack in packs) Assert.AreEqual(AccessorySlot.Pack, pack.Slot);

            var forSale = Shop.ForSale(ShopItemKind.Accessory, AccessorySlot.Pack);
            Assert.AreSame(forSale, Shop.ForSale(ShopItemKind.Accessory, AccessorySlot.Pack));
            Assert.AreEqual(Shop.InCategory(ShopItemKind.Accessory, AccessorySlot.Pack).Count, forSale.Length);

            var p = new PlayerProfile();
            Assert.AreEqual(1, Shop.Owned(p, riders), "le rider de départ");
            Assert.AreEqual(1, Shop.Owned(p, boards), "la planche de départ");
            Assert.AreEqual(0, Shop.Owned(p, hats));
            var rich = Rich();
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, rich.Buy(RiderCatalog.Get("braise")));
            Assert.AreEqual(1, Shop.Owned(rich, hats), "Blaze vient avec son bonnet");
        }

        // ------------------------------------------------------------------ Offres du jour

        [Test]
        public void DayNumber_ChangesAtLocalMidnight()
        {
            int day = DailyShop.DayNumber(new DateTime(2026, 12, 9, 23, 59, 0));
            Assert.AreEqual(day, DailyShop.DayNumber(new DateTime(2026, 12, 9, 0, 0, 1)));
            Assert.AreEqual(day + 1, DailyShop.DayNumber(new DateTime(2026, 12, 10, 0, 0, 1)));
        }

        [Test]
        public void DailyOffers_AreStableForTheDay_VariedByKind_AndChangeOtherDays()
        {
            var p = Rich();
            Assert.IsTrue(DailyShop.Refresh(p, 400));
            var offers = DailyShop.Offers(p);
            Assert.AreEqual(DailyShop.OfferCount, offers.Count);
            var kinds = new HashSet<ShopItemKind>();
            foreach (var o in offers) kinds.Add(o.Item.Kind);
            Assert.AreEqual(3, kinds.Count, "une planche, un rider, un accessoire quand c'est possible");
            Assert.GreaterOrEqual(offers[0].Discount, 30, "l'offre vedette a la plus grosse remise");
            for (int i = 1; i < offers.Count; i++) Assert.Less(offers[i].Discount, offers[0].Discount);

            Assert.IsFalse(DailyShop.Refresh(p, 400), "même jour : mêmes offres");
            Assert.AreEqual(Signature(offers), Signature(DailyShop.Offers(p)));

            var seen = new HashSet<string> { Signature(offers) };
            for (int day = 401; day < 407; day++)
            {
                Assert.IsTrue(DailyShop.Refresh(p, day));
                seen.Add(Signature(DailyShop.Offers(p)));
            }
            Assert.GreaterOrEqual(seen.Count, 5, "les offres changent d'un jour à l'autre");

            // Le même jour donne les mêmes offres à profil égal (tirage stable, pas de hasard).
            var q = Rich();
            DailyShop.Refresh(q, 400);
            Assert.AreEqual(Signature(offers), Signature(DailyShop.Offers(q)));
        }

        [Test]
        public void DailyOffers_OnlyOfferWhatThePlayerCanBuy_AndBuyingOneKeepsTheOthers()
        {
            var p = new PlayerProfile { Coins = 5000 }; // niveau 1
            DailyShop.Refresh(p, 512);
            var offers = DailyShop.Offers(p);
            Assert.Greater(offers.Count, 0);
            foreach (var o in offers)
            {
                Assert.IsFalse(p.Owns(o.Item), o.Item.Key);
                Assert.LessOrEqual(o.Item.UnlockLevel, p.Level, o.Item.Key + " : niveau trop haut pour une offre");
                Assert.Less(o.PriceCoins + o.PriceGems, o.Item.PriceCoins + o.Item.PriceGems, "prix réduit");
            }
            string before = Signature(offers);

            var first = offers[0];
            int coins = p.Coins;
            Assert.AreEqual(PlayerProfile.BuyResult.Bought, DailyShop.Buy(p, first));
            Assert.AreEqual(coins - first.PriceCoins, p.Coins, "payé au prix réduit");
            Assert.IsTrue(p.Owns(first.Item));
            Assert.AreEqual(PlayerProfile.BuyResult.AlreadyOwned, DailyShop.Buy(p, first));

            Assert.IsFalse(DailyShop.Refresh(p, 512));
            var after = DailyShop.Offers(p);
            Assert.AreEqual(before, Signature(after), "acheter une offre ne change pas les autres");
            Assert.IsTrue(after[0].Bought);
            Assert.IsFalse(after.Count > 1 && after[1].Bought);

            // Le lendemain : nouvelles offres, l'objet acheté n'y est plus.
            Assert.IsTrue(DailyShop.Refresh(p, 513));
            foreach (var o in DailyShop.Offers(p))
            {
                Assert.AreNotEqual(first.Item.Key, o.Item.Key);
                Assert.IsFalse(o.Bought);
            }
        }

        [Test]
        public void DailyOffers_AreEmptyWhenEverythingIsOwned()
        {
            var p = Rich();
            foreach (var item in Shop.All) p.Buy(item);
            DailyShop.Refresh(p, 77);
            Assert.AreEqual(0, DailyShop.Offers(p).Count);
        }

        [Test]
        public void Discounted_RoundsToTheCurrencyStep_AndIsNeverFree()
        {
            Assert.AreEqual(1260, DailyShop.Discounted(1800, 30, 10));
            Assert.AreEqual(33, DailyShop.Discounted(50, 35, 1));
            Assert.AreEqual(5, DailyShop.Discounted(5, 90, 10));
            Assert.AreEqual(0, DailyShop.Discounted(0, 30, 10), "pas de prix dans cette monnaie");
        }

        [Test]
        public void Sanitize_ClearsDamagedOffers()
        {
            var p = new PlayerProfile { OfferDay = 12 };
            p.OfferItems.Add("board:toxic");
            p.Sanitize();
            Assert.AreEqual(-1, p.OfferDay, "listes de longueurs différentes : offres retirées");
            Assert.AreEqual(0, p.OfferItems.Count);
            Assert.IsTrue(DailyShop.Refresh(p, 12));
        }

        private static string Signature(List<DailyOffer> offers)
        {
            var parts = new List<string>();
            foreach (var o in offers) parts.Add(o.Item.Key + "@" + o.Discount);
            return string.Join(",", parts);
        }
    }
}
