using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Étage 5 — « Le Jardin d'hiver » (contenu de la future mise à jour, PAS encore dans le jeu).
    /// Menu « Hotel de Nuit > Étage 5 - Jardin d'hiver (mise à jour) » : construit une scène séparée
    /// (Assets/_HotelDeNuit/Etage5/Etage5_JardinDHiver.unity), non ajoutée au build, avec un joueur de test.
    ///
    /// Plan (validé sur le prototype 3D) :
    ///   Arrivée (ascenseur) → Galerie des Portraits (26 m, 14 tableaux dont les yeux suivent le joueur)
    ///   → La Serre (verrière 7 m, fontaine, arbres, massifs, mare, statue, nid de la Fleur-Gueule)
    ///   + Remise du jardinier d'un côté, Labyrinthe de haies de l'autre.
    /// Fin du niveau (prévue) : planter les 3 Graines de Lune dans la fontaine, puis fuir par la Galerie.
    /// </summary>
    public static partial class Etage5Builder
    {
        const string Root = "Assets/_HotelDeNuit/Etage5";
        const string ScenePath = Root + "/Etage5_JardinDHiver.unity";
        const float HC = 3.2f;  // hauteur sous plafond (arrivée, galerie, remise)
        const float HS = 7f;    // hauteur de la verrière
        /// <summary>Hauteur du toit vitré de la Serre au-dessus de x (plan) : 7 m au faîtage, 5,5 m sur les murs.</summary>
        static float RoofY(float x) => HS - 1.5f * Mathf.Min(Mathf.Abs(x), 14f) / 14f;
        const float DoorZ0 = 38.6f, DoorZ1 = 41.4f; // passages de la serre vers la remise (ouest) et le labyrinthe (est)
        const float HO = 5.5f;  // hauteur de l'orangerie
        const float HL = 4f;    // hauteur de la bibliothèque
        const float LibDoorZ0 = 65.8f, LibDoorZ1 = 68.6f; // porte entre l'orangerie et la bibliothèque

        static System.Random _rng;
        static float R() => (float)_rng.NextDouble();
        /// <summary>Le plan vient du prototype 3D (repère inversé) : on retourne l'axe X pour Unity.</summary>
        static Vector3 P(float x, float y, float z) => new(-x, y, z);
        static Vector3 P(Vector3 v) => new(-v.x, v.y, v.z);

        static Transform _root, _zone;
        static Mesh _quad, _sphere, _cylinder, _capsule, _cube, _cone, _torus, _flower;
        static readonly List<Matrix4x4> LeafList = new(), IvyList = new(), DarkLeafList = new();
        static readonly List<(Vector3 pos, float h, float sc, int col)> FlowerList = new();

        // Éléments de jeu (rangés dans le LevelLayout local de la scène)
        static readonly List<HidingSpot> HidingList = new();
        static readonly List<LootContainer> ContainerList = new();
        static readonly List<HotelRoomDoor> DoorList = new();
        static readonly List<Transform> LootPointList = new();
        static readonly List<Transform> NavIgnoreList = new();
        static Transform[] _elevatorDoors;

        // Matériaux
        static Material _wall, _wood, _woodD, _parquet, _runner, _moss, _tile, _stone, _ceil, _gold, _brass, _iron,
            _bark, _barkL, _hedge, _glass, _water, _pot, _cream, _eyeW, _eyeB, _bulb, _leaf, _ivy, _leafDark,
            _core, _mist, _shaft, _stem, _soil, _sack, _jar, _lily, _reed, _cattail, _pollen, _seed;
        static Material[] _flowerMats;

        [MenuItem("Hotel de Nuit/Étage 5 - Jardin d'hiver (mise à jour)/Construire la scène de l'étage 5")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            _rng = new System.Random(11);
            LeafList.Clear(); IvyList.Clear(); DarkLeafList.Clear(); FlowerList.Clear();
            HidingList.Clear(); ContainerList.Clear(); DoorList.Clear(); LootPointList.Clear(); NavIgnoreList.Clear();

            CouloirTestBuilder.EnsureFolder("Assets/_HotelDeNuit", "Etage5");
            CouloirTestBuilder.EnsureFolder(Root, "Materials");
            PrepareTextures();
            LoadMeshes();
            CreateMaterials();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            _root = new GameObject("Étage 5 - Jardin d'hiver").transform;

            BuildArrival();
            BuildGallery();
            BuildGreenhouse();
            BuildShed();
            BuildMaze();
            BuildOrangerie();
            BuildLibrary();
            BuildDetails5();
            BuildFleurGueule();
            BuildEndObjective();
            BuildHidingSpots();
            BuildShedDoor();
            BuildDrawerAndKey();
            BuildAmbience();
            FlushBatches();
            BuildLighting();
            BuildLayout();
            BuildTestMode(); // Play dans cette scène = une vraie partie en solo (voir Etage5TestMode)
            CouloirTestBuilder.CreatePostProcessVolume();

            SaveMeshes(); // maillages générés → fichiers dans Etage5/Meshes (la scène reste légère)
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hotel de Nuit] Étage 5 (Jardin d'hiver) construit dans " + ScenePath +
                      ". Scène de test séparée : elle n'est PAS dans le jeu. Appuie sur Play pour la visiter.");
        }

        [MenuItem("Hotel de Nuit/Étage 5 - Jardin d'hiver (mise à jour)/Ouvrir la scène de l'étage 5")]
        public static void Open()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) { Build(); return; }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }


        /// <summary>Position du Jardin d'hiver dans la scène principale (après le théâtre du Level 10, à z + 1200).</summary>
        public static readonly Vector3 GameOrigin = new(0f, 0f, 1350f);

        /// <summary>
        /// Le Jardin d'hiver DANS le jeu (appelé par la construction du Level 1) : même étage que la scène de test,
        /// mais dans la scène principale, au Level 5, entre l'étage habité et le parking. Pas de joueur de test,
        /// pas de réglages globaux : la lune ne s'allume qu'au Level 5, la brume vient d'une zone d'ambiance.
        /// Renvoie les prefabs réseau à déclarer (règles de l'étage, Fleur-Gueule).
        /// </summary>
        public static (Unity.Netcode.NetworkObject rules, Unity.Netcode.NetworkObject fleur) BuildInGame(LevelLayout level1)
        {
            _rng = new System.Random(11);
            LeafList.Clear(); IvyList.Clear(); DarkLeafList.Clear(); FlowerList.Clear();
            HidingList.Clear(); ContainerList.Clear(); DoorList.Clear(); LootPointList.Clear(); NavIgnoreList.Clear();
            CouloirTestBuilder.EnsureFolder("Assets/_HotelDeNuit", "Etage5");
            CouloirTestBuilder.EnsureFolder(Root, "Materials");
            PrepareTextures();
            LoadMeshes();
            CreateMaterials();

            _root = new GameObject("Level 5 - Jardin d'hiver").transform;
            BuildArrival();
            BuildGallery();
            BuildGreenhouse();
            BuildShed();
            BuildMaze();
            BuildOrangerie();
            BuildLibrary();
            BuildDetails5();
            BuildFleurGueule();
            BuildEndObjective();
            BuildHidingSpots();
            BuildShedDoor();
            BuildDrawerAndKey();
            BuildAmbience();
            FlushBatches();
            // La lune (lumière directionnelle) n'éclaire que pendant le Level 5 : sinon elle passerait sur tout l'hôtel.
            Zone("Lumières");
            var moonGo = new GameObject("Lune (Level 5 seulement)");
            moonGo.transform.SetParent(_zone, false);
            moonGo.transform.rotation = Quaternion.LookRotation(P(12f, -30f, 10f).normalized);
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.66f, 0.77f, 1f);
            moon.intensity = 0.9f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
            moon.enabled = false;
            moonGo.AddComponent<Etage5.GardenMoon>();
            for (int i = 0; i < 40; i++)
                W(_sphere, "Luciole", (R() - 0.5f) * 26f, 0.5f + R() * 4f, 27f + R() * 26f, S(0.03f), Mat("E5_Luciole", new Color(0.85f, 1f, 0.54f), 0f, null, 0f, new Color(0.7f, 1f, 0.4f) * 3f), null, false);
            BuildLayout();

            var layout = _root.GetComponentInChildren<LevelLayout>();
            layout.shopSpawnPoints = level1.shopSpawnPoints;
            // Construit autour de l'origine, puis déplacé : les zones (Bounds) du plan suivent.
            _root.position = GameOrigin;
            if (layout.rooms != null) foreach (var r in layout.rooms) r.bounds.center += GameOrigin;
            layout.mapBounds.center += GameOrigin;
            layout.spawnZone.center += GameOrigin;
            layout.navMeshBounds.center += GameOrigin;
            layout.pianoRoom.center += GameOrigin;

            // La brume verte du jardin (comme dans la scène de test).
            var fog = new GameObject("Brume du jardin").AddComponent<AmbianceZone>();
            fog.transform.SetParent(_root, false);
            fog.bounds = layout.mapBounds;
            fog.fogColor = new Color(0.035f, 0.07f, 0.055f);
            fog.fogDensity = 0.045f;

            SaveMeshes(Root + "/MeshesJeu");
            var rules = BuildFloorGamePrefab();
            return (rules, _fleurPrefab);
        }
        // ==================================================================
        // Ressources
        // ==================================================================

        static void PrepareTextures()
        {
            AssetDatabase.Refresh();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Textures" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                bool alpha = name is "Feuille" or "Lierre" or "Brume";
                bool clamp = alpha || name.StartsWith("Portrait");
                imp.textureType = TextureImporterType.Default;
                imp.alphaIsTransparency = alpha;
                imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 4;
                imp.sRGBTexture = true;
                imp.SaveAndReimport();
            }
        }

        static Texture2D Tex(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/" + name + ".png");

        static void LoadMeshes()
        {
            _quad = PrimitiveMesh(PrimitiveType.Quad);
            _sphere = PrimitiveMesh(PrimitiveType.Sphere);
            _cylinder = PrimitiveMesh(PrimitiveType.Cylinder);
            _capsule = PrimitiveMesh(PrimitiveType.Capsule);
            _cube = PrimitiveMesh(PrimitiveType.Cube);
            _cone = ConeMesh(12);
            _torus = TorusMesh(0.5f, 0.12f, 32, 8);
            _flower = FlowerMesh();
        }

        static Mesh PrimitiveMesh(PrimitiveType type)
        {
            var go = GameObject.CreatePrimitive(type);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        static Material Mat(string name, Color color, float smooth, string tex = null, float metal = 0f, Color? emission = null,
            bool cutout = false, bool transparent = false, bool additive = false, bool unlit = false, bool twoSided = false)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var shader = Shader.Find(unlit ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else m.shader = shader;
            m.SetColor("_BaseColor", color);
            if (tex != null) m.SetTexture("_BaseMap", Tex(tex));
            if (!unlit)
            {
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
            }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.5f);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            if (transparent || additive)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", additive ? 2f : 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
                m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
            if (cutout || transparent || additive || twoSided) { m.SetFloat("_Cull", 0f); m.doubleSidedGI = true; }
            EditorUtility.SetDirty(m);
            return m;
        }

        static void CreateMaterials()
        {
            _wall = Mat("E5_PapierPeint", Color.white, 0.15f, "PapierPeintJardin");
            _wood = Mat("E5_Boiserie", Color.white, 0.45f, "Bois");
            _woodD = Mat("E5_BoisSombre", new Color(0.1f, 0.05f, 0.025f), 0.5f);
            _parquet = Mat("E5_Parquet", Color.white, 0.4f, "Parquet");
            _runner = Mat("E5_Tapis", Color.white, 0.05f, "TapisGalerie");
            _moss = Mat("E5_Mousse", Color.white, 0.05f, "Mousse");
            _tile = Mat("E5_Damier", Color.white, 0.3f, "Damier");
            _stone = Mat("E5_Pierre", Color.white, 0.1f, "Pierre");
            _ceil = Mat("E5_Plafond", new Color(0.11f, 0.1f, 0.08f), 0.1f);
            _gold = Mat("E5_Or", new Color(0.83f, 0.64f, 0.29f), 0.75f, null, 1f);
            _brass = Mat("E5_Laiton", new Color(0.69f, 0.54f, 0.28f), 0.65f, null, 1f);
            _iron = Mat("E5_FerForge", new Color(0.12f, 0.15f, 0.14f), 0.55f, null, 0.9f);
            _bark = Mat("E5_Ecorce", new Color(0.18f, 0.13f, 0.09f), 0.05f);
            _barkL = Mat("E5_EcorceClaire", new Color(0.28f, 0.2f, 0.12f), 0.08f);
            _hedge = Mat("E5_Haie", Color.white, 0.05f, "Haie");
            _glass = Mat("E5_Verriere", new Color(0.66f, 0.82f, 0.83f, 0.12f), 0.95f, null, 0.2f, transparent: true);
            _water = Mat("E5_Eau", new Color(0.05f, 0.17f, 0.19f), 0.95f, null, 0.6f);
            _pot = Mat("E5_TerreCuite", new Color(0.54f, 0.27f, 0.16f), 0.2f);
            _cream = Mat("E5_Cire", new Color(0.85f, 0.8f, 0.69f), 0.4f);
            _eyeW = Mat("E5_BlancOeil", new Color(0.95f, 0.92f, 0.87f), 0.8f);
            _eyeB = Mat("E5_Pupille", new Color(0.02f, 0.02f, 0.02f), 0.95f);
            _bulb = Mat("E5_Ampoule", new Color(1f, 0.86f, 0.67f), 0.5f, null, 0f, new Color(1f, 0.78f, 0.5f) * 2.2f);
            _leaf = Mat("E5_Feuille", Color.white, 0.2f, "Feuille", cutout: true);
            _leafDark = Mat("E5_FeuilleSombre", new Color(0.55f, 0.65f, 0.55f), 0.2f, "Feuille", cutout: true);
            _ivy = Mat("E5_Lierre", Color.white, 0.3f, "Lierre", cutout: true);
            _core = Mat("E5_FeuillageInterieur", new Color(0.04f, 0.09f, 0.03f), 0.05f);
            _mist = Mat("E5_Brume", new Color(0.78f, 0.86f, 0.82f, 0.22f), 0f, "Brume", unlit: true, transparent: true);
            _shaft = Mat("E5_RayonDeLune", new Color(0.04f, 0.05f, 0.08f, 1f), 0f, null, unlit: true, additive: true);
            _stem = Mat("E5_Tige", new Color(0.18f, 0.35f, 0.13f), 0.2f);
            _soil = Mat("E5_Terreau", new Color(0.12f, 0.07f, 0.03f), 0.05f);
            _sack = Mat("E5_Sac", new Color(0.54f, 0.48f, 0.32f), 0.05f);
            _jar = Mat("E5_Bocal", new Color(0.35f, 0.54f, 0.35f, 0.55f), 0.9f, transparent: true);
            _lily = Mat("E5_Nenuphar", new Color(0.18f, 0.42f, 0.17f), 0.4f, twoSided: true);
            _reed = Mat("E5_Roseau", new Color(0.3f, 0.42f, 0.17f), 0.2f);
            _cattail = Mat("E5_Massette", new Color(0.29f, 0.16f, 0.08f), 0.1f);
            _pollen = Mat("E5_Pollen", new Color(0.85f, 1f, 0.3f, 1f), 0f, "Brume", unlit: true, additive: true);
            _seed = Mat("E5_GraineDeLune", new Color(0.75f, 0.9f, 1f), 0.9f, null, 0f, new Color(0.55f, 0.8f, 1f) * 3f);
            var cols = new[] { new Color(0.72f, 0.12f, 0.27f), new Color(0.88f, 0.7f, 0.2f), new Color(0.5f, 0.24f, 0.77f),
                new Color(0.94f, 0.93f, 0.88f), new Color(0.82f, 0.35f, 0.16f), new Color(0.24f, 0.44f, 0.85f), new Color(0.91f, 0.48f, 0.63f),
                new Color(0.1f, 0.03f, 0.07f), new Color(0.23f, 0.03f, 0.09f), new Color(0.66f, 0.09f, 0.19f) };
            _flowerMats = cols.Select((c, i) => Mat("E5_Fleur" + i, c, 0.35f, twoSided: true)).ToArray();
        }

        // ==================================================================
        // Petits outils de construction (coordonnées du plan, X retourné automatiquement)
        // ==================================================================

        static Transform Zone(string name)
        {
            _zone = new GameObject(name).transform;
            _zone.SetParent(_root, false);
            return _zone;
        }

        /// <summary>Boîte entre deux coins du plan. tile > 0 : texture répétée tous les « tile » mètres.</summary>
        static GameObject B(string name, float x0, float x1, float y0, float y1, float z0, float z1, Material mat, float tile = 0f, bool collider = true, Transform parent = null)
        {
            var size = new Vector3(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), Mathf.Abs(z1 - z0));
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent != null ? parent : _zone, false);
            go.transform.localPosition = P((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (tile > 0f) go.GetComponent<MeshFilter>().sharedMesh = ProceduralTextures.TiledCube(size, tile);
            go.isStatic = true;
            return go;
        }

        /// <summary>Objet décoratif (sans collision) en coordonnées locales du parent (pas de retournement).</summary>
        static GameObject Local(Mesh mesh, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? euler = null, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>Objet décoratif placé dans le plan (position retournée, rotations Y/Z retournées).</summary>
        static GameObject W(Mesh mesh, string name, float x, float y, float z, Vector3 scale, Material mat, Vector3? euler = null, bool shadows = true)
        {
            var e = euler ?? Vector3.zero;
            return Local(mesh, name, _zone, P(x, y, z), scale, mat, new Vector3(e.x, -e.y, -e.z), shadows);
        }

        static Vector3 S(float s) => new(s, s, s);

        /// <summary>Capsule entre deux points (coordonnées locales du parent).</summary>
        static GameObject Bone(Transform parent, string name, Vector3 a, Vector3 b, float th, Material mat)
        {
            var d = b - a;
            var go = Local(_capsule, name, parent, (a + b) / 2f, new Vector3(th, d.magnitude / 2f, th), mat);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            return go;
        }

        static GameObject Spike(Transform parent, Vector3 b, Vector3 dir, float len, float w, Material mat)
        {
            dir.Normalize();
            var go = Local(_cone, "Epine", parent, b + dir * (len / 2f), new Vector3(w, len, w), mat);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir);
            return go;
        }

        /// <summary>Tube courbe (tronc, racine, liane, fer forgé) passant par des points locaux, rayon r0 → r1.</summary>
        static GameObject Tube(Transform parent, string name, Vector3[] pts, float r0, float r1, Material mat, int seg = 18, int sides = 8)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = TubeMesh(pts, r0, r1, seg, sides);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        static GameObject TubeW(string name, Material mat, float r0, float r1, params float[] xyz)
        {
            var pts = new Vector3[xyz.Length / 3];
            for (int i = 0; i < pts.Length; i++) pts[i] = P(xyz[i * 3], xyz[i * 3 + 1], xyz[i * 3 + 2]);
            return Tube(_zone, name, pts, r0, r1, mat);
        }

        static Light PointLight(string name, float x, float y, float z, Color c, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_zone, false);
            go.transform.localPosition = P(x, y, z);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            return l;
        }

        // --- Feuillages, fleurs (fusionnés en quelques gros maillages pour les performances) ---

        static void LeafAt(List<Matrix4x4> list, Vector3 worldPos, float size, Vector3? normal = null)
        {
            Quaternion q;
            if (normal.HasValue)
                q = Quaternion.LookRotation(-normal.Value) * Quaternion.Euler((R() - 0.5f) * 50f, 0f, R() * 360f);
            else
                q = Quaternion.Euler(R() * 360f, R() * 360f, R() * 360f);
            list.Add(Matrix4x4.TRS(worldPos, q, S(size)));
        }

        /// <summary>Boule de feuillage (coordonnées du plan) : cœur sombre + feuilles.</summary>
        static void Cloud(float cx, float cy, float cz, float rx, float ry, float rz, int n, float size = 0.22f, bool dark = false)
        {
            W(_sphere, "Feuillage (cœur)", cx, cy, cz, new Vector3(rx * 1.5f, ry * 1.5f, rz * 1.5f), _core);
            for (int i = 0; i < n; i++)
            {
                var u = new Vector3(R() * 2f - 1f, R() * 2f - 1f, R() * 2f - 1f);
                if (u.sqrMagnitude > 1f) { i--; continue; }
                LeafAt(dark ? DarkLeafList : LeafList, _zone.TransformPoint(P(cx + u.x * rx, cy + u.y * ry, cz + u.z * rz)), size * (0.7f + R() * 0.6f));
            }
        }

        static void Flower(float x, float y, float z, float h, float sc, int col) =>
            FlowerList.Add((_zone.TransformPoint(P(x, y, z)), h, sc, col));

        static void FlushBatches()
        {
            var batches = new GameObject("Végétation (fusionnée)").transform;
            batches.SetParent(_root, false);
            Batch(batches, "Feuilles", _quad, LeafList, _leaf);
            Batch(batches, "Feuilles sombres", _quad, DarkLeafList, _leafDark);
            Batch(batches, "Lierre", _quad, IvyList, _ivy);

            var stems = FlowerList.Select(f => Matrix4x4.TRS(f.pos + Vector3.up * f.h / 2f, Quaternion.identity, new Vector3(0.012f, f.h / 2f, 0.012f))).ToList();
            Batch(batches, "Tiges des fleurs", _cylinder, stems, _stem);
            for (int c = 0; c < _flowerMats.Length; c++)
            {
                var heads = FlowerList.Where(f => f.col == c).Select(f =>
                    Matrix4x4.TRS(f.pos + Vector3.up * f.h, Quaternion.Euler((R() - 0.5f) * 30f, R() * 360f, (R() - 0.5f) * 30f), S(f.sc))).ToList();
                Batch(batches, "Fleurs " + c, _flower, heads, _flowerMats[c]);
            }
        }

        static void Batch(Transform parent, string name, Mesh template, List<Matrix4x4> matrices, Material mat)
        {
            const int chunk = 3000;
            for (int start = 0; start < matrices.Count; start += chunk)
            {
                var part = matrices.Skip(start).Take(chunk).Select(m => new CombineInstance { mesh = template, transform = m }).ToArray();
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(part, true, true);
                mesh.RecalculateBounds();
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                go.isStatic = true;
            }
        }

        // ==================================================================
        // Maillages générés
        // ==================================================================

        static Mesh ConeMesh(int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            v.Add(new Vector3(0f, 0.5f, 0f)); v.Add(new Vector3(0f, -0.5f, 0f));
            for (int i = 0; i <= sides; i++) { float a = i / (float)sides * Mathf.PI * 2f; v.Add(new Vector3(Mathf.Cos(a) * 0.5f, -0.5f, Mathf.Sin(a) * 0.5f)); }
            for (int i = 0; i < sides; i++) { t.AddRange(new[] { 0, 3 + i, 2 + i }); t.AddRange(new[] { 1, 2 + i, 3 + i }); }
            var m = new Mesh { name = "Cone" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Mesh TorusMesh(float radius, float tube, int seg, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float a = i / (float)seg * Mathf.PI * 2f;
                var c = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                for (int j = 0; j <= sides; j++)
                {
                    float b = j / (float)sides * Mathf.PI * 2f;
                    v.Add(c + (c.normalized * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b)) * tube);
                }
            }
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < sides; j++)
            {
                int a0 = i * (sides + 1) + j, a1 = a0 + sides + 1;
                t.AddRange(new[] { a0, a1, a0 + 1, a0 + 1, a1, a1 + 1 });
            }
            var m = new Mesh { name = "Anneau" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        /// <summary>Fleur : 5 pétales en losange autour d'un cœur, environ 20 cm de large.</summary>
        static Mesh FlowerMesh()
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                var q = Quaternion.Euler(0f, i * 72f, 0f);
                int b = v.Count;
                v.Add(q * new Vector3(0f, 0.01f, 0.01f)); v.Add(q * new Vector3(0.04f, 0.02f, 0.05f));
                v.Add(q * new Vector3(0f, 0.035f, 0.1f)); v.Add(q * new Vector3(-0.04f, 0.02f, 0.05f));
                t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 });
            }
            int c = v.Count;
            v.Add(new Vector3(0f, 0.04f, 0f)); v.Add(new Vector3(0.02f, 0.015f, 0f)); v.Add(new Vector3(0f, 0.015f, 0.02f)); v.Add(new Vector3(-0.02f, 0.015f, 0f)); v.Add(new Vector3(0f, 0.015f, -0.02f));
            t.AddRange(new[] { c, c + 1, c + 2, c, c + 2, c + 3, c, c + 3, c + 4, c, c + 4, c + 1 });
            var m = new Mesh { name = "Fleur" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t, t3 = t2 * t;
            return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }

        static Vector3 CurvePoint(Vector3[] pts, float u)
        {
            int n = pts.Length - 1;
            float f = Mathf.Clamp01(u) * n;
            int i = Mathf.Min((int)f, n - 1);
            float t = f - i;
            var p0 = pts[Mathf.Max(i - 1, 0)]; var p1 = pts[i]; var p2 = pts[i + 1]; var p3 = pts[Mathf.Min(i + 2, n)];
            return CatmullRom(p0, p1, p2, p3, t);
        }

        static Mesh TubeMesh(Vector3[] pts, float r0, float r1, int seg, int sides)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            Vector3 prevN = Vector3.zero;
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg;
                var c = CurvePoint(pts, u);
                var tan = (CurvePoint(pts, Mathf.Min(1f, u + 0.01f)) - CurvePoint(pts, Mathf.Max(0f, u - 0.01f))).normalized;
                if (tan == Vector3.zero) tan = Vector3.up;
                var n = i == 0 ? Vector3.Cross(tan, Mathf.Abs(tan.y) < 0.9f ? Vector3.up : Vector3.right).normalized
                               : Vector3.ProjectOnPlane(prevN, tan).normalized;
                if (n == Vector3.zero) n = Vector3.Cross(tan, Vector3.right).normalized;
                prevN = n;
                var bnorm = Vector3.Cross(tan, n);
                float r = Mathf.Lerp(r0, r1, u);
                for (int j = 0; j <= sides; j++)
                {
                    float a = j / (float)sides * Mathf.PI * 2f;
                    v.Add(c + (n * Mathf.Cos(a) + bnorm * Mathf.Sin(a)) * r);
                }
            }
            for (int i = 0; i < seg; i++)
            for (int j = 0; j < sides; j++)
            {
                int a0 = i * (sides + 1) + j, a1 = a0 + sides + 1;
                t.AddRange(new[] { a0, a0 + 1, a1, a0 + 1, a1 + 1, a1 });
            }
            var m = new Mesh { name = "Tube" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        // ==================================================================
        // Arrivée (ascenseur)
        // ==================================================================

        static void BuildArrival()
        {
            Zone("Arrivée");
            B("Sol", -4f, 4f, -0.2f, 0f, -9f, 0f, _parquet, 2f);
            B("Plafond", -4f, 4f, HC, HC + 0.2f, -9f, 0f, _ceil);
            B("Mur", -4.2f, -4f, 0f, HC, -9f, 0f, _wall, 1.2f);
            B("Mur", 4f, 4.2f, 0f, HC, -9f, 0f, _wall, 1.2f);
            // Mur du fond ouvert sur la cabine de l'ascenseur (la sortie de l'étage).
            B("Mur du fond", -4f, -1.4f, 0f, HC, -9.2f, -9f, _wall, 1.2f);
            B("Mur du fond", 1.4f, 4f, 0f, HC, -9.2f, -9f, _wall, 1.2f);
            B("Linteau de l'ascenseur", -1.4f, 1.4f, 2.6f, HC, -9.2f, -9f, _wall, 1.2f);
            B("Cabine (sol)", -1.4f, 1.4f, -0.2f, 0f, -11.6f, -9.2f, _parquet, 1f);
            B("Cabine (plafond)", -1.4f, 1.4f, 2.6f, 2.8f, -11.6f, -9.2f, _brass);
            B("Cabine (fond)", -1.4f, 1.4f, 0f, 2.6f, -11.8f, -11.6f, _brass);
            B("Cabine (côté)", -1.6f, -1.4f, 0f, 2.6f, -11.6f, -9.2f, _brass);
            B("Cabine (côté)", 1.4f, 1.6f, 0f, 2.6f, -11.6f, -9.2f, _brass);
            B("Miroir de la cabine", -0.9f, 0.9f, 0.9f, 2.2f, -11.6f, -11.58f, _glass, 0f, false);
            PointLight("Plafonnier de la cabine", 0f, 2.4f, -10.4f, new Color(1f, 0.85f, 0.6f), 1.6f, 4f);
            B("Mur", -4f, -1.5f, 0f, HC, -0.1f, 0.1f, _wall, 1.2f);
            B("Mur", 1.5f, 4f, 0f, HC, -0.1f, 0.1f, _wall, 1.2f);
            B("Linteau", -1.5f, 1.5f, 2.7f, HC, -0.1f, 0.1f, _wall, 1.2f);
            // Deux portes coulissantes (SeedFountain les écarte quand l'ascenseur se déverrouille).
            _elevatorDoors = new[]
            {
                B("Porte de l'ascenseur (gauche)", -1.3f, 0f, 0f, 2.5f, -9.06f, -8.98f, _brass).transform,
                B("Porte de l'ascenseur (droite)", 0f, 1.3f, 0f, 2.5f, -9.06f, -8.98f, _brass).transform,
            };
            foreach (var d in _elevatorDoors) d.gameObject.isStatic = false;
            foreach (var x in new[] { -3.1f, 3.1f })
            {
                W(_cylinder, "Pot", x, 0.4f, -4.5f, new Vector3(0.7f, 0.4f, 0.7f), _pot);
                W(_cylinder, "Bord du pot", x, 0.82f, -4.5f, new Vector3(0.75f, 0.03f, 0.75f), _gold);
                Cloud(x, 1.5f, -4.5f, 0.6f, 0.6f, 0.6f, 220, 0.2f);
            }
            // lustre
            W(_torus, "Lustre", 0f, 2.75f, -4.5f, new Vector3(0.9f, 0.9f, 2.5f), _gold, new Vector3(90f, 0f, 0f)); // anneau épais : bien visible d'en bas
            W(_sphere, "Cœur du lustre", 0f, 2.75f, -4.5f, S(0.12f), _gold);
            Bone(_zone, "Chaîne", P(0f, 2.75f, -4.5f), P(0f, HC, -4.5f), 0.02f, _gold);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                // bras et coupelle : les bougies tiennent sur quelque chose (avant, elles semblaient flotter)
                Bone(_zone, "Bras du lustre", P(0f, 2.75f, -4.5f), P(Mathf.Cos(a) * 0.45f, 2.76f, -4.5f + Mathf.Sin(a) * 0.45f), 0.02f, _gold);
                W(_cylinder, "Coupelle", Mathf.Cos(a) * 0.45f, 2.77f, -4.5f + Mathf.Sin(a) * 0.45f, new Vector3(0.09f, 0.012f, 0.09f), _gold);
                W(_cylinder, "Bougie", Mathf.Cos(a) * 0.45f, 2.82f, -4.5f + Mathf.Sin(a) * 0.45f, new Vector3(0.04f, 0.06f, 0.04f), _cream);
                W(_sphere, "Flamme", Mathf.Cos(a) * 0.45f, 2.92f, -4.5f + Mathf.Sin(a) * 0.45f, new Vector3(0.03f, 0.05f, 0.03f), _bulb, null, false);
            }
            PointLight("Lustre", 0f, 2.6f, -4.5f, new Color(1f, 0.78f, 0.53f), 9f, 12f);
            PointLight("Applique", -3.6f, 2.2f, -2f, new Color(1f, 0.75f, 0.5f), 3f, 6f);
            PointLight("Applique", 3.6f, 2.2f, -2f, new Color(1f, 0.75f, 0.5f), 3f, 6f);
        }

        // ==================================================================
        // Galerie des Portraits
        // ==================================================================

        static void BuildGallery()
        {
            Zone("Galerie des Portraits");
            B("Sol", -1.5f, 1.5f, -0.2f, 0f, 0f, 26f, _parquet, 2f);
            B("Tapis", -0.75f, 0.75f, 0f, 0.01f, 0f, 26f, _runner, 1.5f, false);
            B("Plafond", -1.5f, 1.5f, HC, HC + 0.2f, 0f, 26f, _ceil);
            foreach (var sx in new[] { -1f, 1f })
            {
                float wx = sx * 1.5f;
                float a = sx > 0 ? wx : wx - 0.2f, b = sx > 0 ? wx + 0.2f : wx;
                B("Mur", a, b, 0f, HC, 0f, 26f, _wall, 1.2f);
                float inA = sx > 0 ? wx - 0.03f : wx, inB = sx > 0 ? wx : wx + 0.03f;
                B("Lambris", inA, inB, 0f, 1.0f, 0f, 26f, _wood, 1f, false);
                for (float z = 0.6f; z < 26f; z += 1.25f)
                    B("Panneau", sx > 0 ? wx - 0.045f : wx + 0.015f, sx > 0 ? wx - 0.015f : wx + 0.045f, 0.18f, 0.82f, z, z + 1f, _wood, 1f, false);
                B("Cimaise", sx > 0 ? wx - 0.06f : wx, sx > 0 ? wx : wx + 0.06f, 0.98f, 1.06f, 0f, 26f, _woodD, 0f, false);
                B("Plinthe", sx > 0 ? wx - 0.05f : wx, sx > 0 ? wx : wx + 0.05f, 0f, 0.14f, 0f, 26f, _woodD, 0f, false);
                B("Corniche", sx > 0 ? wx - 0.12f : wx, sx > 0 ? wx : wx + 0.12f, HC - 0.16f, HC, 0f, 26f, _brass, 0f, false);
                // bande de mousse fleurie au pied du mur
                B("Mousse", sx * 1.02f, sx * 1.47f, 0f, 0.012f, 6f, 26f, _moss, 1.5f, false);
                for (int i = 0; i < 260; i++)
                    LeafAt(IvyList, _zone.TransformPoint(P(sx * (1.06f + R() * 0.38f), 0.02f + R() * 0.06f, 6f + R() * 20f)), 0.08f + R() * 0.06f, Vector3.up);
                for (int i = 0; i < 35; i++)
                    Flower(sx * (1.08f + R() * 0.34f), 0f, 6f + R() * 20f, 0.06f + R() * 0.18f, 0.7f + R() * 0.4f, (int)(R() * 7));
            }
            for (float z = 1.5f; z < 26f; z += 3f) B("Poutre", -1.5f, 1.5f, HC - 0.14f, HC, z - 0.1f, z + 0.1f, _woodD, 0f, false);

            // 14 portraits (6 sujets) aux yeux qui suivent le joueur
            int k = 0;
            foreach (var sx in new[] { -1f, 1f })
                for (int i = 0; i < 7; i++)
                {
                    float z = 2.2f + i * 3.4f + (sx > 0 ? 1.7f : 0f);
                    if (z > 25f) continue;
                    Painting(new Vector3(sx * 1.44f, 1.95f, z), sx < 0 ? 90f : -90f, k++ % 6);
                }

            // lierre qui envahit la galerie (plus dense vers la serre)
            Ivy(-1.47f, 1f, 6f, 26f, 0f, 3.1f, 14);
            Ivy(1.47f, -1f, 6f, 26f, 0f, 3.1f, 14);
            for (int i = 0; i < 7; i++)
            {
                float z = 6f + i * 3f;
                TubeW("Racine au plafond", _barkL, 0.05f, 0.02f, -1.45f, 3.0f, z, -0.6f, 3.15f, z + 0.6f, 0.3f, 3.08f, z + 0.2f, 1.45f, 2.95f, z + 0.9f);
            }
            // lampes vertes qui grésillent
            for (int i = 0; i < 3; i++)
            {
                var l = PointLight("Lampe qui grésille", 0f, 2.8f, 4f + i * 9f, new Color(0.56f, 0.85f, 0.54f), 1.2f, 6f);
                var f = l.gameObject.AddComponent<FlickeringLight>();
                f.baseIntensity = 1.2f;
                f.blackoutChance = 0.25f;
            }
            // arche en pierre vers la serre
            foreach (var sx in new[] { -1f, 1f })
            {
                W(_cylinder, "Colonne", sx * 1.65f, 1.6f, 26.2f, new Vector3(0.32f, 1.6f, 0.32f), _stone);
                W(_cylinder, "Chapiteau", sx * 1.65f, 3.3f, 26.2f, new Vector3(0.45f, 0.09f, 0.45f), _stone);
            }
            TubeW("Arche", _stone, 0.16f, 0.16f, -1.65f, 3.3f, 26.2f, 0f, 4.3f, 26.2f, 1.65f, 3.3f, 26.2f);
        }

        /// <summary>Lierre grimpant sur un mur (normale nx dans le plan).</summary>
        static void Ivy(float wallX, float nx, float z0, float z1, float y0, float y1, int count)
        {
            var normal = P(nx, 0f, 0f).normalized;
            for (int v = 0; v < count; v++)
            {
                float x = wallX, z = z0 + R() * (z1 - z0), y = y0;
                var path = new Vector3[7];
                for (int k = 0; k < 7; k++) { path[k] = P(x, y, z); y += (y1 - y0) / 6f * (0.6f + R() * 0.6f); z += (R() - 0.5f) * 0.6f; }
                Tube(_zone, "Tige de lierre", path, 0.012f, 0.006f, _barkL, 14, 5);
                for (int k = 0; k < 26; k++)
                {
                    var p = CurvePoint(path, R());
                    var pos = p + normal * 0.03f + new Vector3(0f, (R() - 0.5f) * 0.1f, (R() - 0.5f) * 0.18f);
                    var n = (normal + new Vector3(0f, (R() - 0.5f) * 0.4f, (R() - 0.5f) * 0.6f)).normalized;
                    LeafAt(IvyList, _zone.TransformPoint(pos), 0.1f + R() * 0.07f, n);
                }
            }
        }

        /// <summary>Portrait peint dans un cadre doré sculpté, avec sa lampe de tableau et ses yeux qui suivent.</summary>
        static void Painting(Vector3 planPos, float planYaw, int subject)
        {
            const float w = 0.72f, h = 0.92f, d = 0.07f, b = 0.09f;
            var g = new GameObject("Portrait " + (subject + 1)).transform;
            g.SetParent(_zone, false);
            g.localPosition = P(planPos);
            g.localRotation = Quaternion.Euler(0f, -planYaw, 0f); // l'axe Z local sort du mur, vers le couloir

            // cadre
            foreach (var (px, py, sx, sy) in new[] { (0f, h / 2 + b / 2, w + 2 * b, b), (0f, -h / 2 - b / 2, w + 2 * b, b), (-w / 2 - b / 2, 0f, b, h), (w / 2 + b / 2, 0f, b, h) })
            {
                Local(_cube, "Cadre", g, new Vector3(px, py, d / 2), new Vector3(sx, sy, d), _gold);
                Local(_cube, "Moulure", g, new Vector3(px, py, d + 0.008f), new Vector3(sx * 0.55f, sy * 0.55f, 0.016f), _gold, null, false);
            }
            foreach (var cx in new[] { -1f, 1f })
            foreach (var cy in new[] { -1f, 1f })
                Local(_sphere, "Rosace", g, new Vector3(cx * (w / 2 + b / 2), cy * (h / 2 + b / 2), d + 0.01f), new Vector3(0.075f, 0.075f, 0.04f), _gold);
            Local(_sphere, "Crête", g, new Vector3(0f, h / 2 + b + 0.04f, 0.04f), new Vector3(0.18f, 0.12f, 0.06f), _gold);
            foreach (var sx in new[] { -1f, 1f })
                Tube(g, "Volute", new[] { new Vector3(sx * 0.06f, h / 2 + b + 0.03f, 0.04f), new Vector3(sx * 0.16f, h / 2 + b + 0.09f, 0.04f), new Vector3(sx * 0.24f, h / 2 + b + 0.02f, 0.04f), new Vector3(sx * 0.2f, h / 2 + b - 0.02f, 0.04f) }, 0.014f, 0.014f, _gold, 10, 6);
            Local(_cube, "Fond", g, new Vector3(0f, 0f, 0.005f), new Vector3(w, h, 0.01f), _woodD, null, false);

            // toile (le Quad Unity regarde vers -Z : on le retourne)
            var canvas = Mat("E5_Portrait_" + (subject + 1), Color.white, 0.35f, "Portrait_" + (subject + 1));
            var toile = Local(_quad, "Toile", g, new Vector3(0f, 0f, 0.03f), new Vector3(w, h, 1f), canvas, new Vector3(0f, 180f, 0f), false);

            // yeux en relief
            var pupils = new List<Transform>();
            const float fr = 0.13f, fy = 0.36f;
            float ey = (0.5f - fy) * h + fr * w * 0.12f;
            foreach (var sx in new[] { -1f, 1f })
            {
                float ex = sx * fr * 0.4f * w;
                Local(_sphere, "Œil", g, new Vector3(ex, ey, 0.035f), new Vector3(w * fr * 0.4f, w * fr * 0.24f, 0.02f), _eyeW, null, false);
                pupils.Add(Local(_sphere, "Pupille", g, new Vector3(ex, ey, 0.05f), new Vector3(0.015f, 0.015f, 0.01f), _eyeB, null, false).transform);
            }
            var eyes = g.gameObject.AddComponent<PaintingEyes>();
            eyes.pupils = pupils.ToArray();
            eyes.amplitude = w * fr * 0.12f;

            // lampe de tableau en laiton
            float ly = h / 2 + 0.2f;
            Bone(g, "Bras de lampe", new Vector3(0f, ly - 0.05f, 0f), new Vector3(0f, ly + 0.02f, 0.12f), 0.018f, _brass);
            Local(_cylinder, "Abat-jour", g, new Vector3(0f, ly + 0.02f, 0.16f), new Vector3(0.07f, 0.18f, 0.07f), _brass, new Vector3(0f, 0f, 90f));
            Local(_cube, "Ampoule", g, new Vector3(0f, ly, 0.17f), new Vector3(0.3f, 0.006f, 0.03f), _bulb, null, false);
            var spotGo = new GameObject("Lumière du tableau");
            spotGo.transform.SetParent(g, false);
            spotGo.transform.localPosition = new Vector3(0f, ly, 0.2f);
            spotGo.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, -0.15f, 0f) - spotGo.transform.localPosition);
            var spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.85f, 0.63f);
            spot.intensity = 2.5f;
            spot.range = 2.5f;
            spot.spotAngle = 85f;
            spot.innerSpotAngle = 40f;
            spot.shadows = LightShadows.None;

            // Murmures très faibles, qu'on n'entend qu'en passant juste devant le tableau.
            var whisper = Source(g, new Vector3(0f, 0f, 0.3f), HorrorClip("Misc/Misc_Whisper"), 0.12f, 0.5f, 3f, 0.8f + R() * 0.25f);
            if (whisper != null) whisper.name = "Murmures";
        }

        // ==================================================================
        // La Serre (verrière)
        // ==================================================================

        static void BuildGreenhouse()
        {
            Zone("La Serre");
            B("Sol de mousse", -14f, 14f, -0.2f, 0f, 26f, 54f, _moss, 2.5f);
            B("Allée (nord-sud)", -1.3f, 1.3f, 0f, 0.012f, 26f, 54f, _tile, 2f, false);
            B("Allée (est-ouest)", -14f, 14f, 0f, 0.013f, 38.7f, 41.3f, _tile, 2f, false);
            // Murs vitrés. Les côtés est et ouest sont ouverts au bout de l'allée est-ouest (z DoorZ0..DoorZ1) :
            // passage vers la remise (ouest) et vers l'arche du labyrinthe (est).
            foreach (var (x0, x1, z0, z1) in new[]
                     {
                         (-14.2f, -14f, 26f, DoorZ0), (-14.2f, -14f, DoorZ1, 54f), (14f, 14.2f, 26f, DoorZ0), (14f, 14.2f, DoorZ1, 54f),
                         (-14f, -1.6f, 54f, 54.2f), (1.6f, 14f, 54f, 54.2f), (-14f, -1.6f, 25.8f, 26f), (1.6f, 14f, 25.8f, 26f),
                     })
            {
                B("Muret", x0, x1, 0f, 1.1f, z0, z1, _stone, 1.5f);
                B("Couvertine", x0 - 0.05f, x1 + 0.05f, 1.1f, 1.22f, z0, z1, _stone, 1.5f, false);
                B("Vitre", x0 + 0.08f, x1 - 0.08f, 1.22f, HS - 1.5f, z0, z1, _glass, 0f, true);
            }
            foreach (var sx in new[] { -1f, 1f })
            {
                float a = sx < 0f ? -14.2f : 14f, b = a + 0.2f;
                B("Seuil en pierre", a - 0.05f, b + 0.05f, -0.2f, 0.01f, DoorZ0, DoorZ1, _stone, 1f);
                B("Linteau du passage", a - 0.05f, b + 0.05f, 2.6f, 2.8f, DoorZ0, DoorZ1, _iron, 0f, false);
                B("Vitre au-dessus du passage", a + 0.08f, b - 0.08f, 2.8f, HS - 1.5f, DoorZ0, DoorZ1, _glass, 0f, false);
            }
            // montants et arcs en fer forgé
            for (float z = 26f; z <= 54f; z += 3.5f)
                foreach (var x in new[] { -14.1f, 14.1f })
                {
                    if (z > DoorZ0 && z < DoorZ1) continue; // pas de montant au milieu du passage
                    B("Montant", x - 0.06f, x + 0.06f, 1.22f, HS - 1.5f, z - 0.06f, z + 0.06f, _iron, 0f, false);
                    if (z < 54f)
                    {
                        TubeW("Arc", _iron, 0.035f, 0.035f, x, HS - 2.2f, z, x, HS - 1.7f, z + 1.75f, x, HS - 2.2f, z + 3.5f);
                        W(_torus, "Rosace", x, HS - 2.6f, z + 1.75f, S(0.6f), _iron, new Vector3(0f, 90f, 0f));
                    }
                }
            for (float x = -14f; x <= 14f; x += 3.5f)
                foreach (var z in new[] { 25.92f, 54.08f })
                    B("Montant", x - 0.06f, x + 0.06f, 1.22f, HS - 1.5f, z - 0.06f, z + 0.06f, _iron, 0f, false);
            // toit en bâtière vitré : faîtage à HS (7 m), égouts sur les murs (HS - 1,5 m), pente constante.
            float pitch = Mathf.Atan2(1.5f, 14f) * Mathf.Rad2Deg, run = Mathf.Sqrt(14f * 14f + 1.5f * 1.5f);
            foreach (var sg in new[] { -1f, 1f })
            {
                W(_cube, "Toit vitré", sg * 7f, HS - 0.75f, 40f, new Vector3(run + 0.3f, 0.03f, 28.2f), _glass, new Vector3(0f, 0f, sg * -pitch), false);
                for (float z = 26f; z <= 54f; z += 3.5f) W(_cube, "Chevron", sg * 7f, HS - 0.81f, z, new Vector3(run, 0.1f, 0.1f), _iron, new Vector3(0f, 0f, sg * -pitch));
                for (int k = 1; k <= 3; k++) W(_cube, "Panne", sg * k * 3.5f, RoofY(k * 3.5f) - 0.16f, 40f, new Vector3(0.09f, 0.09f, 28.2f), _iron);
            }
            W(_cube, "Faîtage", 0f, HS - 0.08f, 40f, new Vector3(0.16f, 0.16f, 28.2f), _iron);

            // fontaine à trois vasques (la fin du niveau s'y joue)
            var basin = W(_cylinder, "Bassin", 0f, 0.3f, 40f, new Vector3(4.4f, 0.3f, 4.4f), _stone);
            // Collision cylindrique exacte (une capsule aplatie devenait une grosse sphère de 2,2 m de rayon).
            var basinCol = basin.AddComponent<MeshCollider>();
            basinCol.sharedMesh = _cylinder;
            basinCol.convex = true;
            W(_cylinder, "Eau du bassin", 0f, 0.56f, 40f, new Vector3(3.95f, 0.02f, 3.95f), _water, null, false);
            W(_torus, "Margelle", 0f, 0.6f, 40f, new Vector3(4.25f, 4.25f, 1.4f), _stone, new Vector3(90f, 0f, 0f));
            W(_cylinder, "Fût", 0f, 1.0f, 40f, new Vector3(0.45f, 0.5f, 0.45f), _stone);
            W(_cylinder, "Vasque", 0f, 1.55f, 40f, new Vector3(1.9f, 0.08f, 1.9f), _stone);
            W(_cylinder, "Eau de la vasque", 0f, 1.64f, 40f, new Vector3(1.7f, 0.015f, 1.7f), _water, null, false);
            W(_cylinder, "Fût haut", 0f, 2.05f, 40f, new Vector3(0.25f, 0.4f, 0.25f), _stone);
            W(_cylinder, "Vasque haute", 0f, 2.45f, 40f, new Vector3(0.9f, 0.05f, 0.9f), _stone);
            W(_sphere, "Bouton de pierre", 0f, 2.75f, 40f, new Vector3(0.35f, 0.45f, 0.35f), _stone);

            // arbres
            foreach (var (x, z, h) in new[] { (-9f, 30f, 5f), (9f, 30f, 5.2f), (-10.5f, 50.5f, 5.2f), (10.5f, 49f, 5f), (-5.5f, 46f, 4.2f), (6.5f, 34f, 4.4f), (12f, 45.5f, 4.4f), (-12f, 34.5f, 4.6f) }) // pas d'arbre devant les passages (z 38,6..41,4)
                Tree(x, z, h);

            // massifs de fleurs bordés de pierre
            Bed(-5f, 31f, 4f, 2.5f); Bed(5f, 31f, 4f, 2.5f); Bed(-5f, 49f, 4f, 2.5f); Bed(5f, 36f, 3f, 2f); Bed(-7f, 36f, 3f, 2f);
            // buissons
            for (int i = 0; i < 20; i++)
            {
                float x = (R() < 0.5f ? -1f : 1f) * (3f + R() * 10f), z = 27f + R() * 26f;
                if (Mathf.Abs(z - 40f) < 2.2f || (x < -4f && x > -15f && z > 43f)) continue;
                Cloud(x, 0.55f, z, 0.8f + R() * 0.4f, 0.55f, 0.8f + R() * 0.4f, 160, 0.2f);
            }
            Palm(-12.5f, 27.5f); Palm(12.5f, 27.5f); Palm(-2.5f, 52.6f);
            Bench(-3.2f, 36.5f, 90f); Bench(3.2f, 43.5f, -90f); Bench(-8f, 28f, 0f);
            Statue(-5.5f, 51.5f, 150f);
            Pond(-9.5f, 46.5f);
            foreach (var (x, z) in new[] { (-7f, 29f), (7f, 29f), (-7f, 37.5f), (7f, 43f), (-3f, 50f), (9f, 52f) }) HangingBasket(x, z);
            Chest(12.4f, 28.2f, 0f); Chest(-12.4f, 52.6f, 90f);
            // lampadaires
            foreach (var (x, z) in new[] { (-6f, 44f), (7f, 44f), (-3.5f, 29f) })
            {
                W(_cylinder, "Lampadaire", x, 1.3f, z, new Vector3(0.08f, 1.3f, 0.08f), _iron).AddComponent<CapsuleCollider>();
                W(_sphere, "Globe", x, 2.7f, z, new Vector3(0.24f, 0.32f, 0.24f), _bulb, null, false);
                W(_cone, "Chapeau", x, 2.95f, z, new Vector3(0.4f, 0.2f, 0.4f), _iron);
                PointLight("Lampadaire", x, 2.6f, z, new Color(1f, 0.72f, 0.44f), 2.2f, 9f);
            }
            // brume au sol et rayons de lune
            for (int i = 0; i < 22; i++)
            {
                float sz = 4f + R() * 4f;
                W(_quad, "Brume", (R() - 0.5f) * 26f, 0.25f + R() * 0.3f, 27f + R() * 26f, new Vector3(sz, sz, 1f), _mist, new Vector3(90f, 0f, 0f), false);
            }
            foreach (var (x, z, r) in new[] { (-6f, 34f, 1.4f), (5f, 45f, 1.6f), (-2f, 48f, 1.2f) })
                W(_cylinder, "Rayon de lune", x, HS / 2f, z, new Vector3(r * 2f, HS / 2f, r * 2f), _shaft, new Vector3(0f, 0f, -12f), false);
        }

        static void Tree(float x, float z, float h, float sc = 1f)
        {
            var trunk = TubeW("Tronc", _bark, 0.32f * sc, 0.12f * sc, x, 0f, z, x + 0.15f * sc, h * 0.35f, z + 0.1f, x - 0.1f * sc, h * 0.7f, z, x + 0.05f, h, z);
            var col = trunk.AddComponent<CapsuleCollider>();
            col.center = P(x, h / 2f, z);
            col.radius = 0.3f * sc;
            col.height = h;
            for (int i = 0; i < 3; i++)
            {
                float ex = x + (R() - 0.5f) * 2.6f * sc, ez = z + (R() - 0.5f) * 2.6f * sc;
                TubeW("Branche", _barkL, 0.12f * sc, 0.04f, x, h * 0.6f, z, (x + ex) / 2f, h * 0.82f, (z + ez) / 2f, ex, h * 0.95f, ez);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i / 4f * Mathf.PI * 2f + R();
                TubeW("Racine", _bark, 0.11f * sc, 0.03f, x, 0.3f, z, x + Mathf.Cos(a) * 0.7f * sc, 0.08f, z + Mathf.Sin(a) * 0.7f * sc, x + Mathf.Cos(a) * 1.3f * sc, 0f, z + Mathf.Sin(a) * 1.3f * sc);
            }
            for (int i = 0; i < 4; i++)
                Cloud(x + (R() - 0.5f) * 2.4f * sc, h + R() * 0.8f, z + (R() - 0.5f) * 2.4f * sc, 1.1f * sc, 0.75f * sc, 1.1f * sc, 380, 0.24f, i % 2 == 1);
        }

        static void Bed(float x, float z, float w, float d)
        {
            B("Bordure du massif", x - w / 2f, x + w / 2f, 0f, 0.3f, z - d / 2f, z + d / 2f, _stone, 1f);
            B("Terreau", x - w / 2f + 0.1f, x + w / 2f - 0.1f, 0.3f, 0.33f, z - d / 2f + 0.1f, z + d / 2f - 0.1f, _soil, 0f, false);
            for (int i = 0; i < w * d * 14; i++)
                Flower(x + (R() - 0.5f) * (w - 0.3f), 0.33f, z + (R() - 0.5f) * (d - 0.3f), 0.12f + R() * 0.35f, 1f + R() * 0.6f, (int)(R() * 7));
            for (int i = 0; i < w * d * 25; i++)
                LeafAt(LeafList, _zone.TransformPoint(P(x + (R() - 0.5f) * (w - 0.3f), 0.38f + R() * 0.15f, z + (R() - 0.5f) * (d - 0.3f))), 0.12f + R() * 0.06f);
        }

        static void Palm(float x, float z)
        {
            W(_cylinder, "Grand pot", x, 0.35f, z, new Vector3(0.8f, 0.35f, 0.8f), _pot).AddComponent<CapsuleCollider>();
            W(_torus, "Bord du pot", x, 0.7f, z, S(0.8f), _pot, new Vector3(90f, 0f, 0f));
            TubeW("Stipe", _barkL, 0.09f, 0.06f, x, 0.5f, z, x + 0.05f, 1.4f, z, x - 0.05f, 2.2f, z);
            for (int f = 0; f < 9; f++)
            {
                float a = f / 9f * Mathf.PI * 2f;
                for (int i = 1; i < 14; i++)
                {
                    float t = i / 14f;
                    LeafAt(LeafList, _zone.TransformPoint(P(x + Mathf.Cos(a) * t * 1.3f, 2.2f + Mathf.Sin(t * Mathf.PI) * 0.35f - t * t * 0.8f, z + Mathf.Sin(a) * t * 1.3f)), 0.16f * (1.1f - t * 0.6f), Vector3.up);
                }
            }
        }

        static void Bench(float x, float z, float yaw)
        {
            var g = new GameObject("Banc").transform;
            g.SetParent(_zone, false);
            g.localPosition = P(x, 0f, z);
            g.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            for (int i = 0; i < 5; i++) Local(_cube, "Latte", g, new Vector3(0f, 0.45f, -0.2f + i * 0.1f), new Vector3(1.5f, 0.03f, 0.07f), _wood);
            for (int i = 0; i < 3; i++) Local(_cube, "Dossier", g, new Vector3(0f, 0.65f + i * 0.12f, 0.25f), new Vector3(1.5f, 0.05f, 0.03f), _wood);
            foreach (var sx in new[] { -1f, 1f })
            {
                Tube(g, "Pied en fer forgé", new[] { new Vector3(sx * 0.7f, 0f, -0.25f), new Vector3(sx * 0.7f, 0.45f, -0.2f), new Vector3(sx * 0.7f, 0.45f, 0.2f), new Vector3(sx * 0.7f, 0.95f, 0.28f) }, 0.025f, 0.025f, _iron, 14, 6);
                Tube(g, "Pied en fer forgé", new[] { new Vector3(sx * 0.7f, 0f, 0.25f), new Vector3(sx * 0.72f, 0.25f, 0.1f), new Vector3(sx * 0.7f, 0.45f, 0.1f) }, 0.022f, 0.022f, _iron, 10, 6);
            }
            var box = g.gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.45f, 0f);
            box.size = new Vector3(1.5f, 0.9f, 0.6f);
        }

        static void Statue(float x, float z, float yaw)
        {
            var g = new GameObject("Statue couverte de lierre").transform;
            g.SetParent(_zone, false);
            g.localPosition = P(x, 0f, z);
            g.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            Local(_cube, "Socle", g, new Vector3(0f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.9f), _stone);
            Local(_cylinder, "Robe", g, new Vector3(0f, 1.2f, 0f), new Vector3(0.55f, 0.45f, 0.45f), _stone);
            Local(_cone, "Drapé", g, new Vector3(0f, 1.25f, 0f), new Vector3(0.8f, 1f, 0.7f), _stone);
            Bone(g, "Buste", new Vector3(0f, 1.6f, 0f), new Vector3(0f, 2.1f, 0f), 0.25f, _stone);
            Local(_sphere, "Tête", g, new Vector3(0f, 2.35f, 0.02f), new Vector3(0.24f, 0.3f, 0.26f), _stone);
            Bone(g, "Bras levé", new Vector3(-0.15f, 2.0f, 0f), new Vector3(-0.35f, 2.45f, 0.15f), 0.08f, _stone);
            Bone(g, "Bras", new Vector3(0.15f, 2.0f, 0f), new Vector3(0.25f, 1.6f, 0.25f), 0.08f, _stone);
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.2f, 0f);
            col.size = new Vector3(0.9f, 2.4f, 0.9f);
            for (int i = 0; i < 120; i++) LeafAt(IvyList, g.TransformPoint(new Vector3((R() - 0.5f) * 0.8f, 0.6f + R() * 1.9f, (R() - 0.5f) * 0.6f)), 0.08f + R() * 0.05f);
        }

        static void Pond(float x, float z)
        {
            W(_cylinder, "Mare", x, 0.02f, z, new Vector3(5f, 0.03f, 4f), _water, null, false);
            W(_torus, "Bord de la mare", x, 0.05f, z, new Vector3(5f, 4f, 0.6f), _stone, new Vector3(90f, 0f, 0f));
            for (int i = 0; i < 12; i++)
            {
                float px = x + (R() - 0.5f) * 3.6f, pz = z + (R() - 0.5f) * 2.6f;
                W(_cylinder, "Nénuphar", px, 0.06f, pz, new Vector3(0.7f, 0.005f, 0.7f), _lily, null, false);
                if (i % 3 == 0) W(_sphere, "Fleur de nénuphar", px, 0.12f, pz, new Vector3(0.12f, 0.08f, 0.12f), _flowerMats[6], null, false);
            }
            for (int i = 0; i < 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2f, h = 1f + R() * 0.7f;
                Bone(_zone, "Roseau", P(x + Mathf.Cos(a) * 2.65f, 0f, z + Mathf.Sin(a) * 2.1f), P(x + Mathf.Cos(a) * 2.75f, h, z + Mathf.Sin(a) * 2.2f), 0.025f, _reed);
                W(_capsule, "Massette", x + Mathf.Cos(a) * 2.75f, h - 0.15f, z + Mathf.Sin(a) * 2.2f, new Vector3(0.05f, 0.08f, 0.05f), _cattail);
            }
        }

        static void HangingBasket(float x, float z)
        {
            // accrochée sous la verrière (avant : elle s'arrêtait 0,7 m sous le verre et flottait)
            float top = RoofY(x) - 0.05f;
            Bone(_zone, "Chaîne", P(x, top, z), P(x, 4.1f, z), 0.025f, _iron);
            W(_cube, "Crochet", x, top - 0.02f, z, new Vector3(0.12f, 0.04f, 0.12f), _iron, null, false);
            W(_sphere, "Panier suspendu", x, 3.95f, z, new Vector3(0.6f, 0.4f, 0.6f), _brass);
            for (int v = 0; v < 10; v++)
            {
                float a = v / 10f * Mathf.PI * 2f;
                for (int i = 0; i < 9; i++)
                    LeafAt(IvyList, _zone.TransformPoint(P(x + Mathf.Cos(a) * (0.3f + i * 0.02f), 4f - i * 0.13f, z + Mathf.Sin(a) * (0.3f + i * 0.02f))), 0.11f);
            }
        }

        static void Chest(float x, float z, float yaw)
        {
            var g = new GameObject("Coffre").transform;
            g.SetParent(_zone, false);
            g.localPosition = P(x, 0f, z);
            g.localRotation = Quaternion.Euler(0f, -yaw, 0f);
            Local(_cube, "Caisse", g, new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.55f), _wood);
            // Couvercle bombé sur sa charnière (à l'arrière) : il se soulève à l'ouverture.
            var lid = new GameObject("Couvercle (charnière)").transform;
            lid.SetParent(g, false);
            lid.localPosition = new Vector3(0f, 0.6f, -0.275f);
            Local(_cylinder, "Couvercle", lid, new Vector3(0f, 0f, 0.275f), new Vector3(0.55f, 0.45f, 0.55f), _wood, new Vector3(0f, 0f, 90f));
            foreach (var sx in new[] { -0.3f, 0.3f }) Local(_cube, "Cerclage du couvercle", lid, new Vector3(sx, 0.03f, 0.275f), new Vector3(0.06f, 0.3f, 0.58f), _brass);
            Local(_cube, "Serrure", g, new Vector3(0f, 0.35f, 0.28f), new Vector3(0.12f, 0.14f, 0.02f), _brass);
            foreach (var sx in new[] { -0.3f, 0.3f }) Local(_cube, "Cerclage", g, new Vector3(sx, 0.3f, 0f), new Vector3(0.06f, 0.6f, 0.58f), _brass);
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.4f, 0f);
            col.size = new Vector3(0.9f, 0.8f, 0.55f);
            // Vrai coffre à butin (comme aux autres étages).
            var chest = g.gameObject.AddComponent<LootContainer>();
            chest.containerName = "le coffre";
            chest.lid = lid;
            chest.itemPoint = Marker(g, "Intérieur", new Vector3(0f, 0.32f, 0f));
            ContainerList.Add(chest);
        }

        /// <summary>Point vide en coordonnées locales du parent.</summary>
        static Transform Marker(Transform parent, string name, Vector3 local)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = local;
            return t;
        }

        /// <summary>Pivot au sol (plan) tourné vers la direction (dx, dz) du plan.</summary>
        static Transform Facing(string name, float x, float z, float dx, float dz)
        {
            var t = new GameObject(name).transform;
            t.SetParent(_zone, false);
            t.localPosition = P(x, 0f, z);
            t.localRotation = Quaternion.LookRotation(P(dx, 0f, dz));
            return t;
        }

        // ==================================================================
        // Remise du jardinier
        // ==================================================================

        static void BuildShed()
        {
            Zone("Remise du jardinier");
            B("Sol", -26f, -14.2f, -0.2f, 0f, 32f, 46f, _parquet, 2f);
            B("Plafond", -26f, -14.1f, HC, HC + 0.2f, 32f, 46f, _ceil); // finit dans le mur (sinon son bord scintille côté Serre)
            B("Mur", -26.2f, -26f, 0f, HC, 32f, 46f, _wood, 1f);
            B("Mur", -26f, -14.2f, 0f, HC, 31.8f, 32f, _wood, 1f);
            B("Mur", -26f, -14.2f, 0f, HC, 46f, 46.2f, _wood, 1f);
            for (float z = 32.5f; z < 46f; z += 1.4f) B("Planche", -25.99f, -25.94f, 0f, HC, z, z + 0.12f, _woodD, 0f, false);
            B("Mur (au-dessus du muret)", -14.3f, -14f, 1.22f, HC, 32f, DoorZ0, _wood, 1f);
            B("Mur (au-dessus du muret)", -14.3f, -14f, 1.22f, HC, DoorZ1, 46f, _wood, 1f);
            B("Linteau de la porte", -14.3f, -14f, 2.6f, HC, DoorZ0, DoorZ1, _wood, 1f);
            // étagères de pots et de bocaux
            for (int i = 0; i < 3; i++)
            {
                float z = 33.2f + i * 3.6f;
                for (int sh = 0; sh < 4; sh++)
                {
                    B("Étagère", -25.95f, -25.2f, 0.45f + sh * 0.6f, 0.49f + sh * 0.6f, z, z + 2.8f, _wood, 1f, sh == 0);
                    for (int k = 0; k < 4; k++)
                    {
                        float pz = z + 0.35f + k * 0.7f;
                        if (R() < 0.6f)
                        {
                            W(_cylinder, "Pot", -25.55f, 0.6f + sh * 0.6f, pz, new Vector3(0.24f, 0.11f, 0.24f), _pot);
                            if (R() < 0.6f) Cloud(-25.55f, 0.82f + sh * 0.6f, pz, 0.13f, 0.1f, 0.13f, 24, 0.1f);
                        }
                        else W(_cylinder, "Bocal", -25.55f, 0.62f + sh * 0.6f, pz, new Vector3(0.13f, 0.13f, 0.13f), _jar);
                    }
                }
            }
            // établi, semis, outils au mur
            B("Établi", -22f, -18f, 0.86f, 0.92f, 42.2f, 43.8f, _wood, 1f);
            foreach (var (a, b) in new[] { (-21.9f, 42.3f), (-18.1f, 42.3f), (-21.9f, 43.7f), (-18.1f, 43.7f) }) B("Pied", a - 0.05f, a + 0.05f, 0f, 0.86f, b - 0.05f, b + 0.05f, _woodD);
            for (int i = 0; i < 4; i++) W(_cube, "Caisse de semis", -21.2f + i * 0.9f, 0.98f, 43f, new Vector3(0.6f, 0.1f, 0.4f), _soil);
            for (int i = 0; i < 12; i++) W(_sphere, "Pousse", -21.4f + i * 0.3f, 1.06f, 43f + (R() - 0.5f) * 0.2f, S(0.08f), _stem, null, false);
            B("Panneau à outils", -22.5f, -17.5f, 1.3f, 2.6f, 45.94f, 46f, _woodD, 0f, false);
            Tool(-22f, "rateau"); Tool(-21f, "pelle"); Tool(-20f, "faux"); Tool(-19f, "fourche"); Tool(-18.2f, "serpe");
            for (int i = 0; i < 3; i++)
            {
                W(_cylinder, "Sac de terreau", -24.6f + i, 0.35f, 44.9f, new Vector3(0.7f, 0.35f, 0.6f), _sack).AddComponent<CapsuleCollider>();
                W(_sphere, "Haut du sac", -24.6f + i, 0.72f, 44.9f, new Vector3(0.62f, 0.25f, 0.52f), _sack);
            }
            // brouette
            var wb = new GameObject("Brouette").transform;
            wb.SetParent(_zone, false);
            wb.localPosition = P(-17.2f, 0f, 35.5f);
            wb.localRotation = Quaternion.Euler(0f, 30f, 0f);
            Local(_cube, "Caisse", wb, new Vector3(0f, 0.55f, 0f), new Vector3(0.8f, 0.35f, 1.2f), _iron);
            Local(_torus, "Roue", wb, new Vector3(0f, 0.22f, 0.75f), S(0.4f), _iron, new Vector3(0f, 90f, 0f));
            Bone(wb, "Brancard", new Vector3(-0.3f, 0.6f, -0.6f), new Vector3(-0.35f, 0.75f, -1.3f), 0.04f, _wood);
            Bone(wb, "Brancard", new Vector3(0.3f, 0.6f, -0.6f), new Vector3(0.35f, 0.75f, -1.3f), 0.04f, _wood);
            wb.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.8f, 1f, 2f);
            // plantes qui sèchent au plafond
            for (int i = 0; i < 8; i++)
            {
                float x = -24.5f + i * 1.2f;
                Bone(_zone, "Ficelle", P(x, HC, 39.5f), P(x, 2.4f, 39.5f), 0.008f, _wood);
                for (int k = 0; k < 14; k++) LeafAt(DarkLeafList, _zone.TransformPoint(P(x + (R() - 0.5f) * 0.25f, 2.35f - R() * 0.4f, 39.5f + (R() - 0.5f) * 0.25f)), 0.08f);
            }
            Chest(-17f, 33f, 0f);
            Bone(_zone, "Suspension", P(-20f, HC, 39f), P(-20f, 2.85f, 39f), 0.01f, _iron);
            W(_cone, "Abat-jour", -20f, 2.8f, 39f, new Vector3(0.5f, 0.25f, 0.5f), _iron, new Vector3(180f, 0f, 0f));
            W(_sphere, "Ampoule", -20f, 2.7f, 39f, S(0.1f), _bulb, null, false);
            PointLight("Lampe de la remise", -20f, 2.65f, 39f, new Color(1f, 0.69f, 0.38f), 9f, 13f);
            // Deuxième ampoule nue au fond (étagères et placard), et une baladeuse sur l'établi.
            Bone(_zone, "Suspension", P(-23.5f, HC, 35f), P(-23.5f, 2.85f, 35f), 0.01f, _iron);
            W(_sphere, "Ampoule", -23.5f, 2.78f, 35f, S(0.1f), _bulb, null, false);
            PointLight("Ampoule du fond", -23.5f, 2.7f, 35f, new Color(1f, 0.72f, 0.42f), 6f, 9f);
            PointLight("Baladeuse de l'établi", -20f, 1.5f, 43f, new Color(1f, 0.8f, 0.55f), 3f, 5f);
        }

        static void Tool(float x, string kind)
        {
            Bone(_zone, "Manche (" + kind + ")", P(x, 2.5f, 45.9f), P(x, 1.45f, 45.9f), 0.03f, _wood);
            switch (kind)
            {
                case "pelle": W(_cube, "Pelle", x, 1.35f, 45.9f, new Vector3(0.22f, 0.28f, 0.02f), _iron); break;
                case "rateau":
                    W(_cube, "Râteau", x, 1.45f, 45.9f, new Vector3(0.4f, 0.04f, 0.04f), _iron);
                    for (int k = 0; k < 7; k++) W(_cube, "Dent", x - 0.18f + k * 0.06f, 1.39f, 45.9f, new Vector3(0.015f, 0.1f, 0.015f), _iron);
                    break;
                case "fourche": for (int k = 0; k < 3; k++) W(_cube, "Dent", x - 0.06f + k * 0.06f, 1.36f, 45.9f, new Vector3(0.015f, 0.2f, 0.015f), _iron); break;
                case "faux": TubeW("Lame de faux", _iron, 0.02f, 0.008f, x, 2.5f, 45.88f, x + 0.3f, 2.55f, 45.88f, x + 0.55f, 2.4f, 45.88f); break;
                case "serpe": TubeW("Serpe", _iron, 0.018f, 0.006f, x, 1.45f, 45.88f, x + 0.1f, 1.3f, 45.88f, x, 1.22f, 45.88f); break;
            }
        }

        // ==================================================================
        // Labyrinthe de haies
        // ==================================================================

        static readonly List<(float, float, float, float)> Hedges = new()
        {
            (14.4f, 26.2f, 32f, 26.2f), (14.4f, 53.8f, 32f, 53.8f), (31.8f, 26f, 31.8f, 54f), (14.4f, 26f, 14.4f, 37.5f), (14.4f, 41.5f, 14.4f, 54f),
            (17f, 29f, 17f, 36f), (17f, 44f, 17f, 51f), (17f, 29f, 23f, 29f), (20f, 32f, 20f, 40f), (20f, 32f, 28f, 32f), (23f, 35f, 29f, 35f),
            (23f, 35f, 23f, 48f), (17f, 44f, 21f, 44f), (26f, 38f, 26f, 51f), (20f, 48f, 26f, 48f), (29f, 38f, 29f, 45f), (20f, 51f, 29f, 51f), (26f, 41f, 31.8f, 41f),
        };

        static void BuildMaze()
        {
            Zone("Labyrinthe de haies");
            B("Sol de mousse", 14.2f, 32f, -0.2f, 0f, 26f, 54f, _moss, 2.5f);
            const float hh = 2.3f;
            foreach (var (x0, z0, x1, z1) in Hedges)
            {
                float w = Mathf.Max(Mathf.Abs(x1 - x0), 0.8f), d = Mathf.Max(Mathf.Abs(z1 - z0), 0.8f), cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
                B("Haie", cx - w / 2f, cx + w / 2f, 0f, hh, cz - d / 2f, cz + d / 2f, _hedge, 1.2f);
                float len = Mathf.Max(w, d);
                for (int i = 0; i < len * 90; i++)
                {
                    Vector3 p, n;
                    if (R() < 0.25f) { p = new Vector3(cx + (R() - 0.5f) * w, hh + 0.02f, cz + (R() - 0.5f) * d); n = Vector3.up; }
                    else
                    {
                        float sg = R() < 0.5f ? -1f : 1f;
                        if (w > d) { p = new Vector3(cx + (R() - 0.5f) * w, R() * hh, cz + sg * d / 2f); n = new Vector3(0f, 0f, sg); }
                        else { p = new Vector3(cx + sg * w / 2f, R() * hh, cz + (R() - 0.5f) * d); n = new Vector3(sg, 0f, 0f); }
                    }
                    p += n * 0.04f;
                    var wn = P(n);
                    LeafAt(LeafList, _zone.TransformPoint(P(p)), 0.13f + R() * 0.06f, wn);
                    if (R() < 0.05f) FlowerList.Add((_zone.TransformPoint(P(p + n * 0.05f)) + Vector3.down * 0.1f, 0.08f, 1.4f, R() < 0.7f ? 9 : 3));
                }
            }
            // arche d'entrée
            foreach (var z in new[] { 37.5f, 41.5f })
            {
                W(_cylinder, "Pilier", 14.4f, 1.4f, z, new Vector3(0.4f, 1.4f, 0.4f), _stone).AddComponent<CapsuleCollider>();
                W(_sphere, "Boule", 14.4f, 2.95f, z, S(0.4f), _stone);
            }
            TubeW("Arche", _stone, 0.12f, 0.12f, 14.4f, 2.8f, 37.5f, 14.4f, 3.6f, 39.5f, 14.4f, 2.8f, 41.5f);
            Chest(28.4f, 43f, 0f);
            // statue au centre (elle tient une Graine de Lune : voir BuildEndObjective)
            W(_cylinder, "Socle", 24.5f, 0.4f, 44f, new Vector3(1.4f, 0.4f, 1.4f), _stone).AddComponent<CapsuleCollider>();
            W(_cone, "Robe", 24.5f, 1.4f, 44f, new Vector3(0.9f, 1.4f, 0.8f), _stone);
            Bone(_zone, "Buste", P(24.5f, 1.9f, 44f), P(24.5f, 2.4f, 44f), 0.22f, _stone);
            W(_sphere, "Tête", 24.5f, 2.62f, 44f, new Vector3(0.22f, 0.28f, 0.24f), _stone);
            foreach (var sx in new[] { -1f, 1f }) Bone(_zone, "Bras tendu", P(24.5f + sx * 0.14f, 2.3f, 44f), P(24.5f + sx * 0.3f, 2.75f, 44.1f), 0.07f, _stone);
            // lanternes
            foreach (var (x, z) in new[] { (15.6f, 39.5f), (21.5f, 42f), (27.5f, 36.5f), (24.5f, 49.5f), (18.5f, 30.5f) })
            {
                W(_cylinder, "Poteau", x, 0.75f, z, new Vector3(0.06f, 0.75f, 0.06f), _iron);
                W(_cube, "Lanterne", x, 1.6f, z, new Vector3(0.22f, 0.3f, 0.22f), _bulb, null, false);
                W(_cone, "Toit de lanterne", x, 1.83f, z, new Vector3(0.34f, 0.16f, 0.34f), _iron);
                PointLight("Lanterne", x, 1.5f, z, new Color(1f, 0.66f, 0.31f), 1.8f, 6f);
            }
        }

        // ==================================================================
        // La Fleur-Gueule (modèle + animation d'attente, sans IA pour l'instant)
        // ==================================================================

        static void BuildFleurGueule()
        {
            Zone("La Fleur-Gueule (nid)");
            var black = Mat("E5_FG_Noir", new Color(0.02f, 0.015f, 0.015f), 0.7f);
            var tooth = Mat("E5_FG_Dents", new Color(0.85f, 0.8f, 0.69f), 0.6f);
            var sick = Mat("E5_FG_Yeux", new Color(0.78f, 1f, 0.23f), 0.5f, null, 0f, new Color(0.6f, 1f, 0.1f) * 2.5f);
            var stem = Mat("E5_FG_Tige", new Color(0.11f, 0.16f, 0.07f), 0.3f);
            var stemD = Mat("E5_FG_TigeSombre", new Color(0.06f, 0.09f, 0.04f), 0.2f);
            var petal = Mat("E5_FG_Petale", new Color(0.07f, 0.024f, 0.06f), 0.4f, twoSided: true);
            var vein = Mat("E5_FG_Veine", new Color(0.54f, 0.04f, 0.1f), 0.6f, null, 0f, new Color(0.35f, 0f, 0.03f));
            var gums = Mat("E5_FG_Gencives", new Color(0.42f, 0.04f, 0.09f), 0.65f);

            // Dans la scène : seulement le point d'apparition (la fleur est un prefab réseau, créé par Etage5Game).
            var marker = new GameObject(Etage5.Etage5Game.NestMarker).transform;
            marker.SetParent(_zone, false);
            marker.localPosition = P(1.5f, 0f, 50.2f);
            marker.localRotation = Quaternion.Euler(0f, 180f, 0f); // la gueule face à l'entrée de la serre

            // Le prefab : racine réseau (déplacée par le serveur) + « Corps » (tout le visuel, qui s'enfonce sous terre).
            var fleurRoot = new GameObject("Etage5_FleurGueule").transform;
            var root = new GameObject("Corps").transform;
            root.SetParent(fleurRoot, false);

            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f + 0.3f;
                Tube(root, "Racine-patte", new[] { new Vector3(0f, 0.6f, 0f), new Vector3(Mathf.Cos(a) * 0.4f, 0.35f, Mathf.Sin(a) * 0.4f), new Vector3(Mathf.Cos(a) * 0.7f, 0.05f, Mathf.Sin(a) * 0.7f), new Vector3(Mathf.Cos(a) * 0.95f, 0f, Mathf.Sin(a) * 0.95f) }, 0.08f, 0.015f, stemD, 14, 7);
                Spike(root, new Vector3(Mathf.Cos(a) * 0.95f, 0f, Mathf.Sin(a) * 0.95f), new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)), 0.2f, 0.04f, stemD);
            }
            Tube(root, "Tige-corps", new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.08f, 1.3f, -0.1f), new Vector3(0f, 2f, 0.15f), new Vector3(0f, 2.25f, 0.5f) }, 0.2f, 0.12f, stem, 20, 10);
            foreach (var p in new[] { new Vector3(0.14f, 1.1f, 0.12f), new Vector3(-0.15f, 1.4f, 0.1f), new Vector3(0.12f, 1.7f, 0.14f), new Vector3(-0.1f, 1.95f, 0.2f) })
            {
                Local(_sphere, "Orbite", root, p, new Vector3(0.08f, 0.06f, 0.05f), black);
                Local(_sphere, "Œil", root, new Vector3(p.x * 1.05f, p.y, p.z + 0.03f), S(0.03f), sick, null, false);
            }
            for (int i = 0; i < 14; i++)
            {
                float a = R() * Mathf.PI * 2f;
                Spike(root, new Vector3(Mathf.Cos(a) * 0.17f, 0.7f + i * 0.1f, Mathf.Sin(a) * 0.17f), new Vector3(Mathf.Cos(a), 0.3f, Mathf.Sin(a)), 0.12f, 0.025f, stemD);
            }

            var head = new GameObject("Tête").transform;
            head.SetParent(root, false);
            head.localPosition = new Vector3(0f, 2.3f, 0.55f);
            head.localRotation = Quaternion.Euler(70f, 0f, 0f);
            Local(_sphere, "Calice", head, new Vector3(0f, -0.05f, 0f), new Vector3(0.5f, 0.3f, 0.5f), stem);
            var petals = new List<Transform>();
            for (int i = 0; i < 8; i++)
            {
                var around = new GameObject("Pétale").transform;
                around.SetParent(head, false);
                around.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
                var pivot = new GameObject("Pivot").transform;
                pivot.SetParent(around, false);
                petals.Add(pivot);
                Local(_sphere, "Pétale noir", pivot, new Vector3(0f, 0.1f, 0.42f), new Vector3(0.36f, 0.05f, 0.7f), petal, new Vector3(-30f, 0f, 0f));
                Local(_sphere, "Veine", pivot, new Vector3(0f, 0.13f, 0.4f), new Vector3(0.04f, 0.02f, 0.6f), vein, new Vector3(-30f, 0f, 0f), false);
                Spike(pivot, new Vector3(0f, 0.42f, 0.95f), new Vector3(0f, 0.5f, 1f), 0.15f, 0.04f, stemD);
            }
            Local(_sphere, "Gueule", head, new Vector3(0f, 0.02f, 0f), new Vector3(0.55f, 0.22f, 0.55f), gums);
            for (int ring = 0; ring < 3; ring++)
            {
                float r0 = 0.24f - ring * 0.07f;
                int n = 16 - ring * 4;
                for (int i = 0; i < n; i++)
                {
                    float a = i / (float)n * Mathf.PI * 2f + ring * 0.3f;
                    Spike(head, new Vector3(Mathf.Cos(a) * r0, 0.06f - ring * 0.03f, Mathf.Sin(a) * r0), new Vector3(-Mathf.Cos(a) * 0.6f, 1f, -Mathf.Sin(a) * 0.6f), 0.13f - ring * 0.02f, 0.025f, tooth);
                }
            }
            Local(_sphere, "Gorge", head, Vector3.zero, new Vector3(0.16f, 0.1f, 0.16f), black);
            var glowGo = new GameObject("Lueur de la gorge");
            glowGo.transform.SetParent(head, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = new Color(1f, 0.16f, 0.06f); glow.intensity = 1.5f; glow.range = 1.8f;
            foreach (var x in new[] { -1f, 1f })
            {
                Tube(root, "Liane", new[] { new Vector3(x * 0.12f, 1.75f, 0.1f), new Vector3(x * 0.6f, 1.9f, 0.35f), new Vector3(x * 0.85f, 1.4f, 0.65f), new Vector3(x * 0.7f, 1f, 0.95f), new Vector3(x * 0.85f, 0.85f, 1.2f) }, 0.045f, 0.01f, stem, 18, 6);
                Tube(root, "Liane", new[] { new Vector3(x * 0.1f, 1.3f, 0f), new Vector3(x * 0.65f, 1.05f, 0.2f), new Vector3(x * 0.9f, 0.6f, 0.15f), new Vector3(x * 1.1f, 0.5f, 0.5f) }, 0.04f, 0.01f, stemD, 16, 6);
            }
            var idle = root.gameObject.AddComponent<FleurGueuleIdle>();
            idle.head = head;
            idle.petals = petals.ToArray();
            idle.petalAngles = new Vector2(-10f, 20f);
            // Respiration lente et humide (souffle du pack Horror Elements, ralenti), audible près du nid.
            Source(root, new Vector3(0f, 2.1f, 0.4f), HorrorClip("Misc/Misc_breath"), 0.7f, 1.5f, 9f, 0.55f);

            // nid : fleurs noires tout autour
            for (int i = 0; i < 70; i++)
            {
                float a = R() * Mathf.PI * 2f, d = 1.2f + R() * 2.2f;
                Flower(1.5f + Mathf.Cos(a) * d, 0f, 50.2f + Mathf.Sin(a) * d * 0.7f, 0.3f + R() * 0.5f, 1.6f, 7 + i % 3);
            }
            // nuage de pollen (particules)
            var pollenGo = new GameObject("Nuage de pollen");
            pollenGo.transform.SetParent(fleurRoot, false);
            pollenGo.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var ps = pollenGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.startLifetime = 7f; main.startSpeed = 0.06f; main.maxParticles = 400;
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new Color(0.85f, 1f, 0.3f, 0.8f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.prewarm = true;
            var em = ps.emission; em.rateOverTime = 50f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 3f;
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.3f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;
            pollenGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = _pollen;

            // Butte de terre qui avance au sol quand elle voyage sous terre (cachée au départ).
            var mound = new GameObject("Butte de terre").transform;
            mound.SetParent(fleurRoot, false);
            Local(_sphere, "Terre retournée", mound, new Vector3(0f, 0f, 0f), new Vector3(1.3f, 0.35f, 1.6f), _soil);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                Local(_sphere, "Motte", mound, new Vector3(Mathf.Cos(a) * 0.6f, 0.05f, Mathf.Sin(a) * 0.7f), S(0.22f + R() * 0.1f), _soil);
                Spike(mound, new Vector3(Mathf.Cos(a) * 0.3f, 0.1f, Mathf.Sin(a) * 0.3f), new Vector3(Mathf.Cos(a), 1.2f, Mathf.Sin(a)), 0.35f, 0.05f, stemD);
            }
            mound.gameObject.SetActive(false);

            // Réseau, IA, collision, sons.
            fleurRoot.gameObject.AddComponent<Unity.Netcode.NetworkObject>();
            fleurRoot.gameObject.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            var body = fleurRoot.gameObject.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 1.2f, 0.2f);
            body.radius = 0.6f;
            body.height = 2.6f;
            var monster = fleurRoot.gameObject.AddComponent<Etage5.FleurGueuleMonster>();
            monster.body = root;
            monster.idle = idle;
            monster.mound = mound;
            monster.pollen = ps;
            monster.bodyCollider = body;
            monster.voice = fleurRoot.gameObject.AddComponent<AudioSource>();
            monster.voice.playOnAwake = false;
            monster.voice.spatialBlend = 1f;
            monster.voice.minDistance = 3f;
            monster.voice.maxDistance = 35f;
            monster.roarClip = HorrorClip("Misc/Misc_horrific");
            monster.biteClip = HorrorClip("Hits/Hit_Dark");
            // Grondement de la terre pendant qu'elle voyage (sur la racine : la butte est cachée le reste du temps).
            monster.rumble = fleurRoot.gameObject.AddComponent<AudioSource>();
            monster.rumble.clip = HorrorClip("Ambient/Amb_Rumble");
            monster.rumble.loop = true;
            monster.rumble.playOnAwake = false;
            monster.rumble.volume = 0f;
            monster.rumble.spatialBlend = 1f;
            monster.rumble.minDistance = 2f;
            monster.rumble.maxDistance = 22f;
            _fleurPrefab = SaveNetworkPrefab(fleurRoot.gameObject, "Etage5_FleurGueule");
        }

        static Unity.Netcode.NetworkObject _fleurPrefab;

        /// <summary>
        /// Enregistre un objet construit (maillages générés compris) comme prefab réseau dans Etage5/Prefabs,
        /// puis détruit l'original. Les maillages vont dans un fichier à côté (le dossier Meshes est vidé à chaque construction).
        /// </summary>
        static Unity.Netcode.NetworkObject SaveNetworkPrefab(GameObject go, string name)
        {
            CouloirTestBuilder.EnsureFolder(Root, "Prefabs");
            string meshPath = Root + "/Prefabs/" + name + "_Maillages.asset";
            AssetDatabase.DeleteAsset(meshPath);
            bool created = false;
            var seen = new HashSet<Mesh>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh;
                if (m == null || EditorUtility.IsPersistent(m) || !seen.Add(m)) continue;
                if (!created) { AssetDatabase.CreateAsset(m, meshPath); created = true; }
                else AssetDatabase.AddObjectToAsset(m, meshPath);
            }
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, Root + "/Prefabs/" + name + ".prefab");
            Object.DestroyImmediate(go);
            var networkObject = prefab.GetComponent<Unity.Netcode.NetworkObject>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            typeof(Unity.Netcode.NetworkObject).GetMethod("OnValidate", flags)?.Invoke(networkObject, null);
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            return networkObject;
        }

        // ==================================================================
        // Fin du niveau (prévue) : les 3 Graines de Lune et la fontaine
        // ==================================================================

        static void BuildEndObjective()
        {
            Zone("Fin du niveau - Graines de Lune");
            // 1) dans les mains de la statue, au centre du labyrinthe
            Seed("Graine de Lune 1 (labyrinthe)", _zone, P(24.5f, 2.85f, 44.15f), 0);
            // 2) dans la remise, dans le tiroir fermé à clé de l'établi : voir BuildDrawerAndKey (index 1)
            // 3) au cœur du nid de la Fleur-Gueule
            Seed("Graine de Lune 3 (nid de la Fleur-Gueule)", _zone, P(2.6f, 0.25f, 49.2f), 2);

            // La fontaine : on y plante les graines (grande zone d'interaction autour du bassin).
            var hub = new GameObject("Fontaine (planter les graines)");
            hub.transform.SetParent(_zone, false);
            hub.transform.localPosition = P(0f, 0f, 40f);
            var area = hub.AddComponent<CapsuleCollider>();
            area.isTrigger = true;
            area.center = new Vector3(0f, 1.6f, 0f);
            area.radius = 2.6f;
            area.height = 3.4f;
            NavIgnoreList.Add(hub.transform);
            var fountain = hub.AddComponent<Etage5.SeedFountain>();
            var planted = new List<GameObject>();
            for (int i = 0; i < 3; i++)
            {
                float a = i / 3f * Mathf.PI * 2f;
                W(_cylinder, "Emplacement de graine " + (i + 1), Mathf.Cos(a) * 0.55f, 2.53f, 40f + Mathf.Sin(a) * 0.55f, new Vector3(0.18f, 0.02f, 0.18f), _brass);
                var s = W(_sphere, "Graine plantée " + (i + 1), Mathf.Cos(a) * 0.55f, 2.6f, 40f + Mathf.Sin(a) * 0.55f, new Vector3(0.12f, 0.16f, 0.12f), _seed, null, false);
                planted.Add(s);
            }
            fountain.plantedSeeds = planted.ToArray();

            // L'Arbre de Lune : il jaillit de la vasque haute quand la 3e graine est plantée (taille 0 avant).
            var tree = new GameObject("Arbre de Lune").transform;
            tree.SetParent(hub.transform, false);
            tree.localPosition = new Vector3(0f, 2.55f, 0f);
            var moonBark = Mat("E5_EcorceDeLune", new Color(0.55f, 0.65f, 0.8f), 0.6f, null, 0f, new Color(0.15f, 0.25f, 0.45f));
            var moonLeaf = Mat("E5_FeuilleDeLune", new Color(0.7f, 0.9f, 1f), 0.8f, null, 0f, new Color(0.6f, 0.85f, 1.6f));
            Tube(tree, "Tronc de lune", new[] { Vector3.zero, new Vector3(0.1f, 1.2f, 0f), new Vector3(-0.1f, 2.4f, 0.1f), new Vector3(0f, 3.3f, 0f) }, 0.25f, 0.08f, moonBark, 16, 8);
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * Mathf.PI * 2f;
                var tip = new Vector3(Mathf.Cos(a) * 1.8f, 3.6f + (i % 2) * 0.4f, Mathf.Sin(a) * 1.8f);
                Tube(tree, "Branche de lune", new[] { new Vector3(0f, 2.2f + i * 0.15f, 0f), new Vector3(tip.x * 0.5f, tip.y - 0.3f, tip.z * 0.5f), tip }, 0.08f, 0.02f, moonBark, 10, 6);
                for (int k = 0; k < 5; k++)
                    Local(_sphere, "Fleur de lune", tree, tip + new Vector3((R() - 0.5f) * 0.9f, (R() - 0.5f) * 0.6f, (R() - 0.5f) * 0.9f), S(0.18f + R() * 0.15f), moonLeaf, null, false);
            }
            var lights = new List<Light>();
            foreach (var y in new[] { 1.5f, 3.8f })
            {
                var lgo = new GameObject("Lumière de l'Arbre de Lune");
                lgo.transform.SetParent(hub.transform, false);
                lgo.transform.localPosition = new Vector3(0f, 2.55f + y, 0f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point; l.color = new Color(0.55f, 0.75f, 1f); l.intensity = 6f; l.range = 20f; l.shadows = LightShadows.None;
                lights.Add(l);
            }
            fountain.moonTree = tree;
            fountain.treeLights = lights.ToArray();
            fountain.elevatorDoors = _elevatorDoors;
            fountain.audioSource = hub.AddComponent<AudioSource>();
            fountain.audioSource.playOnAwake = false;
            fountain.audioSource.spatialBlend = 0f;
            _fountain = fountain;
        }

        static Etage5.SeedFountain _fountain;

        /// <summary>Graine de Lune ramassable (E) : sphère lumineuse + lueur, numéro « index » pour Etage5Game.</summary>
        static GameObject Seed(string name, Transform parent, Vector3 localPos, int index)
        {
            var go = Local(_sphere, name, parent, localPos, new Vector3(0.12f, 0.16f, 0.12f), _seed, null, false);
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 1.4f; // la graine est petite : on l'attrape facilement
            var lgo = new GameObject("Lueur");
            lgo.transform.SetParent(go.transform, false);
            lgo.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(0.6f, 0.8f, 1f); l.intensity = 1.2f; l.range = 2.5f; l.shadows = LightShadows.None;
            go.AddComponent<Etage5.MoonSeed>().index = index;
            return go;
        }

        // ==================================================================
        // L'Orangerie (au nord de la serre) et la Bibliothèque botanique (à l'ouest de l'orangerie)
        // ==================================================================

        static void BuildOrangerie()
        {
            Zone("L'Orangerie");
            var orange = Mat("E5_Orange", new Color(0.95f, 0.5f, 0.08f), 0.45f);
            B("Sol", -14f, 14f, -0.2f, 0f, 54.2f, 80f, _tile, 2f);
            B("Plafond", -14f, 14f, HO, HO + 0.2f, 54f, 80.2f, _ceil);
            // Grands murs de pierre, porte vers la bibliothèque à l'ouest.
            B("Mur", 14f, 14.2f, 0f, HO, 54f, 80.2f, _stone, 1.5f);
            B("Mur", -14f, 14f, 0f, HO, 80f, 80.2f, _stone, 1.5f);
            B("Mur", -14.2f, -14f, 0f, HO, 54.2f, LibDoorZ0, _stone, 1.5f);
            B("Mur", -14.2f, -14f, 0f, HO, LibDoorZ1, 80.2f, _stone, 1.5f);
            B("Linteau", -14.2f, -14f, 2.6f, HO, LibDoorZ0, LibDoorZ1, _stone, 1.5f);
            B("Seuil en pierre", -14.25f, -13.95f, -0.2f, 0.01f, LibDoorZ0, LibDoorZ1, _stone, 1f);
            // Au-dessus du passage depuis la serre : le muret est ouvert, on ferme le haut.
            B("Linteau du passage", -1.6f, 1.6f, 2.6f, HO, 54f, 54.2f, _stone, 1.5f);
            B("Seuil en pierre", -1.6f, 1.6f, -0.2f, 0.01f, 53.95f, 54.25f, _stone, 1f);
            // Hautes fenêtres en arc (la nuit derrière), sur les murs nord et est.
            for (float x = -10f; x <= 10f; x += 5f)
            {
                B("Fenêtre", x - 1f, x + 1f, 1.2f, 4.2f, 79.95f, 80f, _glass, 0f, false);
                B("Meneau", x - 0.04f, x + 0.04f, 1.2f, 4.2f, 79.9f, 79.95f, _iron, 0f, false);
                TubeW("Arc de fenêtre", _iron, 0.04f, 0.04f, x - 1f, 4.2f, 79.92f, x, 4.8f, 79.92f, x + 1f, 4.2f, 79.92f);
            }
            for (float z = 59f; z <= 76f; z += 5.5f)
            {
                B("Fenêtre", 13.95f, 14f, 1.2f, 4.2f, z - 1f, z + 1f, _glass, 0f, false);
                TubeW("Arc de fenêtre", _iron, 0.04f, 0.04f, 13.92f, 4.2f, z - 1f, 13.92f, 4.8f, z, 13.92f, 4.2f, z + 1f);
            }
            // Deux longs bassins de nénuphars le long de l'allée centrale.
            foreach (var sx in new[] { -1f, 1f })
            {
                float x0 = sx * 3f, x1 = sx * 7f;
                B("Bord du bassin", Mathf.Min(x0, x1), Mathf.Max(x0, x1), 0f, 0.45f, 58f, 59f, _stone, 1f);
                B("Bord du bassin", Mathf.Min(x0, x1), Mathf.Max(x0, x1), 0f, 0.45f, 75f, 76f, _stone, 1f);
                B("Bord du bassin", Mathf.Min(x0, x1), Mathf.Min(x0, x1) + 0.5f, 0f, 0.45f, 59f, 75f, _stone, 1f);
                B("Bord du bassin", Mathf.Max(x0, x1) - 0.5f, Mathf.Max(x0, x1), 0f, 0.45f, 59f, 75f, _stone, 1f);
                B("Eau", Mathf.Min(x0, x1) + 0.5f, Mathf.Max(x0, x1) - 0.5f, 0f, 0.3f, 59f, 75f, _water, 0f);
                for (int i = 0; i < 10; i++)
                    W(_cylinder, "Nénuphar", sx * (3.8f + R() * 2.4f), 0.31f, 59.6f + R() * 14.8f, new Vector3(0.6f, 0.004f, 0.6f), _lily, null, false);
            }
            // Orangers en caisses (rangées à l'ouest et à l'est), oranges dans le feuillage.
            foreach (var x in new[] { -11f, 11f })
                for (float z = 58f; z <= 77f; z += 4.75f)
                {
                    B("Caisse d'oranger", x - 0.55f, x + 0.55f, 0f, 0.8f, z - 0.55f, z + 0.55f, _wood, 1f);
                    TubeW("Tronc d'oranger", _bark, 0.1f, 0.06f, x, 0.8f, z, x + 0.1f, 1.6f, z, x - 0.05f, 2.2f, z);
                    Cloud(x, 2.7f, z, 0.9f, 0.7f, 0.9f, 260, 0.2f);
                    for (int k = 0; k < 9; k++)
                        W(_sphere, "Orange", x + (R() - 0.5f) * 1.5f, 2.2f + R() * 1f, z + (R() - 0.5f) * 1.5f, S(0.09f), orange);
                }
            // Au centre : la table du jardinier en chef (semis, carnet), un banc, une statue.
            B("Grande table", -1.2f, 1.2f, 0.78f, 0.84f, 65f, 69f, _wood, 1f);
            foreach (var (a, b) in new[] { (-1.1f, 65.1f), (1.1f, 65.1f), (-1.1f, 68.9f), (1.1f, 68.9f) }) B("Pied", a - 0.05f, a + 0.05f, 0f, 0.78f, b - 0.05f, b + 0.05f, _woodD);
            for (int i = 0; i < 5; i++) W(_cube, "Plateau de semis", 0f, 0.89f, 65.6f + i * 0.7f, new Vector3(0.7f, 0.1f, 0.5f), _soil);
            for (int i = 0; i < 20; i++) W(_sphere, "Pousse", (R() - 0.5f) * 0.6f, 0.97f, 65.5f + R() * 3.5f, S(0.06f), _stem, null, false);
            Statue(0f, 78.6f, 180f);
            Bench(-8.8f, 66.5f, 90f); Bench(8.8f, 66.5f, -90f);
            Chest(12.6f, 78.6f, 90f);
            Cloud(0f, 0.6f, 56.5f, 0.9f, 0.5f, 0.6f, 140, 0.2f);
            // Lumières : lanternes suspendues et brume au sol.
            foreach (var (x, z) in new[] { (-6f, 61f), (6f, 61f), (-6f, 72f), (6f, 72f) })
            {
                Bone(_zone, "Chaîne", P(x, HO, z), P(x, HO - 1.3f, z), 0.025f, _iron);
                W(_cube, "Lanterne", x, HO - 1.5f, z, new Vector3(0.3f, 0.4f, 0.3f), _bulb, null, false);
                PointLight("Lanterne de l'orangerie", x, HO - 1.7f, z, new Color(1f, 0.7f, 0.4f), 14f, 14f);
            }
            for (int i = 0; i < 10; i++)
            {
                float sz = 4f + R() * 3f;
                W(_quad, "Brume", (R() - 0.5f) * 24f, 0.3f + R() * 0.3f, 56f + R() * 22f, new Vector3(sz, sz, 1f), _mist, new Vector3(90f, 0f, 0f), false);
            }
        }

        static void BuildLibrary()
        {
            Zone("La Bibliothèque botanique");
            Material[] covers =
            {
                Mat("E5_Reliure1", new Color(0.35f, 0.08f, 0.06f), 0.3f), Mat("E5_Reliure2", new Color(0.1f, 0.2f, 0.12f), 0.3f),
                Mat("E5_Reliure3", new Color(0.12f, 0.12f, 0.25f), 0.3f), Mat("E5_Reliure4", new Color(0.45f, 0.32f, 0.15f), 0.3f),
                Mat("E5_Reliure5", new Color(0.2f, 0.13f, 0.08f), 0.3f),
            };
            var paper = Mat("E5_Herbier", new Color(0.86f, 0.8f, 0.64f), 0.1f);
            B("Sol", -32f, -14.2f, -0.2f, 0f, 58f, 76f, _parquet, 2f);
            B("Plafond", -32.2f, -14.1f, HL, HL + 0.2f, 57.8f, 76.2f, _ceil); // finit dans le mur (sinon son bord scintille côté Orangerie)
            B("Mur", -32.2f, -32f, 0f, HL, 57.8f, 76.2f, _wall, 1.2f);
            B("Mur", -32f, -14.2f, 0f, HL, 76f, 76.2f, _wall, 1.2f);
            B("Mur", -32f, -14.2f, 0f, HL, 57.8f, 58f, _wall, 1.2f);
            DoubleDoor("la bibliothèque", -14.1f, LibDoorZ0, LibDoorZ1);

            // Rayonnages pleins de livres le long des murs ouest et nord.
            void Shelf(float x0, float x1, float z0, float z1, bool alongX)
            {
                B("Rayonnage", x0, x1, 0f, 3.3f, z0, z1, _woodD, 1f);
                float len = alongX ? x1 - x0 : z1 - z0;
                for (int s = 0; s < 6; s++)
                {
                    float y = 0.15f + s * 0.52f;
                    for (float t = 0.05f; t < len - 0.15f;)
                    {
                        float bw = 0.12f + R() * 0.3f, bh = 0.26f + R() * 0.14f;
                        if (t + bw > len - 0.05f) break;
                        var mat = covers[(int)(R() * covers.Length)];
                        if (alongX) B("Livres", x0 + t, x0 + t + bw, y, y + bh, z0 - 0.04f, z0 - 0.02f + 0.0f, mat, 0f, false);
                        else B("Livres", x1 + 0.02f, x1 + 0.04f, y, y + bh, z0 + t, z0 + t + bw, mat, 0f, false);
                        t += bw + (R() < 0.1f ? 0.2f : 0.01f);
                    }
                }
            }
            for (float z = 59f; z < 74f; z += 3.2f) Shelf(-32f, -31.55f, z, z + 3f, false);
            for (float x = -31f; x < -16f; x += 3.2f) Shelf(x, x + 3f, 75.55f, 76f, true);
            // Tables d'herbiers (plantes séchées sous verre), bureau de lecture (la clé du tiroir de la remise y traîne).
            foreach (var z in new[] { 61f, 70f })
            {
                B("Table d'herbiers", -27f, -21f, 0.76f, 0.82f, z, z + 1.4f, _wood, 1f);
                foreach (var (a, b) in new[] { (-26.9f, z + 0.1f), (-21.1f, z + 0.1f), (-26.9f, z + 1.3f), (-21.1f, z + 1.3f) }) B("Pied", a - 0.05f, a + 0.05f, 0f, 0.76f, b - 0.05f, b + 0.05f, _woodD);
                for (int i = 0; i < 6; i++)
                {
                    float x = -26.4f + i * 0.95f;
                    B("Planche d'herbier", x - 0.35f, x + 0.35f, 0.82f, 0.84f, z + 0.25f, z + 1.15f, paper, 0f, false);
                    for (int k = 0; k < 6; k++)
                        LeafAt(DarkLeafList, _zone.TransformPoint(P(x + (R() - 0.5f) * 0.4f, 0.85f, z + 0.4f + R() * 0.6f)), 0.07f, Vector3.up);
                }
            }
            B("Bureau de lecture", -19.6f, -17.4f, 0.74f, 0.8f, 66f, 67.2f, _woodD, 1f);
            foreach (var (a, b) in new[] { (-19.5f, 66.1f), (-17.5f, 66.1f), (-19.5f, 67.1f), (-17.5f, 67.1f) }) B("Pied", a - 0.05f, a + 0.05f, 0f, 0.74f, b - 0.05f, b + 0.05f, _woodD);
            W(_cube, "Livre ouvert", -18.9f, 0.81f, 66.6f, new Vector3(0.45f, 0.02f, 0.32f), paper);
            W(_cylinder, "Pied de lampe", -17.8f, 0.95f, 66.9f, new Vector3(0.05f, 0.15f, 0.05f), _brass);
            W(_cone, "Abat-jour vert", -17.8f, 1.18f, 66.9f, new Vector3(0.3f, 0.16f, 0.3f), Mat("E5_AbatJourVert", new Color(0.1f, 0.35f, 0.15f), 0.6f));
            PointLight("Lampe de bureau", -17.8f, 1.05f, 66.9f, new Color(1f, 0.8f, 0.5f), 1.4f, 4f);
            // Globe, échelle de bibliothèque, fauteuil.
            W(_sphere, "Globe", -29.5f, 1.1f, 66.5f, S(0.5f), Mat("E5_Globe", new Color(0.55f, 0.48f, 0.3f), 0.5f));
            W(_cylinder, "Pied du globe", -29.5f, 0.42f, 66.5f, new Vector3(0.08f, 0.42f, 0.08f), _woodD).AddComponent<CapsuleCollider>();
            foreach (var dz in new[] { -0.25f, 0.25f }) Bone(_zone, "Montant d'échelle", P(-31.2f, 0f, 64f + dz), P(-31.5f, 3.2f, 64f + dz), 0.03f, _wood);
            for (int i = 1; i < 10; i++) Bone(_zone, "Barreau", P(-31.2f - i * 0.03f, i * 0.32f, 63.75f), P(-31.2f - i * 0.03f, i * 0.32f, 64.25f), 0.02f, _wood);
            Chest(-30.8f, 59.2f, 90f);
            foreach (var (x, z) in new[] { (-27f, 62f), (-27f, 72f), (-20f, 70f) })
                PointLight("Lustre de la bibliothèque", x, HL - 0.5f, z, new Color(1f, 0.74f, 0.45f), 9f, 11f);
            // Clair de lune sur les rayonnages (lumière froide, sans ombre).
            PointLight("Clair de lune", -23f, HL - 0.3f, 66f, new Color(0.55f, 0.65f, 0.9f), 1.5f, 14f);
        }

        // ==================================================================
        // Éléments de jeu : cachettes, porte de la remise, tiroir à clé
        // (les mêmes composants qu'aux autres étages ; ils marcheront une fois l'étage intégré au jeu)
        // ==================================================================

        static void BuildHidingSpots()
        {
            Zone("Cachettes");

            // 1) Serre : vieux tronc creux, l'ouverture tournée vers l'allée.
            var trunk = Facing("Cachette - tronc creux", 10f, 37f, -1f, 0f);
            Tube(trunk, "Tronc creux", new[] { new Vector3(0f, -0.05f, 0f), new Vector3(0.05f, 1.2f, -0.05f), new Vector3(-0.08f, 2.6f, 0.05f), new Vector3(0.1f, 3.6f, 0f) }, 0.95f, 0.5f, _bark, 16, 12);
            Local(_capsule, "Creux (noir)", trunk, new Vector3(0f, 0.95f, 0.82f), new Vector3(0.75f, 0.85f, 0.2f), Mat("E5_Creux", new Color(0.01f, 0.008f, 0.005f), 0f));
            Tube(trunk, "Bord du creux", new[] { new Vector3(-0.38f, 0.1f, 0.86f), new Vector3(-0.42f, 1.0f, 0.9f), new Vector3(0f, 1.85f, 0.92f), new Vector3(0.42f, 1.0f, 0.9f), new Vector3(0.38f, 0.1f, 0.86f) }, 0.07f, 0.07f, _barkL, 20, 6);
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * Mathf.PI * 2f + 0.4f;
                Tube(trunk, "Racine", new[] { new Vector3(Mathf.Cos(a) * 0.7f, 0.35f, Mathf.Sin(a) * 0.7f), new Vector3(Mathf.Cos(a) * 1.2f, 0.1f, Mathf.Sin(a) * 1.2f), new Vector3(Mathf.Cos(a) * 1.7f, 0f, Mathf.Sin(a) * 1.7f) }, 0.16f, 0.04f, _bark, 10, 6);
            }
            Tube(trunk, "Branche morte", new[] { new Vector3(0.1f, 3.4f, 0f), new Vector3(0.6f, 4.1f, 0.2f), new Vector3(1.1f, 4.4f, 0.1f) }, 0.15f, 0.04f, _barkL, 10, 6);
            for (int i = 0; i < 160; i++)
                LeafAt(IvyList, trunk.TransformPoint(new Vector3((R() - 0.5f) * 1.6f, R() * 3.4f, (R() - 0.5f) * 1.6f)), 0.1f + R() * 0.06f);
            var trunkCol = trunk.gameObject.AddComponent<CapsuleCollider>();
            trunkCol.center = new Vector3(0f, 1.8f, 0f);
            trunkCol.radius = 0.9f;
            trunkCol.height = 3.6f;
            Hide(trunk, "le tronc creux", "Se glisser dans le tronc creux", 0.75f, 1.6f);

            // 2) Serre : grand buisson creux (on se faufile dedans).
            var bush = Facing("Cachette - grand buisson", 7.6f, 52.4f, 0f, -1f);
            Cloud(7.6f, 1.05f, 52.4f, 1.45f, 1.05f, 1.45f, 1100, 0.24f);
            Cloud(7.0f, 1.9f, 52.9f, 0.9f, 0.6f, 0.9f, 300, 0.22f, true);
            var bushCol = bush.gameObject.AddComponent<CapsuleCollider>();
            bushCol.center = new Vector3(0f, 1.1f, 0f);
            bushCol.radius = 1.2f;
            bushCol.height = 2.4f;
            Hide(bush, "le grand buisson", "Se faufiler dans le buisson", 1.25f, 2.1f);

            // 3) Remise : placard à balais à deux portes, contre le mur sud.
            var cupboard = Facing("Cachette - placard de la remise", -21.5f, 32.35f, 0f, 1f);
            var body = Local(_cube, "Placard", cupboard, new Vector3(0f, 1.05f, 0f), new Vector3(1.2f, 2.1f, 0.6f), _woodD);
            body.AddComponent<BoxCollider>();
            Local(_cube, "Corniche du placard", cupboard, new Vector3(0f, 2.13f, 0.02f), new Vector3(1.3f, 0.06f, 0.66f), _wood);
            Transform firstDoor = null;
            foreach (var side in new[] { -1f, 1f })
            {
                var hinge = new GameObject(side < 0f ? "Porte gauche (gond)" : "Porte droite (gond)").transform;
                hinge.SetParent(cupboard, false);
                hinge.localPosition = new Vector3(side * 0.6f, 0f, 0.31f);
                hinge.localRotation = Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f);
                // Le battant droit est retourné (gond à droite) : sa face avant est vers -z local.
                float front = side < 0f ? 1f : -1f;
                Local(_cube, "Battant", hinge, new Vector3(0.3f, 1.05f, 0f), new Vector3(0.58f, 2.0f, 0.03f), _wood);
                for (int k = 0; k < 6; k++) Local(_cube, "Fente", hinge, new Vector3(0.3f, 1.35f + k * 0.08f, 0.017f * front), new Vector3(0.4f, 0.02f, 0.005f), _woodD, null, false);
                Local(_sphere, "Bouton", hinge, new Vector3(0.52f, 1.05f, 0.03f * front), S(0.04f), _brass);
                firstDoor ??= hinge;
            }
            var cupSpot = Hide(cupboard, "le placard", null, 0.36f, 0.95f, body.transform);
            cupSpot.door = firstDoor;
            cupSpot.doorOpenEuler = new Vector3(0f, -100f, 0f);

            // 4) Labyrinthe : une niche taillée dans la haie (côté est), à l'abri des regards.
            const float hh = 2.3f;
            HedgeBlock(30.2f, 31.4f, 0f, hh, 27.9f, 28.3f);
            HedgeBlock(30.2f, 31.4f, 0f, hh, 29.9f, 30.3f);
            HedgeBlock(30.2f, 31.4f, 1.95f, hh, 28.3f, 29.9f);
            var niche = Facing("Cachette - niche dans la haie", 30.85f, 29.1f, -1f, 0f);
            var trigger = niche.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.95f, 0f);
            trigger.size = new Vector3(1.5f, 1.9f, 1.1f);
            NavIgnoreList.Add(niche);
            Hide(niche, "la niche de la haie", "Se blottir dans la niche", 0.45f, 1.1f);
        }

        /// <summary>Ajoute la cachette au pivot (face vers l'extérieur) : intérieur, vue par l'ouverture, sortie.</summary>
        static HidingSpot Hide(Transform pivot, string name, string prompt, float view, float exit, Transform holder = null)
        {
            var spot = (holder != null ? holder : pivot).gameObject.AddComponent<HidingSpot>();
            spot.spotName = name;
            spot.prompt = prompt;
            spot.hidePoint = Marker(pivot, "Intérieur", Vector3.zero);
            spot.viewPoint = Marker(pivot, "Vue", new Vector3(0f, 1.5f, view));
            spot.exitPoint = Marker(pivot, "Sortie", new Vector3(0f, 0f, exit));
            HidingList.Add(spot);
            return spot;
        }

        /// <summary>Bloc de haie (coordonnées du plan) couvert de feuilles.</summary>
        static void HedgeBlock(float x0, float x1, float y0, float y1, float z0, float z1)
        {
            B("Haie (niche)", x0, x1, y0, y1, z0, z1, _hedge, 1.2f);
            float w = x1 - x0, d = z1 - z0, h = y1 - y0;
            for (int i = 0; i < (w + d) * h * 45f; i++)
            {
                var p = new Vector3(x0 + R() * w, y0 + R() * h, z0 + R() * d);
                int face = (int)(R() * 4f);
                Vector3 n;
                if (face == 0) { p.x = x0 - 0.04f; n = Vector3.left; }
                else if (face == 1) { p.x = x1 + 0.04f; n = Vector3.right; }
                else if (face == 2) { p.z = z0 - 0.04f; n = Vector3.back; }
                else { p.z = z1 + 0.04f; n = Vector3.forward; }
                LeafAt(LeafList, _zone.TransformPoint(P(p)), 0.13f + R() * 0.06f, P(n));
            }
        }

        /// <summary>Porte à deux battants entre la serre et la remise (dans le passage du muret).</summary>
        static void BuildShedDoor()
        {
            Zone("Porte de la remise");
            DoubleDoor("la remise", -14.1f, DoorZ0, DoorZ1);
        }

        /// <summary>
        /// Porte à deux battants dans un mur orienté nord-sud (plan x = « x », entre z0 et z1),
        /// qui s'ouvre vers l'ouest du plan (la remise, la bibliothèque).
        /// </summary>
        static void DoubleDoor(string roomName, float x, float z0, float z1)
        {
            float width = (z1 - z0) / 2f - 0.01f;
            foreach (var (z, dz, open) in new[] { (z0, 1f, 90f), (z1, -1f, -90f) })
            {
                var pivot = Facing("Porte de " + roomName + (dz > 0f ? " (battant sud)" : " (battant nord)"), x, z, 0f, dz);
                var leaf = Local(_cube, "Battant", pivot, new Vector3(0f, 1.25f, width / 2f), new Vector3(0.06f, 2.5f, width), _wood);
                leaf.AddComponent<BoxCollider>();
                Local(_cube, "Vitre du battant", pivot, new Vector3(0f, 1.85f, width / 2f), new Vector3(0.07f, 0.8f, width - 0.4f), _glass, null, false);
                foreach (var y in new[] { 0.12f, 1.4f, 2.42f }) Local(_cube, "Traverse", pivot, new Vector3(0f, y, width / 2f), new Vector3(0.075f, 0.08f, width), _woodD);
                Local(_cube, "Poignée", pivot, new Vector3(0f, 1.05f, width - 0.12f), new Vector3(0.12f, 0.04f, 0.04f), _brass);
                var door = pivot.gameObject.AddComponent<HotelRoomDoor>();
                door.roomName = roomName;
                door.openEuler = new Vector3(0f, open, 0f); // les battants s'ouvrent vers la remise
                var audio = pivot.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 1f;
                audio.minDistance = 1.5f;
                audio.maxDistance = 15f;
                door.audioSource = audio;
                DoorList.Add(door);
                NavIgnoreList.Add(pivot); // les monstres passent les portes (elles s'ouvrent)
            }
        }

        /// <summary>
        /// Tiroir fermé à clé sous l'établi de la remise (Graine de Lune 2 dedans) et sa clé,
        /// oubliée sur le bureau de la bibliothèque botanique.
        /// </summary>
        static void BuildDrawerAndKey()
        {
            Zone("Tiroir de l'établi et sa clé");
            B("Caisson du tiroir", -20.48f, -19.52f, 0.66f, 0.86f, 42.25f, 43.75f, _woodD, 0f, false);
            var root = new GameObject("Tiroir fermé à clé").transform;
            root.SetParent(_zone, false);
            root.localPosition = P(-20f, 0.76f, 42.2f);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.9f, 0.2f, 0.12f);
            var slide = new GameObject("Tiroir (coulissant)").transform;
            slide.SetParent(root, false);
            Local(_cube, "Façade", slide, new Vector3(0f, 0f, -0.02f), new Vector3(0.9f, 0.18f, 0.03f), _wood);
            Local(_cube, "Fond du tiroir", slide, new Vector3(0f, -0.08f, 0.7f), new Vector3(0.84f, 0.02f, 1.4f), _woodD);
            foreach (var sx in new[] { -0.41f, 0.41f }) Local(_cube, "Côté du tiroir", slide, new Vector3(sx, -0.02f, 0.7f), new Vector3(0.02f, 0.12f, 1.4f), _woodD);
            Local(_cube, "Serrure", slide, new Vector3(0f, 0.02f, -0.04f), new Vector3(0.06f, 0.06f, 0.01f), _brass);
            Local(_cube, "Trou de serrure", slide, new Vector3(0f, 0.02f, -0.046f), new Vector3(0.01f, 0.025f, 0.004f), _eyeB, null, false);
            Local(_cube, "Poignée", slide, new Vector3(0f, -0.04f, -0.05f), new Vector3(0.22f, 0.025f, 0.03f), _brass);
            Seed("Graine de Lune 2 (remise)", slide, new Vector3(0.1f, -0.01f, 0.45f), 1).GetComponent<SphereCollider>().radius = 0.8f;
            var drawer = root.gameObject.AddComponent<LockedDrawer>();
            drawer.keyId = "etabli";
            drawer.drawerName = "le tiroir de l'établi";
            drawer.drawer = slide;
            drawer.openOffset = new Vector3(0f, 0f, -0.45f);
            drawer.audioSource = root.gameObject.AddComponent<AudioSource>();
            drawer.audioSource.playOnAwake = false;
            drawer.audioSource.spatialBlend = 1f;

            // La clé, oubliée sur le bureau de lecture de la bibliothèque (à l'autre bout de l'étage).
            var key = new GameObject("Clé de l'établi (bureau de la bibliothèque)").transform;
            key.SetParent(_zone, false);
            key.localPosition = P(-18.2f, 0.81f, 66.45f);
            key.localRotation = Quaternion.Euler(0f, 35f, 0f);
            Local(_torus, "Anneau", key, Vector3.zero, S(0.06f), _brass, new Vector3(90f, 0f, 0f));
            Local(_cube, "Tige", key, new Vector3(0f, 0f, 0.075f), new Vector3(0.012f, 0.012f, 0.1f), _brass);
            Local(_cube, "Panneton", key, new Vector3(0.014f, 0f, 0.11f), new Vector3(0.018f, 0.01f, 0.025f), _brass);
            Local(_cube, "Panneton", key, new Vector3(0.012f, 0f, 0.085f), new Vector3(0.014f, 0.01f, 0.012f), _brass);
            var keyCol = key.gameObject.AddComponent<BoxCollider>();
            keyCol.isTrigger = true;
            keyCol.size = new Vector3(0.35f, 0.2f, 0.35f);
            var pickup = key.gameObject.AddComponent<DrawerKey>();
            pickup.keyId = "etabli";
            pickup.keyName = "la petite clé rouillée";
        }

        // ==================================================================
        // Sons d'ambiance (fichiers générés une fois dans Etage5/Sons + sons du pack Horror Elements)
        // ==================================================================

        static AudioClip HorrorClip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Horror Elements/" + path + ".wav");

        /// <summary>Source 3D en boucle (rien si le son manque).</summary>
        static AudioSource Source(Transform parent, Vector3 local, AudioClip clip, float volume, float min, float max, float pitch)
        {
            if (clip == null) return null;
            var go = new GameObject("Son - " + clip.name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var s = go.AddComponent<AudioSource>();
            s.clip = clip;
            s.loop = true;
            s.playOnAwake = true;
            s.volume = volume;
            s.pitch = pitch;
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = min;
            s.maxDistance = max;
            s.dopplerLevel = 0f;
            return s;
        }

        static void BuildAmbience()
        {
            Zone("Ambiance sonore");
            CouloirTestBuilder.EnsureFolder(Root, "Sons");
            var crickets = SaveWav("Grillons", Crickets(8f));
            var wind = SaveWav("Vent", Wind(12f));
            var water = SaveWav("Fontaine", Fountain(6f));
            // Grillons cachés dans les massifs (chaque source un peu décalée pour ne pas chanter en chœur).
            foreach (var (x, z, pitch) in new[] { (-9f, 31f, 1f), (9f, 33f, 1.06f), (-8f, 50f, 0.95f), (10f, 47f, 1.1f) })
                Source(_zone, P(x, 0.4f, z), crickets, 0.45f, 2f, 16f, pitch);
            Source(_zone, P(0f, 6f, 40f), wind, 0.35f, 8f, 32f, 1f);
            Source(_zone, P(0f, 1.2f, 40f), water, 0.6f, 1.5f, 12f, 1f);
        }

        const int AudioRate = 22050;

        /// <summary>Écrit un .wav 16 bits mono dans Etage5/Sons et le renvoie importé.</summary>
        static AudioClip SaveWav(string name, float[] data)
        {
            string path = Root + "/Sons/" + name + ".wav";
            string full = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, path);
            using (var w = new System.IO.BinaryWriter(System.IO.File.Create(full)))
            {
                int bytes = data.Length * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes);
                w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(AudioRate); w.Write(AudioRate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (var v in data) w.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32000f));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        /// <summary>Boucle sans raccord : la fin se fond dans le début (longueur finale = seconds).</summary>
        static float[] Loop(float[] raw, int fade)
        {
            int n = raw.Length - fade;
            var data = new float[n];
            System.Array.Copy(raw, data, n);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] = raw[i] * k + raw[n + i] * (1f - k);
            }
            float peak = 0.0001f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            for (int i = 0; i < n; i++) data[i] /= peak;
            return data;
        }

        /// <summary>Grillons : trains de 3-4 stridulations aiguës (≈ 4-5 kHz), plusieurs insectes décalés, plus un chœur lointain.</summary>
        static float[] Crickets(float seconds)
        {
            var rng = new System.Random(5);
            int fade = AudioRate / 2, n = Mathf.RoundToInt(seconds * AudioRate) + fade;
            var raw = new float[n];
            for (int c = 0; c < 6; c++)
            {
                float f = 4100f + (float)rng.NextDouble() * 900f, amp = c < 3 ? 0.5f + (float)rng.NextDouble() * 0.4f : 0.12f;
                float period = 0.7f + (float)rng.NextDouble() * 0.6f, offset = (float)rng.NextDouble() * period;
                int pulses = 3 + rng.Next(2);
                float pulseRate = 28f + (float)rng.NextDouble() * 8f;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)AudioRate;
                    float train = (t + offset) % period;
                    if (train > pulses / pulseRate) continue;
                    float ph = train * pulseRate % 1f;
                    float env = ph < 0.55f ? Mathf.Sin(Mathf.PI * ph / 0.55f) : 0f;
                    raw[i] += amp * env * Mathf.Sin(2f * Mathf.PI * f * t) * (0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * f * 0.5f * t));
                }
            }
            var data = Loop(raw, fade);
            for (int i = 0; i < data.Length; i++) data[i] *= 0.55f;
            return data;
        }

        /// <summary>Vent léger : bruit grave filtré qui monte et descend, et un léger sifflement dans la verrière.</summary>
        static float[] Wind(float seconds)
        {
            var rng = new System.Random(9);
            int fade = AudioRate, n = Mathf.RoundToInt(seconds * AudioRate) + fade;
            var raw = new float[n];
            float lp = 0f, lp2 = 0f, bp1 = 0f, bp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)AudioRate;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp += (white - lp) * 0.02f;
                lp2 += (lp - lp2) * 0.05f;
                float gust = 0.55f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 7f) + 0.15f * Mathf.Sin(2f * Mathf.PI * t / 3.1f + 1f);
                // sifflement : résonateur qui glisse doucement autour de 500-700 Hz
                float freq = 600f + 100f * Mathf.Sin(2f * Mathf.PI * t / 5f);
                float k = 2f * Mathf.Sin(Mathf.PI * freq / AudioRate);
                bp1 += k * (white * 0.05f - bp1 - 0.02f * bp2);
                bp2 += k * bp1;
                raw[i] = lp2 * 6f * gust + bp2 * 0.6f * gust * gust;
            }
            var data = Loop(raw, fade);
            for (int i = 0; i < data.Length; i++) data[i] *= 0.6f;
            return data;
        }

        /// <summary>Fontaine : ruissellement (bruit filtré) et petites gouttes qui « ploquent ».</summary>
        static float[] Fountain(float seconds)
        {
            var rng = new System.Random(3);
            int fade = AudioRate / 2, n = Mathf.RoundToInt(seconds * AudioRate) + fade;
            var raw = new float[n];
            float lp = 0f, hp = 0f, prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp += (white - lp) * 0.35f;
                hp = 0.97f * (hp + lp - prev);
                prev = lp;
                float t = i / (float)AudioRate;
                raw[i] = hp * 0.35f * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * t * 0.7f));
            }
            int next = 0;
            while (next < n)
            {
                float f0 = 600f + (float)rng.NextDouble() * 1200f, amp = 0.15f + (float)rng.NextDouble() * 0.25f;
                int len = AudioRate / 12;
                for (int j = 0; j < len && next + j < n; j++)
                {
                    float t = j / (float)AudioRate;
                    raw[next + j] += amp * Mathf.Sin(2f * Mathf.PI * f0 * (1f + t * 6f) * t) * Mathf.Exp(-t * 55f);
                }
                next += AudioRate / 40 + rng.Next(AudioRate / 8);
            }
            var data = Loop(raw, fade);
            for (int i = 0; i < data.Length; i++) data[i] *= 0.5f;
            return data;
        }

        // ==================================================================
        // Plan de l'étage (LevelLayout local à la scène) : pièces, cachettes, coffres, portes, butin, NavMesh
        // ==================================================================

        static Bounds PlanBounds(float x0, float x1, float z0, float z1, float y0, float y1) =>
            new(P((x0 + x1) / 2f, (y0 + y1) / 2f, (z0 + z1) / 2f), new Vector3(Mathf.Abs(x1 - x0), y1 - y0, Mathf.Abs(z1 - z0)));

        static LevelLayout.RoomInfo Room(string name, float x0, float x1, float z0, float z1, float h) =>
            new() { name = name, bounds = PlanBounds(x0, x1, z0, z1, -0.5f, h) };

        static void BuildLayout()
        {
            Zone("Plan de l'étage");
            var layout = _zone.gameObject.AddComponent<LevelLayout>();
            layout.levelNumber = 5;
            layout.levelName = "Le Jardin d'hiver";
            layout.mapPiecesRequired = 3; // ici : les 3 Graines de Lune
            layout.rooms = new[]
            {
                Room("Arrivée", -4f, 4f, -9f, 0f, HC), Room("Galerie", -1.5f, 1.5f, 0f, 26f, HC), Room("Serre", -14f, 14f, 26f, 54f, HS),
                Room("Remise", -26f, -14f, 32f, 46f, HC), Room("Labyrinthe", 14f, 32f, 26f, 54f, HS),
                Room("Orangerie", -14f, 14f, 54f, 80f, HO), Room("Bibliothèque", -32f, -14f, 58f, 76f, HL),
            };
            layout.mapBounds = PlanBounds(-32f, 32f, -12f, 80f, 0f, HS);
            layout.hidingSpots = HidingList.ToArray();
            layout.containers = ContainerList.ToArray();
            layout.doors = DoorList.ToArray();

            Transform Pt(string name, float x, float z, float yaw = 0f)
            {
                var t = new GameObject(name).transform;
                t.SetParent(_zone, false);
                t.localPosition = P(x, 0.05f, z);
                t.localRotation = Quaternion.Euler(0f, -yaw, 0f);
                return t;
            }
            layout.playerSpawnPoints = new[] { Pt("Départ 1", -1.2f, -6.5f), Pt("Départ 2", 1.2f, -6.5f), Pt("Départ 3", -1.2f, -4.5f), Pt("Départ 4", 1.2f, -4.5f) };
            // Butin dans chaque zone.
            foreach (var (zone, x, z) in new[]
                     {
                         ("Arrivée", -3f, -7.5f), ("Arrivée", 3f, -1.5f),
                         ("Galerie", -0.9f, 5f), ("Galerie", 0.9f, 13f), ("Galerie", -0.9f, 21f),
                         ("Serre", -11f, 44f), ("Serre", 11f, 32f), ("Serre", -4f, 53f), ("Serre", 6f, 38.5f), ("Serre", 2.5f, 29f), ("Serre", -12.5f, 48f),
                         ("Remise", -24.5f, 36f), ("Remise", -15.5f, 44.5f), ("Remise", -23f, 39.5f),
                         ("Labyrinthe", 16f, 52.5f), ("Labyrinthe", 30.5f, 35f), ("Labyrinthe", 21.5f, 30.5f), ("Labyrinthe", 27.5f, 49.5f),
                         ("Orangerie", -8.5f, 57f), ("Orangerie", 8.5f, 77f), ("Orangerie", 1.5f, 72f), ("Orangerie", -12.5f, 70f),
                         ("Bibliothèque", -29f, 74f), ("Bibliothèque", -22f, 59f), ("Bibliothèque", -16f, 74.5f),
                     })
                LootPointList.Add(Pt("Butin - " + zone, x, z));
            layout.lootPoints = LootPointList.ToArray();
            layout.cartSpawn = Pt("Chariot", 2.8f, -7.6f);
            // Zone de départ = l'arrivée et la cabine de l'ascenseur (c'est là qu'on est à l'abri pendant la fuite).
            layout.spawnZone = PlanBounds(-4f, 4f, -11.6f, 0f, 0f, HC);
            layout.pianoRoom = new Bounds(new Vector3(0f, -100f, 0f), Vector3.zero); // pas de salle du piano ici

            // Pendant la fuite, la galerie plonge dans le noir.
            var gallery = _root.Find("Galerie des Portraits");
            if (_fountain != null && gallery != null) _fountain.galleryLights = gallery.GetComponentsInChildren<Light>(true);

            // NavMesh construit au lancement (LevelLayout.Awake) : tout l'étage, sans les plafonds ni la verrière.
            layout.navMeshBounds = PlanBounds(-32.5f, 32.5f, -12f, 80.5f, -1f, HS + 1f);
            foreach (var t in _root.GetComponentsInChildren<Transform>(true))
                if (t.name is "Plafond" or "Toit vitré" or "Linteau" or "Linteau du passage" or "Linteau de la porte" or "Vitre au-dessus du passage") NavIgnoreList.Add(t);
            layout.navMeshIgnore = NavIgnoreList.ToArray();
        }

        // ==================================================================
        // Maillages générés → assets (la scène ne garde que des références)
        // ==================================================================

        static void SaveMeshes(string folder = Root + "/Meshes")
        {
            if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder);
            CouloirTestBuilder.EnsureFolder(Root, folder.Substring(Root.Length + 1));
            var meshes = new List<Mesh>();
            var seen = new HashSet<Mesh>();
            foreach (var mf in _root.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && !EditorUtility.IsPersistent(mf.sharedMesh) && seen.Add(mf.sharedMesh)) meshes.Add(mf.sharedMesh);
            foreach (var mc in _root.GetComponentsInChildren<MeshCollider>(true))
                if (mc.sharedMesh != null && !EditorUtility.IsPersistent(mc.sharedMesh) && seen.Add(mc.sharedMesh)) meshes.Add(mc.sharedMesh);

            // Les gros maillages fusionnés (feuilles, fleurs...) dans leur propre fichier, le reste regroupé.
            string misc = folder + "/Divers.asset";
            bool miscCreated = false;
            int index = 0;
            foreach (var m in meshes)
            {
                if (m.vertexCount > 20000)
                {
                    string safe = string.Concat(m.name.Select(ch => char.IsLetterOrDigit(ch) ? ch : '_'));
                    AssetDatabase.CreateAsset(m, folder + "/" + safe + "_" + index++ + ".asset");
                }
                else if (!miscCreated) { AssetDatabase.CreateAsset(m, misc); miscCreated = true; }
                else AssetDatabase.AddObjectToAsset(m, misc);
            }
            AssetDatabase.SaveAssets();
        }

        // ==================================================================
        // Captures de contrôle (1600×900) dans Etage5/Captures
        // ==================================================================

        [MenuItem("Hotel de Nuit/Étage 5 - Jardin d'hiver (mise à jour)/Prendre les captures de l'étage")]
        public static void TakeCaptures()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) Build();
            else
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(ScenePath);
            }
            CouloirTestBuilder.EnsureFolder(Root, "Captures");
            // On cache le joueur de test (sa lampe éclairerait la scène depuis l'arrivée).
            var player = GameObject.Find("Joueur de test (aperçu)");
            if (player != null) player.SetActive(false);
            var views = new (string name, Vector3 from, Vector3 to)[]
            {
                ("galerie", new(0f, 1.6f, 4.5f), new(0f, 1.8f, 16f)),
                ("portrait", new(-0.2f, 1.85f, 9f), new(-1.44f, 1.98f, 9f)),
                ("serre", new(0f, 1.7f, 27.5f), new(0f, 3.2f, 42f)),
                ("fleur", new(0.2f, 1.7f, 46.3f), new(1.5f, 2.2f, 50.2f)),
                ("mare", new(-3.2f, 1.7f, 43.2f), new(-9.5f, 0.6f, 47.5f)),
                ("labyrinthe", new(16.3f, 1.7f, 41.2f), new(18.6f, 1.3f, 32.5f)),
                ("remise", new(-15.6f, 1.7f, 38.6f), new(-24f, 1.2f, 41.5f)),
                ("orangerie", new(0f, 1.7f, 55f), new(0f, 2f, 72f)),
                ("bibliotheque", new(-15.5f, 1.7f, 67.2f), new(-28f, 1.4f, 70f)),
                ("ascenseur", new(0f, 1.7f, -2f), new(0f, 1.3f, -10f)),
            };
            foreach (var v in views) Capture(v.name, P(v.from), P(v.to));
            if (player != null) player.SetActive(true);
            AssetDatabase.Refresh();
            Debug.Log("[Hotel de Nuit] Captures de l'étage 5 enregistrées dans " + Root + "/Captures");
        }

        static void Capture(string name, Vector3 from, Vector3 to)
        {
            const int w = 1600, h = 900;
            var go = new GameObject("Caméra de capture");
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 120f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.04f, 0.04f);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            // La lampe torche du joueur, allumée (mêmes réglages que le joueur de test).
            var torchGo = new GameObject("Lampe torche");
            torchGo.transform.SetParent(go.transform, false);
            torchGo.transform.localPosition = new Vector3(0.25f, -0.25f, 0.2f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot; torch.range = 16f; torch.spotAngle = 55f; torch.innerSpotAngle = 25f;
            torch.intensity = 5f; torch.color = new Color(1f, 0.95f, 0.85f); torch.shadows = LightShadows.Soft;

            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render(); // le premier rendu prépare les ombres et le post-traitement
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            string full = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, Root + "/Captures/" + name + ".png");
            System.IO.File.WriteAllBytes(full, tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }

        // ==================================================================
        // Lumières, ambiance, joueur de test
        // ==================================================================

        static void BuildLighting()
        {
            Zone("Lumières");
            var moonGo = new GameObject("Lune");
            moonGo.transform.SetParent(_zone, false);
            moonGo.transform.rotation = Quaternion.LookRotation(P(12f, -30f, 10f).normalized);
            var moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.66f, 0.77f, 1f);
            moon.intensity = 0.9f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.1f, 0.14f, 0.16f);
            RenderSettings.ambientEquatorColor = new Color(0.05f, 0.07f, 0.06f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.03f, 0.02f);
            RenderSettings.reflectionIntensity = 0.3f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.035f, 0.07f, 0.055f);
            RenderSettings.fogDensity = 0.045f;

            // lucioles
            for (int i = 0; i < 40; i++)
                W(_sphere, "Luciole", (R() - 0.5f) * 26f, 0.5f + R() * 4f, 27f + R() * 26f, S(0.03f), Mat("E5_Luciole", new Color(0.85f, 1f, 0.54f), 0f, null, 0f, new Color(0.7f, 1f, 0.4f) * 3f), null, false);
        }

        /// <summary>
        /// Mode test : un NetworkManager dans la scène, qui lance tout seul une partie en solo au Play
        /// (vrai joueur, GameManager au Level 5, règles de l'étage). Les prefabs viennent du jeu principal
        /// (Assets/_HotelDeNuit/Prefabs) : il faut avoir construit le Level 1 au moins une fois.
        /// </summary>
        static void BuildTestMode()
        {
            const string prefabs = "Assets/_HotelDeNuit/Prefabs/";
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(prefabs + "Joueur.prefab");
            var gm = AssetDatabase.LoadAssetAtPath<GameObject>(prefabs + "GameManager.prefab");
            if (player == null || gm == null)
            {
                Debug.LogWarning("[Hotel de Nuit] Étage 5 : prefabs du jeu introuvables (construis d'abord le Level 1) : pas de mode test.");
                return;
            }
            var others = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_HotelDeNuit/Prefabs" })
                .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(p => p != null && p != player && p.GetComponent<Unity.Netcode.NetworkObject>() != null).ToArray();

            var go = new GameObject("Mode test (Play = partie en solo)");
            var nm = go.AddComponent<Unity.Netcode.NetworkManager>();
            var transport = go.AddComponent<Unity.Netcode.Transports.UTP.UnityTransport>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new Unity.Netcode.NetworkConfig();
            nm.NetworkConfig.NetworkTransport = transport;
            var test = go.AddComponent<Etage5.Etage5TestMode>();
            test.playerPrefab = player;
            test.gameManagerPrefab = gm.GetComponent<Unity.Netcode.NetworkObject>();
            test.networkPrefabs = others;
            test.floorGamePrefab = BuildFloorGamePrefab();
        }

        /// <summary>Prefab réseau des règles de l'étage (Etage5Game), dans Etage5/Prefabs.</summary>
        static Unity.Netcode.NetworkObject BuildFloorGamePrefab()
        {
            CouloirTestBuilder.EnsureFolder(Root, "Prefabs");
            const string path = Root + "/Prefabs/Etage5_Regles.prefab";
            var temp = new GameObject("Etage5_Regles");
            temp.AddComponent<Unity.Netcode.NetworkObject>();
            var game = temp.AddComponent<Etage5.Etage5Game>();
            game.fleurPrefab = _fleurPrefab;
            // Les 2 images de la présentation « Level 5 ??? » (captures de l'étage, si elles ont été prises).
            temp.AddComponent<Etage5.PollenCough>(); // pollen et apnée, chez chaque joueur
            var prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
            Object.DestroyImmediate(temp);
            // Identifiant réseau du prefab (comme les prefabs du jeu).
            var networkObject = prefab.GetComponent<Unity.Netcode.NetworkObject>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            typeof(Unity.Netcode.NetworkObject).GetMethod("OnValidate", flags)?.Invoke(networkObject, null);
            EditorUtility.SetDirty(prefab);
            AssetDatabase.SaveAssets();
            return networkObject;
        }

        static void CreateTestPlayer(Vector3 position)
        {
            var player = new GameObject("Joueur de test (aperçu)");
            player.transform.position = position;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f; controller.radius = 0.35f; controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.35f; controller.skinWidth = 0.04f;

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(player.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.04f, 0.04f);
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            camGo.AddComponent<AudioListener>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            var torchGo = new GameObject("LampeTorche");
            torchGo.transform.SetParent(camGo.transform, false);
            torchGo.transform.localPosition = new Vector3(0.25f, -0.25f, 0.2f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot; torch.range = 16f; torch.spotAngle = 55f; torch.innerSpotAngle = 25f;
            torch.intensity = 5f; torch.color = new Color(1f, 0.95f, 0.85f); torch.shadows = LightShadows.Soft;
            var flashlight = torchGo.AddComponent<Flashlight>();
            flashlight.maxBattery = 9999f; flashlight.battery = 9999f; // aperçu : batterie infinie

            var fps = player.AddComponent<FirstPersonController>();
            fps.cameraRoot = camGo.transform;
        }
    }
}
