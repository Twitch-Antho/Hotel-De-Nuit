using UnityEngine;
using HotelDeNuit.World;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Embellissement du Level 9, le Balcon (16/12) : grand lustre éteint et loges d'avant-scène dans la salle, dorures
        /// du balcon, affiches de films et potelets du couloir, cabine de projection encombrée, vestiaire. Le couloir
        /// garde toute sa largeur : le chariot y passe.
        /// </summary>
        static partial class Level9Builder
        {
            static readonly Color Gold9 = new(0.9f, 0.75f, 0.4f);

            static void DressBalcony(Transform root)
            {
                var d = Group("Embellissement", root);
                DressAuditorium(Group("Décor de la salle", d));
                LodgeGuest(Group("Loge du guetteur", d));
                DressTiers(Group("Décor du balcon", d));
                DressRing(Group("Décor du couloir", d));
                DressBooth(root);
                DressSideRooms(root);
            }

            static void DressAuditorium(Transform d)
            {
                // Le lustre est au-dessus du faisceau du projecteur (il ne fait pas d'ombre sur l'écran).
                Kit.GreatChandelier(d, new Vector3(0f, Parterre + 14f, 12f), 1.5f, 1.5f, false);
                var rosette = new Vector3(0f, Parterre + 13.98f, 12f);
                foreach (var s in new[] { 3.6f, 2.6f, 1.4f })
                    Box("Rosace", d, rosette + Vector3.down * (4f - s) * 0.02f, new Vector3(s, 0.02f, s), s == 2.6f ? _velvet : _gilt, false, null, PrimitiveType.Cylinder);
                foreach (var side in new[] { -1f, 1f })
                {
                    float x = side * 15.08f, facing = side < 0f ? 90f : -90f;
                    foreach (var z in new[] { 8.6f, 15.2f, 21.8f })
                        Kit.Pilaster(d, new Vector3(x, Parterre, z), facing, 0.7f, 13.6f, _mahogany, _gilt);
                    // Deux étages de loges vides, où l'on croit toujours voir quelqu'un.
                    foreach (var z in new[] { 10.7f, 13.2f, 17.3f, 19.8f })
                        foreach (var y in new[] { 3.2f, 6.6f })
                            Kit.TheatreBox(d, new Vector3(x, Parterre + (z == 17.3f && y > 5f ? GuestBoxY : y), z), facing, 1.9f, 2.4f, _gilt, _velvet);
                    foreach (var z in new[] { -0.75f, 2.5f, 5.75f })
                        Kit.Sconce(d, new Vector3(side * 15.05f, Parterre + 7f, z), facing, 1.8f, _gilt);
                    Box("Frise dorée", d, new Vector3(x, Parterre + 10.6f, 16f), new Vector3(0.16f, 0.35f, 35.5f), _gilt, false);
                    // Le gros cordon et le gland du rideau de scène.
                    Kit.Sag(d, "Cordon doré", new Vector3(side * 6.4f, Parterre + 7.6f, 23.4f), new Vector3(side * 10.6f, Parterre + 4.4f, 23.4f), 0.5f, 0.14f, _gilt, 8);
                    Box("Gland doré", d, new Vector3(side * 10.6f, Parterre + 3.9f, 23.35f), new Vector3(0.34f, 0.5f, 0.34f), _gilt, false, null, PrimitiveType.Capsule);
                }
                // Lambrequin au-dessus de l'écran.
                for (int i = 0; i < 9; i++)
                    Box("Feston du lambrequin", d, new Vector3(-9.6f + i * 2.4f, Parterre + 10.5f, 23.5f), new Vector3(2.6f, 1.5f, 0.3f), _velvet, false, null, PrimitiveType.Sphere);
                for (int i = 0; i < 8; i++)
                    Box("Gland", d, new Vector3(-8.4f + i * 2.4f, Parterre + 10.1f, 23.4f), new Vector3(0.22f, 0.36f, 0.22f), _gilt, false, null, PrimitiveType.Capsule);
            }

            /// <summary>Plus haute que les autres : plus bas, le plafond du couloir la cachait depuis la vitre de la cabine.</summary>
            const float GuestBoxY = 8.5f;

            /// <summary>Image forte : quelqu'un dans une loge vide, visible seulement depuis la vitre de la cabine.</summary>
            static void LodgeGuest(Transform d)
            {
                var r = Pivot(d, "Guetteur de la loge", new Vector3(-15.08f, Parterre + GuestBoxY, 17.3f), 90f);
                var body = Pivot(r, "Silhouette", new Vector3(0f, 0f, 0.22f), 0f);
                Box("Buste", body, new Vector3(0f, 0.95f, 0f), new Vector3(0.62f, 0.5f, 0.3f), _blackMat, false, null, PrimitiveType.Capsule);
                Box("Plastron", body, new Vector3(0f, 1.05f, 0.13f), new Vector3(0.16f, 0.36f, 0.08f), Kit.Porcelain, false);
                var head = Pivot(body, "Tête", new Vector3(0f, 1.62f, 0.05f), 35f);
                Box("Cheveux", head, new Vector3(0f, 0.03f, -0.06f), new Vector3(0.34f, 0.42f, 0.32f), _blackMat, false, null, PrimitiveType.Sphere);
                var face = Box("Visage", head, new Vector3(0f, 0f, 0.05f), new Vector3(0.31f, 0.4f, 0.26f), GetMaterial("VisageLoge", new Color(0.9f, 0.93f, 0.95f), 0.3f, new Color(0.82f, 0.88f, 0.94f)), false, null, PrimitiveType.Sphere);
                foreach (var x in new[] { -0.06f, 0.06f }) Box("Œil", head, new Vector3(x, 0.04f, 0.17f), new Vector3(0.06f, 0.08f, 0.04f), _blackMat, false, null, PrimitiveType.Sphere);
                SetStaticRecursively(r, false);
                var watcher = r.gameObject.AddComponent<LodgeWatcher>();
                watcher.body = body.gameObject;
                watcher.head = head;
                watcher.face = face.GetComponent<Renderer>();
                watcher.glow = PointLight(r, "Lueur de la loge", new Vector3(0f, 1.7f, 0.95f), new Color(0.85f, 0.9f, 1f), 5f, 4f, false);
            }

            static void DressTiers(Transform d)
            {
                // Pilastres et tentures sur les murs latéraux, caissons au plafond.
                foreach (var s in new[] { -1f, 1f })
                {
                    float facing = Out(s * Half) + (s < 0f ? -90f : 90f);
                    foreach (var r in new[] { 21f, 24.2f, 27.4f })
                    {
                        float y = r < 21.5f ? 0f : r < 25f ? 1.6f : Deck;
                        Kit.Pilaster(d, P(r, s * (Half - 0.22f), y), facing, 0.5f, Ceiling - y - 0.05f, _mahogany, _gilt);
                    }
                    foreach (var r in new[] { 22.6f, 25.8f }) Kit.Sconce(d, P(r, s * (Half - 0.22f), 4.5f), facing, 1.3f, _gilt);
                }
                foreach (var r in new[] { 22f, 24.4f, 26.8f }) ArcBand(d, "Moulure du plafond", r, r + 0.18f, -Half, Half, Ceiling + 0.02f, 0.12f, _gilt, false);
                for (float a = -24f; a <= 24.1f; a += 6f)
                {
                    var p = Pivot(d, "Caisson du plafond", P(24.2f, a, Ceiling - 0.02f), Out(a));
                    Box("Caisson", p, Vector3.zero, new Vector3(0.18f, 0.12f, 8f), _gilt, false);
                }
                // Cartouches et guirlandes de plâtre doré sur la face du garde-corps, et à l'intérieur une barre de laiton.
                for (float a = -24f; a <= 24.1f; a += 6f)
                {
                    var p = Pivot(d, "Cartouche du garde-corps", P(Front - 0.3f, a, 0.4f), Out(a) + 180f);
                    Box("Médaillon", p, Vector3.zero, new Vector3(0.6f, 0.06f, 0.6f), _velvet, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Box("Masque", p, new Vector3(0f, 0f, 0.08f), new Vector3(0.28f, 0.36f, 0.16f), _gilt, false, null, PrimitiveType.Sphere);
                    var q = P(Front - 0.36f, a + 0.9f, 0.55f); var e = P(Front - 0.36f, a + 5.1f, 0.55f);
                    if (a < 23f) Kit.Sag(d, "Guirlande dorée", q, e, 0.28f, 0.1f, _gilt, 8);
                }
                ArcBand(d, "Barre de laiton", Front - 0.16f, Front - 0.11f, -Half, Half, 1.16f, 0.045f, _gold, false);
                // Ce que le public a laissé : programmes, jumelles, un gant, une rose, un chapeau.
                var rng = new System.Random(1958);
                for (int i = 0; i < 26; i++)
                {
                    int row = rng.Next(8);
                    float a = Mathf.Lerp(-22f, 22f, (float)rng.NextDouble()), y = row * RowRise;
                    var p = Pivot(d, "Programme oublié", P(Front + row * RowDepth + 0.14f, a, y + 0.012f), (float)rng.NextDouble() * 360f);
                    Box("Couverture", p, Vector3.zero, new Vector3(0.15f, 0.006f, 0.21f), _label, false);
                    Box("Bandeau", p, new Vector3(0f, 0.004f, 0.05f), new Vector3(0.12f, 0.002f, 0.05f), _velvet, false);
                }
                foreach (var a in new[] { -11f, 6.4f, 15f })
                {
                    var p = Pivot(d, "Jumelles de théâtre", P(Front - 0.13f, a, 1.1f), Out(a) + 20f);
                    foreach (var x in new[] { -0.035f, 0.035f }) Box("Tube", p, new Vector3(x, 0f, 0f), new Vector3(0.055f, 0.045f, 0.055f), _blackMat, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Box("Pont", p, Vector3.zero, new Vector3(0.05f, 0.015f, 0.03f), _gold, false);
                }
                var hat = P(Front - 0.14f, -3.2f, 1.07f);
                Box("Chapeau oublié", d, hat, new Vector3(0.3f, 0.01f, 0.26f), _blackMat, false, null, PrimitiveType.Cylinder);
                Box("Calotte", d, hat + Vector3.up * 0.07f, new Vector3(0.17f, 0.07f, 0.17f), _blackMat, false, null, PrimitiveType.Cylinder);
                Box("Ruban", d, hat + Vector3.up * 0.025f, new Vector3(0.175f, 0.015f, 0.175f), _velvet, false, null, PrimitiveType.Cylinder);
                // Petites veilleuses dorées au pied des allées, une marche sur deux.
                float aisle = (5f * 0.55f + 0.6f) / (Front + 0.5f) * Mathf.Rad2Deg;
                foreach (var s in new[] { -1f, 1f })
                    for (int i = 0; i < 8; i += 2)
                        Box("Veilleuse de marche", d, P(Front + i * RowDepth - 0.03f, s * aisle, i * RowRise - 0.05f), new Vector3(0.16f, 0.035f, 0.035f), Kit.Glow, false, new Vector3(0f, Out(s * aisle), 0f));
            }

            static void DressRing(Transform d)
            {
                var ink = new Color(0.25f, 0.06f, 0.05f);
                var blue = GetMaterial("AfficheBleue", new Color(0.12f, 0.18f, 0.32f), 0.15f);
                var films = new[]
                {
                    ("LA NUIT\nDES VALISES", "1951"), ("MINUIT\nCHEZ VALCOURT", "1953"), ("LE DERNIER\nÉTAGE", "1955"), ("MADAME\nROSALIE", "1952"),
                    ("LE CLIENT\nDU 13", "1956"), ("L'OPÉRATEUR", "1954"), ("CINQ\nDÉMÉNAGEURS", "1950"), ("LA CLÉ\nD'ARGENT", "1949"),
                };
                int n = 0;
                foreach (var a in new[] { -35f, -29f, -23.5f, -12f, 10f, 23.5f, 29f, 35f })
                {
                    var (title, year) = films[n];
                    var mat = n % 3 == 0 ? Kit.Paper : n % 3 == 1 ? blue : _velvet;
                    Kit.Poster(d, P(Back + 0.13f, a, Deck + 1.5f), Out(a), 0.66f, 0.86f, title, "Cinéma Valcourt · " + year, mat, n % 3 == 0 ? ink : Gold9, true);
                    var p = Pivot(d, "Lampe d'affiche", P(Back + 0.16f, a, Deck + 2.04f), Out(a));
                    Kit.Tube(p, "Col de cygne", Vector3.zero, new Vector3(0f, 0.04f, 0.16f), 0.02f, _gold);
                    Box("Réflecteur", p, new Vector3(0f, 0.02f, 0.18f), new Vector3(0.4f, 0.05f, 0.07f), _gold, false);
                    Box("Tube", p, new Vector3(0f, -0.01f, 0.18f), new Vector3(0.34f, 0.012f, 0.04f), n == 4 ? _blackMat : Kit.Glow, false);
                    if (n != 4) PointLight(p, "Lumière d'affiche", new Vector3(0f, -0.12f, 0.45f), new Color(1f, 0.78f, 0.48f), 0.9f, 3.4f, false);
                    n++;
                }
                // Poutres d'acajou au plafond, plinthe et cimaise dorées.
                for (float a = -39f; a <= 39.1f; a += 6f)
                {
                    var p = Pivot(d, "Poutre du couloir", P((Back + Outer) / 2f, a, Deck + CorridorH - 0.02f), Out(a));
                    Box("Poutre", p, Vector3.zero, new Vector3(0.2f, 0.16f, Outer - Back - 0.2f), _mahogany, false);
                }
                // Cendriers sur pied, numéros des portes de velours, pendule.
                foreach (var a in new[] { -20.6f, 20.6f, 2.6f })
                {
                    var at = P(Back + 0.28f, a, Deck);
                    Box("Pied de cendrier", d, at + Vector3.up * 0.015f, new Vector3(0.24f, 0.015f, 0.24f), _gold, false, null, PrimitiveType.Cylinder);
                    Kit.Tube(d, "Mât de cendrier", at, at + Vector3.up * 0.6f, 0.035f, _gold);
                    Box("Coupe", d, at + Vector3.up * 0.62f, new Vector3(0.22f, 0.025f, 0.22f), _gold, false, null, PrimitiveType.Cylinder);
                    Box("Sable", d, at + Vector3.up * 0.647f, new Vector3(0.18f, 0.004f, 0.18f), Kit.Cork, false, null, PrimitiveType.Cylinder);
                }
                foreach (var (a, t) in new[] { (-18f, "I"), (0f, "II"), (18f, "III") })
                {
                    var p = Pivot(d, "Porte de velours " + t, P(Back + 0.14f, a - 2.2f, Deck + 1.75f), Out(a - 2.2f));
                    Box("Plaque ovale", p, Vector3.zero, new Vector3(0.36f, 0.015f, 0.26f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Label3D(p, t, new Vector3(0f, 0f, 0.022f), 0f, 0.016f, ink);
                }
                Kit.Clock(d, P(Back + 0.13f, 14f, Deck + 1.75f), Out(14f), 0.5f);
                Kit.FireBuckets(d, P(Outer - 0.13f, 28.6f, Deck + 1.2f), Out(28.6f) - 180f);
            }

            static void DressBooth(Transform root)
            {
                var cab = root.Find("Couloir et pièces/Cabine de projection");
                if (cab == null) { Debug.LogWarning("Cabine introuvable : décor du Level 9 incomplet."); return; }
                const float F = 1.2f, Top = 3.8f;
                var d = Group("Décor de la cabine", cab);
                // Rayonnage de bobines au-dessus de la malle et du coffre (mur du fond).
                foreach (var y in new[] { F + 1.45f, F + 1.95f })
                {
                    Box("Étagère", d, new Vector3(-1f, y, 3.72f), new Vector3(3f, 0.035f, 0.36f), _mahogany, false);
                    for (int i = 0; i < 6; i++) Kit.FilmCans(d, new Vector3(-2.3f + i * 0.5f, y + 0.02f, 3.7f), 2 + (i * 3 + (int)(y * 10f)) % 5, i + (int)(y * 10f), 0.36f);
                }
                Kit.FilmCans(d, new Vector3(-1.6f, F + 0.3f, 2.4f), 3, 91); Kit.FilmCans(d, new Vector3(-1.9f, F, 1.95f), 5, 92);
                // Bandes de film qui sèchent, accrochées à des pinces.
                Kit.Tube(d, "Fil à film", new Vector3(0.6f, Top - 0.35f, 3.5f), new Vector3(3f, Top - 0.35f, 3.5f), 0.012f, _chrome);
                var film = GetMaterial("KitPellicule", new Color(0.12f, 0.07f, 0.04f), 0.8f);
                for (int i = 0; i < 6; i++)
                    Box("Bande de film", d, new Vector3(0.8f + i * 0.14f, Top - 0.75f - i % 3 * 0.09f, 3.5f), new Vector3(0.036f, 0.8f + i % 3 * 0.18f, 0.003f), film, false, new Vector3(0f, i * 30f, 0f));
                // De la pellicule déroulée par terre.
                var rng = new System.Random(93);
                var last = new Vector3(0.9f, F + 0.02f, 2.4f);
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 0.55f; float r = 0.18f + i * 0.012f;
                    var next = new Vector3(0.9f + Mathf.Cos(a) * r, F + 0.015f + (float)rng.NextDouble() * 0.05f, 2.5f + Mathf.Sin(a) * r);
                    Kit.Tube(d, "Pellicule au sol", last, next, 0.02f, film);
                    last = next;
                }
                // La cheminée de la lampe rejoint le plafond ; les câbles ; les affiches ; la tasse du projectionniste.
                Kit.Tube(d, "Conduit de la lampe", new Vector3(0f, F + 1.35f, 1.5f), new Vector3(0f, Top, 1.5f), 0.16f, _steel9);
                foreach (var y in new[] { F + 1.7f, F + 2.2f }) Box("Collier", d, new Vector3(0f, y, 1.5f), new Vector3(0.2f, 0.015f, 0.2f), _blackMat, false, null, PrimitiveType.Cylinder);
                Kit.Sag(d, "Câble", new Vector3(0.1f, Top - 0.04f, 1.5f), new Vector3(-2.9f, F + 1.95f, 2.9f), 0.06f, 0.025f, _blackMat);
                var box = Pivot(d, "Tableau électrique", new Vector3(-2.98f, F + 1.5f, 2.9f), 90f);
                Box("Ardoise", box, new Vector3(0f, 0f, 0.02f), new Vector3(0.6f, 0.8f, 0.05f), Kit.Iron, false);
                for (int i = 0; i < 6; i++)
                {
                    Box("Porcelaine", box, new Vector3(-0.18f + i % 3 * 0.18f, 0.18f - i / 3 * 0.34f, 0.05f), new Vector3(0.1f, 0.2f, 0.04f), Kit.Porcelain, false);
                    Box("Couteau", box, new Vector3(-0.18f + i % 3 * 0.18f, 0.2f - i / 3 * 0.34f, 0.1f), new Vector3(0.02f, 0.16f, 0.02f), _gold, false, new Vector3(i == 4 ? 50f : 10f, 0f, 0f));
                }
                Kit.Poster(d, new Vector3(-2.98f, F + 1.65f, 0.9f), 90f, 0.7f, 1f, "SILENCE\nCABINE", "Vérifier la lampe.\nToujours.", Kit.Paper, new Color(0.45f, 0.08f, 0.06f), true);
                Kit.Clock(d, new Vector3(2.05f, F + 2f, 3.88f), 180f, 0.34f);
                Kit.Cup(d, new Vector3(1.5f, F + 0.88f, 3.5f));
                var stool = new Vector3(0.95f, F, 1.25f);
                Box("Tabouret", d, stool + Vector3.up * 0.62f, new Vector3(0.32f, 0.03f, 0.32f), _mahogany, false, null, PrimitiveType.Cylinder);
                for (int i = 0; i < 3; i++) Kit.Tube(d, "Pied de tabouret", stool + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.2f, stool + Vector3.up * 0.62f, 0.03f, _mahogany);
            }

            static void DressSideRooms(Transform root)
            {
                var c = root.Find("Couloir et pièces");
                var v = c.Find("Vestiaire du balcon");
                if (v != null)
                {
                    var d = Group("Décor du vestiaire", v);
                    // Le tableau des jetons (sauf un), la clochette, les chapeaux sur leur planche.
                    var tokens = Pivot(d, "Jetons du vestiaire", new Vector3(-1.89f, 1.6f, 1f), 90f);
                    Box("Tableau", tokens, Vector3.zero, new Vector3(1.2f, 0.7f, 0.03f), _mahogany, false);
                    for (int i = 0; i < 21; i++)
                        if (i != 12) Box("Jeton", tokens, new Vector3(-0.5f + i % 7 * 0.166f, 0.2f - i / 7 * 0.2f, 0.03f), new Vector3(0.09f, 0.008f, 0.09f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Box("Clochette", d, new Vector3(-1.66f, 1.08f, 1.3f), new Vector3(0.1f, 0.07f, 0.1f), _gold, false, null, PrimitiveType.Sphere);
                    Box("Planche à chapeaux", d, new Vector3(-0.4f, 2.04f, 2.72f), new Vector3(1.5f, 0.03f, 0.34f), _mahogany, false);
                    foreach (var x in new[] { -0.95f, -0.5f, 0.05f })
                    {
                        Box("Bord", d, new Vector3(x, 2.065f, 2.7f), new Vector3(0.3f, 0.008f, 0.26f), _suit, false, null, PrimitiveType.Cylinder);
                        Box("Calotte", d, new Vector3(x, 2.12f, 2.7f), new Vector3(0.17f, 0.05f, 0.17f), _suit, false, null, PrimitiveType.Cylinder);
                    }
                    Kit.UmbrellaStand(d, new Vector3(0.3f, 0f, 2.7f));
                }
                var arrive = c.Find("Arrivée (passerelle du Level 8)");
                if (arrive != null)
                {
                    var d = Group("Décor de l'arrivée", arrive);
                    foreach (var s in new[] { -1f, 1f }) Kit.Drape(d, new Vector3(s * 0.95f, 0f, 4.33f), 180f, 0.6f, 2.2f, _velvet, 0.12f);
                    Kit.Poster(d, new Vector3(-1.89f, 1.55f, 1.4f), 90f, 0.7f, 0.95f, "CE SOIR\nAU BALCON", "Séance unique", _velvet, Gold9, true);
                    Kit.Poster(d, new Vector3(1.89f, 1.55f, 3f), -90f, 0.7f, 0.95f, "LA DERNIÈRE\nREVUE", "13 novembre 1957", Kit.Paper, new Color(0.35f, 0.06f, 0.05f), true);
                    Kit.RopeCoil(d, new Vector3(1.6f, 0f, 4.1f), 0.22f);
                }
                var exit = c.Find("Sortie (console du camion)");
                if (exit != null)
                {
                    var d = Group("Décor de la sortie", exit);
                    Kit.Poster(d, new Vector3(1.59f, 1.55f, 1.6f), -90f, 0.7f, 0.95f, "MERCI DE\nVOTRE VISITE", "N'oubliez rien.", Kit.Paper, new Color(0.35f, 0.06f, 0.05f), true);
                    Plant(d, new Vector3(-1.35f, 0f, 3.75f), 0.8f);
                }
                var vault = c.Find("Chambre forte des bobines");
                if (vault != null)
                {
                    var d = Group("Décor de la chambre forte", vault);
                    for (int i = 0; i < 7; i++) Kit.FilmCans(d, new Vector3(-1.6f + i * 0.42f, 1.63f, 2.75f), 1 + i * 3 % 5, 95 + i, 0.36f);
                    Kit.FilmCans(d, new Vector3(-1.7f, 0f, 2.6f), 8, 120); Kit.FilmCans(d, new Vector3(-1.25f, 0f, 2.7f), 5, 121);
                }
            }
        }
    }
}
