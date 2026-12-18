using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 2 (14/12) : objets en plus dans la grande cuisine, la cave, la plonge, la chambre froide,
        /// le bureau du chef, le restaurant, le salon privé et le vestiaire (coordonnées locales du Level 2).
        /// Les allées du Chef restent libres : presque tout est posé sur les meubles ou contre les murs, sans collider.
        /// </summary>
        static partial class Level2Builder
        {
            static Material _veg, _cheese, _chalk;

            static void DressMaterials()
            {
                _veg = GetMaterial("Legumes verts", new Color(0.25f, 0.5f, 0.2f), 0.3f);
                _cheese = GetMaterial("Fromage", new Color(0.92f, 0.78f, 0.35f), 0.25f);
                _chalk = GetMaterial("Ardoise", new Color(0.06f, 0.08f, 0.07f), 0.15f);
            }

            static void DressKitchen2(Transform deco, Transform furniture)
            {
                DressMaterials();
                // Casseroles et faitout sur les fourneaux, pique à bons sur la passe.
                for (int i = 0; i < 4; i++)
                {
                    float x = -3.5f + i * 2f;
                    float size = i % 2 == 0 ? 0.32f : 0.42f;
                    Box("Casserole", deco, new Vector3(x, 1.03f, 25.3f), new Vector3(size, 0.07f + (i % 2) * 0.06f, size), _steel, false, null, PrimitiveType.Cylinder);
                    if (i % 2 == 0)
                        Box("Manche", deco, new Vector3(x + 0.3f, 1.06f, 25.1f), new Vector3(0.25f, 0.02f, 0.03f), _black, false, new Vector3(0f, 30f, 0f));
                }
                Box("Pique à bons", deco, new Vector3(0f, 1.52f, 12f), new Vector3(0.02f, 0.02f, 2.2f), _steel, false);
                for (int i = 0; i < 5; i++)
                    Box("Bon de commande", deco, new Vector3(0.01f, 1.43f, 11.2f + i * 0.4f), new Vector3(0.005f, 0.16f, 0.09f), _paper, false, new Vector3(0f, 0f, (i % 3 - 1) * 4f));

                // Plans de travail du mur du fond : saladiers, pain, balance, planche.
                foreach (var sx in new[] { -1f, 1f })
                {
                    float x = sx * 8f;
                    Box("Saladier", deco, new Vector3(x - 1.8f, 1.03f, 8.6f), new Vector3(0.4f, 0.08f, 0.4f), _steel, false, null, PrimitiveType.Sphere);
                    Box("Pile de plaques", deco, new Vector3(x - 0.6f, 0.99f, 8.6f), new Vector3(0.55f, 0.06f, 0.38f), _steel, false);
                    Box("Balance", deco, new Vector3(x + 0.6f, 1.02f, 8.55f), new Vector3(0.22f, 0.12f, 0.2f), _linen, false);
                    Box("Plateau de balance", deco, new Vector3(x + 0.6f, 1.1f, 8.55f), new Vector3(0.24f, 0.01f, 0.24f), _brass, false, null, PrimitiveType.Cylinder);
                    for (int k = 0; k < 3; k++)
                        Box("Pain", deco, new Vector3(x + 1.6f + k * 0.18f, 1.02f, 8.6f), new Vector3(0.14f, 0.09f, 0.32f), _pot, false, new Vector3(0f, k * 20f - 20f, 0f), PrimitiveType.Capsule);
                    // Étagère murale au-dessus, avec ses piles d'assiettes et ses bocaux.
                    Box("Étagère murale", deco, new Vector3(x, 1.75f, 8.28f), new Vector3(5.6f, 0.04f, 0.32f), _steel, false);
                    for (int k = 0; k < 6; k++)
                    {
                        var p = new Vector3(x - 2.4f + k * 0.95f, 1.83f, 8.28f);
                        if (k % 2 == 0) Box("Pile d'assiettes", deco, p, new Vector3(0.26f, 0.06f, 0.26f), _linen, false, null, PrimitiveType.Cylinder);
                        else Box("Bocal", deco, p + Vector3.up * 0.04f, new Vector3(0.14f, 0.11f, 0.14f), _glass, false, null, PrimitiveType.Cylinder);
                    }
                }

                // Épices : rangées de pots sur la face de l'étagère, barre aimantée à couteaux à côté.
                for (int row = 0; row < 5; row++)
                    Box("Rebord", deco, new Vector3(-11.24f, 0.36f + row * 0.36f, 17f), new Vector3(0.14f, 0.02f, 3f), _wood, false);
                for (int row = 0; row < 5; row++)
                for (int k = 0; k < 10; k++)
                    Box("Pot à épices", deco, new Vector3(-11.22f, 0.44f + row * 0.36f, 15.65f + k * 0.3f), new Vector3(0.1f, 0.065f, 0.1f),
                        (row + k) % 3 == 0 ? _pot : (row + k) % 3 == 1 ? _palette[3] : _palette[0], false, null, PrimitiveType.Cylinder);
                Box("Barre à couteaux", deco, new Vector3(-11.86f, 1.6f, 14.6f), new Vector3(0.03f, 0.04f, 1f), _black, false);
                for (int k = 0; k < 5; k++)
                    Box("Couteau", deco, new Vector3(-11.83f, 1.48f, 14.2f + k * 0.2f), new Vector3(0.01f, 0.24f, 0.04f), _steel, false);

                // Échelles à plaques (chariots de pâtissier) contre les murs, hors des allées.
                foreach (var (x, z) in new[] { (11.5f, 9.8f), (-11.5f, 9.8f) })
                {
                    var rack = Pivot(furniture, "Échelle à plaques", new Vector3(x, 0f, z), x > 0f ? -90f : 90f);
                    ColliderBox("Échelle à plaques", rack, new Vector3(0f, 0.9f, 0f), new Vector3(0.65f, 1.8f, 0.5f));
                    foreach (var dx in new[] { -0.3f, 0.3f })
                    foreach (var dz in new[] { -0.22f, 0.22f })
                        Box("Montant", rack, new Vector3(dx, 0.9f, dz), new Vector3(0.03f, 1.8f, 0.03f), _steel, false);
                    for (int k = 0; k < 8; k++)
                        Box("Plaque", rack, new Vector3(0f, 0.25f + k * 0.2f, 0f), new Vector3(0.6f, 0.015f, 0.42f), k % 3 == 0 ? _pot : _steel, false);
                }
            }

            static void DressBackRooms(Transform deco, Transform furniture, Transform powered)
            {
                // --- Cave à vin : cales sous les tonneaux, caisses de vin, table de dégustation, toiles d'araignée.
                foreach (var z in new[] { 10f, 14.5f })
                {
                    Box("Robinet", deco, new Vector3(-13.75f, 0.45f, z), new Vector3(0.06f, 0.06f, 0.12f), _brass, false);
                    foreach (var x in new[] { -15f, -14f })
                        Box("Cale", deco, new Vector3(x, 0.1f, z), new Vector3(0.12f, 0.2f, 1f), _wood, false);
                    foreach (var x in new[] { -14.95f, -14.05f })
                        Box("Cerclage", deco, new Vector3(x, 0.55f, z), new Vector3(1.13f, 0.03f, 1.13f), _black, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(-12.9f, 0.15f + (i == 2 ? 0.3f : 0f), 9f + (i == 1 ? 0.55f : 0f) + (i == 2 ? 0.27f : 0f));
                    Box("Caisse de vin", furniture, p, new Vector3(0.6f, 0.3f, 0.5f), _wood, i != 2);
                    Box("Marque au fer", deco, p + new Vector3(0.301f, 0f, 0f), new Vector3(0.01f, 0.12f, 0.3f), _black, false);
                }
                var table = Pivot(furniture, "Table de dégustation", new Vector3(-18.2f, 0f, 9.4f), 0f);
                Box("Plateau", table, new Vector3(0f, 0.76f, 0f), new Vector3(0.8f, 0.03f, 0.8f), _wood, true, null, PrimitiveType.Cylinder);
                Box("Pied", table, new Vector3(0f, 0.38f, 0f), new Vector3(0.1f, 0.38f, 0.1f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Bouteille ouverte", table, new Vector3(0.1f, 0.92f, 0.05f), new Vector3(0.08f, 0.13f, 0.08f), _bottles[2], false, null, PrimitiveType.Cylinder);
                Box("Verre à vin", table, new Vector3(-0.18f, 0.84f, 0.1f), new Vector3(0.07f, 0.05f, 0.07f), _glass, false, null, PrimitiveType.Cylinder);
                Box("Verre à vin", table, new Vector3(-0.1f, 0.84f, -0.2f), new Vector3(0.07f, 0.05f, 0.07f), _glass, false, null, PrimitiveType.Cylinder);
                Box("Bougie", table, new Vector3(0.22f, 0.83f, -0.18f), new Vector3(0.05f, 0.05f, 0.05f), _linen, false, null, PrimitiveType.Cylinder);
                Dressing.CornerWebs(deco, -19.9f, -12.1f, 8.1f, 16.9f, H - 0.02f, 0.6f, 1);

                // --- Plonge : robinets, égouttoir, étagère à vaisselle, chariot de vaisselle sale, lave-vaisselle.
                for (int i = 0; i < 2; i++)
                {
                    float z = 22.4f + i * 1.7f;
                    Box("Col de cygne", deco, new Vector3(-19.8f, 1.25f, z), new Vector3(0.03f, 0.3f, 0.03f), _steel, false, null, PrimitiveType.Cylinder);
                    Box("Bec", deco, new Vector3(-19.62f, 1.52f, z), new Vector3(0.03f, 0.18f, 0.03f), _steel, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Bac", deco, new Vector3(-19.45f, 0.96f, z), new Vector3(0.6f, 0.02f, 0.7f), _black, false);
                }
                var rackDish = Pivot(deco, "Égouttoir", new Vector3(-19.45f, 0.96f, 23.25f), 0f);
                for (int k = 0; k < 6; k++)
                    Box("Assiette qui égoutte", rackDish, new Vector3(0f, 0.15f, -0.3f + k * 0.12f), new Vector3(0.28f, 0.008f, 0.28f), _linen, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Étagère à vaisselle", deco, new Vector3(-17f, 1.7f, 25.78f), new Vector3(3.2f, 0.04f, 0.3f), _steel, false);
                Box("Étagère à vaisselle", deco, new Vector3(-17f, 2.15f, 25.78f), new Vector3(3.2f, 0.04f, 0.3f), _steel, false);
                for (int k = 0; k < 7; k++)
                {
                    Box("Verre", deco, new Vector3(-18.4f + k * 0.45f, 1.78f, 25.78f), new Vector3(0.07f, 0.06f, 0.07f), _glass, false, null, PrimitiveType.Cylinder);
                    Box("Tasse", deco, new Vector3(-18.3f + k * 0.45f, 2.21f, 25.78f), new Vector3(0.09f, 0.04f, 0.09f), _linen, false, null, PrimitiveType.Cylinder);
                }
                var trolley = Pivot(furniture, "Chariot de vaisselle sale", new Vector3(-13.1f, 0f, 18.2f), 90f);
                ColliderBox("Chariot", trolley, new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 1f, 0.55f));
                foreach (var y in new[] { 0.2f, 0.85f })
                    Box("Plateau", trolley, new Vector3(0f, y, 0f), new Vector3(0.88f, 0.03f, 0.52f), _steel, false);
                foreach (var dx in new[] { -0.42f, 0.42f })
                foreach (var dz in new[] { -0.24f, 0.24f })
                    Box("Montant", trolley, new Vector3(dx, 0.5f, dz), new Vector3(0.025f, 1f, 0.025f), _steel, false);
                for (int k = 0; k < 3; k++)
                    Box("Assiettes sales", trolley, new Vector3(-0.25f + k * 0.25f, 0.92f + k * 0.01f, 0f), new Vector3(0.24f, 0.06f + k * 0.03f, 0.24f), _linen, false, null, PrimitiveType.Cylinder);
                Box("Bac de couverts", trolley, new Vector3(0f, 0.27f, 0f), new Vector3(0.5f, 0.1f, 0.35f), _palette[2], false);

                // --- Chambre froide : planches des étagères givrées garnies, caisses au sol, bidons de lait.
                foreach (var y in new[] { 0.6f, 1.2f, 1.8f })
                {
                    Box("Planche givrée", deco, new Vector3(19.45f, y, 12.5f), new Vector3(1f, 0.03f, 7f), _steel, false);
                    for (int k = 0; k < 9; k++)
                    {
                        var p = new Vector3(19.1f, y + 0.1f, 9.4f + k * 0.78f);
                        int kind = (k + Mathf.RoundToInt(y * 10f)) % 3;
                        if (kind == 0) Box("Meule de fromage", deco, p, new Vector3(0.32f, 0.06f, 0.32f), _cheese, false, null, PrimitiveType.Cylinder);
                        else if (kind == 1) Box("Cagette", deco, p + Vector3.up * 0.02f, new Vector3(0.4f, 0.16f, 0.3f), _wood, false);
                        else Box("Bocal givré", deco, p + Vector3.up * 0.03f, new Vector3(0.14f, 0.12f, 0.14f), _coldLight, false, null, PrimitiveType.Cylinder);
                    }
                }
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(13.2f + (i % 2) * 0.65f, 0.18f + (i / 2) * 0.36f, 16.3f);
                    Box("Cagette de légumes", furniture, p, new Vector3(0.6f, 0.35f, 0.45f), _wood, i < 2);
                    for (int k = 0; k < 4; k++)
                        Box("Légume", deco, p + new Vector3(-0.18f + k * 0.12f, 0.2f, 0f), new Vector3(0.1f, 0.08f, 0.1f), _veg, false, null, PrimitiveType.Sphere);
                }
                foreach (var x in new[] { 18.4f, 18.9f })
                {
                    Box("Bidon de lait", furniture, new Vector3(x, 0.35f, 16.4f), new Vector3(0.32f, 0.35f, 0.32f), _steel, true, null, PrimitiveType.Cylinder);
                    Box("Col du bidon", deco, new Vector3(x, 0.78f, 16.4f), new Vector3(0.18f, 0.08f, 0.18f), _steel, false, null, PrimitiveType.Cylinder);
                }

                // --- Bureau du chef : lampe, carnet de recettes, ardoise du menu, portemanteau avec sa toque, tapis.
                PackTableLamp(powered, new Vector3(17.2f, 0.81f, 20.3f), 180f, 1, 1, 0.6f, 3f);
                Box("Carnet de recettes", deco, new Vector3(16.2f, 0.815f, 20.45f), new Vector3(0.44f, 0.012f, 0.3f), _paper, false, new Vector3(0f, -8f, 0f));
                Box("Reliure", deco, new Vector3(16.2f, 0.81f, 20.45f), new Vector3(0.47f, 0.01f, 0.32f), _palette[0], false, new Vector3(0f, -8f, 0f));
                Box("Couteau de chef", deco, new Vector3(15.8f, 0.82f, 20.2f), new Vector3(0.04f, 0.01f, 0.3f), _steel, false, new Vector3(0f, 35f, 0f));
                Rug(deco, new Vector3(16.5f, 0f, 21f), new Vector2(4f, 3f), _palette[0]);
                var board = Pivot(deco, "Ardoise du menu", new Vector3(16f, 1.7f, 17.12f), 0f);
                Box("Cadre", board, Vector3.zero, new Vector3(1.5f, 1f, 0.03f), _wood, false);
                Box("Ardoise", board, new Vector3(0f, 0f, 0.012f), new Vector3(1.38f, 0.88f, 0.02f), _chalk, false);
                Label3D(board, "MENU DU JOUR", new Vector3(0f, 0.3f, 0.03f), 0f, 0.012f, new Color(0.9f, 0.9f, 0.85f));
                for (int k = 0; k < 4; k++)
                    Box("Ligne à la craie", board, new Vector3(-0.1f + (k % 2) * 0.1f, 0.1f - k * 0.13f, 0.024f), new Vector3(0.8f - (k % 3) * 0.15f, 0.015f, 0.005f), _linen, false);
                var rack = Pivot(furniture, "Portemanteau", new Vector3(12.75f, 0f, 24.9f), 0f);
                ColliderBox("Portemanteau", rack, new Vector3(0f, 0.9f, 0f), new Vector3(0.4f, 1.8f, 0.4f));
                Box("Pied", rack, new Vector3(0f, 0.9f, 0f), new Vector3(0.04f, 0.9f, 0.04f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Socle", rack, new Vector3(0f, 0.03f, 0f), new Vector3(0.4f, 0.03f, 0.4f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Toque", rack, new Vector3(0.08f, 1.9f, 0f), new Vector3(0.24f, 0.1f, 0.24f), _linen, false, null, PrimitiveType.Cylinder);
                Box("Haut de toque", rack, new Vector3(0.08f, 2.05f, 0f), new Vector3(0.3f, 0.16f, 0.3f), _linen, false, null, PrimitiveType.Sphere);
                Box("Veste de cuisine", rack, new Vector3(-0.1f, 1.35f, 0.05f), new Vector3(0.36f, 0.45f, 0.22f), _linen, false, null, PrimitiveType.Capsule);
            }

            static void DressRestaurant(Transform deco, Transform furniture, Transform powered)
            {
                // Couverts dressés sur les tables rondes (assiette, verre) devant chaque chaise.
                foreach (var x in new[] { -9f, 0f, 9f })
                foreach (var z in new[] { 32f, 41f })
                {
                    if (x == 0f && z == 41f) continue;
                    for (int c = 0; c < 4; c++)
                    {
                        var dir = Quaternion.Euler(0f, c * 90f + 45f, 0f) * Vector3.forward;
                        var side = Quaternion.Euler(0f, 90f, 0f) * dir;
                        var p = new Vector3(x, 0.825f, z) + dir * 0.5f;
                        Box("Assiette", deco, p, new Vector3(0.26f, 0.01f, 0.26f), _linen, false, null, PrimitiveType.Cylinder);
                        Box("Verre", deco, p - dir * 0.18f + side * 0.16f + Vector3.up * 0.05f, new Vector3(0.06f, 0.05f, 0.06f), _glass, false, null, PrimitiveType.Cylinder);
                    }
                }

                // Bar : miroir et étagères à bouteilles au mur, tabourets côté salle.
                Box("Miroir du bar", deco, new Vector3(15.87f, 1.85f, 38f), new Vector3(0.02f, 1.2f, 3.1f), _steel, false);
                foreach (var y in new[] { 1.4f, 1.85f, 2.3f })
                {
                    Box("Étagère du bar", deco, new Vector3(15.74f, y, 38f), new Vector3(0.24f, 0.03f, 3.1f), _wood, false);
                    for (float bz = 36.7f; bz <= 39.3f; bz += 0.32f)
                        Box("Bouteille", deco, new Vector3(15.74f, y + 0.12f, bz), new Vector3(0.07f, 0.1f, 0.07f), Pick(_bottles), false, null, PrimitiveType.Cylinder);
                }
                foreach (var z in new[] { 33f, 34.6f, 36.2f, 37.8f, 39.4f })
                    BarStool(furniture, new Vector3(13.9f, 0f, z));
                for (int k = 0; k < 3; k++)
                    Box("Verre à pied", deco, new Vector3(14.75f, 1.2f, 33.5f + k * 0.5f), new Vector3(0.07f, 0.04f, 0.07f), _glass, false, null, PrimitiveType.Cylinder);

                // Pupitre du maître d'hôtel : lampe et livre des réservations.
                PackTableLamp(powered, new Vector3(-3.25f, 1.1f, 28.1f), 180f, 1, 2, 0.5f, 2.5f);
                Box("Livre des réservations", deco, new Vector3(-2.95f, 1.115f, 27.95f), new Vector3(0.4f, 0.02f, 0.3f), _palette[0], false, new Vector3(0f, 10f, 0f));

                // --- Salon privé : chaises autour de la table, couverts, chandelier, buffet, tapis, plante.
                Rug(deco, new Vector3(-11f, 0f, 50.6f), new Vector2(6f, 4f), _palette[4]);
                foreach (var x in new[] { -11.6f, -10.4f })
                    Chair(furniture, new Vector3(x, 0f, 49.3f), 0f);
                Chair(furniture, new Vector3(-12.75f, 0f, 50.5f), 90f);
                Chair(furniture, new Vector3(-9.25f, 0f, 50.5f), -90f);
                Box("Nappe du salon", deco, new Vector3(-11f, 0.805f, 50.5f), new Vector3(2.5f, 0.01f, 1.3f), _linen, false);
                foreach (var (x, z) in new[] { (-11.6f, 50.05f), (-10.4f, 50.05f), (-12.3f, 50.5f), (-9.7f, 50.5f) })
                    Box("Assiette", deco, new Vector3(x, 0.82f, z), new Vector3(0.26f, 0.01f, 0.26f), _linen, false, null, PrimitiveType.Cylinder);
                Box("Pied du chandelier", deco, new Vector3(-11f, 0.95f, 50.6f), new Vector3(0.05f, 0.14f, 0.05f), _brass, false, null, PrimitiveType.Cylinder);
                for (int k = -1; k <= 1; k++)
                {
                    Box("Branche", deco, new Vector3(-11f + k * 0.14f, 1.1f, 50.6f), new Vector3(0.05f, 0.02f, 0.05f), _brass, false, null, PrimitiveType.Cylinder);
                    Box("Bougie", deco, new Vector3(-11f + k * 0.14f, 1.19f, 50.6f), new Vector3(0.035f, 0.07f, 0.035f), _linen, false, null, PrimitiveType.Cylinder);
                    Box("Flamme", deco, new Vector3(-11f + k * 0.14f, 1.28f, 50.6f), new Vector3(0.02f, 0.035f, 0.02f), _bulb, false, null, PrimitiveType.Sphere);
                }
                var buffet = Pivot(furniture, "Buffet du salon", new Vector3(-15.65f, 0f, 49.2f), 90f);
                Box("Caisson", buffet, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.9f, 0.5f), _wood);
                Box("Dessus", buffet, new Vector3(0f, 0.92f, 0f), new Vector3(1.66f, 0.04f, 0.54f), _marble, false);
                foreach (var dx in new[] { -0.4f, 0.4f })
                    Box("Poignée", buffet, new Vector3(dx, 0.6f, 0.26f), new Vector3(0.12f, 0.02f, 0.02f), _brass, false);
                Box("Carafe", buffet, new Vector3(-0.3f, 1.05f, 0f), new Vector3(0.12f, 0.12f, 0.12f), _glass, false, null, PrimitiveType.Sphere);
                Box("Plateau d'argent", buffet, new Vector3(0.3f, 0.95f, 0f), new Vector3(0.45f, 0.01f, 0.3f), _steel, false, null, PrimitiveType.Cylinder);
                Plant(furniture, new Vector3(-6.7f, 0f, 53.3f), 1f);

                // --- Vestiaire : casiers numérotés, banc, patères avec manteaux et chapeaux, miroir.
                var lockers = Pivot(furniture, "Casiers du personnel", new Vector3(6.3f, 0f, 50f), 90f);
                Box("Casiers", lockers, new Vector3(0f, 0.95f, 0f), new Vector3(3.6f, 1.9f, 0.45f), _steel);
                for (int k = 0; k < 6; k++)
                {
                    float x = -1.5f + k * 0.6f;
                    Box("Porte de casier", lockers, new Vector3(x, 0.95f, 0.23f), new Vector3(0.56f, 1.8f, 0.01f), k % 2 == 0 ? _palette[2] : _palette[1], false);
                    for (int v = 0; v < 3; v++)
                        Box("Aération", lockers, new Vector3(x, 1.6f + v * 0.06f, 0.24f), new Vector3(0.3f, 0.015f, 0.005f), _black, false);
                    Box("Poignée", lockers, new Vector3(x + 0.2f, 1f, 0.245f), new Vector3(0.02f, 0.12f, 0.02f), _steel, false);
                    Label3D(lockers, (k + 1).ToString(), new Vector3(x, 1.4f, 0.25f), 0f, 0.012f, Color.white);
                }
                Bench(furniture, new Vector3(10.5f, 0f, 50.2f), 0f);
                Box("Chaussures", deco, new Vector3(10.1f, 0.05f, 50.6f), new Vector3(0.12f, 0.08f, 0.28f), _black, false);
                Box("Chaussures", deco, new Vector3(10.3f, 0.05f, 50.62f), new Vector3(0.12f, 0.08f, 0.28f), _black, false);
                Box("Patère", deco, new Vector3(13f, 1.75f, 53.86f), new Vector3(2.4f, 0.08f, 0.04f), _wood, false);
                for (int k = 0; k < 4; k++)
                {
                    float x = 12f + k * 0.65f;
                    Box("Crochet", deco, new Vector3(x, 1.72f, 53.8f), new Vector3(0.02f, 0.02f, 0.1f), _brass, false);
                    if (k == 2) continue;
                    Box("Manteau", deco, new Vector3(x, 1.12f, 53.7f), new Vector3(0.48f, 0.62f, 0.24f), _palette[(k * 2 + 1) % _palette.Length], false, null, PrimitiveType.Capsule);
                    if (k % 2 == 0) Box("Chapeau", deco, new Vector3(x, 1.85f, 53.75f), new Vector3(0.26f, 0.06f, 0.26f), _black, false, null, PrimitiveType.Cylinder);
                }
                Box("Cadre du miroir", deco, new Vector3(15.88f, 1.55f, 47.6f), new Vector3(0.03f, 1.2f, 0.7f), _gold, false);
                Box("Miroir", deco, new Vector3(15.86f, 1.55f, 47.6f), new Vector3(0.03f, 1.08f, 0.58f), _steel, false);
            }
        }
    }
}
