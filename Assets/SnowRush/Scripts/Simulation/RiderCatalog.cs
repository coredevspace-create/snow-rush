namespace SnowRush.Simulation
{
    /// <summary>
    /// Un rider de la collection : le même personnage 3D avec une autre tenue (couleurs de la veste, du pantalon, du
    /// casque, des gants et des verres du masque). Certains ont un accessoire « signature » (<see cref="AccessoryCatalog"/>),
    /// offert quand on les débloque et mis quand on les équipe ; il se change ensuite comme les autres accessoires.
    /// Les couleurs sont en 0xRRGGBB (sRGB) pour rester sans dépendance au moteur.
    /// </summary>
    public sealed class RiderDef
    {
        /// <summary>Identifiant gardé dans les sauvegardes (ne change jamais, même si le nom affiché change).</summary>
        public string Id;
        /// <summary>Nom affiché.</summary>
        public string Name;
        public Rarity Rarity;
        public string Description;
        /// <summary>Prix en pièces gagnées en jeu (0 = offert).</summary>
        public int PriceCoins;
        /// <summary>Niveau minimal pour l'acheter.</summary>
        public int UnlockLevel = 1;

        /// <summary>Couleurs principales de la tenue (vignette de l'interface) : empiècements et reste de la veste.</summary>
        public uint AccentColor, BaseColor;

        /// <summary>Bonnet offert avec ce rider (identifiant d'accessoire), null s'il n'en a pas.</summary>
        public string SignatureHat;
        /// <summary>Sac à dos offert avec ce rider (identifiant d'accessoire), null s'il n'en a pas.</summary>
        public string SignaturePack;

        /// <summary>
        /// Texture de la tenue dans Resources, pour chaque rider (celui du départ compris : ses bandes réfléchissantes
        /// ne sont pas dans la texture d'origine du modèle).
        /// </summary>
        public string TextureResource => "Riders/rider_" + Id + "_albedo";

        /// <summary>Vignette dans Resources/UI (rendue par Tools/ArtGen/generate_rider_outfits.py --portraits).</summary>
        public string Portrait => "Riders/rider_" + Id;

        /// <summary>Accessoire offert avec ce rider à cet emplacement (null s'il n'en a pas).</summary>
        public string Signature(AccessorySlot slot) => slot == AccessorySlot.Hat ? SignatureHat : SignaturePack;

        /// <summary>Résumé de l'équipement affiché sur la fiche du rider.</summary>
        public string Gear
        {
            get
            {
                string gear = "Casque, masque";
                if (SignatureHat != null) gear += ", bonnet offert";
                if (SignaturePack != null) gear += ", sac à dos offert";
                return gear;
            }
        }
    }

    /// <summary>
    /// Catalogue des riders. Les tenues sont générées par Tools/ArtGen/generate_rider_outfits.py
    /// (Resources/Riders/rider_&lt;id&gt;_albedo). Noms affichés dans le style américain (Chase, Skye, Blaze, Nova) ;
    /// les identifiants d'origine (kaki, glacier, braise, aurore) restent ceux des sauvegardes et des fichiers.
    /// </summary>
    public static class RiderCatalog
    {
        public const string DefaultRider = "kaki";

        public static readonly RiderDef[] All =
        {
            new RiderDef
            {
                Id = "kaki", Name = "Chase", Rarity = Rarity.Commune,
                Description = "Le rider du départ : veste kaki, masque irisé.",
                AccentColor = 0x8C9478, BaseColor = 0x2E3136,
            },
            new RiderDef
            {
                Id = "glacier", Name = "Skye", Rarity = Rarity.Rare,
                Description = "Veste blanche et bleu glacier, casque blanc.",
                PriceCoins = 1200, UnlockLevel = 2,
                AccentColor = 0x60A8DE, BaseColor = 0xE6EDF3,
            },
            new RiderDef
            {
                Id = "braise", Name = "Blaze", Rarity = Rarity.Rare,
                Description = "Rouge braise et noir, avec son bonnet à pompon.",
                PriceCoins = 2000, UnlockLevel = 3,
                AccentColor = 0xC83028, BaseColor = 0x2C2A2E,
                SignatureHat = "bonnet_blaze",
            },
            new RiderDef
            {
                Id = "aurore", Name = "Nova", Rarity = Rarity.Epique,
                Description = "Violet et turquoise, avec son sac de freeride.",
                PriceCoins = 3500, UnlockLevel = 5,
                AccentColor = 0x30B6A6, BaseColor = 0x3E2C68,
                SignaturePack = "sac_nova",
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
