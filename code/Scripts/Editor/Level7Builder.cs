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
        /// Level 7 : la Direction du Minuit Palace (z + 750), d'après le document de Claude Design (08/12).
        /// Rez-de-chaussée, derrière la réception : un couloir de bureaux vitrés, le standard téléphonique (et la cabine
        /// où la Standardiste enferme ceux qu'elle attrape), les archives et leurs registres, le courrier pneumatique,
        /// la comptabilité, et au fond le bureau du directeur, fermé par un code à 4 chiffres.
        ///   Plan (x vers l'est, z vers le nord) :
        ///   z 30-40 : bureau du directeur (x -8..8), porte à code au bout du couloir.
        ///   z 22-30 : archives (ouest, x -20..-2) · couloir (x -2..2) · comptabilité (est, x 2..18, z 20-30).
        ///   z  8-22 : courrier pneumatique (x -20..-12) · réservations / secrétariat (x -12..-2) · couloir · standard (x 2..18, z 8-20).
        ///   z  0- 8 : hall d'arrivée (ascenseur de service, console de départ).
        /// </summary>
        static partial class Level7Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 750f);

            static Material _adminWall, _lino, _linoDark, _brownWood, _bankerShade, _bankerGlow, _paperMat, _registerMat,
                _bakelite, _brass, _greyCloth, _glass7, _neonTube, _orangeLed, _wire, _felt, _carpet7;

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            static void CreateMaterials7()
            {
                _adminWall = GetMaterial("PeintureAdministrative", new Color(0.36f, 0.44f, 0.36f), 0.2f);
                _lino = GetMaterial("LinoleumVert", new Color(0.2f, 0.3f, 0.24f), 0.45f);
                _linoDark = GetMaterial("LinoleumSombre", new Color(0.12f, 0.15f, 0.13f), 0.45f);
                _brownWood = GetMaterial("BoisBureau", new Color(0.24f, 0.14f, 0.08f), 0.5f);
                _bankerShade = GetMaterial("AbatJourBanquier", new Color(0.05f, 0.35f, 0.15f), 0.85f, new Color(0.02f, 0.25f, 0.08f));
                _bankerGlow = GetMaterial("AmpouleBanquier", new Color(1f, 0.85f, 0.55f), 0.5f, new Color(2.5f, 1.8f, 0.9f));
                _paperMat = GetMaterial("PapierJauni", new Color(0.86f, 0.8f, 0.62f), 0.1f);
                _registerMat = GetMaterial("RegistreRelie", new Color(0.35f, 0.12f, 0.08f), 0.3f);
                _bakelite = GetMaterial("Bakelite", new Color(0.03f, 0.03f, 0.03f), 0.9f);
                _brass = GetMaterial("LaitonDirection", new Color(0.72f, 0.56f, 0.26f), 0.75f);
                _greyCloth = GetMaterial("TailleurGris", new Color(0.36f, 0.36f, 0.38f), 0.2f);
                _glass7 = Level6Builder.Transparent("VitreBureau", new Color(0.6f, 0.7f, 0.65f, 0.18f), 0.95f);
                _neonTube = GetMaterial("AmpouleNeonBureau", new Color(0.9f, 0.95f, 0.85f), 0.5f, new Color(0.85f, 0.95f, 0.8f) * 2.5f);
                _orangeLed = GetMaterial("VoyantStandard", new Color(1f, 0.5f, 0.1f), 0.6f, new Color(1f, 0.45f, 0.08f) * 2f);
                _wire = Level6Builder.Unlit("FilTelephone", new Color(0.02f, 0.02f, 0.02f));
                _felt = GetMaterial("FeutreVert", new Color(0.1f, 0.28f, 0.16f), 0.1f);
                _carpet7 = GetMaterial("MoquetteDirecteur", new Color(0.22f, 0.07f, 0.07f), 0.15f);
                DesignTexture(_adminWall, "L7_papier_peint", 0.5f);
                DesignTexture(_lino, "L7_moquette", 1f, new Color(0.8f, 0.8f, 0.8f));
                DesignTexture(_linoDark, "L7_moquette", 1f, new Color(0.55f, 0.55f, 0.55f));
                DesignTexture(_carpet7, "L7_moquette", 1f, new Color(1.1f, 0.85f, 0.85f));
                DesignTexture(_brownWood, "L7_bois_verni", 1f);
                DesignTexture(_registerMat, "L7_cuir", 0.5f);
            }

            static readonly List<OfficePhone> Phones = new();
            static readonly List<Vector3> Loot = new();

            public static void Build(LevelLayout level1)
            {
                CreateMaterials7();
                Phones.Clear();
                Loot.Clear();
                var root = new GameObject("La Direction - Level 7").transform;
                root.position = Origin;
                var ceilings = Group("Plafonds", root);
                var walls = Group("Murs", root);
                var deco = Group("Décoration", root);
                var furniture = Group("Mobilier", root);
                var lights = Group("Lumières", root);
                var doors = Group("Portes", root);
                var points = new GameObject("LevelLayout - Level 7 (points)").transform;
                _socketsGroup = Group("Prises téléphoniques", root);

                // --- Sols, pièce par pièce (limite de 8 lumières par objet) ---
                Floor(root, -6f, 6f, 0f, 8f, _linoDark);          // hall
                Floor(root, -2f, 2f, 8f, 30f, _lino);             // couloir
                Floor(root, -12f, -2f, 8f, 16f, _parquet);        // réservations
                Floor(root, -12f, -2f, 16f, 22f, _parquet);       // secrétariat
                Floor(root, -20f, -12f, 8f, 22f, _linoDark);      // courrier
                Floor(root, -20f, -11f, 22f, 30f, _parquet);      // archives (ouest)
                Floor(root, -11f, -2f, 22f, 30f, _parquet);       // archives (est)
                Floor(root, 2f, 10f, 8f, 20f, _lino);             // standard (ouest)
                Floor(root, 10f, 18f, 8f, 20f, _lino);            // standard (est)
                Floor(root, 2f, 18f, 20f, 30f, _parquet);         // comptabilité
                Floor(root, -8f, 8f, 30f, 40f, _carpet7);         // directeur
                Checker(deco, -6f, 6f, 0f, 8f, 1f, _lino, _linoDark);
                Box("Plafond", ceilings, new Vector3(-1f, H + 0.1f, 20f), new Vector3(38.4f, 0.2f, 40.4f), _ceiling);

                // --- Habillage (09/12) : toiles dans les coins, feuilles tombées au sol ---
                foreach (var (x0, x1, z0, z1) in new[] { (-6f, 6f, 0f, 8f), (-12f, -2f, 8f, 16f), (-12f, -2f, 16f, 22f), (-20f, -12f, 8f, 22f),
                    (-20f, -11f, 22f, 30f), (-11f, -2f, 22f, 30f), (2f, 10f, 8f, 20f), (10f, 18f, 8f, 20f), (2f, 18f, 20f, 30f), (-8f, 8f, 30f, 40f) })
                {
                    Dressing.CornerWebs(deco, x0 + 0.1f, x1 - 0.1f, z0 + 0.1f, z1 - 0.1f, H - 0.02f, 0.6f, Mathf.Abs((int)(x0 + z0)) & 3);
                    Dressing.Scatter(deco, "Feuille tombée", x0 + 0.6f, x1 - 0.6f, z0 + 0.6f, z1 - 0.6f, 0f, (int)((x1 - x0) * (z1 - z0) / 12f),
                        new Vector3(0.21f, 0.002f, 0.29f), new[] { _paperMat }, (int)(x0 * 31f + z0));
                }
                Dressing.Scatter(deco, "Feuille tombée", -1.5f, 1.5f, 8.5f, 29.5f, 0f, 9, new Vector3(0.21f, 0.002f, 0.29f), new[] { _paperMat }, 77);

                // --- Murs ---
                _wallHeight = H;
                _wallMat = _adminWall;
                // Hall.
                WallX(walls, 0f, -6f, 6f);
                WallZ(walls, -6f, 0f, 8f);
                WallZ(walls, 6f, 0f, 8f);
                // Façade sud des ailes, et mur nord (bout du couloir : porte du directeur).
                WallX(walls, 8f, -20f, 18f, new Vector2(0f, WideDoor));
                WallX(walls, 30f, -20f, 18f, new Vector2(0f, Door));
                WallZ(walls, -20f, 8f, 30f);
                WallZ(walls, 18f, 8f, 30f);
                // Couloir : côté ouest vitré jusqu'aux archives, côté est vitré devant le standard.
                GlassWallZ(walls, -2f, 8f, 22f, 12f, 19f);
                WallZ(walls, -2f, 22f, 30f, new Vector2(26f, WideDoor));
                GlassWallZ(walls, 2f, 8f, 20f, 16f);
                WallZ(walls, 2f, 20f, 30f, new Vector2(25f, Door));
                // Ouest : réservations, secrétariat, courrier, archives.
                WallX(walls, 16f, -12f, -2f);
                WallX(walls, 22f, -20f, -2f);
                WallZ(walls, -12f, 8f, 22f, new Vector2(12f, Door), new Vector2(19f, Door));
                // Est : standard / comptabilité.
                WallX(walls, 20f, 2f, 18f, new Vector2(15f, Door));
                // Bureau du directeur.
                WallZ(walls, -8f, 30f, 40f);
                WallZ(walls, 8f, 30f, 40f);
                WallX(walls, 40f, -8f, 8f);

                // --- Hall d'arrivée : ascenseur de service, console de départ, enseigne ---
                foreach (var x in new[] { -1.1f, 1.1f })
                {
                    Box("Cadre d'ascenseur", deco, new Vector3(x, 1.4f, 0.14f), new Vector3(2f, 2.8f, 0.08f), _brass, false);
                    Box("Porte d'ascenseur", deco, new Vector3(x, 1.25f, 0.18f), new Vector3(1.7f, 2.5f, 0.06f), _steel, false);
                }
                Label3D(deco, "SERVICE · BOUTIQUE", new Vector3(0f, 2.95f, 0.2f), 0f, 0.02f, new Color(0.85f, 0.8f, 0.6f));
                DepartureConsole(furniture, new Vector3(-4.6f, 0f, 4f), 90f);
                Label3D(deco, "MINUIT PALACE", new Vector3(0f, 2.75f, 7.86f), 180f, 0.04f, new Color(0.85f, 0.7f, 0.35f));
                Label3D(deco, "DIRECTION · PERSONNEL SEULEMENT", new Vector3(0f, 2.45f, 7.86f), 180f, 0.014f, new Color(0.8f, 0.75f, 0.6f));
                Bench(furniture, new Vector3(4.9f, 0f, 4f), -90f);
                Plant(furniture, new Vector3(5.2f, 0f, 7.2f), 1f);
                Lamp("Lustre du hall", lights, new Vector3(0f, H - 0.4f, 4f), 2.4f, 9f, false);
                WallPhone(furniture, 0, "Hall d'arrivée", new Vector3(5.88f, 0f, 2f), -90f);

                // --- Couloir : néons qui grésillent, horloge pointeuse au bout ---
                for (float z = 11f; z < 30f; z += 5f)
                    CeilingTube(lights, new Vector3(0f, H, z), 0f, z is > 15f and < 17f or > 25f);
                PunchClock(furniture, new Vector3(-1.75f, 0f, 28.6f), 90f);
                WallPhone(furniture, 6, "Couloir", new Vector3(1.88f, 0f, 21.5f), -90f);
                Label3D(deco, "STANDARD", new Vector3(2.12f, 2.6f, 16f), -90f, 0.016f, new Color(0.85f, 0.75f, 0.45f));
                Label3D(deco, "RÉSERVATIONS", new Vector3(-2.12f, 2.6f, 12f), 90f, 0.016f, new Color(0.85f, 0.75f, 0.45f));
                Label3D(deco, "SECRÉTARIAT", new Vector3(-2.12f, 2.6f, 19f), 90f, 0.016f, new Color(0.85f, 0.75f, 0.45f));
                Label3D(deco, "ARCHIVES", new Vector3(-2.12f, 2.75f, 26f), 90f, 0.018f, new Color(0.85f, 0.75f, 0.45f));
                Label3D(deco, "COMPTABILITÉ", new Vector3(2.12f, 2.6f, 25f), -90f, 0.016f, new Color(0.85f, 0.75f, 0.45f));

                // --- Réservations et secrétariat (bureaux vitrés) ---
                Desk(furniture, new Vector3(-7f, 0f, 11f), 90f, true, 1, "Réservations");
                Desk(furniture, new Vector3(-7f, 0f, 14.2f), 90f, false, -1, null);
                FilingCabinet(furniture, new Vector3(-11.6f, 0f, 9f), 90f);
                Wardrobe(furniture, "l'armoire des réservations", new Vector3(-6.2f, 0f, 8.45f), 0f);
                Container(deco, ContainerKind.Valise, new Vector3(-10.6f, 0f, 14.8f), 90f);
                RoomFill(lights, new Vector3(-7f, 0f, 12f), 8f, new Color(0.9f, 0.95f, 0.8f));
                Loot.Add(new Vector3(-4f, 0f, 9.5f)); Loot.Add(new Vector3(-10.5f, 0f, 11.5f));

                Desk(furniture, new Vector3(-7.5f, 0f, 18.6f), 90f, true, 2, "Secrétariat");
                Typewriter(furniture, new Vector3(-4.4f, 0.78f, 20.9f), 180f);
                Box("Table de la machine", furniture, new Vector3(-4.4f, 0.38f, 21.1f), new Vector3(1.2f, 0.76f, 0.6f), _brownWood);
                FilingCabinet(furniture, new Vector3(-11.6f, 0f, 20.8f), 90f);
                Container(deco, ContainerKind.Coffre, new Vector3(-10.9f, 0f, 17.2f), 90f);
                RoomFill(lights, new Vector3(-7f, 0f, 19f), 7f, new Color(0.9f, 0.95f, 0.8f));
                Loot.Add(new Vector3(-9.5f, 0f, 21f));

                // --- Courrier pneumatique ---
                PneumaticWall(furniture, -19.85f, 9.5f, 20.5f);
                Box("Table de tri", furniture, new Vector3(-16f, 0.45f, 15f), new Vector3(1.4f, 0.9f, 5f), _brownWood);
                for (int i = 0; i < 9; i++)
                    Box("Cartouche", furniture, new Vector3(-16f + (i % 3 - 1) * 0.35f, 0.95f, 13.2f + i * 0.4f), new Vector3(0.09f, 0.09f, 0.3f), _brass, false, new Vector3(0f, i * 17f, 0f), PrimitiveType.Cylinder);
                Wardrobe(furniture, "le placard du courrier", new Vector3(-12.45f, 0f, 9.4f), -90f);
                Container(deco, ContainerKind.Malle, new Vector3(-18.6f, 0f, 21.1f), 180f);
                WallPhone(furniture, 3, "Courrier pneumatique", new Vector3(-12.12f, 0f, 16f), -90f);
                Lamp("Ampoule du courrier", lights, new Vector3(-16f, H - 0.3f, 12f), 1.6f, 7f, true);
                Lamp("Ampoule du courrier", lights, new Vector3(-16f, H - 0.3f, 19f), 1.6f, 7f, false);
                Loot.Add(new Vector3(-14.5f, 0f, 10f)); Loot.Add(new Vector3(-18f, 0f, 16f));

                // --- Archives : registres jusqu'au plafond, les 4 pages du 13 novembre (une par chiffre du code) ---
                for (int row = 0; row < 4; row++)
                {
                    float x = -18.2f + row * 3.6f;
                    ShelfRow(furniture, new Vector3(x, 0f, 23.4f), 5.2f, 0f);
                }
                Box("Table de consultation", furniture, new Vector3(-6f, 0.4f, 27.2f), new Vector3(2.4f, 0.8f, 1.2f), _brownWood);
                BankerLamp(furniture, lights, new Vector3(-6.7f, 0.8f, 27.4f), 0f);
                Desk(furniture, new Vector3(-4f, 0f, 23.4f), 180f, true, 4, "Archives");
                RegisterPage(furniture, 0, new Vector3(-5.6f, 0.81f, 27f), 20f);
                RegisterPage(furniture, 1, new Vector3(-12.8f, 0.02f, 25.6f), 70f);   // tombée dans l'allée, entre deux étagères
                RegisterPage(furniture, 2, new Vector3(-16.4f, 0.02f, 29.2f), -30f);  // au fond, au bout d'une allée
                RegisterPage(furniture, 3, new Vector3(-9.2f, 0.02f, 24.3f), 140f);   // glissée sous une étagère, côté bureau
                Wardrobe(furniture, "l'armoire des registres", new Vector3(-19.45f, 0f, 24.6f), 90f);
                Wardrobe(furniture, "le placard des archives", new Vector3(-8.2f, 0f, 29.45f), 180f);
                Container(deco, ContainerKind.Coffre, new Vector3(-11.5f, 0f, 29.3f), 180f);
                Container(deco, ContainerKind.Valise, new Vector3(-2.8f, 0f, 29.2f), 180f);
                Lamp("Ampoule des archives", lights, new Vector3(-16.4f, H - 0.3f, 25.5f), 2.2f, 9f, true);
                Lamp("Ampoule des archives", lights, new Vector3(-9.2f, H - 0.3f, 25.5f), 2.2f, 9f, false);
                RoomFill(lights, new Vector3(-11f, 0f, 26f), 12f, new Color(1f, 0.85f, 0.6f));
                Loot.Add(new Vector3(-12.8f, 0f, 27.5f)); Loot.Add(new Vector3(-16.4f, 0f, 27.4f)); // (pas sur la page du registre, qu'il cachait)

                // --- Le standard : console à fiches, la chaise de la Standardiste, la cabine ---
                var operatorSeat = BuildSwitchboard(furniture, deco, lights, points);
                var prison = BuildCabin(furniture, doors, points);
                Wardrobe(furniture, "le vestiaire des opératrices", new Vector3(9f, 0f, 19.45f), 180f);
                Container(deco, ContainerKind.Valise, new Vector3(6.5f, 0f, 8.6f), 0f);
                RoomFill(lights, new Vector3(9f, 0f, 14f), 9f, new Color(1f, 0.8f, 0.55f));
                Loot.Add(new Vector3(7.5f, 0f, 12f));

                // --- Comptabilité ---
                Desk(furniture, new Vector3(6f, 0f, 23f), 0f, true, 5, "Comptabilité");
                Desk(furniture, new Vector3(10f, 0f, 23f), 0f, false, -1, null);
                Desk(furniture, new Vector3(14f, 0f, 23f), 0f, false, -1, null);
                Typewriter(furniture, new Vector3(10f, 0.78f, 23.1f), 0f);
                FilingCabinet(furniture, new Vector3(17.6f, 0f, 27f), -90f);
                FilingCabinet(furniture, new Vector3(17.6f, 0f, 28.4f), -90f);
                Wardrobe(furniture, "l'armoire de la comptabilité", new Vector3(9f, 0f, 29.45f), 180f);
                Container(deco, ContainerKind.Coffre, new Vector3(3f, 0f, 29.2f), 180f);
                Container(deco, ContainerKind.Valise, new Vector3(15.5f, 0f, 20.6f), 0f);
                CeilingTube(lights, new Vector3(6f, H, 26f), 90f, false);
                CeilingTube(lights, new Vector3(13f, H, 26f), 90f, true);
                Loot.Add(new Vector3(12f, 0f, 27.5f)); Loot.Add(new Vector3(4f, 0f, 21f));

                // --- Bureau du directeur ---
                var director = BuildDirectorOffice(furniture, deco, lights, doors);

                // --- Ambiance sonore ---
                var ambience = new GameObject("Ambiance de la Direction").AddComponent<DirectionAmbience>();
                ambience.transform.SetParent(root, false);
                AudioSource Source(string name, Vector3 at, float max)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(ambience.transform, false);
                    go.transform.localPosition = at;
                    var a = go.AddComponent<AudioSource>();
                    a.playOnAwake = false;
                    Spatial(a, 1.5f, max);
                    return a;
                }
                ambience.typewriters = new[] { Source("Machine (secrétariat)", new Vector3(-4.4f, 1f, 21f), 16f), Source("Machine (comptabilité)", new Vector3(10f, 1f, 23f), 16f), Source("Machine (réservations)", new Vector3(-7f, 1f, 11f), 14f) };
                ambience.tubes = new[] { Source("Tube pneumatique", new Vector3(-19.5f, 2f, 15f), 20f) };
                ambience.clock = Source("Horloge pointeuse", new Vector3(-1.6f, 1.6f, 28.6f), 9f);

                DressDirection(root);

                BuildLayout7(level1, root, ceilings, doors, points, operatorSeat, prison, director);
            }

            // ==================================================================
            // Murs et sols
            // ==================================================================

            static void Floor(Transform parent, float x0, float x1, float z0, float z1, Material mat) =>
                Box("Sol", parent, new Vector3((x0 + x1) / 2f, -0.1f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.2f, 0.2f, z1 - z0 + 0.2f), mat);

            /// <summary>Cloison de bureau le long de Z : soubassement en bois, vitre au-dessus, imposte ; « doors » = ouvertures.</summary>
            static void GlassWallZ(Transform parent, float x, float z0, float z1, params float[] doors)
            {
                var gaps = new Vector2[doors.Length];
                for (int i = 0; i < doors.Length; i++) gaps[i] = new Vector2(doors[i], Door);
                float cursor = z0;
                var spans = new List<(float, float)>();
                foreach (var d in doors)
                {
                    if (d - Door / 2f > cursor) spans.Add((cursor, d - Door / 2f));
                    cursor = d + Door / 2f;
                }
                if (z1 > cursor) spans.Add((cursor, z1));
                foreach (var (a, b) in spans)
                {
                    float len = b - a, mid = (a + b) / 2f;
                    Box("Soubassement", parent, new Vector3(x, 0.5f, mid), new Vector3(T, 1f, len), _brownWood);
                    Box("Vitre", parent, new Vector3(x, 1.75f, mid), new Vector3(0.04f, 1.5f, len), _glass7);
                    Box("Imposte", parent, new Vector3(x, (2.5f + H) / 2f, mid), new Vector3(T, H - 2.5f, len), _adminWall);
                    for (float z = a; z <= b + 0.01f; z += Mathf.Max(0.5f, len / Mathf.Max(1, Mathf.Round(len / 1.4f))))
                        Box("Montant", parent, new Vector3(x, 1.75f, z), new Vector3(0.08f, 1.5f, 0.06f), _brownWood, false);
                    Box("Lisse", parent, new Vector3(x, 1.02f, mid), new Vector3(T + 0.06f, 0.05f, len), _brownWood, false);
                    Box("Lisse", parent, new Vector3(x, 2.5f, mid), new Vector3(T + 0.06f, 0.05f, len), _brownWood, false);
                }
                foreach (var d in doors)
                    Box("Linteau", parent, new Vector3(x, (2.4f + H) / 2f, d), new Vector3(T, H - 2.4f, Door), _adminWall);
            }

            // ==================================================================
            // Mobilier de bureau
            // ==================================================================

            /// <summary>Bureau de 1957 : plateau, caissons, sous-main, papiers ; lampe de banquier et téléphone si « phone » ≥ 0.</summary>
            static void Desk(Transform parent, Vector3 at, float facing, bool lamp, int phone, string room)
            {
                var r = Pivot(parent, "Bureau", at, facing);
                Box("Plateau", r, new Vector3(0f, 0.76f, 0f), new Vector3(1.6f, 0.05f, 0.8f), _brownWood);
                foreach (var x in new[] { -0.6f, 0.6f })
                {
                    Box("Caisson", r, new Vector3(x, 0.37f, 0f), new Vector3(0.4f, 0.74f, 0.76f), _brownWood);
                    for (int i = 0; i < 3; i++)
                        Box("Poignée", r, new Vector3(x, 0.15f + i * 0.22f, 0.39f), new Vector3(0.1f, 0.02f, 0.02f), _brass, false);
                }
                Box("Sous-main", r, new Vector3(0f, 0.79f, 0.05f), new Vector3(0.6f, 0.01f, 0.42f), _felt, false);
                Box("Papiers", r, new Vector3(0.12f, 0.8f, 0.08f), new Vector3(0.22f, 0.01f, 0.3f), _paperMat, false, new Vector3(0f, 12f, 0f));
                Box("Dossier", r, new Vector3(-0.3f, 0.81f, -0.1f), new Vector3(0.25f, 0.03f, 0.33f), _registerMat, false, new Vector3(0f, -8f, 0f));
                Chair(parent, at + Quaternion.Euler(0f, facing, 0f) * new Vector3(0f, 0f, 0.75f), facing + 180f);
                if (lamp) BankerLamp(r, null, new Vector3(-0.55f, 0.785f, -0.15f), 0f);
                if (phone >= 0) Phone(r, phone, room, new Vector3(0.55f, 0.785f, -0.12f), 200f, at, facing);
            }

            /// <summary>Lampe de banquier : pied de laiton, abat-jour vert, ampoule chaude (lumière sans ombres).</summary>
            static void BankerLamp(Transform parent, Transform lights, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Lampe de banquier", at, facing);
                Box("Socle", r, new Vector3(0f, 0.015f, 0f), new Vector3(0.18f, 0.03f, 0.12f), _brass, false);
                Box("Tige", r, new Vector3(0f, 0.17f, -0.03f), new Vector3(0.02f, 0.3f, 0.02f), _brass, false, null, PrimitiveType.Cylinder);
                Box("Abat-jour", r, new Vector3(0f, 0.33f, 0.02f), new Vector3(0.36f, 0.08f, 0.14f), _bankerShade, false);
                Box("Ampoule", r, new Vector3(0f, 0.29f, 0.02f), new Vector3(0.28f, 0.02f, 0.06f), _bankerGlow, false);
                PointLight(r, "Lumière de la lampe", new Vector3(0f, 0.2f, 0.12f), new Color(1f, 0.78f, 0.45f), 1.4f, 4.5f, false);
            }

            static void FilingCabinet(Transform parent, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Classeur à tiroirs", at, facing);
                Box("Corps", r, new Vector3(0f, 0.68f, 0f), new Vector3(0.5f, 1.36f, 0.62f), _greyCloth);
                for (int i = 0; i < 4; i++)
                {
                    Box("Tiroir", r, new Vector3(0f, 0.2f + i * 0.32f, 0.315f), new Vector3(0.44f, 0.28f, 0.02f), _metal, false);
                    Box("Étiquette", r, new Vector3(0f, 0.27f + i * 0.32f, 0.33f), new Vector3(0.12f, 0.05f, 0.01f), _paperMat, false);
                }
            }

            static void Typewriter(Transform parent, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Machine à écrire", at, facing);
                Box("Corps", r, new Vector3(0f, 0.08f, 0f), new Vector3(0.42f, 0.14f, 0.34f), _bakelite, false);
                Box("Chariot", r, new Vector3(0f, 0.17f, -0.1f), new Vector3(0.5f, 0.05f, 0.06f), _metal, false);
                Box("Feuille", r, new Vector3(0f, 0.27f, -0.11f), new Vector3(0.22f, 0.2f, 0.005f), _paperMat, false, new Vector3(-12f, 0f, 0f));
                for (int i = 0; i < 4; i++)
                    Box("Rangée de touches", r, new Vector3(0f, 0.15f - i * 0.012f, 0.03f + i * 0.04f), new Vector3(0.34f, 0.012f, 0.03f), _metal, false);
            }

            /// <summary>Étagère d'archives de 2,8 m, pleine de registres reliés (une allée de chaque côté).</summary>
            static void ShelfRow(Transform parent, Vector3 at, float length, float facing)
            {
                var r = Pivot(parent, "Étagère d'archives", at, facing);
                // (16/12) Des montants espacés : avant, deux planches pleines cachaient tous les registres.
                foreach (var x in new[] { -0.55f, 0.55f })
                    for (int k = 0; k <= 4; k++)
                        Box("Montant", r, new Vector3(x * 0.96f, 1.4f, 0.03f + k * (length - 0.06f) / 4f), new Vector3(0.06f, 2.8f, 0.06f), _brownWood, false);
                foreach (var z in new[] { 0.02f, length - 0.02f })
                    Box("Joue", r, new Vector3(0f, 1.4f, z), new Vector3(1.1f, 2.8f, 0.04f), _brownWood, false);
                ColliderBox("Étagère (obstacle)", r, new Vector3(0f, 1.4f, length / 2f), new Vector3(1.15f, 2.8f, length));
                for (int s = 0; s < 6; s++)
                {
                    float y = 0.1f + s * 0.5f;
                    Box("Tablette", r, new Vector3(0f, y, length / 2f), new Vector3(1.1f, 0.04f, length), _brownWood, false);
                    if (s == 5) continue;
                    for (float z = 0.15f; z < length - 0.2f; z += 0.13f)
                    {
                        if (_rng.NextDouble() < 0.08) continue;
                        float h = 0.32f + (float)_rng.NextDouble() * 0.1f;
                        foreach (var side in new[] { -0.27f, 0.27f })
                            Box("Registre", r, new Vector3(side, y + 0.02f + h / 2f, z), new Vector3(0.42f, h, 0.1f), _rng.NextDouble() < 0.6 ? _registerMat : _palette[_rng.Next(_palette.Length)], false);
                    }
                }
                // Une étiquette d'année sur chaque bout.
                Label3D(r, "1951 - 1957", new Vector3(0f, 2.65f, -0.02f), 180f, 0.008f, new Color(0.85f, 0.78f, 0.55f));
            }

            /// <summary>Une page du registre, posée (E pour la prendre).</summary>
            static void RegisterPage(Transform parent, int page, Vector3 at, float yaw)
            {
                var r = Pivot(parent, "Page du registre " + (page + 1), at, yaw);
                var col = r.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.05f, 0f);
                col.size = new Vector3(0.4f, 0.12f, 0.45f);
                var visual = new GameObject("Feuille");
                visual.transform.SetParent(r, false);
                Box("Page", visual.transform, new Vector3(0f, 0.004f, 0f), new Vector3(0.21f, 0.006f, 0.3f), _paperMat, false);
                Box("Bord déchiré", visual.transform, new Vector3(-0.1f, 0.006f, 0f), new Vector3(0.015f, 0.006f, 0.3f), _registerMat, false);
                Label3D(visual.transform, "13 NOV.", new Vector3(0f, 0.009f, 0.09f), 0f, 0.006f, new Color(0.45f, 0.06f, 0.04f));
                visual.transform.GetChild(visual.transform.childCount - 1).localRotation = Quaternion.Euler(90f, 0f, 0f);
                SetStaticRecursively(r, false);
                var comp = r.gameObject.AddComponent<RegisterPage>();
                comp.page = page;
                comp.visual = visual;
                // Petite lueur pour qu'on la repère à la lampe.
                PointLight(r, "Lueur de la page", new Vector3(0f, 0.4f, 0f), new Color(1f, 0.85f, 0.6f), 0.6f, 2f, false);
            }

            static void CeilingTube(Transform parent, Vector3 at, float yaw, bool flicker)
            {
                var r = Pivot(parent, "Néon de plafond", at, yaw);
                Box("Réglette", r, new Vector3(0f, -0.04f, 0f), new Vector3(0.18f, 0.06f, 1.3f), _metal, false);
                var tube = Box("Tube", r, new Vector3(0f, -0.09f, 0f), new Vector3(0.06f, 0.05f, 1.2f), _neonTube, false);
                var light = PointLight(r, "Lumière du néon", new Vector3(0f, -0.4f, 0f), new Color(0.85f, 0.95f, 0.8f), 2.2f, 8f, false);
                if (!flicker) return;
                light.gameObject.isStatic = false;
                var f = light.gameObject.AddComponent<FlickeringLight>();
                f.baseIntensity = light.intensity;
                f.bulbRenderer = tube.GetComponent<Renderer>();
            }

            /// <summary>Horloge pointeuse au mur, avec son râtelier de cartes de pointage.</summary>
            static void PunchClock(Transform parent, Vector3 at, float facing)
            {
                var r = Pivot(parent, "Horloge pointeuse", at, facing);
                Box("Boîtier", r, new Vector3(0f, 1.45f, 0f), new Vector3(0.36f, 0.5f, 0.2f), _greyCloth);
                Box("Cadran", r, new Vector3(0f, 1.58f, 0.105f), new Vector3(0.24f, 0.24f, 0.01f), _paperMat, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Aiguille", r, new Vector3(0f, 1.62f, 0.115f), new Vector3(0.01f, 0.09f, 0.005f), _black, false);
                Box("Aiguille", r, new Vector3(0.03f, 1.58f, 0.115f), new Vector3(0.06f, 0.01f, 0.005f), _black, false);
                for (int i = 0; i < 2; i++)
                {
                    var rack = Box("Râtelier", r, new Vector3(i == 0 ? -0.45f : 0.45f, 1.3f, 0.02f), new Vector3(0.3f, 0.8f, 0.06f), _brownWood, false);
                    for (int k = 0; k < 8; k++)
                        Box("Carte de pointage", r, new Vector3(i == 0 ? -0.45f : 0.45f, 1.0f + k * 0.08f, 0.06f), new Vector3(0.08f, 0.12f, 0.005f), _paperMat, false);
                }
                Label3D(r, "23:40", new Vector3(0f, 1.3f, 0.11f), 0f, 0.008f, new Color(0.7f, 0.1f, 0.05f));
            }

            /// <summary>Mur des tubes pneumatiques (salle du courrier) : arrivées de tubes en laiton, cartouches.</summary>
            static void PneumaticWall(Transform parent, float x, float z0, float z1)
            {
                var r = Group("Tubes pneumatiques", parent);
                for (float z = z0; z <= z1; z += 1.6f)
                {
                    Box("Tube", r, new Vector3(x + 0.1f, 2.2f, z), new Vector3(0.12f, 2f, 0.12f), _brass, false, null, PrimitiveType.Cylinder);
                    Box("Coude", r, new Vector3(x + 0.25f, 1.15f, z), new Vector3(0.16f, 0.2f, 0.16f), _brass, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                    Box("Corbeille d'arrivée", r, new Vector3(x + 0.45f, 0.95f, z), new Vector3(0.35f, 0.2f, 0.3f), _metal, false);
                    Label3D(r, ((int)(z * 3.7f) % 9 + 1) + "e ÉT.", new Vector3(x + 0.2f, 1.5f, z), 90f, 0.008f, new Color(0.85f, 0.75f, 0.45f));
                }
            }

            // ==================================================================
            // Téléphones
            // ==================================================================

            /// <summary>Téléphone mural (avec sa prise : la Standardiste sort de ce mur).</summary>
            static void WallPhone(Transform parent, int index, string room, Vector3 wallAt, float facing)
            {
                var r = Pivot(parent, "Téléphone mural - " + room, wallAt, facing);
                Box("Planche", r, new Vector3(0f, 1.4f, 0.02f), new Vector3(0.3f, 0.45f, 0.04f), _brownWood, false);
                Phone(r, index, room, new Vector3(0f, 1.25f, 0.1f), 0f, wallAt, facing, true);
            }

            /// <summary>
            /// Téléphone noir de 1957 (corps, cadran, combiné sur sa fourche, voyant), sa prise murale et le point d'où sort
            /// la Standardiste. « roomAt/roomFacing » : position de référence pour placer la prise sur le mur le plus proche.
            /// </summary>
            static void Phone(Transform parent, int index, string room, Vector3 local, float yaw, Vector3 roomAt, float roomFacing, bool onWall = false)
            {
                var r = Pivot(parent, "Téléphone - " + room, local, yaw);
                var col = r.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 0.08f, 0f);
                col.size = new Vector3(0.3f, 0.2f, 0.3f);
                Box("Corps", r, new Vector3(0f, 0.05f, 0f), new Vector3(0.2f, 0.1f, 0.22f), _bakelite, false);
                Box("Cadran", r, new Vector3(0f, 0.095f, 0.06f), new Vector3(0.11f, 0.01f, 0.11f), _metal, false, new Vector3(-20f, 0f, 0f), PrimitiveType.Cylinder);
                var handset = Pivot(r, "Combiné", new Vector3(0f, 0.13f, -0.03f), 0f);
                Box("Poignée", handset, Vector3.zero, new Vector3(0.05f, 0.04f, 0.2f), _bakelite, false);
                foreach (var z in new[] { -0.09f, 0.09f })
                    Box("Écouteur", handset, new Vector3(0f, -0.015f, z), new Vector3(0.07f, 0.04f, 0.07f), _bakelite, false, null, PrimitiveType.Cylinder);
                SetStaticRecursively(handset, false);
                var lamp = Box("Voyant", r, new Vector3(0.08f, 0.06f, 0.11f), Vector3.one * 0.022f, _orangeLed, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                var light = PointLight(r, "Lueur de la sonnerie", new Vector3(0f, 0.3f, 0.1f), new Color(1f, 0.5f, 0.15f), 0.6f, 2.2f, false);
                light.gameObject.isStatic = false;
                light.enabled = false;
                // Cordon débranché qui pend (ligne coupée au standard).
                var cut = Box("Cordon débranché", r, new Vector3(0.1f, onWall ? -0.25f : -0.2f, -0.08f), new Vector3(0.012f, onWall ? 0.5f : 0.4f, 0.012f), _wire, false);
                cut.isStatic = false;
                cut.SetActive(false);

                var phone = r.gameObject.AddComponent<OfficePhone>();
                phone.index = index;
                phone.roomName = room;
                phone.handset = handset;
                phone.lamp = lamp.GetComponent<Renderer>();
                phone.lampLight = light;
                phone.cutCord = cut;
                var audio = r.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 2f, 30f);
                phone.audioSource = audio;

                // La prise murale : sur le mur le plus proche du téléphone (recherchée par l'appelant via « SocketFor »).
                phone.socket = SocketFor(r, room);
                while (Phones.Count <= index) Phones.Add(null);
                Phones[index] = phone;
            }

            /// <summary>Prises murales choisies à la main, pièce par pièce (position au mur, direction vers la pièce).</summary>
            static readonly Dictionary<string, (Vector3 wall, float facing)> Sockets = new()
            {
                ["Hall d'arrivée"] = (new Vector3(5.88f, 0f, 3.2f), -90f),
                ["Réservations"] = (new Vector3(-11.88f, 0f, 13.5f), 90f),
                ["Secrétariat"] = (new Vector3(-7f, 0f, 21.88f), 180f),
                ["Courrier pneumatique"] = (new Vector3(-12.12f, 0f, 17.2f), 90f + 180f),
                ["Archives"] = (new Vector3(-2.12f, 0f, 23.2f), -90f),
                ["Comptabilité"] = (new Vector3(2.12f, 0f, 22f), 90f),
                ["Couloir"] = (new Vector3(1.88f, 0f, 22.7f), -90f),
                ["Bureau du directeur"] = (new Vector3(7.88f, 0f, 33.4f), -90f),
            };

            static Transform _socketsGroup;

            static Transform SocketFor(Transform phone, string room)
            {
                if (!Sockets.TryGetValue(room, out var s)) return null;
                var r = Pivot(_socketsGroup, "Prise - " + room, s.wall, s.facing);
                Box("Plaque", r, new Vector3(0f, 0.32f, 0.01f), new Vector3(0.09f, 0.11f, 0.02f), _paperMat, false);
                Box("Trous", r, new Vector3(0f, 0.32f, 0.022f), new Vector3(0.05f, 0.02f, 0.01f), _black, false);
                // Quelques fils qui sortent de la prise et rentrent aussitôt dans le mur.
                for (int i = 0; i < 3; i++)
                    Box("Fil", r, new Vector3(-0.02f + i * 0.02f, 0.5f + i * 0.05f, 0.012f), new Vector3(0.006f, 0.32f, 0.006f), _wire, false, new Vector3(0f, 0f, (i - 1) * 25f));
                return Marker(r, "Sortie du mur", new Vector3(0f, 0f, 0.7f));
            }

            // ==================================================================
            // Le standard et la cabine
            // ==================================================================

            /// <summary>Console à fiches contre le mur est du standard : 8 lignes, la clé d'appel, la chaise. Renvoie la chaise.</summary>
            static Transform BuildSwitchboard(Transform furniture, Transform deco, Transform lights, Transform points)
            {
                var r = Pivot(furniture, "Standard téléphonique", new Vector3(17.55f, 0f, 14f), -90f);
                // Meuble : pupitre bas + panneau vertical à fiches.
                Box("Pupitre", r, new Vector3(0f, 0.4f, 0.3f), new Vector3(4.2f, 0.8f, 0.7f), _brownWood);
                Box("Tablette", r, new Vector3(0f, 0.82f, 0.38f), new Vector3(4.3f, 0.04f, 0.8f), _brownWood, false);
                Box("Panneau", r, new Vector3(0f, 1.6f, 0.02f), new Vector3(4.2f, 1.6f, 0.2f), _brownWood);
                Box("Plaque à jacks", r, new Vector3(0f, 1.62f, 0.13f), new Vector3(3.9f, 1.3f, 0.02f), _bakelite, false);
                Label3D(r, "MINUIT PALACE — STANDARD", new Vector3(0f, 2.5f, 0.13f), 0f, 0.016f, new Color(0.85f, 0.7f, 0.35f));
                // Rangées de jacks décoratifs et de voyants orange (certains clignotent).
                var leds = new List<Renderer>();
                for (int row = 0; row < 5; row++)
                for (int col = 0; col < 18; col++)
                {
                    float x = -1.8f + col * 0.21f, y = 1.05f + row * 0.26f;
                    Box("Jack", r, new Vector3(x, y, 0.145f), new Vector3(0.03f, 0.03f, 0.01f), _metal, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    {
                        var led = Box("Voyant", r, new Vector3(x, y + 0.09f, 0.145f), Vector3.one * 0.034f, _orangeLed, false, null, PrimitiveType.Sphere);
                        led.isStatic = false;
                        leds.Add(led.GetComponent<Renderer>());
                    }
                }
                // Image forte : la vague de voyants et les fils qui se tendent quand un téléphone sonne.
                var wave = r.gameObject.AddComponent<SwitchboardWave>();
                wave.leds = leds.ToArray();
                var (from, to) = ExchangeWires();
                wave.wireFrom = from;
                wave.wireTo = to;
                wave.wireMaterial = _wire;
                // Cordons qui pendent du pupitre.
                for (int i = 0; i < 10; i++)
                    Box("Cordon", r, new Vector3(-1.6f + i * 0.34f, 0.6f, 0.68f), new Vector3(0.012f, 0.45f, 0.012f), _wire, false);
                wave.glow = PointLight(r, "Lueur des voyants", new Vector3(0f, 1.6f, 0.8f), new Color(1f, 0.55f, 0.2f), 1.1f, 4f, false);
                BankerLamp(r, null, new Vector3(-1.9f, 0.84f, 0.5f), 0f);

                // Les 8 lignes : une fiche par téléphone, avec son nom et son voyant ; la clé d'appel au milieu.
                string[] names = { "HALL", "RÉSERV.", "SECRÉT.", "COURRIER", "ARCHIVES", "COMPTA.", "COULOIR", "DIRECTEUR" };
                for (int i = 0; i < 8; i++)
                {
                    float x = -1.55f + i * 0.38f + (i >= 4 ? 0.36f : 0f);
                    var jack = Pivot(r, "Ligne " + (i + 1), new Vector3(x, 0.85f, 0.45f), 0f);
                    var col = jack.gameObject.AddComponent<BoxCollider>();
                    col.center = new Vector3(0f, 0.06f, 0f);
                    col.size = new Vector3(0.3f, 0.16f, 0.3f);
                    Box("Socle de la fiche", jack, new Vector3(0f, 0.01f, 0f), new Vector3(0.1f, 0.02f, 0.1f), _metal, false, null, PrimitiveType.Cylinder);
                    var plug = Pivot(jack, "Fiche", Vector3.zero, 0f);
                    Box("Tête de la fiche", plug, new Vector3(0f, 0.06f, 0f), new Vector3(0.035f, 0.07f, 0.035f), _brass, false, null, PrimitiveType.Cylinder);
                    Box("Cordon", plug, new Vector3(0f, -0.15f, 0.02f), new Vector3(0.012f, 0.3f, 0.012f), _wire, false);
                    SetStaticRecursively(plug, false);
                    var lamp = Box("Voyant de ligne", jack, new Vector3(0f, 0.05f, -0.12f), Vector3.one * 0.03f, _orangeLed, false, null, PrimitiveType.Sphere);
                    lamp.isStatic = false;
                    Label3D(jack, names[i], new Vector3(0f, 0.012f, 0.1f), 0f, 0.0045f, new Color(0.9f, 0.85f, 0.7f));
                    jack.GetChild(jack.childCount - 1).localRotation = Quaternion.Euler(90f, 180f, 0f);
                    var c = jack.gameObject.AddComponent<SwitchboardControl>();
                    c.mode = SwitchboardControl.Mode.Ligne;
                    c.line = i;
                    c.plug = plug;
                    c.pulledOffset = new Vector3(0f, 0.12f, 0.12f);
                    c.lamp = lamp.GetComponent<Renderer>();
                    var a = jack.gameObject.AddComponent<AudioSource>();
                    a.playOnAwake = false;
                    Spatial(a, 1f, 12f);
                    c.audioSource = a;
                }
                // Clé d'appel (grosse manette rouge).
                var call = Pivot(r, "Clé d'appel", new Vector3(0.18f, 0.85f, 0.45f), 0f);
                var callCol = call.gameObject.AddComponent<BoxCollider>();
                callCol.center = new Vector3(0f, 0.08f, 0f);
                callCol.size = new Vector3(0.28f, 0.2f, 0.28f);
                Box("Socle", call, new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.03f, 0.16f), _metal, false);
                Box("Manette", call, new Vector3(0f, 0.08f, 0f), new Vector3(0.04f, 0.12f, 0.04f), _lever, false, new Vector3(-20f, 0f, 0f));
                var callLamp = Box("Voyant d'appel", call, new Vector3(0f, 0.04f, -0.12f), Vector3.one * 0.035f, _glow, false, null, PrimitiveType.Sphere);
                callLamp.isStatic = false;
                Label3D(call, "APPEL", new Vector3(0f, 0.032f, 0.11f), 0f, 0.005f, new Color(1f, 0.6f, 0.4f));
                call.GetChild(call.childCount - 1).localRotation = Quaternion.Euler(90f, 180f, 0f);
                var callC = call.gameObject.AddComponent<SwitchboardControl>();
                callC.mode = SwitchboardControl.Mode.Appel;
                callC.lamp = callLamp.GetComponent<Renderer>();
                var callA = call.gameObject.AddComponent<AudioSource>();
                callA.playOnAwake = false;
                Spatial(callA, 1f, 12f);
                callC.audioSource = callA;

                // La chaise de l'opératrice, face à la console.
                Chair(furniture, new Vector3(16.5f, 0f, 14f), 90f);
                return Point(points, "Standardiste (assise)", W(16.45f, 0f, 14f), 90f);
            }

            /// <summary>
            /// La cabine téléphonique du standard (coin sud-ouest) : bois et vitres, porte vers le nord.
            /// C'est la « prison » de la Standardiste ; elle s'ouvre de l'extérieur sans clé (LaundryDoor).
            /// </summary>
            static Bounds BuildCabin(Transform furniture, Transform doors, Transform points)
            {
                const float x0 = 2.3f, x1 = 4.3f, z0 = 8.25f, z1 = 10.25f, h = 2.5f;
                var c = Group("Cabine du standard", furniture);
                Box("Paroi ouest", c, new Vector3(x0, h / 2f, (z0 + z1) / 2f), new Vector3(0.08f, h, z1 - z0), _brownWood);
                Box("Paroi est (bas)", c, new Vector3(x1, 0.5f, (z0 + z1) / 2f), new Vector3(0.08f, 1f, z1 - z0), _brownWood);
                Box("Paroi est (vitre)", c, new Vector3(x1, 1.75f, (z0 + z1) / 2f), new Vector3(0.03f, 1.5f, z1 - z0), _glass7);
                Box("Paroi sud", c, new Vector3((x0 + x1) / 2f, h / 2f, z0), new Vector3(x1 - x0, h, 0.08f), _brownWood);
                Box("Toit", c, new Vector3((x0 + x1) / 2f, h + 0.04f, (z0 + z1) / 2f), new Vector3(x1 - x0 + 0.1f, 0.08f, z1 - z0 + 0.1f), _brownWood);
                Label3D(c, "CABINE", new Vector3((x0 + x1) / 2f, h - 0.15f, z1 + 0.05f), 180f, 0.012f, new Color(0.9f, 0.8f, 0.5f));
                Box("Téléphone de la cabine", c, new Vector3((x0 + x1) / 2f, 1.3f, z0 + 0.1f), new Vector3(0.2f, 0.3f, 0.12f), _bakelite, false);
                PointLight(c, "Ampoule de la cabine", new Vector3((x0 + x1) / 2f, h - 0.25f, (z0 + z1) / 2f), new Color(1f, 0.8f, 0.55f), 0.6f, 3f, false);
                // Porte : un battant vitré.
                var hinge = Pivot(doors, "Porte de la cabine", new Vector3(x0 + 0.05f, 0f, z1), 90f);
                Box("Battant (bois)", hinge, new Vector3(0f, 0.5f, (x1 - x0 - 0.1f) / 2f), new Vector3(0.06f, 1f, x1 - x0 - 0.1f), _brownWood);
                Box("Battant (vitre)", hinge, new Vector3(0f, 1.7f, (x1 - x0 - 0.1f) / 2f), new Vector3(0.03f, 1.4f, x1 - x0 - 0.1f), _glass7);
                Box("Traverse", hinge, new Vector3(0f, 2.42f, (x1 - x0 - 0.1f) / 2f), new Vector3(0.06f, 0.16f, x1 - x0 - 0.1f), _brownWood);
                var lockLamp = Box("Verrou", hinge, new Vector3(0.05f, 1.05f, x1 - x0 - 0.25f), new Vector3(0.04f, 0.1f, 0.06f), _glow, false);
                SetStaticRecursively(hinge, false);
                var door = hinge.gameObject.AddComponent<LaundryDoor>();
                door.openEuler = new Vector3(0f, -100f, 0f);
                door.doorName = "la cabine";
                door.lockLamp = lockLamp.GetComponent<Renderer>();
                var audio = hinge.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 1.5f, 16f);
                door.audioSource = audio;
                Point(points, "Prison (cabine)", W((x0 + x1) / 2f, 0f, (z0 + z1) / 2f), 0f);
                Point(points, "Devant la cabine", W((x0 + x1) / 2f, 0f, z1 + 1.2f), 180f);
                return new Bounds(W((x0 + x1) / 2f, 1.25f, (z0 + z1) / 2f), new Vector3(x1 - x0, 2.5f, z1 - z0));
            }

            // ==================================================================
            // Le bureau du directeur
            // ==================================================================

            /// <summary>Porte capitonnée à code (cadran mural), grand bureau, dossier, coffre-fort, portrait.</summary>
            static Transform BuildDirectorOffice(Transform furniture, Transform deco, Transform lights, Transform doors)
            {
                // Porte capitonnée (battant vers +x à la fermeture, s'ouvre vers le nord).
                var hinge = Pivot(doors, "Porte du directeur", new Vector3(-Door / 2f + 0.02f, 0f, 30f), 90f);
                float wdt = Door - 0.04f;
                Box("Battant capitonné", hinge, new Vector3(0f, 1.15f, wdt / 2f), new Vector3(0.08f, 2.3f, wdt), _velvet);
                for (int i = 0; i < 4; i++)
                for (int k = 0; k < 3; k++)
                    Box("Clou doré", hinge, new Vector3(-0.045f, 0.5f + i * 0.45f, 0.35f + k * 0.4f), Vector3.one * 0.03f, _gold, false, null, PrimitiveType.Sphere);
                Box("Plaque", hinge, new Vector3(-0.05f, 1.75f, wdt / 2f), new Vector3(0.01f, 0.12f, 0.5f), _brass, false);
                Label3D(hinge, "E. VALCOURT — DIRECTEUR", new Vector3(-0.06f, 1.75f, wdt / 2f), -90f, 0.0055f, new Color(0.1f, 0.07f, 0.03f));
                SetStaticRecursively(hinge, false);

                // Cadran à côté de la porte (côté couloir).
                var dialRoot = Pivot(furniture, "Cadran du bureau du directeur", new Vector3(1.35f, 0f, 29.88f), 180f);
                var col = dialRoot.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 1.35f, 0.05f);
                col.size = new Vector3(0.35f, 0.45f, 0.2f);
                Box("Boîtier", dialRoot, new Vector3(0f, 1.35f, 0.04f), new Vector3(0.22f, 0.32f, 0.08f), _bakelite, false);
                var dial = Pivot(dialRoot, "Cadran", new Vector3(0f, 1.38f, 0.085f), 0f);
                Box("Disque", dial, Vector3.zero, new Vector3(0.14f, 0.008f, 0.14f), _metal, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                for (int i = 0; i < 10; i++)
                {
                    float a = (i * 30f + 40f) * Mathf.Deg2Rad;
                    Box("Trou", dial, new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f, 0.006f), new Vector3(0.018f, 0.004f, 0.018f), _black, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                }
                SetStaticRecursively(dial, false);
                var lamp = Box("Voyant", dialRoot, new Vector3(0f, 1.57f, 0.085f), Vector3.one * 0.03f, _glow, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                var dd = dialRoot.gameObject.AddComponent<DirectorDoor>();
                dd.leaf = hinge;
                dd.openEuler = new Vector3(0f, -100f, 0f);
                dd.dial = dial;
                dd.lamp = lamp.GetComponent<Renderer>();
                var audio = dialRoot.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 1.5f, 18f);
                dd.audioSource = audio;

                // Intérieur.
                var r = Group("Bureau du directeur", furniture);
                Rug(deco, new Vector3(0f, 0f, 35.5f), new Vector2(7f, 5f), _redCarpet);
                var desk = Pivot(r, "Grand bureau", new Vector3(0f, 0f, 36.5f), 180f);
                Box("Plateau", desk, new Vector3(0f, 0.78f, 0f), new Vector3(2.4f, 0.06f, 1.1f), _brownWood);
                Box("Façade", desk, new Vector3(0f, 0.4f, 0.4f), new Vector3(2.3f, 0.76f, 0.06f), _brownWood);
                foreach (var x in new[] { -0.9f, 0.9f }) Box("Caisson", desk, new Vector3(x, 0.38f, 0f), new Vector3(0.5f, 0.76f, 1f), _brownWood);
                Box("Sous-main de cuir", desk, new Vector3(0f, 0.815f, 0.05f), new Vector3(0.9f, 0.01f, 0.55f), _felt, false);
                BankerLamp(desk, null, new Vector3(0.8f, 0.81f, -0.25f), 0f);
                Phone(desk, 7, "Bureau du directeur", new Vector3(-0.8f, 0.81f, -0.2f), 180f, new Vector3(0f, 0f, 36.5f), 180f);
                Armchair(r, new Vector3(0f, 0f, 37.6f), 180f);
                // Le dossier (liste des disparus, bon de commande des déménageurs).
                var file = Box("Dossier du directeur", r, new Vector3(0.1f, 0.83f, 36.3f), new Vector3(0.3f, 0.03f, 0.4f), GetMaterial("ChemiseDossier", new Color(0.55f, 0.42f, 0.22f), 0.2f), true, new Vector3(0f, 8f, 0f));
                file.AddComponent<LoreDocument>().kind = LoreKind.DossierDirecteur;
                Box("Tampon SECRET", r, new Vector3(0.12f, 0.848f, 36.25f), new Vector3(0.16f, 0.002f, 0.05f), GetMaterial("EncreRouge", new Color(0.6f, 0.06f, 0.04f), 0.2f), false, new Vector3(0f, 8f, 0f));
                // Coffre-fort (un bout de carte y est toujours) et, posés dessus, les plans du théâtre.
                Container(deco, ContainerKind.CoffreFort, new Vector3(6.9f, 0f, 38.6f), -90f, inPianoRoom: true, behindLockedDoor: true);
                var plans = Box("Plans du théâtre (1956)", r, new Vector3(6.9f, 0.82f, 38.6f), new Vector3(0.5f, 0.04f, 0.35f), GetMaterial("PapierBleu", new Color(0.2f, 0.3f, 0.55f), 0.2f), true, new Vector3(0f, 15f, 0f));
                plans.AddComponent<LoreDocument>().kind = LoreKind.PlansTheatre;
                // Le coffre-fort englobait les plans : on ne pouvait pas les viser. Leur zone dépasse maintenant au-dessus.
                var plansZone = plans.GetComponent<BoxCollider>();
                plansZone.size = new Vector3(1f, 10f, 1f);
                plansZone.center = new Vector3(0f, 4.5f, 0f);
                PointLight(r, "Lueur sur les plans", new Vector3(6.6f, 1.6f, 38.3f), new Color(1f, 0.85f, 0.6f), 0.5f, 2.5f, false);
                // Portrait du directeur, bibliothèque, cheminée froide, cachette.
                Painting(deco, new Vector3(0f, 1.9f, 39.88f), 180f, 1.1f, 1.4f);
                Label3D(deco, "E. V. — 1956", new Vector3(0f, 1.08f, 39.86f), 180f, 0.008f, new Color(0.85f, 0.7f, 0.35f));
                Bookshelf(r, new Vector3(-7.7f, 0f, 35f), 3f, 90f);
                // La photo des trois mineurs, glissée entre les livres : l'ordre des lampes du Level 8.
                var photo = Box("Photo des mineurs (1911)", r, new Vector3(-7.4f, 1.5f, 34.4f), new Vector3(0.012f, 0.2f, 0.28f), _paper, true, new Vector3(-9f, 0f, 0f));
                photo.AddComponent<LoreDocument>().kind = LoreKind.PhotoMineurs;
                photo.GetComponent<BoxCollider>().size = new Vector3(12f, 1.5f, 1.3f);
                Box("Image sépia", photo.transform, new Vector3(0.6f, 0.08f, 0f), new Vector3(0.1f, 0.7f, 0.84f), GetMaterial("PhotoSepia", new Color(0.36f, 0.25f, 0.15f), 0.4f), false);
                Wardrobe(r, "le placard du directeur", new Vector3(-7.45f, 0f, 38.4f), 90f);
                Sofa(r, new Vector3(4.5f, 0f, 31.2f), 0f);
                Plant(r, new Vector3(-7.2f, 0f, 30.8f), 1.1f);
                Lamp("Lustre du directeur", lights, new Vector3(0f, H - 0.4f, 35f), 2.4f, 11f, false);
                RoomFill(lights, new Vector3(0f, 0f, 35f), 10f, new Color(1f, 0.8f, 0.55f));
                Loot.Add(new Vector3(-4f, 0f, 33f)); Loot.Add(new Vector3(5f, 0f, 36f));
                return dialRoot;
            }

            // ==================================================================
            // Plan de l'étage (LevelLayout)
            // ==================================================================

            static void BuildLayout7(LevelLayout level1, Transform root, Transform ceilings, Transform doors, Transform points,
                Transform operatorSeat, Bounds prison, Transform director)
            {
                var go = new GameObject("LevelLayout - Level 7");
                var layout = go.AddComponent<LevelLayout>();
                points.SetParent(go.transform, true);
                var t = go.transform;
                layout.levelNumber = GameManager.DirectionLevel;
                layout.levelName = "la Direction";
                layout.mapPiecesRequired = 4;
                layout.hasPowerCuts = false;
                layout.poweredLights = null;

                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f, W(-1.5f, 0f, 2.5f), W(1.5f, 0f, 2.5f), W(-1.5f, 0f, 4.5f), W(1.5f, 0f, 4.5f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(3.6f, 0f, 5.5f), 0f);
                var lootW = new Vector3[Loot.Count];
                for (int i = 0; i < Loot.Count; i++) lootW[i] = W(Loot[i].x, Loot[i].y, Loot[i].z);
                layout.lootPoints = Points(Group("Butin", t), 0f, lootW);
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero);

                layout.phones = Phones.ToArray();
                layout.operatorSeat = operatorSeat;
                layout.directionSearchPoints = Points(Group("Pièces (fouille)", t), 0f,
                    W(0f, 0f, 4f), W(0f, 0f, 14f), W(0f, 0f, 25f), W(-7f, 0f, 12f), W(-7f, 0f, 19f), W(-16f, 0f, 15f),
                    W(-11f, 0f, 26f), W(9f, 0f, 12f), W(10f, 0f, 26f), W(0f, 0f, 34f));
                layout.patrolPoints = layout.directionSearchPoints;

                // La cabine du standard : prison de la Standardiste, ouverte de l'extérieur sans clé.
                layout.laundryBounds = prison;
                layout.laundryPrisonPoint = points.Find("Prison (cabine)");
                layout.laundryDoorPoint = points.Find("Devant la cabine");
                layout.laundryDropPoint = operatorSeat;
                layout.laundryKeyPoints = new Transform[0];
                layout.prisonOpensFromOutside = true;
                layout.prisonName = "la cabine";

                layout.hasExitDoor = false; // on repart par l'ascenseur du hall (console de départ)

                layout.rooms = new[]
                {
                    Room("Hall", -6f, 6f, 0f, 8f), Room("Couloir", -2f, 2f, 8f, 30f),
                    Room("Réservations", -12f, -2f, 8f, 16f), Room("Secrétariat", -12f, -2f, 16f, 22f),
                    Room("Courrier", -20f, -12f, 8f, 22f), Room("Archives", -20f, -2f, 22f, 30f),
                    Room("Standard", 2f, 18f, 8f, 20f), Room("Comptabilité", 2f, 18f, 20f, 30f),
                    Room("Directeur", -8f, 8f, 30f, 40f),
                };
                layout.mapBounds = new Bounds(W(-1f, 0f, 20f), new Vector3(40f, 10f, 42f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                layout.spawnZone = new Bounds(W(0f, 1.5f, 4f), new Vector3(12f, 3.2f, 8f));
                layout.navMeshBounds = new Bounds(W(-1f, 1.6f, 20f), new Vector3(40f, 5f, 42f));
                layout.navMeshIgnore = new[] { ceilings, doors };

                // Air confiné, poussière de papier.
                var fogGo = new GameObject("Ambiance de la Direction (brume)");
                fogGo.transform.SetParent(root, false);
                var fog = fogGo.AddComponent<AmbianceZone>();
                fog.bounds = new Bounds(W(-1f, 1.6f, 20f), new Vector3(40f, 5f, 42f));
                fog.fogColor = new Color(0.025f, 0.03f, 0.025f);
                fog.fogDensity = 0.04f;
            }

            static LevelLayout.RoomInfo Room(string name, float x0, float x1, float z0, float z1) => new()
            {
                name = name,
                bounds = new Bounds(W((x0 + x1) / 2f, 1.6f, (z0 + z1) / 2f), new Vector3(x1 - x0, 3.2f, z1 - z0)),
            };

            // ==================================================================
            // Prefab : la Standardiste (planche de Claude Design, 08/12)
            // ==================================================================

            /// <summary>
            /// La Standardiste : 1,70 m, tailleur gris strict, chemisier, chignon serré, peau pâle et cireuse, casque noir vissé
            /// sur les oreilles avec son micro, bouche cousue, une fiche de laiton à la main ; les fils (OperatorWires) partent
            /// de son dos.
            /// </summary>
            public static GameObject BuildOperatorPrefab()
            {
                CreateMaterials7();
                var (root, _) = Level6Builder.Character("Standardiste", 0.3f, 1.7f);
                var monster = root.AddComponent<SwitchboardOperatorMonster>();
                var body = Level6Builder.Body(root);
                // Ordre important : « sitting » avant « idle » (Sitting Idle).
                var keywords = new Dictionary<string, string[]>
                {
                    ["Assis"] = new[] { "sitting", "sit", "assis" },
                    ["Repos"] = new[] { "idle", "repos" },
                    ["Marche"] = new[] { "walk", "marche" },
                    ["Course"] = new[] { "run", "course" },
                    ["Coup"] = new[] { "attack", "grab", "coup" },
                };
                var states = new[]
                {
                    new MixamoKit.StateSpec("Assise", "Assis", "Repos", 0.3f, (int)OperatorState.Standard),
                    new MixamoKit.StateSpec("Marche", null, "Marche", 0.2f, (int)OperatorState.Fouille, (int)OperatorState.Chasse, (int)OperatorState.Etourdi,
                        (int)OperatorState.DansLesMurs, (int)OperatorState.Traine, (int)OperatorState.Recule),
                };
                var blends = new Dictionary<string, (string, float)[]> { ["Marche"] = new[] { ("Repos", 0f), ("Marche", 1.2f), ("Course", 3.2f) } };
                var skin = GetMaterial("PeauCireuse", Level6Builder.Hex("CFC6B4"), 0.45f);
                var blouse = GetMaterial("Chemisier", Level6Builder.Hex("E6E1D6"), 0.2f);
                var hair = GetMaterial("ChignonBrun", Level6Builder.Hex("3B2A20"), 0.3f);
                var shoes = GetMaterial("EscarpinsNoirs", Level6Builder.Hex("141414"), 0.7f);
                Transform wireOrigin = null;

                var v = Level6Builder.BuildVariant(body, "Standardiste", "Assets/_HotelDeNuit/Models/Standardiste", "Standardiste_Animator", null, 1.7f, keywords,
                    new[] { "Assis", "Repos", "Marche", "Course" }, states, blends,
                    tr =>
                    {
                        var rig = Level4Builder.BuildFigure(tr, _greyCloth, _greyCloth, skin, hair, shoes);
                        Level6Builder.KeepHair(tr, 2); // chignon
                        tr.localScale = new Vector3(0.92f, 0.98f, 0.92f);
                        return (rig, new Renderer[0]);
                    },
                    a =>
                    {
                        // Casque : arceau noir, deux écouteurs vissés, micro devant la bouche.
                        Visual(PrimitiveType.Cube, "Arceau du casque", a.head, new Vector3(0f, 0.255f, 0f), new Vector3(0.2f, 0.02f, 0.03f), _bakelite);
                        foreach (var side in new[] { -1f, 1f })
                        {
                            Visual(PrimitiveType.Cube, "Arceau (côté)", a.head, new Vector3(side * 0.105f, 0.2f, 0f), new Vector3(0.018f, 0.11f, 0.03f), _bakelite);
                            Visual(PrimitiveType.Cylinder, "Écouteur", a.head, new Vector3(side * 0.112f, 0.13f, 0f), new Vector3(0.075f, 0.02f, 0.075f), _bakelite, new Vector3(0f, 0f, 90f));
                            Visual(PrimitiveType.Sphere, "Vis de l'écouteur", a.head, new Vector3(side * 0.124f, 0.13f, 0f), Vector3.one * 0.015f, _brass);
                        }
                        Visual(PrimitiveType.Cube, "Tige du micro", a.head, new Vector3(-0.08f, 0.07f, 0.07f), new Vector3(0.01f, 0.01f, 0.13f), _bakelite, new Vector3(0f, 30f, 0f));
                        Visual(PrimitiveType.Sphere, "Micro", a.head, new Vector3(-0.03f, 0.06f, 0.115f), Vector3.one * 0.028f, _bakelite);
                        // Bouche cousue : un trait sombre et des points de couture.
                        var thread = GetMaterial("FilDeCouture", Level6Builder.Hex("2A1A14"), 0.2f);
                        Visual(PrimitiveType.Cube, "Bouche cousue", a.head, new Vector3(0f, 0.035f, 0.108f), new Vector3(0.05f, 0.006f, 0.006f), thread);
                        for (int i = 0; i < 5; i++)
                            Visual(PrimitiveType.Cube, "Point de couture", a.head, new Vector3(-0.02f + i * 0.01f, 0.035f, 0.11f), new Vector3(0.003f, 0.022f, 0.004f), thread);
                        // Chemisier (col en V), deux boutons, ceinture du tailleur.
                        Visual(PrimitiveType.Cube, "Chemisier", a.chest, new Vector3(0f, a.chestY + 0.12f, 0.118f), new Vector3(0.09f, 0.13f, 0.01f), blouse, new Vector3(0f, 0f, 45f));
                        foreach (var y in new[] { 0.0f, -0.1f })
                            Visual(PrimitiveType.Sphere, "Bouton", a.chest, new Vector3(0f, a.chestY + y, 0.124f), Vector3.one * 0.02f, _bakelite);
                        Visual(PrimitiveType.Cylinder, "Ceinture", a.hips, new Vector3(0f, 0.1f, 0f), new Vector3(0.34f, 0.03f, 0.24f), _bakelite);
                        // Une fiche de laiton dans la main droite, avec son bout de cordon.
                        Visual(PrimitiveType.Cylinder, "Fiche", a.handR, new Vector3(0f, a.handY - 0.06f, 0.02f), new Vector3(0.02f, 0.05f, 0.02f), _brass);
                        Visual(PrimitiveType.Cube, "Cordon de la fiche", a.handR, new Vector3(0f, a.handY - 0.2f, 0.02f), new Vector3(0.008f, 0.22f, 0.008f), _wire);
                        // Les fils partent du milieu du dos.
                        wireOrigin = new GameObject("Départ des fils").transform;
                        wireOrigin.SetParent(a.chest, false);
                        wireOrigin.localPosition = new Vector3(0f, a.chestY + 0.02f, -0.12f);
                        // Les attaches des fils dans le dos (des fiches enfoncées dans le tailleur).
                        for (int i = 0; i < 6; i++)
                            Visual(PrimitiveType.Cylinder, "Fiche dans le dos", a.chest, new Vector3(-0.08f + (i % 3) * 0.08f, a.chestY + 0.08f - (i / 3) * 0.12f, -0.12f), new Vector3(0.025f, 0.02f, 0.025f), _brass, new Vector3(90f, 0f, 0f));
                        return null;
                    });
                monster.figure = Level6Builder.AddFigure(root, v);
                monster.bodyRoot = body.gameObject;
                var wires = root.AddComponent<OperatorWires>();
                wires.origin = wireOrigin;
                wires.material = _wire;
                monster.wires = wires;
                monster.voice = Level6Builder.Voice(root, 2f, 20f);
                monster.steps = Level6Builder.Voice(root, 1.5f, 14f);
                return SavePrefab(root, "Standardiste");
            }
        }
    }
}
