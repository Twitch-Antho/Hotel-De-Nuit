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
        /// Level 3 : le 3e étage hanté et abandonné (z + 300 dans la scène).
        /// Pièce d'arrivée (ascenseur + levier de départ), couloir, 4 chambres, lingerie (prison),
        /// salle de service (la Femme de Ménage, la clé de la lingerie), grand salon (Pianiste Mystérieuse).
        /// 10 statues de chevalier (3 cachettes, 7 qui se réveillent au 4e bout de carte), disjoncteur,
        /// lumières qui clignotent, toiles d'araignées, poussière, meubles sous des draps.
        /// </summary>
        static partial class Level3Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 300f);
            static Material _fadedWall, _fadedCarpet, _web, _dust, _shade;

            /// <summary>Matériau URP Lit transparent, visible des deux côtés (toiles d'araignées).</summary>
            static void MakeTransparent(Material mat, Texture2D texture)
            {
                mat.SetTexture("_BaseMap", texture);
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_Cull", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
                mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                mat.doubleSidedGI = true;
                EditorUtility.SetDirty(mat);
            }

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            // ==================================================================
            // Modèles et prefabs
            // ==================================================================

            static void CreateMaterials3()
            {
                _fadedWall = GetMaterial("PapierPeintFane", Color.white, 0.1f);
                ApplyTexture(_fadedWall, ProceduralTextures.Wallpaper(), new Color(0.55f, 0.55f, 0.5f), 1.2f);
                _fadedCarpet = GetMaterial("MoquetteUsee", Color.white, 0.05f);
                ApplyTexture(_fadedCarpet, ProceduralTextures.Carpet(), new Color(0.5f, 0.45f, 0.45f), 1.5f);
                _web = GetMaterial("ToileAraignee", new Color(0.85f, 0.85f, 0.82f, 0.8f), 0.1f);
                MakeTransparent(_web, ProceduralTextures.Cobweb());
                _shade = GetMaterial("AbatJourJauni", new Color(0.62f, 0.5f, 0.32f), 0.1f, new Color(0.35f, 0.22f, 0.08f));
                _dust = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Poussiere.mat");
                if (_dust == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (shader != null)
                    {
                        _dust = new Material(shader);
                        AssetDatabase.CreateAsset(_dust, Root + "/Materials/Poussiere.mat");
                    }
                }
                if (_dust != null)
                {
                    _dust.SetColor("_BaseColor", new Color(0.8f, 0.78f, 0.7f, 0.35f));
                    EditorUtility.SetDirty(_dust);
                }
            }

            // ==================================================================
            // Le niveau
            // ==================================================================

            public static void Build(LevelLayout level1)
            {
                CreateMaterials3();
                CreateMonsterMaterials();
                _statueName = 0;
                var root = new GameObject("3e étage hanté - Level 3").transform;
                root.position = Origin;
                var ceilings = Group("Plafonds", root);
                var walls = Group("Murs", root);
                var deco = Group("Décoration", root);
                var furniture = Group("Meubles", root);
                var powered = Group("Lumières (courant)", root);
                var candles = Group("Bougies", root);
                var doors = Group("Portes", root);

                // --- Sols, plafonds, murs ---
                Box("Sol", root, new Vector3(1f, -0.1f, 16f), new Vector3(34.4f, 0.2f, 52.4f), _fadedCarpet);
                Box("Plafond", ceilings, new Vector3(1f, H + 0.1f, 16f), new Vector3(34.4f, 0.2f, 52.4f), _ceiling);
                Box("Parquet du salon", deco, new Vector3(0f, 0.01f, 33f), new Vector3(32f, 0.02f, 18f), _parquet, false);
                Checker(deco, -5f, 5f, -10f, 0f, 2f, _marble, _marbleDark);

                _wallMat = _fadedWall;
                _wallHeight = H;
                WallX(walls, -10f, -5f, 5f);
                WallZ(walls, -5f, -10f, 0f);
                WallZ(walls, 5f, -10f, 0f);
                WallX(walls, 0f, -8f, 8f, new Vector2(0f, WideDoor));
                WallZ(walls, -1.5f, 0f, 24f, new Vector2(4f, Door), new Vector2(12f, Door), new Vector2(20f, Door));
                WallZ(walls, 1.5f, 0f, 24f, new Vector2(4f, Door), new Vector2(12f, Door));
                WallZ(walls, -8f, 0f, 24f, new Vector2(9f, Door)); // passage condamné vers la chambre bonus 306
                WallZ(walls, 8f, 0f, 24f);
                WallX(walls, 8f, -8f, -1.5f);
                WallX(walls, 16f, -8f, -1.5f);
                WallX(walls, 8f, 1.5f, 8f);
                WallX(walls, 16f, 1.5f, 8f, new Vector2(4.75f, Door)); // passage condamné vers la chambre bonus 305
                WallX(walls, 4f, 8f, 18f);
                WallZ(walls, 18f, 4f, 24f);
                WallX(walls, 24f, -16f, 18f, new Vector2(0f, WideDoor), new Vector2(13f, Door));
                WallZ(walls, -16f, 24f, 42f);
                WallZ(walls, 16f, 24f, 42f, new Vector2(26f, Door));   // grand salon → aile est (307, 308)
                WallX(walls, 42f, -16f, 16f, new Vector2(-11f, Door)); // grand salon → grenier
                _wallMat = _wallpaper;

                // --- Pièce d'arrivée : ascenseur, levier de départ, chariot ---
                foreach (var x in new[] { -2.4f, 2.4f })
                {
                    Box("Cadre d'ascenseur", deco, new Vector3(x, 1.4f, -9.86f), new Vector3(2.2f, 2.8f, 0.1f), _gold, false);
                    Box("Porte d'ascenseur", deco, new Vector3(x, 1.25f, -9.82f), new Vector3(1.8f, 2.5f, 0.1f), _steel, false);
                }
                Label3D(deco, "3e ÉTAGE", new Vector3(0f, 2.75f, -9.75f), 0f, 0.03f, new Color(1f, 0.8f, 0.35f));
                DepartureConsole(furniture, new Vector3(-4.2f, 0f, -5f), 90f);
                Container(furniture, ContainerKind.Valise, new Vector3(4.4f, 0f, -1.2f), 180f);
                HauntedLamp("Lampe d'arrivée", powered, new Vector3(0f, H - 0.75f, -5f), 4f, 9f);

                // --- Couloir : disjoncteur, lampes, statues ---
                BreakerPanel(furniture, new Vector3(1.25f, 0f, 20f), -90f);
                for (float z = 3f; z <= 23f; z += 5f)
                    HauntedLamp("Lampe du couloir", powered, new Vector3(0f, H - 0.75f, z), 4f, 8f);
                // Une lueur douce entre deux lampes : on distingue le couloir (et la femme de ménage qui y passe)
                // sans qu'il perde son ambiance.
                for (float z = 5.5f; z <= 20.5f; z += 5f)
                    PointLight(powered, "Lueur du couloir", new Vector3(0f, 1.2f, z), new Color(1f, 0.72f, 0.45f), 2.6f, 6f, false);
                Label3D(deco, "GRAND SALON", new Vector3(0f, 2.75f, 23.86f), 180f, 0.025f, new Color(0.9f, 0.75f, 0.4f));

                // --- Chambres 301 à 304 (abandonnées) ---
                HauntedBedroom(deco, furniture, powered, -8f, -1.5f, 0f, 8f, "301");
                HauntedBedroom(deco, furniture, powered, -8f, -1.5f, 8f, 16f, "302");
                HauntedBedroom(deco, furniture, powered, 1.5f, 8f, 0f, 8f, "303");
                HauntedBedroom(deco, furniture, powered, 1.5f, 8f, 8f, 16f, "304");
                AnyDoor(doors, new Vector3(-1.5f, 0f, 4f - Door / 2f + 0.02f), 0f, -95f, "la chambre 301", false);
                AnyDoor(doors, new Vector3(-1.5f, 0f, 12f - Door / 2f + 0.02f), 0f, -95f, "la chambre 302", false);
                AnyDoor(doors, new Vector3(1.5f, 0f, 4f - Door / 2f + 0.02f), 0f, 95f, "la chambre 303", false);
                AnyDoor(doors, new Vector3(1.5f, 0f, 12f - Door / 2f + 0.02f), 0f, 95f, "la chambre 304", false);

                // --- Lingerie (prison de la Femme de Ménage) ---
                LaundryDoorPanel(doors, new Vector3(-1.5f, 0f, 20f - Door / 2f + 0.02f));
                Box("Étagères à linge", furniture, new Vector3(-7.6f, 1.1f, 20f), new Vector3(0.6f, 2.2f, 6f), _wood);
                for (float y = 0.5f; y < 2.1f; y += 0.6f)
                    for (float z = 17.6f; z < 22.6f; z += 0.6f)
                        Box("Linge plié", deco, new Vector3(-7.3f, y, z), new Vector3(0.4f, 0.22f, 0.45f), _linen, false);
                Box("Bac à linge", furniture, new Vector3(-3.5f, 0.4f, 23f), new Vector3(1.2f, 0.8f, 0.8f), _linen);
                Container(furniture, ContainerKind.Coffre, new Vector3(-3f, 0f, 16.5f), 0f);
                HauntedLamp("Lampe de la lingerie", powered, new Vector3(-4.75f, H - 0.75f, 20f), 5f, 9f);
                AccentFill(powered, new Vector3(-4.75f, 0f, 20f), 7f, new Color(0.88f, 0.94f, 1f));
                Label3D(deco, "LINGERIE", new Vector3(-1.38f, 2.55f, 20f), 90f, 0.016f, Color.black);
                Box("Plaque", deco, new Vector3(-1.39f, 2.55f, 20f), new Vector3(0.02f, 0.2f, 0.6f), _gold, false);

                // --- Salle de service : là où travaille la Femme de Ménage (la clé de la lingerie y est) ---
                AnyDoor(doors, new Vector3(13f - Door / 2f + 0.02f, 0f, 24f), 90f, 95f, "la salle de service", false);
                Box("Grande table", furniture, new Vector3(12.5f, 0.45f, 14f), new Vector3(3f, 0.9f, 1.5f), _wood);
                for (int i = 0; i < 5; i++)
                    Box("Draps pliés", deco, new Vector3(11.5f + i * 0.5f, 0.95f, 14f), new Vector3(0.4f, 0.12f + i * 0.02f, 0.5f), _linen, false);
                foreach (var z in new[] { 7f, 20f })
                    Box("Chariot à linge", furniture, new Vector3(10f, 0.4f, z), new Vector3(1.1f, 0.8f, 0.7f), _linen);
                Box("Planche à repasser", furniture, new Vector3(15.5f, 0.85f, 7f), new Vector3(1.4f, 0.05f, 0.4f), _linen);
                foreach (var z in new[] { 11f, 17f })
                    Box("Poubelle", furniture, new Vector3(8.6f, 0.4f, z), new Vector3(0.5f, 0.4f, 0.5f), _metal, true, null, PrimitiveType.Cylinder);
                Wardrobe(furniture, "le placard de service", new Vector3(14f, 0f, 4.4f), 0f);
                Container(furniture, ContainerKind.Malle, new Vector3(17.4f, 0f, 14f), -90f);
                Container(furniture, ContainerKind.Coffre, new Vector3(9f, 0f, 23.4f), 180f);
                HauntedLamp("Lampe de service", powered, new Vector3(13f, H - 0.75f, 10f), 5f, 10f);
                HauntedLamp("Lampe de service", powered, new Vector3(13f, H - 0.75f, 19f), 5f, 10f);
                foreach (var z in new[] { 9f, 19f })
                    AccentFill(powered, new Vector3(13f, 0f, z), 8f, new Color(0.55f, 0.9f, 0.85f));
                Label3D(deco, "SERVICE", new Vector3(13f, 2.7f, 24.14f), 0f, 0.02f, new Color(0.9f, 0.75f, 0.4f));

                // --- Grand salon : la Pianiste Mystérieuse, meubles sous des draps, lustre tombé ---
                ColliderBox("Piano (collision)", furniture, new Vector3(0f, 0.55f, 39.5f), new Vector3(2.2f, 1.1f, 1.6f));
                Box("Caisse du piano", deco, new Vector3(0f, 0.92f, 39.5f), new Vector3(2.2f, 0.35f, 1.6f), _black, false);
                Box("Couvercle", deco, new Vector3(0f, 1.5f, 39.95f), new Vector3(2.1f, 0.03f, 1.4f), _black, false, new Vector3(-35f, 0f, 0f));
                Box("Clavier", deco, new Vector3(0f, 0.95f, 38.62f), new Vector3(2f, 0.06f, 0.25f), _linen, false);
                Box("Banc du piano", deco, new Vector3(0f, 0.25f, 37.9f), new Vector3(1.2f, 0.5f, 0.4f), _black, false);
                foreach (var x in new[] { -0.85f, 0.85f })
                    Candle(candles, new Vector3(x, 1.6f, 39.95f));
                foreach (var x in new[] { -8f, 8f })
                foreach (var z in new[] { 29f, 36f })
                    CoveredFurniture(furniture, new Vector3(x, 0f, z));
                Box("Lustre tombé", deco, new Vector3(4f, 0.06f, 32f), new Vector3(1.4f, 0.06f, 1.4f), _gold, false, new Vector3(0f, 0f, 12f), PrimitiveType.Cylinder);
                for (int i = 0; i < 8; i++)
                    Box("Éclat de verre", deco, new Vector3(4f + Mathf.Cos(i) * 1.3f, 0.02f, 32f + Mathf.Sin(i * 1.7f) * 1.1f), new Vector3(0.12f, 0.01f, 0.08f), _window, false, new Vector3(0f, i * 40f, 0f));
                Container(furniture, ContainerKind.Coffre, new Vector3(-15.4f, 0f, 41f), 90f, true);
                Container(furniture, ContainerKind.Malle, new Vector3(15.4f, 0f, 41f), -90f, true);
                Container(furniture, ContainerKind.CoffreFort, new Vector3(-6f, 0f, 41.6f), 180f, true);
                foreach (var x in new[] { -6f, 6f })
                foreach (var z in new[] { 28f, 36f })
                    Lustre(powered, new Vector3(x, H - 0.55f, z), 2.2f, 10f);
                // Le grand salon : une lueur rouge sombre de chaque côté, on devine les meubles sous les draps.
                foreach (var x in new[] { -8f, 8f })
                    AccentFill(powered, new Vector3(x, 0f, 32f), 12f, new Color(1f, 0.5f, 0.42f), 9f);
                Painting(deco, new Vector3(0f, 2.1f, 41.87f), 180f, 2.2f, 1.4f);

                // --- Statues de chevalier : 3 cachettes (fixes) ---
                StatueHidingSpot(furniture, new Vector3(-14.6f, 0f, 28f), 90f);
                StatueHidingSpot(furniture, new Vector3(14.6f, 0f, 38f), -90f);
                StatueHidingSpot(furniture, new Vector3(17.3f, 0f, 18f), -90f);

                // --- Toiles d'araignées et poussière partout ---
                _meshCount = 0;
                // (x, z) du coin, direction vers l'intérieur de la pièce, taille.
                var webSpots = new[]
                {
                    new Vector4(-5f, -10f, 45f, 0.9f), new Vector4(5f, -10f, -45f, 0.6f),
                    new Vector4(-8f, 0f, 45f, 1.1f), new Vector4(-1.5f, 8f, -135f, 0.7f), new Vector4(-8f, 16f, 135f, 1f),
                    new Vector4(8f, 0f, -45f, 0.8f), new Vector4(1.5f, 16f, 135f, 0.9f), new Vector4(8f, 16f, -135f, 1.2f),
                    new Vector4(-8f, 24f, 135f, 1.3f), new Vector4(-8f, 16.2f, 45f, 0.8f),
                    new Vector4(18f, 4f, -45f, 1.1f), new Vector4(18f, 24f, -135f, 0.9f), new Vector4(8f, 4f, 45f, 0.7f),
                    new Vector4(-16f, 24f, 45f, 1.4f), new Vector4(16f, 24f, -45f, 1.2f), new Vector4(-16f, 42f, 135f, 1.5f), new Vector4(16f, 42f, -135f, 1.3f),
                };
                _webCount = 0;
                foreach (var w in webSpots) Cobweb(deco, new Vector3(w.x, H - 0.02f, w.y), w.z, w.w);
                // Toiles le long du couloir, entre le mur et le plafond.
                foreach (var z in new[] { 1.5f, 8.5f, 15.5f, 22.5f })
                {
                    PackCobwebFree(deco, new Vector3(-1.22f, H - 0.18f, z), new Vector3(45f, 90f, 0f), 0.9f, _webCount++);
                    PackCobwebFree(deco, new Vector3(1.22f, H - 0.18f, z + 3f), new Vector3(45f, -90f, 0f), 0.8f, _webCount++);
                }
                // Sur le piano, les meubles couverts, le lustre tombé et les cadres de porte.
                PackCobwebFree(deco, new Vector3(0.95f, 1.35f, 40.2f), new Vector3(0f, 90f, 0f), 0.7f, 3);
                PackCobwebFree(deco, new Vector3(-0.95f, 1.2f, 39.2f), new Vector3(0f, -70f, 0f), 0.5f, 8);
                foreach (var x in new[] { -8f, 8f })
                    PackCobwebFree(deco, new Vector3(x + 1.1f, 0.6f, 36f), new Vector3(0f, 90f, 0f), 0.6f, 11);
                PackCobwebFree(deco, new Vector3(4f, 0.35f, 32f), new Vector3(0f, 30f, 0f), 0.8f, 5);
                foreach (var z in new[] { 4f, 12f })
                {
                    PackCobwebFree(deco, new Vector3(-1.5f, 2.45f, z + 0.7f), new Vector3(0f, 90f, 0f), 0.45f, 13);
                    PackCobwebFree(deco, new Vector3(1.5f, 2.45f, z - 0.7f), new Vector3(0f, -90f, 0f), 0.45f, 1);
                }

                // Appliques du pack dans le couloir et le grand salon (elles grésillent avec le reste).
                foreach (var z in new[] { 7f, 15f })
                {
                    PackSconce(powered, new Vector3(-1.4f, 1.9f, z), 90f, 3, 0.5f, 3.5f);
                    PackSconce(powered, new Vector3(1.4f, 1.9f, z + 1f), -90f, 3, 0.5f, 3.5f);
                }
                foreach (var z in new[] { 30.5f, 35.5f })
                {
                    PackSconce(powered, new Vector3(-15.9f, 2f, z), 90f, 3, 0.6f, 4f);
                    PackSconce(powered, new Vector3(15.9f, 2f, z), -90f, 3, 0.6f, 4f);
                }
                // (Plus de particules de poussière : elles s'affichaient en petits carrés jaunes, pas jolis.)

                DressArrivalAndCorridor(deco, furniture);
                DressServiceAndLaundry(deco, furniture);
                DressSalon(deco, furniture);
                BonusRooms(deco, furniture, powered, walls, doors);
                BuildEastWing(root, ceilings, walls, deco, furniture, powered, doors);
                BuildAttic(root, ceilings, walls, deco, furniture, powered);

                BuildLayout3(level1, ceilings, doors, powered);
            }

            /// <summary>
            /// Agrandissement : l'aile est, derrière une porte du grand salon. Un couloir (x 16..19,5, z 24..42)
            /// et deux chambres hantées, la 307 (rose) et la 308 (vert tilleul) ; au bout du couloir, une porte vers le grenier.
            /// </summary>
            static void BuildEastWing(Transform root, Transform ceilings, Transform walls, Transform deco, Transform furniture, Transform powered, Transform doors)
            {
                Box("Sol de l'aile est", root, new Vector3(21.6f, -0.1f, 33.1f), new Vector3(11.4f, 0.2f, 18.4f), _fadedCarpet);
                Box("Plafond de l'aile est", ceilings, new Vector3(21.6f, H + 0.1f, 33.1f), new Vector3(11.4f, 0.2f, 18.4f), _ceiling);
                _wallMat = _fadedWall;
                _wallHeight = H;
                WallX(walls, 24f, 18f, 27f);
                WallZ(walls, 19.5f, 24f, 42f, new Vector2(28.5f, Door), new Vector2(37.5f, Door));
                WallZ(walls, 27f, 24f, 42f);
                WallX(walls, 33f, 19.5f, 27f);
                WallX(walls, 42f, 16f, 19.5f, new Vector2(17.75f, Door)); // bout du couloir → grenier
                WallX(walls, 42f, 19.5f, 27f);
                Label3D(deco, "AILE EST", new Vector3(15.86f, 2.65f, 26f), -90f, 0.02f, new Color(0.9f, 0.75f, 0.4f));

                // Le couloir : tapis usé, tableaux de travers, lampes qui grésillent.
                Box("Tapis du couloir", deco, new Vector3(17.75f, 0.012f, 33f), new Vector3(2f, 0.02f, 17.5f), _redCarpet, false);
                foreach (var z in new[] { 31f, 40f })
                    Painting(deco, new Vector3(16.13f, 1.9f, z), 90f, 0.9f, 0.7f);
                foreach (var z in new[] { 28f, 37f })
                    HauntedLamp("Lampe de l'aile est", powered, new Vector3(17.75f, H - 0.75f, z), 4f, 8f);
                PointLight(powered, "Lueur du couloir", new Vector3(17.75f, 1.2f, 33f), new Color(1f, 0.72f, 0.45f), 2.6f, 6f, false);
                Label3D(deco, "GRENIER", new Vector3(17.75f, 2.7f, 41.86f), 180f, 0.016f, new Color(0.9f, 0.75f, 0.4f));

                // Les deux chambres et leurs portes.
                HauntedBedroom(deco, furniture, powered, 19.5f, 27f, 24f, 33f, "307", 19.5f);
                HauntedBedroom(deco, furniture, powered, 19.5f, 27f, 33f, 42f, "308", 19.5f);
                AnyDoor(doors, new Vector3(19.5f, 0f, 28.5f - Door / 2f + 0.02f), 0f, 95f, "la chambre 307", false);
                AnyDoor(doors, new Vector3(19.5f, 0f, 37.5f - Door / 2f + 0.02f), 0f, 95f, "la chambre 308", false);
                Cobweb(deco, new Vector3(16f, H - 0.02f, 42f), 135f, 1f);
                Cobweb(deco, new Vector3(27f, H - 0.02f, 24f), -45f, 1.1f);
            }

            /// <summary>
            /// Agrandissement : le grenier, au nord du grand salon (x -12..19,5, z 42..54). Charpente apparente en pente,
            /// malles et meubles sous des draps, rocking-chair, mannequin de couturière, poupées, miroir voilé,
            /// œil-de-bœuf, une vieille armoire (cachette). On y entre par le grand salon ou par le bout de l'aile est :
            /// une boucle pour semer ce qui vous suit.
            /// </summary>
            static void BuildAttic(Transform root, Transform ceilings, Transform walls, Transform deco, Transform furniture, Transform powered)
            {
                const float x0 = -12f, x1 = 19.5f, z0 = 42f, z1 = 54f;
                float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
                var planks = GetMaterial("PlancherGrenier", new Color(0.36f, 0.27f, 0.19f), 0.15f);
                var beam = GetMaterial("CharpenteGrenier", new Color(0.22f, 0.15f, 0.1f), 0.1f);
                // Plancher en 4 morceaux : Unity limite le nombre de lumières par objet, une seule grande dalle resterait noire.
                for (int i = 0; i < 4; i++)
                {
                    float a = x0 + (x1 - x0) * i / 4f, b = x0 + (x1 - x0) * (i + 1) / 4f;
                    Box("Plancher du grenier", root, new Vector3((a + b) / 2f, -0.1f, cz), new Vector3(b - a + 0.2f, 0.2f, z1 - z0 + 0.4f), planks);
                }
                Box("Plafond du grenier", ceilings, new Vector3(cx, H + 0.1f, cz), new Vector3(x1 - x0 + 0.4f, 0.2f, z1 - z0 + 0.4f), beam);
                _wallMat = _fadedWall;
                _wallHeight = H;
                WallZ(walls, x0, z0, z1);
                WallZ(walls, x1, z0, z1);
                WallX(walls, z1, x0, x1);
                // Côté sud : le mur nord du salon (porte en x -11) et le bout du couloir de l'aile est (porte en x 17,75).
                Label3D(deco, "GRENIER", new Vector3(-11f, 2.65f, 41.86f), 180f, 0.02f, new Color(0.9f, 0.75f, 0.4f));

                // Charpente : deux pans de toit en pente (sans collision), faîtage et fermes.
                // Bas des pans à 2,4 m contre les murs (au-dessus des portes et des têtes), haut caché dans le plafond.
                foreach (var (z, tilt) in new[] { (z0 + 1.36f, 25f), (z1 - 1.36f, -25f) })
                    Box("Pan de toit", deco, new Vector3(cx, 3.03f, z), new Vector3(x1 - x0, 0.1f, 3f), beam, false, new Vector3(tilt, 0f, 0f));
                Box("Faîtage", deco, new Vector3(cx, H - 0.05f, cz), new Vector3(x1 - x0, 0.2f, 0.2f), beam, false);
                for (float x = x0 + 2f; x < x1; x += 4f)
                {
                    Box("Ferme", deco, new Vector3(x, H - 0.9f, cz), new Vector3(0.18f, 0.18f, z1 - z0), beam, false);
                    Box("Poinçon", deco, new Vector3(x, H - 0.5f, cz), new Vector3(0.15f, 0.8f, 0.15f), beam, false);
                }
                Window(deco, new Vector3(cx, 2f, z1), 180f, 1.1f, 1.1f, true); // œil-de-bœuf

                // Malles, meubles sous des draps, cartons.
                Container(furniture, ContainerKind.Malle, new Vector3(-9f, 0f, 52.9f), 180f);
                Container(furniture, ContainerKind.Coffre, new Vector3(5f, 0f, 53f), 180f);
                Container(furniture, ContainerKind.Valise, new Vector3(18.6f, 0f, 46f), -90f);
                Container(furniture, ContainerKind.Malle, new Vector3(9f, 0f, 43f), 0f);
                CoveredFurniture(furniture, new Vector3(-4f, 0f, 47.5f));
                CoveredFurniture(furniture, new Vector3(11f, 0f, 50f));
                for (int i = 0; i < 4; i++)
                    Box("Carton", furniture, new Vector3(15.8f + (i % 2) * 0.5f, 0.2f + (i / 2) * 0.4f, 53.3f), new Vector3(0.45f, 0.4f, 0.45f), _wood);

                // Rocking-chair, mannequin de couturière, poupées, miroir voilé.
                var rock = Pivot(furniture, "Rocking-chair", new Vector3(1f, 0f, 50f), 160f);
                Box("Assise", rock, new Vector3(0f, 0.45f, 0f), new Vector3(0.5f, 0.06f, 0.5f), _wood);
                Box("Dossier", rock, new Vector3(0f, 0.85f, -0.24f), new Vector3(0.5f, 0.75f, 0.05f), _wood, false, new Vector3(-12f, 0f, 0f));
                foreach (var x in new[] { -0.24f, 0.24f })
                    Box("Patin", rock, new Vector3(x, 0.06f, 0f), new Vector3(0.04f, 0.06f, 0.8f), _wood, false, new Vector3(-6f, 0f, 0f));
                var dummy = Pivot(furniture, "Mannequin de couturière", new Vector3(-6.5f, 0f, 52.5f), 200f);
                Box("Pied", dummy, new Vector3(0f, 0.45f, 0f), new Vector3(0.05f, 0.45f, 0.05f), _wood, true, null, PrimitiveType.Cylinder);
                Box("Buste", dummy, new Vector3(0f, 1.25f, 0f), new Vector3(0.38f, 0.42f, 0.26f), _linen, false, null, PrimitiveType.Capsule);
                for (int i = 0; i < 3; i++)
                {
                    var doll = new Vector3(4.4f + i * 0.35f, 0.62f, 53.1f);
                    Box("Poupée", deco, doll, new Vector3(0.14f, 0.2f, 0.1f), _linen, false, null, PrimitiveType.Capsule);
                    Box("Tête de poupée", deco, doll + new Vector3(0f, 0.16f, 0f), Vector3.one * 0.1f, _paleSkin, false, null, PrimitiveType.Sphere);
                }
                Box("Miroir voilé", furniture, new Vector3(-11.8f, 1.1f, 44.5f), new Vector3(0.1f, 2.2f, 1f), _wood);
                Box("Drap sur le miroir", deco, new Vector3(-11.7f, 1.1f, 44.5f), new Vector3(0.05f, 2f, 1.1f), _linen, false);

                // Cachette : la vieille armoire.
                Wardrobe(furniture, "la vieille armoire du grenier", new Vector3(-11.6f, 0f, 49.5f), 90f);

                // Lumière : des ampoules nues qui grésillent le long du faîtage, une lueur violette poussiéreuse.
                foreach (var x in new[] { -8f, -1.5f, 5f, 11.5f, 17f })
                {
                    HauntedLamp("Ampoule du grenier", powered, new Vector3(x, H - 1.1f, cz), 7f, 9f);
                    AccentFill(powered, new Vector3(x, 0f, cz), 9f, new Color(0.75f, 0.62f, 1f), 11f);
                }
                Cobweb(deco, new Vector3(x0, H - 0.02f, z1), 135f, 1.4f);
                Cobweb(deco, new Vector3(x1, H - 0.02f, z1), -135f, 1.3f);
                Cobweb(deco, new Vector3(x1, H - 0.02f, z0), -45f, 1f);
            }

            /// <summary>
            /// Deux chambres bonus, condamnées par des planches tant que l'équipe n'a pas acheté « Plan agrandi » :
            /// la 305 (derrière la 304) et la 306 (derrière la 302). Leurs coffres sont toujours garnis d'objets à revendre.
            /// </summary>
            static void BonusRooms(Transform deco, Transform furniture, Transform powered, Transform walls, Transform doors)
            {
                // 306 : nouvelle pièce à l'ouest de la 302 (x -16..-8, z 8..16).
                _wallMat = _fadedWall;
                _wallHeight = H;
                WallX(walls, 8f, -16f, -8f);
                WallX(walls, 16f, -16f, -8f);
                WallZ(walls, -16f, 8f, 16f);
                _wallMat = _wallpaper;

                SealedPassage(doors, new Vector3(-8f, 0f, 9f), 90f);
                SealedPassage(doors, new Vector3(4.75f, 0f, 16f), 0f);

                BonusRoomContents(deco, furniture, powered, -16f, -8f, 8f, 16f, "306");
                BonusRoomContents(deco, furniture, powered, 1.5f, 8f, 16f, 24f, "305");
            }

            /// <summary>Planches clouées en travers d'une ouverture de porte (« facing » = sens du mur).</summary>
            static void SealedPassage(Transform parent, Vector3 center, float facing)
            {
                var root = Pivot(parent, "Passage condamné", center, facing);
                var planks = new GameObject("Planches").transform;
                planks.SetParent(root, false);
                var oldWood = GetMaterial("PlancheVieille", new Color(0.32f, 0.22f, 0.14f), 0.15f);
                float[] heights = { 0.35f, 0.9f, 1.45f, 2.0f };
                for (int i = 0; i < heights.Length; i++)
                    Box("Planche", planks, new Vector3(0f, heights[i], 0f), new Vector3(Door + 0.3f, 0.22f, 0.05f), oldWood, false, new Vector3(0f, 0f, (i % 2 == 0 ? 8f : -6f)));
                Box("Planche en travers", planks, new Vector3(0f, 1.2f, -0.04f), new Vector3(2.4f, 0.2f, 0.05f), oldWood, false, new Vector3(0f, 0f, 52f));
                Box("Panneau", planks, new Vector3(0f, 1.7f, -0.08f), new Vector3(0.9f, 0.3f, 0.02f), _linen, false);
                Label3D(planks, "CONDAMNÉ", new Vector3(0f, 1.7f, -0.1f), 180f, 0.012f, new Color(0.6f, 0.05f, 0.03f));
                Label3D(planks, "CONDAMNÉ", new Vector3(0f, 1.7f, 0.1f), 0f, 0.012f, new Color(0.6f, 0.05f, 0.03f));
                SetStaticRecursively(planks, false);
                var blocker = root.gameObject.AddComponent<BoxCollider>();
                blocker.center = new Vector3(0f, 1.2f, 0f);
                blocker.size = new Vector3(Door, 2.4f, 0.3f);
                var sealedDoor = root.gameObject.AddComponent<SealedDoorway>();
                sealedDoor.planks = planks.gameObject;
                sealedDoor.blocker = blocker;
            }

            /// <summary>Chambre restée fermée depuis 1957 : lit sous un drap, malles et coffres, une lampe.</summary>
            static void BonusRoomContents(Transform deco, Transform furniture, Transform powered, float x0, float x1, float z0, float z1, string number)
            {
                float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
                AccentFill(powered, new Vector3(cx, 0f, cz), 7f, RoomColor(number));
                Box("Lit", furniture, new Vector3(cx, 0.3f, z1 - 1.5f), new Vector3(2f, 0.6f, 2.2f), _wood);
                Box("Drap", deco, new Vector3(cx, 0.66f, z1 - 1.5f), new Vector3(2.15f, 0.12f, 2.35f), _linen, false);
                Container(furniture, ContainerKind.Malle, new Vector3(x0 + 0.6f, 0f, cz), 90f);
                Container(furniture, ContainerKind.Coffre, new Vector3(x1 - 0.6f, 0f, cz + 1f), -90f);
                Container(furniture, ContainerKind.CoffreFort, new Vector3(cx + 1.6f, 0f, z1 - 0.5f), 180f);
                Container(furniture, ContainerKind.Valise, new Vector3(cx - 1.4f, 0f, z0 + 1.6f), 0f);
                // Ces coffres ne contiennent que du butin, et seulement avec « Plan agrandi ».
                for (int i = Containers.Count - 4; i < Containers.Count; i++) Containers[i].bonusRoom = true;
                for (int i = 0; i < 4; i++)
                    Box("Carton", furniture, new Vector3(x1 - 0.5f, 0.2f + (i / 2) * 0.4f, z0 + 0.6f + (i % 2) * 0.5f), new Vector3(0.45f, 0.4f, 0.45f), _wood);
                Label3D(deco, number, new Vector3(cx, 2.6f, z0 + 0.12f), 0f, 0.016f, new Color(0.15f, 0.08f, 0.04f));
                HauntedLamp("Lampe de la " + number, powered, new Vector3(cx, H - 0.75f, cz), 4f, 9f);
                Cobweb(deco, new Vector3(x0, H - 0.02f, z1), 135f, 1.1f);
                Cobweb(deco, new Vector3(x1, H - 0.02f, z1), -135f, 0.9f);
            }
            /// <summary>
            /// Lueur d'ambiance colorée d'une pièce : elle éclaire (on distingue les meubles en entrant) et sert de repère
            /// (« la chambre verte », « la bleue »...). Dans le groupe « courant » : elle grésille et s'éteint avec le reste.
            /// </summary>
            static void AccentFill(Transform powered, Vector3 center, float range, Color color, float intensity = 6f)
            {
                PointLight(powered, "Lueur de la pièce", new Vector3(center.x, 1.3f, center.z), color, intensity, range, false);
            }

            /// <summary>La couleur de repère de chaque pièce du 3e étage.</summary>
            static Color RoomColor(string number) => number switch
            {
                "301" => new Color(0.55f, 1f, 0.6f),
                "302" => new Color(0.55f, 0.72f, 1f),
                "303" => new Color(0.85f, 0.55f, 1f),
                "304" => new Color(1f, 0.75f, 0.35f),
                "305" => new Color(1f, 0.45f, 0.4f),
                "306" => new Color(0.45f, 0.95f, 1f),
                "307" => new Color(1f, 0.55f, 0.8f),
                "308" => new Color(0.75f, 1f, 0.4f),
                _ => new Color(1f, 0.8f, 0.6f),
            };

            /// <summary>
            /// Chambre hantée. « corridorX » : x du mur côté couloir (où vont la plaque et le numéro) ; par défaut ±1,5,
            /// le couloir principal.
            /// </summary>
            static void HauntedBedroom(Transform deco, Transform furniture, Transform powered, float x0, float x1, float z0, float z1, string number, float? corridorX = null)
            {
                AccentFill(powered, new Vector3((x0 + x1) / 2f, 0f, (z0 + z1) / 2f), 7f, RoomColor(number));
                bool left = x0 < 0f;
                float outerX = left ? x0 + 1.3f : x1 - 1.3f;
                float cz = (z0 + z1) / 2f;
                // Lit recouvert d'un drap sale, contre le mur extérieur.
                Box("Lit", furniture, new Vector3(outerX, 0.3f, cz - 1f), new Vector3(1.8f, 0.6f, 2.2f), _wood);
                Box("Drap", deco, new Vector3(outerX, 0.66f, cz - 1f), new Vector3(1.95f, 0.12f, 2.35f), _linen, false, new Vector3(0f, 0f, left ? -3f : 3f));
                // Chaise renversée, cadre de travers.
                Box("Chaise renversée", furniture, new Vector3((x0 + x1) / 2f, 0.22f, z1 - 1.6f), new Vector3(0.45f, 0.45f, 0.45f), _velvet, true, new Vector3(80f, 25f, 0f));
                Painting(deco, new Vector3(left ? x0 + 0.13f : x1 - 0.13f, 1.8f, cz + 1.5f), left ? 90f : -90f, 0.9f, 0.7f);
                // Armoire (cachette) et coffre.
                Wardrobe(furniture, "l'armoire de la " + number, new Vector3(left ? x0 + 0.4f : x1 - 0.4f, 0f, z1 - 1.3f), left ? 90f : -90f);
                Container(furniture, number == "302" || number == "303" ? ContainerKind.Malle : ContainerKind.Coffre,
                    new Vector3((x0 + x1) / 2f + (left ? 0.8f : -0.8f), 0f, z0 + 0.45f), 0f);
                // Plaque sur la face du mur côté couloir : vers +x si le couloir est à l'est de la chambre, sinon vers -x.
                float wall = corridorX ?? (left ? -1.5f : 1.5f);
                float side = wall >= x1 - 0.01f ? 1f : -1f;
                Label3D(deco, number, new Vector3(wall + side * 0.12f, 2.25f, cz - 2.85f), side > 0f ? 90f : -90f, 0.016f, Color.black);
                Box("Plaque", deco, new Vector3(wall + side * 0.11f, 2.25f, cz - 2.85f), new Vector3(0.02f, 0.2f, 0.45f), _gold, false);
                HauntedLamp("Lampe de la " + number, powered, new Vector3((x0 + x1) / 2f, H - 0.75f, cz), 5f, 9f);
                // Table de chevet et sa lampe (pack), à côté du lit.
                float nightX = left ? x0 + 0.35f : x1 - 0.35f;
                Box("Table de chevet", furniture, new Vector3(nightX, 0.28f, cz + 0.5f), new Vector3(0.5f, 0.56f, 0.45f), _wood);
                PackTableLamp(powered, new Vector3(nightX, 0.56f, cz + 0.5f), left ? 90f : -90f, number[2], 3, 1.6f, 4f);
                DressHauntedBedroom(deco, furniture, x0, x1, z0, z1, left, outerX, cz);
            }

            static void CoveredFurniture(Transform parent, Vector3 position)
            {
                DrapedShape(parent, position, new Vector3(2f, 0.9f, 1f), 0f);
            }

            /// <summary>
            /// Toile d'araignée tendue en travers d'un coin du plafond : un triangle accroché aux deux murs
            /// et au plafond, avec une vraie texture de toile transparente.
            /// « yaw » = direction vers l'intérieur de la pièce (le coin est derrière).
            /// </summary>
            static void Cobweb(Transform parent, Vector3 corner, float yaw, float size)
            {
                // Toile du pack « Cobwebs » (sinon, la toile faite par code ci-dessous).
                if (PackCobweb(parent, corner, yaw, size * 1.5f, _webCount++)) return;
                var root = Pivot(parent, "Toile d'araignée", corner, yaw);
                float c = Mathf.Cos(45f * Mathf.Deg2Rad);
                const float inset = 0.12f; // les murs font 0,2 d'épaisseur : on se décolle de leur surface
                var wallA = new Vector3(-c, 0f, c) * size + new Vector3(0f, 0f, inset * 1.42f);
                var wallB = new Vector3(c, 0f, c) * size + new Vector3(0f, 0f, inset * 1.42f);
                var down = new Vector3(0f, -size * 0.85f, inset * 1.42f + 0.02f);
                var mesh = new Mesh { name = "Toile" };
                mesh.vertices = new[] { wallA, wallB, down };
                mesh.uv = new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f) };
                mesh.triangles = new[] { 0, 1, 2 };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var go = new GameObject("Toile");
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mesh);
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _web;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                // Un fil qui pend du milieu de la toile.
                Limb(root, "Fil qui pend", (wallA + wallB + down) / 3f, (wallA + wallB + down) / 3f + Vector3.down * (0.35f + size * 0.3f), 0.004f, _web);
            }

            static int _meshCount, _webCount;

            /// <summary>Les maillages créés par code doivent être enregistrés comme assets pour rester dans la scène.</summary>
            static Mesh SaveMesh(Mesh mesh)
            {
                const string folder = Root + "/Meshes";
                if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder(Root, "Meshes");
                string path = folder + "/Toile_" + (_meshCount++) + ".asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            /// <summary>
            /// Suspension du pack de lumières, accrochée au plafond, toujours le même modèle à abat-jour
            /// dans tout l'étage (« position » : seuls x et z comptent). Lumière un peu jaunie.
            /// </summary>
            static void HauntedLamp(string name, Transform parent, Vector3 position, float intensity, float range, bool shadows = false)
            {
                var light = PackPendant(parent, name, position, H, 0, 3, intensity, range, shadows, out _);
                light.color = new Color(1f, 0.7f, 0.4f);
                if (shadows) light.shadowStrength = 0.8f;
            }

            /// <summary>Particules de poussière qui flottent lentement dans la lumière.</summary>
            static void Dust(Transform parent, Vector3 center, Vector3 size, float rate)
            {
                if (_dust == null) return;
                var go = new GameObject("Poussière");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = center;
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.startLifetime = 10f;
                main.startSpeed = 0.03f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.03f);
                main.maxParticles = 300;
                main.prewarm = true;
                main.loop = true;
                var emission = ps.emission;
                emission.rateOverTime = rate;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = size;
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.05f;
                noise.frequency = 0.3f;
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = _dust;
            }

            /// <summary>Disjoncteur mural : coffret, gros levier qui retombe à chaque coupure, voyant.</summary>
            static void BreakerPanel(Transform parent, Vector3 position, float facing)
            {
                var root = Pivot(parent, "Disjoncteur", position, facing);
                var box = Box("Coffret du disjoncteur", root, new Vector3(0f, 1.35f, 0f), new Vector3(0.7f, 1f, 0.25f), _metal);
                var breaker = box.AddComponent<BreakerLever>();
                Box("Panneau danger", root, new Vector3(0f, 1.95f, 0.13f), new Vector3(0.35f, 0.12f, 0.01f), _lever, false);
                var handle = Pivot(root, "Levier", new Vector3(0.18f, 1.3f, 0.14f), 0f);
                Box("Tige", handle, new Vector3(0f, 0.18f, 0.02f), new Vector3(0.04f, 0.36f, 0.04f), _black, false);
                Box("Poignée", handle, new Vector3(0f, 0.38f, 0.02f), new Vector3(0.16f, 0.06f, 0.06f), _lever, false);
                SetStaticRecursively(handle, false);
                var lamp = Box("Voyant", root, new Vector3(-0.2f, 1.5f, 0.15f), Vector3.one * 0.07f, _glow, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                var light = PointLight(root, "Lumière du disjoncteur", new Vector3(0f, 1.6f, 0.5f), Color.green, 0.8f, 3f, false);
                light.gameObject.isStatic = false;
                Label3D(root, "DISJONCTEUR", new Vector3(0f, 2.1f, 0.14f), 0f, 0.012f, new Color(1f, 0.85f, 0.4f));
                var audio = root.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 2f, 20f);
                breaker.handle = handle;
                breaker.statusLamp = lamp.GetComponent<Renderer>();
                breaker.statusLight = light;
                breaker.audioSource = audio;
            }

            /// <summary>Porte de la lingerie (verrou rouge quand quelqu'un est enfermé).</summary>
            static void LaundryDoorPanel(Transform parent, Vector3 hinge)
            {
                const float width = Door - 0.04f, height = 2.3f;
                var pivot = Pivot(parent, "Porte - la lingerie", hinge, 0f);
                Box("Battant", pivot, new Vector3(0f, height / 2f, width / 2f), new Vector3(0.07f, height, width), _wood);
                Box("Panneau", pivot, new Vector3(0f, 1.2f, width / 2f), new Vector3(0.09f, 1.6f, width - 0.4f), _wainscot, false);
                foreach (var s in new[] { -1f, 1f })
                    Box("Poignée", pivot, new Vector3(s * 0.07f, 1.05f, width - 0.15f), new Vector3(0.05f, 0.05f, 0.12f), _gold, false);
                var lockLamp = Box("Verrou", pivot, new Vector3(0.07f, 1.25f, width - 0.15f), new Vector3(0.05f, 0.08f, 0.08f), _glow, false);
                SetStaticRecursively(pivot, false);
                var door = pivot.gameObject.AddComponent<LaundryDoor>();
                door.openEuler = new Vector3(0f, -95f, 0f);
                door.lockLamp = lockLamp.GetComponent<Renderer>();
                var audio = pivot.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 1.5f, 15f);
                door.audioSource = audio;
            }

            static void BuildLayout3(LevelLayout level1, Transform ceilings, Transform doors, Transform powered)
            {
                var go = new GameObject("LevelLayout - Level 3");
                var layout = go.AddComponent<LevelLayout>();
                layout.levelNumber = 3;
                layout.levelName = "le 3e étage hanté";
                layout.mapPiecesRequired = 6; // agrandi (aile est, grenier) : 6 bouts de carte
                layout.hasPowerCuts = true;
                layout.powerCutInterval = new Vector2(180f, 180f);
                layout.usesBreaker = true;
                layout.flickerLights = true;
                layout.poweredLights = powered;
                var t = go.transform;

                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f,
                    W(-1.5f, 0f, -7f), W(1.5f, 0f, -7f), W(-1.5f, 0f, -5f), W(1.5f, 0f, -5f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(3f, 0f, -7.5f), 0f);

                layout.lootPoints = Points(Group("Butin", t), 0f,
                    W(-6.7f, 0.75f, 3f), W(-3f, 0f, 6.5f), W(-6.7f, 0.75f, 11f), W(-3f, 0f, 14.5f),
                    W(6.7f, 0.75f, 3f), W(3f, 0f, 6.5f), W(6.7f, 0.75f, 11f), W(3f, 0f, 14.5f),
                    W(0.9f, 0f, 8f), W(-0.9f, 0f, 16f),
                    W(12f, 0.92f, 13.6f), W(13f, 0.92f, 14.4f), W(16f, 0f, 10f), W(11f, 0f, 21f),
                    W(-8f, 0.92f, 29f), W(8f, 0.92f, 29f), W(-8f, 0.92f, 36f), W(8f, 0.92f, 36f),
                    W(-12f, 0f, 33f), W(12f, 0f, 33f), W(-3f, 0f, 30f), W(3f, 0f, 27f), W(0.6f, 1.1f, 39.8f),
                    W(-4f, 0f, 22f),
                    // Aile est (couloir, 307, 308)
                    W(17.5f, 0f, 30f), W(17f, 0f, 39.5f), W(22f, 0f, 26f), W(24f, 0f, 31.5f), W(22f, 0f, 35f), W(24f, 0f, 40.5f),
                    // Grenier
                    W(-8f, 0f, 45f), W(-1f, 0f, 52.5f), W(6f, 0f, 47f), W(14f, 0f, 44f), W(16f, 0f, 51f), W(-4f, 0.95f, 47.5f));
                layout.pianoRoomLootPoints = Points(Group("Butin du salon", t), 0f,
                    W(-10f, 0f, 40.5f), W(10f, 0f, 40.5f), W(-2f, 0f, 40.8f));
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.patrolPoints = Points(Group("Patrouille", t), 0f,
                    W(0f, 0f, 2f), W(0f, 0f, 10f), W(0f, 0f, 18f), W(-4.75f, 0f, 4f), W(-4.75f, 0f, 12f), W(4.75f, 0f, 4f), W(4.75f, 0f, 12f),
                    W(13f, 0f, 9f), W(13f, 0f, 19f), W(-10f, 0f, 27f), W(10f, 0f, 27f), W(-10f, 0f, 34f), W(10f, 0f, 34f), W(0f, 0f, 32f),
                    W(17.75f, 0f, 27f), W(17.75f, 0f, 40f), W(23f, 0f, 28.5f), W(23f, 0f, 37.5f),
                    W(-8f, 0f, 48f), W(3f, 0f, 46f), W(14f, 0f, 48f));
                layout.pianoSeat = Point(t, "Siège du monstre", W(0f, 0f, 37.6f), 0f);
                layout.pianoRoom = new Bounds(W(0f, 1.6f, 33f), new Vector3(32f, 3.4f, 18f));

                // Statues qui se réveilleront au 4e bout de carte.
                layout.knightAwakenPieces = 4;
                var knights = Group("Statues (monstres)", t);
                layout.knightSpawnPoints = new[]
                {
                    Point(knights, "Statue 1", W(-14.6f, 0f, 33f), 90f), Point(knights, "Statue 2", W(-14.6f, 0f, 38f), 90f),
                    Point(knights, "Statue 3", W(14.6f, 0f, 28f), -90f), Point(knights, "Statue 4", W(14.6f, 0f, 33f), -90f),
                    Point(knights, "Statue 5", W(-1.05f, 0f, 22.4f), 90f), Point(knights, "Statue 6", W(1.05f, 0f, 22.4f), -90f),
                    Point(knights, "Statue 7", W(6f, 0f, 41.3f), 180f), // pas dans la salle de service : la Femme de Ménage y travaille
                };
                var plinths = KnightPlinths(powered.parent, layout.knightSpawnPoints); // avec le décor du niveau

                // Femme de Ménage.
                layout.maidSpawn = Point(t, "Apparition de la Femme de Ménage", W(13f, 0f, 14f), 0f);
                layout.maidRoomPoints = Points(Group("Chambres à nettoyer", t), 0f,
                    W(-4.75f, 0f, 4f), W(-4.75f, 0f, 12f), W(4.75f, 0f, 4f), W(4.75f, 0f, 12f));
                layout.maidRoomBounds = new[]
                {
                    new Bounds(W(-4.75f, 1.5f, 4f), new Vector3(6.5f, 4f, 8f)), new Bounds(W(-4.75f, 1.5f, 12f), new Vector3(6.5f, 4f, 8f)),
                    new Bounds(W(4.75f, 1.5f, 4f), new Vector3(6.5f, 4f, 8f)), new Bounds(W(4.75f, 1.5f, 12f), new Vector3(6.5f, 4f, 8f)),
                };
                layout.laundryBounds = new Bounds(W(-4.75f, 1.5f, 20f), new Vector3(6.5f, 4f, 8f));
                layout.laundryPrisonPoint = Point(t, "Prison (lingerie)", W(-5f, 0f, 22.5f), 90f);
                layout.laundryDropPoint = Point(t, "Dépôt du linge", W(-6.8f, 0f, 18f), -90f);
                layout.laundryDoorPoint = Point(t, "Devant la lingerie", W(0f, 0f, 20f), -90f);
                layout.laundryKeyPoints = Points(Group("Clé de la lingerie", t), 0f,
                    W(13f, 0.92f, 14.4f), W(16.5f, 0f, 21f), W(10f, 0.82f, 7f), W(15.5f, 0.9f, 7f));

                float oz = Origin.z;
                layout.rooms = new[]
                {
                    Room("Arrivée", -5f, 5f, -10f + oz, 0f + oz),
                    Room("Couloir", -1.5f, 1.5f, 0f + oz, 24f + oz),
                    Room("301", -8f, -1.5f, 0f + oz, 8f + oz),
                    Room("302", -8f, -1.5f, 8f + oz, 16f + oz),
                    Room("Lingerie", -8f, -1.5f, 16f + oz, 24f + oz),
                    Room("303", 1.5f, 8f, 0f + oz, 8f + oz),
                    Room("304", 1.5f, 8f, 8f + oz, 16f + oz),
                    Room("305", 1.5f, 8f, 16f + oz, 24f + oz),
                    Room("306", -16f, -8f, 8f + oz, 16f + oz),
                    Room("Salle de service", 8f, 18f, 4f + oz, 24f + oz),
                    Room("Grand salon", -16f, 16f, 24f + oz, 42f + oz),
                    Room("Aile est", 16f, 19.5f, 24f + oz, 42f + oz),
                    Room("307", 19.5f, 27f, 24f + oz, 33f + oz),
                    Room("308", 19.5f, 27f, 33f + oz, 42f + oz),
                    Room("Grenier", -12f, 19.5f, 42f + oz, 54f + oz),
                };
                layout.mapBounds = new Bounds(W(5.5f, 0f, 22f), new Vector3(44f, 10f, 65f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = doors.GetComponentsInChildren<HotelRoomDoor>();
                layout.spawnZone = new Bounds(W(0f, 1.5f, -5f), new Vector3(10f, 3.2f, 10f));
                layout.navMeshBounds = new Bounds(W(5.5f, 1.6f, 22f), new Vector3(45f, 5f, 66f));
                layout.navMeshIgnore = new[] { ceilings, doors, plinths };
            }
        }
    }
}
