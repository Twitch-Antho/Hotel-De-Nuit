using UnityEngine;

namespace HotelDeNuit.Game
{
    /// <summary>Équipement qui occupe un emplacement d'inventaire (4 max par joueur).</summary>
    public enum ItemType : byte { Aucun, LampeTorche, TalkieWalkie, Epee, Baton, PiedDeBiche }

    /// <summary>Ce qu'on peut acheter à la boutique.</summary>
    public enum ShopOffer : byte { LampeTorche, Piles, TalkieWalkie, Epee, Baton, PiedDeBiche }

    /// <summary>Améliorations de l'équipe (boutique), débloquées après avoir réussi l'étage 3.</summary>
    public enum UpgradeType : byte { Endurance, Vie, Plan }

    public static class Upgrades
    {
        public static readonly UpgradeType[] All = { UpgradeType.Endurance, UpgradeType.Vie, UpgradeType.Plan };

        /// <summary>Étage à réussir pour débloquer les améliorations.</summary>
        public const int UnlockFloor = 3;

        public static int MaxLevel(UpgradeType u) => u switch
        {
            UpgradeType.Endurance => 3,
            UpgradeType.Vie => 4,
            _ => 1,
        };

        /// <summary>Prix du prochain niveau (« level » = niveau déjà acheté).</summary>
        public static int Price(UpgradeType u, int level) => u switch
        {
            UpgradeType.Endurance => 150 + level * 100,
            UpgradeType.Vie => 120 + level * 40,
            _ => 300,
        };

        public static string Name(UpgradeType u) => u switch
        {
            UpgradeType.Endurance => "Entraînement",
            UpgradeType.Vie => "Boisson fortifiante",
            _ => "Plan agrandi",
        };

        public static string Description(UpgradeType u) => u switch
        {
            UpgradeType.Endurance => "Toute l'équipe court plus longtemps et récupère plus vite (-20 % de fatigue par niveau).",
            UpgradeType.Vie => "+25 points de vie pour chaque joueur, par boisson (soigne aussi de 25).",
            _ => "Deux chambres condamnées s'ouvrent dans les étages, pleines d'objets à revendre.",
        };

        /// <summary>Multiplicateur de fatigue en courant (1 = normal).</summary>
        public static float StaminaDrainFactor(int level) => Mathf.Pow(0.8f, level);
        /// <summary>Multiplicateur de récupération de l'endurance.</summary>
        public static float StaminaRegenFactor(int level) => 1f + 0.25f * level;
        public const int HealthPerDrink = 25;
    }

    public static class ItemCatalog
    {
        public static readonly ShopOffer[] Offers =
        {
            ShopOffer.LampeTorche, ShopOffer.Piles, ShopOffer.TalkieWalkie, ShopOffer.Epee, ShopOffer.Baton, ShopOffer.PiedDeBiche
        };

        public static string Name(ItemType item) => item switch
        {
            ItemType.LampeTorche => "Lampe torche",
            ItemType.TalkieWalkie => "Talkie-walkie",
            ItemType.Epee => "Épée",
            ItemType.Baton => "Bâton",
            ItemType.PiedDeBiche => "Pied de biche",
            _ => "",
        };

        public static int Price(ShopOffer offer) => offer switch
        {
            ShopOffer.LampeTorche => 40,
            ShopOffer.Piles => 15,
            ShopOffer.TalkieWalkie => 60,
            ShopOffer.Epee => 120,
            ShopOffer.Baton => 30,
            ShopOffer.PiedDeBiche => 90,
            _ => 0,
        };

        public static string OfferName(ShopOffer offer) => offer == ShopOffer.Piles ? "Piles (recharge la lampe)" : Name(OfferItem(offer));

        public static string OfferDescription(ShopOffer offer) => offer switch
        {
            ShopOffer.LampeTorche => "Voir dans le noir. Attention : l'araignée repère la lumière.",
            ShopOffer.Piles => "Remet la batterie de ta lampe à 100 %.",
            ShopOffer.TalkieWalkie => "Maintiens T pour parler à toute l'équipe. Grésille : fait du bruit.",
            ShopOffer.Epee => "Gros coup (clic gauche). Lourde : impossible de pousser le chariot avec.",
            ShopOffer.Baton => "Coup léger qui repousse un monstre. Se casse après 5 coups.",
            ShopOffer.PiedDeBiche => "Ouvre sans bruit les coffres de voiture fermés à clé (parking). Un par personne ; G pour le poser.",
            _ => "",
        };

        public static ItemType OfferItem(ShopOffer offer) => offer switch
        {
            ShopOffer.LampeTorche => ItemType.LampeTorche,
            ShopOffer.TalkieWalkie => ItemType.TalkieWalkie,
            ShopOffer.Epee => ItemType.Epee,
            ShopOffer.Baton => ItemType.Baton,
            ShopOffer.PiedDeBiche => ItemType.PiedDeBiche,
            _ => ItemType.Aucun,
        };

        public static bool IsWeapon(ItemType item) => item == ItemType.Epee || item == ItemType.Baton;

        /// <summary>
        /// L'offre est-elle en rayon ? Le pied de biche n'arrive qu'avec le parking (Level 6) : à la boutique
        /// juste avant d'y descendre (Level 5 fini dans cette partie), puis à chaque passage depuis le parking.
        /// </summary>
        public static bool IsAvailable(ShopOffer offer, GameManager gm) =>
            offer != ShopOffer.PiedDeBiche || (gm != null && (gm.Level.Value >= GameManager.ParkingLevel || gm.ServerRoomUnlocked.Value));

        /// <summary>Objets qu'on ne peut avoir qu'en un exemplaire.</summary>
        public static bool OnePerPlayer(ItemType item) => item == ItemType.PiedDeBiche;
    }
}
