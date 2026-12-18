using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 6 : le parking souterrain de l'hôtel (z + 600), après la fin de la V1. Trois niveaux de béton
        /// (-1, -2, -3) de 48 × 36 m reliés par deux rampes, piliers, places numérotées, néons par zones.
        /// - Niveau -1 : arrivée par l'ascenseur de service de la boutique, guérite du gardien et tableau des clés.
        /// - Niveau -2 : local technique et disjoncteur général des néons.
        /// - Niveau -3 : le camion « Déménagements Nocturnes » de la première équipe (la prison de l'Équipier),
        ///   leur carnet de bord, et le monte-charge de sortie.
        /// 30 voitures de 1957 (boîte à gants, coffre fermé à clé), 11 Passagers, le Gardien, l'Équipier.
        /// </summary>
        static partial class Level6Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 600f);
            const float DeckStep = 3.2f, Clear = 2.9f, Slab = 0.3f;
            const float X0 = -24f, X1 = 24f, Z0 = 0f, Z1 = 36f;
            /// <summary>Rampes : -1 → -2 (est, on descend vers +z), -2 → -3 (ouest, on descend vers -z).</summary>
            static readonly Rect Ramp1 = Rect.MinMaxRect(19.5f, 12f, 24f, 28f);
            static readonly Rect Ramp2 = Rect.MinMaxRect(-24f, 12f, -19.5f, 28f);

            static Material _concrete, _concreteDark, _paintLine, _yellow, _neon, _glass, _chromeCar, _tire, _plate, _dust, _rust, _cardboard6;
            static Material[] _carPaints;

            static float DeckY(int deck) => -DeckStep * deck;
            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            static void CreateMaterials6()
            {
                _concrete = GetMaterial("BetonParking", Color.white, 0.15f);
                DesignTexture(_concrete, "L6_beton_tache", 2f, new Color(0.85f, 0.85f, 0.83f));
                _concreteDark = GetMaterial("BetonParkingSombre", Color.white, 0.1f);
                DesignTexture(_concreteDark, "L6_asphalte_mouille", 4f);
                _paintLine = GetMaterial("MarquageBlanc", new Color(0.78f, 0.78f, 0.72f), 0.2f);
                _yellow = GetMaterial("PeintureJauneParking", new Color(0.85f, 0.65f, 0.08f), 0.3f);
                DesignTexture(_yellow, "L6_pilier_raye", 1f);
                // « Ampoule… » : NeonZone et LampGlow reconnaissent les tubes à ce nom.
                _neon = GetMaterial("AmpouleNeon", new Color(0.85f, 0.95f, 1f), 0.5f, new Color(0.8f, 0.95f, 1f) * 3f);
                _glass = TransparentGlass();
                _chromeCar = GetMaterial("ChromeVoiture", new Color(0.7f, 0.7f, 0.68f), 0.85f);
                _tire = GetMaterial("PneuVoiture", new Color(0.06f, 0.06f, 0.06f), 0.2f);
                _plate = GetMaterial("PlaqueVoiture", new Color(0.08f, 0.08f, 0.1f), 0.3f);
                _dust = GetMaterial("PoussiereVoiture", new Color(0.55f, 0.52f, 0.46f), 0.05f);
                _rust = GetMaterial("RouilleParking", new Color(0.35f, 0.2f, 0.12f), 0.2f);
                DesignTexture(_rust, "L6_tole", 1f);
                _cardboard6 = GetMaterial("CartonParking", new Color(0.55f, 0.4f, 0.25f), 0.1f);
                // Couleurs de 1957, passées par la poussière.
                _carPaints = new[]
                {
                    GetMaterial("Voiture1957Menthe", new Color(0.5f, 0.66f, 0.58f), 0.35f),
                    GetMaterial("Voiture1957Creme", new Color(0.78f, 0.73f, 0.6f), 0.35f),
                    GetMaterial("Voiture1957Rouge", new Color(0.48f, 0.13f, 0.11f), 0.4f),
                    GetMaterial("Voiture1957Ciel", new Color(0.45f, 0.56f, 0.66f), 0.35f),
                    GetMaterial("Voiture1957Noire", new Color(0.08f, 0.08f, 0.09f), 0.5f),
                    GetMaterial("Voiture1957Bordeaux", new Color(0.3f, 0.08f, 0.1f), 0.4f),
                };
            }

            static Material TransparentGlass() => Transparent("VitreVoiture", new Color(0.35f, 0.4f, 0.38f, 0.28f), 0.9f);

            internal static Material Transparent(string name, Color color, float smoothness)
            {
                string path = "Assets/_HotelDeNuit/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            /// <summary>Matériau sans éclairage (noir d'ombre qui reste noir même sous une lampe, voyant qui brille).</summary>
            internal static Material Unlit(string name, Color color)
            {
                string path = "Assets/_HotelDeNuit/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.SetColor("_BaseColor", color);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            internal static Color Hex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out var c) ? c : Color.magenta;

            // ==================================================================
            // Le parking
            // ==================================================================

            public static void Build(LevelLayout level1)
            {
                CreateMaterials6();
                var root = new GameObject("Parking souterrain - Level 6").transform;
                root.position = Origin;
                var structure = Group("Structure", root);
                var ceilings = Group("Plafonds", root);
                var deco = Group("Décoration", root);
                var furniture = Group("Mobilier", root);
                var carsGroup = Group("Voitures", root);
                var doors = Group("Portes", root);
                var emergency = Group("Veilleuses de secours", root);
                var points = new GameObject("LevelLayout - Level 6 (points)").transform;

                // --- Dalles (sol d'un niveau = plafond du niveau du dessous), découpées en dalles de 8 × 12 m ---
                for (int d = 0; d < 3; d++)
                {
                    Rect? hole = d == 0 ? Ramp1 : d == 1 ? Ramp2 : null;
                    foreach (var r in SlabTiles(hole))
                        Box("Dalle niveau " + (-1 - d), structure, new Vector3(r.center.x, DeckY(d) - Slab / 2f, r.center.y), new Vector3(r.width, Slab, r.height), d == 2 ? _concreteDark : _concrete);
                }
                foreach (var r in SlabTiles(null))
                    Box("Plafond du niveau -1", ceilings, new Vector3(r.center.x, Clear + Slab / 2f, r.center.y), new Vector3(r.width, Slab, r.height), _concrete);

                // --- Murs, piliers, marquages, néons, par niveau ---
                var zones = new List<NeonZone>();
                for (int d = 0; d < 3; d++)
                {
                    float y = DeckY(d);
                    var deck = Group("Niveau " + (-1 - d), structure);
                    PerimeterWalls(deck, y);
                    foreach (var x in new[] { -16f, -8f, 0f, 8f, 16f })
                    foreach (var z in new[] { 12.6f, 23.8f })
                    {
                        if (d == 0 && Ramp1.Contains(new Vector2(x, z))) continue;
                        if (d == 1 && Ramp2.Contains(new Vector2(x, z))) continue;
                        Pillar(deck, new Vector3(x, y, z), -1 - d);
                        // Habillage (09/12) : une toile sur un pilier sur deux.
                        if (((int)x / 8 + d) % 2 == 0) Dressing.PillarWeb(deco, new Vector3(x + 0.36f, y + Clear - 0.25f, z + 0.36f), 45f + d * 90f, 0.7f);
                    }
                    // Toiles dans les coins, taches d'huile et poussière au sol.
                    Dressing.CornerWebs(deco, X0 + 0.15f, X1 - 0.15f, Z0 + 0.15f, Z1 - 0.15f, y + Clear - 0.02f, 1f);
                    Dressing.Scatter(deco, "Tache d'huile", X0 + 3f, X1 - 6f, Z0 + 2f, Z1 - 2f, y, 22, new Vector3(0.9f, 0.003f, 0.7f),
                        new[] { GetMaterial("TacheHuile", new Color(0.035f, 0.028f, 0.022f), 0.3f) }, 600 + d, PrimitiveType.Cylinder);
                    Dressing.Scatter(deco, "Papier gras", X0 + 2f, X1 - 6f, Z0 + 1f, Z1 - 1f, y, 10, new Vector3(0.2f, 0.003f, 0.25f), new[] { _cardboard6, _dust }, 610 + d);
                    Label3D(deco, "NIVEAU " + (-1 - d), new Vector3(0f, y + 2.2f, Z0 + 0.17f), 0f, 0.05f, new Color(0.85f, 0.65f, 0.1f));
                    Label3D(deco, "NIVEAU " + (-1 - d), new Vector3(0f, y + 2.2f, Z1 - 0.17f), 180f, 0.05f, new Color(0.85f, 0.65f, 0.1f));
                    // Allées : flèches peintes au sol.
                    foreach (var x in new[] { -12f, 0f, 12f })
                    {
                        Arrow(deco, new Vector3(x, y, 9.3f), d % 2 == 0 ? 90f : -90f);
                        Arrow(deco, new Vector3(x, y, 27f), d % 2 == 0 ? -90f : 90f);
                    }
                    for (int k = 0; k < 3; k++) zones.Add(NeonZoneFor(root, d, k));
                    // Veilleuses de secours (toujours allumées) : on devine le chemin même quand les néons tombent.
                    foreach (var (x, z) in new[] { (-23.7f, 18f), (23.7f, 6f) })
                    {
                        Box("Veilleuse SORTIE", emergency, new Vector3(x, y + 2.3f, z), new Vector3(0.06f, 0.18f, 0.5f), GetMaterial("VeilleuseVerte", new Color(0.1f, 0.6f, 0.25f), 0.5f, new Color(0.1f, 1f, 0.35f) * 2f), false);
                        PointLight(emergency, "Lueur de secours", new Vector3(x + (x < 0 ? 0.6f : -0.6f), y + 2.1f, z), new Color(0.3f, 1f, 0.45f), 0.7f, 7f, false);
                    }
                }

                // --- Rampes ---
                BuildRamps(structure, deco, emergency);

                // --- Niveau -1 : arrivée, guérite, rideau de sortie condamné ---
                BuildArrival(deco, furniture);
                var keys = BuildBooth(deco, furniture, 0f);
                BuildShutter(deco, DeckY(0));

                // --- Niveau -2 : local technique et disjoncteur général ---
                BuildTechnicalRoom(deco, furniture, DeckY(1));

                // --- Niveau -3 : le camion de la première équipe, le monte-charge ---
                BuildCrewTruck(deco, furniture, doors, points, DeckY(2));
                BuildFreightLift(deco, furniture, DeckY(2));

                // --- Cachettes : casiers, armoires à outils ---
                Wardrobe(furniture, "le placard à balais", new Vector3(-23.55f, DeckY(0), 16f), 90f);
                Wardrobe(furniture, "l'armoire à outils", new Vector3(-23.55f, DeckY(1), 6f), 90f);
                Wardrobe(furniture, "le casier de l'équipe", new Vector3(23.55f, DeckY(1), 32f), -90f);
                Wardrobe(furniture, "l'armoire électrique", new Vector3(-12f, DeckY(2), 35.55f), 180f);
                Wardrobe(furniture, "le vestiaire", new Vector3(23.55f, DeckY(2), 6f), -90f);

                // --- Les voitures de 1957 ---
                var cars = new List<ParkedCar>();
                BuildCars(carsGroup, cars);
                // Le tableau du gardien : une clé pour une voiture sur deux.
                FillKeyBoard(keys, cars);

                // --- Bric-à-brac et butin au sol ---
                var loot = new List<Vector3>();
                foreach (var (x, z, d) in new[] { (-20f, 30f, 0), (6f, 9f, 0), (-6f, 28f, 0), (18f, 9f, 0), (-12f, 9f, 1), (2f, 28f, 1), (14f, 30f, 1), (-20f, 33f, 1),
                             (-6f, 9f, 2), (14f, 28f, 2), (-2f, 33f, 2), (3f, 25f, 2) })
                    loot.Add(new Vector3(x, DeckY(d), z));
                foreach (var (x, z, d) in new[] { (-21f, 33f, 0), (21f, 2f, 1), (-21f, 32f, 2) })
                {
                    Box("Carton abandonné", furniture, new Vector3(x, DeckY(d) + 0.25f, z), new Vector3(0.6f, 0.5f, 0.5f), _cardboard6);
                    Box("Pneu", furniture, new Vector3(x + 0.9f, DeckY(d) + 0.1f, z), new Vector3(0.7f, 0.1f, 0.7f), _tire, false, null, PrimitiveType.Cylinder);
                }

                DressParking(root);

                BuildLayout6(level1, root, ceilings, doors, points, zones, cars, loot);
            }

            /// <summary>Dalles de 8 × 12 m (limite de lumières par objet), sans le trou d'une rampe.</summary>
            static IEnumerable<Rect> SlabTiles(Rect? hole)
            {
                for (float x = X0; x < X1 - 0.01f; x += 8f)
                for (float z = Z0; z < Z1 - 0.01f; z += 12f)
                {
                    var tile = Rect.MinMaxRect(x, z, x + 8f, z + 12f);
                    if (!hole.HasValue || !tile.Overlaps(hole.Value)) { yield return tile; continue; }
                    var h = hole.Value;
                    if (h.xMin > tile.xMin) yield return Rect.MinMaxRect(tile.xMin, tile.yMin, h.xMin, tile.yMax);
                    if (h.xMax < tile.xMax) yield return Rect.MinMaxRect(h.xMax, tile.yMin, tile.xMax, tile.yMax);
                    float cx0 = Mathf.Max(tile.xMin, h.xMin), cx1 = Mathf.Min(tile.xMax, h.xMax);
                    if (h.yMin > tile.yMin) yield return Rect.MinMaxRect(cx0, tile.yMin, cx1, h.yMin);
                    if (h.yMax < tile.yMax) yield return Rect.MinMaxRect(cx0, h.yMax, cx1, tile.yMax);
                }
            }

            static void PerimeterWalls(Transform parent, float y)
            {
                const float t = 0.3f;
                float h = Clear, cy = y + Clear / 2f;
                for (float x = X0; x < X1 - 0.01f; x += 8f)
                {
                    Box("Mur sud", parent, new Vector3(x + 4f, cy, Z0 - t / 2f), new Vector3(8f, h, t), _concrete);
                    Box("Mur nord", parent, new Vector3(x + 4f, cy, Z1 + t / 2f), new Vector3(8f, h, t), _concrete);
                    Box("Bande jaune", parent, new Vector3(x + 4f, y + 0.45f, Z0 + 0.005f), new Vector3(8f, 0.3f, 0.01f), _yellow, false);
                    Box("Bande jaune", parent, new Vector3(x + 4f, y + 0.45f, Z1 - 0.005f), new Vector3(8f, 0.3f, 0.01f), _yellow, false);
                }
                for (float z = Z0; z < Z1 - 0.01f; z += 12f)
                {
                    Box("Mur ouest", parent, new Vector3(X0 - t / 2f, cy, z + 6f), new Vector3(t, h, 12f), _concrete);
                    Box("Mur est", parent, new Vector3(X1 + t / 2f, cy, z + 6f), new Vector3(t, h, 12f), _concrete);
                }
            }

            static void Pillar(Transform parent, Vector3 at, int level)
            {
                Box("Pilier", parent, at + new Vector3(0f, Clear / 2f, 0f), new Vector3(0.7f, Clear, 0.7f), _concrete);
                // Bandes jaunes et noires en bas, numéro du niveau peint.
                for (int i = 0; i < 4; i++)
                    Box("Bande de pilier", parent, at + new Vector3(0f, 0.12f + i * 0.2f, 0f), new Vector3(0.72f, 0.1f, 0.72f), i % 2 == 0 ? _yellow : _black, false);
                foreach (var yaw in new[] { 0f, 180f })
                {
                    var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    Label3D(parent, level.ToString(), at + new Vector3(0f, 1.7f, 0f) + dir * 0.37f, yaw + 180f, 0.04f, new Color(0.85f, 0.65f, 0.1f));
                }
            }

            static void Arrow(Transform parent, Vector3 at, float yaw)
            {
                var r = Pivot(parent, "Flèche au sol", at, yaw);
                Box("Tige", r, new Vector3(0f, 0.006f, -0.4f), new Vector3(0.25f, 0.01f, 1.4f), _paintLine, false);
                Box("Pointe", r, new Vector3(0.18f, 0.006f, 0.45f), new Vector3(0.22f, 0.01f, 0.6f), _paintLine, false, new Vector3(0f, -40f, 0f));
                Box("Pointe", r, new Vector3(-0.18f, 0.006f, 0.45f), new Vector3(0.22f, 0.01f, 0.6f), _paintLine, false, new Vector3(0f, 40f, 0f));
            }

            /// <summary>Zone de néons « k » (0 ouest, 1 centre, 2 est) du niveau « deck » : 6 tubes avec leur lumière.</summary>
            static NeonZone NeonZoneFor(Transform root, int deck, int k)
            {
                float x0 = X0 + 16f * k, y = DeckY(deck);
                var go = new GameObject($"Néons niveau {-1 - deck} - zone {k + 1}");
                go.transform.SetParent(root, false);
                var zone = go.AddComponent<NeonZone>();
                zone.index = deck * 3 + k;
                zone.bounds = new Bounds(W(x0 + 8f, y + 1.45f, 18f), new Vector3(16f, 3.2f, 36f));
                foreach (var x in new[] { x0 + 4f, x0 + 12f })
                foreach (var z in new[] { 6f, 18f, 30f })
                {
                    Box("Tube néon", go.transform, new Vector3(x, y + Clear - 0.1f, z), new Vector3(0.14f, 0.06f, 1.4f), _neon, false);
                    Box("Support", go.transform, new Vector3(x, y + Clear - 0.05f, z), new Vector3(0.2f, 0.04f, 1.5f), _metal, false);
                    var light = PointLight(go.transform, "Lumière du néon", new Vector3(x, y + Clear - 0.35f, z), new Color(0.82f, 0.93f, 1f), 3.4f, 10f, false);
                    light.gameObject.isStatic = false;
                }
                var buzz = go.AddComponent<AudioSource>();
                buzz.playOnAwake = false;
                go.transform.position = Origin; // les enfants sont en coordonnées locales du parking
                Spatial(buzz, 4f, 22f);
                zone.buzz = buzz;
                return zone;
            }

            static void BuildRamps(Transform structure, Transform deco, Transform emergency)
            {
                float length = Mathf.Sqrt(16f * 16f + DeckStep * DeckStep), angle = Mathf.Atan2(DeckStep, 16f) * Mathf.Rad2Deg;
                float drop = Slab / 2f / Mathf.Cos(angle * Mathf.Deg2Rad);
                // -1 → -2 (est) : du haut (z 12) vers le bas (z 28).
                Box("Rampe -1 → -2", structure, new Vector3(Ramp1.center.x, DeckY(0) - DeckStep / 2f - drop, 20f), new Vector3(Ramp1.width, Slab, length), _concrete, true, new Vector3(angle, 0f, 0f));
                // -2 → -3 (ouest) : du haut (z 28) vers le bas (z 12).
                Box("Rampe -2 → -3", structure, new Vector3(Ramp2.center.x, DeckY(1) - DeckStep / 2f - drop, 20f), new Vector3(Ramp2.width, Slab, length), _concrete, true, new Vector3(-angle, 0f, 0f));

                // Garde-corps autour des trémies, côté parking (l'entrée de la rampe reste ouverte).
                Box("Garde-corps", structure, new Vector3(Ramp1.xMin - 0.08f, DeckY(0) + 0.5f, 20f), new Vector3(0.15f, 1f, 16f), _yellow);
                Box("Garde-corps", structure, new Vector3(Ramp1.center.x, DeckY(0) + 0.5f, Ramp1.yMax + 0.08f), new Vector3(Ramp1.width, 1f, 0.15f), _yellow);
                Box("Garde-corps", structure, new Vector3(Ramp2.xMax + 0.08f, DeckY(1) + 0.5f, 20f), new Vector3(0.15f, 1f, 16f), _yellow);
                Box("Garde-corps", structure, new Vector3(Ramp2.center.x, DeckY(1) + 0.5f, Ramp2.yMin - 0.08f), new Vector3(Ramp2.width, 1f, 0.15f), _yellow);
                // Sous les rampes : murs pleins (on ne passe pas dessous).
                Box("Mur sous la rampe", structure, new Vector3(Ramp1.xMin - 0.15f, DeckY(1) + Clear / 2f, 19f), new Vector3(0.3f, Clear, 14f), _concrete);
                Box("Mur sous la rampe", structure, new Vector3(Ramp1.center.x, DeckY(1) + Clear / 2f, Ramp1.yMin - 0.15f), new Vector3(Ramp1.width, Clear, 0.3f), _concrete);
                Box("Mur sous la rampe", structure, new Vector3(Ramp2.xMax + 0.15f, DeckY(2) + Clear / 2f, 21f), new Vector3(0.3f, Clear, 14f), _concrete);
                Box("Mur sous la rampe", structure, new Vector3(Ramp2.center.x, DeckY(2) + Clear / 2f, Ramp2.yMax + 0.15f), new Vector3(Ramp2.width, Clear, 0.3f), _concrete);
                // Panneaux.
                Label3D(deco, "↓ NIVEAU -2", new Vector3(Ramp1.center.x, DeckY(0) + 2.4f, Ramp1.yMin - 0.4f), 180f, 0.035f, new Color(0.9f, 0.9f, 0.85f));
                Label3D(deco, "↓ NIVEAU -3", new Vector3(Ramp2.center.x, DeckY(1) + 2.4f, Ramp2.yMax + 0.4f), 0f, 0.035f, new Color(0.9f, 0.9f, 0.85f));
                Label3D(deco, "↑ NIVEAU -1", new Vector3(Ramp1.center.x, DeckY(1) + 2.4f, Ramp1.yMax + 1f), 0f, 0.03f, new Color(0.9f, 0.9f, 0.85f));
                Label3D(deco, "↑ NIVEAU -2", new Vector3(Ramp2.center.x, DeckY(2) + 2.4f, Ramp2.yMin - 1f), 180f, 0.03f, new Color(0.9f, 0.9f, 0.85f));
            }

            static void BuildArrival(Transform deco, Transform furniture)
            {
                float y = DeckY(0);
                // Ascenseur de service (mur ouest) : celui de la boutique.
                foreach (var z in new[] { 4.6f, 7.4f })
                {
                    Box("Porte d'ascenseur", deco, new Vector3(X0 + 0.06f, y + 1.2f, z), new Vector3(0.08f, 2.4f, 1.3f), _steel, false);
                    Box("Cadre d'ascenseur", deco, new Vector3(X0 + 0.04f, y + 1.25f, z), new Vector3(0.05f, 2.5f, 1.5f), _black, false);
                }
                Label3D(deco, "SERVICE · BOUTIQUE", new Vector3(X0 + 0.12f, y + 2.6f, 6f), 90f, 0.02f, new Color(0.85f, 0.85f, 0.8f));
                PointLight(deco, "Lampe de l'ascenseur", new Vector3(X0 + 1.2f, y + 2.5f, 6f), new Color(1f, 0.85f, 0.65f), 2.2f, 7f, false);
                Box("Marquage de l'arrivée", deco, new Vector3(-20.5f, y + 0.005f, 6f), new Vector3(6f, 0.01f, 0.12f), _yellow, false);
            }

            /// <summary>Guérite du gardien (niveau -1, coin nord-est) : vitrée, bureau, tableau des clés. Renvoie le tableau.</summary>
            static Transform BuildBooth(Transform deco, Transform furniture, float y)
            {
                float bx0 = 13.5f, bx1 = 19f, bz0 = 30.5f, bz1 = 36f;
                var booth = Group("Guérite du gardien", furniture);
                // Murets + vitres (porte côté sud).
                Box("Muret", booth, new Vector3(bx0, y + 0.5f, (bz0 + bz1) / 2f), new Vector3(0.15f, 1f, bz1 - bz0), _concrete);
                Box("Vitre", booth, new Vector3(bx0, y + 1.75f, (bz0 + bz1) / 2f), new Vector3(0.05f, 1.5f, bz1 - bz0), _glass);
                Box("Muret", booth, new Vector3(bx1, y + 0.5f, (bz0 + bz1) / 2f), new Vector3(0.15f, 1f, bz1 - bz0), _concrete);
                Box("Vitre", booth, new Vector3(bx1, y + 1.75f, (bz0 + bz1) / 2f), new Vector3(0.05f, 1.5f, bz1 - bz0), _glass);
                Box("Muret", booth, new Vector3(bx0 + 1.3f, y + 0.5f, bz0), new Vector3(2.6f, 1f, 0.15f), _concrete);
                Box("Muret", booth, new Vector3(bx1 - 1.1f, y + 0.5f, bz0), new Vector3(2.2f, 1f, 0.15f), _concrete);
                Box("Vitre", booth, new Vector3(bx0 + 1.3f, y + 1.75f, bz0), new Vector3(2.6f, 1.5f, 0.05f), _glass);
                Box("Vitre", booth, new Vector3(bx1 - 1.1f, y + 1.75f, bz0), new Vector3(2.2f, 1.5f, 0.05f), _glass);
                Box("Linteau", booth, new Vector3((bx0 + bx1) / 2f, y + 2.6f, bz0), new Vector3(bx1 - bx0, 0.6f, 0.15f), _concrete);
                Label3D(deco, "GARDIEN", new Vector3((bx0 + bx1) / 2f, y + 2.6f, bz0 - 0.1f), 180f, 0.03f, new Color(0.9f, 0.8f, 0.5f));
                // Bureau, chaise, vieux poste de radio, registre.
                Box("Bureau", booth, new Vector3(16.2f, y + 0.4f, 34.8f), new Vector3(2.2f, 0.8f, 0.8f), _wood);
                Box("Radio", booth, new Vector3(15.6f, y + 0.95f, 34.9f), new Vector3(0.45f, 0.3f, 0.25f), _wainscot, false);
                Box("Registre", booth, new Vector3(16.6f, y + 0.82f, 34.7f), new Vector3(0.4f, 0.04f, 0.3f), _dust, false);
                Box("Casquette oubliée", booth, new Vector3(17.2f, y + 0.85f, 34.75f), new Vector3(0.28f, 0.08f, 0.28f), GetMaterial("CasquetteGardien", new Color(0.1f, 0.12f, 0.2f), 0.3f), false, null, PrimitiveType.Cylinder);
                Chair(booth, new Vector3(16.2f, y, 33.9f), 180f);
                PointLight(booth, "Ampoule de la guérite", new Vector3(16.2f, y + 2.6f, 33.2f), new Color(1f, 0.82f, 0.55f), 1.6f, 6f, false);
                // Tableau des clés (mur est de la guérite).
                var board = Pivot(booth, "Tableau des clés", new Vector3(bx1 - 0.12f, y + 1.5f, 33.2f), -90f);
                Box("Panneau", board, Vector3.zero, new Vector3(1.6f, 0.9f, 0.04f), _wood, false);
                Label3D(board, "CLÉS — VÉHICULES DES CLIENTS", new Vector3(0f, 0.53f, 0.03f), 180f, 0.009f, new Color(0.95f, 0.85f, 0.6f));
                return board;
            }

            /// <summary>Une clé (avec son étiquette) pour une voiture sur deux, accrochée au tableau.</summary>
            static void FillKeyBoard(Transform board, List<ParkedCar> cars)
            {
                int slot = 0;
                foreach (var car in cars)
                {
                    if (!car.keyOnBoard) continue;
                    int col = slot % 5, row = slot / 5;
                    var hook = new Vector3(-0.6f + col * 0.3f, 0.28f - row * 0.26f, 0.04f);
                    var keyGo = new GameObject("Clé " + car.plate);
                    keyGo.transform.SetParent(board, false);
                    keyGo.transform.localPosition = hook;
                    var col3 = keyGo.AddComponent<BoxCollider>();
                    col3.size = new Vector3(0.22f, 0.24f, 0.08f);
                    col3.center = new Vector3(0f, -0.06f, 0.02f);
                    var key = keyGo.AddComponent<CarKey>();
                    key.carIndex = car.index;
                    key.plate = car.plate;
                    var visual = Group("Clé et étiquette", keyGo.transform);
                    Box("Crochet", visual, new Vector3(0f, 0.03f, 0f), new Vector3(0.015f, 0.04f, 0.04f), _steel, false);
                    Box("Clé", visual, new Vector3(0f, -0.04f, 0.02f), new Vector3(0.03f, 0.09f, 0.01f), _gold, false);
                    Box("Étiquette", visual, new Vector3(0f, -0.13f, 0.02f), new Vector3(0.2f, 0.07f, 0.005f), GetMaterial("EtiquetteCle", new Color(0.92f, 0.88f, 0.75f), 0.1f), false);
                    Label3D(visual, car.plate, new Vector3(0f, -0.13f, 0.03f), 180f, 0.0045f, new Color(0.1f, 0.08f, 0.06f));
                    key.visual = visual.gameObject;
                    slot++;
                }
            }

            /// <summary>Rideau métallique de l'ancienne sortie vers la rue, condamné (niveau -1, mur nord).</summary>
            static void BuildShutter(Transform deco, float y)
            {
                Box("Rideau métallique", deco, new Vector3(7f, y + 1.3f, Z1 - 0.1f), new Vector3(6f, 2.6f, 0.08f), _rust, false);
                for (int i = 0; i < 12; i++)
                    Box("Lame", deco, new Vector3(7f, y + 0.15f + i * 0.21f, Z1 - 0.15f), new Vector3(6f, 0.03f, 0.02f), _black, false);
                Box("Planche", deco, new Vector3(7f, y + 1.3f, Z1 - 0.2f), new Vector3(6.4f, 0.25f, 0.05f), _wood, false, new Vector3(0f, 0f, 12f));
                Label3D(deco, "SORTIE — RUE VALCOURT", new Vector3(7f, y + 2.75f, Z1 - 0.17f), 180f, 0.025f, new Color(0.9f, 0.9f, 0.85f));
                Label3D(deco, "CONDAMNÉ", new Vector3(7f, y + 1.3f, Z1 - 0.24f), 180f, 0.03f, new Color(0.7f, 0.08f, 0.05f));
            }

            /// <summary>Local technique (niveau -2, mur nord) : armoires électriques et le disjoncteur général des néons.</summary>
            static void BuildTechnicalRoom(Transform deco, Transform furniture, float y)
            {
                var room = Group("Local technique", furniture);
                Box("Mur", room, new Vector3(-6f, y + Clear / 2f, 33.5f), new Vector3(0.2f, Clear, 5f), _concrete);
                Box("Mur", room, new Vector3(0f, y + Clear / 2f, 33.5f), new Vector3(0.2f, Clear, 5f), _concrete);
                Box("Façade", room, new Vector3(-5f, y + Clear / 2f, 31f), new Vector3(2f, Clear, 0.2f), _concrete);
                Box("Façade", room, new Vector3(-1.1f, y + Clear / 2f, 31f), new Vector3(2.2f, Clear, 0.2f), _concrete);
                Box("Linteau", room, new Vector3(-3f, y + 2.6f, 31f), new Vector3(1.8f, 0.6f, 0.2f), _concrete);
                Label3D(deco, "LOCAL TECHNIQUE", new Vector3(-3f, y + 2.6f, 30.88f), 180f, 0.022f, new Color(0.9f, 0.75f, 0.2f));
                foreach (var x in new[] { -5.3f, -0.7f })
                    Box("Armoire électrique", room, new Vector3(x, y + 0.9f, 35.4f), new Vector3(0.9f, 1.8f, 0.5f), GetMaterial("ArmoireElectrique", new Color(0.4f, 0.45f, 0.42f), 0.4f));
                PointLight(room, "Baladeuse", new Vector3(-3f, y + 2.5f, 33.5f), new Color(1f, 0.8f, 0.55f), 1.4f, 5f, false);

                // Le disjoncteur général (même levier que le Level 3).
                var panel = Pivot(room, "Disjoncteur général", new Vector3(-3f, y, 35.75f), 180f);
                var box = Box("Coffret du disjoncteur", panel, new Vector3(0f, 1.35f, 0f), new Vector3(0.9f, 1.1f, 0.25f), _metal);
                var breaker = box.AddComponent<BreakerLever>();
                Box("Panneau danger", panel, new Vector3(0f, 2.0f, 0.13f), new Vector3(0.45f, 0.12f, 0.01f), _lever, false);
                var handle = Pivot(panel, "Levier", new Vector3(0.22f, 1.3f, 0.14f), 0f);
                Box("Tige", handle, new Vector3(0f, 0.18f, 0.02f), new Vector3(0.05f, 0.36f, 0.05f), _black, false);
                Box("Poignée", handle, new Vector3(0f, 0.38f, 0.02f), new Vector3(0.2f, 0.07f, 0.07f), _lever, false);
                SetStaticRecursively(handle, false);
                var lamp = Box("Voyant", panel, new Vector3(-0.25f, 1.55f, 0.15f), Vector3.one * 0.08f, _glow, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                var light = PointLight(panel, "Lumière du disjoncteur", new Vector3(0f, 1.6f, 0.5f), Color.green, 0.9f, 3.5f, false);
                light.gameObject.isStatic = false;
                Label3D(panel, "NÉONS — GÉNÉRAL", new Vector3(0f, 2.15f, 0.14f), 0f, 0.012f, new Color(1f, 0.85f, 0.4f));
                var audio = panel.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 2f, 22f);
                breaker.handle = handle;
                breaker.statusLamp = lamp.GetComponent<Renderer>();
                breaker.statusLight = light;
                breaker.audioSource = audio;
            }

            /// <summary>
            /// Le camion de la première équipe (niveau -3, contre le mur nord, portes arrière vers le sud) : caisson,
            /// cabine, hayon. Son caisson est la prison de l'Équipier (porte = LaundryDoor). Sa caisse cache un bout de carte,
            /// son carnet de bord est posé à côté.
            /// </summary>
            static void BuildCrewTruck(Transform deco, Transform furniture, Transform doors, Transform points, float y)
            {
                CreateTruckMaterials();
                var t = Pivot(furniture, "Camion de la première équipe", new Vector3(6f, y, 30f), 0f);
                const float Wd = 2.4f, L = 6f, H = 2.4f, F = 1f;
                // Caisson : plancher, parois, toit (la porte arrière est à z = -3).
                Box("Plancher", t, new Vector3(0f, F - 0.06f, 0f), new Vector3(Wd, 0.12f, L), _truckFloor);
                Box("Châssis", t, new Vector3(0f, F - 0.35f, 0.8f), new Vector3(Wd - 0.3f, 0.4f, L + 2f), _black);
                Box("Paroi gauche", t, new Vector3(-Wd / 2f - 0.04f, F + H / 2f, 0f), new Vector3(0.08f, H, L), _toleOut);
                Box("Paroi droite", t, new Vector3(Wd / 2f + 0.04f, F + H / 2f, 0f), new Vector3(0.08f, H, L), _toleOut);
                Box("Paroi avant", t, new Vector3(0f, F + H / 2f, L / 2f + 0.04f), new Vector3(Wd + 0.16f, H, 0.08f), _toleOut);
                Box("Toit", t, new Vector3(0f, F + H + 0.04f, 0f), new Vector3(Wd + 0.16f, 0.08f, L + 0.1f), _toleOut);
                foreach (var side in new[] { -1f, 1f })
                {
                    Box("Bandeau rouge", t, new Vector3(side * (Wd / 2f + 0.09f), F + 0.35f, 0f), new Vector3(0.02f, 0.25f, L), _truckRed, false);
                    Label3D(t, "DÉMÉNAGEMENTS", new Vector3(side * (Wd / 2f + 0.1f), F + 1.7f, 0f), side * 90f, 0.05f, new Color(0.65f, 0.1f, 0.08f));
                    Label3D(t, "NOCTURNES", new Vector3(side * (Wd / 2f + 0.1f), F + 1.2f, 0f), side * 90f, 0.04f, new Color(0.1f, 0.12f, 0.18f));
                    foreach (var z in new[] { -2f, 1.6f, 4.3f })
                        Box("Roue", t, new Vector3(side * (Wd / 2f - 0.1f), 0.45f, z), new Vector3(0.9f, 0.18f, 0.9f), _rubber, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }
                Box("Cabine", t, new Vector3(0f, 1.45f, L / 2f + 1.2f), new Vector3(Wd + 0.1f, 1.9f, 2.2f), _cabPaint);
                Box("Pare-brise", t, new Vector3(0f, 2f, L / 2f + 2.31f), new Vector3(Wd - 0.2f, 0.7f, 0.03f), _window, false);
                // Poussière : le camion est là depuis des semaines.
                Box("Poussière sur le toit", t, new Vector3(0f, F + H + 0.085f, 0f), new Vector3(Wd + 0.1f, 0.01f, L), _dust, false);
                // Hayon (rampe d'accès au caisson).
                float rampLen = Mathf.Sqrt(2.4f * 2.4f + F * F), rampAngle = Mathf.Atan2(F, 2.4f) * Mathf.Rad2Deg;
                Box("Hayon", t, new Vector3(0f, F / 2f - 0.05f, -L / 2f - 1.2f), new Vector3(2f, 0.1f, rampLen), _steel, true, new Vector3(-rampAngle, 0f, 0f));
                // Dedans : cartons éventrés le long des parois, une lampe torche éteinte, et la barre du fond. Pas de lumière.
                Box("Carton éventré", t, new Vector3(-0.88f, F + 0.3f, -0.7f), new Vector3(0.6f, 0.6f, 0.6f), _cardboard);
                Box("Carton", t, new Vector3(0.9f, F + 0.25f, 0.1f), new Vector3(0.55f, 0.5f, 0.5f), _cardboard);
                Box("Lampe torche", t, new Vector3(-0.5f, F + 0.05f, -0.1f), new Vector3(0.06f, 0.06f, 0.25f), _black, false);
                BuildSuitRail(t, new Vector3(0f, Clear - 0.08f, L / 2f - 0.32f), Wd); // sous la dalle du parking, plus basse que le toit du camion

                // Porte arrière : un grand battant (prison de l'Équipier, LaundryDoor).
                var hinge = Pivot(doors, "Porte arrière du camion", new Vector3(6f - Wd / 2f - 0.05f, y, 30f - L / 2f - 0.05f), 0f);
                Box("Battant", hinge, new Vector3(Wd / 2f + 0.05f, F + H / 2f, 0f), new Vector3(Wd + 0.1f, H, 0.06f), _toleOut);
                Box("Bande réfléchissante", hinge, new Vector3(Wd / 2f + 0.05f, F + 0.25f, -0.04f), new Vector3(Wd, 0.08f, 0.01f), _truckRed, false);
                Box("Barre de fermeture", hinge, new Vector3(Wd - 0.15f, F + H / 2f, -0.06f), new Vector3(0.03f, H - 0.1f, 0.03f), _steel, false, null, PrimitiveType.Cylinder);
                var lockLamp = Box("Verrou", hinge, new Vector3(Wd - 0.15f, F + 1.1f, -0.08f), new Vector3(0.08f, 0.12f, 0.05f), _glow, false);
                SetStaticRecursively(hinge, false);
                var door = hinge.gameObject.AddComponent<LaundryDoor>();
                door.openEuler = new Vector3(0f, 100f, 0f);
                door.doorName = "le camion";
                door.lockLamp = lockLamp.GetComponent<Renderer>();
                var audio = hinge.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 1.5f, 18f);
                door.audioSource = audio;

                // La caisse de l'équipe (un bout de carte y est toujours caché) et le carnet de bord.
                Container(deco, ContainerKind.Malle, new Vector3(3.2f, y, 28f), 90f, inPianoRoom: true);
                Box("Caisse retournée", furniture, new Vector3(3.3f, y + 0.3f, 25.6f), new Vector3(0.6f, 0.6f, 0.6f), _wood);
                var logbook = Box("Carnet de bord", furniture, new Vector3(3.3f, y + 0.63f, 25.6f), new Vector3(0.24f, 0.04f, 0.32f), GetMaterial("CarnetDeBord", new Color(0.12f, 0.2f, 0.35f), 0.2f), true, new Vector3(0f, 18f, 0f));
                logbook.AddComponent<LoreDocument>().kind = LoreKind.CarnetDeBord;
                PointLight(furniture, "Lueur sur le carnet", new Vector3(3.3f, y + 1.4f, 25.3f), new Color(1f, 0.85f, 0.6f), 0.5f, 2.5f, false);

                Point(points, "Prison (camion)", W(6f, y + F + 0.05f, 31.8f), 180f);
                Point(points, "Devant le camion", W(6f, y, 23.8f), 0f);
                Point(points, "Cabine du camion", W(8.4f, y, 34.6f), 0f);
            }

            /// <summary>La barre au fond du camion : crochets et combinaisons vides (CrewTruckReveal), masque à gaz, talkie.</summary>
            static void BuildSuitRail(Transform truck, Vector3 position, float width)
            {
                var steel = GetMaterial("CrochetAcier", Hex("3A3C3A"), 0.45f);
                var wood = GetMaterial("CintreBois", Hex("6A5030"), 0.25f);
                var web = GetMaterial("ToileCamion", Hex("8A8478"), 0.05f);
                var badge = GetMaterial("InsigneJoueur", new Color(0.85f, 0.84f, 0.78f), 0.2f);
                var cloth = GetMaterial("TissuPendu", Color.white, 0.08f);

                var rail = Pivot(truck, "Barre à crochets", position, 180f); // tournée vers les portes
                Visual(PrimitiveType.Cylinder, "Barre", rail, Vector3.zero, new Vector3(0.035f, width / 2f, 0.035f), steel, new Vector3(0f, 0f, 90f));

                var hook = Pivot(rail, "Modèle de crochet", Vector3.zero, 0f);
                Visual(PrimitiveType.Cylinder, "Bague", hook, Vector3.zero, new Vector3(0.06f, 0.012f, 0.06f), steel, new Vector3(0f, 0f, 90f));
                Visual(PrimitiveType.Cylinder, "Tige", hook, new Vector3(0f, -0.07f, 0f), new Vector3(0.012f, 0.05f, 0.012f), steel);
                Visual(PrimitiveType.Cylinder, "Pointe", hook, new Vector3(0f, -0.125f, 0.02f), new Vector3(0.012f, 0.025f, 0.012f), steel, new Vector3(70f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Retour", hook, new Vector3(0f, -0.11f, 0.042f), new Vector3(0.012f, 0.018f, 0.012f), steel);

                // Combinaison vide : buste plat, épaules tombantes, manches et jambes qui pendent.
                var suit = Pivot(rail, "Modèle de combinaison", Vector3.zero, 0f);
                var body = Pivot(suit, "Suspendue", new Vector3(0f, -0.15f, 0f), 0f);
                Visual(PrimitiveType.Cylinder, "Crochet du cintre", body, new Vector3(0f, 0.02f, 0f), new Vector3(0.01f, 0.04f, 0.01f), steel);
                foreach (var s in new[] { -1f, 1f })
                {
                    Visual(PrimitiveType.Cube, "Cintre", body, new Vector3(s * 0.09f, -0.04f, 0f), new Vector3(0.2f, 0.025f, 0.03f), wood, new Vector3(0f, 0f, s * -16f));
                    Visual(PrimitiveType.Capsule, "Tissu (épaule)", body, new Vector3(s * 0.115f, -0.1f, 0f), new Vector3(0.1f, 0.125f, 0.105f), cloth, new Vector3(0f, 0f, 90f - s * 16f));
                    Visual(PrimitiveType.Capsule, "Tissu (manche)", body, new Vector3(s * 0.215f, -0.44f, 0.005f), new Vector3(0.085f, 0.33f, 0.07f), cloth, new Vector3(2f, 0f, s * 3f));
                    Visual(PrimitiveType.Cylinder, "Poignet", body, new Vector3(s * 0.232f, -0.755f, 0.016f), new Vector3(0.075f, 0.012f, 0.062f), web);
                    Visual(PrimitiveType.Capsule, "Tissu (jambe)", body, new Vector3(s * 0.085f, -1.12f, 0f), new Vector3(0.14f, 0.43f, 0.085f), cloth, new Vector3(0f, 0f, s * 1.5f));
                    Visual(PrimitiveType.Cylinder, "Ourlet", body, new Vector3(s * 0.096f, -1.5f, 0f), new Vector3(0.125f, 0.012f, 0.075f), web);
                }
                Visual(PrimitiveType.Cube, "Tissu (buste)", body, new Vector3(0f, -0.43f, 0f), new Vector3(0.34f, 0.6f, 0.09f), cloth);
                Visual(PrimitiveType.Capsule, "Tissu (flanc)", body, new Vector3(-0.165f, -0.43f, 0f), new Vector3(0.07f, 0.31f, 0.092f), cloth);
                Visual(PrimitiveType.Capsule, "Tissu (flanc)", body, new Vector3(0.165f, -0.43f, 0f), new Vector3(0.07f, 0.31f, 0.092f), cloth);
                Visual(PrimitiveType.Sphere, "Col (vide)", body, new Vector3(0f, -0.1f, 0.03f), new Vector3(0.15f, 0.07f, 0.1f), _black);
                Visual(PrimitiveType.Cube, "Fermeture", body, new Vector3(0f, -0.42f, 0.047f), new Vector3(0.012f, 0.56f, 0.004f), steel);
                Visual(PrimitiveType.Cube, "Bande ternie", body, new Vector3(0f, -0.56f, 0.001f), new Vector3(0.375f, 0.035f, 0.096f), web);
                Visual(PrimitiveType.Cube, "Insigne vierge", body, new Vector3(-0.1f, -0.27f, 0.049f), new Vector3(0.085f, 0.04f, 0.006f), badge);
                // Toiles d'araignée : quelques petits points gris.
                foreach (var (x, y) in new[] { (-0.13f, -0.16f), (-0.15f, -0.2f), (0.12f, -0.35f), (0.15f, -0.38f), (0.05f, -0.66f), (-0.07f, -0.95f), (0.1f, -1.2f) })
                    Visual(PrimitiveType.Sphere, "Toile", body, new Vector3(x, y, 0.048f), Vector3.one * 0.011f, web);
                hook.gameObject.SetActive(false);
                suit.gameObject.SetActive(false);

                // Au bout de la barre : son masque à gaz ; à l'autre bout, un talkie encore allumé.
                var rubber = GetMaterial("CaoutchoucMasque", Hex("1C1C1A"), 0.35f);
                var glass = GetMaterial("VerreMasque", Hex("4A5048"), 0.85f);
                var mask = Pivot(rail, "Masque à gaz", new Vector3(width / 2f - 0.13f, -0.3f, 0.06f), 0f);
                Visual(PrimitiveType.Cylinder, "Sangle", mask, new Vector3(0f, 0.18f, -0.04f), new Vector3(0.015f, 0.12f, 0.015f), rubber);
                Visual(PrimitiveType.Sphere, "Masque", mask, Vector3.zero, new Vector3(0.17f, 0.22f, 0.13f), rubber);
                foreach (var s in new[] { -1f, 1f })
                    Visual(PrimitiveType.Cylinder, "Œilleton", mask, new Vector3(s * 0.04f, 0.035f, 0.055f), new Vector3(0.06f, 0.008f, 0.06f), glass, new Vector3(80f, s * 12f, 0f));
                Visual(PrimitiveType.Cylinder, "Cartouche", mask, new Vector3(0f, -0.09f, 0.07f), new Vector3(0.08f, 0.04f, 0.08f), steel, new Vector3(60f, 0f, 0f));

                var talkie = Pivot(rail, "Talkie pendu", new Vector3(-width / 2f + 0.1f, -0.42f, 0.05f), 0f);
                Visual(PrimitiveType.Cylinder, "Dragonne", talkie, new Vector3(0f, 0.24f, -0.03f), new Vector3(0.008f, 0.17f, 0.008f), rubber);
                Visual(PrimitiveType.Cube, "Boîtier", talkie, Vector3.zero, new Vector3(0.065f, 0.14f, 0.04f), _black);
                Visual(PrimitiveType.Cylinder, "Antenne", talkie, new Vector3(-0.02f, 0.11f, 0f), new Vector3(0.01f, 0.05f, 0.01f), _black);
                Visual(PrimitiveType.Sphere, "Voyant du talkie", talkie, new Vector3(0.018f, 0.055f, 0.021f), Vector3.one * 0.013f, GetMaterial("VoyantTalkie", Hex("FF2A1A"), 0.6f, Hex("FF2A1A") * 4f));

                SetStaticRecursively(rail, false);
                var reveal = rail.gameObject.AddComponent<CrewTruckReveal>();
                reveal.hookModel = hook.gameObject;
                reveal.suitModel = suit.gameObject;
                reveal.talkie = talkie;
            }

            /// <summary>Le Cinquième Déménageur : le corps d'un joueur, trait pour trait, sans lampe et l'insigne vierge.</summary>
            public static FifthMover BuildFifthMoverPrefab()
            {
                var root = new GameObject("CinquiemeDemenageur");
                var (rig, _, suit, torch) = BuildScavengerBody(root.transform);
                Object.DestroyImmediate(torch);
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Verre de la frontale") r.sharedMaterial = _black;
                var fifth = root.AddComponent<FifthMover>();
                fifth.suit = suit;
                fifth.rig = root.AddComponent<PosedRig>();
                fifth.rig.rig = rig;
                fifth.rig.sheet = "CinquiemeDemenageur";
                return SavePrefab(root, "CinquiemeDemenageur").GetComponent<FifthMover>();
            }

            /// <summary>Monte-charge de sortie (niveau -3, côté est) : cage grillagée ouverte, tableau de commande (ExitDoor).</summary>
            static void BuildFreightLift(Transform deco, Transform furniture, float y)
            {
                var lift = Group("Monte-charge", furniture);
                var grid = GetMaterial("GrilleMonteCharge", new Color(0.3f, 0.32f, 0.3f), 0.5f);
                Box("Plateau", lift, new Vector3(21.75f, y + 0.04f, 18f), new Vector3(4.4f, 0.08f, 7.6f), _steel);
                Box("Grille", lift, new Vector3(21.75f, y + Clear / 2f, 14.1f), new Vector3(4.5f, Clear, 0.08f), grid);
                Box("Grille", lift, new Vector3(21.75f, y + Clear / 2f, 21.9f), new Vector3(4.5f, Clear, 0.08f), grid);
                Box("Montant", lift, new Vector3(19.5f, y + Clear / 2f, 14.6f), new Vector3(0.12f, Clear, 0.12f), _yellow);
                Box("Montant", lift, new Vector3(19.5f, y + Clear / 2f, 21.4f), new Vector3(0.12f, Clear, 0.12f), _yellow);
                for (int i = 0; i < 8; i++)
                    Box("Chevron", lift, new Vector3(19.5f, y + 0.02f, 14.8f + i * 0.85f), new Vector3(0.1f, 0.02f, 0.45f), i % 2 == 0 ? _yellow : _black, false);
                Label3D(deco, "MONTE-CHARGE", new Vector3(19.4f, y + 2.6f, 18f), -90f, 0.03f, new Color(0.9f, 0.75f, 0.2f));
                BuildFreightLiftInterior(lift, y, grid);

                // Tableau de commande : rouge tant qu'il manque des bouts de carte, vert ensuite.
                var panel = Pivot(lift, "Commande du monte-charge", new Vector3(19.7f, y, 15f), -90f);
                var box = Box("Boîtier de commande", panel, new Vector3(0f, 1.2f, 0f), new Vector3(0.45f, 0.6f, 0.2f), _metal);
                var exit = box.AddComponent<ExitDoor>();
                var lamp = Box("Voyant", panel, new Vector3(0f, 1.62f, 0.05f), Vector3.one * 0.1f, _glow, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                exit.statusLamp = lamp.GetComponent<Renderer>();
                var light = PointLight(panel, "Lumière du monte-charge", new Vector3(0f, 2f, 0.4f), Color.red, 1.2f, 6f, false);
                light.gameObject.isStatic = false;
                exit.statusLight = light;
                var audio = panel.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 2f, 25f);
                exit.audioSource = audio;
            }

            /// <summary>
            /// Intérieur de la cabine du monte-charge (x 19,5 → 24, z 14,1 → 21,9) : tôle striée au sol, paroi du fond
            /// en tôle à raidisseurs, lisses de protection en bois, plinthes et traverses jaunes, plafond avec une ampoule
            /// grillagée, grille accordéon repliée contre l'entrée, plaque de charge.
            /// </summary>
            static void BuildFreightLiftInterior(Transform lift, float y, Material grid)
            {
                var checker = GetMaterial("TolerieStriee", new Color(0.36f, 0.37f, 0.38f), 0.55f);
                var panel = GetMaterial("TolerieMonteCharge", new Color(0.27f, 0.29f, 0.3f), 0.45f);
                var bumper = GetMaterial("BoisPareChocs", new Color(0.32f, 0.2f, 0.1f), 0.25f);
                var brass = GetMaterial("LaitonPlaque", new Color(0.66f, 0.52f, 0.25f), 0.75f);
                var bulb = GetMaterial("AmpouleMonteCharge", new Color(1f, 0.85f, 0.6f), 0.9f, new Color(3.5f, 2.4f, 1.2f));

                // Sol : tôle striée.
                Box("Tôle striée", lift, new Vector3(21.75f, y + 0.085f, 18f), new Vector3(4.3f, 0.01f, 7.5f), checker, false);
                for (int k = 0; k < 25; k++)
                    Box("Strie", lift, new Vector3(21.75f, y + 0.095f, 14.4f + k * 0.3f), new Vector3(4.2f, 0.008f, 0.04f), panel, false);

                // Paroi du fond en tôle, raidisseurs verticaux.
                Box("Paroi du fond", lift, new Vector3(23.9f, y + Clear / 2f, 18f), new Vector3(0.08f, Clear, 7.7f), panel);
                for (float z = 14.6f; z < 21.5f; z += 0.85f)
                    Box("Raidisseur", lift, new Vector3(23.84f, y + Clear / 2f, z), new Vector3(0.04f, Clear, 0.08f), _steel, false);

                // Plinthes en tôle et traverses hautes jaunes sur les deux grilles latérales.
                foreach (var z in new[] { 14.1f, 21.9f })
                {
                    Box("Plinthe", lift, new Vector3(21.75f, y + 0.25f, z), new Vector3(4.5f, 0.5f, 0.1f), _steel);
                    Box("Traverse", lift, new Vector3(21.75f, y + Clear - 0.08f, z), new Vector3(4.5f, 0.14f, 0.16f), _yellow, false);
                    Box("Traverse", lift, new Vector3(21.75f, y + 1.45f, z), new Vector3(4.5f, 0.08f, 0.12f), _yellow, false);
                }

                // Lisses de protection en bois (le chariot y cogne) : fond et côtés.
                foreach (var h in new[] { 0.4f, 1f })
                {
                    Box("Lisse de protection", lift, new Vector3(23.8f, y + h, 18f), new Vector3(0.08f, 0.16f, 7.4f), bumper, false);
                    foreach (var z in new[] { 14.24f, 21.76f })
                        Box("Lisse de protection", lift, new Vector3(21.9f, y + h, z), new Vector3(3.8f, 0.16f, 0.08f), bumper, false);
                }

                // Plafond en tôle et ampoule grillagée.
                Box("Plafond du monte-charge", lift, new Vector3(21.75f, y + Clear - 0.03f, 18f), new Vector3(4.4f, 0.06f, 7.7f), panel, false);
                foreach (var z in new[] { 16f, 20f })
                {
                    var lampAt = new Vector3(21.75f, y + Clear - 0.22f, z);
                    Box("Douille", lift, lampAt + new Vector3(0f, 0.1f, 0f), new Vector3(0.08f, 0.08f, 0.08f), _black, false, null, PrimitiveType.Cylinder);
                    Box("Ampoule", lift, lampAt, Vector3.one * 0.12f, bulb, false, null, PrimitiveType.Sphere);
                    for (int i = 0; i < 3; i++)
                        Box("Grille de l'ampoule", lift, lampAt, new Vector3(0.18f, 0.12f, 0.008f), grid, false, new Vector3(0f, i * 60f, 0f), PrimitiveType.Cylinder);
                    PointLight(lift, "Ampoule du monte-charge", lampAt - new Vector3(0f, 0.1f, 0f), new Color(1f, 0.78f, 0.5f), 1.3f, 5.5f, false);
                }

                // Grille accordéon repliée contre le montant de l'entrée.
                for (int i = 0; i < 7; i++)
                    Box("Grille accordéon", lift, new Vector3(19.58f, y + Clear / 2f - 0.15f, 14.75f + i * 0.08f), new Vector3(0.03f, Clear - 0.5f, 0.025f), _steel, false);
                Box("Rail de la grille", lift, new Vector3(19.58f, y + Clear - 0.3f, 18f), new Vector3(0.06f, 0.06f, 6.8f), _steel, false);

                // Plaque de charge en laiton, sur la paroi du fond.
                Box("Plaque de charge", lift, new Vector3(23.84f, y + 1.65f, 15.3f), new Vector3(0.02f, 0.3f, 0.55f), brass, false);
                Label3D(lift, "CHARGE MAX 2000 KG", new Vector3(23.82f, y + 1.68f, 15.3f), -90f, 0.008f, new Color(0.12f, 0.08f, 0.04f));
                Label3D(lift, "VALCOURT · 1957", new Vector3(23.82f, y + 1.59f, 15.3f), -90f, 0.006f, new Color(0.12f, 0.08f, 0.04f));
            }

            static void Chair(Transform parent, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Chaise", at, facing);
                Box("Assise", r, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.06f, 0.45f), _wood);
                Box("Dossier", r, new Vector3(0f, 0.75f, -0.2f), new Vector3(0.45f, 0.55f, 0.05f), _wood, false);
                foreach (var x in new[] { -0.18f, 0.18f })
                foreach (var z in new[] { -0.18f, 0.18f })
                    Box("Pied", r, new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), _wood, false);
            }

            // ==================================================================
            // Les voitures de 1957
            // ==================================================================

            static void BuildCars(Transform parent, List<ParkedCar> cars)
            {
                // (niveau, x, rangée) — rangées : 0 sud (nez vers +z), 1 centre-sud (nez vers -z), 2 centre-nord (+z), 3 nord (-z).
                var slots = new (int deck, float x, int row)[]
                {
                    (0, -13f, 0), (0, -7f, 0), (0, 2f, 0), (0, 11f, 0), (0, -12f, 1), (0, -3f, 1), (0, 6f, 1), (0, -9f, 2), (0, 12f, 2), (0, -18f, 3),
                    (1, -20f, 0), (1, -11f, 0), (1, -2f, 0), (1, 7f, 0), (1, 16f, 0), (1, -15f, 1), (1, -6f, 1), (1, 9f, 1), (1, 3f, 2), (1, 13f, 2),
                    (2, -14f, 0), (2, -8f, 0), (2, -2f, 0), (2, 10f, 0), (2, 16f, 0), (2, -12f, 1), (2, 0f, 1), (2, 12f, 1), (2, -16f, 3), (2, -9f, 3),
                };
                float[] rowZ = { 3f, 15.6f, 20.8f, 33f };
                float[] rowYaw = { 0f, 180f, 0f, 180f };
                for (int i = 0; i < slots.Length; i++)
                {
                    var (deck, x, row) = slots[i];
                    var car = Car(parent, i, new Vector3(x, DeckY(deck), rowZ[row]), rowYaw[row], _carPaints[(i * 7 + deck) % _carPaints.Length]);
                    car.keyOnBoard = i % 2 == 0;
                    cars.Add(car);
                    // Places peintes au sol.
                    foreach (var dx in new[] { -1.5f, 1.5f })
                        Box("Ligne de place", parent, new Vector3(x + dx, DeckY(deck) + 0.005f, rowZ[row]), new Vector3(0.1f, 0.01f, 5.2f), _paintLine, false);
                    Label3D(parent, (i + 1).ToString("00"), new Vector3(x, DeckY(deck) + 0.01f, rowZ[row] + (rowYaw[row] == 0f ? -2.9f : 2.9f)), 0f, 0.035f, new Color(0.75f, 0.75f, 0.7f));
                }
            }

            /// <summary>
            /// Berline de 1957 (repère : nez vers +z, roues au sol) : carrosserie basse et longue, ailerons arrière,
            /// pare-chocs chromés, habitacle vitré (on voit le Passager), poussière sur le toit.
            /// Boîte à gants = vitre avant droite ; coffre = dessus de la malle arrière (LootContainer).
            /// </summary>
            static ParkedCar Car(Transform parent, int index, Vector3 at, float facing, Material paint)
            {
                var root = Pivot(parent, "Voiture " + (index + 1), at, facing);
                var car = root.gameObject.AddComponent<ParkedCar>();
                car.index = index;
                car.plate = $"57-HN-{index + 1:00}";

                // Carrosserie (avec collider), habitacle en montants + vitres.
                Box("Carrosserie", root, new Vector3(0f, 0.62f, 0f), new Vector3(1.9f, 0.62f, 5f), paint);
                Box("Capot", root, new Vector3(0f, 0.95f, 1.6f), new Vector3(1.86f, 0.08f, 1.7f), paint, false);
                Box("Malle", root, new Vector3(0f, 0.95f, -1.85f), new Vector3(1.86f, 0.08f, 1.25f), paint, false);
                Box("Toit", root, new Vector3(0f, 1.52f, -0.2f), new Vector3(1.6f, 0.07f, 1.9f), paint);
                Box("Poussière", root, new Vector3(0f, 1.56f, -0.2f), new Vector3(1.55f, 0.01f, 1.85f), _dust, false);
                Box("Poussière", root, new Vector3(0f, 1.0f, 1.6f), new Vector3(1.8f, 0.01f, 1.6f), _dust, false);
                foreach (var x in new[] { -0.77f, 0.77f })
                foreach (var z in new[] { -1.12f, 0.72f })
                    Box("Montant", root, new Vector3(x, 1.22f, z), new Vector3(0.06f, 0.55f, 0.07f), paint, false);
                foreach (var x in new[] { -0.79f, 0.79f })
                    Box("Vitre latérale", root, new Vector3(x, 1.22f, -0.2f), new Vector3(0.02f, 0.5f, 1.8f), _glass, false);
                Box("Pare-brise", root, new Vector3(0f, 1.22f, 0.8f), new Vector3(1.55f, 0.5f, 0.02f), _glass, false, new Vector3(-20f, 0f, 0f));
                Box("Lunette arrière", root, new Vector3(0f, 1.22f, -1.2f), new Vector3(1.55f, 0.5f, 0.02f), _glass, false, new Vector3(20f, 0f, 0f));
                // Collider de l'habitacle (la vitre arrête les joueurs, pas la lampe : PassengerMonster ignore la voiture).
                ColliderBox("Habitacle (collision)", root, new Vector3(0f, 1.22f, -0.2f), new Vector3(1.55f, 0.55f, 1.9f));
                // Banquettes.
                Box("Banquette avant", root, new Vector3(0f, 0.98f, 0.2f), new Vector3(1.5f, 0.12f, 0.5f), GetMaterial("BanquetteVoiture", new Color(0.35f, 0.25f, 0.18f), 0.2f), false);
                Box("Dossier avant", root, new Vector3(0f, 1.2f, -0.05f), new Vector3(1.5f, 0.45f, 0.1f), GetMaterial("BanquetteVoiture", new Color(0.35f, 0.25f, 0.18f), 0.2f), false);
                Box("Volant", root, new Vector3(-0.42f, 1.18f, 0.62f), new Vector3(0.36f, 0.02f, 0.36f), _black, false, new Vector3(-65f, 0f, 0f), PrimitiveType.Cylinder);
                // Ailerons, chromes, phares, plaques.
                foreach (var x in new[] { -0.86f, 0.86f })
                    Box("Aileron", root, new Vector3(x, 1.02f, -2.15f), new Vector3(0.1f, 0.22f, 0.7f), paint, false, new Vector3(-10f, 0f, 0f));
                foreach (var z in new[] { -2.55f, 2.55f })
                    Box("Pare-chocs", root, new Vector3(0f, 0.42f, z), new Vector3(1.95f, 0.14f, 0.1f), _chromeCar, false);
                Box("Calandre", root, new Vector3(0f, 0.65f, 2.51f), new Vector3(1.2f, 0.25f, 0.03f), _chromeCar, false);
                Box("Baguette", root, new Vector3(0.955f, 0.72f, 0f), new Vector3(0.01f, 0.04f, 4.6f), _chromeCar, false);
                Box("Baguette", root, new Vector3(-0.955f, 0.72f, 0f), new Vector3(0.01f, 0.04f, 4.6f), _chromeCar, false);
                var headlights = new List<Renderer>();
                foreach (var x in new[] { -0.7f, 0.7f })
                {
                    var hl = Box("Phare", root, new Vector3(x, 0.78f, 2.5f), new Vector3(0.24f, 0.24f, 0.06f), GetMaterial("PhareVoiture1957", new Color(0.85f, 0.85f, 0.75f), 0.8f, Color.black), false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    hl.isStatic = false;
                    headlights.Add(hl.GetComponent<Renderer>());
                    var tail = Box("Feu arrière", root, new Vector3(x, 0.85f, -2.52f), new Vector3(0.18f, 0.12f, 0.03f), GetMaterial("FeuArriere1957", new Color(0.5f, 0.05f, 0.04f), 0.6f, Color.black), false);
                    tail.isStatic = false;
                    headlights.Add(tail.GetComponent<Renderer>());
                }
                car.headlights = headlights.ToArray();
                var beam = PointLight(root, "Éclat de l'alarme", new Vector3(0f, 1f, 2.9f), new Color(1f, 0.92f, 0.7f), 3f, 7f, false);
                beam.gameObject.isStatic = false;
                beam.enabled = false;
                car.headlightBeams = new[] { beam };
                foreach (var (z, yaw) in new[] { (2.585f, 0f), (-2.585f, 180f) })
                {
                    Box("Plaque", root, new Vector3(0f, 0.55f, z), new Vector3(0.5f, 0.12f, 0.01f), _plate, false);
                    Label3D(root, car.plate, new Vector3(0f, 0.55f, z + (z > 0 ? 0.008f : -0.008f)), yaw, 0.008f, new Color(0.85f, 0.85f, 0.8f));
                }
                foreach (var x in new[] { -0.86f, 0.86f })
                foreach (var z in new[] { -1.6f, 1.55f })
                {
                    Box("Roue", root, new Vector3(x, 0.36f, z), new Vector3(0.72f, 0.12f, 0.72f), _tire, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Enjoliveur", root, new Vector3(x * 1.08f, 0.36f, z), new Vector3(0.36f, 0.02f, 0.36f), _chromeCar, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }

                // Portière conducteur (animée quand le Passager sort).
                var driverDoor = Pivot(root, "Portière conducteur", new Vector3(-0.96f, 0f, 0.7f), 0f);
                Box("Panneau de portière", driverDoor, new Vector3(-0.01f, 0.75f, -0.6f), new Vector3(0.04f, 0.55f, 1.2f), paint, false);
                SetStaticRecursively(driverDoor, false);
                car.driverDoor = driverDoor;
                car.seat = Marker(root, "Siège du Passager", new Vector3(-0.42f, 0.45f, 0.15f));
                car.exitPoint = Marker(root, "Sortie du Passager", new Vector3(-1.7f, 0f, 0.2f));

                // Klaxon / alarme.
                var horn = root.gameObject.AddComponent<AudioSource>();
                horn.playOnAwake = false;
                Spatial(horn, 3f, 40f);
                car.horn = horn;

                // Boîte à gants (on vise la vitre avant droite) : la portière passager s'ouvre.
                var glove = Pivot(root, "Contenant - la boîte à gants", new Vector3(0.86f, 0f, 0.35f), 0f);
                var gcol = glove.gameObject.AddComponent<BoxCollider>();
                gcol.center = new Vector3(0f, 1.18f, 0f);
                gcol.size = new Vector3(0.12f, 0.45f, 0.9f);
                var gc = glove.gameObject.AddComponent<LootContainer>();
                gc.containerName = "la boîte à gants";
                gc.car = car;
                var passengerDoor = Pivot(glove, "Portière passager", new Vector3(0.1f, 0f, 0.35f), 0f);
                Box("Panneau de portière", passengerDoor, new Vector3(0f, 0.75f, -0.6f), new Vector3(0.04f, 0.55f, 1.2f), paint, false);
                SetStaticRecursively(passengerDoor, false);
                gc.lid = passengerDoor;
                gc.lidOpenEuler = new Vector3(0f, 60f, 0f);
                gc.itemPoint = Marker(glove, "Objet caché", new Vector3(0.75f, 0.05f, 0f));
                Containers.Add(gc);

                // Coffre (malle arrière) : clé du tableau, sinon pied de biche.
                var trunk = Pivot(root, "Contenant - le coffre de la voiture", new Vector3(0f, 0.93f, -1.85f), 0f);
                var tcol = trunk.gameObject.AddComponent<BoxCollider>();
                tcol.center = new Vector3(0f, 0.08f, 0f);
                tcol.size = new Vector3(1.7f, 0.12f, 1.2f);
                var tc = trunk.gameObject.AddComponent<LootContainer>();
                tc.containerName = "le coffre de la voiture";
                tc.car = car;
                tc.carTrunk = true;
                var lid = Pivot(trunk, "Capot de malle", new Vector3(0f, 0.02f, 0.62f), 0f);
                Box("Capot de malle", lid, new Vector3(0f, 0.04f, -0.62f), new Vector3(1.84f, 0.06f, 1.25f), paint, false);
                Box("Serrure", lid, new Vector3(0f, -0.02f, -1.25f), new Vector3(0.08f, 0.06f, 0.03f), _chromeCar, false);
                SetStaticRecursively(lid, false);
                tc.lid = lid;
                tc.lidOpenEuler = new Vector3(-75f, 0f, 0f);
                tc.itemPoint = Marker(trunk, "Objet caché", new Vector3(0f, 0.05f, -0.1f));
                Containers.Add(tc);
                return car;
            }

            // ==================================================================
            // Plan de l'étage (LevelLayout)
            // ==================================================================

            static void BuildLayout6(LevelLayout level1, Transform root, Transform ceilings, Transform doors, Transform points,
                List<NeonZone> zones, List<ParkedCar> cars, List<Vector3> loot)
            {
                var go = new GameObject("LevelLayout - Level 6");
                var layout = go.AddComponent<LevelLayout>();
                points.SetParent(go.transform, true);
                var t = go.transform;
                layout.levelNumber = GameManager.ParkingLevel;
                layout.levelName = "le parking souterrain";
                layout.mapPiecesRequired = 5;
                layout.hasPowerCuts = false;
                layout.poweredLights = null;

                float y0 = DeckY(0), y2 = DeckY(2);
                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 90f,
                    W(-22f, y0, 4.5f), W(-22f, y0, 7.5f), W(-20.5f, y0, 4.5f), W(-20.5f, y0, 7.5f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(-19f, y0, 9.5f), 90f);
                var lootW = new Vector3[loot.Count];
                for (int i = 0; i < loot.Count; i++) lootW[i] = W(loot[i].x, loot[i].y, loot[i].z);
                layout.lootPoints = Points(Group("Butin", t), 0f, lootW);
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero);

                // Rondes : les allées des 3 niveaux.
                var patrol = new List<Vector3>();
                for (int d = 0; d < 3; d++)
                    foreach (var x in new[] { -18f, -9f, 0f, 9f, 18f })
                        foreach (var z in new[] { 9f, 27f })
                            patrol.Add(W(x, DeckY(d), z));
                layout.parkingPatrolPoints = Points(Group("Allées", t), 0f, patrol.ToArray());
                layout.patrolPoints = layout.parkingPatrolPoints;

                layout.cars = cars.ToArray();
                layout.neonZones = zones.ToArray();
                layout.passengerCount = 11;
                layout.watchmanSpawn = Point(t, "Gardien", W(-12f, y2, 30f), 180f);
                layout.crewmateSpawn = Point(t, "Équipier", W(12f, y2, 27f), 180f);

                // Le camion de l'Équipier sert de prison (comme la lingerie du Level 3), ouvert de l'extérieur sans clé.
                layout.laundryBounds = new Bounds(W(6f, y2 + 2.2f, 30f), new Vector3(2.4f, 2.6f, 6f));
                layout.laundryPrisonPoint = points.Find("Prison (camion)");
                layout.laundryDoorPoint = points.Find("Devant le camion");
                layout.laundryDropPoint = points.Find("Cabine du camion");
                layout.laundryKeyPoints = new Transform[0];
                layout.prisonOpensFromOutside = true;
                layout.prisonName = "le camion";

                // Sortie : le monte-charge du niveau -3 (tout le monde dedans ou juste devant).
                layout.hasExitDoor = true;
                layout.exitZone = new Bounds(W(20.5f, y2 + 1.5f, 18f), new Vector3(7f, 3.2f, 9f));
                layout.exitHint = "Appeler le monte-charge et remonter à la boutique (tout le monde dans la cage, chariot compris)";

                // Carte : un plateau par niveau (la mini-carte n'affiche que le niveau du joueur).
                var rooms = new List<LevelLayout.RoomInfo>
                {
                    RoomAt("Guérite", 13.5f, 19f, 30.5f, 36f, 0),
                    RoomAt("Local technique", -6f, 0f, 31f, 36f, 1),
                    RoomAt("Camion", 4.8f, 7.2f, 24f, 36f, 2),
                    RoomAt("Monte-charge", 19.5f, 24f, 14f, 22f, 2),
                    RoomAt("Ascenseur", -24f, -17f, 1f, 11f, 0),
                };
                for (int d = 0; d < 3; d++)
                {
                    rooms.Add(RoomAt($"Niveau {-1 - d} · ouest", -24f, -8f, 0f, 36f, d));
                    rooms.Add(RoomAt($"Niveau {-1 - d} · centre", -8f, 8f, 0f, 36f, d));
                    rooms.Add(RoomAt($"Niveau {-1 - d} · est", 8f, 24f, 0f, 36f, d));
                }
                layout.rooms = rooms.ToArray();
                layout.mapBounds = new Bounds(W(0f, -3.2f, 18f), new Vector3(50f, 10f, 38f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                layout.spawnZone = new Bounds(W(-20.5f, y0 + 1.5f, 6f), new Vector3(7f, 3.2f, 10f));
                layout.navMeshBounds = new Bounds(W(0f, -3.2f, 18f), new Vector3(50f, 10.5f, 38f));
                layout.navMeshIgnore = new[] { ceilings, doors };

                // Brume froide du parking.
                var fogGo = new GameObject("Ambiance du parking");
                fogGo.transform.SetParent(root, false);
                var fog = fogGo.AddComponent<AmbianceZone>();
                fog.bounds = new Bounds(W(0f, -3.2f, 18f), new Vector3(50f, 10.5f, 38f));
                fog.fogColor = new Color(0.02f, 0.025f, 0.03f);
                fog.fogDensity = 0.035f;
            }

            static LevelLayout.RoomInfo RoomAt(string name, float x0, float x1, float z0, float z1, int deck) => new()
            {
                name = name,
                bounds = new Bounds(W((x0 + x1) / 2f, DeckY(deck) + 1.45f, (z0 + z1) / 2f), new Vector3(x1 - x0, 3.1f, z1 - z0)),
            };

            // ==================================================================
            // Prefabs : les 3 monstres (d'après les planches de Claude Design, 08/12)
            // ==================================================================

            internal static (GameObject root, NavMeshAgent agent) Character(string name, float radius, float height)
            {
                var root = new GameObject(name);
                root.AddComponent<NetworkObject>();
                ConfigureTransform(root.AddComponent<NetworkTransform>());
                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = radius;
                agent.height = height;
                agent.acceleration = 10f;
                agent.angularSpeed = 360f;
                agent.stoppingDistance = 0.2f;
                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, height / 2f, 0f);
                col.radius = radius + 0.05f;
                col.height = height;
                root.AddComponent<NaturalMover>();
                return (root, agent);
            }

            internal static AudioSource Voice(GameObject root, float min, float max)
            {
                var a = root.AddComponent<AudioSource>();
                a.playOnAwake = false;
                Spatial(a, min, max);
                return a;
            }

            /// <summary>
            /// Points d'accroche des accessoires : os du modèle Mixamo, ou pivots de la silhouette provisoire.
            /// chestY / handY : décalage (vertical) jusqu'à la poitrine / la paume depuis le point d'accroche.
            /// </summary>
            internal struct Anchors
            {
                public Transform head, chest, hips, handR, handL, hipL, hipR, kneeL, kneeR, elbowL, elbowR;
                public float chestY, handY;
                public bool mixamo;
            }

            static Anchors RigAnchors(HumanRig rig) => new()
            {
                head = rig.head, chest = rig.torso, hips = rig.pelvis, handR = rig.elbowR, handL = rig.elbowL,
                hipL = rig.hipL, hipR = rig.hipR, kneeL = rig.kneeL, kneeR = rig.kneeR, elbowL = rig.elbowL, elbowR = rig.elbowR,
                chestY = 0.3f, handY = -0.29f,
            };

            static Anchors MixamoAnchors(Animator a)
            {
                var character = a.transform;
                Transform At(HumanBodyBones bone, string name) => MixamoKit.Attach(a, bone, name, character);
                var chestBone = a.GetBoneTransform(HumanBodyBones.UpperChest) != null ? HumanBodyBones.UpperChest : HumanBodyBones.Chest;
                return new Anchors
                {
                    head = At(HumanBodyBones.Head, "Accessoires (tête)"), chest = At(chestBone, "Accessoires (buste)"),
                    hips = At(HumanBodyBones.Hips, "Accessoires (bassin)"), handR = At(HumanBodyBones.RightHand, "Accessoires (main D)"),
                    handL = At(HumanBodyBones.LeftHand, "Accessoires (main G)"),
                    chestY = 0f, handY = -0.04f, mixamo = true,
                };
            }

            /// <summary>
            /// Une variante du corps : le personnage Mixamo du dossier (« characterKeyword » pour choisir entre plusieurs),
            /// sinon la silhouette provisoire. « dress » ajoute les accessoires de la planche (renvoie ceux à teinter).
            /// </summary>
            internal static MonsterFigure.Variant BuildVariant(Transform body, string name, string folder, string controller, string characterKeyword,
                float height, Dictionary<string, string[]> keywords, string[] loops, MixamoKit.StateSpec[] states,
                Dictionary<string, (string, float)[]> blends, System.Func<Transform, (HumanRig rig, Renderer[] tint)> placeholder,
                System.Func<Anchors, Renderer[]> dress)
            {
                var go = new GameObject(name);
                go.transform.SetParent(body, false);
                var v = new MonsterFigure.Variant { root = go };
                var animator = MixamoKit.Mount(go.transform, folder, controller, height, keywords, new HashSet<string>(loops), states, blends, out _, characterKeyword);
                if (animator != null)
                {
                    v.animator = animator;
                    var extra = dress(MixamoAnchors(animator)) ?? new Renderer[0];
                    // Teinte : le modèle entier (Mixamo mélange peau et vêtements), plus les accessoires teintables.
                    v.tint = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Cast<Renderer>().Concat(extra).ToArray();
                }
                else
                {
                    var (rig, tint) = placeholder(go.transform);
                    v.rig = rig;
                    var extra = dress(RigAnchors(rig)) ?? new Renderer[0];
                    v.tint = tint.Concat(extra).ToArray();
                }
                return v;
            }

            internal static MonsterFigure AddFigure(GameObject root, params MonsterFigure.Variant[] variants)
            {
                var figure = root.AddComponent<MonsterFigure>();
                figure.body = root.transform.Find("Corps");
                figure.variants = variants;
                figure.animator = variants[0].animator;
                figure.rig = variants[0].rig;
                for (int i = 1; i < variants.Length; i++) variants[i].root.SetActive(false);
                return figure;
            }

            internal static Transform Body(GameObject root)
            {
                var body = new GameObject("Corps").transform;
                body.SetParent(root.transform, false);
                return body;
            }

            internal static Renderer R(GameObject go) => go.GetComponent<Renderer>();

            /// <summary>Garde une seule coiffure de la silhouette provisoire (0 courte, 1 longue, 2 chignon).</summary>
            internal static void KeepHair(Transform figure, int keep)
            {
                foreach (var t in figure.GetComponentsInChildren<Transform>(true))
                    for (int i = 0; i < 3; i++)
                        if (t.name == "Cheveux - Coiffure " + i && i != keep) t.gameObject.SetActive(false);
            }

            /// <summary>Yeux blancs sans pupille dans des orbites sombres (par-dessus les yeux de la silhouette).</summary>
            static void BlindEyes(Transform head)
            {
                var socket = GetMaterial("OrbiteSombre", Hex("2A2622"), 0.1f);
                var blind = GetMaterial("OeilVide", Hex("F4F2E8"), 0.6f, Hex("F4F2E8") * 0.25f);
                foreach (var side in new[] { -1f, 1f })
                {
                    Visual(PrimitiveType.Sphere, "Orbite", head, new Vector3(side * 0.042f, 0.136f, 0.1f), new Vector3(0.062f, 0.046f, 0.022f), socket);
                    Visual(PrimitiveType.Sphere, "Œil vide", head, new Vector3(side * 0.042f, 0.135f, 0.11f), new Vector3(0.042f, 0.03f, 0.012f), blind);
                }
            }

            /// <summary>Poussière sur les épaules et le chapeau (taches claires).</summary>
            static void Dust(Transform chest, float chestY, Transform head)
            {
                var dust = GetMaterial("PoussiereClient", Hex("B5AE9E"), 0.02f);
                foreach (var side in new[] { -1f, 1f })
                    Visual(PrimitiveType.Sphere, "Poussière (épaule)", chest, new Vector3(side * 0.17f, chestY + 0.14f, 0.01f), new Vector3(0.12f, 0.015f, 0.1f), dust);
                if (head != null) Visual(PrimitiveType.Sphere, "Poussière (tête)", head, new Vector3(0.02f, 0.285f, -0.01f), new Vector3(0.1f, 0.01f, 0.08f), dust);
            }

            /// <summary>
            /// Les Passagers : 2 variantes (homme en pardessus et feutre, femme en robe 50s, gants longs, bibi à voilette,
            /// sac à main), peau grise poussiéreuse, yeux blancs. Manteau ou robe teinté par client (11 clients, 2 modèles).
            /// </summary>
            public static GameObject BuildPassengerPrefab()
            {
                CreateMaterials6();
                var (root, _) = Character("Passager", 0.3f, 1.75f);
                var monster = root.AddComponent<PassengerMonster>();
                var body = Body(root);
                // « HeadUp » n'a pas d'animation : c'est le code qui relève la tête depuis la pose Sitting (2 s).
                var keywords = new Dictionary<string, string[]>
                {
                    ["Debout"] = new[] { "standup", "stand up", "sitting to standing", "getting up", "leve" },
                    ["Assis"] = new[] { "sitting", "sit", "assis" },
                    ["Ecoute"] = new[] { "look", "listen", "ecoute" },
                    ["Marche"] = new[] { "walk", "marche" },
                    ["Course"] = new[] { "run", "course" },
                    ["Coup"] = new[] { "attack", "punch", "hit", "coup" },
                };
                var states = new[]
                {
                    new MixamoKit.StateSpec("Assis", "Assis", null, 0.3f, (int)PassengerState.Assis, (int)PassengerState.Eveille),
                    new MixamoKit.StateSpec("Sortie", "Debout", "Ecoute", 0.25f, (int)PassengerState.Sortie),
                    new MixamoKit.StateSpec("Écoute", "Ecoute", "Marche", 0.3f, (int)PassengerState.Ecoute, (int)PassengerState.Etourdi),
                    new MixamoKit.StateSpec("Marche", null, "Marche", 0.2f, (int)PassengerState.Traque, (int)PassengerState.Retour),
                };
                var blends = new Dictionary<string, (string, float)[]> { ["Marche"] = new[] { ("Ecoute", 0f), ("Marche", 1f), ("Course", 3f) } };
                var loops = new[] { "Assis", "Ecoute", "Marche", "Course" };
                const string folder = "Assets/_HotelDeNuit/Models/Passager";
                var skin = GetMaterial("PeauCendree", Hex("8F8B82"), 0.15f);
                var felt = GetMaterial("FeutreChapeau", Hex("4E463E"), 0.1f);
                var coat = GetMaterial("PardessusPassager", Hex("7A7262"), 0.12f);
                var dress = GetMaterial("RobePassagere", Hex("A38A88"), 0.15f);
                var collar = GetMaterial("ChemiseJaunie", Hex("D8D0BC"), 0.1f);

                var man = BuildVariant(body, "Homme", folder, "Passager_Homme_Animator", "homme", 1.75f, keywords, loops, states, blends,
                    t =>
                    {
                        var rig = Level4Builder.BuildFigure(t, coat, GetMaterial("CostumePassager", Hex("5C5A5C"), 0.15f), skin,
                            GetMaterial("CheveuxPoussiere", Hex("6A665E"), 0.1f), GetMaterial("ChaussuresPassager", Hex("1E1814"), 0.4f));
                        KeepHair(t, 0);
                        BlindEyes(rig.head);
                        return (rig, t.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial == coat).ToArray());
                    },
                    a =>
                    {
                        var tinted = new List<Renderer>();
                        Visual(PrimitiveType.Cylinder, "Feutre (bord)", a.head, new Vector3(0f, 0.22f, 0.005f), new Vector3(0.33f, 0.008f, 0.33f), felt, new Vector3(-6f, 0f, 0f));
                        Visual(PrimitiveType.Cylinder, "Feutre (calotte)", a.head, new Vector3(0f, 0.265f, 0f), new Vector3(0.2f, 0.05f, 0.21f), felt);
                        Visual(PrimitiveType.Cylinder, "Feutre (ruban)", a.head, new Vector3(0f, 0.233f, 0f), new Vector3(0.205f, 0.012f, 0.215f), _black);
                        if (!a.mixamo)
                        {
                            // Pardessus long jusqu'aux genoux (rigide, sur le bassin), col de chemise et cravate.
                            tinted.Add(R(Visual(PrimitiveType.Cylinder, "Pardessus (pans)", a.hips, new Vector3(0f, -0.3f, 0f), new Vector3(0.43f, 0.3f, 0.31f), coat)));
                            Visual(PrimitiveType.Cube, "Cravate", a.chest, new Vector3(0f, a.chestY + 0.02f, 0.122f), new Vector3(0.035f, 0.2f, 0.01f), GetMaterial("CravatePassager", Hex("5A1E1E"), 0.3f));
                            Visual(PrimitiveType.Cube, "Col de chemise", a.chest, new Vector3(0f, a.chestY + 0.13f, 0.115f), new Vector3(0.09f, 0.05f, 0.012f), collar);
                        }
                        Dust(a.chest, a.chestY, a.head);
                        return tinted.ToArray();
                    });

                var woman = BuildVariant(body, "Femme", folder, "Passager_Femme_Animator", "femme", 1.7f, keywords, loops, states, blends,
                    t =>
                    {
                        var rig = Level4Builder.BuildFigure(t, dress, GetMaterial("BasGris", Hex("7E7A74"), 0.2f), skin,
                            GetMaterial("CheveuxPassagere", Hex("3E3A36"), 0.15f), GetMaterial("EscarpinsPassagere", Hex("3A2A28"), 0.4f));
                        KeepHair(t, 2);
                        BlindEyes(rig.head);
                        return (rig, t.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterial == dress).ToArray());
                    },
                    a =>
                    {
                        var tinted = new List<Renderer>();
                        var hat = GetMaterial("BibiPassagere", Hex("5E3A44"), 0.2f);
                        Visual(PrimitiveType.Cylinder, "Bibi", a.head, new Vector3(0f, 0.25f, 0.03f), new Vector3(0.15f, 0.035f, 0.14f), hat, new Vector3(-12f, 0f, 0f));
                        Visual(PrimitiveType.Cube, "Voilette", a.head, new Vector3(0f, 0.16f, 0.12f), new Vector3(0.2f, 0.11f, 0.008f), Transparent("Voilette", new Color(0.12f, 0.1f, 0.1f, 0.45f), 0.2f));
                        var bag = GetMaterial("SacAMain", Hex("3A1E22"), 0.5f);
                        Visual(PrimitiveType.Cube, "Sac à main", a.handL, new Vector3(0f, a.handY - 0.11f, 0.02f), new Vector3(0.05f, 0.12f, 0.16f), bag);
                        Visual(PrimitiveType.Cube, "Anse du sac", a.handL, new Vector3(0f, a.handY - 0.03f, 0.02f), new Vector3(0.012f, 0.06f, 0.08f), bag);
                        if (!a.mixamo)
                        {
                            // Robe cintrée : jupe évasée jusque sous le genou, ceinture ; gants longs jusqu'au coude.
                            tinted.Add(R(Visual(PrimitiveType.Cylinder, "Robe (jupe)", a.hips, new Vector3(0f, -0.33f, 0f), new Vector3(0.5f, 0.33f, 0.42f), dress)));
                            Visual(PrimitiveType.Cylinder, "Ceinture", a.chest, new Vector3(0f, 0.03f, 0f), new Vector3(0.37f, 0.03f, 0.27f), GetMaterial("CeinturePassagere", Hex("5A3A3E"), 0.3f));
                            Visual(PrimitiveType.Cube, "Col claudine", a.chest, new Vector3(0f, a.chestY + 0.13f, 0.11f), new Vector3(0.12f, 0.03f, 0.012f), collar);
                            var glove = GetMaterial("GantsLongs", Hex("D8D2C4"), 0.2f);
                            foreach (var elbow in new[] { a.elbowL, a.elbowR })
                            {
                                Visual(PrimitiveType.Capsule, "Gant long", elbow, new Vector3(0f, -0.16f, 0f), new Vector3(0.075f, 0.15f, 0.075f), glove);
                                Visual(PrimitiveType.Sphere, "Gant (main)", elbow, new Vector3(0f, -0.29f, 0.01f), new Vector3(0.075f, 0.105f, 0.05f), glove);
                            }
                        }
                        Dust(a.chest, a.chestY, null);
                        return tinted.ToArray();
                    });

                monster.figure = AddFigure(root, man, woman);
                monster.figure.headPitch = 48f; // tête sur la poitrine dès l'apparition
                monster.voice = Voice(root, 2f, 18f);
                return SavePrefab(root, "Passager");
            }

            /// <summary>
            /// Le Gardien : 2 m, maigre, uniforme bleu nuit 1957 à boutons et galons de laiton, étoile, casquette à plaque
            /// dorée ; le visage toujours dans l'ombre (masque noir sans éclairage) ; bras trop longs, lampe torche éteinte.
            /// </summary>
            public static GameObject BuildWatchmanPrefab()
            {
                CreateMaterials6();
                var (root, _) = Character("Gardien", 0.32f, 2f);
                var monster = root.AddComponent<WatchmanMonster>();
                var body = Body(root);
                // « Freeze » n'a pas d'animation : l'Animator est mis en pause (speed = 0) dans la pose exacte.
                var keywords = new Dictionary<string, string[]>
                {
                    ["Repos"] = new[] { "idle", "repos" },
                    ["Marche"] = new[] { "walk", "marche" },
                    ["Course"] = new[] { "run", "course" },
                    ["Coup"] = new[] { "attack", "grab", "hit", "coup" },
                };
                var states = new[]
                {
                    new MixamoKit.StateSpec("Marche", null, "Marche", 0f, (int)WatchmanState.Fige, (int)WatchmanState.Rode, (int)WatchmanState.Chasse, (int)WatchmanState.Etourdi),
                };
                var blends = new Dictionary<string, (string, float)[]> { ["Marche"] = new[] { ("Repos", 0f), ("Marche", 1.5f), ("Course", 3.8f) } };
                var uniform = GetMaterial("UniformeGardien", Hex("1E2430"), 0.2f);
                var brass = GetMaterial("LaitonTerni", Hex("B8A252"), 0.55f);

                var v = BuildVariant(body, "Gardien", "Assets/_HotelDeNuit/Models/Gardien", "Gardien_Animator", null, 2f, keywords,
                    new[] { "Repos", "Marche", "Course" }, states, blends,
                    t =>
                    {
                        var rig = Level4Builder.BuildFigure(t, uniform, uniform, GetMaterial("PeauGardien", Hex("6E6A62"), 0.15f),
                            GetMaterial("CheveuxGardien", Hex("0C0C0C"), 0.2f), GetMaterial("ChaussuresGardien", Hex("0A0A0A"), 0.6f));
                        KeepHair(t, 0);
                        // 2 m, maigre, et des avant-bras trop longs : les mains tombent jusqu'aux genoux.
                        t.localScale = new Vector3(0.9f, 1.14f, 0.9f);
                        rig.elbowL.localScale = rig.elbowR.localScale = new Vector3(0.9f, 1.3f, 0.9f);
                        return (rig, new Renderer[0]);
                    },
                    a =>
                    {
                        var cap = GetMaterial("CasquetteGardien", Hex("161B26"), 0.3f);
                        Visual(PrimitiveType.Cylinder, "Casquette", a.head, new Vector3(0f, 0.22f, 0f), new Vector3(0.23f, 0.05f, 0.24f), cap);
                        Visual(PrimitiveType.Cylinder, "Calot de la casquette", a.head, new Vector3(0f, 0.27f, -0.005f), new Vector3(0.27f, 0.012f, 0.28f), cap);
                        Visual(PrimitiveType.Cube, "Visière", a.head, new Vector3(0f, 0.185f, 0.125f), new Vector3(0.22f, 0.015f, 0.11f), _black, new Vector3(12f, 0f, 0f));
                        Visual(PrimitiveType.Cube, "Plaque dorée", a.head, new Vector3(0f, 0.235f, 0.123f), new Vector3(0.04f, 0.035f, 0.008f), brass);
                        // Le visage : un masque d'ombre noir mat, sans éclairage (on ne voit jamais ses yeux, même à la lampe).
                        Visual(PrimitiveType.Cube, "Ombre du visage", a.head, new Vector3(0f, 0.1f, 0.103f), new Vector3(0.19f, 0.17f, 0.035f), Unlit("OmbreVisage", Color.black));
                        // Étoile (deux carrés croisés) et boutons de laiton en double rangée, ceinture à boucle.
                        Visual(PrimitiveType.Cube, "Étoile", a.chest, new Vector3(0.09f, a.chestY + 0.1f, 0.125f), new Vector3(0.045f, 0.045f, 0.008f), brass, new Vector3(0f, 0f, 45f));
                        Visual(PrimitiveType.Cube, "Étoile", a.chest, new Vector3(0.09f, a.chestY + 0.1f, 0.126f), new Vector3(0.045f, 0.045f, 0.008f), brass);
                        for (int i = 0; i < 5; i++)
                            foreach (var x in new[] { -0.035f, 0.035f })
                                Visual(PrimitiveType.Sphere, "Bouton", a.chest, new Vector3(x, a.chestY + 0.12f - i * 0.075f, 0.123f), Vector3.one * 0.018f, brass);
                        Visual(PrimitiveType.Cylinder, "Ceinture", a.hips, new Vector3(0f, 0.05f, 0f), new Vector3(0.39f, 0.025f, 0.28f), _black);
                        Visual(PrimitiveType.Cube, "Boucle", a.hips, new Vector3(0f, 0.05f, 0.14f), new Vector3(0.04f, 0.035f, 0.01f), brass);
                        // Lampe torche ÉTEINTE dans la main droite.
                        Visual(PrimitiveType.Cylinder, "Lampe éteinte", a.handR, new Vector3(0f, a.handY - 0.08f, 0.03f), new Vector3(0.05f, 0.11f, 0.05f), _black);
                        Visual(PrimitiveType.Cylinder, "Verre éteint", a.handR, new Vector3(0f, a.handY - 0.19f, 0.03f), new Vector3(0.065f, 0.02f, 0.065f), _metal);
                        if (!a.mixamo)
                            // Galon doré le long du pantalon.
                            foreach (var (hip, knee, side) in new[] { (a.hipL, a.kneeL, -1f), (a.hipR, a.kneeR, 1f) })
                            {
                                Visual(PrimitiveType.Cube, "Galon", hip, new Vector3(side * 0.078f, -0.22f, 0f), new Vector3(0.008f, 0.46f, 0.018f), brass);
                                Visual(PrimitiveType.Cube, "Galon", knee, new Vector3(side * 0.062f, -0.2f, 0f), new Vector3(0.008f, 0.42f, 0.018f), brass);
                            }
                        return null;
                    });
                monster.figure = AddFigure(root, v);
                monster.figure.forearmScale = 1.15f;
                monster.voice = Voice(root, 2f, 20f);
                monster.steps = Voice(root, 1.5f, 16f);
                return SavePrefab(root, "Gardien");
            }

            /// <summary>
            /// L'Équipier : le corps même d'un joueur (de loin, on le prend pour un coéquipier), mais combinaison délavée,
            /// déchirée, boue et sang séché, bandes ternies, peau grise, casque plus bas (l'ombre cache les yeux), mâchoire
            /// trop longue et bouche entrouverte, talkie à l'épaule avec son voyant rouge — seul point lumineux sur lui.
            /// </summary>
            public static GameObject BuildCrewmatePrefab()
            {
                CreateMaterials6();
                CreateTruckMaterials();
                var (root, _) = Character("Equipier", 0.3f, 1.78f);
                var monster = root.AddComponent<CrewmateMonster>();
                var body = Body(root);
                // Ordre important : « crouched walking » doit être reconnu avant « crouch » et « walk ».
                var keywords = new Dictionary<string, string[]>
                {
                    ["MarcheAccroupi"] = new[] { "crouchwalk", "crouch walk", "crouched walk", "crouched_walk" },
                    ["Accroupi"] = new[] { "crouch", "accroupi" },
                    ["Talkie"] = new[] { "talk", "phone", "talkie", "radio" },
                    ["Traine"] = new[] { "drag", "pull", "traine" },
                    ["Repos"] = new[] { "idle", "repos" },
                    ["Marche"] = new[] { "walk", "sneak", "marche" },
                    ["Course"] = new[] { "run", "course" },
                    ["Coup"] = new[] { "attack", "punch", "grab", "coup" },
                };
                var states = new[]
                {
                    new MixamoKit.StateSpec("Marche", null, "Marche", 0.2f, (int)CrewmateState.Rode, (int)CrewmateState.Poursuite, (int)CrewmateState.VersCamion),
                    new MixamoKit.StateSpec("Traîne", "Traine", "Marche", 0.2f, (int)CrewmateState.Escorte),
                    new MixamoKit.StateSpec("Talkie", "Talkie", "Repos", 0.3f, (int)CrewmateState.OuvreCamion),
                    new MixamoKit.StateSpec("Accroupi", "Accroupi", "Repos", 0.15f, (int)CrewmateState.Etourdi),
                };
                var blends = new Dictionary<string, (string, float)[]> { ["Marche"] = new[] { ("Repos", 0f), ("Marche", 1f), ("Course", 3.2f) } };

                var v = BuildVariant(body, "Equipier", "Assets/_HotelDeNuit/Models/Equipier", "Equipier_Animator", null, 1.78f, keywords,
                    new[] { "Repos", "Marche", "Course", "Accroupi", "MarcheAccroupi", "Talkie", "Traine" }, states, blends,
                    t =>
                    {
                        // Le modèle du joueur, vieilli.
                        var (rig, all, suit, torch) = BuildScavengerBody(t);
                        Object.DestroyImmediate(torch);
                        var aged = GetMaterial("CombinaisonVieillie", Hex("5A6A80"), 0.12f);
                        var grey = GetMaterial("PeauGrise", Hex("7C786F"), 0.15f);
                        var dull = GetMaterial("BandeTernie", Hex("8C8C7C"), 0.15f);
                        foreach (var r in suit) if (r != null) r.sharedMaterial = aged;
                        foreach (var r in all)
                        {
                            if (r == null || r.sharedMaterial == null) continue;
                            if (r.sharedMaterial.name == "PeauJoueur") r.sharedMaterial = grey;
                            else if (r.sharedMaterial.name == "BandeReflechissante") r.sharedMaterial = dull;
                            else if (r.sharedMaterial.name == "LevresClient") r.gameObject.SetActive(false);
                        }
                        // Casque plus bas sur les yeux ; frontale morte ; mâchoire trop longue.
                        foreach (var tr in t.GetComponentsInChildren<Transform>(true))
                        {
                            if (tr.name is "Casque" or "Bord du casque" or "Lampe frontale" or "Verre de la frontale")
                            {
                                tr.localPosition += new Vector3(0f, -0.035f, 0.01f);
                                tr.localRotation = Quaternion.Euler(8f, 0f, 0f) * tr.localRotation;
                            }
                            if (tr.name == "Verre de la frontale") tr.GetComponent<Renderer>().sharedMaterial = _black;
                            if (tr.name == "Peau (mâchoire)")
                            {
                                tr.localScale = Vector3.Scale(tr.localScale, new Vector3(0.95f, 1.45f, 1f));
                                tr.localPosition += new Vector3(0f, -0.03f, 0f);
                            }
                        }
                        return (rig, new Renderer[0]);
                    },
                    a =>
                    {
                        var shadow = Unlit("OmbreVisage", Color.black);
                        if (!a.mixamo)
                        {
                            // L'ombre du casque sur les yeux ; la bouche entrouverte et ses dents (visibles seulement de près).
                            Visual(PrimitiveType.Cube, "Ombre sous le casque", a.head, new Vector3(0f, 0.14f, 0.1f), new Vector3(0.18f, 0.06f, 0.03f), shadow);
                            Visual(PrimitiveType.Sphere, "Bouche entrouverte", a.head, new Vector3(0f, 0.025f, 0.11f), new Vector3(0.06f, 0.045f, 0.02f), shadow);
                            var teeth = GetMaterial("DentsJaunies", Hex("C8BE9A"), 0.4f);
                            foreach (var x in new[] { -0.018f, 0f, 0.018f })
                                Visual(PrimitiveType.Cube, "Dent", a.head, new Vector3(x, 0.042f, 0.118f), new Vector3(0.012f, 0.014f, 0.006f), teeth);
                        }
                        // Boue, graisse, sang séché, déchirures.
                        var mud = GetMaterial("BoueGraisse", Hex("3A2A1C"), 0.1f);
                        var blood = GetMaterial("SangSeche", Hex("5A1A14"), 0.3f);
                        var tear = GetMaterial("Dechirure", Hex("141414"), 0.05f);
                        Visual(PrimitiveType.Sphere, "Sang séché", a.chest, new Vector3(0.05f, a.chestY - 0.02f, 0.122f), new Vector3(0.05f, 0.04f, 0.01f), blood);
                        Visual(PrimitiveType.Cube, "Coulure", a.chest, new Vector3(0.05f, a.chestY - 0.09f, 0.122f), new Vector3(0.008f, 0.12f, 0.006f), blood);
                        Visual(PrimitiveType.Cube, "Déchirure", a.chest, new Vector3(-0.1f, a.chestY + 0.05f, 0.12f), new Vector3(0.05f, 0.07f, 0.006f), tear, new Vector3(0f, 0f, 20f));
                        Visual(PrimitiveType.Sphere, "Boue", a.chest, new Vector3(-0.02f, a.chestY - 0.2f, 0.12f), new Vector3(0.11f, 0.06f, 0.012f), mud);
                        if (!a.mixamo)
                        {
                            Visual(PrimitiveType.Sphere, "Boue (genou)", a.kneeR, new Vector3(0f, -0.04f, 0.065f), new Vector3(0.1f, 0.1f, 0.012f), mud);
                            Visual(PrimitiveType.Sphere, "Boue (cuisse)", a.hipL, new Vector3(0f, -0.3f, 0.08f), new Vector3(0.09f, 0.14f, 0.012f), mud);
                            Visual(PrimitiveType.Cube, "Déchirure (jambe)", a.kneeL, new Vector3(0.02f, -0.15f, 0.065f), new Vector3(0.04f, 0.09f, 0.005f), tear, new Vector3(0f, 0f, -25f));
                        }
                        // Talkie à l'épaule gauche, antenne, voyant rouge qui clignote doucement.
                        Visual(PrimitiveType.Cube, "Talkie", a.chest, new Vector3(-0.14f, a.chestY + 0.11f, 0.11f), new Vector3(0.06f, 0.11f, 0.035f), _black);
                        Visual(PrimitiveType.Cylinder, "Antenne", a.chest, new Vector3(-0.155f, a.chestY + 0.2f, 0.11f), new Vector3(0.008f, 0.04f, 0.008f), _black);
                        var led = Visual(PrimitiveType.Sphere, "Voyant du talkie", a.chest, new Vector3(-0.125f, a.chestY + 0.15f, 0.13f), Vector3.one * 0.014f,
                            GetMaterial("VoyantTalkie", Hex("FF2A1A"), 0.6f, Hex("FF2A1A") * 4f));
                        var light = PointLight(a.chest, "Lueur du voyant", Vector3.zero, Hex("FF2A1A"), 0.07f, 0.55f, false);
                        light.transform.localPosition = new Vector3(-0.125f, a.chestY + 0.15f, 0.17f);
                        light.gameObject.isStatic = false;
                        var blink = led.AddComponent<SlowBlink>();
                        blink.renderers = new[] { R(led) };
                        blink.lights = new[] { light };
                        return null;
                    });
                monster.figure = AddFigure(root, v);
                monster.voice = Voice(root, 2f, 22f);
                monster.steps = Voice(root, 1.5f, 14f);
                return SavePrefab(root, "Equipier");
            }
        }
    }
}
