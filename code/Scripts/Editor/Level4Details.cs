using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 4 (14/12) : l'étage habité doit avoir l'air vécu. Chaque chambre reçoit un pied de lit,
        /// un couvre-lit, une fenêtre aux rideaux tirés, un fauteuil de lecture, un porte-bagages, une chaise de bureau garnie,
        /// un portemanteau et des pantoufles. L'arrivée gagne un banc, une console avec miroir, des appliques et des plantes.
        /// Rien ne touche aux points des résidents (bord du lit, couché), ni aux cachettes, ni aux coffres.
        /// </summary>
        static partial class Level4Builder
        {
            static Material _curtain, _nightGlass, _greenShade;

            static void DressMaterials4()
            {
                _curtain = GetMaterial("Rideau bordeaux", new Color(0.36f, 0.08f, 0.1f), 0.15f);
                _nightGlass = GetMaterial("Vitre de nuit", new Color(0.05f, 0.08f, 0.16f), 0.9f);
                _greenShade = GetMaterial("Abat-jour vert", new Color(0.1f, 0.35f, 0.2f), 0.5f);
            }

            /// <summary>s = -1 aile ouest, +1 aile est ; outer = mur du fond, inner = mur du couloir ; bed = centre du lit.</summary>
            static void DressBedroom4(Transform deco, Transform furniture, float s, float outer, float inner, float z0, Vector3 bed)
            {
                if (_curtain == null) DressMaterials4();
                float inward = -s * 90f; // regarde vers le couloir

                // Lit : pied de lit, fronton arrondi sur la tête de lit, couvre-lit qui retombe sur les côtés.
                float footX = bed.x - s * 1.07f;
                Box("Pied de lit (panneau)", deco, new Vector3(footX, 0.6f, bed.z), new Vector3(0.06f, 0.3f, 1.5f), _wood, false);
                foreach (var dz in new[] { -0.74f, 0.74f })
                {
                    Box("Montant du pied de lit", deco, new Vector3(footX, 0.39f, bed.z + dz), new Vector3(0.08f, 0.78f, 0.08f), _wood, false);
                    Box("Pommeau", deco, new Vector3(footX, 0.8f, bed.z + dz), Vector3.one * 0.08f, _brass, false, null, PrimitiveType.Sphere);
                    Box("Couvre-lit (retombée)", deco, new Vector3(bed.x - s * 0.3f, 0.47f, bed.z + dz * 1.03f), new Vector3(1.4f, 0.2f, 0.015f), _bedding, false);
                }
                Box("Fronton de la tête de lit", deco, new Vector3(outer - s * 0.08f, 1.36f, bed.z), new Vector3(0.12f, 0.8f, 0.12f), _wood, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Painting(deco, new Vector3(outer - s * 0.12f, 2.05f, bed.z), inward, 0.8f, 0.5f);
                // Pantoufles au pied de la table de nuit.
                foreach (var dz in new[] { -0.08f, 0.08f })
                    Box("Pantoufle", deco, new Vector3(bed.x + s * 0.35f, 0.03f, bed.z - 0.95f + dz), new Vector3(0.26f, 0.06f, 0.1f), _curtain, false, new Vector3(0f, 8f * dz * 10f, 0f));

                // Fenêtre aux rideaux presque tirés, sur le mur du fond (côté porte).
                float wz = z0 + 1.3f, wx = outer - s * 0.11f;
                var win = Pivot(deco, "Fenêtre", new Vector3(wx, 0f, wz), inward);
                Box("Vitre", win, new Vector3(0f, 1.65f, 0f), new Vector3(1.1f, 1.4f, 0.02f), _nightGlass, false);
                Box("Montant", win, new Vector3(0f, 1.65f, 0.02f), new Vector3(0.04f, 1.4f, 0.03f), _whitePaint, false);
                Box("Traverse", win, new Vector3(0f, 1.85f, 0.02f), new Vector3(1.1f, 0.04f, 0.03f), _whitePaint, false);
                Box("Cadre", win, new Vector3(0f, 1.65f, 0.01f), new Vector3(1.24f, 1.54f, 0.02f), _whitePaint, false);
                Box("Appui", win, new Vector3(0f, 0.9f, 0.07f), new Vector3(1.35f, 0.04f, 0.16f), _whitePaint, false);
                Box("Tringle", win, new Vector3(0f, 2.5f, 0.1f), new Vector3(0.025f, 0.9f, 0.025f), _brass, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                foreach (var dx in new[] { -1f, 1f })
                {
                    Box("Rideau", win, new Vector3(dx * 0.48f, 1.3f, 0.12f), new Vector3(0.5f, 2.4f, 0.05f), _curtain, false);
                    for (int k = 0; k < 3; k++)
                        Box("Pli", win, new Vector3(dx * (0.3f + k * 0.15f), 1.3f, 0.15f), new Vector3(0.06f, 2.4f, 0.06f), _curtain, false, null, PrimitiveType.Cylinder);
                    Box("Embrasse", win, new Vector3(dx * 0.48f, 1.1f, 0.16f), new Vector3(0.52f, 0.04f, 0.04f), _gold, false);
                }

                // Coin lecture : fauteuil, guéridon avec livre ouvert et tasse.
                Armchair(furniture, new Vector3(outer - s * 0.85f, 0f, z0 + 2.7f), inward);
                var side = new Vector3(outer - s * 0.5f, 0f, z0 + 3.65f);
                Box("Guéridon", furniture, side + new Vector3(0f, 0.55f, 0f), new Vector3(0.5f, 0.03f, 0.5f), _wood, true, null, PrimitiveType.Cylinder);
                Box("Pied du guéridon", deco, side + new Vector3(0f, 0.27f, 0f), new Vector3(0.06f, 0.27f, 0.06f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Livre ouvert", deco, side + new Vector3(0.05f, 0.58f, -0.05f), new Vector3(0.24f, 0.02f, 0.17f), _paper, false, new Vector3(0f, 25f, 0f));
                Box("Tasse", deco, side + new Vector3(-0.12f, 0.6f, 0.1f), new Vector3(0.07f, 0.04f, 0.07f), _bedding, false, null, PrimitiveType.Cylinder);
                Box("Soucoupe", deco, side + new Vector3(-0.12f, 0.575f, 0.1f), new Vector3(0.12f, 0.005f, 0.12f), _bedding, false, null, PrimitiveType.Cylinder);

                // Porte-bagages contre le mur du couloir, valise ouverte dessus.
                var rack = Pivot(furniture, "Porte-bagages", new Vector3(inner + s * 0.45f, 0f, z0 + 5.5f), 0f);
                ColliderBox("Porte-bagages", rack, new Vector3(0f, 0.25f, 0f), new Vector3(0.5f, 0.5f, 0.9f));
                foreach (var dz in new[] { -0.4f, 0.4f })
                {
                    Box("Pieds croisés", rack, new Vector3(0f, 0.25f, dz), new Vector3(0.03f, 0.55f, 0.03f), _wood, false, new Vector3(35f, 0f, 0f));
                    Box("Pieds croisés", rack, new Vector3(0f, 0.25f, dz), new Vector3(0.03f, 0.55f, 0.03f), _wood, false, new Vector3(-35f, 0f, 0f));
                }
                foreach (var dx in new[] { -0.2f, 0.2f })
                    Box("Sangle", rack, new Vector3(dx, 0.48f, 0f), new Vector3(0.04f, 0.015f, 0.9f), _curtain, false);
                Box("Valise ouverte", rack, new Vector3(0f, 0.57f, 0f), new Vector3(0.45f, 0.16f, 0.75f), _palette[5], false);
                Box("Couvercle", rack, new Vector3(-s * 0.3f, 0.75f, 0f), new Vector3(0.03f, 0.4f, 0.75f), _palette[5], false, new Vector3(0f, 0f, s * 20f));
                Box("Vêtements pliés", rack, new Vector3(0f, 0.66f, -0.12f), new Vector3(0.36f, 0.05f, 0.3f), _bedding, false);
                Box("Pull plié", rack, new Vector3(0f, 0.67f, 0.2f), new Vector3(0.36f, 0.06f, 0.26f), Pick(_palette), false);

                // Portemanteau près de la porte, avec manteau et chapeau.
                var coat = new Vector3(inner + s * 0.4f, 0f, z0 + 3.9f);
                Box("Portemanteau", furniture, coat + new Vector3(0f, 0.9f, 0f), new Vector3(0.04f, 0.9f, 0.04f), _wood, true, null, PrimitiveType.Cylinder);
                Box("Socle", deco, coat + new Vector3(0f, 0.02f, 0f), new Vector3(0.4f, 0.02f, 0.4f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Manteau", deco, coat + new Vector3(0f, 1.3f, 0.12f), new Vector3(0.36f, 0.45f, 0.18f), Pick(_palette), false, null, PrimitiveType.Capsule);
                Box("Chapeau", deco, coat + new Vector3(0f, 1.82f, 0f), new Vector3(0.28f, 0.02f, 0.28f), _black, false, null, PrimitiveType.Cylinder);
                Box("Calotte", deco, coat + new Vector3(0f, 1.88f, 0f), new Vector3(0.17f, 0.06f, 0.17f), _black, false, null, PrimitiveType.Cylinder);

                // Bureau : chaise, lampe de bureau verte, encrier, lettres (le milieu reste libre pour les objets à ramasser).
                Chair(furniture, new Vector3(inner + s * 2.2f, 0f, z0 + 8.65f), 0f);
                var desk = new Vector3(inner + s * 2.2f, 0.8f, z0 + 9.4f);
                Box("Tiroir", deco, desk + new Vector3(0f, -0.15f, -0.355f), new Vector3(0.6f, 0.14f, 0.01f), _wood, false);
                Box("Poignée", deco, desk + new Vector3(0f, -0.15f, -0.365f), new Vector3(0.1f, 0.02f, 0.02f), _brass, false);
                Box("Pied de lampe", deco, desk + new Vector3(-0.5f, 0.12f, 0.12f), new Vector3(0.03f, 0.12f, 0.03f), _brass, false, null, PrimitiveType.Cylinder);
                Box("Abat-jour", deco, desk + new Vector3(-0.5f, 0.27f, 0.08f), new Vector3(0.32f, 0.07f, 0.14f), _greenShade, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Encrier", deco, desk + new Vector3(0.5f, 0.03f, 0.15f), new Vector3(0.07f, 0.05f, 0.07f), _black, false, null, PrimitiveType.Cylinder);
                Box("Plume", deco, desk + new Vector3(0.52f, 0.12f, 0.15f), new Vector3(0.01f, 0.12f, 0.01f), _bedding, false, new Vector3(0f, 0f, 20f));
                Box("Lettres", deco, desk + new Vector3(0.45f, 0.008f, -0.12f), new Vector3(0.22f, 0.012f, 0.16f), _paper, false, new Vector3(0f, -12f, 0f));
                Painting(deco, new Vector3(inner + s * 2.2f, 1.95f, z0 + 9.88f), 180f, 0.7f, 0.5f);
            }

            static void DressArrival4(Transform deco, Transform furniture, Transform lights)
            {
                if (_curtain == null) DressMaterials4();
                // Mur est : console, miroir, appliques ; banc des résidents qui attendent l'ascenseur.
                var console = new Vector3(4.72f, 0f, -2.6f);
                Box("Console", furniture, console + new Vector3(0f, 0.82f, 0f), new Vector3(0.45f, 0.05f, 1.6f), _wood);
                foreach (var dz in new[] { -0.7f, 0.7f })
                    Box("Pied galbé", deco, console + new Vector3(0f, 0.4f, dz), new Vector3(0.05f, 0.4f, 0.05f), _wood, false, null, PrimitiveType.Cylinder);
                Box("Vase", deco, console + new Vector3(-0.02f, 0.97f, 0.3f), new Vector3(0.16f, 0.13f, 0.16f), _glass, false, null, PrimitiveType.Cylinder);
                for (int k = 0; k < 3; k++)
                    Box("Fleur", deco, console + new Vector3(-0.02f + (k - 1) * 0.06f, 1.18f + (k % 2) * 0.05f, 0.3f), Vector3.one * 0.09f, Pick(_flowers), false, null, PrimitiveType.Sphere);
                Box("Plateau à courrier", deco, console + new Vector3(0f, 0.86f, -0.35f), new Vector3(0.3f, 0.02f, 0.4f), _brass, false);
                Box("Lettre", deco, console + new Vector3(0f, 0.875f, -0.35f), new Vector3(0.18f, 0.008f, 0.12f), _paper, false, new Vector3(0f, 10f, 0f));
                Box("Cadre du miroir", deco, new Vector3(4.92f, 1.75f, -2.6f), new Vector3(0.04f, 1.1f, 0.9f), _gold, false);
                Box("Miroir", deco, new Vector3(4.9f, 1.75f, -2.6f), new Vector3(0.02f, 0.98f, 0.78f), _steel, false);
                foreach (var dz in new[] { -3.6f, -1.6f })
                    PackSconce(lights, new Vector3(4.88f, 1.95f, dz), -90f, 2, 0.45f, 3f);
                Bench(furniture, new Vector3(4.45f, 0f, -6.2f), -90f);
                Box("Journal oublié", deco, new Vector3(4.4f, 0.51f, -6.6f), new Vector3(0.3f, 0.01f, 0.4f), _paper, false, new Vector3(0f, 15f, 0f));
                // Plantes dans les angles, tableau des chambres près de l'entrée du couloir.
                Plant(deco, new Vector3(4.3f, 0f, -9.3f), 0.9f);
                Plant(deco, new Vector3(-4.3f, 0f, -0.7f), 0.9f);
                Plant(deco, new Vector3(4.3f, 0f, -0.7f), 0.9f);
                var board = Pivot(deco, "Tableau des chambres", new Vector3(-2.2f, 1.6f, -0.12f), 180f);
                Box("Cadre", board, Vector3.zero, new Vector3(0.8f, 1f, 0.04f), _wood, false);
                Box("Feutrine", board, new Vector3(0f, 0f, 0.015f), new Vector3(0.7f, 0.9f, 0.02f), _black, false);
                Label3D(board, "401 → 408\n409 → 412\nSALON\nREPAS", new Vector3(0f, 0.02f, 0.03f), 0f, 0.008f, new Color(0.85f, 0.8f, 0.7f));
            }
        }
    }
}
