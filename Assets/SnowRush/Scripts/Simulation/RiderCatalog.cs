namespace SnowRush.Simulation
{
    /// <summary>
    /// Un rider de la collection : le même personnage 3D avec une autre tenue (couleurs de la veste, du pantalon, du
    /// casque, des gants et des verres du masque) et parfois un accessoire (bonnet, sac à dos).
    /// Les couleurs sont en 0xRRGGBB (sRGB) pour rester sans dépendance au moteur.
    /// </summary>
    public sealed class RiderDef
    {
        public string Id;
        public string Name;
        public Rarity Rarity;
        public string Description;
        /// <summary>Prix en pièces gagnées en jeu (0 = offert).</summary>
        public int PriceCoins;
        /// <summary>Niveau minimal pour l'acheter.</summary>
        public int UnlockLevel = 1;

        /// <summary>Couleurs principales de la tenue (vignette de l'interface) : empiècements et reste de la veste.</summary>
        public uint AccentColor, BaseColor;

        /// <summary>Bonnet tricoté par-dessus le casque : couleur, revers et pompon.</summary>
        public bool Beanie;
        public uint BeanieColor, BeanieCuffColor, BeaniePompomColor;

        /// <summary>Sac à dos de freeride : corps, rabat et poche, sangles.</summary>
        public bool Backpack;
        public uint BackpackColor, BackpackAccentColor, BackpackStrapColor;

        /// <summary>
        /// Texture de la tenue dans Resources, pour chaque rider (celui du départ compris : ses bandes réfléchissantes
        /// ne sont pas dans la texture d'origine du modèle).
        /// </summary>
        public string TextureResource => "Riders/rider_" + Id + "_albedo";

        /// <summary>Résumé de l'équipement affiché sur la fiche du rider.</summary>
        public string Gear
        {
            get
            {
                string gear = "Casque, masque";
                if (Beanie) gear += ", bonnet";
                if (Backpack) gear += ", sac à dos";
                return gear;
            }
        }
    }

    /// <summary>
    /// Catalogue des riders. Les tenues sont générées par Tools/ArtGen/generate_rider_outfits.py
    /// (Resources/Riders/rider_&lt;id&gt;_albedo) ; bonnet et sac à dos sont modélisés en jeu.
    /// </summary>
    public static class RiderCatalog
    {
        public const string DefaultRider = "kaki";

        public static readonly RiderDef[] All =
        {
            new RiderDef
            {
                Id = "kaki", Name = "Kaki", Rarity = Rarity.Commune,
                Description = "Le rider du départ : veste kaki, masque irisé.",
                AccentColor = 0x8C9478, BaseColor = 0x2E3136,
            },
            new RiderDef
            {
                Id = "glacier", Name = "Glacier", Rarity = Rarity.Rare,
                Description = "Veste blanche et bleu glacier, casque blanc.",
                PriceCoins = 1200, UnlockLevel = 2,
                AccentColor = 0x60A8DE, BaseColor = 0xE6EDF3,
            },
            new RiderDef
            {
                Id = "braise", Name = "Braise", Rarity = Rarity.Rare,
                Description = "Rouge braise et noir, bonnet en laine à pompon.",
                PriceCoins = 2000, UnlockLevel = 3,
                AccentColor = 0xC83028, BaseColor = 0x2C2A2E,
                Beanie = true, BeanieColor = 0xB82C26, BeanieCuffColor = 0x2C2A2E, BeaniePompomColor = 0xEEEEEE,
            },
            new RiderDef
            {
                Id = "aurore", Name = "Aurore", Rarity = Rarity.Epique,
                Description = "Violet et turquoise, sac à dos de freerider.",
                PriceCoins = 3500, UnlockLevel = 5,
                AccentColor = 0x30B6A6, BaseColor = 0x3E2C68,
                Backpack = true, BackpackColor = 0x34363E, BackpackAccentColor = 0x30B6A6, BackpackStrapColor = 0x18181C,
            },
        };

        /// <summary>Rider de cet identifiant, ou null s'il n'existe pas.</summary>
        public static RiderDef Find(string id)
        {
            foreach (var r in All)
                if (r.Id == id) return r;
            return null;
        }

        /// <summary>Rider de cet identifiant, ou le rider de départ s'il n'existe pas.</summary>
        public static RiderDef Get(string id) => Find(id) ?? All[0];
    }
}
