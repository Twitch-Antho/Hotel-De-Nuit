using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 8, les Ateliers (16/12) : mur d'outils, décors peints et astres suspendus, étagères de
        /// tissus, têtes à perruque, robes pendues aux poutres, marionnettes, cheval de bois. Rien dans les passages.
        /// </summary>
        static partial class Level8Builder
        {
            static readonly Color Gold8 = new(0.85f, 0.7f, 0.35f);

            static void DressWorkshops(Transform f0, Transform f1, Transform f2, Transform root)
            {
                DressCarpentry(Group("Embellissement", f0));
                DressWardrobeRoom(Group("Embellissement", f1));
                DressStore(Group("Embellissement", f2));
                DressWing(Group("Embellissement de l'aile", root));
            }

            static void DressCarpentry(Transform d)
            {
                var ink = new Color(0.2f, 0.1f, 0.06f);
                // --- Le mur d'outils (chaque outil a sa silhouette peinte ; il en manque) ---
                var wall = Pivot(d, "Mur d'outils", new Vector3(-5.2f, 1.75f, 0.13f), 0f);
                Box("Panneau", wall, Vector3.zero, new Vector3(4.2f, 1.5f, 0.05f), _rawWood, false);
                for (int i = 0; i < 12; i++)
                {
                    float x = -1.8f + i % 6 * 0.72f, y = i < 6 ? 0.36f : -0.36f;
                    bool missing = i is 4 or 9;
                    var mat = missing ? _black8 : _iron;
                    float z = missing ? 0.027f : 0.05f, th = missing ? 0.004f : 0.035f;
                    switch (i % 4)
                    {
                        case 0: // scie
                            Box("Lame de scie", wall, new Vector3(x, y, z), new Vector3(0.5f, 0.12f, th * 0.4f), missing ? mat : _steelBlade, false, new Vector3(0f, 0f, 12f));
                            Box("Poignée", wall, new Vector3(x - 0.28f, y - 0.06f, z), new Vector3(0.13f, 0.17f, th), missing ? mat : _wood, false);
                            break;
                        case 1: // marteau
                            Box("Manche", wall, new Vector3(x, y - 0.05f, z), new Vector3(0.04f, 0.4f, th), missing ? mat : _wood, false);
                            Box("Tête", wall, new Vector3(x, y + 0.17f, z), new Vector3(0.2f, 0.07f, th * 1.4f), mat, false);
                            break;
                        case 2: // équerre
                            Box("Équerre", wall, new Vector3(x - 0.1f, y, z), new Vector3(0.05f, 0.45f, th * 0.6f), mat, false);
                            Box("Équerre", wall, new Vector3(x + 0.05f, y - 0.2f, z), new Vector3(0.34f, 0.05f, th * 0.6f), mat, false);
                            break;
                        default: // ciseaux à bois
                            for (int k = 0; k < 4; k++)
                            {
                                Box("Ciseau", wall, new Vector3(x - 0.15f + k * 0.1f, y - 0.1f, z), new Vector3(0.025f + k * 0.006f, 0.22f, th * 0.5f), mat, false);
                                Box("Manche", wall, new Vector3(x - 0.15f + k * 0.1f, y + 0.08f, z), new Vector3(0.035f, 0.13f, th), missing ? mat : _ochre, false);
                            }
                            break;
                    }
                }
                Label3D(wall, "REMETTRE CHAQUE OUTIL À SA PLACE", new Vector3(0f, 0.9f, 0.03f), 0f, 0.011f, Gold8);
                PointLight(d, "Lampe du mur d'outils", new Vector3(-5.2f, 3f, 1.2f), new Color(1f, 0.8f, 0.5f), 1.6f, 4f, false);

                // --- Râtelier à planches (mur est), étagère à peinture ---
                var rack = Pivot(d, "Râtelier à bois", new Vector3(11.88f, 0f, 4.4f), -90f);
                foreach (var x in new[] { -2f, 0f, 2f })
                {
                    Box("Montant", rack, new Vector3(x, 1.4f, 0.05f), new Vector3(0.1f, 2.8f, 0.1f), _iron, false);
                    foreach (var y in new[] { 0.5f, 1.2f, 1.9f, 2.6f }) Box("Bras", rack, new Vector3(x, y, 0.3f), new Vector3(0.06f, 0.06f, 0.55f), _iron, false);
                }
                for (int i = 0; i < 18; i++)
                    Box("Planche", rack, new Vector3(i * 37 % 7 * 0.08f - 0.24f, 0.56f + i / 5 * 0.7f + i % 5 / 3 * 0.06f, 0.16f + i % 3 * 0.16f), new Vector3(4.6f - i % 4 * 0.35f, 0.05f, 0.14f), i % 3 == 0 ? _planks : _rawWood, false);
                ColliderBox("Râtelier (obstacle)", d, new Vector3(11.65f, 1.4f, 4.4f), new Vector3(0.6f, 2.8f, 4.6f));
                var shelf = Pivot(d, "Étagère à peinture", new Vector3(11.88f, 0f, 16f), -90f);
                foreach (var x in new[] { -1.2f, 1.2f }) Box("Montant", shelf, new Vector3(x, 1.05f, 0.17f), new Vector3(0.05f, 2.1f, 0.34f), _rawWood, false);
                for (int f = 0; f < 4; f++)
                {
                    float y = 0.25f + f * 0.55f;
                    Box("Tablette", shelf, new Vector3(0f, y, 0.17f), new Vector3(2.4f, 0.04f, 0.34f), _rawWood, false);
                    for (int i = 0; i < 8; i++)
                    {
                        if ((i * 5 + f * 3) % 7 == 0) continue;
                        float x = -1.02f + i * 0.29f, h = 0.1f + i % 3 * 0.02f;
                        Box("Pot", shelf, new Vector3(x, y + 0.02f + h, 0.17f), new Vector3(0.2f, h, 0.2f), _steel, false, null, PrimitiveType.Cylinder);
                        Box("Coulure de peinture", shelf, new Vector3(x, y + 0.03f + h * 1.5f, 0.17f), new Vector3(0.206f, h * 0.45f, 0.206f), _palette[(i + f * 2) % _palette.Length], false, null, PrimitiveType.Cylinder);
                    }
                }
                ColliderBox("Étagère (obstacle)", d, new Vector3(11.7f, 1f, 16f), new Vector3(0.4f, 2f, 2.5f));
                // Éclaboussures au sol, devant les pots.
                for (int i = 0; i < 14; i++)
                    Box("Éclaboussure", d, new Vector3(10.2f + i * 29 % 11 * 0.1f, 0.004f + i * 0.0003f, 14.6f + i * 17 % 13 * 0.22f), new Vector3(0.12f + i % 4 * 0.08f, 0.002f, 0.1f + i % 3 * 0.07f), _palette[i % _palette.Length], false, new Vector3(0f, i * 40f, 0f), PrimitiveType.Cylinder);

                // --- Les astres et les nuages, pendus aux poutres par des ficelles ---
                void Hang(string name, Vector3 at, Vector3 size, Material mat, PrimitiveType type, float yaw)
                {
                    var r = Pivot(d, name, at, yaw);
                    Box(name, r, Vector3.zero, size, mat, false, type == PrimitiveType.Cylinder ? new Vector3(90f, 0f, 0f) : null, type);
                    foreach (var s in new[] { -0.3f, 0.3f }) Kit.Tube(r, "Ficelle", new Vector3(s * size.x, size.y * 0.3f, 0f), new Vector3(s * size.x, FH - 0.2f - at.y, 0f), 0.012f, Kit.Rope);
                }
                var cloud = GetMaterial("NuageDeCarton", new Color(0.62f, 0.64f, 0.68f), 0.1f);
                Hang("Soleil de carton", new Vector3(-1f, 3.25f, 14.9f), new Vector3(1.1f, 0.02f, 1.1f), _ochre, PrimitiveType.Cylinder, 12f);
                var sun = Pivot(d, "Rayons du soleil", new Vector3(-1f, 3.25f, 14.9f), 12f);
                for (int i = 0; i < 12; i++)
                {
                    float a = i * 30f;
                    Box("Rayon", sun, Quaternion.Euler(0f, 0f, a) * new Vector3(0f, 0.72f, 0f), new Vector3(0.12f, 0.26f, 0.025f), _ochre, false, new Vector3(0f, 0f, a));
                }
                foreach (var (x, y, z, s, yaw) in new[] { (-6.5f, 3.4f, 9f, 1f, 20f), (2.5f, 3.35f, 9.1f, 1.3f, -15f), (5.2f, 3.4f, 20.8f, 1.1f, 8f), (-5.6f, 3.35f, 20.9f, 0.9f, -8f) })
                {
                    var c = Pivot(d, "Nuage de carton", new Vector3(x, y, z), yaw);
                    foreach (var (cx, cy, cs) in new[] { (-0.5f, 0f, 0.6f), (0f, 0.14f, 0.85f), (0.5f, 0.02f, 0.65f) })
                        Box("Nuage", c, new Vector3(cx * s, cy * s, 0f), new Vector3(cs * s, 0.015f, cs * 0.75f * s), cloud, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    foreach (var fx in new[] { -0.45f, 0.45f }) Kit.Tube(c, "Ficelle", new Vector3(fx * s, 0.2f, 0f), new Vector3(fx * s, FH - 0.2f - y, 0f), 0.012f, Kit.Rope);
                }

                // --- Décors de scène rangés le long du mur ouest (au nord de l'escalier) ---
                var house = Pivot(d, "Façade de village (décor)", new Vector3(-11.6f, 0f, 16.6f), 90f);
                var facade = GetMaterial("FacadeDeCarton", new Color(0.66f, 0.55f, 0.38f), 0.1f);
                Box("Façade", house, new Vector3(0f, 1.4f, 0f), new Vector3(2.8f, 2.8f, 0.07f), facade, true, new Vector3(-5f, 0f, 0f));
                foreach (var s in new[] { -1f, 1f }) Box("Toit de carton", house, new Vector3(s * 0.78f, 3.1f, -0.16f), new Vector3(1.9f, 0.14f, 0.09f), Kit.Red, false, new Vector3(0f, 0f, s * -28f));
                foreach (var x in new[] { -0.85f, 0.85f })
                {
                    Box("Fenêtre peinte", house, new Vector3(x, 1.85f, -0.005f), new Vector3(0.6f, 0.7f, 0.07f), _flatSky, false, new Vector3(-5f, 0f, 0f));
                    Box("Croisillon", house, new Vector3(x, 1.85f, 0f), new Vector3(0.04f, 0.7f, 0.08f), _rawWood, false, new Vector3(-5f, 0f, 0f));
                    foreach (var s in new[] { -1f, 1f }) Box("Volet", house, new Vector3(x + s * 0.42f, 1.85f, 0.005f), new Vector3(0.22f, 0.74f, 0.07f), _flatForest, false, new Vector3(-5f, 0f, 0f));
                }
                Box("Porte peinte", house, new Vector3(0f, 0.72f, 0.1f), new Vector3(0.7f, 1.4f, 0.06f), _wood, false, new Vector3(-5f, 0f, 0f));
                for (int i = 0; i < 4; i++) // un nid de vagues en bois découpé
                {
                    var wave = Pivot(d, "Vague de décor", new Vector3(-11.65f + i * 0.12f, 0f, 21.3f), 90f);
                    for (int k = 0; k < 5; k++)
                        Box("Vague", wave, new Vector3(-0.9f + k * 0.45f + i % 2 * 0.2f, 0.5f - i * 0.08f, 0f), new Vector3(0.52f, 0.03f, 1f - i * 0.12f), i % 2 == 0 ? _flatSky : cloud, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                }

                // --- Objets d'atelier ---
                Kit.LadderLeaning(d, new Vector3(7.2f, 0f, 0.16f), 0f, 3.4f, _rawWood);
                Kit.FireBuckets(d, new Vector3(-9.88f, 1.2f, 4.6f), 90f);
                Kit.Clock(d, new Vector3(-1.8f, 2.9f, 0.14f), 0f, 0.55f);
                Kit.Poster(d, new Vector3(-9.88f, 1.9f, 9.5f), 90f, 1f, 1.4f, "LA FORÊT\nENCHANTÉE", "Théâtre Valcourt · 1954", Kit.Paper, ink, true);
                Kit.Poster(d, new Vector3(-9.88f, 1.9f, 11.4f), 90f, 1f, 1.4f, "LE BAL\nDES OMBRES", "Théâtre Valcourt · 1955", _velvetRed, Gold8, true);
                foreach (var (x, z) in new[] { (7f, 15.9f), (-9.3f, 22.6f) }) Kit.RopeCoil(d, new Vector3(x, 0f, z));
                foreach (var (x, z, yaw) in new[] { (-4.5f, 6f, 0f), (-3f, 17.5f, 180f), (1.5f, 11f, 90f) })
                {
                    var b = Pivot(d, "Sur l'établi", new Vector3(x, 0.92f, z), yaw);
                    Box("Plan de décor", b, new Vector3(-0.6f, 0.004f, -0.05f), new Vector3(0.7f, 0.004f, 0.5f), Kit.Paper, false, new Vector3(0f, 8f, 0f));
                    for (int i = 0; i < 4; i++) Box("Trait du plan", b, new Vector3(-0.6f, 0.0065f, -0.2f + i * 0.1f), new Vector3(0.5f - i * 0.09f, 0.001f, 0.006f), _flatSky, false, new Vector3(0f, 8f, 0f));
                    Box("Pot de colle", b, new Vector3(0.65f, 0.07f, -0.25f), new Vector3(0.14f, 0.07f, 0.14f), Kit.Enamel, false, null, PrimitiveType.Cylinder);
                    Kit.Tube(b, "Pinceau", new Vector3(0.65f, 0.1f, -0.25f), new Vector3(0.73f, 0.34f, -0.2f), 0.02f, _wood);
                    Kit.Cup(b, new Vector3(0.38f, 0f, 0.28f));
                }
                // Un palan sur sa chaîne, et les fils électriques d'une ampoule à l'autre.
                Kit.Tube(d, "Chaîne du palan", new Vector3(4.6f, FH - 0.3f, 15f), new Vector3(4.6f, 2.7f, 15f), 0.04f, _iron);
                Box("Palan", d, new Vector3(4.6f, FH - 0.5f, 15f), new Vector3(0.3f, 0.36f, 0.22f), _ochre, false);
                Box("Crochet du palan", d, new Vector3(4.6f, 2.62f, 15f), new Vector3(0.16f, 0.22f, 0.07f), _iron, false);
                Kit.Sag(d, "Fil électrique", new Vector3(-4f, FH - 0.3f, 6f), new Vector3(2f, FH - 0.3f, 12f), 0.35f, 0.02f, Kit.Ink);
                Kit.Sag(d, "Fil électrique", new Vector3(2f, FH - 0.3f, 12f), new Vector3(-2f, FH - 0.3f, 19f), 0.35f, 0.02f, Kit.Ink);
                Kit.Stains(d, new Vector3(11.89f, 0f, 14f), new Vector3(11.89f, 0f, 23.5f), -90f, FH - 0.1f, 8, 81);
            }

            static void DressWardrobeRoom(Transform d)
            {
                // --- Étagères de rouleaux de tissu contre le mur est ---
                foreach (var z in new[] { 7.1f, 15.6f })
                {
                    var shelf = Pivot(d, "Étagère à tissus", new Vector3(11.88f, 0f, z), -90f);
                    float w = 2.6f;
                    foreach (var x in new[] { -w / 2f, 0f, w / 2f }) Box("Montant", shelf, new Vector3(x, 1.2f, 0.22f), new Vector3(0.05f, 2.4f, 0.44f), _rawWood, false);
                    for (int f = 0; f < 5; f++)
                    {
                        float y = 0.12f + f * 0.52f;
                        Box("Tablette", shelf, new Vector3(0f, y, 0.22f), new Vector3(w, 0.035f, 0.44f), _rawWood, false);
                        for (int i = 0; i < 10; i++)
                        {
                            if ((i * 7 + f * 4) % 9 == 0) continue;
                            var mat = ((i + f * 3) % 5) switch { 0 => _velvetRed, 1 => _ochre, 2 => _black8, _ => _palette[(i * 2 + f) % _palette.Length] };
                            Box("Rouleau", shelf, new Vector3(-w / 2f + 0.15f + i * 0.253f, y + 0.12f + i % 3 * 0.015f, 0.22f), new Vector3(0.2f, 0.2f, 0.2f), mat, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                        }
                    }
                    ColliderBox("Étagère (obstacle)", d, new Vector3(11.64f, 1.2f, z), new Vector3(0.5f, 2.4f, w + 0.1f));
                }
                // --- Têtes à perruque et chapeaux, sur la cloison de l'escalier ---
                var wigs = Pivot(d, "Étagère des perruques", new Vector3(-7.88f, 0f, 7.2f), 90f);
                foreach (var y in new[] { 1.35f, 1.95f }) Box("Tablette", wigs, new Vector3(0f, y, 0.14f), new Vector3(3.8f, 0.035f, 0.28f), _rawWood, false);
                for (int i = 0; i < 14; i++)
                {
                    float x = -1.7f + i % 7 * 0.56f, y = i < 7 ? 1.37f : 1.97f;
                    if (i == 10) continue;
                    if (i % 3 == 2) // chapeau
                    {
                        Box("Bord du chapeau", wigs, new Vector3(x, y + 0.015f, 0.14f), new Vector3(0.32f, 0.01f, 0.27f), i % 2 == 0 ? _black8 : _velvetRed, false, null, PrimitiveType.Cylinder);
                        Box("Chapeau", wigs, new Vector3(x, y + 0.11f, 0.14f), new Vector3(0.18f, 0.09f, 0.18f), i % 2 == 0 ? _black8 : _velvetRed, false, null, PrimitiveType.Cylinder);
                        Box("Ruban", wigs, new Vector3(x, y + 0.05f, 0.14f), new Vector3(0.186f, 0.018f, 0.186f), _ochre, false, null, PrimitiveType.Cylinder);
                        continue;
                    }
                    Box("Pied de tête", wigs, new Vector3(x, y + 0.04f, 0.14f), new Vector3(0.08f, 0.04f, 0.08f), _rawWood, false, null, PrimitiveType.Cylinder);
                    Box("Tête à perruque", wigs, new Vector3(x, y + 0.2f, 0.14f), new Vector3(0.17f, 0.24f, 0.19f), _canvas, false, null, PrimitiveType.Sphere);
                    var hair = i % 4 == 0 ? _ochre : i % 4 == 1 ? _black8 : Kit.Porcelain;
                    Box("Perruque", wigs, new Vector3(x, y + 0.26f, 0.12f), new Vector3(0.22f, 0.2f, 0.22f), hair, false, null, PrimitiveType.Sphere);
                    foreach (var s in new[] { -0.09f, 0.09f }) Box("Boucle", wigs, new Vector3(x + s, y + 0.15f, 0.12f), new Vector3(0.07f, 0.16f, 0.1f), hair, false, null, PrimitiveType.Sphere);
                }
                Label3D(wigs, "PERRUQUES", new Vector3(0f, 2.5f, 0.02f), 0f, 0.014f, Gold8);
                // --- Croquis de costumes, patrons, pendule ---
                Kit.Board(d, new Vector3(5.6f, 1.95f, 0.13f), 0f, 2.2f, 1f, 821, "LA DERNIÈRE REVUE · CROQUIS");
                Kit.Board(d, new Vector3(-5.6f, 1.95f, 0.13f), 0f, 2.2f, 1f, 822, "MESURES DES ARTISTES");
                Kit.Clock(d, new Vector3(3.2f, 2.6f, 0.14f), 0f, 0.5f);
                var patterns = Pivot(d, "Patrons pendus", new Vector3(-7.88f, 0f, 11.4f), 90f);
                Kit.Tube(patterns, "Tringle", new Vector3(-1.2f, 2.3f, 0.1f), new Vector3(1.2f, 2.3f, 0.1f), 0.03f, _iron);
                for (int i = 0; i < 6; i++)
                    Box("Patron de papier", patterns, new Vector3(-1f + i * 0.4f, 1.65f + i % 2 * 0.1f, 0.1f + i % 2 * 0.03f), new Vector3(0.34f, 1.1f - i % 3 * 0.15f, 0.006f), Kit.Paper, false, new Vector3(0f, i * 5f - 12f, 0f));

                // --- La table de coupe ---
                var table = Pivot(d, "Table de coupe", new Vector3(9.2f, 0f, 7.3f), 0f);
                Box("Plateau", table, new Vector3(0f, 0.9f, 0f), new Vector3(2.4f, 0.07f, 1.1f), _rawWood);
                foreach (var x in new[] { -1.05f, 1.05f }) Box("Tréteau", table, new Vector3(x, 0.44f, 0f), new Vector3(0.1f, 0.86f, 0.9f), _rawWood);
                Box("Tissu déroulé", table, new Vector3(-0.1f, 0.94f, 0f), new Vector3(1.7f, 0.008f, 0.8f), _velvetRed, false);
                Box("Pan qui tombe", table, new Vector3(-0.3f, 0.66f, -0.56f), new Vector3(1.1f, 0.56f, 0.012f), _velvetRed, false);
                Box("Rouleau", table, new Vector3(0.85f, 1.02f, 0f), new Vector3(0.18f, 0.5f, 0.18f), _velvetRed, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Mètre ruban", table, new Vector3(-0.4f, 0.95f, 0.15f), new Vector3(0.9f, 0.004f, 0.025f), _tapeYellow, false, new Vector3(0f, 14f, 0f));
                foreach (var s in new[] { -7f, 7f }) Box("Grands ciseaux", table, new Vector3(0.2f, 0.955f, -0.2f), new Vector3(0.36f, 0.008f, 0.03f), _steelBlade, false, new Vector3(0f, 30f + s, 0f));
                Box("Pelote d'épingles", table, new Vector3(-0.85f, 0.98f, 0.35f), new Vector3(0.13f, 0.09f, 0.13f), _pinRed, false, null, PrimitiveType.Sphere);
                for (int i = 0; i < 7; i++) Kit.Tube(table, "Épingle", new Vector3(-0.85f, 0.99f, 0.35f), new Vector3(-0.85f + Mathf.Cos(i) * 0.06f, 1.07f, 0.35f + Mathf.Sin(i) * 0.06f), 0.006f, _steelBlade);
                PointLight(d, "Lampe de coupe", new Vector3(9.2f, 2.4f, 7.3f), new Color(1f, 0.82f, 0.55f), 1.3f, 4f, false);

                // --- Robes et habits pendus aux poutres : on lève les yeux, on croit voir des gens ---
                foreach (var (x, z, m, yaw) in new[] { (-5.8f, 3f, 0, 15f), (-1.2f, 9f, 1, -30f), (4.6f, 9f, 2, 40f), (-4.4f, 15f, 2, 70f), (1.2f, 15f, 0, -10f), (6.4f, 21f, 1, 25f), (-2.2f, 21f, 0, 100f) })
                {
                    var r = Pivot(d, "Costume suspendu", new Vector3(x, 0f, z), yaw);
                    var cloth = m == 0 ? _velvetRed : m == 1 ? _black8 : _ochre;
                    Kit.Tube(r, "Corde", new Vector3(0f, FH - 0.3f, 0f), new Vector3(0f, 3.85f, 0f), 0.015f, Kit.Rope);
                    Box("Cintre", r, new Vector3(0f, 3.82f, 0f), new Vector3(0.5f, 0.03f, 0.03f), _rawWood, false);
                    Box("Corsage", r, new Vector3(0f, 3.62f, 0f), new Vector3(0.42f, 0.42f, 0.2f), cloth, false);
                    foreach (var s in new[] { -1f, 1f }) Box("Manche", r, new Vector3(s * 0.28f, 3.5f, 0f), new Vector3(0.13f, 0.62f, 0.14f), cloth, false, new Vector3(0f, 0f, s * 12f));
                    if (m == 1) // habit noir : deux pans de queue-de-pie et un plastron
                    {
                        foreach (var s in new[] { -0.1f, 0.1f }) Box("Pan", r, new Vector3(s, 3.1f, -0.05f), new Vector3(0.15f, 0.75f, 0.05f), cloth, false, new Vector3(6f, 0f, s * 30f));
                        Box("Plastron", r, new Vector3(0f, 3.66f, 0.104f), new Vector3(0.14f, 0.32f, 0.01f), Kit.Porcelain, false);
                    }
                    else Kit.Skirt(r, new Vector3(0f, 3.42f, 0f), 0.85f, 0.13f, 0.36f, cloth);
                }
                // Boutons, bobines, un fer à repasser sur les tables ; panières à tissus.
                foreach (var (x, z) in new[] { (-7.4f, 3.1f), (7.2f, 1f), (-8.8f, 22.9f) })
                {
                    Box("Panière à tissus", d, new Vector3(x, 0.25f, z), new Vector3(0.6f, 0.25f, 0.6f), _wicker, false, null, PrimitiveType.Cylinder);
                    for (int i = 0; i < 5; i++)
                        Box("Chiffon", d, new Vector3(x + Mathf.Cos(i * 1.3f) * 0.14f, 0.52f + i % 2 * 0.05f, z + Mathf.Sin(i * 1.3f) * 0.14f), new Vector3(0.28f, 0.14f, 0.24f), i % 2 == 0 ? _velvetRed : _palette[i % _palette.Length], false, new Vector3(i * 20f, i * 50f, 0f), PrimitiveType.Sphere);
                }
                Rug(d, new Vector3(0f, 0f, 1.7f), new Vector2(2.2f, 1.8f), _velvetRed);
                // Paravent d'essayage près du miroir.
                for (int i = 0; i < 3; i++)
                {
                    var leaf = Pivot(d, "Paravent", new Vector3(1.45f + i * 0.5f, 0f, 0.5f + i % 2 * 0.22f), i % 2 == 0 ? 28f : -28f);
                    Box("Cadre", leaf, new Vector3(0f, 0.9f, 0f), new Vector3(0.6f, 1.8f, 0.03f), _wood, false);
                    Box("Toile", leaf, new Vector3(0f, 0.95f, 0f), new Vector3(0.5f, 1.6f, 0.04f), _flatForest, false);
                }
                Kit.Stains(d, new Vector3(-7f, 0f, 23.89f), new Vector3(11f, 0f, 23.89f), 180f, FH - 0.1f, 10, 82);
            }

            static void DressStore(Transform d)
            {
                // --- Les marionnettes, pendues aux poutres : elles tournent toutes le dos à l'escalier ---
                int n = 0;
                foreach (var (x, z, yaw) in new[] { (-6.2f, 10.5f, 40f), (-5.4f, 10.5f, 5f), (-4.6f, 10.5f, -25f), (3.4f, 7.5f, 160f), (4.2f, 7.5f, 190f), (6f, 16.5f, 230f), (5.2f, 16.5f, 200f) })
                    Kit.Puppet(d, new Vector3(x, FH - 0.4f, z), 1.25f + n % 3 * 0.18f, yaw, n % 3 == 0 ? _velvetRed : n % 3 == 1 ? _ochre : _flatForest, 830 + n++);
                Kit.BirdCage(d, new Vector3(-2.4f, FH - 0.4f, 13.5f), 0.55f, _gold);
                Kit.BirdCage(d, new Vector3(7.2f, FH - 0.4f, 19.5f), 0.45f, _iron);

                // --- Le mur des masques (à l'est, autour des quatre premiers) ---
                for (int i = 0; i < 12; i++)
                    Kit.Mask(d, new Vector3(11.84f, 1.5f + i % 3 * 0.5f, 18.6f + i / 3 * 0.75f), -90f, i % 4 == 0 ? _gold : i % 4 == 2 ? _pinRed : Kit.Porcelain, i % 2 == 1);

                // --- Cheval de bois de manège, contre le mur est ---
                var horse = Pivot(d, "Cheval de bois", new Vector3(10.6f, 0f, 7.6f), -70f);
                var white = Kit.Porcelain;
                Box("Socle", horse, new Vector3(0f, 0.06f, 0f), new Vector3(0.7f, 0.12f, 1.6f), _wood, true);
                Kit.Tube(horse, "Barre torsadée", new Vector3(0f, 0.1f, 0.05f), new Vector3(0f, 2.4f, 0.05f), 0.06f, _gold);
                Box("Corps", horse, new Vector3(0f, 1.05f, 0f), new Vector3(0.42f, 0.55f, 0.46f), white, false, new Vector3(90f, 0f, 0f), PrimitiveType.Capsule);
                foreach (var (x, z, a) in new[] { (-0.13f, 0.42f, -30f), (0.13f, 0.38f, 20f), (-0.13f, -0.4f, 20f), (0.13f, -0.42f, -22f) })
                {
                    Box("Patte", horse, new Vector3(x, 0.62f, z), new Vector3(0.12f, 0.32f, 0.12f), white, false, new Vector3(a, 0f, 0f), PrimitiveType.Capsule);
                    Box("Sabot", horse, new Vector3(x, 0.36f, z - Mathf.Sin(a * Mathf.Deg2Rad) * 0.3f), new Vector3(0.13f, 0.05f, 0.14f), _black8, false, null, PrimitiveType.Cylinder);
                }
                Box("Encolure", horse, new Vector3(0f, 1.42f, 0.5f), new Vector3(0.24f, 0.36f, 0.28f), white, false, new Vector3(32f, 0f, 0f), PrimitiveType.Capsule);
                Box("Tête", horse, new Vector3(0f, 1.68f, 0.74f), new Vector3(0.18f, 0.25f, 0.2f), white, false, new Vector3(112f, 0f, 0f), PrimitiveType.Capsule);
                for (int i = 0; i < 5; i++) Box("Crinière", horse, new Vector3(0f, 1.78f - i * 0.12f, 0.54f - i * 0.07f), new Vector3(0.1f, 0.18f, 0.18f), _gold, false, null, PrimitiveType.Sphere);
                foreach (var x in new[] { -0.08f, 0.08f }) Box("Œil", horse, new Vector3(x, 1.74f, 0.76f), Vector3.one * 0.04f, _black8, false, null, PrimitiveType.Sphere);
                Box("Selle", horse, new Vector3(0f, 1.27f, -0.05f), new Vector3(0.44f, 0.12f, 0.46f), _velvetRed, false, null, PrimitiveType.Sphere);
                Box("Queue", horse, new Vector3(0f, 1.0f, -0.62f), new Vector3(0.12f, 0.3f, 0.14f), _gold, false, new Vector3(-20f, 0f, 0f), PrimitiveType.Capsule);

                // --- Contre le mur sud : panoplie d'épées, boucliers, colonnes antiques, canon ---
                var arms = Pivot(d, "Panoplie", new Vector3(-3.4f, 1.9f, 0.13f), 0f);
                Box("Écu de bois", arms, Vector3.zero, new Vector3(1.5f, 1.3f, 0.04f), _wood, false);
                for (int i = 0; i < 4; i++)
                {
                    var s = Pivot(arms, "Épée de théâtre", new Vector3(0f, 0f, 0.04f + i * 0.012f), 0f);
                    s.localRotation = Quaternion.Euler(0f, 0f, 30f + i * 40f);
                    Box("Lame", s, new Vector3(0f, 0.15f, 0f), new Vector3(0.045f, 1f, 0.01f), _steelBlade, false);
                    Box("Garde", s, new Vector3(0f, -0.36f, 0f), new Vector3(0.22f, 0.035f, 0.03f), _gold, false);
                    Box("Poignée", s, new Vector3(0f, -0.46f, 0f), new Vector3(0.035f, 0.17f, 0.03f), _velvetRed, false);
                }
                Box("Bouclier", arms, new Vector3(0f, 0f, 0.11f), new Vector3(0.56f, 0.03f, 0.56f), _pinRed, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Umbo", arms, new Vector3(0f, 0f, 0.14f), Vector3.one * 0.16f, _gold, false, null, PrimitiveType.Sphere);
                foreach (var (x, h) in new[] { (1.5f, 2.6f), (2.5f, 1.7f), (3.5f, 2.2f) })
                {
                    var col = Pivot(d, "Colonne de carton", new Vector3(x, 0f, 0.6f), 0f);
                    Box("Fût", col, new Vector3(0f, h / 2f, 0f), new Vector3(0.42f, h / 2f, 0.42f), _flatCastle, true, null, PrimitiveType.Cylinder);
                    foreach (var y in new[] { 0.06f, h - 0.06f }) Box("Tailloir", col, new Vector3(0f, y, 0f), new Vector3(0.6f, 0.12f, 0.6f), _flatCastle, false);
                }
                var gun = Pivot(d, "Canon de théâtre", new Vector3(7.4f, 0f, 1.2f), 20f);
                foreach (var x in new[] { -0.36f, 0.36f })
                {
                    Box("Roue", gun, new Vector3(x, 0.36f, 0f), new Vector3(0.72f, 0.04f, 0.72f), _wood, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Moyeu", gun, new Vector3(x, 0.36f, 0f), new Vector3(0.18f, 0.06f, 0.18f), _iron, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }
                Box("Tube", gun, new Vector3(0f, 0.62f, 0.25f), new Vector3(0.3f, 0.75f, 0.3f), _iron, true, new Vector3(76f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Affût", gun, new Vector3(0f, 0.32f, -0.4f), new Vector3(0.4f, 0.14f, 1.1f), _wood, false, new Vector3(-14f, 0f, 0f));

                // --- Malles et caisses étiquetées au nord-ouest, gramophone, tambour, fausse lune ---
                Kit.Crate(d, new Vector3(-11.2f, 0f, 16.2f), 90f, new Vector3(1.3f, 0.9f, 0.9f), _rawWood, "ACTE II · BAL");
                Kit.Crate(d, new Vector3(-11.25f, 0.9f, 16.1f), 84f, new Vector3(1f, 0.6f, 0.7f), _rawWood, "MASQUES");
                Kit.Crate(d, new Vector3(-11.2f, 0f, 17.9f), 92f, new Vector3(1.2f, 0.8f, 0.9f), _rawWood, "FRAGILE");
                Kit.Crate(d, new Vector3(-9.7f, 0f, 23.3f), 180f, new Vector3(1.3f, 0.8f, 0.8f), _rawWood, "FEUX D'ARTIFICE (FAUX)");
                var gram = Pivot(d, "Gramophone", new Vector3(-9.7f, 0.8f, 23.3f), 200f);
                Box("Coffret", gram, new Vector3(0f, 0.12f, 0f), new Vector3(0.4f, 0.24f, 0.4f), _wood, false);
                Box("Plateau", gram, new Vector3(0f, 0.25f, 0f), new Vector3(0.32f, 0.01f, 0.32f), _black8, false, null, PrimitiveType.Cylinder);
                Kit.Tube(gram, "Bras", new Vector3(0.14f, 0.26f, -0.16f), new Vector3(0.1f, 0.5f, -0.12f), 0.03f, _gold);
                for (int i = 0; i < 7; i++) // le pavillon : des anneaux de plus en plus larges
                    Box("Pavillon", gram, new Vector3(0.1f, 0.5f + i * 0.045f, -0.12f + i * 0.055f), new Vector3(0.06f + i * 0.07f, 0.03f, 0.06f + i * 0.07f), _gold, false, new Vector3(52f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Tambour", d, new Vector3(-11.4f, 0.32f, 22.4f), new Vector3(0.7f, 0.3f, 0.7f), _pinRed, false, null, PrimitiveType.Cylinder);
                foreach (var y in new[] { 0.05f, 0.6f }) Box("Cercle du tambour", d, new Vector3(-11.4f, y, 22.4f), new Vector3(0.74f, 0.03f, 0.74f), _gold, false, null, PrimitiveType.Cylinder);
                Box("Peau du tambour", d, new Vector3(-11.4f, 0.64f, 22.4f), new Vector3(0.68f, 0.012f, 0.68f), _canvas, false, null, PrimitiveType.Cylinder);
                var moon = Pivot(d, "Lune de la revue", new Vector3(7.6f, 1.15f, 23.72f), 180f);
                Box("Lune", moon, Vector3.zero, new Vector3(2.1f, 0.05f, 2.1f), _ochre, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                foreach (var s in new[] { -0.38f, 0.38f }) Box("Œil endormi", moon, new Vector3(s, 0.22f, 0.06f), new Vector3(0.34f, 0.05f, 0.02f), _black8, false, new Vector3(0f, 0f, s * 30f));
                Box("Sourire", moon, new Vector3(0f, -0.42f, 0.06f), new Vector3(0.7f, 0.05f, 0.02f), _pinRed, false);
                foreach (var s in new[] { -1f, 1f }) Box("Coin du sourire", moon, new Vector3(s * 0.4f, -0.36f, 0.06f), new Vector3(0.2f, 0.05f, 0.02f), _pinRed, false, new Vector3(0f, 0f, s * 45f));
                foreach (var s in new[] { -0.6f, 0.6f }) Box("Joue", moon, new Vector3(s, -0.15f, 0.055f), new Vector3(0.32f, 0.012f, 0.32f), _velvetRed, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);

                Kit.Bunting(d, new Vector3(-7.6f, FH - 0.45f, 4.5f), new Vector3(7.6f, FH - 0.45f, 4.5f), 0.5f, 26, _velvetRed, _ochre, _flatSky);
                Kit.Bunting(d, new Vector3(-9f, FH - 0.45f, 19.5f), new Vector3(7f, FH - 0.45f, 19.5f), 0.55f, 26, _ochre, _flatForest, _velvetRed);
                Kit.RopeCoil(d, new Vector3(5.2f, 0f, 23.2f)); Kit.RopeCoil(d, new Vector3(-7.4f, 0f, 0.8f));
                Kit.LadderLeaning(d, new Vector3(-6.2f, 0f, 0.15f), 0f, 3.2f, _rawWood);
                PointLight(d, "Lueur sur les masques", new Vector3(10.6f, 2.8f, 19.8f), new Color(1f, 0.75f, 0.45f), 1.4f, 4f, false);
                PointLight(d, "Lueur sur le manège", new Vector3(9.4f, 3f, 6.6f), new Color(1f, 0.78f, 0.5f), 1.5f, 4.5f, false);
                PointLight(d, "Lueur du coin des caisses", new Vector3(-9.6f, 2.6f, 18f), new Color(1f, 0.78f, 0.5f), 1.2f, 4.5f, false);
            }

            /// <summary>L'aile cachée : quelques détails seulement, elle était déjà meublée.</summary>
            static void DressWing(Transform d)
            {
                // Conseil : carafe et verres vides, papiers laissés en plan, pendule arrêtée, seaux d'incendie.
                Box("Carafe", d, new Vector3(-6.2f, 0.9f, 30.4f), new Vector3(0.12f, 0.1f, 0.12f), _ochre, false, null, PrimitiveType.Cylinder);
                foreach (var (x, z) in new[] { (-7.4f, 30.1f), (-6.6f, 30.75f), (-4.6f, 30.7f), (-7.8f, 30.7f) })
                    Box("Verre", d, new Vector3(x, 0.84f, z), new Vector3(0.07f, 0.04f, 0.07f), Kit.Porcelain, false, null, PrimitiveType.Cylinder);
                Kit.Papers(d, new Vector3(-7.65f, 0.806f, 30.08f), 4, 841); Kit.Papers(d, new Vector3(-4.35f, 0.806f, 30.75f), 6, 842);
                Kit.Clock(d, new Vector3(-10.37f, 2.3f, 29.2f), 90f, 0.45f);
                Kit.Radiator(d, new Vector3(-10.38f, 0f, 29f), 90f, 1.4f);
                foreach (var z in new[] { 25.2f, 28.4f, 31.6f, 34.8f, 38f }) Box("Poutre du couloir", d, new Vector3(0f, H - 0.08f, z), new Vector3(2.8f, 0.16f, 0.2f), _wood, false);
                // Cabinet : casques de mineur sur une étagère, échantillons de roche étiquetés.
                var shelf = Pivot(d, "Étagère aux échantillons", new Vector3(-10.37f, 0f, 37.6f), 90f);
                foreach (var y in new[] { 1.2f, 1.65f }) Box("Tablette", shelf, new Vector3(0f, y, 0.13f), new Vector3(1.6f, 0.03f, 0.26f), _wood, false);
                for (int i = 0; i < 5; i++)
                {
                    Box("Roche", shelf, new Vector3(-0.64f + i * 0.32f, 1.28f, 0.13f), new Vector3(0.15f, 0.13f, 0.14f), i == 3 ? _gold : _marbleDark, false, new Vector3(i * 30f, i * 50f, 10f));
                    Box("Étiquette", shelf, new Vector3(-0.64f + i * 0.32f, 1.2f, 0.265f), new Vector3(0.12f, 0.035f, 0.005f), _paper, false);
                }
                foreach (var x in new[] { -0.5f, 0f, 0.5f })
                {
                    Box("Casque de mineur", shelf, new Vector3(x, 1.72f, 0.13f), new Vector3(0.24f, 0.2f, 0.28f), _black8, false, null, PrimitiveType.Sphere);
                    Box("Bord du casque", shelf, new Vector3(x, 1.69f, 0.14f), new Vector3(0.29f, 0.008f, 0.34f), _black8, false, null, PrimitiveType.Cylinder);
                }
                // Lingerie : table à repasser, savon, pinces.
                var iron = Pivot(d, "Table à repasser", new Vector3(8.1f, 0f, 35.3f), 90f);
                Box("Planche", iron, new Vector3(0f, 0.82f, 0f), new Vector3(1.1f, 0.05f, 0.34f), _linen, false);
                foreach (var s in new[] { -1f, 1f }) Kit.Tube(iron, "Pied croisé", new Vector3(s * 0.4f, 0f, 0f), new Vector3(-s * 0.3f, 0.8f, 0f), 0.035f, _iron);
                Box("Fer en fonte", iron, new Vector3(0.2f, 0.89f, 0f), new Vector3(0.22f, 0.08f, 0.11f), _iron, false);
                Box("Poignée du fer", iron, new Vector3(0.2f, 0.97f, 0f), new Vector3(0.16f, 0.03f, 0.03f), _wood, false);
            }
        }
    }
}
