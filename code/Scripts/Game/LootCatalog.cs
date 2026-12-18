using UnityEngine;

namespace HotelDeNuit.Game
{
    public enum LootCategory : byte { Objet, Materiau, Maudit, BoutDeCarte, Cle, Fusible, CleLingerie, LampeTorche, Equipement }

    /// <summary>Forme 3D de l'objet (construite par LootModels).</summary>
    public enum LootShape : byte
    {
        Chandelier, Montre, Vase, Tableau, BoiteBijoux, Statuette, Telephone, Gramophone,
        Bouteille, Cloche, Argenterie, Porcelaine,
        Cuivre, Bois, Tissu, Verre,
        BoiteMusique, OeilBocal, Poupee, Horloge, Masque, Crane, Lanterne,
        Carte, Cle, Fusible, CleLingerie, LampeTorche, PiedDeBiche, Lingot,
    }

    public struct LootDefinition
    {
        public string name;
        public LootCategory category;
        public LootShape shape;
        public int value;      // prix de revente ($) quand l'objet est intact
        public float weight;   // kg (le chariot a une limite)
        public bool fragile;   // perd de la valeur s'il tombe ou reçoit un coup
        public Color color;
        public Vector3 size;   // taille approximative (collider)

        public LootDefinition(string name, LootCategory category, LootShape shape, int value, float weight, bool fragile, Color color, Vector3 size)
        {
            this.name = name;
            this.category = category;
            this.shape = shape;
            this.value = value;
            this.weight = weight;
            this.fragile = fragile;
            this.color = color;
            this.size = size;
        }
    }

    /// <summary>
    /// Tout ce qu'on peut ramasser dans l'hôtel. Le numéro (index) d'un objet est ce qui circule sur le réseau.
    /// Objets maudits = objets imaginaires, rares et chers, souvent fragiles et lumineux.
    /// Valeurs et poids à équilibrer pendant les tests.
    /// </summary>
    public static class LootCatalog
    {
        public static readonly LootDefinition[] Items =
        {
            // --- Objets (à revendre) ---
            new("Chandelier", LootCategory.Objet, LootShape.Chandelier, 13, 4f, false, new Color(0.85f, 0.65f, 0.25f), new Vector3(0.35f, 0.5f, 0.35f)),
            new("Montre à gousset", LootCategory.Objet, LootShape.Montre, 20, 0.5f, true, new Color(0.9f, 0.8f, 0.45f), new Vector3(0.15f, 0.05f, 0.15f)),
            new("Vase en porcelaine", LootCategory.Objet, LootShape.Vase, 18, 4f, true, new Color(0.25f, 0.4f, 0.75f), new Vector3(0.3f, 0.5f, 0.3f)),
            new("Tableau ancien", LootCategory.Objet, LootShape.Tableau, 28, 7f, false, new Color(0.45f, 0.25f, 0.18f), new Vector3(0.8f, 0.6f, 0.08f)),
            new("Boîte à bijoux", LootCategory.Objet, LootShape.BoiteBijoux, 35, 2f, false, new Color(0.55f, 0.1f, 0.3f), new Vector3(0.28f, 0.16f, 0.2f)),
            new("Statuette", LootCategory.Objet, LootShape.Statuette, 23, 6f, false, new Color(0.8f, 0.78f, 0.72f), new Vector3(0.22f, 0.5f, 0.22f)),
            new("Téléphone ancien", LootCategory.Objet, LootShape.Telephone, 15, 3f, false, new Color(0.08f, 0.08f, 0.08f), new Vector3(0.3f, 0.25f, 0.25f)),
            new("Gramophone", LootCategory.Objet, LootShape.Gramophone, 33, 9f, true, new Color(0.35f, 0.2f, 0.1f), new Vector3(0.45f, 0.6f, 0.45f)),
            // --- Objets des cuisines et du restaurant ---
            new("Grand cru", LootCategory.Objet, LootShape.Bouteille, 25, 1.5f, true, new Color(0.35f, 0.05f, 0.1f), new Vector3(0.1f, 0.35f, 0.1f)),
            new("Cloche de service en argent", LootCategory.Objet, LootShape.Cloche, 30, 3f, false, new Color(0.85f, 0.85f, 0.88f), new Vector3(0.4f, 0.3f, 0.4f)),
            new("Argenterie", LootCategory.Objet, LootShape.Argenterie, 23, 2f, false, new Color(0.8f, 0.8f, 0.85f), new Vector3(0.35f, 0.1f, 0.25f)),
            new("Service en porcelaine", LootCategory.Objet, LootShape.Porcelaine, 28, 4f, true, new Color(0.95f, 0.95f, 0.92f), new Vector3(0.35f, 0.25f, 0.35f)),
            // --- Matériaux (à revendre, fabrication plus tard) ---
            new("Tuyaux de cuivre", LootCategory.Materiau, LootShape.Cuivre, 10, 6f, false, new Color(0.8f, 0.45f, 0.25f), new Vector3(0.6f, 0.15f, 0.25f)),
            new("Bois précieux", LootCategory.Materiau, LootShape.Bois, 9, 7f, false, new Color(0.38f, 0.2f, 0.09f), new Vector3(0.8f, 0.15f, 0.25f)),
            new("Rouleau de tissu", LootCategory.Materiau, LootShape.Tissu, 6, 2f, false, new Color(0.6f, 0.1f, 0.15f), new Vector3(0.6f, 0.2f, 0.2f)),
            new("Plaques de verre", LootCategory.Materiau, LootShape.Verre, 8, 3f, true, new Color(0.7f, 0.9f, 0.95f), new Vector3(0.45f, 0.4f, 0.08f)),
            // --- Objets maudits (imaginaires, rares, très chers) ---
            new("Boîte à musique hantée", LootCategory.Maudit, LootShape.BoiteMusique, 60, 2f, true, new Color(0.5f, 0.3f, 0.6f), new Vector3(0.3f, 0.35f, 0.22f)),
            new("Œil en bocal", LootCategory.Maudit, LootShape.OeilBocal, 55, 3f, true, new Color(0.4f, 0.9f, 0.5f), new Vector3(0.25f, 0.35f, 0.25f)),
            new("Poupée de porcelaine", LootCategory.Maudit, LootShape.Poupee, 50, 1.5f, true, new Color(0.95f, 0.9f, 0.85f), new Vector3(0.22f, 0.45f, 0.18f)),
            new("Horloge sans aiguilles", LootCategory.Maudit, LootShape.Horloge, 65, 8f, false, new Color(0.3f, 0.18f, 0.1f), new Vector3(0.35f, 0.6f, 0.2f)),
            new("Masque qui pleure", LootCategory.Maudit, LootShape.Masque, 48, 1f, true, new Color(0.9f, 0.88f, 0.8f), new Vector3(0.3f, 0.35f, 0.1f)),
            new("Crâne doré", LootCategory.Maudit, LootShape.Crane, 75, 5f, false, new Color(1f, 0.8f, 0.3f), new Vector3(0.25f, 0.28f, 0.3f)),
            new("Lanterne aux âmes", LootCategory.Maudit, LootShape.Lanterne, 58, 3f, true, new Color(0.3f, 0.6f, 1f), new Vector3(0.25f, 0.45f, 0.25f)),
            // --- Objets utiles (inventaire) ---
            new("Clé de service", LootCategory.Cle, LootShape.Cle, 0, 0f, false, new Color(0.9f, 0.75f, 0.3f), new Vector3(0.15f, 0.03f, 0.06f)),
            new("Fusible", LootCategory.Fusible, LootShape.Fusible, 0, 0f, false, new Color(0.2f, 0.6f, 1f), new Vector3(0.16f, 0.3f, 0.16f)),
            new("Clé de la lingerie", LootCategory.CleLingerie, LootShape.CleLingerie, 0, 0f, false, new Color(1f, 0.35f, 0.2f), new Vector3(0.2f, 0.04f, 0.08f)),
            new("Lampe torche", LootCategory.Equipement, LootShape.LampeTorche, 0, 0.5f, false, new Color(0.25f, 0.25f, 0.28f), new Vector3(0.24f, 0.07f, 0.07f)),
            // --- Bout de carte (pour débloquer l'étage suivant) ---
            new("Bout de carte", LootCategory.BoutDeCarte, LootShape.Carte, 0, 0f, false, new Color(0.95f, 0.88f, 0.6f), new Vector3(0.3f, 0.03f, 0.22f)),
            // --- Posé par un joueur (touche G) : retourne dans l'inventaire de qui le ramasse ---
            new("Pied de biche", LootCategory.Equipement, LootShape.PiedDeBiche, 0, 2f, false, new Color(0.72f, 0.12f, 0.1f), new Vector3(0.7f, 0.06f, 0.12f)),
            // --- Le cabinet secret du Level 8 : un seul par partie d'étage, jamais tiré au hasard ---
            new("Lingot de Sainte-Barbe", LootCategory.Objet, LootShape.Lingot, 150, 12f, false, new Color(1f, 0.78f, 0.22f), new Vector3(0.26f, 0.09f, 0.11f)),
        };

