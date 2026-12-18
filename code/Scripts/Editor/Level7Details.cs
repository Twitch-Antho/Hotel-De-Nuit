using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 7, la Direction (16/12) : radiateurs, pendules arrêtées, panneaux de service, fenêtres
        /// sur la nuit, tableau des chambres, casiers à lettres, tuyaux du pneumatique, cheminée du directeur.
        /// </summary>
        static partial class Level7Builder
        {
            static Material _drape7, _blue7;

            static void DressDirection(Transform root)
            {
                var d = Group("Embellissement", root);
                _drape7 = GetMaterial("RideauDirection", new Color(0.12f, 0.2f, 0.14f), 0.15f);
                _blue7 = GetMaterial("PlaqueEmailBleu", new Color(0.08f, 0.14f, 0.32f), 0.6f);
                DressEntrance(d);
                DressReservations(Group("Décor des réservations", d));
                DressSecretary(Group("Décor du secrétariat", d));
                DressMail(Group("Décor du courrier", d));
                DressArchives(Group("Décor des archives", d));
                DressExchange(Group("Décor du standard", d));
                DressAccounts(Group("Décor de la comptabilité", d));
                DressDirector(Group("Décor du directeur", d));
            }

            static readonly Color Ink7 = new(0.2f, 0.08f, 0.05f), Gold7 = new(0.85f, 0.72f, 0.4f);

            static void DressEntrance(Transform d)
            {
                var hall = Group("Décor du hall", d);
                Kit.Board(hall, new Vector3(-3.9f, 1.7f, 7.87f), 180f, 1.6f, 0.95f, 701, "NOTES DE SERVICE");
                Kit.Poster(hall, new Vector3(3.6f, 1.75f, 7.87f), 180f, 0.8f, 1.1f, "SILENCE\nON TÉLÉPHONE", "La Direction", Kit.Paper, Ink7, true);
                Kit.Clock(hall, new Vector3(-5.87f, 2.35f, 2f), 90f, 0.5f);
                Kit.Radiator(hall, new Vector3(-4.2f, 0f, 0.12f), 0f, 1.5f);
                Kit.Radiator(hall, new Vector3(3.8f, 0f, 0.12f), 0f, 1.5f);
                Kit.CoatStand(hall, new Vector3(-5.4f, 0f, 7.3f), _greyCloth, _black, _registerMat);
                Kit.UmbrellaStand(hall, new Vector3(-4.8f, 0f, 7.55f));
                Painting(hall, new Vector3(5.87f, 1.85f, 5f), -90f, 1.2f, 0.8f);
                Kit.Stains(hall, new Vector3(-5.89f, 0f, 0.5f), new Vector3(-5.89f, 0f, 7.5f), 90f, H - 0.12f, 7, 7);
                // L'aiguille des étages, à côté de l'ascenseur, arrêtée sur le 7.
                var dial = Pivot(hall, "Indicateur d'étage", new Vector3(-2.7f, 2.1f, 0.13f), 0f);
                var flat = new Vector3(90f, 0f, 0f);
                Box("Cadran", dial, Vector3.zero, new Vector3(0.5f, 0.02f, 0.5f), _brass, false, flat, PrimitiveType.Cylinder);
                Box("Émail", dial, new Vector3(0f, 0f, 0.01f), new Vector3(0.42f, 0.02f, 0.42f), Kit.Porcelain, false, flat, PrimitiveType.Cylinder);
                Box("Aiguille", dial, new Vector3(-0.05f, 0.05f, 0.035f), new Vector3(0.016f, 0.2f, 0.004f), Kit.Red, false, new Vector3(0f, 0f, 45f));
                Label3D(dial, "7", new Vector3(0.1f, 0.06f, 0.036f), 0f, 0.012f, Ink7);

                var cor = Group("Décor du couloir", d);
                Rug(cor, new Vector3(0f, 0f, 19f), new Vector2(1.3f, 20f), GetMaterial("TapisCouloirDirection", new Color(0.23f, 0.06f, 0.06f), 0.1f));
                foreach (var z in new[] { 8.4f, 13.5f, 18.5f, 23.5f, 28.5f })
                    Box("Poutre du couloir", cor, new Vector3(0f, H - 0.09f, z), new Vector3(3.8f, 0.18f, 0.22f), _brownWood, false);
                Kit.Clock(cor, new Vector3(1.87f, 2.5f, 28.2f), -90f, 0.45f);
                Kit.Board(cor, new Vector3(1.87f, 1.65f, 28.2f), -90f, 1.2f, 0.75f, 702);
                Kit.FireBuckets(cor, new Vector3(-1.87f, 1.2f, 23.3f), 90f);
                Kit.Poster(cor, new Vector3(1.87f, 1.75f, 23f), -90f, 0.6f, 0.85f, "POINTEZ\nÀ L'HEURE", "Tout retard est noté.", Kit.Paper, Ink7, true);
                foreach (var (x, z) in new[] { (-1.7f, 10f), (1.7f, 13.2f) })
                {
                    Box("Crachoir de laiton", cor, new Vector3(x, 0.09f, z), new Vector3(0.28f, 0.09f, 0.28f), _brass, false, null, PrimitiveType.Cylinder);
                    Box("Col du crachoir", cor, new Vector3(x, 0.2f, z), new Vector3(0.22f, 0.025f, 0.22f), _brass, false, null, PrimitiveType.Cylinder);
                }
            }

            static void DressReservations(Transform d)
            {
                var keys = Pivot(d, "Tableau des chambres", new Vector3(-9f, 1.75f, 15.87f), 180f);
                Box("Fond", keys, Vector3.zero, new Vector3(2.6f, 1.2f, 0.05f), _brownWood, false);
                for (int f = 0; f < 5; f++)
                    for (int c = 0; c < 12; c++)
                    {
                        var at = new Vector3(-1.14f + c * 0.207f, 0.42f - f * 0.21f, 0.03f);
                        Box("Case", keys, at, new Vector3(0.18f, 0.16f, 0.012f), _black, false);
                        if ((c * 7 + f * 5) % 11 == 3) continue; // quelques clés manquent
                        Box("Clé", keys, at + new Vector3(0f, -0.01f, 0.02f), new Vector3(0.022f, 0.09f, 0.008f), _brass, false);
                        Box("Plaque", keys, at + new Vector3(0f, -0.05f, 0.024f), new Vector3(0.05f, 0.05f, 0.008f), Kit.Red, false);
                    }
                Label3D(keys, "CHAMBRES", new Vector3(0f, 0.7f, 0.03f), 0f, 0.012f, Gold7);
                Kit.NightWindow(d, new Vector3(-9f, 1.75f, 8.14f), 0f, 1.3f, 1.3f, _drape7);
                Kit.Radiator(d, new Vector3(-9f, 0f, 8.12f), 0f, 1.2f);
                Kit.Clock(d, new Vector3(-11.87f, 2.3f, 14.4f), 90f);
                Kit.Basket(d, new Vector3(-7.9f, 0f, 12.4f), 71);
                Kit.Books(d, new Vector3(-11.6f, 1.36f, 9f), 5, 72);
                Kit.Cup(d, new Vector3(-6.75f, 0.785f, 11.2f));
                Kit.Papers(d, new Vector3(-7.1f, 0.785f, 13.75f), 9, 73);
                Kit.Inkwell(d, new Vector3(-6.8f, 0.785f, 14.6f));
                Rug(d, new Vector3(-7.2f, 0f, 12.6f), new Vector2(3.4f, 5f), _drape7);
                Kit.CeilingFan(d, new Vector3(-9.2f, H, 12.6f), 25f);
            }

            static void DressSecretary(Transform d)
            {
                Kit.Board(d, new Vector3(-7.4f, 1.75f, 16.13f), 0f, 2f, 0.95f, 703, "À TAPER POUR DEMAIN");
                Painting(d, new Vector3(-8.6f, 1.9f, 21.87f), 180f, 1.1f, 0.8f);
                Kit.Clock(d, new Vector3(-6.4f, 2.3f, 21.87f), 180f);
                Kit.CoatStand(d, new Vector3(-2.7f, 0f, 21.4f), _greyCloth, _registerMat);
                Kit.Basket(d, new Vector3(-5.5f, 0f, 21.5f), 74);
                Kit.Papers(d, new Vector3(-3.98f, 0.76f, 21.2f), 22, 75);
                Kit.Papers(d, new Vector3(-7.4f, 0.785f, 18.15f), 14, 76);
                Kit.Cup(d, new Vector3(-7.25f, 0.785f, 18.9f));
                Kit.Books(d, new Vector3(-11.6f, 1.36f, 20.8f), 4, 77);
                Rug(d, new Vector3(-7.4f, 0f, 18.8f), new Vector2(3.4f, 2.8f), _drape7);
                for (int i = 0; i < 5; i++)
                    Box("Classeur", d, new Vector3(-10f + i * 0.11f, 0.17f, 21.72f), new Vector3(0.08f, 0.33f, 0.28f), i % 2 == 0 ? _registerMat : _greyCloth, false);
            }

            /// <summary>Tuyaux du pneumatique au plafond, casiers à lettres, sacs postaux, balance.</summary>
            static void DressMail(Transform d)
            {
                foreach (var (z, y) in new[] { (10.2f, 0.16f), (13.6f, 0.2f), (16.8f, 0.16f), (20.2f, 0.2f) })
                {
                    Kit.Tube(d, "Tube pneumatique", new Vector3(-19.8f, H - y, z), new Vector3(-12.15f, H - y, z), 0.12f, _brass);
                    for (float x = -18.6f; x < -12.3f; x += 2f) Box("Collier", d, new Vector3(x, H - y + 0.03f, z), new Vector3(0.05f, 0.22f, 0.17f), _black, false);
                }
                foreach (var z in new[] { 11.9f, 18.5f })
                    Kit.Tube(d, "Tube pneumatique", new Vector3(-17.6f, H - 0.33f, z - 1.7f), new Vector3(-17.6f, H - 0.33f, z + 1.7f), 0.12f, _brass);
                var slots = Pivot(d, "Casiers à lettres", new Vector3(-15.6f, 1.55f, 21.88f), 180f);
                Box("Meuble", slots, Vector3.zero, new Vector3(2.8f, 1.3f, 0.16f), _brownWood, false);
                for (int f = 0; f < 5; f++)
                    for (int c = 0; c < 10; c++)
                    {
                        var at = new Vector3(-1.22f + c * 0.271f, 0.5f - f * 0.25f, 0.075f);
                        Box("Case", slots, at, new Vector3(0.24f, 0.21f, 0.02f), _black, false);
                        if ((c * 3 + f * 5) % 4 == 0) continue;
                        Box("Lettre", slots, at + new Vector3(0.01f, -0.04f, 0.02f), new Vector3(0.17f, 0.1f, 0.03f), _paperMat, false, new Vector3(0f, 0f, (c * 13 + f * 7) % 17 - 8f));
                    }
                Label3D(slots, "ÉTAGES 1 À 6", new Vector3(0f, 0.76f, 0.09f), 0f, 0.012f, Gold7);
                var jute = GetMaterial("SacPostal", new Color(0.5f, 0.42f, 0.27f), 0.08f);
                foreach (var (x, z, s) in new[] { (-13f, 20.9f, 0.6f), (-13.5f, 21.3f, 0.5f), (-12.7f, 10.6f, 0.5f), (-16.4f, 8.6f, 0.6f) })
                {
                    Box("Sac postal", d, new Vector3(x, s * 0.55f, z), new Vector3(s, s * 1.15f, s * 0.85f), jute, false, null, PrimitiveType.Sphere);
                    Box("Col du sac", d, new Vector3(x, s * 1.12f, z), new Vector3(s * 0.34f, s * 0.14f, s * 0.34f), jute, false, null, PrimitiveType.Cylinder);
                    Box("Cordon", d, new Vector3(x, s * 1.05f, z), new Vector3(s * 0.38f, 0.015f, s * 0.38f), Kit.Red, false, null, PrimitiveType.Cylinder);
                }
                for (int i = 0; i < 16; i++)
                    Box("Enveloppe", d, new Vector3(-16.45f + i % 4 * 0.3f, 0.906f + i % 3 * 0.004f, 16.5f + i / 4 * 0.24f), new Vector3(0.22f, 0.004f, 0.12f), _paperMat, false, new Vector3(0f, i * 53f % 60f - 30f, 0f));
                Box("Balance postale", d, new Vector3(-15.6f, 0.96f, 12.8f), new Vector3(0.2f, 0.12f, 0.2f), _brass, false);
                Box("Plateau", d, new Vector3(-15.6f, 1.06f, 12.8f), new Vector3(0.26f, 0.01f, 0.26f), _brass, false, null, PrimitiveType.Cylinder);
                Kit.Poster(d, new Vector3(-18.3f, 1.8f, 21.88f), 180f, 0.6f, 0.85f, "NE PAS LIRE\nLE COURRIER", "des clients", Kit.Paper, Ink7, true);
                PointLight(d, "Lueur sur les casiers", new Vector3(-15.6f, 2.5f, 21f), new Color(1f, 0.82f, 0.55f), 0.9f, 3f, false);
            }

            static void DressArchives(Transform d)
            {
                Kit.LadderLeaning(d, new Vector3(-2.14f, 0f, 24.15f), -90f, 2.5f, _brownWood);
                Kit.Books(d, new Vector3(-5.2f, 0.8f, 27.5f), 6, 78);
                Kit.Books(d, new Vector3(-6.9f, 0.8f, 26.85f), 3, 79, 40f);
                foreach (var (x, z, n, s) in new[] { (-19.5f, 22.5f, 9, 80), (-19.3f, 29.5f, 7, 81), (-15.4f, 22.4f, 6, 82), (-6.6f, 22.4f, 8, 83), (-5.2f, 29.6f, 7, 84), (-13.4f, 29.6f, 5, 85) })
                    Kit.Books(d, new Vector3(x, 0f, z), n, s);
                foreach (var (x, n) in new[] { (-16.4f, "1931 – 1939"), (-12.8f, "1940 – 1948"), (-9.2f, "1949 – 1957") })
                {
                    Box("Plaque d'allée", d, new Vector3(x, 2.6f, 29.87f), new Vector3(0.9f, 0.24f, 0.03f), _blue7, false);
                    Label3D(d, n, new Vector3(x, 2.6f, 29.85f), 180f, 0.011f, new Color(0.9f, 0.9f, 0.85f));
                }
                Painting(d, new Vector3(-4.6f, 1.9f, 29.87f), 180f, 0.8f, 0.6f);
                Kit.Stains(d, new Vector3(-19.89f, 0f, 22.5f), new Vector3(-19.89f, 0f, 29.5f), 90f, H - 0.12f, 9, 8);
            }

            /// <summary>30 fils noirs : du panneau du standard vers le plafond et les murs de la pièce (repère du standard).</summary>
            static (Vector3[], Vector3[]) ExchangeWires()
            {
                var rng = new System.Random(1957);
                float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
                var from = new Vector3[30];
                var to = new Vector3[30];
                for (int i = 0; i < from.Length; i++)
                {
                    float x = -1.85f + i * (3.7f / 29f);
                    from[i] = new Vector3(x, R(1.5f, 2.35f), 0.15f);
                    // Un tiers au plafond, le reste vers les deux murs de côté, au-dessus des têtes.
                    to[i] = i % 3 == 0
                        ? new Vector3(x * 1.5f + R(-0.4f, 0.4f), H - 0.02f, R(0.6f, 3.5f))
                        : new Vector3(x < 0f ? -5.82f : 5.82f, R(2.1f, H - 0.15f), R(0.3f, 6f));
                }
                return (from, to);
            }

            static void DressExchange(Transform d)
            {
                var map = Pivot(d, "Plan des lignes", new Vector3(5.6f, 1.75f, 19.87f), 180f);
                Box("Cadre", map, Vector3.zero, new Vector3(2.3f, 1.3f, 0.04f), _brownWood, false);
                Box("Plan", map, new Vector3(0f, 0f, 0.01f), new Vector3(2.15f, 1.15f, 0.04f), _blue7, false);
                var rng = new System.Random(707);
                for (int i = 0; i < 18; i++)
                {
                    var at = new Vector3(-0.95f + i % 6 * 0.38f, 0.38f - i / 6 * 0.38f, 0.035f);
                    Box("Poste", map, at, Vector3.one * 0.05f, i == 13 ? Kit.Red : _brass, false, null, PrimitiveType.Sphere);
                    if (i % 6 < 5) Kit.Tube(map, "Ligne", at, at + new Vector3(0.38f, 0f, 0f), 0.01f, Kit.Porcelain);
                    if (i < 12 && rng.Next(2) == 0) Kit.Tube(map, "Ligne", at, at + new Vector3(0f, -0.38f, 0f), 0.01f, Kit.Porcelain);
                }
                Label3D(map, "RÉSEAU INTÉRIEUR — MINUIT PALACE", new Vector3(0f, 0.75f, 0.03f), 0f, 0.011f, Gold7);
                foreach (var x in new[] { 9.2f, 13.5f })
                {
                    Kit.NightWindow(d, new Vector3(x, 1.75f, 8.14f), 0f, 1.5f, 1.4f, _drape7);
                    Kit.Radiator(d, new Vector3(x, 0f, 8.12f), 0f, 1.3f);
                }
                Kit.Clock(d, new Vector3(11.7f, 2.3f, 19.87f), 180f, 0.5f);
                Kit.Poster(d, new Vector3(17.87f, 1.8f, 18.4f), -90f, 0.7f, 1f, "SOURIEZ,\nÇA S'ENTEND", "Service du standard", Kit.Paper, Ink7, true);
                Kit.Board(d, new Vector3(17.87f, 1.7f, 9.8f), -90f, 1.3f, 0.85f, 704, "TOURS DE GARDE");
                // Le coin des opératrices : banquette, table basse, tasses.
                Sofa(d, new Vector3(11.7f, 0f, 19.2f), 180f);
                Box("Table basse", d, new Vector3(11.7f, 0.36f, 17.9f), new Vector3(1f, 0.04f, 0.5f), _brownWood, false);
                foreach (var x in new[] { -0.42f, 0.42f }) Box("Pied", d, new Vector3(11.7f + x, 0.17f, 17.9f), new Vector3(0.05f, 0.34f, 0.4f), _brownWood, false);
                Kit.Cup(d, new Vector3(11.45f, 0.38f, 17.9f)); Kit.Cup(d, new Vector3(12f, 0.38f, 17.98f));
                Rug(d, new Vector3(11.7f, 0f, 17.6f), new Vector2(2.8f, 2f), _drape7);
                foreach (var z in new[] { 11f, 17f }) Box("Poutre", d, new Vector3(10f, H - 0.09f, z), new Vector3(15.8f, 0.18f, 0.2f), _brownWood, false);
                foreach (var (x, z) in new[] { (17.4f, 10.9f), (17.45f, 17.2f) })
                {
                    Box("Touret de câble", d, new Vector3(x, 0.24f, z), new Vector3(0.3f, 0.16f, 0.3f), _black, false, null, PrimitiveType.Cylinder);
                    foreach (var y in new[] { 0.07f, 0.41f }) Box("Flasque", d, new Vector3(x, y, z), new Vector3(0.46f, 0.02f, 0.46f), _brownWood, false, null, PrimitiveType.Cylinder);
                }
                PointLight(d, "Lueur sur le plan des lignes", new Vector3(5.6f, 2.7f, 18.8f), new Color(1f, 0.82f, 0.55f), 1f, 3.2f, false);
            }

            static void DressAccounts(Transform d)
            {
                foreach (var z in new[] { 22.3f, 25.2f }) Kit.NightWindow(d, new Vector3(17.86f, 1.75f, z), -90f, 1.1f, 1.3f, _drape7);
                Kit.Radiator(d, new Vector3(17.88f, 0f, 23.8f), -90f, 1.2f);
                var chart = Pivot(d, "Courbe des recettes", new Vector3(13.2f, 1.8f, 29.87f), 180f);
                Box("Cadre", chart, Vector3.zero, new Vector3(2.4f, 1.2f, 0.04f), _brownWood, false);
                Box("Feuille", chart, new Vector3(0f, 0f, 0.01f), new Vector3(2.25f, 1.05f, 0.04f), _paperMat, false);
                var ys = new[] { -0.3f, -0.18f, -0.1f, 0.05f, 0.16f, 0.3f, 0.36f, -0.4f };
                for (int i = 0; i < 7; i++)
                    Kit.Tube(chart, "Courbe", new Vector3(0.95f - i * 0.27f, ys[i], 0.035f), new Vector3(0.68f - i * 0.27f, ys[i + 1], 0.035f), 0.02f, Kit.Red);
                for (int i = 0; i < 5; i++) Box("Ligne", chart, new Vector3(0f, -0.4f + i * 0.2f, 0.032f), new Vector3(2.1f, 0.004f, 0.002f), Kit.Ink, false);
                Label3D(chart, "RECETTES 1950 – 1957", new Vector3(0f, 0.68f, 0.03f), 0f, 0.011f, Gold7);
                Kit.Clock(d, new Vector3(6.2f, 2.35f, 29.87f), 180f, 0.45f);
                Kit.Board(d, new Vector3(4.4f, 1.75f, 29.87f), 180f, 1.5f, 0.9f, 705, "FACTURES IMPAYÉES");
                Painting(d, new Vector3(8.5f, 1.9f, 20.13f), 0f, 1.2f, 0.8f);
                foreach (var x in new[] { 6f, 14f })
                {
                    var m = Pivot(d, "Machine à calculer", new Vector3(x + 0.3f, 0.785f, 23.05f), 0f);
                    Box("Corps", m, new Vector3(0f, 0.08f, 0f), new Vector3(0.26f, 0.14f, 0.3f), _bakelite, false, new Vector3(8f, 0f, 0f));
                    for (int i = 0; i < 12; i++)
                        Box("Touche", m, new Vector3(-0.08f + i % 4 * 0.053f, 0.165f - i / 4 * 0.012f, -0.06f + i / 4 * 0.06f), new Vector3(0.03f, 0.02f, 0.03f), Kit.Porcelain, false, null, PrimitiveType.Cylinder);
                    Kit.Tube(m, "Manivelle", new Vector3(0.14f, 0.1f, 0f), new Vector3(0.18f, 0.24f, 0f), 0.02f, _metal);
                    // Le ruban de papier descend du bureau jusqu'au sol.
                    Box("Ruban", m, new Vector3(0f, 0.02f, 0.28f), new Vector3(0.08f, 0.003f, 0.3f), _paperMat, false);
                    Box("Ruban", m, new Vector3(0f, -0.36f, 0.43f), new Vector3(0.08f, 0.76f, 0.003f), _paperMat, false);
                    Kit.Papers(d, new Vector3(x - 0.35f, 0.785f, 22.85f), 16, (int)x);
                    Kit.Basket(d, new Vector3(x + 1.15f, 0f, 22.9f), 90 + (int)x);
                }
                Kit.Inkwell(d, new Vector3(13.7f, 0.785f, 23.15f));
                Kit.Books(d, new Vector3(17.6f, 1.36f, 27f), 4, 93); Kit.Books(d, new Vector3(17.6f, 1.36f, 28.4f), 6, 94);
                foreach (var x in new[] { 8f, 12.5f }) Kit.CeilingFan(d, new Vector3(x, H, 23.4f), x * 9f);
            }

            /// <summary>La cheminée froide, la mappemonde, les fenêtres, le plateau de cognac.</summary>
            static void DressDirector(Transform d)
            {
                var fire = Pivot(d, "Cheminée froide", new Vector3(7.88f, 0f, 35.2f), -90f);
                foreach (var x in new[] { -0.85f, 0.85f }) Box("Jambage", fire, new Vector3(x, 0.55f, 0.16f), new Vector3(0.3f, 1.1f, 0.34f), _marbleDark, false);
                Box("Linteau", fire, new Vector3(0f, 1.02f, 0.16f), new Vector3(2f, 0.24f, 0.36f), _marbleDark, false);
                Box("Tablette", fire, new Vector3(0f, 1.17f, 0.2f), new Vector3(2.3f, 0.07f, 0.46f), _marbleDark, false);
                Box("Foyer", fire, new Vector3(0f, 0.45f, 0.06f), new Vector3(1.42f, 0.9f, 0.1f), _black, false);
                Box("Sole", fire, new Vector3(0f, 0.02f, 0.45f), new Vector3(2f, 0.04f, 0.7f), _marbleDark, false);
                for (int i = 0; i < 5; i++)
                    Kit.Tube(fire, "Bûche", new Vector3(-0.4f + i * 0.04f, 0.12f + i % 2 * 0.09f, 0.16f + i * 0.03f), new Vector3(0.38f - i * 0.05f, 0.12f + i % 2 * 0.1f, 0.24f - i * 0.02f), 0.1f, _brownWood);
                Box("Cendres", fire, new Vector3(0f, 0.05f, 0.24f), new Vector3(1f, 0.03f, 0.3f), _greyCloth, false);
                ColliderBox("Cheminée (obstacle)", d, new Vector3(7.72f, 0.6f, 35.2f), new Vector3(0.36f, 1.2f, 2.1f));
                Kit.Clock(fire, new Vector3(0f, 1.39f, 0.2f), 0f, 0.34f);
                foreach (var x in new[] { -0.85f, 0.85f })
                {
                    Kit.Tube(fire, "Chandelier", new Vector3(x, 1.2f, 0.2f), new Vector3(x, 1.5f, 0.2f), 0.04f, _brass);
                    Kit.Tube(fire, "Bougie éteinte", new Vector3(x, 1.5f, 0.2f), new Vector3(x, 1.68f, 0.2f), 0.03f, Kit.Porcelain);
                }
                Painting(d, new Vector3(7.87f, 2.2f, 35.2f), -90f, 1.4f, 0.75f);
                foreach (var x in new[] { -3.4f, 3.4f })
                {
                    Kit.NightWindow(d, new Vector3(x, 1.75f, 39.86f), 180f, 1.5f, 1.7f, _velvet);
                    Kit.Radiator(d, new Vector3(x, 0f, 39.88f), 180f, 1.4f);
                }
                var globe = Pivot(d, "Mappemonde", new Vector3(-5.4f, 0f, 39f), 0f);
                for (int i = 0; i < 3; i++)
                    Kit.Tube(globe, "Pied", Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.28f, new Vector3(0f, 0.5f, 0f), 0.04f, _brownWood);
                Box("Anneau", globe, new Vector3(0f, 0.82f, 0f), new Vector3(0.62f, 0.015f, 0.62f), _brass, false, null, PrimitiveType.Cylinder);
                Box("Globe", globe, new Vector3(0f, 0.82f, 0f), Vector3.one * 0.54f, _blue7, false, null, PrimitiveType.Sphere);
                for (int i = 0; i < 5; i++)
                {
                    var n = Quaternion.Euler(-20f + i * 17f, i * 74f, 0f) * Vector3.forward;
                    Box("Continent", globe, new Vector3(0f, 0.82f, 0f) + n * 0.145f, Vector3.one * (0.26f + i % 2 * 0.02f), _felt, false, null, PrimitiveType.Sphere);
                }
                Kit.Tube(globe, "Axe", new Vector3(0f, 0.5f, 0f), new Vector3(0f, 1.15f, 0f), 0.02f, _brass);
                Kit.Cup(d, new Vector3(0.45f, 0.81f, 36.2f));
                Kit.Inkwell(d, new Vector3(-0.42f, 0.81f, 36.3f));
                Box("Cendrier", d, new Vector3(0.5f, 0.83f, 36.75f), new Vector3(0.16f, 0.018f, 0.16f), _glass7, false, null, PrimitiveType.Cylinder);
                Kit.Tube(d, "Cigare éteint", new Vector3(0.47f, 0.85f, 36.75f), new Vector3(0.59f, 0.86f, 36.8f), 0.02f, _registerMat);
                Box("Table basse", d, new Vector3(4.5f, 0.38f, 32.6f), new Vector3(1.2f, 0.05f, 0.6f), _brownWood, false);
                foreach (var x in new[] { -0.5f, 0.5f }) Box("Pied", d, new Vector3(4.5f + x, 0.18f, 32.6f), new Vector3(0.06f, 0.36f, 0.5f), _brownWood, false);
                Box("Carafe", d, new Vector3(4.3f, 0.5f, 32.6f), new Vector3(0.12f, 0.1f, 0.12f), _registerMat, false, null, PrimitiveType.Cylinder);
                Box("Bouchon", d, new Vector3(4.3f, 0.64f, 32.6f), Vector3.one * 0.06f, _glass7, false, null, PrimitiveType.Sphere);
                foreach (var x in new[] { 4.55f, 4.75f }) Box("Verre", d, new Vector3(x, 0.45f, 32.62f), new Vector3(0.07f, 0.045f, 0.07f), _glass7, false, null, PrimitiveType.Cylinder);
                Painting(d, new Vector3(4.6f, 1.95f, 30.13f), 0f, 1.5f, 0.9f);
                Painting(d, new Vector3(-4.4f, 1.95f, 30.13f), 0f, 1.1f, 0.9f);
                foreach (var z in new[] { 31.8f, 34f, 36.2f, 38.4f }) Box("Poutre", d, new Vector3(0f, H - 0.1f, z), new Vector3(15.8f, 0.2f, 0.24f), _brownWood, false);
                PointLight(d, "Lueur sur la cheminée", new Vector3(6.6f, 2.3f, 35.2f), new Color(1f, 0.78f, 0.5f), 1.2f, 4f, false);
            }
        }
    }
}
