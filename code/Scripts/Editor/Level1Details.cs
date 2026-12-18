using UnityEngine;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Embellissement du Level 1 (14/12) : petits objets et meubles en plus dans chaque pièce, pour que l'hôtel
    /// ait l'air habité (réception, couloir, bar, bureau, bibliothèque, lingerie, cuisine, chambres).
    /// Presque tout est sans collider pour ne pas gêner les déplacements ni le NavMesh des monstres ;
    /// les gros meubles ajoutés (horloge, commodes, bureaux, chariot) gardent le leur.
    /// </summary>
    public static partial class Level1Builder
    {
        static void DressHall(Transform deco, Transform furniture, Transform lights)
        {
            // Réception : lampe de banquier, registre ouvert, porte-plume.
            PackTableLamp(lights, new Vector3(1.85f, 1.16f, -0.85f), 180f, 1, 1, 0.7f, 3f);
            var book = Pivot(deco, "Registre", new Vector3(-0.7f, 1.165f, -1.15f), 8f);
            Box("Couverture", book, Vector3.zero, new Vector3(0.56f, 0.012f, 0.38f), _palette[0], false);
            foreach (var x in new[] { -0.135f, 0.135f })
                Box("Page", book, new Vector3(x, 0.012f, 0f), new Vector3(0.26f, 0.012f, 0.34f), _paper, false);
            Box("Porte-plume", deco, new Vector3(-0.2f, 1.2f, -1.2f), new Vector3(0.012f, 0.08f, 0.012f), _black, false, new Vector3(0f, 0f, 30f), PrimitiveType.Cylinder);
            Box("Encrier", deco, new Vector3(-0.15f, 1.19f, -1.05f), new Vector3(0.08f, 0.03f, 0.08f), _glass, false, null, PrimitiveType.Cylinder);

            // Chariot à bagages en laiton près de l'entrée.
            var cart = Pivot(furniture, "Chariot à bagages", new Vector3(-3.3f, 0f, -8.4f), 20f);
            ColliderBox("Chariot", cart, new Vector3(0f, 0.8f, 0f), new Vector3(1.1f, 1.6f, 0.65f));
            Box("Plateau", cart, new Vector3(0f, 0.2f, 0f), new Vector3(1.05f, 0.05f, 0.6f), _velvet, false);
            foreach (var x in new[] { -0.45f, 0.45f })
            {
                foreach (var z in new[] { -0.25f, 0.25f })
                    Box("Roue", cart, new Vector3(x, 0.08f, z), new Vector3(0.14f, 0.02f, 0.14f), _black, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Montant", cart, new Vector3(x, 0.95f, 0f), new Vector3(0.035f, 0.75f, 0.035f), _gold, false, null, PrimitiveType.Cylinder);
            }
            Box("Barre", cart, new Vector3(0f, 1.7f, 0f), new Vector3(0.035f, 0.47f, 0.035f), _gold, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            Box("Valise", cart, new Vector3(-0.2f, 0.42f, 0f), new Vector3(0.6f, 0.4f, 0.25f), _palette[5], false);
            Box("Valise", cart, new Vector3(0.18f, 0.37f, 0.05f), new Vector3(0.5f, 0.3f, 0.2f), _palette[2], false, new Vector3(0f, 12f, 0f));
            Box("Boîte à chapeau", cart, new Vector3(0.1f, 0.72f, 0f), new Vector3(0.36f, 0.1f, 0.36f), _palette[3], false, null, PrimitiveType.Cylinder);

            // Porte-parapluies.
            Box("Porte-parapluies", furniture, new Vector3(2.3f, 0.3f, -9.55f), new Vector3(0.3f, 0.3f, 0.3f), _brass, true, null, PrimitiveType.Cylinder);
            Box("Parapluie", deco, new Vector3(2.25f, 0.65f, -9.55f), new Vector3(0.05f, 0.45f, 0.05f), _black, false, new Vector3(0f, 0f, 8f), PrimitiveType.Cylinder);
            Box("Parapluie", deco, new Vector3(2.36f, 0.62f, -9.5f), new Vector3(0.05f, 0.42f, 0.05f), _palette[0], false, new Vector3(6f, 0f, -6f), PrimitiveType.Cylinder);

            // Horloge de parquet contre le mur est.
            var clock = Pivot(furniture, "Horloge", new Vector3(9.62f, 0f, -4.4f), -90f);
            Box("Caisse", clock, new Vector3(0f, 1.05f, 0f), new Vector3(0.6f, 2.1f, 0.4f), _wood);
            Box("Fronton", clock, new Vector3(0f, 2.2f, 0.02f), new Vector3(0.7f, 0.12f, 0.45f), _wood, false);
            Box("Cadran", clock, new Vector3(0f, 1.75f, 0.205f), new Vector3(0.42f, 0.01f, 0.42f), _linen, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Cerclage", clock, new Vector3(0f, 1.75f, 0.2f), new Vector3(0.47f, 0.01f, 0.47f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Aiguille", clock, new Vector3(0.04f, 1.79f, 0.215f), new Vector3(0.015f, 0.14f, 0.005f), _black, false, new Vector3(0f, 0f, -35f));
            Box("Aiguille", clock, new Vector3(-0.03f, 1.76f, 0.215f), new Vector3(0.015f, 0.09f, 0.005f), _black, false, new Vector3(0f, 0f, 60f));
            Box("Vitre du balancier", clock, new Vector3(0f, 0.95f, 0.205f), new Vector3(0.36f, 0.9f, 0.01f), _black, false);
            Box("Balancier", clock, new Vector3(0f, 0.75f, 0.21f), new Vector3(0.16f, 0.01f, 0.16f), _brass, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Tige", clock, new Vector3(0f, 1.05f, 0.212f), new Vector3(0.015f, 0.6f, 0.005f), _brass, false);
        }

        static void DressCorridor(Transform deco, Transform lights)
        {
            // Appliques entre les portes : un couloir d'hôtel n'est jamais éclairé que par le plafond.
            foreach (var z in new[] { 12.5f, 17.5f, 22.5f, 27.5f })
            {
                PackSconce(lights, new Vector3(-1.38f, 1.95f, z), 90f, 2, 0.45f, 3f);
                PackSconce(lights, new Vector3(1.38f, 1.95f, z), -90f, 2, 0.45f, 3f);
            }
            // Plinthes dorées le long du tapis : déjà là. Console et bouquet au bout, sous le panneau du salon.
            var console = Pivot(deco, "Console", new Vector3(-1.22f, 0f, 33.6f), 90f);
            Box("Plateau", console, new Vector3(0f, 0.82f, 0f), new Vector3(0.9f, 0.04f, 0.32f), _marble, false);
            foreach (var x in new[] { -0.38f, 0.38f })
                Box("Pied", console, new Vector3(x, 0.4f, 0f), new Vector3(0.05f, 0.8f, 0.05f), _gold, false);
            Box("Vase", console, new Vector3(0f, 1f, 0f), new Vector3(0.18f, 0.16f, 0.18f), _glass, false, null, PrimitiveType.Cylinder);
            for (int i = 0; i < 5; i++)
                Box("Fleur", console, new Vector3(Mathf.Sin(i * 1.3f) * 0.1f, 1.25f + (i % 2) * 0.08f, Mathf.Cos(i * 1.3f) * 0.08f),
                    Vector3.one * 0.1f, _flowers[i % _flowers.Length], false, null, PrimitiveType.Sphere);
        }

        static void DressBar(Transform deco)
        {
            Box("Barre repose-pieds", deco, new Vector3(-17.18f, 0.18f, -6.25f), new Vector3(0.04f, 2.75f, 0.04f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            for (int i = 0; i < 3; i++)
            {
                float z = -8.4f + i * 1.3f;
                Box("Bouteille", deco, new Vector3(-17.95f, 1.26f, z), new Vector3(0.07f, 0.1f, 0.07f), _bottles[i % _bottles.Length], false, null, PrimitiveType.Cylinder);
                Box("Goulot", deco, new Vector3(-17.95f, 1.39f, z), new Vector3(0.025f, 0.04f, 0.025f), _bottles[i % _bottles.Length], false, null, PrimitiveType.Cylinder);
                Box("Verre", deco, new Vector3(-17.6f, 1.2f, z + 0.3f), new Vector3(0.07f, 0.05f, 0.07f), _glass, false, null, PrimitiveType.Cylinder);
            }
            Box("Seau à glace", deco, new Vector3(-17.9f, 1.25f, -4.1f), new Vector3(0.22f, 0.1f, 0.22f), _steel, false, null, PrimitiveType.Cylinder);
            Box("Bouteille au frais", deco, new Vector3(-17.9f, 1.33f, -4.1f), new Vector3(0.065f, 0.1f, 0.065f), _bottles[1], false, new Vector3(0f, 0f, 15f), PrimitiveType.Cylinder);
        }

        /// <summary>Tabouret de bar : galette de velours sur un pied de laiton (même emprise qu'avant).</summary>
        static void BarStool(Transform furniture, Vector3 at)
        {
            var root = Pivot(furniture, "Tabouret", at, 0f);
            ColliderBox("Tabouret", root, new Vector3(0f, 0.38f, 0f), new Vector3(0.45f, 0.76f, 0.45f));
            Box("Galette", root, new Vector3(0f, 0.74f, 0f), new Vector3(0.42f, 0.05f, 0.42f), _velvet, false, null, PrimitiveType.Cylinder);
            Box("Pied", root, new Vector3(0f, 0.36f, 0f), new Vector3(0.06f, 0.34f, 0.06f), _gold, false, null, PrimitiveType.Cylinder);
            Box("Repose-pieds", root, new Vector3(0f, 0.28f, 0f), new Vector3(0.3f, 0.012f, 0.3f), _gold, false, null, PrimitiveType.Cylinder);
            Box("Socle", root, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.02f, 0.36f), _gold, false, null, PrimitiveType.Cylinder);
        }

        static void DressOffice(Transform deco, Transform lights)
        {
            PackTableLamp(lights, new Vector3(-16.35f, 0.81f, 1.15f), 0f, 1, 2, 0.6f, 3f);
            Box("Papiers", deco, new Vector3(-15.2f, 0.825f, 1.3f), new Vector3(0.3f, 0.01f, 0.4f), _paper, false, new Vector3(0f, 14f, 0f));
            Box("Papiers", deco, new Vector3(-15.1f, 0.835f, 1.25f), new Vector3(0.3f, 0.01f, 0.4f), _paper, false, new Vector3(0f, -6f, 0f));
            // Téléphone à cadran.
            Box("Téléphone", deco, new Vector3(-14.75f, 0.86f, 1.6f), new Vector3(0.22f, 0.1f, 0.26f), _black, false);
            Box("Combiné", deco, new Vector3(-14.75f, 0.94f, 1.6f), new Vector3(0.05f, 0.13f, 0.05f), _black, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Cadran", deco, new Vector3(-14.75f, 0.89f, 1.47f), new Vector3(0.09f, 0.005f, 0.09f), _linen, false, new Vector3(-60f, 0f, 0f), PrimitiveType.Cylinder);
            // Pieds du globe.
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f;
                Box("Pied du globe", deco, new Vector3(-11.6f + Mathf.Cos(a * Mathf.Deg2Rad) * 0.15f, 0.12f, 3.6f + Mathf.Sin(a * Mathf.Deg2Rad) * 0.15f),
                    new Vector3(0.04f, 0.26f, 0.04f), _wood, false, new Vector3(0f, -a, 25f));
            }
            Box("Méridien", deco, new Vector3(-11.6f, 1.15f, 3.6f), new Vector3(0.025f, 0.27f, 0.025f), _brass, false, new Vector3(0f, 0f, 23f), PrimitiveType.Cylinder);
        }

        static void DressLibrary(Transform deco, Transform furniture, Transform lights)
        {
            PackTableLamp(lights, new Vector3(15.6f, 0.81f, -5.5f), 180f, 0, 1, 0.8f, 3.5f);
            for (int i = 0; i < 4; i++)
                Box("Livre", deco, new Vector3(14.5f, 0.83f + i * 0.045f, -5.45f), new Vector3(0.3f, 0.045f, 0.22f), _palette[i % _palette.Length], false, new Vector3(0f, i * 11f, 0f));
            Box("Livre ouvert", deco, new Vector3(15f, 0.815f, -5.7f), new Vector3(0.42f, 0.01f, 0.28f), _paper, false, new Vector3(0f, -10f, 0f));
            // Échelle de bibliothèque appuyée contre les rayonnages.
            var ladder = Pivot(furniture, "Échelle", new Vector3(19.05f, 0f, -4.2f), 90f);
            foreach (var x in new[] { -0.22f, 0.22f })
                Box("Montant", ladder, new Vector3(x, 1.2f, 0f), new Vector3(0.05f, 2.45f, 0.05f), _wood, false, new Vector3(-12f, 0f, 0f));
            for (int i = 0; i < 7; i++)
            {
                float y = 0.3f + i * 0.32f;
                Box("Barreau", ladder, new Vector3(0f, y, -Mathf.Tan(12f * Mathf.Deg2Rad) * (y - 1.2f)), new Vector3(0.44f, 0.03f, 0.04f), _wood, false);
            }
        }

        static void DressLaundry(Transform deco, Transform furniture)
        {
            foreach (var (x, z) in new[] { (11f, -1.7f), (11.65f, -1.95f) })
            {
                Box("Panier à linge", furniture, new Vector3(x, 0.25f, z), new Vector3(0.55f, 0.25f, 0.55f), _wicker, true, null, PrimitiveType.Cylinder);
                Box("Linge sale", deco, new Vector3(x, 0.5f, z), new Vector3(0.5f, 0.12f, 0.5f), _linen, false, null, PrimitiveType.Sphere);
            }
            // Table à repasser et son fer.
            var board = Pivot(furniture, "Table à repasser", new Vector3(17.5f, 0f, 1f), 0f);
            Box("Planche", board, new Vector3(0f, 0.85f, 0f), new Vector3(0.38f, 0.03f, 1.3f), _linen, false);
            Box("Pied", board, new Vector3(0f, 0.42f, 0f), new Vector3(0.03f, 0.9f, 0.03f), _steel, false, new Vector3(30f, 0f, 0f));
            Box("Pied", board, new Vector3(0f, 0.42f, 0f), new Vector3(0.03f, 0.9f, 0.03f), _steel, false, new Vector3(-30f, 0f, 0f));
            Box("Fer", board, new Vector3(0f, 0.9f, 0.4f), new Vector3(0.12f, 0.06f, 0.22f), _steel, false);
            Box("Poignée du fer", board, new Vector3(0f, 0.96f, 0.4f), new Vector3(0.03f, 0.03f, 0.14f), _black, false);
            // Piles de draps pliés sur le chariot.
            for (int i = 0; i < 3; i++)
                Box("Draps pliés", deco, new Vector3(14f + (i - 1) * 0.3f, 0.76f + (i % 2) * 0.05f, 0.5f), new Vector3(0.28f, 0.12f + (i % 2) * 0.1f, 0.4f), i == 1 ? _palette[2] : _linen, false);
            // Seau et balai-serpillière dans le coin.
            Box("Seau", furniture, new Vector3(19.4f, 0.18f, -2.05f), new Vector3(0.32f, 0.18f, 0.32f), _steel, true, null, PrimitiveType.Cylinder);
            Box("Manche", deco, new Vector3(19.55f, 0.75f, -2.2f), new Vector3(0.03f, 0.75f, 0.03f), _wood, false, new Vector3(8f, 0f, -6f), PrimitiveType.Cylinder);
        }

        static void DressKitchen(Transform deco)
        {
            // Faïence derrière le plan de travail, hotte au-dessus des feux.
            Box("Faïence", deco, new Vector3(8.88f, 1.45f, 10f), new Vector3(0.02f, 0.9f, 9f), _wallTiles, false);
            Box("Hotte", deco, new Vector3(8.5f, 2.2f, 7.9f), new Vector3(0.75f, 0.3f, 1.5f), _steel, false);
            Box("Conduit", deco, new Vector3(8.7f, 2.7f, 7.9f), new Vector3(0.35f, 0.7f, 0.5f), _steel, false);
            Box("Faitout", deco, new Vector3(8.4f, 1.12f, 7.9f), new Vector3(0.3f, 0.11f, 0.3f), _steel, false, null, PrimitiveType.Cylinder);
            // Étagère à bocaux.
            Box("Étagère", deco, new Vector3(8.75f, 2.05f, 12.6f), new Vector3(0.28f, 0.04f, 2.6f), _wood, false);
            for (int i = 0; i < 6; i++)
            {
                float z = 11.5f + i * 0.42f;
                Box("Bocal", deco, new Vector3(8.75f, 2.17f, z), new Vector3(0.14f, 0.1f, 0.14f), _glass, false, null, PrimitiveType.Cylinder);
                Box("Couvercle", deco, new Vector3(8.75f, 2.275f, z), new Vector3(0.15f, 0.01f, 0.15f), i % 2 == 0 ? _palette[0] : _brass, false, null, PrimitiveType.Cylinder);
            }
            // Rail à casseroles au-dessus de l'îlot.
            Box("Rail", deco, new Vector3(5f, 2.45f, 10f), new Vector3(0.05f, 0.05f, 2.4f), _black, false);
            foreach (var z in new[] { 8.9f, 11.1f })
                Box("Chaîne", deco, new Vector3(5f, 2.85f, z), new Vector3(0.015f, 0.4f, 0.015f), _black, false, null, PrimitiveType.Cylinder);
            for (int i = 0; i < 4; i++)
            {
                float z = 9.1f + i * 0.6f;
                float size = 0.22f + (i % 2) * 0.08f;
                Box("Crochet", deco, new Vector3(5f, 2.36f, z), new Vector3(0.01f, 0.08f, 0.01f), _steel, false, null, PrimitiveType.Cylinder);
                Box("Poêle", deco, new Vector3(5f, 2.2f - size / 2f, z), new Vector3(size, 0.015f, size), _steel, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            }
            Box("Planche à découper", deco, new Vector3(5f, 1.015f, 10.3f), new Vector3(0.45f, 0.03f, 0.32f), _wood, false);
            Box("Couteau", deco, new Vector3(5.05f, 1.035f, 10.3f), new Vector3(0.025f, 0.01f, 0.22f), _steel, false, new Vector3(0f, 20f, 0f));
        }

        /// <summary>Le mobilier en plus d'une chambre : commode à miroir, petit bureau près de la fenêtre, pied de lit.</summary>
        static void DressBedroom(Transform deco, Transform furniture, float side, float z0, int index, float bedX, float bedZ)
        {
            Box("Pied de lit", deco, new Vector3(bedX, 0.4f, bedZ + 1.13f), new Vector3(1.9f, 0.5f, 0.07f), _wood, false);
            Box("Drap replié", deco, new Vector3(bedX, 0.64f, bedZ - 0.24f), new Vector3(1.78f, 0.1f, 0.22f), _linen, false);

            // Commode à miroir contre le mur du fond, à côté de l'armoire.
            float commodeX = index == 2 || index == 4 ? side * 4.5f : side * 7f;
            var commode = Pivot(furniture, "Commode", new Vector3(commodeX, 0f, z0 + 9.62f), 180f);
            Box("Caisson", commode, new Vector3(0f, 0.42f, 0f), new Vector3(1.2f, 0.84f, 0.5f), _wood);
            Box("Dessus", commode, new Vector3(0f, 0.86f, 0f), new Vector3(1.26f, 0.04f, 0.54f), _marble, false);
            for (int i = 0; i < 3; i++)
            {
                Box("Joint de tiroir", commode, new Vector3(0f, 0.2f + i * 0.24f, 0.252f), new Vector3(1.1f, 0.012f, 0.01f), _black, false);
                Box("Poignée", commode, new Vector3(0f, 0.3f + i * 0.24f, 0.26f), new Vector3(0.14f, 0.02f, 0.02f), _brass, false);
            }
            Box("Cadre du miroir", commode, new Vector3(0f, 1.45f, -0.2f), new Vector3(0.8f, 0.95f, 0.04f), _gold, false);
            Box("Miroir", commode, new Vector3(0f, 1.45f, -0.18f), new Vector3(0.68f, 0.83f, 0.04f), _steel, false);
            Box("Brosse", commode, new Vector3(-0.35f, 0.9f, 0.05f), new Vector3(0.06f, 0.03f, 0.2f), _wood, false, new Vector3(0f, 25f, 0f));
            Box("Flacon", commode, new Vector3(0.38f, 0.94f, 0f), new Vector3(0.06f, 0.08f, 0.06f), _glass, false, null, PrimitiveType.Cylinder);

            // Petit bureau près de la fenêtre, avec sa chaise.
            var desk = Pivot(furniture, "Secrétaire", new Vector3(side * 8.55f, 0f, z0 + 6.9f), side > 0 ? -90f : 90f);
            Box("Plateau", desk, new Vector3(0f, 0.74f, 0f), new Vector3(1.1f, 0.04f, 0.55f), _wood);
            foreach (var x in new[] { -0.5f, 0.5f })
            foreach (var z in new[] { -0.22f, 0.22f })
                Box("Pied", desk, new Vector3(x, 0.36f, z), new Vector3(0.045f, 0.72f, 0.045f), _wood, false);
            Box("Sous-main", desk, new Vector3(0f, 0.765f, 0.02f), new Vector3(0.5f, 0.006f, 0.34f), _palette[(index + 1) % _palette.Length], false);
            Box("Lettre", desk, new Vector3(0.1f, 0.772f, 0.05f), new Vector3(0.2f, 0.004f, 0.28f), _paper, false, new Vector3(0f, -12f, 0f));
            Box("Livre", desk, new Vector3(-0.38f, 0.79f, -0.05f), new Vector3(0.2f, 0.05f, 0.28f), _palette[index % _palette.Length], false);
            Chair(desk, new Vector3(0f, 0f, 0.6f), 180f);
        }
    }
}
