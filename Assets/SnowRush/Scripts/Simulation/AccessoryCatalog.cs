namespace SnowRush.Simulation
{
    /// <summary>Emplacement d'un accessoire sur le rider : un seul accessoire par emplacement.</summary>
    public enum AccessorySlot
    {
        /// <summary>Bonnet tricoté par-dessus le casque.</summary>
        Hat = 0,
        /// <summary>Sac à dos de freeride.</summary>
        Pack = 1,
    }

    /// <summary>
    /// Un accessoire de la collection : modélisé en jeu (<c>RiderAccessoryMeshes</c>), seules ses couleurs changent.
    /// Il se porte avec n'importe quel rider. Les accessoires « signature » viennent avec leur rider (offerts quand on le
    /// débloque, mis quand on l'équipe) et ne se vendent pas seuls.
    /// Couleurs en 0xRRGGBB (sRGB) pour rester sans dépendance au moteur.
    /// </summary>
    public sealed class AccessoryDef
    {
        public string Id;
        public string Name;
        public AccessorySlot Slot;
        public Rarity Rarity;
        public string Description;
        /// <summary>Prix en pièces gagnées en jeu (0 si payé en gemmes ou offert).</summary>
        public int PriceCoins;
        /// <summary>Prix en gemmes gagnées avec les niveaux et les succès.</summary>
        public int PriceGems;
        /// <summary>Niveau minimal pour l'acheter.</summary>
        public int UnlockLevel = 1;
        /// <summary>Rider avec lequel il est offert (accessoire signature, pas vendu seul) ; null sinon.</summary>
        public string SignatureOf;

        /// <summary>Bonnet : laine. Sac : corps.</summary>
        public uint MainColor;
        /// <summary>Bonnet : revers. Sac : rabat et poche.</summary>
        public uint AccentColor;
        /// <summary>Bonnet : pompon. Sac : sangles.</summary>
        public uint DetailColor;

        /// <summary>Vignette dans Resources/UI (rendue par Tools/ArtGen/generate_rider_outfits.py --accessories).</summary>
        public string Image => "Accessories/acc_" + Id;

        public bool ForSale => SignatureOf == null;
    }

    /// <summary>
    /// Catalogue des accessoires. Les vignettes (Resources/UI/Accessories) sont rendues avec ces couleurs :
    /// le script Python les relit dans ce fichier, garder une entrée par bloc <c>new AccessoryDef { … }</c>.
    /// </summary>
    public static class AccessoryCatalog
    {
        public static readonly AccessoryDef[] All =
        {
            // Bonnets.
            new AccessoryDef
            {
                Id = "bonnet_blaze", Name = "Bonnet de Blaze", Slot = AccessorySlot.Hat, Rarity = Rarity.Rare, SignatureOf = "braise",
                Description = "Laine rouge braise, revers noir et pompon blanc.",
                MainColor = 0xB82C26, AccentColor = 0x2C2A2E, DetailColor = 0xEEEEEE,
            },
            new AccessoryDef
            {
                Id = "bonnet_neige", Name = "Bonnet Neige", Slot = AccessorySlot.Hat, Rarity = Rarity.Commune, PriceCoins = 400,
                Description = "Tout blanc, comme la poudreuse du matin.",
                MainColor = 0xE9EDF1, AccentColor = 0xB4C3D3, DetailColor = 0xFFFFFF,
            },
            new AccessoryDef
            {
                Id = "bonnet_sapin", Name = "Bonnet Sapin", Slot = AccessorySlot.Hat, Rarity = Rarity.Commune, PriceCoins = 500,
                Description = "Vert sapin et crème, pour les sous-bois.",
                MainColor = 0x2F6B3E, AccentColor = 0xE4DAC0, DetailColor = 0xE4DAC0,
            },
            new AccessoryDef
            {
                Id = "bonnet_glacier", Name = "Bonnet Glacier", Slot = AccessorySlot.Hat, Rarity = Rarity.Rare, PriceCoins = 900, UnlockLevel = 2,
                Description = "Bleu glacier, revers blanc, pompon bleu nuit.",
                MainColor = 0x5FA6DC, AccentColor = 0xE6EDF3, DetailColor = 0x1F3B5C,
            },
            new AccessoryDef
            {
                Id = "bonnet_aurore", Name = "Bonnet Aurore", Slot = AccessorySlot.Hat, Rarity = Rarity.Rare, PriceCoins = 1200, UnlockLevel = 4,
                Description = "Violet profond et turquoise, comme le ciel du Nord.",
                MainColor = 0x5A3E9A, AccentColor = 0x30B6A6, DetailColor = 0x30B6A6,
            },
            new AccessoryDef
            {
                Id = "bonnet_or", Name = "Bonnet Or", Slot = AccessorySlot.Hat, Rarity = Rarity.Epique, PriceGems = 50, UnlockLevel = 6,
                Description = "Fil doré et revers noir : la tenue des champions.",
                MainColor = 0xD9A520, AccentColor = 0x1E1E22, DetailColor = 0xF2C94C,
            },

            // Sacs à dos.
            new AccessoryDef
            {
                Id = "sac_nova", Name = "Sac de Nova", Slot = AccessorySlot.Pack, Rarity = Rarity.Epique, SignatureOf = "aurore",
                Description = "Sac de freeride anthracite à rabat turquoise.",
                MainColor = 0x34363E, AccentColor = 0x30B6A6, DetailColor = 0x18181C,
            },
            new AccessoryDef
            {
                Id = "sac_kaki", Name = "Sac Kaki", Slot = AccessorySlot.Pack, Rarity = Rarity.Commune, PriceCoins = 600,
                Description = "Kaki et sable, solide et sans chichi.",
                MainColor = 0x6B7355, AccentColor = 0xC2B48A, DetailColor = 0x22231F,
            },
            new AccessoryDef
            {
                Id = "sac_glacier", Name = "Sac Glacier", Slot = AccessorySlot.Pack, Rarity = Rarity.Rare, PriceCoins = 1100, UnlockLevel = 2,
                Description = "Blanc et bleu glacier, sangles grises.",
                MainColor = 0xDDE6EE, AccentColor = 0x5FA6DC, DetailColor = 0x5A6672,
            },
            new AccessoryDef
            {
                Id = "sac_braise", Name = "Sac Braise", Slot = AccessorySlot.Pack, Rarity = Rarity.Rare, PriceCoins = 1400, UnlockLevel = 3,
                Description = "Noir mat, rabat rouge braise.",
                MainColor = 0x26262A, AccentColor = 0xC83028, DetailColor = 0x141416,
            },
            new AccessoryDef
            {
                Id = "sac_minuit", Name = "Sac Minuit", Slot = AccessorySlot.Pack, Rarity = Rarity.Epique, PriceGems = 60, UnlockLevel = 5,
                Description = "Bleu nuit et violet, pour les descentes au clair de lune.",
                MainColor = 0x1B2340, AccentColor = 0x8E7CF0, DetailColor = 0x0E1222,
            },
        };

        /// <summary>Accessoire de cet identifiant, ou null (identifiant vide ou inconnu).</summary>
        public static AccessoryDef Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var a in All)
                if (a.Id == id) return a;
            return null;
        }

        /// <summary>Nom de l'emplacement, au singulier (« Bonnet ») ou au pluriel (« Bonnets »).</summary>
        public static string SlotName(AccessorySlot slot, bool plural = false)
            => slot == AccessorySlot.Hat ? (plural ? "Bonnets" : "Bonnet") : (plural ? "Sacs à dos" : "Sac à dos");
    }
}
