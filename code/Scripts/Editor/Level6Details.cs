using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 6 (15/12) : tuyaux et gaines au plafond, coulures et flaques, matériel d'incendie,
        /// affiches, miroirs, butées de parking, chariot à bagages, coin de l'équipe disparue. Presque tout est sans
        /// collider ou collé aux murs : ni les voitures, ni les monstres, ni le chariot ne sont gênés.
        /// </summary>
        static partial class Level6Builder
        {
            static void DressParking(Transform root)
            {
                var deco = Group("Embellissement", root);
                var pipeRed = GetMaterial("TuyauIncendie", new Color(0.5f, 0.07f, 0.05f), 0.45f);
                var pipeGrey = GetMaterial("TuyauZinc", new Color(0.42f, 0.44f, 0.45f), 0.55f);
                var duct = GetMaterial("GaineAeration", new Color(0.5f, 0.52f, 0.52f), 0.5f);
                var water = GetMaterial("FlaqueParking", new Color(0.03f, 0.035f, 0.04f), 0.96f);
                var stain = GetMaterial("CoulureParking", new Color(0.16f, 0.14f, 0.11f), 0.35f);
                var drum = GetMaterial("BidonHuile", new Color(0.12f, 0.24f, 0.26f), 0.4f);
                var cone = GetMaterial("ConeOrange", new Color(0.85f, 0.28f, 0.06f), 0.3f);
                var paper = GetMaterial("AfficheParking", new Color(0.8f, 0.73f, 0.56f), 0.08f);
                var ink = new Color(0.22f, 0.07f, 0.05f);

                for (int d = 0; d < 3; d++)
                {
                    float y = DeckY(d), x0 = d == 0 ? -23.8f : -19f, x1 = 19f, w = x1 - x0, cx = (x0 + x1) / 2f;
                    var r = Group("Décor du niveau " + (-1 - d), deco);
                    var rng = new System.Random(660 + d);
                    float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

                    // --- Plafond : tuyau d'incendie et ses têtes, deux tuyaux de zinc, une gaine d'aération ---
                    Box("Tuyau d'incendie", r, new Vector3(cx, y + 2.74f, 11.7f), new Vector3(0.11f, w / 2f, 0.11f), pipeRed, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    foreach (var z in new[] { 24.75f, 24.93f })
                        Box("Tuyau de zinc", r, new Vector3(cx, y + 2.78f, z), new Vector3(0.09f, w / 2f, 0.09f), pipeGrey, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Gaine d'aération", r, new Vector3(cx, y + 2.71f, 14.2f), new Vector3(w, 0.3f, 0.55f), duct, false);
                    for (float x = x0 + 1f; x < x1; x += 4f)
                    {
                        Box("Collier", r, new Vector3(x, y + 2.76f, 11.7f), new Vector3(0.05f, 0.26f, 0.15f), _black, false);
                        Box("Tête d'extinction", r, new Vector3(x + 2f, y + 2.64f, 11.7f), new Vector3(0.05f, 0.05f, 0.05f), _steel, false, null, PrimitiveType.Cylinder);
                        Box("Collier", r, new Vector3(x, y + 2.8f, 24.84f), new Vector3(0.05f, 0.18f, 0.34f), _black, false);
                        Box("Joint de gaine", r, new Vector3(x, y + 2.71f, 14.2f), new Vector3(0.05f, 0.34f, 0.59f), _steel, false);
                        Box("Grille de gaine", r, new Vector3(x + 2f, y + 2.555f, 14.2f), new Vector3(0.6f, 0.012f, 0.36f), _black, false);
                    }
                    // Descentes d'eau le long des murs sud et nord.
                    foreach (var (x, z) in new[] { (-16.2f, 0.12f), (14.2f, 0.12f), (-22.2f, 35.88f), (10.9f, 35.88f) })
                    {
                        Box("Descente d'eau", r, new Vector3(x, y + 1.45f, z), new Vector3(0.12f, 1.45f, 0.12f), _rust, false, null, PrimitiveType.Cylinder);
                        foreach (var h in new[] { 0.7f, 2.1f }) Box("Bride", r, new Vector3(x, y + h, z), new Vector3(0.18f, 0.03f, 0.18f), _black, false, null, PrimitiveType.Cylinder);
                        Box("Flaque", r, new Vector3(x + 0.2f, y + 0.004f, z < 18f ? 0.9f : 35.1f), new Vector3(1.5f, 0.003f, 1.1f), water, false, null, PrimitiveType.Cylinder);
                    }

                    // --- Murs : coulures sous le plafond, flaques dans les allées ---
                    for (int i = 0; i < 26; i++)
                    {
                        float h = R(0.5f, 1.9f), across = R(0.04f, 0.16f);
                        bool side = i % 3 == 0;
                        float south = i % 2 == 0 ? 1f : -1f;
                        if (side) Box("Coulure", r, new Vector3(south > 0f ? X0 + 0.004f : X1 - 0.004f, y + Clear - h / 2f, R(1f, 35f)), new Vector3(0.006f, h, across), stain, false);
                        else Box("Coulure", r, new Vector3(R(-23f, 23f), y + Clear - h / 2f, south > 0f ? Z0 + 0.012f : Z1 - 0.012f), new Vector3(across, h, 0.006f), stain, false);
                    }
                    foreach (var (x, z) in new[] { (-15f, 9.2f), (3.5f, 27.2f), (13f, 9.4f), (-6f, 18.2f), (9f, 18.1f) })
                    {
                        Box("Flaque", r, new Vector3(x, y + 0.003f, z), new Vector3(R(1.4f, 2.6f), 0.003f, R(0.9f, 1.5f)), water, false, new Vector3(0f, R(0f, 180f), 0f), PrimitiveType.Cylinder);
                        Box("Flaque", r, new Vector3(x + 0.8f, y + 0.003f, z + 0.3f), new Vector3(R(0.6f, 1.2f), 0.0032f, R(0.5f, 0.8f)), water, false, null, PrimitiveType.Cylinder);
                    }
                    Dressing.Scatter(r, "Gravats", X0 + 1f, X1 - 1f, Z0 + 0.1f, Z0 + 0.7f, y, 26, new Vector3(0.1f, 0.06f, 0.08f), new[] { _concrete, _concreteDark }, 670 + d);
                    Dressing.Scatter(r, "Ticket de parking", X0 + 3f, X1 - 6f, Z0 + 5f, Z1 - 5f, y, 16, new Vector3(0.09f, 0.002f, 0.05f), new[] { paper }, 680 + d);

                    // --- Butées de roues devant les murs ---
                    for (float x = -20f; x <= 18f; x += 4.75f)
                    {
                        Box("Butée", r, new Vector3(x, y + 0.06f, 0.4f), new Vector3(1.7f, 0.12f, 0.16f), _concrete, false);
                        Box("Butée (bande)", r, new Vector3(x, y + 0.06f, 0.4f), new Vector3(0.3f, 0.125f, 0.165f), _yellow, false);
                    }

                    // --- Incendie : extincteur, dévidoir, seau de sable, sur un pilier et sur le mur sud ---
                    foreach (var x in new[] { -8f, 8f })
                    {
                        var at = new Vector3(x - 0.43f, y, 12.6f);
                        Box("Plaque incendie", r, at + new Vector3(0.07f, 1.72f, 0f), new Vector3(0.01f, 0.24f, 0.24f), pipeRed, false);
                        Box("Extincteur", r, at + new Vector3(0f, 1.22f, 0f), new Vector3(0.15f, 0.24f, 0.15f), pipeRed, false, null, PrimitiveType.Cylinder);
                        Box("Col", r, at + new Vector3(0f, 1.49f, 0f), new Vector3(0.06f, 0.05f, 0.06f), _black, false, null, PrimitiveType.Cylinder);
                        Box("Tuyau", r, at + new Vector3(-0.02f, 1.3f, 0.1f), new Vector3(0.025f, 0.16f, 0.025f), _black, false, new Vector3(14f, 0f, 0f), PrimitiveType.Cylinder);
                    }
                    var hose = Pivot(r, "Dévidoir", new Vector3(-4.5f, y, 0.14f), 0f);
                    Box("Coffret", hose, new Vector3(0f, 1.3f, 0f), new Vector3(0.8f, 0.8f, 0.2f), pipeRed, false);
                    Box("Tuyau enroulé", hose, new Vector3(0f, 1.3f, 0.12f), new Vector3(0.6f, 0.03f, 0.6f), paper, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Box("Moyeu", hose, new Vector3(0f, 1.3f, 0.16f), new Vector3(0.16f, 0.03f, 0.16f), _steel, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Label3D(hose, "INCENDIE", new Vector3(0f, 1.8f, 0.03f), 0f, 0.014f, new Color(0.85f, 0.2f, 0.12f));

                    // --- Miroirs de sortie d'allée, en haut des piliers ---
                    foreach (var x in new[] { -16f, 16f })
                    {
                        Box("Cadre du miroir", r, new Vector3(x, y + 2.25f, 23.38f), new Vector3(0.6f, 0.03f, 0.6f), _yellow, false, new Vector3(75f, 0f, 0f), PrimitiveType.Cylinder);
                        Box("Miroir bombé", r, new Vector3(x, y + 2.245f, 23.35f), new Vector3(0.52f, 0.52f, 0.1f), _chromeCar, false, new Vector3(-15f, 0f, 0f), PrimitiveType.Sphere);
                    }

                    // --- Affiches jaunies de 1957 ---
                    string[] texts = d == 0 ? new[] { "GARDEZ\nVOTRE\nTICKET", "ROULEZ\nAU PAS", "LAVAGE\nVIDANGE\n3 FRANCS" }
                        : d == 1 ? new[] { "COUPEZ\nLE MOTEUR", "NE LAISSEZ\nPERSONNE\nÀ BORD", "ROULEZ\nAU PAS" }
                        : new[] { "PERSONNEL\nSEULEMENT", "NE LAISSEZ\nPERSONNE\nÀ BORD", "ÉTEIGNEZ\nVOS PHARES" };
                    for (int i = 0; i < 3; i++)
                    {
                        var poster = Pivot(r, "Affiche", new Vector3(-10f + i * 9f, y + 1.65f, 0.012f), 0f);
                        poster.localRotation = Quaternion.Euler(0f, 0f, R(-4f, 4f));
                        Box("Papier", poster, Vector3.zero, new Vector3(0.62f, 0.86f, 0.006f), paper, false);
                        Box("Cadre imprimé", poster, new Vector3(0f, 0f, 0.004f), new Vector3(0.54f, 0.02f, 0.002f), pipeRed, false);
                        Label3D(poster, texts[i], new Vector3(0f, 0.17f, 0.008f), 0f, 0.011f, ink);
                        Box("Coin déchiré", poster, new Vector3(0.24f, -0.4f, 0.006f), new Vector3(0.2f, 0.14f, 0.004f), stain, false, new Vector3(0f, 0f, 35f));
                    }

                    // --- Angles : fûts, pneus, cônes ---
                    if (d != 1) // l'angle nord-est du niveau -2 a déjà son casier
                        foreach (var (dx, dz) in new[] { (0f, 0f), (-0.75f, 0.12f) })
                        {
                            var at = new Vector3(23.4f + dx, y, 35.4f - dz);
                            Box("Fût", r, at + new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.45f, 0.6f), drum, true, null, PrimitiveType.Cylinder);
                            foreach (var h in new[] { 0.3f, 0.6f, 0.89f }) Box("Cerclage", r, at + new Vector3(0f, h, 0f), new Vector3(0.63f, 0.015f, 0.63f), _rust, false, null, PrimitiveType.Cylinder);
                        }
                    Dressing.TireStack(r, new Vector3(23.4f, y, 0.6f), 3 + d, _tire);
                    foreach (var (x, z) in new[] { (17.9f, 11.2f), (18.6f, 28.9f), (-17.6f, 11f) })
                    {
                        bool fallen = rng.NextDouble() < 0.35;
                        var c = Pivot(r, "Cône", new Vector3(x, y + (fallen ? 0.14f : 0f), z), R(0f, 360f));
                        if (fallen) c.localRotation *= Quaternion.Euler(0f, 0f, 84f);
                        Box("Socle", c, new Vector3(0f, 0.015f, 0f), new Vector3(0.32f, 0.03f, 0.32f), cone, false);
                        for (int k = 0; k < 5; k++)
                            Box("Anneau", c, new Vector3(0f, 0.07f + k * 0.09f, 0f), new Vector3(0.22f - k * 0.038f, 0.046f, 0.22f - k * 0.038f), k == 2 ? _paintLine : cone, false, null, PrimitiveType.Cylinder);
                    }
                }

                DressArrival6(deco, DeckY(0), paper, ink);
                DressWorkshop6(deco, DeckY(1), pipeRed, pipeGrey);
                DressCamp6(deco, DeckY(2));
            }

            /// <summary>Niveau -1 : chariot à bagages de l'hôtel, banc du voiturier, guérite habitée.</summary>
            static void DressArrival6(Transform parent, float y, Material paper, Color ink)
            {
                var t = Pivot(parent, "Chariot à bagages", new Vector3(-23.35f, y, 10.6f), 90f);
                ColliderBox("Chariot à bagages", t, new Vector3(0f, 0.6f, 0f), new Vector3(1.3f, 1.2f, 0.7f));
                Box("Plateau", t, new Vector3(0f, 0.25f, 0f), new Vector3(1.3f, 0.06f, 0.7f), _redCarpet, false);
                Box("Bord doré", t, new Vector3(0f, 0.22f, 0f), new Vector3(1.36f, 0.05f, 0.76f), _gold, false);
                foreach (var x in new[] { -0.6f, 0.6f })
                {
                    foreach (var z in new[] { -0.3f, 0.3f })
                    {
                        Box("Montant", t, new Vector3(x, 1f, z), new Vector3(0.04f, 0.75f, 0.04f), _gold, false, null, PrimitiveType.Cylinder);
                        Box("Roulette", t, new Vector3(x, 0.09f, z), new Vector3(0.16f, 0.03f, 0.16f), _black, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    }
                    Box("Arceau", t, new Vector3(x, 1.75f, 0f), new Vector3(0.04f, 0.3f, 0.04f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                }
                Box("Barre", t, new Vector3(0f, 1.75f, 0f), new Vector3(0.04f, 0.6f, 0.04f), _gold, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Valise", t, new Vector3(-0.2f, 0.42f, 0f), new Vector3(0.75f, 0.26f, 0.48f), _palette[5], false);
                Box("Valise", t, new Vector3(-0.15f, 0.66f, 0.02f), new Vector3(0.6f, 0.2f, 0.4f), _palette[2], false, new Vector3(0f, 8f, 0f));
                Box("Carton à chapeau", t, new Vector3(0.42f, 0.43f, 0f), new Vector3(0.34f, 0.14f, 0.34f), paper, false, null, PrimitiveType.Cylinder);

                Bench(parent, new Vector3(-23.5f, y, 13f), 90f);
                var sign = Pivot(parent, "Panneau du voiturier", new Vector3(-23.97f, y + 1.9f, 13f), 90f);
                Box("Panneau", sign, Vector3.zero, new Vector3(1.5f, 0.42f, 0.03f), _wood, false);
                Label3D(sign, "VOITURIER\nSONNEZ ET ATTENDEZ", new Vector3(0f, 0f, 0.025f), 0f, 0.011f, new Color(0.95f, 0.82f, 0.5f));

                // Guérite : lampe, tasse, horloge arrêtée, calendrier, manteau du gardien.
                Box("Pied de lampe", parent, new Vector3(16.95f, y + 0.95f, 35.05f), new Vector3(0.03f, 0.15f, 0.03f), _brass, false, null, PrimitiveType.Cylinder);
                Box("Abat-jour", parent, new Vector3(16.95f, y + 1.13f, 35f), new Vector3(0.24f, 0.06f, 0.24f), GetMaterial("Abat-jour vert", new Color(0.1f, 0.35f, 0.2f), 0.5f), false, null, PrimitiveType.Cylinder);
                Box("Tasse", parent, new Vector3(16.05f, y + 0.85f, 34.6f), new Vector3(0.08f, 0.045f, 0.08f), paper, false, null, PrimitiveType.Cylinder);
                var wall = Pivot(parent, "Mur de la guérite", new Vector3(16.2f, y, 35.97f), 180f);
                Box("Cadre de l'horloge", wall, new Vector3(0.9f, 2.15f, 0.02f), new Vector3(0.42f, 0.02f, 0.42f), _wood, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Cadran", wall, new Vector3(0.9f, 2.15f, 0.045f), new Vector3(0.36f, 0.005f, 0.36f), paper, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Aiguille", wall, new Vector3(0.9f, 2.21f, 0.055f), new Vector3(0.015f, 0.13f, 0.005f), _black, false);
                Box("Aiguille", wall, new Vector3(0.89f, 2.2f, 0.057f), new Vector3(0.02f, 0.1f, 0.005f), _black, false);
                Box("Calendrier", wall, new Vector3(-0.3f, 1.75f, 0.01f), new Vector3(0.36f, 0.5f, 0.01f), paper, false);
                Label3D(wall, "NOVEMBRE\n1957", new Vector3(-0.3f, 1.88f, 0.02f), 0f, 0.008f, ink);
                Box("Manteau du gardien", wall, new Vector3(-1.5f, 1.35f, 0.12f), new Vector3(0.42f, 0.5f, 0.2f), GetMaterial("CasquetteGardien", new Color(0.1f, 0.12f, 0.2f), 0.3f), false, null, PrimitiveType.Capsule);
            }

            /// <summary>Niveau -2 : l'établi du mécanicien contre le mur ouest, vannes et compteurs du local technique.</summary>
            static void DressWorkshop6(Transform parent, float y, Material red, Material zinc)
            {
                var b = Pivot(parent, "Établi du mécanicien", new Vector3(-23.55f, y, 9.6f), 90f);
                Box("Plateau", b, new Vector3(0f, 0.88f, 0f), new Vector3(2.2f, 0.08f, 0.7f), _wood);
                foreach (var x in new[] { -1f, 1f }) Box("Pied", b, new Vector3(x, 0.42f, 0f), new Vector3(0.1f, 0.84f, 0.6f), _wood, false);
                Box("Étagère basse", b, new Vector3(0f, 0.25f, 0f), new Vector3(2f, 0.04f, 0.6f), _wood, false);
                Box("Étau", b, new Vector3(-0.8f, 1.02f, 0.2f), new Vector3(0.18f, 0.2f, 0.28f), _black, false);
                Box("Caisse à outils", b, new Vector3(0.6f, 1.03f, 0f), new Vector3(0.5f, 0.22f, 0.26f), red, false);
                Box("Poignée", b, new Vector3(0.6f, 1.2f, 0f), new Vector3(0.3f, 0.03f, 0.03f), _steel, false);
                Box("Panneau à outils", b, new Vector3(0f, 1.65f, -0.4f), new Vector3(2f, 0.8f, 0.03f), _wainscot, false);
                for (int i = 0; i < 7; i++)
                {
                    float x = -0.84f + i * 0.28f, len = 0.2f + (i * 3 % 5) * 0.05f;
                    Box("Clé plate", b, new Vector3(x, 1.75f - len / 2f, -0.37f), new Vector3(0.035f, len, 0.012f), _steel, false, new Vector3(0f, 0f, i == 4 ? 14f : 0f));
                    Box("Tête de clé", b, new Vector3(x, 1.78f, -0.37f), new Vector3(0.075f, 0.07f, 0.012f), _steel, false);
                }
                for (int i = 0; i < 4; i++)
                    Box("Bidon", b, new Vector3(-0.7f + i * 0.42f, 0.4f, 0f), new Vector3(0.2f, 0.13f, 0.2f), i % 2 == 0 ? _yellow : red, false, null, PrimitiveType.Cylinder);
                Bulb6(parent, new Vector3(-22.9f, y + 2.35f, 9.6f), 1.3f);

                // Local technique : tuyaux verticaux, volants de vannes, manomètres.
                for (int i = 0; i < 4; i++)
                {
                    float z = 32f + i * 0.5f;
                    var m = i % 2 == 0 ? red : zinc;
                    Box("Conduite", parent, new Vector3(-5.8f, y + 1.45f, z), new Vector3(0.12f, 1.45f, 0.12f), m, false, null, PrimitiveType.Cylinder);
                    Box("Volant de vanne", parent, new Vector3(-5.64f, y + 1.1f + (i % 2) * 0.3f, z), new Vector3(0.26f, 0.015f, 0.26f), _yellow, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Manomètre", parent, new Vector3(-5.7f, y + 1.85f, z), new Vector3(0.15f, 0.02f, 0.15f), _paintLine, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }
            }

            /// <summary>Niveau -3 : ce qu'il reste du campement de l'équipe disparue, près de son camion.</summary>
            static void DressCamp6(Transform parent, float y)
            {
                var c = Pivot(parent, "Campement de l'équipe", new Vector3(1.4f, y, 26.2f), 12f);
                var cloth = GetMaterial("CombinaisonEquipe", new Color(0.18f, 0.22f, 0.3f), 0.2f);
                var wax = GetMaterial("CireBougie", new Color(0.85f, 0.8f, 0.65f), 0.5f);
                foreach (var (x, yaw) in new[] { (-0.6f, 4f), (0.45f, -9f) })
                {
                    Box("Couverture", c, new Vector3(x, 0.025f, 0f), new Vector3(0.75f, 0.05f, 1.8f), cloth, false, new Vector3(0f, yaw, 0f));
                    Box("Oreiller", c, new Vector3(x, 0.09f, 0.75f), new Vector3(0.5f, 0.1f, 0.3f), _dust, false, new Vector3(0f, yaw + 6f, 0f));
                }
                for (int i = 0; i < 5; i++)
                {
                    float h = 0.05f + i % 3 * 0.04f;
                    Box("Bougie éteinte", c, new Vector3(-0.15f + i * 0.11f, h / 2f, -1.15f + i % 2 * 0.12f), new Vector3(0.05f, h / 2f, 0.05f), wax, false, null, PrimitiveType.Cylinder);
                }
                for (int i = 0; i < 4; i++)
                    Box("Boîte de conserve", c, new Vector3(1.05f + i % 2 * 0.14f, i == 3 ? 0.04f : 0.06f, -0.6f + i * 0.17f), new Vector3(0.09f, 0.06f, 0.09f), _steel, false,
                        i == 3 ? new Vector3(90f, 40f, 0f) : Vector3.zero, PrimitiveType.Cylinder);
                Box("Gant", c, new Vector3(-0.05f, 0.02f, -0.65f), new Vector3(0.12f, 0.04f, 0.2f), _yellow, false, new Vector3(0f, 33f, 0f));

                // Les jours comptés à la craie sur le mur nord, derrière leur camion : le dernier paquet n'est pas fini.
                for (int group = 0; group < 7; group++)
                for (int k = 0; k < (group == 6 ? 2 : 5); k++)
                {
                    var at = new Vector3(1.2f + group % 4 * 0.5f, y + 1.75f - group / 4 * 0.45f, 35.985f);
                    if (k == 4) Box("Craie", parent, at + new Vector3(0.12f, 0f, -0.002f), new Vector3(0.4f, 0.018f, 0.004f), _paintLine, false, new Vector3(0f, 0f, 28f));
                    else Box("Craie", parent, at + new Vector3(k * 0.08f, 0f, 0f), new Vector3(0.018f, 0.28f, 0.004f), _paintLine, false, new Vector3(0f, 0f, (k * 7 + group * 5) % 9 - 4f));
                }
                Bulb6(parent, new Vector3(1.6f, y + 2.3f, 34.9f), 1.1f);
            }

            /// <summary>Ampoule nue au bout de son fil : une petite tache de lumière chaude dans le béton.</summary>
            static void Bulb6(Transform parent, Vector3 at, float intensity)
            {
                Box("Fil", parent, at + new Vector3(0f, 0.3f, 0f), new Vector3(0.012f, 0.28f, 0.012f), _black, false, null, PrimitiveType.Cylinder);
                Box("Ampoule", parent, at, Vector3.one * 0.1f, GetMaterial("AmpouleMonteCharge", new Color(1f, 0.85f, 0.6f), 0.9f, new Color(3.5f, 2.4f, 1.2f)), false, null, PrimitiveType.Sphere);
                PointLight(parent, "Lumière de l'ampoule", at - new Vector3(0f, 0.1f, 0f), new Color(1f, 0.76f, 0.48f), intensity, 5.5f, false);
            }
        }
    }
}