        public const int GoldIngotId = 29;
        public const int MapPieceId = 27;
        /// <summary>Pied de biche posé au sol par un joueur.</summary>
        public const int CrowbarId = 28;
        public const int FirstCursedId = 16;
        public const int LastCursedId = 22;
        public const int KeyId = 23;
        public const int FuseId = 24;
        public const int LaundryKeyId = 25;
        /// <summary>Lampe torche cachée dans la cuisine du Level 2 (va dans l'inventaire).</summary>
        public const int FlashlightId = 26;

        public static LootDefinition Get(int id) => Items[Mathf.Clamp(id, 0, Items.Length - 1)];

        /// <summary>Un objet ou matériau au hasard (ni maudit, ni bout de carte).</summary>
        public static int RandomId() => Random.Range(0, FirstCursedId);

        public static int RandomCursedId() => Random.Range(FirstCursedId, LastCursedId + 1);

        /// <summary>Un objet au hasard qui vaut au moins minValue (pour la salle du piano).</summary>
        public static int RandomValuableId(int minValue)
        {
            for (int tries = 0; tries < 20; tries++)
            {
                int id = RandomId();
                if (Items[id].value >= minValue) return id;
            }
            return 4; // Boîte à bijoux
        }

        public static string CategoryName(LootCategory category) => category switch
        {
            LootCategory.Materiau => "matériau",
            LootCategory.Maudit => "objet maudit",
            LootCategory.BoutDeCarte => "bout de carte",
            LootCategory.Cle => "clé",
            LootCategory.Fusible => "fusible",
            LootCategory.CleLingerie => "clé de la lingerie",
            LootCategory.Equipement => "équipement",
            _ => "objet",
        };
    }
}
