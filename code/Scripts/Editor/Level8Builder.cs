using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 8 : les Ateliers et la Costumerie (z + 900), l'arrière du Théâtre Valcourt, d'après le document de
        /// Claude Design (08/12). Trois étages reliés par un escalier (joueurs, Costumière) et par un monte-charge à
        /// contrepoids (le seul chemin du chariot) :
        ///   y 0   : la menuiserie des décors (arrivée, console de départ, établis, décors peints).
        ///   y 4,5 : la costumerie (20 places de mannequins, dont 6 libres pour la Costumière ; portants, machines à coudre).
        ///   y 9   : la réserve des accessoires sous les toits (le costume du Maître et la clé du balcon, le programme).
        ///   Escalier à l'ouest (deux rampes l'une à côté de l'autre), monte-charge à l'est (x 8..12, z 9..13,6).
        /// </summary>
        static partial class Level8Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 900f);
            const float FH = 4.5f; // hauteur d'un étage

            static Material _plaster8, _planks, _sawdust, _rawWood, _canvas, _pinRed, _tapeYellow, _steelBlade, _burlap8,
                _red8, _ochre, _velvetRed, _thread, _iron, _black8, _flatSky, _flatForest, _flatCastle, _bulbYellow;

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            static void CreateMaterials8()
            {
                _plaster8 = GetMaterial("PlatreAtelier", new Color(0.52f, 0.46f, 0.36f), 0.15f);
                _planks = GetMaterial("PlancherAtelier", new Color(0.36f, 0.27f, 0.17f), 0.25f);
                _sawdust = GetMaterial("SolSciure", new Color(0.45f, 0.37f, 0.25f), 0.1f);
                _rawWood = GetMaterial("BoisAtelier", new Color(0.62f, 0.5f, 0.32f), 0.2f);
                _canvas = GetMaterial("ToileMannequin", new Color(0.78f, 0.68f, 0.5f), 0.15f);
                _pinRed = GetMaterial("PeloteRouge", new Color(0.55f, 0.1f, 0.1f), 0.3f);
                _tapeYellow = GetMaterial("MetreRuban", new Color(0.9f, 0.75f, 0.2f), 0.4f);
                _steelBlade = GetMaterial("LameCiseaux", new Color(0.78f, 0.8f, 0.84f), 0.9f);
                _burlap8 = GetMaterial("ToileDeJute", new Color(0.55f, 0.45f, 0.3f), 0.1f);
                _red8 = Level6Builder.Unlit("FilRougeCostumiere", new Color(0.75f, 0.08f, 0.08f));
                _ochre = GetMaterial("OcreDecor", new Color(0.7f, 0.5f, 0.2f), 0.2f);
                _velvetRed = GetMaterial("VeloursCostume", new Color(0.5f, 0.05f, 0.08f), 0.35f);
                _thread = GetMaterial("BobineFil", new Color(0.3f, 0.35f, 0.7f), 0.3f);
                _iron = GetMaterial("FerAtelier", new Color(0.18f, 0.18f, 0.19f), 0.5f);
                _black8 = GetMaterial("NoirMat", new Color(0.04f, 0.04f, 0.04f), 0.2f);
                _flatSky = GetMaterial("DecorPeintCiel", new Color(0.32f, 0.42f, 0.62f), 0.1f);
                _flatForest = GetMaterial("DecorPeintForet", new Color(0.18f, 0.32f, 0.16f), 0.1f);
                _flatCastle = GetMaterial("DecorPeintChateau", new Color(0.55f, 0.52f, 0.48f), 0.1f);
                _bulbYellow = GetMaterial("AmpouleNueJaune", new Color(1f, 0.85f, 0.5f), 0.5f, new Color(2.6f, 1.9f, 0.8f));
                DesignTexture(_plaster8, "L8_platre_ecaille", 2f);
                DesignTexture(_planks, "L8_plancher_sciure", 2f);
                DesignTexture(_sawdust, "L8_plancher_sciure", 2f, new Color(1.1f, 1.05f, 0.95f));
                DesignTexture(_burlap8, "L8_jute", 0.5f);
                DesignTexture(_canvas, "L8_toile_mannequin", 0.3f);
                DesignTexture(_velvetRed, "L8_brocart", 0.5f);
            }

            static readonly List<Vector3> Loot = new();
            static readonly List<SewingMachine> Machines = new();

            public static void Build(LevelLayout level1)
            {
                CreateMaterials8();
                Loot.Clear();
                Machines.Clear();
                var root = new GameObject("Les Ateliers - Level 8").transform;
                root.position = Origin;
                var points = new GameObject("LevelLayout - Level 8 (points)").transform;
                var doors = Group("Portes", root);
                var roof = Group("Toit", root);
                var f0 = Group("Menuiserie (y 0)", root);
                var f1 = Group("Costumerie (y 4,5)", root);
                var f2 = Group("Réserve (y 9)", root);
                f1.localPosition = new Vector3(0f, FH, 0f);
                f2.localPosition = new Vector3(0f, FH * 2f, 0f);

                BuildShell(f0, f1, f2, roof);
                BuildStairs(root, f0, f1, f2);
                var lift = BuildLift(root, f0, f1, f2);
                BuildWorkshop(f0);
                var spots = BuildCostumerie(f1, points);
                BuildAttic(f2, doors);
                BuildWing(root, roof, doors);
                DressWorkshops(f0, f1, f2, root);
                BuildLayout8(level1, root, roof, doors, points, lift, spots);
            }

            // ==================================================================
            // Murs, sols, escalier
            // ==================================================================

            static void Slab(Transform parent, float x0, float x1, float z0, float z1, Material mat, string name = "Plancher") =>
                Box(name, parent, new Vector3((x0 + x1) / 2f, -0.1f, (z0 + z1) / 2f), new Vector3(x1 - x0, 0.2f, z1 - z0), mat);

            static void Railing(Transform parent, Vector3 a, Vector3 b)
            {
                var mid = (a + b) / 2f;
                float len = Vector3.Distance(a, b);
                float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
                var r = Pivot(parent, "Garde-corps", mid, yaw);
                Box("Main courante", r, new Vector3(0f, 1.05f, 0f), new Vector3(0.08f, 0.08f, len), _rawWood);
                Box("Lisse basse", r, new Vector3(0f, 0.5f, 0f), new Vector3(0.05f, 0.05f, len), _rawWood, false);
                for (float t = -len / 2f; t <= len / 2f + 0.01f; t += 1f)
                    Box("Poteau", r, new Vector3(0f, 0.53f, t), new Vector3(0.07f, 1.06f, 0.07f), _rawWood, false);
                // Collider plein : on ne passe pas par-dessus.
                Box("Barrière invisible", r, new Vector3(0f, 0.75f, 0f), new Vector3(0.1f, 1.5f, len), _rawWood).GetComponent<Renderer>().enabled = false;
            }

            static void BuildShell(Transform f0, Transform f1, Transform f2, Transform roof)
            {
                _wallHeight = FH;
                _wallMat = _plaster8;
                // Sols : la menuiserie, puis les planchers avec leurs trémies (escalier, monte-charge).
                Slab(f0, -12f, 12f, 0f, 24f, _sawdust, "Sol de la menuiserie");
                // Étage 1 : trémie de la rampe 0→1 (x -12..-10, z 2..14) et du monte-charge (x 8..12, z 9..13,6).
                Slab(f1, -12f, -10f, 0f, 2f, _planks);
                Slab(f1, -12f, -10f, 14f, 24f, _planks);
                Slab(f1, -10f, 8f, 0f, 24f, _planks);
                Slab(f1, 8f, 12f, 0f, 9f, _planks);
                Slab(f1, 8f, 12f, 13.6f, 24f, _planks);
                // Étage 2 : trémie de la rampe 1→2 (x -10..-8, z 2..14) et du monte-charge.
                Slab(f2, -12f, -10f, 0f, 24f, _planks);
                Slab(f2, -10f, -8f, 0f, 2f, _planks);
                Slab(f2, -10f, -8f, 14f, 24f, _planks);
                Slab(f2, -8f, 8f, 0f, 24f, _planks);
                Slab(f2, 8f, 12f, 0f, 9f, _planks);
                Slab(f2, 8f, 12f, 13.6f, 24f, _planks);
                // Toit et charpente.
                Box("Toit", roof, new Vector3(0f, FH * 3f + 0.1f, 12f), new Vector3(24.4f, 0.2f, 24.4f), _rawWood);
                for (float z = 1.5f; z < 24f; z += 3f)
                    Box("Poutre", roof, new Vector3(0f, FH * 3f - 0.25f, z), new Vector3(24f, 0.3f, 0.25f), _rawWood, false);
                for (int k = 0; k < 2; k++)
                    for (float z = 3f; z < 24f; z += 6f)
                        Box("Poutre", k == 0 ? f0 : f1, new Vector3(0f, FH - 0.32f, z), new Vector3(24f, 0.28f, 0.22f), _rawWood, false);

                foreach (var f in new[] { f0, f1, f2 })
                {
                    WallX(f, 0f, -12f, 12f);
                    WallZ(f, -12f, 0f, 24f);
                    WallZ(f, 12f, 0f, 24f);
                    if (f == f1) WallX(f, 24f, -12f, 12f);
                    // Gaine du monte-charge (côté ouest ouvert : la barrière).
                    WallX(f, 9f, 8f, 12f);
                    WallX(f, 13.6f, 8f, 12f);
                    Box("Cadre du monte-charge", f, new Vector3(8f, FH - 0.2f, 11.3f), new Vector3(0.25f, 0.4f, 4.6f), _iron, false);
                    foreach (var z in new[] { 9.05f, 13.55f })
                        Box("Montant du monte-charge", f, new Vector3(8f, FH / 2f, z), new Vector3(0.22f, FH, 0.12f), _iron);
                    // Habillage (09/12) : toiles dans les coins et sous les poutres, sciure et chutes au sol.
                    Dressing.CornerWebs(f, -11.85f, 11.85f, 0.15f, 23.85f, FH - 0.02f, 0.9f);
                    for (float z = 3f; z < 24f; z += 6f)
                        Dressing.PillarWeb(f, new Vector3(-6f + z % 5f * 2f, FH - 0.5f, z + 0.15f), 0f, 0.6f);
                }
                Dressing.Scatter(f0, "Tas de sciure", -9f, 6f, 4f, 21f, 0f, 16, new Vector3(0.6f, 0.025f, 0.5f), new[] { _sawdust, _canvas }, 801, PrimitiveType.Cylinder);
                Dressing.Scatter(f0, "Chute de bois", -9f, 6f, 4f, 21f, 0f, 12, new Vector3(0.08f, 0.03f, 0.5f), new[] { _rawWood }, 802);
                Dressing.Scatter(f1, "Chute de tissu", -7f, 7f, 5f, 21f, 0f, 22, new Vector3(0.25f, 0.004f, 0.18f), new[] { _velvetRed, _canvas, _thread, _ochre, _black8 }, 811);
                Dressing.Scatter(f1, "Bobine de fil", -7f, 7f, 5f, 21f, 0f, 8, new Vector3(0.04f, 0.03f, 0.04f), new[] { _thread, _velvetRed, _tapeYellow }, 812, PrimitiveType.Cylinder);
                Dressing.Scatter(f2, "Poussière", -10f, 7f, 3f, 22f, 0f, 14, new Vector3(0.8f, 0.004f, 0.6f), new[] { _canvas }, 821, PrimitiveType.Cylinder);
                // Menuiserie : derrière la toile de la montagne, le couloir de l'aile cachée (Level8Wing.cs).
                WallX(f0, 24f, -12f, 12f, new Vector2(0f, 2.6f));
                Box("Linteau", f0, new Vector3(0f, (3f + FH) / 2f, 24f), new Vector3(2.7f, FH - 3f, T), _plaster8);
                // Réserve : la porte de la passerelle du balcon (fermée, côté nord).
                WallX(f2, 24f, -12f, 12f, new Vector2(-4f, Door));
                Box("Linteau", f2, new Vector3(-4f, (2.3f + FH) / 2f, 24f), new Vector3(Door + 0.1f, FH - 2.3f, T), _plaster8);
                Label3D(f0, "ATELIER DES DÉCORS", new Vector3(0f, 3.4f, 0.14f), 0f, 0.03f, new Color(0.85f, 0.7f, 0.35f));
                Label3D(f1, "COSTUMERIE", new Vector3(0f, 3.4f, 0.14f), 0f, 0.03f, new Color(0.85f, 0.7f, 0.35f));
                Label3D(f2, "RÉSERVE DES ACCESSOIRES", new Vector3(0f, 3.4f, 0.14f), 0f, 0.03f, new Color(0.85f, 0.7f, 0.35f));
            }

            /// <summary>Deux rampes à marches, côte à côte le long du mur ouest (0→1 vers le nord, 1→2 vers le sud).</summary>
            static void BuildStairs(Transform root, Transform f0, Transform f1, Transform f2)
            {
                var s = Group("Escalier", root);
                Ramp(s, -11f, 2f, 14f, 0f, FH);
                Ramp(s, -9f, 14f, 2f, FH, FH * 2f);
                // Murs entre les rampes et les étages.
                WallZ(f0, -10f, 2f, 14f);
                WallZ(f1, -10f, 2f, 14f);
                WallZ(f1, -8f, 2f, 14f);
                // Garde-corps autour des trémies.
                Railing(f1, new Vector3(-12f, 0f, 2f), new Vector3(-10f, 0f, 2f));
                Railing(f2, new Vector3(-10f, 0f, 2.05f), new Vector3(-10f, 0f, 14f));
                Railing(f2, new Vector3(-8f, 0f, 2.05f), new Vector3(-8f, 0f, 14f));
                Railing(f2, new Vector3(-10f, 0f, 14f), new Vector3(-8f, 0f, 14f));
                Label3D(f0, "COSTUMERIE ↑", new Vector3(-10.12f, 2.6f, 2.6f), 90f, 0.012f, new Color(0.85f, 0.75f, 0.45f));
                Label3D(f1, "RÉSERVE ↑", new Vector3(-7.88f, 2.6f, 13.4f), 90f, 0.012f, new Color(0.85f, 0.75f, 0.45f));
                Lamp("Ampoule de l'escalier", f0, new Vector3(-11f, FH - 0.4f, 7f), 1.4f, 7f, true);
                Lamp("Ampoule de l'escalier", f1, new Vector3(-9f, FH - 0.4f, 8f), 1.4f, 7f, false);
                RoomFill(f0, new Vector3(-11f, 0f, 8f), 8f, new Color(1f, 0.8f, 0.5f));
                RoomFill(f1, new Vector3(-9f, 0f, 8f), 8f, new Color(1f, 0.8f, 0.5f));
            }

            /// <summary>Rampe de 2 m de large le long de z (x = centre), avec ses marches peintes par-dessus.</summary>
            static void Ramp(Transform parent, float x, float zFrom, float zTo, float yFrom, float yTo)
            {
                float run = Mathf.Abs(zTo - zFrom), rise = yTo - yFrom;
                float len = Mathf.Sqrt(run * run + rise * rise);
                float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
                float dir = Mathf.Sign(zTo - zFrom);
                var mid = new Vector3(x, (yFrom + yTo) / 2f - 0.1f, (zFrom + zTo) / 2f);
                Box("Rampe", parent, mid, new Vector3(2f, 0.2f, len), _planks, true, new Vector3(-angle * dir, 0f, 0f));
                int steps = Mathf.RoundToInt(rise / 0.19f);
                for (int i = 0; i < steps; i++)
                {
                    float t = (i + 0.5f) / steps;
                    Box("Marche", parent, new Vector3(x, yFrom + rise * t + 0.02f, zFrom + (zTo - zFrom) * t), new Vector3(1.96f, 0.06f, 0.06f), _rawWood, false);
                }
            }

            // ==================================================================
            // Le monte-charge
            // ==================================================================

            static CostumeLift BuildLift(Transform root, Transform f0, Transform f1, Transform f2)
            {
                var shaft = Pivot(root, "Monte-charge", new Vector3(10f, 0f, 11f), 0f);
                var lift = shaft.gameObject.AddComponent<CostumeLift>();
                lift.floorHeights = new[] { Origin.y, Origin.y + FH, Origin.y + FH * 2f };
                lift.platformSize = new Vector2(3.8f, 3.8f);
                // Plateau (il bouge : rien de statique).
                var platform = Pivot(shaft, "Plateau", Vector3.zero, 0f);
                lift.platform = platform;
                Box("Plancher du plateau", platform, new Vector3(0f, -0.08f, 0f), new Vector3(3.8f, 0.16f, 3.8f), _planks);
                foreach (var z in new[] { -1.85f, 1.85f })
                    Railing(platform, new Vector3(-1.9f, 0f, z), new Vector3(1.9f, 0f, z));
                Railing(platform, new Vector3(1.85f, 0f, -1.9f), new Vector3(1.85f, 0f, 1.9f));
                // Les câbles montent du plateau.
                foreach (var x in new[] { -1.6f, 1.6f })
                    Box("Câble", platform, new Vector3(x, 6f, 0f), new Vector3(0.04f, 12f, 0.04f), _iron, false);
                // Leviers (monter / descendre), sur le côté nord.
                var post = Pivot(platform, "Pupitre des leviers", new Vector3(1.2f, 0f, 1.55f), 180f);
                Box("Pupitre", post, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.3f), _iron);
                Label3D(post, "↑ MONTER   DESCENDRE ↓", new Vector3(0f, 1.25f, 0.16f), 0f, 0.006f, new Color(0.9f, 0.8f, 0.5f));
                for (int i = 0; i < 2; i++)
                {
                    var lever = Pivot(post, i == 0 ? "Levier (monter)" : "Levier (descendre)", new Vector3(i == 0 ? -0.22f : 0.22f, 1.1f, 0.16f), 0f);
                    var col = lever.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 0.15f, 0f);
                    col.size = new Vector3(0.3f, 0.4f, 0.3f);
                    var handle = Pivot(lever, "Manche", Vector3.zero, 0f);
                    Box("Tige", handle, new Vector3(0f, 0.15f, 0f), new Vector3(0.04f, 0.3f, 0.04f), _iron, false);
                    Box("Pommeau", handle, new Vector3(0f, 0.32f, 0f), Vector3.one * 0.08f, i == 0 ? _ochre : _pinRed, false, null, PrimitiveType.Sphere);
                    var l = lever.gameObject.AddComponent<LiftLever>();
                    l.direction = i == 0 ? 1 : -1;
                    l.handle = handle;
                }
                // Le bac du contrepoids (côté sud) : on y voit les sacs posés.
                var tray = Pivot(platform, "Bac du contrepoids", new Vector3(0.6f, 0f, -1.45f), 0f);
                var trayCol = tray.gameObject.AddComponent<BoxCollider>();
                trayCol.center = new Vector3(0f, 0.4f, 0f);
                trayCol.size = new Vector3(1.6f, 0.8f, 0.6f);
                Box("Bac", tray, new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 0.4f, 0.5f), _rawWood, false);
                Label3D(tray, "CONTREPOIDS", new Vector3(0f, 0.3f, 0.26f), 0f, 0.006f, new Color(0.15f, 0.1f, 0.05f));
                tray.gameObject.AddComponent<CounterweightTray>();
                var bags = new List<GameObject>();
                for (int i = 0; i < 9; i++)
                {
                    var bag = Box("Sac posé", tray, new Vector3(-0.5f + (i % 3) * 0.5f, 0.5f + (i / 3) * 0.2f, 0f), new Vector3(0.4f, 0.2f, 0.36f), _burlap8, false, new Vector3(0f, i * 23f % 20f - 10f, 0f));
                    bags.Add(bag);
                }
                lift.counterweightBags = bags.ToArray();
                // Le contrepoids de fonte, dans sa coulisse (il descend quand le plateau monte).
                var cw = Box("Contrepoids", shaft, new Vector3(0f, FH * 2f + 1f, 2.3f), new Vector3(1.4f, 1.2f, 0.4f), _iron, false);
                lift.counterweight = cw.transform;
                foreach (var x in new[] { -0.8f, 0.8f })
                    Box("Rail du contrepoids", shaft, new Vector3(x, FH * 1.5f, 2.3f), new Vector3(0.06f, FH * 3f, 0.06f), _iron, false);
                Box("Poulie", shaft, new Vector3(0f, FH * 3f - 0.4f, 1.2f), new Vector3(0.8f, 0.12f, 0.8f), _iron, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                SetStaticRecursively(shaft, false);
                var winch = shaft.gameObject.AddComponent<AudioSource>();
                winch.playOnAwake = false;
                Spatial(winch, 2f, 28f);
                lift.winch = winch;

                // Une barrière, un bouton d'appel, un tas de sacs et une ampoule à chaque étage.
                var gates = new List<GameObject>();
                var floors = new[] { f0, f1, f2 };
                for (int i = 0; i < 3; i++)
                {
                    var f = floors[i];
                    var gate = new GameObject("Barrière du monte-charge");
                    gate.transform.SetParent(f, false);
                    gate.transform.localPosition = new Vector3(7.95f, 0f, 11.3f);
                    Box("Grille", gate.transform, new Vector3(0f, 0.75f, 0f), new Vector3(0.08f, 1.5f, 4.4f), _iron);
                    for (float z = -2f; z <= 2f; z += 0.4f)
                        Box("Barreau", gate.transform, new Vector3(0f, 0.75f, z), new Vector3(0.04f, 1.5f, 0.04f), _black8, false);
                    gate.transform.GetChild(0).GetComponent<Renderer>().enabled = false;
                    SetStaticRecursively(gate.transform, false);
                    gates.Add(gate);
                    var btn = Pivot(f, "Bouton d'appel", new Vector3(7.85f, 1.3f, 8.6f), -90f);
                    var bcol = btn.gameObject.AddComponent<BoxCollider>();
                    bcol.size = new Vector3(0.3f, 0.35f, 0.2f);
                    Box("Boîtier", btn, Vector3.zero, new Vector3(0.18f, 0.26f, 0.08f), _iron, false);
                    Box("Bouton", btn, new Vector3(0f, 0f, 0.05f), Vector3.one * 0.07f, _pinRed, false, null, PrimitiveType.Sphere);
                    btn.gameObject.AddComponent<LiftCallButton>().floor = i;
                    Label3D(f, "MONTE-CHARGE · " + (i == 0 ? "ATELIER" : i == 1 ? "COSTUMERIE" : "RÉSERVE"), new Vector3(7.85f, 2.4f, 11.3f), -90f, 0.012f, new Color(0.9f, 0.8f, 0.5f));
                    SandbagPile(f, new Vector3(6.4f, 0f, 15.2f));
                    Lamp("Ampoule du monte-charge", f, new Vector3(6.5f, FH - 0.5f, 11.3f), 1.8f, 8f, i == 1);
                }
                lift.gates = gates.ToArray();
                return lift;
            }

            static void SandbagPile(Transform parent, Vector3 at)
            {
                var r = Pivot(parent, "Tas de sacs de sable", at, 0f);
                var col = r.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.45f, 0f);
                col.size = new Vector3(1.6f, 0.9f, 1.2f);
                for (int i = 0; i < 10; i++)
                {
                    int layer = i < 5 ? 0 : i < 8 ? 1 : 2;
                    float x = layer == 0 ? -0.6f + (i % 5) * 0.3f : layer == 1 ? -0.4f + (i - 5) * 0.4f : -0.2f + (i - 8) * 0.4f;
                    Box("Sac de sable", r, new Vector3(x, 0.12f + layer * 0.22f, (i % 2) * 0.25f - 0.12f), new Vector3(0.42f, 0.22f, 0.34f), _burlap8, false, new Vector3(0f, i * 37f % 40f - 20f, 0f));
                }
                Label3D(r, "CONTREPOIDS", new Vector3(0f, 1.1f, 0f), 0f, 0.008f, new Color(0.85f, 0.75f, 0.45f));
                r.gameObject.AddComponent<SandbagPile>();
            }

            // ==================================================================
            // Étage 0 : la menuiserie des décors
            // ==================================================================

            static void BuildWorkshop(Transform f)
            {
                // Arrivée : le monte-charge de service de l'hôtel (décor), la console de départ.
                foreach (var x in new[] { 2.9f, 5.1f })
                    Box("Porte de service", f, new Vector3(x, 1.25f, 0.16f), new Vector3(2f, 2.5f, 0.06f), _steel, false);
                Label3D(f, "SERVICE · BOUTIQUE", new Vector3(4f, 2.8f, 0.18f), 0f, 0.016f, new Color(0.85f, 0.8f, 0.6f));
                DepartureConsole(f, new Vector3(0.5f, 0f, 1.3f), 0f);
                // Établis, scie, pots de peinture.
                Workbench(f, new Vector3(-4.5f, 0f, 6f), 0f);
                Workbench(f, new Vector3(1.5f, 0f, 11f), 90f);
                Workbench(f, new Vector3(-3f, 0f, 17.5f), 180f);
                var saw = Pivot(f, "Scie à ruban", new Vector3(4.5f, 0f, 19.5f), -90f);
                Box("Bâti", saw, new Vector3(0f, 0.9f, 0f), new Vector3(0.7f, 1.8f, 0.6f), _iron);
                Box("Volant", saw, new Vector3(0f, 1.5f, 0.32f), new Vector3(0.6f, 0.06f, 0.6f), _steel, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Table", saw, new Vector3(0f, 0.95f, 0.35f), new Vector3(0.8f, 0.05f, 0.7f), _iron, false);
                // Décors peints appuyés contre le mur nord : ciel, forêt, (au milieu : la toile de la montagne), château, forêt.
                var flats = new[] { (_flatSky, -7f), (_flatForest, -3.75f), (_flatCastle, 3.85f), (_flatForest, 6.95f) };
                for (int i = 0; i < flats.Length; i++)
                    Box("Décor peint", f, new Vector3(flats[i].Item2, 1.7f, 23.5f - (i % 2) * 0.25f), new Vector3(3f, 3.4f, 0.08f), flats[i].Item1, true, new Vector3(-8f, 0f, 0f));
                Box("Lune en carton", f, new Vector3(5.4f, 2.6f, 23.1f), new Vector3(0.9f, 0.05f, 0.9f), _ochre, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                // Planches et madriers.
                for (int i = 0; i < 6; i++)
                    Box("Planches", f, new Vector3(-7f + (i % 2) * 0.1f, 0.12f + i * 0.13f, 11.5f), new Vector3(0.3f, 0.12f, 4.5f), _rawWood, i == 0);
                for (int i = 0; i < 4; i++)
                    Box("Pot de peinture", f, new Vector3(-4.6f + i * 0.35f, 0.15f, 22f), new Vector3(0.25f, 0.15f, 0.25f), _palette[i % _palette.Length], false, null, PrimitiveType.Cylinder);
                Box("Toile peinte roulée", f, new Vector3(6f, 0.3f, 5f), new Vector3(0.6f, 2.5f, 0.6f), _canvas, true, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                // Cachettes et contenants.
                Wardrobe(f, "l'armoire à outils", new Vector3(-6.5f, 0f, 23.4f), 180f);
                Wardrobe(f, "le placard à peinture", new Vector3(11.4f, 0f, 19f), -90f);
                Container(f, ContainerKind.Coffre, new Vector3(-8.6f, 0f, 20f), 90f);
                Container(f, ContainerKind.Malle, new Vector3(6.5f, 0f, 22.8f), 180f);
                Container(f, ContainerKind.Valise, new Vector3(-6.8f, 0f, 3.5f), 90f);
                // Lumière : ampoules nues au bout de leur fil, sciure dans l'air.
                Lamp("Ampoule nue", f, new Vector3(-4f, FH - 0.8f, 6f), 2f, 9f, false);
                Lamp("Ampoule nue", f, new Vector3(2f, FH - 0.8f, 12f), 2f, 9f, true);
                Lamp("Ampoule nue", f, new Vector3(-2f, FH - 0.8f, 19f), 2f, 9f, false);
                RoomFill(f, new Vector3(2f, 0f, 4f), 12f, new Color(1f, 0.8f, 0.5f));
                RoomFill(f, new Vector3(-7f, 0f, 9f), 10f, new Color(1f, 0.8f, 0.5f));
                RoomFill(f, new Vector3(6f, 0f, 18f), 11f, new Color(1f, 0.8f, 0.5f));
                RoomFill(f, new Vector3(-2f, 0f, 16f), 12f, new Color(1f, 0.78f, 0.5f));
                Loot.Add(new Vector3(-4f, 0f, 9f)); Loot.Add(new Vector3(3f, 0f, 15f)); Loot.Add(new Vector3(-6f, 0f, 14.5f)); Loot.Add(new Vector3(0f, 0f, 21f));
            }

            static void Workbench(Transform parent, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Établi", at, facing);
                Box("Plateau", r, new Vector3(0f, 0.88f, 0f), new Vector3(2.2f, 0.08f, 0.9f), _rawWood);
                foreach (var x in new[] { -0.95f, 0.95f })
                foreach (var z in new[] { -0.35f, 0.35f })
                    Box("Pied", r, new Vector3(x, 0.42f, z), new Vector3(0.1f, 0.84f, 0.1f), _rawWood, false);
                Box("Étau", r, new Vector3(0.9f, 0.98f, 0.4f), new Vector3(0.2f, 0.12f, 0.15f), _iron, false);
                Box("Rabot", r, new Vector3(-0.3f, 0.96f, 0.1f), new Vector3(0.3f, 0.08f, 0.08f), _rawWood, false);
                Box("Marteau", r, new Vector3(0.2f, 0.94f, -0.15f), new Vector3(0.28f, 0.03f, 0.03f), _iron, false, new Vector3(0f, 30f, 0f));
                Box("Copeaux", r, new Vector3(0f, 0.02f, 0.6f), new Vector3(1.2f, 0.02f, 0.5f), _canvas, false);
            }

            // ==================================================================
            // Étage 1 : la costumerie
            // ==================================================================

            /// <summary>Renvoie les places libres où la Costumière peut se cacher parmi les mannequins.</summary>
            static Transform[] BuildCostumerie(Transform f, Transform points)
            {
                var spotsGroup = Group("Mannequins", f);
                var free = new List<Transform>();
                int[] freeIndices = { 1, 6, 8, 13, 15, 18 };
                int index = 0;
                for (int row = 0; row < 5; row++)
                for (int col = 0; col < 4; col++, index++)
                {
                    var at = new Vector3(-4.5f + col * 3f + (row % 2) * 0.6f, 0f, 7f + row * 3f);
                    float yaw = (row * 4 + col) * 67f % 360f;
                    if (System.Array.IndexOf(freeIndices, index) >= 0)
                    {
                        var spot = Point(points, "Place libre (Costumière) " + free.Count, f.TransformPoint(at), yaw);
                        free.Add(spot);
                        continue;
                    }
                    DressForm(spotsGroup, at, yaw, false);
                }
                // Portants de costumes le long du mur nord et du mur est.
                for (int i = 0; i < 3; i++) CostumeRack(f, new Vector3(-5f + i * 4f, 0f, 22.8f), 0f);
                CostumeRack(f, new Vector3(10.8f, 0f, 19f), 90f);
                CostumeRack(f, new Vector3(10.8f, 0f, 4f), 90f);
                // Tables de couture et machines (elles attirent la Costumière).
                SewingTable(f, new Vector3(5.5f, 0f, 2f), 180f, 0);
                SewingTable(f, new Vector3(-5.5f, 0f, 2f), 180f, 1);
                SewingTable(f, new Vector3(6.5f, 0f, 21.8f), 0f, 2);
                // Miroir en pied, rouleaux de tissu.
                var mirror = Pivot(f, "Miroir en pied", new Vector3(0f, 0f, 0.3f), 0f);
                Box("Cadre", mirror, new Vector3(0f, 1f, 0f), new Vector3(1f, 2f, 0.08f), _rawWood);
                Box("Glace", mirror, new Vector3(0f, 1f, 0.05f), new Vector3(0.85f, 1.8f, 0.01f), _steelBlade, false);
                for (int i = 0; i < 5; i++)
                    Box("Rouleau de tissu", f, new Vector3(-7f, 0.2f + i * 0.0f, 16f + i * 0.5f), new Vector3(0.35f, 0.9f, 0.35f), i % 2 == 0 ? _velvetRed : _palette[(i + 2) % _palette.Length], true, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                // Cachettes et contenants.
                Wardrobe(f, "l'armoire aux costumes", new Vector3(-7f, 0f, 23.4f), 180f);
                Wardrobe(f, "la penderie de la costumerie", new Vector3(11.4f, 0f, 1.5f), -90f);
                Container(f, ContainerKind.Malle, new Vector3(-7.2f, 0f, 20.5f), 90f);
                Container(f, ContainerKind.Valise, new Vector3(2.5f, 0f, 1f), 0f);
                Container(f, ContainerKind.Coffre, new Vector3(9.5f, 0f, 23.2f), 180f);
                // Lampes de couture (cercles de lumière) et ampoules nues.
                // Image forte : l'allée de mannequins sous une seule ampoule nue ; au bout, le costume dans sa propre lumière.
                Box("Fil de l'ampoule", f, new Vector3(0.3f, FH - 0.75f, 12.2f), new Vector3(0.012f, 1.5f, 0.012f), _black8, false);
                Box("Ampoule nue", f, new Vector3(0.3f, FH - 1.55f, 12.2f), Vector3.one * 0.11f, Kit.Glow, false, null, PrimitiveType.Sphere).GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                PointLight(f, "Ampoule nue de l'allée", new Vector3(0.3f, FH - 1.7f, 12.2f), new Color(1f, 0.85f, 0.565f), 9f, 13f, true);
                foreach (var (x, z) in new[] { (-5f, 4f), (5f, 4f), (7.5f, 19.5f), (-5.5f, 20f) }) PointLight(f, "Lumière d'appoint", new Vector3(x, 2.1f, z), new Color(1f, 0.72f, 0.46f), 1.5f, 8f, false);
                // Un mannequin comme les autres... qui n'est jamais deux fois au même endroit.
                var stray = DressForm(spotsGroup, new Vector3(-1.1f, 0f, 14.6f), 170f, true);
                SetStaticRecursively(stray, false);
                foreach (var c in stray.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                var strayPlaces = new List<Transform>();
                foreach (var (x, z) in new[] { (-1.1f, 14.6f), (1.3f, 8.4f), (-0.9f, 5.2f), (1.5f, 17.6f), (0.2f, 19.3f) }) strayPlaces.Add(Point(points, "Place du mannequin baladeur", f.TransformPoint(new Vector3(x, 0f, z)), 0f));
                stray.gameObject.AddComponent<StrayMannequin>().places = strayPlaces.ToArray();
                Loot.Add(new Vector3(-6.5f, FH, 12f)); Loot.Add(new Vector3(8f, FH, 18f)); Loot.Add(new Vector3(0f, FH, 3f)); Loot.Add(new Vector3(-1f, FH, 22f));
                return free.ToArray();
            }

            /// <summary>Un mannequin de couture : pied à roulettes, buste de toile, col de bois. (Sans épingles : les vrais.)</summary>
            static Transform DressForm(Transform parent, Vector3 at, float yaw, bool forPrefab)
            {
                var r = Pivot(parent, "Mannequin de couture", at, yaw);
                Tripod(r, null);
                Box("Pied", r, new Vector3(0f, 0.55f, 0f), new Vector3(0.05f, 0.5f, 0.05f), _black8, !forPrefab, null, PrimitiveType.Cylinder);
                Torso(r);
                Box("Col", r, new Vector3(0f, 1.69f, 0f), new Vector3(0.09f, 0.06f, 0.09f), _rawWood, false, null, PrimitiveType.Cylinder);
                Box("Bouton du col", r, new Vector3(0f, 1.77f, 0f), Vector3.one * 0.08f, _rawWood, false, null, PrimitiveType.Sphere);
                return r;
            }

            static void Tripod(Transform r, List<Transform> wheels)
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = i * 120f;
                    var leg = Pivot(r, "Patte", new Vector3(0f, 0.12f, 0f), a);
                    Box("Patte", leg, new Vector3(0f, 0f, 0.22f), new Vector3(0.05f, 0.04f, 0.45f), _black8, false, new Vector3(-12f, 0f, 0f));
                    var wheel = Pivot(leg, "Roulette", new Vector3(0f, -0.07f, 0.42f), 0f);
                    Box("Roulette", wheel, Vector3.zero, new Vector3(0.09f, 0.03f, 0.09f), _black8, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    wheels?.Add(wheel);
                }
            }

            static void Torso(Transform r)
            {
                Box("Hanches", r, new Vector3(0f, 1.0f, 0f), new Vector3(0.42f, 0.36f, 0.3f), _canvas, false, null, PrimitiveType.Sphere);
                Box("Taille", r, new Vector3(0f, 1.2f, 0f), new Vector3(0.3f, 0.12f, 0.22f), _canvas, false, null, PrimitiveType.Cylinder);
                Box("Buste", r, new Vector3(0f, 1.45f, 0f), new Vector3(0.44f, 0.42f, 0.3f), _canvas, false, null, PrimitiveType.Sphere);
                Box("Couture", r, new Vector3(0f, 1.25f, 0.13f), new Vector3(0.01f, 0.6f, 0.01f), _rawWood, false);
            }

            static void CostumeRack(Transform parent, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Portant de costumes", at, facing);
                foreach (var x in new[] { -1.5f, 1.5f })
                    Box("Montant", r, new Vector3(x, 0.95f, 0f), new Vector3(0.05f, 1.9f, 0.05f), _iron, false);
                Box("Barre", r, new Vector3(0f, 1.85f, 0f), new Vector3(3.1f, 0.04f, 0.04f), _iron, false);
                var colors = new[] { _velvetRed, _black8, _ochre, _palette[2 % _palette.Length], _velvetRed, _palette[4 % _palette.Length] };
                for (int i = 0; i < 9; i++)
                {
                    float x = -1.3f + i * 0.32f;
                    Box("Costume", r, new Vector3(x, 1.25f, 0f), new Vector3(0.06f, 1.1f, 0.5f), colors[i % colors.Length], false, new Vector3(0f, 0f, (i % 3 - 1) * 2f));
                    Box("Cintre", r, new Vector3(x, 1.82f, 0f), new Vector3(0.02f, 0.04f, 0.4f), _rawWood, false);
                }
                // Collider pour qu'on ne traverse pas les costumes.
                var col = r.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 1f, 0f);
                col.size = new Vector3(3.1f, 2f, 0.55f);
            }

            static void SewingTable(Transform parent, Vector3 at, float facing, int index)
            {
                var r = Pivot(parent, "Table de couture", at, facing);
                Box("Plateau", r, new Vector3(0f, 0.76f, 0f), new Vector3(1.4f, 0.05f, 0.7f), _rawWood);
                Box("Pédalier", r, new Vector3(0f, 0.1f, 0f), new Vector3(0.6f, 0.04f, 0.3f), _iron, false);
                foreach (var x in new[] { -0.6f, 0.6f })
                    Box("Pied en fonte", r, new Vector3(x, 0.38f, 0f), new Vector3(0.06f, 0.76f, 0.5f), _iron, false);
                var m = Pivot(r, "Machine à coudre", new Vector3(0f, 0.785f, 0f), 0f);
                var col = m.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.15f, 0f);
                col.size = new Vector3(0.6f, 0.35f, 0.35f);
                Box("Socle", m, new Vector3(0f, 0.02f, 0f), new Vector3(0.45f, 0.04f, 0.22f), _black8, false);
                Box("Col", m, new Vector3(0.15f, 0.14f, 0f), new Vector3(0.08f, 0.22f, 0.12f), _black8, false);
                Box("Bras", m, new Vector3(-0.03f, 0.25f, 0f), new Vector3(0.4f, 0.07f, 0.12f), _black8, false);
                Box("Dorure", m, new Vector3(-0.03f, 0.25f, 0.062f), new Vector3(0.3f, 0.02f, 0.005f), _gold, false);
                var wheel = Pivot(m, "Volant", new Vector3(0.2f, 0.25f, 0f), 0f);
                Box("Volant", wheel, Vector3.zero, new Vector3(0.12f, 0.02f, 0.12f), _steel, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                var needle = Pivot(m, "Aiguille", new Vector3(-0.2f, 0.17f, 0f), 0f);
                Box("Aiguille", needle, Vector3.zero, new Vector3(0.01f, 0.08f, 0.01f), _steelBlade, false);
                Box("Bobine", m, new Vector3(0.02f, 0.32f, 0f), new Vector3(0.04f, 0.03f, 0.04f), _thread, false, null, PrimitiveType.Cylinder);
                Box("Tissu", m, new Vector3(-0.25f, 0.045f, 0.05f), new Vector3(0.4f, 0.005f, 0.4f), _velvetRed, false, new Vector3(0f, 15f, 0f));
                SetStaticRecursively(m, false);
                var machine = m.gameObject.AddComponent<SewingMachine>();
                machine.index = index;
                machine.needle = needle;
                machine.wheel = wheel;
                machine.seat = Marker(r, "Place de la couturière", new Vector3(0f, 0f, 0.9f));
                var audio = m.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 2f, 26f);
                machine.audioSource = audio;
                while (Machines.Count <= index) Machines.Add(null);
                Machines[index] = machine;
                // Lampe de couture : un cercle de lumière sur la table.
                Box("Lampe de couture", r, new Vector3(0.45f, 1.1f, -0.15f), new Vector3(0.18f, 0.1f, 0.18f), _bulbYellow, false, null, PrimitiveType.Sphere);
                PointLight(r, "Lampe de couture", new Vector3(0.3f, 1.15f, 0f), new Color(1f, 0.82f, 0.5f), 1.3f, 3.5f, false);
            }

            // ==================================================================
            // Étage 2 : la réserve des accessoires
            // ==================================================================

            static void BuildAttic(Transform f, Transform doors)
            {
                // Porte de la passerelle du balcon (fermée : elle mène au Level 9).
                var door = Pivot(doors, "Porte de la passerelle du balcon", f.localPosition + new Vector3(-4f, 0f, 23.95f), 0f);
                Box("Battant", door, new Vector3(0f, 1.15f, 0f), new Vector3(Door, 2.3f, 0.08f), _rawWood);
                door.gameObject.AddComponent<BalconyWalkwayDoor>();
                Box("Serrure", door, new Vector3(0.6f, 1.05f, -0.06f), new Vector3(0.08f, 0.14f, 0.03f), _brassFrom(), false);
                Label3D(f, "PASSERELLE DU BALCON", new Vector3(-4f, 2.7f, 23.85f), 180f, 0.014f, new Color(0.85f, 0.7f, 0.35f));
                // Le costume du Maître de Cérémonie, sur son mannequin, avec la clé du balcon ; le haut-de-forme manque.
                var stand = DressForm(f, new Vector3(0f, 0f, 21.5f), 180f, false);
                Box("Queue-de-pie", stand, new Vector3(0f, 1.3f, -0.02f), new Vector3(0.5f, 0.7f, 0.34f), _black8, false);
                Box("Pans de la queue-de-pie", stand, new Vector3(0f, 0.8f, -0.12f), new Vector3(0.36f, 0.5f, 0.06f), _black8, false);
                Box("Gilet", stand, new Vector3(0f, 1.38f, 0.155f), new Vector3(0.2f, 0.35f, 0.02f), _velvetRed, false);
                Box("Plastron", stand, new Vector3(0f, 1.52f, 0.16f), new Vector3(0.1f, 0.15f, 0.02f), _canvas, false);
                var key = Pivot(stand, "Clé du balcon", new Vector3(0.18f, 1.2f, 0.18f), 0f);
                var kcol = key.gameObject.AddComponent<BoxCollider>();
                kcol.size = new Vector3(0.3f, 0.35f, 0.25f);
                var kvis = new GameObject("Clé");
                kvis.transform.SetParent(key, false);
                Box("Anneau", kvis.transform, new Vector3(0f, 0.06f, 0f), new Vector3(0.06f, 0.01f, 0.06f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Tige", kvis.transform, new Vector3(0f, -0.04f, 0f), new Vector3(0.015f, 0.16f, 0.015f), _gold, false);
                Box("Panneton", kvis.transform, new Vector3(0.02f, -0.11f, 0f), new Vector3(0.04f, 0.03f, 0.01f), _gold, false);
                Box("Étiquette", kvis.transform, new Vector3(0f, 0.12f, 0f), new Vector3(0.06f, 0.04f, 0.005f), _canvas, false);
                SetStaticRecursively(key, false);
                var k = key.gameObject.AddComponent<BalconyKey>();
                k.visual = kvis;
                var keyLight = PointLight(f, "Projecteur sur le costume", new Vector3(0.9f, 4.1f, 19f), new Color(1f, 0.86f, 0.62f), 26f, 7f, true);
                keyLight.type = LightType.Spot;
                keyLight.spotAngle = 34f;
                keyLight.innerSpotAngle = 22f;
                keyLight.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1.1f, 21.5f) - new Vector3(0.9f, 4.1f, 19f));
                Box("Petit projecteur", f, new Vector3(0.9f, 4.25f, 18.9f), new Vector3(0.16f, 0.16f, 0.26f), _black8, false).transform.localRotation = keyLight.transform.localRotation;
                var hatBox = Pivot(f, "Boîte à chapeau (vide)", new Vector3(1.2f, 0f, 22.6f), 15f);
                Box("Boîte", hatBox, new Vector3(0f, 0.2f, 0f), new Vector3(0.45f, 0.2f, 0.45f), _palette[5 % _palette.Length], true, null, PrimitiveType.Cylinder);
                Box("Couvercle", hatBox, new Vector3(0.35f, 0.03f, 0.1f), new Vector3(0.48f, 0.03f, 0.48f), _palette[5 % _palette.Length], false, null, PrimitiveType.Cylinder);
                Label3D(hatBox, "HAUT-DE-FORME · M. DE C.", new Vector3(0f, 0.25f, 0.24f), 0f, 0.004f, new Color(0.15f, 0.1f, 0.05f));
                // Le programme de la Grande Soirée, sur une petite table.
                Box("Guéridon", f, new Vector3(-1.6f, 0.38f, 21.8f), new Vector3(0.6f, 0.38f, 0.6f), _rawWood, true, null, PrimitiveType.Cylinder);
                var prog = Box("Programme de la Grande Soirée", f, new Vector3(-1.6f, 0.78f, 21.8f), new Vector3(0.22f, 0.01f, 0.3f), _canvas, true, new Vector3(0f, -12f, 0f));
                prog.AddComponent<LoreDocument>().kind = LoreKind.ProgrammeSoiree;
                Box("Liseré rouge", f, new Vector3(-1.6f, 0.786f, 21.8f), new Vector3(0.18f, 0.003f, 0.05f), _velvetRed, false, new Vector3(0f, -12f, 0f));
                // La malle du Maître : un bout de carte y est toujours.
                Container(f, ContainerKind.Malle, new Vector3(3f, 0f, 23f), 180f, inPianoRoom: true);
                // Accessoires : caisses, trône, faux arbre, masques, lustre de scène.
                for (int i = 0; i < 6; i++)
                    Box("Caisse d'accessoires", f, new Vector3(-6f + (i % 3) * 1.3f, 0.4f + (i / 3) * 0.8f, 6f + (i % 2) * 0.2f), new Vector3(1.2f, 0.8f, 0.9f), _rawWood);
                var throne = Pivot(f, "Trône de scène", new Vector3(6f, 0f, 5f), -120f);
                Box("Assise", throne, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 0.15f, 0.7f), _velvetRed);
                Box("Dossier", throne, new Vector3(0f, 1.2f, -0.32f), new Vector3(0.9f, 1.4f, 0.1f), _gold, false);
                Box("Pieds", throne, new Vector3(0f, 0.22f, 0f), new Vector3(0.75f, 0.44f, 0.65f), _gold, false);
                Box("Faux arbre", f, new Vector3(-5f, 1.4f, 15f), new Vector3(0.4f, 1.4f, 0.4f), _rawWood, true, null, PrimitiveType.Cylinder);
                Box("Feuillage", f, new Vector3(-5f, 2.9f, 15f), new Vector3(1.8f, 1.2f, 1.8f), _flatForest, false, null, PrimitiveType.Sphere);
                for (int i = 0; i < 4; i++)
                    Box("Masque de théâtre", f, new Vector3(11.88f, 1.8f + (i % 2) * 0.4f, 16f + i * 0.5f), new Vector3(0.02f, 0.28f, 0.22f), i % 2 == 0 ? _canvas : _gold, false, null, PrimitiveType.Sphere);
                Box("Lustre de scène (décroché)", f, new Vector3(2f, 0.35f, 12f), new Vector3(1.4f, 0.7f, 1.4f), _gold, true, null, PrimitiveType.Sphere);
                // Cachettes et contenants.
                Wardrobe(f, "l'armoire des accessoires", new Vector3(-6.5f, 0f, 23.4f), 180f);
                Container(f, ContainerKind.Coffre, new Vector3(9.5f, 0f, 2f), 0f);
                Container(f, ContainerKind.Valise, new Vector3(-6f, 1.6f, 6f), 0f);
                Container(f, ContainerKind.Coffre, new Vector3(-11f, 0f, 20f), 90f);
                Lamp("Ampoule nue", f, new Vector3(0f, FH - 0.9f, 18f), 1.6f, 9f, false);
                Lamp("Ampoule nue", f, new Vector3(-3f, FH - 0.9f, 8f), 1.4f, 8f, true);
                RoomFill(f, new Vector3(-4f, 0f, 8f), 11f, new Color(1f, 0.78f, 0.52f));
                RoomFill(f, new Vector3(4f, 0f, 18f), 11f, new Color(1f, 0.78f, 0.52f));
                RoomFill(f, new Vector3(5f, 0f, 6f), 9f, new Color(1f, 0.78f, 0.52f));
                Loot.Add(new Vector3(5f, FH * 2f, 9f)); Loot.Add(new Vector3(-3f, FH * 2f, 18f)); Loot.Add(new Vector3(8f, FH * 2f, 21f)); Loot.Add(new Vector3(-6f, FH * 2f, 10f));
            }

            static Material _brassFrom() => _gold;

            // ==================================================================
            // Plan de l'étage (LevelLayout)
            // ==================================================================

            static void BuildLayout8(LevelLayout level1, Transform root, Transform roof, Transform doors, Transform points,
                CostumeLift lift, Transform[] spots)
            {
                var go = new GameObject("LevelLayout - Level 8");
                var layout = go.AddComponent<LevelLayout>();
                points.SetParent(go.transform, true);
                var t = go.transform;
                layout.levelNumber = GameManager.CostumeLevel;
                layout.levelName = "les Ateliers";
                layout.mapPiecesRequired = 4;
                layout.hasPowerCuts = false;
                layout.poweredLights = null;

                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f, W(2.5f, 0f, 2.5f), W(4.5f, 0f, 2.5f), W(2.5f, 0f, 4.5f), W(4.5f, 0f, 4.5f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(6f, 0f, 7f), 0f);
                var lootW = new Vector3[Loot.Count];
                for (int i = 0; i < Loot.Count; i++) lootW[i] = Origin + Loot[i];
                layout.lootPoints = Points(Group("Butin", t), 0f, lootW);
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero);
                LayoutWing(layout, t);
                layout.laundryKeyPoints = new Transform[0];

                layout.lift = lift;
                layout.sewingMachines = Machines.ToArray();
                layout.seamstressSpots = spots;
                layout.seamstressStart = spots.Length > 0 ? spots[0] : null;
                // Ronde du Machiniste, sur les trois étages (il passe par l'escalier).
                layout.patrolPoints = Points(Group("Patrouille", t), 0f,
                    W(0f, 0f, 12f), W(-8f, 0f, 20f), W(8f, 0f, 18f), W(-8f, 0f, 5f),
                    W(0f, FH, 12f), W(-5f, FH, 20f), W(5f, FH, 5f),
                    W(0f, FH * 2f, 14f), W(-8f, FH * 2f, 6f), W(7f, FH * 2f, 20f));
                layout.stagehandStart = Point(t, "Machiniste (départ)", W(-6f, FH * 2f, 18f), 180f); // dans la réserve, loin du spawn

                layout.hasExitDoor = false; // on repart par le monte-charge de service (console de départ)

                layout.rooms = new[]
                {
                    Room("Menuiserie", -12f, 12f, 0f, 24f, 0f),
                    Room("Costumerie", -12f, 12f, 0f, 24f, FH),
                    Room("Réserve", -12f, 12f, 0f, 24f, FH * 2f),
                    // L'aile cachée (la carte du joueur ne montre que les pièces déjà visitées).
                    Room("Couloir aux portraits", -1.5f, 1.5f, 24f, 42f, 0f),
                    Room("Salle du conseil", -10.5f, -1.5f, 27f, 34f, 0f),
                    Room("Cabinet secret", -10.5f, -1.5f, 34f, 39f, 0f),
                    Room("Archives", 1.5f, 10.5f, 26f, 34f, 0f),
                    Room("Lingerie", 1.5f, 8.5f, 34f, 39f, 0f),
                };
                layout.mapBounds = new Bounds(W(0f, FH * 1.5f, 20.75f), new Vector3(26f, FH * 3f + 2f, 44f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                layout.spawnZone = new Bounds(W(3f, 1.5f, 3.5f), new Vector3(10f, 3f, 7f));
                layout.navMeshBounds = new Bounds(W(0f, FH * 1.5f, 20.75f), new Vector3(26f, FH * 3f + 1f, 44f));
                layout.navMeshIgnore = new[] { roof, doors, lift.transform };

                // Poussière de sciure dans l'air chaud.
                var fogGo = new GameObject("Ambiance des Ateliers (sciure)");
                fogGo.transform.SetParent(root, false);
                var fog = fogGo.AddComponent<AmbianceZone>();
                fog.bounds = layout.navMeshBounds;
                fog.fogColor = new Color(0.05f, 0.035f, 0.02f);
                fog.fogDensity = 0.03f;
            }

            static LevelLayout.RoomInfo Room(string name, float x0, float x1, float z0, float z1, float y) => new()
            {
                name = name,
                bounds = new Bounds(W((x0 + x1) / 2f, y + FH / 2f, (z0 + z1) / 2f), new Vector3(x1 - x0, FH, z1 - z0)),
            };

            // ==================================================================
            // Prefab : la Costumière (planche de Claude Design, 08/12)
            // ==================================================================

            /// <summary>
            /// La Costumière : un mannequin de couture de 1,75 m (avec les épingles). Pied à roulettes, buste de toile,
            /// tête-pelote rouge hérissée d'épingles colorées (les vrais mannequins n'en ont pas), deux mètres-rubans jaunes
            /// terminés par des ciseaux, et un fil rouge qui traîne derrière elle. Pas de squelette : animée par le code.
            /// </summary>
            public static GameObject BuildSeamstressPrefab()
            {
                CreateMaterials8();
                var (root, _) = Level6Builder.Character("Costumiere", 0.3f, 1.75f);
                var monster = root.AddComponent<SeamstressMonster>();
                var body = new GameObject("Corps").transform;
                body.SetParent(root.transform, false);
                var wheels = new List<Transform>();
                Tripod(body, wheels);
                Visual(PrimitiveType.Cylinder, "Pied", body, new Vector3(0f, 0.55f, 0f), new Vector3(0.05f, 0.5f, 0.05f), _black8);
                foreach (Transform c in body) if (c.name == "Patte") foreach (var col in c.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
                Torso(body);
                Visual(PrimitiveType.Cylinder, "Cou", body, new Vector3(0f, 1.69f, 0f), new Vector3(0.08f, 0.05f, 0.08f), _rawWood);
                // Tête-pelote, visage, épingles.
                var head = new GameObject("Tête").transform;
                head.SetParent(body, false);
                head.localPosition = new Vector3(0f, 1.73f, 0f);
                // Un visage de porcelaine fêlée, trop long, aux orbites vides ; la bouche cousue de fil rouge ;
                // la pelote d'épingles est devenue son chignon, et des épingles sont plantées dans la joue.
                var porcelain = GetMaterial("PorcelaineCostumiere", new Color(0.86f, 0.83f, 0.77f), 0.75f);
                var glint = GetMaterial("LueurCostumiere", new Color(0.2f, 0.02f, 0.02f), 0f, new Color(1.6f, 0.12f, 0.08f));
                Visual(PrimitiveType.Sphere, "Chignon-pelote", head, new Vector3(0f, 0.17f, -0.08f), new Vector3(0.2f, 0.18f, 0.18f), _pinRed);
                Visual(PrimitiveType.Sphere, "Visage de porcelaine", head, new Vector3(0f, 0.09f, 0.02f), new Vector3(0.19f, 0.29f, 0.2f), porcelain);
                foreach (var x in new[] { -0.045f, 0.045f })
                {
                    Visual(PrimitiveType.Sphere, "Orbite vide", head, new Vector3(x, 0.13f, 0.1f), new Vector3(0.055f, 0.045f, 0.03f), _black8);
                    Visual(PrimitiveType.Sphere, "Lueur au fond de l'orbite", head, new Vector3(x, 0.128f, 0.108f), Vector3.one * 0.009f, glint);
                }
                Visual(PrimitiveType.Cube, "Fêlure", head, new Vector3(0.03f, 0.2f, 0.095f), new Vector3(0.004f, 0.09f, 0.004f), _black8, new Vector3(0f, 0f, 25f));
                Visual(PrimitiveType.Cube, "Fêlure", head, new Vector3(0.05f, 0.08f, 0.1f), new Vector3(0.004f, 0.06f, 0.004f), _black8, new Vector3(0f, 0f, -30f));
                Visual(PrimitiveType.Cube, "Bouche cousue", head, new Vector3(0f, 0.01f, 0.1f), new Vector3(0.08f, 0.006f, 0.006f), _black8);
                for (int k = 0; k < 5; k++)
                    Visual(PrimitiveType.Cube, "Point de couture", head, new Vector3(-0.032f + k * 0.016f, 0.01f, 0.103f), new Vector3(0.003f, 0.03f, 0.003f), _red8, new Vector3(0f, 0f, k % 2 == 0 ? 20f : -20f));
                foreach (var (px, py) in new[] { (0.07f, 0.06f), (-0.075f, 0.03f), (0.06f, -0.02f) })
                    Visual(PrimitiveType.Cylinder, "Épingle dans la joue", head, new Vector3(px, py, 0.08f), new Vector3(0.005f, 0.05f, 0.005f), _steelBlade, new Vector3(70f, px * 300f, 0f));
                var pinColors = new[] { _ochre, _thread, _tapeYellow, _flatForest, _steelBlade, _velvetRed };
                var pins = new List<Transform>();
                for (int i = 0; i < 16; i++)
                {
                    float a = i * 137.5f * Mathf.Deg2Rad;
                    float tilt = 15f + (i % 4) * 14f;
                    var pin = new GameObject("Épingle").transform;
                    pin.SetParent(head, false);
                    pin.localPosition = new Vector3(Mathf.Cos(a) * 0.06f, 0.2f, Mathf.Sin(a) * 0.05f);
                    pin.localRotation = Quaternion.LookRotation(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a))) * Quaternion.Euler(-90f + tilt, 0f, 0f);
                    Visual(PrimitiveType.Cylinder, "Tige", pin, new Vector3(0f, 0.05f, 0f), new Vector3(0.006f, 0.05f, 0.006f), _steelBlade);
                    Visual(PrimitiveType.Sphere, "Tête d'épingle", pin, new Vector3(0f, 0.1f, 0f), Vector3.one * 0.022f, pinColors[i % pinColors.Length]);
                    pins.Add(pin);
                }
                // Les bras : deux mètres-rubans (déroulés sur l'axe z du bras) terminés par des ciseaux.
                var scissors = new List<Transform>();
                Transform Arm(float side)
                {
                    var arm = new GameObject(side < 0 ? "Ruban gauche" : "Ruban droit").transform;
                    arm.SetParent(body, false);
                    arm.localPosition = new Vector3(side * 0.24f, 1.55f, 0.02f);
                    Visual(PrimitiveType.Cube, "Ruban", arm, new Vector3(0f, 0f, 0.5f), new Vector3(0.05f, 0.006f, 1f), _tapeYellow);
                    for (int k = 1; k < 10; k++)
                        Visual(PrimitiveType.Cube, "Graduation", arm, new Vector3(0f, 0.004f, k * 0.1f), new Vector3(0.03f, 0.002f, 0.006f), _black8);
                    var sc = new GameObject("Ciseaux").transform;
                    sc.SetParent(arm, false);
                    sc.localPosition = new Vector3(0f, 0f, 1f);
                    Visual(PrimitiveType.Cube, "Lame", sc, new Vector3(0.025f, 0f, 0.2f), new Vector3(0.035f, 0.008f, 0.4f), _steelBlade, new Vector3(0f, 9f, 0f));
                    Visual(PrimitiveType.Cube, "Lame", sc, new Vector3(-0.025f, 0f, 0.2f), new Vector3(0.035f, 0.008f, 0.4f), _steelBlade, new Vector3(0f, -9f, 0f));
                    foreach (var x in new[] { -0.03f, 0.03f })
                        Visual(PrimitiveType.Cylinder, "Anneau", sc, new Vector3(x, 0f, -0.03f), new Vector3(0.05f, 0.006f, 0.05f), _black8);
                    scissors.Add(sc);
                    return arm;
                }
                monster.armLeft = Arm(-1f);
                monster.armRight = Arm(1f);
                // Le fil rouge qui traîne derrière elle.
                var threadGo = new GameObject("Fil rouge");
                threadGo.transform.SetParent(root.transform, false);
                var line = threadGo.AddComponent<LineRenderer>();
                line.useWorldSpace = true;
                line.widthMultiplier = 0.012f;
                line.sharedMaterial = _red8;
                line.positionCount = 0;
                line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                monster.thread = line;
                // Plus grande qu'un mannequin : 2,1 m, elle domine les autres.
                body.localScale = Vector3.one * 1.2f;
                // Des lambeaux de toile sombre qui pendent du buste.
                var rag = GetMaterial("LambeauxCostumiere", new Color(0.12f, 0.1f, 0.09f), 0.1f);
                for (int k = 0; k < 7; k++)
                {
                    float ang = k * 51f * Mathf.Deg2Rad;
                    Visual(PrimitiveType.Cube, "Lambeau", body, new Vector3(Mathf.Sin(ang) * 0.2f, 0.95f - (k % 3) * 0.06f, Mathf.Cos(ang) * 0.15f), new Vector3(0.07f, 0.45f + (k % 3) * 0.12f, 0.01f), rag, new Vector3(0f, k * 51f, (k % 2 == 0 ? 6f : -8f)));
                }
                monster.body = body;
                monster.head = head;
                monster.pins = pins.ToArray();
                monster.scissors = scissors.ToArray();
                monster.wheels = wheels.ToArray();
                monster.voice = Level6Builder.Voice(root, 1.5f, 18f);
                return SavePrefab(root, "Costumiere");
            }

            /// <summary>
            /// Le Machiniste : 2,15 m, voûté, bleu de travail délavé, tablier de cuir, un sac de sable en jute à la place
            /// de la tête (deux croix cousues pour les yeux, une couture en guise de bouche), des cordes enroulées
            /// en bandoulière, un crochet de levage en fer à la main droite.
            /// </summary>
            public static GameObject BuildStagehandPrefab()
            {
                CreateMaterials8();
                var denim = GetMaterial("BleuMachiniste", new Color(0.16f, 0.2f, 0.26f), 0.15f);
                var leather = GetMaterial("CuirTablierMachiniste", new Color(0.22f, 0.14f, 0.09f), 0.35f);
                var rope = GetMaterial("CordeChanvre", new Color(0.6f, 0.5f, 0.32f), 0.1f);
                var skin = GetMaterial("MainsGrisesMachiniste", new Color(0.42f, 0.4f, 0.37f), 0.25f);
                var (root, _) = Level6Builder.Character("Machiniste", 0.32f, 2.1f);
                var m = root.AddComponent<StagehandMonster>();
                var visual = new GameObject("Corps visible");
                visual.transform.SetParent(root.transform, false);
                // Corps articulé (fiche d'animation de Claude Design : 2 m).
                visual.transform.localScale = Vector3.one * (2f / 1.8f);
                var rig = Level4Builder.BuildFigure(visual.transform, denim, denim, skin, _black8, _black8);
                rig.neutralRest = true;
                rig.neutralPelvis = rig.pelvis.localPosition;
                foreach (var tr in visual.GetComponentsInChildren<Transform>(true))
                    if (tr.parent == rig.head || tr.name is "Haut (nœud)" or "Pyjama (col)" or "Haut (revers)" or "Haut (ceinture nouée)") tr.gameObject.SetActive(false);
                var body = rig.torso;
                // Plus large d'épaules qu'un client, tablier de cuir, bretelles.
                Visual(PrimitiveType.Capsule, "Bleu de travail", body, new Vector3(0f, 0.26f, 0f), new Vector3(0.45f, 0.29f, 0.27f), denim);
                Visual(PrimitiveType.Cube, "Tablier de cuir (haut)", body, new Vector3(0f, 0.16f, 0.135f), new Vector3(0.32f, 0.36f, 0.03f), leather);
                Visual(PrimitiveType.Cube, "Tablier de cuir (bas)", rig.pelvis, new Vector3(0f, -0.16f, 0.15f), new Vector3(0.33f, 0.42f, 0.025f), leather, new Vector3(-5f, 0f, 0f));
                foreach (var x in new[] { -0.1f, 0.1f })
                    Visual(PrimitiveType.Cube, "Bretelle", body, new Vector3(x, 0.4f, 0.125f), new Vector3(0.035f, 0.2f, 0.02f), leather);
                // Cordes en bandoulière : un anneau de segments.
                for (int k = 0; k < 14; k++)
                {
                    float a = k / 14f * Mathf.PI * 2f;
                    var seg = Visual(PrimitiveType.Cylinder, "Corde", body, new Vector3(Mathf.Cos(a) * 0.25f, 0.27f + Mathf.Sin(a) * 0.29f, 0.02f), new Vector3(0.045f, 0.08f, 0.045f), rope, new Vector3(0f, 0f, a * Mathf.Rad2Deg));
                    seg.transform.RotateAround(body.TransformPoint(new Vector3(0f, 0.27f, 0f)), body.forward, 35f);
                }
                // Tête : un sac de sable de décor, ficelé au cou (il ballotte en retard sur le corps).
                var head = rig.head;
                Visual(PrimitiveType.Sphere, "Sac de jute", head, new Vector3(0f, 0.12f, 0f), new Vector3(0.28f, 0.34f, 0.26f), _burlap8);
                foreach (var y in new[] { 0.045f, 0.2f }) // un sac plein est presque carré
                    Visual(PrimitiveType.Capsule, "Bourrelet du sac", head, new Vector3(0f, y, 0f), new Vector3(0.17f, 0.145f, 0.23f), _burlap8, new Vector3(0f, 0f, 90f));
                Visual(PrimitiveType.Cylinder, "Ficelle du cou", head, new Vector3(0f, -0.03f, 0f), new Vector3(0.16f, 0.02f, 0.15f), rope);
                foreach (var x in new[] { -0.06f, 0.06f })
                    foreach (var r in new[] { 40f, -40f })
                        Visual(PrimitiveType.Cube, "Croix cousue (œil)", head, new Vector3(x, 0.15f, 0.126f), new Vector3(0.066f, 0.012f, 0.01f), _black8, new Vector3(0f, 0f, r));
                Visual(PrimitiveType.Cube, "Couture (bouche)", head, new Vector3(0f, 0.05f, 0.122f), new Vector3(0.11f, 0.008f, 0.01f), _red8, new Vector3(0f, 0f, -6f));
                for (int k = 0; k < 4; k++)
                    Visual(PrimitiveType.Cube, "Point", head, new Vector3(-0.042f + k * 0.028f, 0.05f, 0.124f), new Vector3(0.004f, 0.03f, 0.004f), _red8);
                // Le crochet de levage, dans la main droite (il pend dans le prolongement du bras).
                var hook = new GameObject("Crochet de levage").transform;
                hook.SetParent(rig.elbowR, false);
                hook.localPosition = new Vector3(0f, -0.29f, 0.02f);
                hook.localRotation = Quaternion.Euler(55f, 0f, 0f);
                hook.localScale = Vector3.one * 1.2f;
                Visual(PrimitiveType.Cylinder, "Manche du crochet", hook, new Vector3(0f, 0f, 0.12f), new Vector3(0.035f, 0.18f, 0.035f), _rawWood, new Vector3(90f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Tige de fer", hook, new Vector3(0f, 0f, 0.42f), new Vector3(0.022f, 0.14f, 0.022f), _iron, new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) * 29f * Mathf.Deg2Rad;
                    Visual(PrimitiveType.Cylinder, "Courbe du crochet", hook, new Vector3(0f, -0.075f + Mathf.Cos(a) * 0.075f, 0.56f + Mathf.Sin(a) * 0.075f), new Vector3(0.022f, 0.022f, 0.022f), _iron, new Vector3(90f + a * Mathf.Rad2Deg, 0f, 0f));
                }
                foreach (var r in visual.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(r);
                m.rig = visual.AddComponent<PosedRig>();
                m.rig.rig = rig;
                m.rig.sheet = "Machiniste";
                m.rig.looseHead = true;
                m.rig.Snapshot("Crochet", 0f);
                m.visual = visual;
                m.voice = Level6Builder.Voice(root, 1.5f, 20f);
                return SavePrefab(root, "Machiniste");

            }
        }
    }
}
