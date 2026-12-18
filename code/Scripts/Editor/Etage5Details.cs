using UnityEngine;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Embellissement du Jardin d'hiver (14/12), en coordonnées du plan : la bibliothèque botanique (lustres, tapis,
    /// coin lecture, terrariums, planches encadrées, palmiers), la remise (pots empilés, arrosoirs, tuyau, tablier,
    /// caisse de bulbes, terreau renversé) et l'orangerie (lierre sur la pierre, urnes fleuries, salons de jardin,
    /// échelle de cueillette, panier et oranges tombées). Rien ne touche aux cachettes, au tiroir, à la clé ni aux coffres.
    /// </summary>
    public static partial class Etage5Builder
    {
        static void BuildDetails5()
        {
            Zone("Embellissement (14/12)");
            var velvet = Mat("E5_VeloursVert", new Color(0.12f, 0.26f, 0.16f), 0.2f);
            var rug = Mat("E5_TapisBibliotheque", new Color(0.32f, 0.1f, 0.08f), 0.1f);
            var rugBorder = Mat("E5_TapisBordure", new Color(0.62f, 0.45f, 0.2f), 0.1f);
            var paper = Mat("E5_Herbier", new Color(0.86f, 0.8f, 0.64f), 0.1f);
            var canvas = Mat("E5_Tablier", new Color(0.45f, 0.38f, 0.25f), 0.1f);
            var hose = Mat("E5_Tuyau", new Color(0.15f, 0.3f, 0.12f), 0.4f);
            var orange = Mat("E5_Orange", new Color(0.95f, 0.5f, 0.08f), 0.45f);
            var wicker = Mat("E5_Osier", new Color(0.55f, 0.4f, 0.2f), 0.15f);

            Library(velvet, rug, rugBorder, paper);
            Shed(canvas, hose);
            Orangery(orange, wicker);
        }

        static Transform Pivot5(string name, float x, float z, float yaw)
        {
            var g = new GameObject(name).transform;
            g.SetParent(_zone, false);
            g.localPosition = P(x, 0f, z);
            g.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            return g;
        }

        // ------------------------------------------------------------------ Bibliothèque botanique
        static void Library(Material velvet, Material rug, Material rugBorder, Material paper)
        {
            // Lustres à bougies sous les trois lumières (jusqu'ici, la lumière tombait de nulle part).
            foreach (var (x, z) in new[] { (-27f, 62f), (-27f, 72f), (-20f, 70f) })
            {
                Bone(_zone, "Chaîne du lustre", P(x, HL, z), P(x, HL - 0.55f, z), 0.015f, _brass);
                W(_torus, "Couronne du lustre", x, HL - 0.6f, z, new Vector3(0.9f, 0.6f, 0.9f), _brass, new Vector3(90f, 0f, 0f));
                W(_sphere, "Cul-de-lampe", x, HL - 0.68f, z, S(0.14f), _brass);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * 60f * Mathf.Deg2Rad;
                    float cx = x + Mathf.Cos(a) * 0.42f, cz = z + Mathf.Sin(a) * 0.42f;
                    W(_cylinder, "Bougie", cx, HL - 0.52f, cz, new Vector3(0.04f, 0.06f, 0.04f), _cream);
                    W(_sphere, "Flamme", cx, HL - 0.44f, cz, new Vector3(0.03f, 0.05f, 0.03f), _bulb, null, false);
                }
            }

            // Grand tapis entre les deux tables d'herbiers, avec sa bordure.
            B("Bordure du tapis", -28.4f, -19.6f, 0f, 0.012f, 63f, 69.2f, rugBorder, 0f, false);
            B("Tapis", -28.2f, -19.8f, 0f, 0.016f, 63.2f, 69f, rug, 0f, false);

            // Coin lecture : deux fauteuils de velours face à face, guéridon, pile de livres.
            foreach (var (x, yaw) in new[] { (-25.4f, 90f), (-22.6f, -90f) })
            {
                var c = Pivot5("Fauteuil de lecture", x, 66.6f, yaw);
                Local(_cube, "Assise", c, new Vector3(0f, 0.3f, 0f), new Vector3(0.8f, 0.22f, 0.8f), velvet);
                Local(_cube, "Dossier", c, new Vector3(0f, 0.75f, -0.34f), new Vector3(0.8f, 0.75f, 0.14f), velvet);
                Local(_capsule, "Haut du dossier", c, new Vector3(0f, 1.12f, -0.36f), new Vector3(0.16f, 0.4f, 0.16f), velvet, new Vector3(0f, 0f, 90f));
                foreach (var sx in new[] { -0.36f, 0.36f })
                {
                    Local(_cube, "Accoudoir", c, new Vector3(sx, 0.52f, 0f), new Vector3(0.12f, 0.24f, 0.75f), velvet);
                    foreach (var sz in new[] { -0.33f, 0.33f })
                        Local(_cylinder, "Pied", c, new Vector3(sx, 0.1f, sz), new Vector3(0.05f, 0.1f, 0.05f), _woodD);
                }
                Local(_cube, "Coussin", c, new Vector3(0f, 0.45f, 0.04f), new Vector3(0.6f, 0.1f, 0.62f), velvet);
                var box = c.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 0.5f, 0f);
                box.size = new Vector3(0.85f, 1f, 0.85f);
            }
            W(_cylinder, "Guéridon", -24f, 0.6f, 66.6f, new Vector3(0.6f, 0.02f, 0.6f), _woodD).AddComponent<CapsuleCollider>();
            W(_cylinder, "Pied du guéridon", -24f, 0.3f, 66.6f, new Vector3(0.07f, 0.3f, 0.07f), _woodD);
            W(_cylinder, "Tasse", -23.9f, 0.66f, 66.75f, new Vector3(0.08f, 0.04f, 0.08f), _cream);
            W(_cube, "Loupe (manche)", -24.15f, 0.63f, 66.45f, new Vector3(0.03f, 0.02f, 0.14f), _woodD, new Vector3(0f, 30f, 0f));
            W(_torus, "Loupe", -24.2f, 0.63f, 66.32f, new Vector3(0.11f, 0.05f, 0.11f), _brass, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 5; i++)
                W(_cube, "Livres empilés", -19f, 0.06f + i * 0.08f, 64.2f, new Vector3(0.32f - i * 0.02f, 0.07f, 0.24f), i % 2 == 0 ? _woodD : paper, new Vector3(0f, i * 13f, 0f));

            // Terrariums (caisses de Ward) sur pieds, contre le mur sud, avec leurs fougères.
            foreach (var x in new[] { -25.5f, -18.5f })
            {
                B("Pied du terrarium", x - 0.5f, x + 0.5f, 0f, 0.75f, 58.15f, 58.85f, _woodD, 1f);
                B("Socle du terrarium", x - 0.55f, x + 0.55f, 0.75f, 0.8f, 58.1f, 58.9f, _brass, 0f, false);
                B("Vitre du terrarium", x - 0.5f, x + 0.5f, 0.8f, 1.45f, 58.15f, 58.85f, _glass, 0f, false);
                W(_cube, "Toit du terrarium", x, 1.55f, 58.5f, new Vector3(1f, 0.2f, 0.7f), _glass, new Vector3(0f, 0f, 0f), false);
                B("Faîtage", x - 0.52f, x + 0.52f, 1.64f, 1.67f, 58.48f, 58.52f, _brass, 0f, false);
                Cloud(x, 1.05f, 58.5f, 0.38f, 0.22f, 0.25f, 60, 0.11f, true);
            }

            // Planches botaniques encadrées : mur sud et mur est (de part et d'autre de la porte).
            void Plate(float x, float z, bool southWall)
            {
                if (southWall)
                {
                    B("Cadre de planche", x - 0.36f, x + 0.36f, 1.8f, 2.7f, 58f, 58.04f, _gold, 0f, false);
                    B("Planche botanique", x - 0.3f, x + 0.3f, 1.86f, 2.64f, 58.04f, 58.05f, paper, 0f, false);
                    for (int k = 0; k < 7; k++)
                        LeafAt(DarkLeafList, _zone.TransformPoint(P(x + (R() - 0.5f) * 0.35f, 2.05f + R() * 0.45f, 58.07f)), 0.07f, Vector3.forward);
                }
                else
                {
                    B("Cadre de planche", -14.24f, -14.2f, 1.8f, 2.7f, z - 0.36f, z + 0.36f, _gold, 0f, false);
                    B("Planche botanique", -14.25f, -14.24f, 1.86f, 2.64f, z - 0.3f, z + 0.3f, paper, 0f, false);
                    for (int k = 0; k < 7; k++)
                        LeafAt(DarkLeafList, _zone.TransformPoint(P(-14.27f, 2.05f + R() * 0.45f, z + (R() - 0.5f) * 0.35f)), 0.07f, Vector3.right);
                }
            }
            foreach (var x in new[] { -29.5f, -22f, -16f }) Plate(x, 0f, true);
            foreach (var z in new[] { 60.5f, 62.5f, 72f, 74f }) Plate(0f, z, false);

            // Palmiers en pot dans les angles libres.
            foreach (var (x, z) in new[] { (-15.1f, 59f), (-15.2f, 71f) })
            {
                W(_cylinder, "Grand pot", x, 0.35f, z, new Vector3(0.6f, 0.35f, 0.6f), _pot).AddComponent<CapsuleCollider>();
                TubeW("Stipe du palmier", _bark, 0.07f, 0.05f, x, 0.6f, z, x + 0.05f, 1.4f, z, x - 0.05f, 2f, z);
                Cloud(x, 2.15f, z, 0.6f, 0.3f, 0.6f, 90, 0.26f);
            }
        }

        // ------------------------------------------------------------------ Remise du jardinier
        static void Shed(Material canvas, Material hose)
        {
            // Pots de terre empilés au pied des étagères.
            foreach (var (x, z, n) in new[] { (-24.7f, 41.3f, 5), (-24.75f, 42.1f, 3), (-24.6f, 34.4f, 4) })
                for (int i = 0; i < n; i++)
                    W(_cylinder, "Pot empilé", x, 0.11f + i * 0.09f, z, new Vector3(0.3f, 0.11f, 0.3f), _pot);
            W(_cylinder, "Pot cassé", -23.9f, 0.06f, 34.9f, new Vector3(0.28f, 0.06f, 0.28f), _pot, new Vector3(0f, 0f, 70f));
            // Arrosoirs (corps, bec, anse).
            foreach (var (x, z, yaw) in new[] { (-17.6f, 45.3f, 30f), (-15.3f, 33.2f, -60f) })
            {
                var can = Pivot5("Arrosoir", x, z, yaw);
                Local(_cylinder, "Corps", can, new Vector3(0f, 0.2f, 0f), new Vector3(0.28f, 0.2f, 0.28f), _iron);
                Local(_cylinder, "Bec", can, new Vector3(0f, 0.32f, 0.27f), new Vector3(0.04f, 0.2f, 0.04f), _iron, new Vector3(55f, 0f, 0f));
                Local(_cylinder, "Pomme", can, new Vector3(0f, 0.44f, 0.43f), new Vector3(0.08f, 0.02f, 0.08f), _brass, new Vector3(55f, 0f, 0f));
                Local(_torus, "Anse", can, new Vector3(0f, 0.42f, -0.05f), new Vector3(0.22f, 0.22f, 0.22f), _iron, new Vector3(0f, 90f, 0f));
            }
            // Tuyau d'arrosage enroulé au mur sud, tablier et gants accrochés.
            for (int i = 0; i < 4; i++)
                W(_torus, "Tuyau enroulé", -18.8f, 1.35f, 32.1f + i * 0.04f, new Vector3(0.55f - i * 0.03f, 0.55f - i * 0.03f, 0.55f - i * 0.03f), hose);
            W(_cylinder, "Crochet", -24f, 1.85f, 32.1f, new Vector3(0.03f, 0.08f, 0.03f), _iron, new Vector3(90f, 0f, 0f));
            B("Tablier", -24.3f, -23.7f, 0.95f, 1.82f, 32.03f, 32.06f, canvas, 0f, false);
            B("Bavette du tablier", -24.15f, -23.85f, 1.55f, 1.85f, 32.06f, 32.08f, canvas, 0f, false);
            foreach (var dx in new[] { -0.12f, 0.12f })
                W(_cube, "Gant", -23.2f + dx, 1.6f, 32.06f, new Vector3(0.1f, 0.2f, 0.03f), canvas);
            // Caisse de bulbes et sac de terreau renversé.
            B("Caisse de bulbes", -25.05f, -24.35f, 0f, 0.35f, 36.15f, 36.75f, _wood, 1f);
            for (int i = 0; i < 9; i++)
                W(_sphere, "Bulbe", -24.95f + (i % 3) * 0.22f, 0.37f, 36.25f + (i / 3) * 0.2f, new Vector3(0.1f, 0.12f, 0.1f), _sack);
            W(_cube, "Terreau renversé", -23.2f, 0.01f, 45f, new Vector3(1.2f, 0.02f, 0.7f), _soil, new Vector3(0f, 20f, 0f), false);
            for (int i = 0; i < 6; i++)
                W(_cube, "Feuille morte", -16f - R() * 6f, 0.008f, 34f + R() * 10f, new Vector3(0.12f, 0.004f, 0.08f), _leafDark, new Vector3(0f, R() * 360f, 0f), false);
        }

        // ------------------------------------------------------------------ Orangerie
        static void Orangery(Material orange, Material wicker)
        {
            // Lierre qui grimpe sur la pierre, entre les fenêtres.
            // Mur nord (le long de x) : même lierre que Ivy(), tiges comprises.
            void IvyNorth(float x0, float x1, int count)
            {
                var normal = Vector3.back;
                for (int v = 0; v < count; v++)
                {
                    float x = x0 + R() * (x1 - x0), y = 0.1f;
                    var path = new Vector3[7];
                    for (int k = 0; k < 7; k++) { path[k] = P(x, y, 79.95f); y += 4.5f / 6f * (0.6f + R() * 0.6f); x += (R() - 0.5f) * 0.6f; }
                    Tube(_zone, "Tige de lierre", path, 0.012f, 0.006f, _barkL, 14, 5);
                    for (int k = 0; k < 26; k++)
                    {
                        var p = CurvePoint(path, R());
                        var pos = p + normal * 0.03f + new Vector3((R() - 0.5f) * 0.18f, (R() - 0.5f) * 0.1f, 0f);
                        var n = (normal + new Vector3((R() - 0.5f) * 0.6f, (R() - 0.5f) * 0.4f, 0f)).normalized;
                        LeafAt(IvyList, _zone.TransformPoint(pos), 0.1f + R() * 0.07f, n);
                    }
                }
            }
            foreach (var x in new[] { -7.5f, -2.5f, 2.5f, 7.5f }) IvyNorth(x - 0.8f, x + 0.8f, 3);
            foreach (var z in new[] { 61.75f, 67.25f, 72.75f }) Ivy(13.95f, -1f, z - 0.9f, z + 0.9f, 0.1f, 4.6f, 3);
            foreach (var z in new[] { 57f, 62f, 72f, 77f }) Ivy(-13.95f, 1f, z - 0.9f, z + 0.9f, 0.1f, 4.6f, 3);
            // Deux lanternes murales éclairent le mur nord et son lierre.
            foreach (var x in new[] { -7.5f, 7.5f })
            {
                W(_cube, "Lanterne murale", x, 2.9f, 79.8f, new Vector3(0.22f, 0.32f, 0.22f), _bulb, null, false);
                W(_cube, "Potence", x, 3.1f, 79.92f, new Vector3(0.04f, 0.04f, 0.2f), _iron);
                PointLight("Lanterne murale de l'orangerie", x, 2.8f, 79.4f, new Color(1f, 0.7f, 0.4f), 5f, 7f);
            }

            // Urnes de pierre fleuries à l'entrée de l'orangerie.
            foreach (var x in new[] { -2.3f, 2.3f })
            {
                W(_cylinder, "Socle de l'urne", x, 0.2f, 55.2f, new Vector3(0.5f, 0.2f, 0.5f), _stone).AddComponent<CapsuleCollider>();
                W(_sphere, "Urne", x, 0.7f, 55.2f, new Vector3(0.75f, 0.55f, 0.75f), _stone);
                W(_cylinder, "Col de l'urne", x, 0.98f, 55.2f, new Vector3(0.6f, 0.04f, 0.6f), _stone);
                Cloud(x, 1.2f, 55.2f, 0.4f, 0.25f, 0.4f, 70, 0.14f);
                for (int k = 0; k < 7; k++)
                    Flower(x + (R() - 0.5f) * 0.6f, 1.25f, 55.2f + (R() - 0.5f) * 0.6f, 0.15f + R() * 0.2f, 0.8f, k % 3);
            }

            // Salons de jardin en fer forgé entre les bassins et les orangers.
            foreach (var (x, z) in new[] { (-8.8f, 72.3f), (8.8f, 61f) })
            {
                W(_cylinder, "Plateau en fer", x, 0.74f, z, new Vector3(0.7f, 0.015f, 0.7f), _iron);
                W(_cylinder, "Pied de table", x, 0.37f, z, new Vector3(0.05f, 0.37f, 0.05f), _iron).AddComponent<CapsuleCollider>();
                W(_cylinder, "Pied (base)", x, 0.02f, z, new Vector3(0.4f, 0.02f, 0.4f), _iron);
                W(_cylinder, "Tasse", x + 0.12f, 0.79f, z - 0.1f, new Vector3(0.07f, 0.04f, 0.07f), _cream);
                W(_sphere, "Orange", x - 0.15f, 0.8f, z + 0.1f, S(0.09f), orange);
                foreach (var dz in new[] { -0.75f, 0.75f })
                {
                    var c = Pivot5("Chaise en fer", x, z + dz, dz < 0f ? 0f : 180f);
                    Local(_cylinder, "Assise", c, new Vector3(0f, 0.46f, 0f), new Vector3(0.42f, 0.015f, 0.42f), _iron);
                    foreach (var (lx, lz) in new[] { (-0.15f, -0.15f), (0.15f, -0.15f), (-0.15f, 0.15f), (0.15f, 0.15f) })
                        Local(_cylinder, "Pied", c, new Vector3(lx, 0.23f, lz), new Vector3(0.025f, 0.23f, 0.025f), _iron);
                    Local(_torus, "Dossier", c, new Vector3(0f, 0.78f, -0.2f), new Vector3(0.38f, 0.38f, 0.38f), _iron);
                    var box = c.gameObject.AddComponent<BoxCollider>();
                    box.center = new Vector3(0f, 0.45f, 0f);
                    box.size = new Vector3(0.45f, 0.9f, 0.45f);
                }
            }

            // Échelle de cueillette contre un oranger, panier d'oranges, oranges tombées.
            foreach (var dz in new[] { -0.25f, 0.25f })
                Bone(_zone, "Montant d'échelle", P(9.6f, 0f, 67.5f + dz), P(10.5f, 2.6f, 67.5f + dz), 0.03f, _wood);
            for (int i = 1; i < 8; i++)
            {
                float t = i / 8f;
                Bone(_zone, "Barreau", P(9.6f + t * 0.9f, t * 2.6f, 67.25f), P(9.6f + t * 0.9f, t * 2.6f, 67.75f), 0.018f, _wood);
            }
            W(_cylinder, "Panier", 9.5f, 0.18f, 69.4f, new Vector3(0.5f, 0.18f, 0.5f), wicker).AddComponent<CapsuleCollider>();
            W(_torus, "Anse du panier", 9.5f, 0.42f, 69.4f, new Vector3(0.45f, 0.45f, 0.45f), wicker);
            for (int i = 0; i < 10; i++)
                W(_sphere, "Orange cueillie", 9.5f + (R() - 0.5f) * 0.3f, 0.36f + R() * 0.06f, 69.4f + (R() - 0.5f) * 0.3f, S(0.09f), orange);
            foreach (var x in new[] { -11f, 11f })
                for (float z = 58f; z <= 77f; z += 4.75f)
                    for (int k = 0; k < 2; k++)
                        if (R() < 0.6f)
                            W(_sphere, "Orange tombée", x + (x < 0f ? 1f : -1f) * (0.75f + R() * 0.6f), 0.045f, z + (R() - 0.5f) * 1.4f, S(0.09f), orange);
        }
    }
}
