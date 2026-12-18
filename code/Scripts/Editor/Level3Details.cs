using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 3 (14/12) : l'aile abandonnée depuis 1957 garde son abandon, mais avec plus de détails —
        /// lits drapés, papier peint qui se décolle, cadres tombés, cheminée et gramophone au grand salon, uniformes et draps
        /// qui sèchent à la salle de service, plantes mortes. Coordonnées locales du Level 3.
        /// </summary>
        static partial class Level3Builder
        {
            static Material _deadPlant, _ash, _dirtySheet;

            static void DressMaterials3()
            {
                _deadPlant = GetMaterial("Plante morte", new Color(0.3f, 0.22f, 0.12f), 0.1f);
                _ash = GetMaterial("Cendres", new Color(0.12f, 0.11f, 0.1f), 0.05f);
                _dirtySheet = GetMaterial("Drap sale", new Color(0.58f, 0.56f, 0.5f), 0.1f);
            }

            /// <summary>Le lit drapé, le papier qui se décolle, le cadre tombé, le tapis usé, les papiers par terre.</summary>
            static void DressHauntedBedroom(Transform deco, Transform furniture, float x0, float x1, float z0, float z1, bool left, float outerX, float cz)
            {
                if (_deadPlant == null) DressMaterials3();
                float bz = cz - 1f, mid = (x0 + x1) / 2f;
                // Lit : tête de lit, oreillers devinés sous le drap, drap qui tombe sur les côtés et au pied.
                Box("Tête de lit", deco, new Vector3(outerX, 0.75f, bz - 1.16f), new Vector3(1.9f, 1.3f, 0.08f), _wood, false);
                Box("Fronton", deco, new Vector3(outerX, 1.43f, bz - 1.16f), new Vector3(0.12f, 2f, 0.12f), _wood, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                foreach (var dx in new[] { -0.42f, 0.42f })
                    Box("Oreiller sous le drap", deco, new Vector3(outerX + dx, 0.74f, bz - 0.8f), new Vector3(0.6f, 0.14f, 0.34f), _linen, false, null, PrimitiveType.Sphere);
                foreach (var s in new[] { -1f, 1f })
                    Box("Pan de drap", deco, new Vector3(outerX + s * 0.98f, 0.38f, bz + 0.05f), new Vector3(0.02f, 0.58f, 2.3f), _linen, false, new Vector3(0f, 0f, s * 4f));
                Box("Pan de drap", deco, new Vector3(outerX, 0.38f, bz + 1.17f), new Vector3(1.95f, 0.58f, 0.02f), _linen, false, new Vector3(-5f, 0f, 0f));
                Box("Drap qui traîne", deco, new Vector3(outerX + (left ? 0.7f : -0.7f), 0.012f, bz + 1.45f), new Vector3(0.9f, 0.01f, 0.5f), _linen, false, new Vector3(0f, 25f, 0f));

                // Papier peint qui se décolle, sur le mur du fond.
                var peel = Pivot(deco, "Papier décollé", new Vector3(mid + (left ? -1.2f : 1.2f), 2.55f, z1 - 0.115f), 180f);
                Box("Lé de papier", peel, new Vector3(0f, -0.45f, -0.08f), new Vector3(0.55f, 0.9f, 0.01f), _fadedWall, false, new Vector3(-12f, 0f, 0f));
                Box("Plâtre nu", peel, new Vector3(0f, -0.4f, 0.004f), new Vector3(0.5f, 0.8f, 0.005f), _paper, false);

                // Cadre tombé, tapis usé, papiers éparpillés.
                var frame = Pivot(deco, "Cadre tombé", new Vector3(mid + (left ? 0.6f : -0.6f), 0.03f, cz + 1.2f), 25f);
                Box("Cadre", frame, Vector3.zero, new Vector3(0.75f, 0.03f, 0.6f), _gold, false, new Vector3(4f, 0f, 0f));
                Box("Toile", frame, new Vector3(0f, 0.017f, 0f), new Vector3(0.62f, 0.02f, 0.47f), Pick(_paintings), false, new Vector3(4f, 0f, 0f));
                Box("Tapis usé", deco, new Vector3(mid, 0.013f, cz + 0.2f), new Vector3(2.3f, 0.015f, 1.5f), _fadedCarpet, false, new Vector3(0f, left ? 6f : -6f, 0f));
                for (int i = 0; i < 4; i++)
                    Box("Papier par terre", deco, new Vector3(mid - 0.8f + i * 0.45f, 0.022f, cz + 2.1f - (i % 2) * 0.5f), new Vector3(0.2f, 0.004f, 0.28f), _paper, false, new Vector3(0f, i * 47f, 0f));
            }

            /// <summary>Meuble sous un drap : plateau, pans qui tombent jusqu'au sol, bosses de ce qu'il y a dessous.</summary>
            static void DrapedShape(Transform parent, Vector3 position, Vector3 size, float yaw)
            {
                if (_dirtySheet == null) DressMaterials3();
                var root = Pivot(parent, "Meuble sous un drap", position, yaw);
                Box("Meuble", root, new Vector3(0f, size.y / 2f, 0f), size * 0.95f, _wood);
                Box("Drap (dessus)", root, new Vector3(0f, size.y + 0.03f, 0f), new Vector3(size.x + 0.08f, 0.06f, size.z + 0.08f), _dirtySheet, false);
                // Ce qu'il y a dessous se devine : deux bosses de hauteurs différentes.
                Box("Bosse", root, new Vector3(-size.x * 0.22f, size.y + 0.1f, -size.z * 0.1f), new Vector3(size.x * 0.5f, 0.3f, size.z * 0.8f), _dirtySheet, false, null, PrimitiveType.Sphere);
                Box("Bosse", root, new Vector3(size.x * 0.25f, size.y + 0.06f, size.z * 0.1f), new Vector3(size.x * 0.4f, 0.2f, size.z * 0.6f), _dirtySheet, false, null, PrimitiveType.Sphere);
                // Pans qui s'évasent vers le bas, ourlet qui traîne par terre.
                foreach (var s in new[] { -1f, 1f })
                {
                    Box("Pan", root, new Vector3(s * (size.x / 2f + 0.07f), size.y / 2f, 0f), new Vector3(0.02f, size.y + 0.04f, size.z + 0.14f), _dirtySheet, false, new Vector3(0f, 0f, s * 7f));
                    Box("Pan", root, new Vector3(0f, size.y / 2f, s * (size.z / 2f + 0.07f)), new Vector3(size.x + 0.14f, size.y + 0.04f, 0.02f), _dirtySheet, false, new Vector3(-s * 7f, 0f, 0f));
                }
                Box("Ourlet", root, new Vector3(0.1f, 0.01f, size.z / 2f + 0.2f), new Vector3(size.x * 0.7f, 0.012f, 0.3f), _dirtySheet, false, new Vector3(0f, 8f, 0f));
            }

            static void DressSalon(Transform deco, Transform furniture)
            {
                if (_deadPlant == null) DressMaterials3();
                // Cheminée de marbre sur le mur ouest, avec ses cendres, et le portrait au-dessus.
                var fire = Pivot(furniture, "Cheminée", new Vector3(-15.72f, 0f, 33f), 90f);
                Box("Jambage", fire, new Vector3(-0.95f, 0.6f, 0f), new Vector3(0.4f, 1.2f, 0.5f), _marbleDark);
                Box("Jambage", fire, new Vector3(0.95f, 0.6f, 0f), new Vector3(0.4f, 1.2f, 0.5f), _marbleDark);
                Box("Linteau", fire, new Vector3(0f, 1.1f, 0f), new Vector3(1.5f, 0.2f, 0.5f), _marbleDark, false);
                Box("Tablette", fire, new Vector3(0f, 1.24f, 0.04f), new Vector3(2.5f, 0.08f, 0.6f), _marbleDark, false);
                Box("Foyer", fire, new Vector3(0f, 0.5f, -0.1f), new Vector3(1.5f, 1f, 0.3f), _black, false);
                Box("Cendres", fire, new Vector3(0f, 0.03f, 0.05f), new Vector3(1.2f, 0.04f, 0.4f), _ash, false);
                foreach (var dx in new[] { -0.25f, 0.2f })
                    Box("Bûche calcinée", fire, new Vector3(dx, 0.1f, 0.05f), new Vector3(0.1f, 0.3f, 0.1f), _black, false, new Vector3(0f, 20f, 90f), PrimitiveType.Cylinder);
                Box("Pare-feu", fire, new Vector3(0f, 0.35f, 0.4f), new Vector3(1.3f, 0.7f, 0.02f), _black, false, new Vector3(-8f, 0f, 0f));
                foreach (var dx in new[] { -1f, 1f })
                {
                    Box("Chandelier", fire, new Vector3(dx, 1.4f, 0.05f), new Vector3(0.07f, 0.12f, 0.07f), _gold, false, null, PrimitiveType.Cylinder);
                    Box("Bougie fondue", fire, new Vector3(dx, 1.56f, 0.05f), new Vector3(0.05f, 0.05f, 0.05f), _linen, false, null, PrimitiveType.Cylinder);
                }
                Box("Pendule arrêtée", fire, new Vector3(0f, 1.42f, 0.02f), new Vector3(0.35f, 0.3f, 0.15f), _gold, false);
                Box("Cadran", fire, new Vector3(0f, 1.44f, 0.1f), new Vector3(0.18f, 0.005f, 0.18f), _linen, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Painting(deco, new Vector3(-15.87f, 2.2f, 33f), 90f, 1.1f, 0.8f);

                // Fauteuils sous des draps à côté des grands meubles.
                foreach (var x in new[] { -8f, 8f })
                foreach (var z in new[] { 29f, 36f })
                    DrapedShape(furniture, new Vector3(x + (x < 0f ? 2.1f : -2.1f), 0f, z + 0.9f), new Vector3(0.85f, 0.9f, 0.85f), x < 0f ? -20f : 20f);

                // Gramophone sur un guéridon, près du piano.
                var gram = Pivot(furniture, "Gramophone", new Vector3(10.8f, 0f, 40.9f), 200f);
                Box("Guéridon", gram, new Vector3(0f, 0.7f, 0f), new Vector3(0.7f, 0.03f, 0.7f), _wood, true, null, PrimitiveType.Cylinder);
                Box("Pied", gram, new Vector3(0f, 0.35f, 0f), new Vector3(0.08f, 0.35f, 0.08f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Boîtier", gram, new Vector3(0f, 0.82f, 0f), new Vector3(0.36f, 0.2f, 0.36f), _wood, false);
                Box("Disque", gram, new Vector3(0f, 0.93f, 0f), new Vector3(0.3f, 0.005f, 0.3f), _black, false, null, PrimitiveType.Cylinder);
                Box("Bras", gram, new Vector3(0.1f, 1f, 0.05f), new Vector3(0.03f, 0.1f, 0.03f), _gold, false, null, PrimitiveType.Cylinder);
                Box("Pavillon", gram, new Vector3(0.12f, 1.25f, -0.1f), new Vector3(0.45f, 0.1f, 0.45f), _gold, false, new Vector3(-50f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Col du pavillon", gram, new Vector3(0.1f, 1.05f, 0f), new Vector3(0.05f, 0.15f, 0.05f), _gold, false, new Vector3(-30f, 0f, 0f), PrimitiveType.Cylinder);

                // Chaises renversées et pile de chaises dans un coin.
                foreach (var (p, yaw) in new[] { (new Vector3(-4.5f, 0f, 27.5f), 30f), (new Vector3(6.5f, 0f, 38.2f), 150f) })
                {
                    var fallen = Pivot(furniture, "Chaise renversée", p + Vector3.up * 0.22f, yaw);
                    fallen.localRotation = Quaternion.Euler(85f, yaw, 0f);
                    Chair(fallen, Vector3.zero, 0f);
                }
                for (int i = 0; i < 3; i++)
                    Chair(furniture, new Vector3(-12.6f, i * 0.48f, 25.3f), 10f * (i - 1));

                // Tableaux de travers sur le mur est.
                foreach (var (z, roll) in new[] { (32f, 6f), (36.5f, -9f) })
                {
                    var tilted = Pivot(deco, "Tableau de travers", new Vector3(15.87f, 2f, z), -90f);
                    tilted.localRotation = Quaternion.Euler(0f, -90f, roll);
                    Painting(tilted, Vector3.zero, 0f, 0.9f, 0.7f);
                }

                // Plantes mortes dans de grands pots, de chaque côté de l'entrée.
                foreach (var x in new[] { -2.6f, 2.6f })
                    DeadPlant(furniture, new Vector3(x, 0f, 24.7f));
            }

            static void DeadPlant(Transform parent, Vector3 position)
            {
                if (_deadPlant == null) DressMaterials3();
                Box("Pot", parent, position + new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.3f, 0.5f), _pot, true, null, PrimitiveType.Cylinder);
                Box("Terre sèche", parent, position + new Vector3(0f, 0.6f, 0f), new Vector3(0.45f, 0.01f, 0.45f), _ash, false, null, PrimitiveType.Cylinder);
                for (int i = 0; i < 5; i++)
                {
                    float a = i * 72f;
                    Box("Tige morte", parent, position + new Vector3(Mathf.Cos(a * Mathf.Deg2Rad) * 0.08f, 0.95f, Mathf.Sin(a * Mathf.Deg2Rad) * 0.08f),
                        new Vector3(0.025f, 0.38f + (i % 3) * 0.08f, 0.025f), _deadPlant, false, new Vector3(Mathf.Sin(a) * 25f, a, Mathf.Cos(a) * 25f), PrimitiveType.Cylinder);
                }
                Box("Feuille tombée", parent, position + new Vector3(0.35f, 0.012f, 0.2f), new Vector3(0.1f, 0.005f, 0.06f), _deadPlant, false, new Vector3(0f, 40f, 0f));
            }

            static void DressServiceAndLaundry(Transform deco, Transform furniture)
            {
                if (_deadPlant == null) DressMaterials3();
                // --- Salle de service : étagère de produits, machine à coudre, uniformes, draps qui sèchent, balai.
                var shelf = Pivot(furniture, "Étagère de produits", new Vector3(17.75f, 0f, 9.5f), -90f);
                Box("Montants", shelf, new Vector3(0f, 1f, 0f), new Vector3(2.4f, 2f, 0.4f), _wood);
                for (int row = 0; row < 3; row++)
                    Box("Planche", shelf, new Vector3(0f, 0.47f + row * 0.6f, 0.25f), new Vector3(2.4f, 0.03f, 0.2f), _wood, false);
                for (int row = 0; row < 3; row++)
                for (int k = 0; k < 6; k++)
                    Box("Flacon", shelf, new Vector3(-1f + k * 0.4f, 0.55f + row * 0.6f, 0.27f), new Vector3(0.1f, 0.12f, 0.1f),
                        (k + row) % 3 == 0 ? _bottles[1] : (k + row) % 3 == 1 ? _palette[2] : _linen, false, null, PrimitiveType.Cylinder);
                Box("Machine à coudre", deco, new Vector3(13.4f, 1.0f, 14f), new Vector3(0.45f, 0.2f, 0.2f), _black, false);
                Box("Bras de la machine", deco, new Vector3(13.25f, 1.16f, 14f), new Vector3(0.3f, 0.1f, 0.14f), _black, false);
                Box("Volant", deco, new Vector3(13.65f, 1.08f, 14.11f), new Vector3(0.14f, 0.01f, 0.14f), _steel, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Bobine", deco, new Vector3(13.3f, 1.25f, 14f), new Vector3(0.04f, 0.03f, 0.04f), _palette[0], false, null, PrimitiveType.Cylinder);
                // Portant d'uniformes de femme de chambre contre le mur ouest.
                foreach (var z in new[] { 12.3f, 15.7f })
                    Box("Montant du portant", furniture, new Vector3(8.45f, 0.9f, z), new Vector3(0.04f, 0.9f, 0.04f), _steel, true, null, PrimitiveType.Cylinder);
                Box("Barre du portant", deco, new Vector3(8.45f, 1.78f, 14f), new Vector3(0.03f, 1.7f, 0.03f), _steel, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                for (int i = 0; i < 4; i++)
                {
                    float z = 12.8f + i * 0.8f;
                    Box("Cintre", deco, new Vector3(8.45f, 1.7f, z), new Vector3(0.03f, 0.03f, 0.36f), _wood, false);
                    Box("Corsage", deco, new Vector3(8.45f, 1.48f, z), new Vector3(0.12f, 0.4f, 0.34f), _black, false);
                    Box("Jupe", deco, new Vector3(8.45f, 1.02f, z), new Vector3(0.44f, 0.27f, 0.2f), _black, false, new Vector3(0f, 90f, 0f), PrimitiveType.Cylinder);
                    Box("Col blanc", deco, new Vector3(8.45f, 1.66f, z), new Vector3(0.13f, 0.04f, 0.2f), _linen, false);
                    Box("Tablier", deco, new Vector3(8.53f, 1.15f, z), new Vector3(0.01f, 0.5f, 0.22f), _linen, false);
                }
                // Corde à linge et draps qui sèchent, en travers de la pièce.
                Box("Corde à linge", deco, new Vector3(13f, 2.35f, 18.5f), new Vector3(9.6f, 0.012f, 0.012f), _linen, false);
                foreach (var x in new[] { 10f, 12.6f, 15.4f })
                    Box("Drap qui sèche", deco, new Vector3(x, 1.75f, 18.5f), new Vector3(1.2f, 1.2f, 0.01f), _dirtySheet, false, new Vector3(0f, (x - 12.6f) * 2f, 0f));
                Box("Seau", furniture, new Vector3(17.4f, 0.18f, 23.2f), new Vector3(0.32f, 0.18f, 0.32f), _metal, true, null, PrimitiveType.Cylinder);
                Box("Balai", deco, new Vector3(17.6f, 0.75f, 23.4f), new Vector3(0.03f, 0.75f, 0.03f), _wood, false, new Vector3(10f, 0f, -8f), PrimitiveType.Cylinder);

                // --- Lingerie : paniers, chaise renversée, drap tombé, miroir fendu.
                foreach (var (x, z) in new[] { (-6.6f, 23.2f), (-5.9f, 23.4f) })
                {
                    Box("Panier à linge", furniture, new Vector3(x, 0.25f, z), new Vector3(0.55f, 0.25f, 0.55f), _wicker, true, null, PrimitiveType.Cylinder);
                    Box("Linge", deco, new Vector3(x, 0.5f, z), new Vector3(0.5f, 0.12f, 0.5f), _linen, false, null, PrimitiveType.Sphere);
                }
                Box("Drap tombé", deco, new Vector3(-4.8f, 0.015f, 18.5f), new Vector3(1.4f, 0.01f, 0.9f), _linen, false, new Vector3(0f, 30f, 0f));
                var chair = Pivot(furniture, "Chaise renversée", new Vector3(-4f, 0.22f, 21.2f), 70f);
                chair.localRotation = Quaternion.Euler(85f, 70f, 0f);
                Chair(chair, Vector3.zero, 0f);
                Box("Cadre du miroir", deco, new Vector3(-4.75f, 1.6f, 23.88f), new Vector3(0.7f, 1f, 0.03f), _gold, false);
                Box("Miroir", deco, new Vector3(-4.75f, 1.6f, 23.86f), new Vector3(0.6f, 0.9f, 0.03f), _steel, false);
                Box("Fêlure", deco, new Vector3(-4.7f, 1.65f, 23.84f), new Vector3(0.012f, 0.7f, 0.005f), _black, false, new Vector3(0f, 0f, 28f));
                Box("Fêlure", deco, new Vector3(-4.85f, 1.5f, 23.84f), new Vector3(0.01f, 0.4f, 0.005f), _black, false, new Vector3(0f, 0f, -40f));
            }

            static void DressArrivalAndCorridor(Transform deco, Transform furniture)
            {
                if (_deadPlant == null) DressMaterials3();
                // Arrivée : banc poussiéreux, plantes mortes, valises oubliées, tableau des chambres.
                Bench(furniture, new Vector3(4.3f, 0f, -6f), -90f);
                DeadPlant(furniture, new Vector3(-4.4f, 0f, -9.4f));
                DeadPlant(furniture, new Vector3(4.4f, 0f, -9.4f));
                Box("Valise oubliée", furniture, new Vector3(3.9f, 0.2f, -3.3f), new Vector3(0.65f, 0.4f, 0.22f), _palette[5], true, new Vector3(0f, 15f, 0f));
                Box("Valise oubliée", deco, new Vector3(3.95f, 0.52f, -3.3f), new Vector3(0.5f, 0.24f, 0.2f), _palette[1], false, new Vector3(0f, -8f, 0f));
                var board = Pivot(deco, "Tableau des chambres", new Vector3(4.88f, 1.7f, -2.4f), -90f);
                Box("Cadre", board, Vector3.zero, new Vector3(0.9f, 1.1f, 0.04f), _wood, false);
                Box("Feutrine", board, new Vector3(0f, 0f, 0.015f), new Vector3(0.8f, 1f, 0.02f), _black, false);
                Label3D(board, "301  302  303\n304  305  306\n307  308", new Vector3(0f, 0.05f, 0.03f), 0f, 0.008f, new Color(0.85f, 0.8f, 0.7f));
                Box("Lettre tombée", deco, new Vector3(4.6f, 0.02f, -2.2f), new Vector3(0.08f, 0.004f, 0.1f), _linen, false, new Vector3(0f, 30f, 0f));

                // Couloir : tableaux de travers entre les portes.
                foreach (var (x, z, roll) in new[] { (-1.37f, 9.5f, 7f), (-1.37f, 17.2f, -5f), (1.37f, 1.6f, -8f), (1.37f, 9.6f, 4f) })
                {
                    var tilted = Pivot(deco, "Tableau de travers", new Vector3(x, 1.75f, z), x < 0f ? 90f : -90f);
                    tilted.localRotation = Quaternion.Euler(0f, x < 0f ? 90f : -90f, roll);
                    Painting(tilted, Vector3.zero, 0f, 0.7f, 0.55f);
                }
            }
        }
    }
}
