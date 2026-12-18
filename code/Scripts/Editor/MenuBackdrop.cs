using System.IO;
using HotelDeNuit.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Décor du menu principal, construit loin du jeu (z - 400) et vu seulement par la caméra du menu.
    /// Caméra basse dans la rue, qui regarde la façade vers le haut : ciel nuageux et lune voilée, pluie, brume,
    /// rue mouillée qui reflète les fenêtres, enseigne néon rouge (le « I » de NUIT grésille), marquise rouge,
    /// ~40 % des fenêtres allumées (une rouge), des silhouettes qui passent, et le camion « Déménagements Nocturnes »
    /// garé à droite, portes arrière ouvertes (la caméra y entre quand on crée ou rejoint une partie).
    /// </summary>
    public static partial class Level1Builder
    {
        static readonly Vector3 MenuOrigin = new(0f, 0f, -400f);
        // Caméra basse, dans la rue, légèrement à gauche : la façade monte en haut de l'écran, le menu est à gauche.
        static readonly Vector3 MenuCameraPosition = MenuOrigin + new Vector3(-7f, 1.05f, -24f);
        static readonly Vector3 MenuCameraTarget = MenuOrigin + new Vector3(1.5f, 7.6f, 0f);
        const float MenuCameraFov = 60f;

        // Points de la transition vers le camion (lus par BuildMenuCamera).
        static Transform _menuTruckDoor, _menuTruckInside;

        [MenuItem("Hotel de Nuit/Menu principal/Reconstruire le décor du menu")]
        static void RebuildMenuBackdropMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Hotel_Level1.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RebuildMenuBackdrop();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Hotel de Nuit] Décor du menu reconstruit.");
        }

        /// <summary>Remplace le décor et la caméra du menu dans la scène ouverte (sans tout reconstruire).</summary>
        public static void RebuildMenuBackdrop()
        {
            CreateMaterials();
            CreateSurroundingMaterials();
            foreach (var name in new[] { "Décor du menu", "Camera Menu" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }
            GameObject Load(string file) => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/" + file + ".prefab");
            var knight = Load("Chevalier");
            BuildMenuBackdrop((Load("PianisteMysterieuse"), "Pianiste"), (Load("Chef"), "Chef"), (Load("MaitreDHotel"), "MaitreHotel"),
                (Load("FemmeDeMenage"), "FemmeDeMenage"), (knight, "Chevalier"), (knight, "Chevalier"), (Load("Araignee"), "Araignee"));
            BuildMenuCamera();
            EnsureMenuNews();
        }

        /// <summary>Fichier des actus du menu (Resources/ActusMenu.asset), créé une fois puis modifiable à la main.</summary>
        static void EnsureMenuNews()
        {
            const string path = Root + "/Resources/ActusMenu.asset";
            if (AssetDatabase.LoadAssetAtPath<MenuNews>(path) != null) return;
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MenuNews>(), path);
            AssetDatabase.SaveAssets();
        }

        static void BuildMenuBackdrop(params (GameObject prefab, string name)[] monsters)
        {
            CreateSurroundingMaterials();
            var root = new GameObject("Décor du menu").transform;
            root.position = MenuOrigin;
            var backdrop = root.gameObject.AddComponent<MenuBackdrop>();
            // Brume bleutée légère : on voit l'hôtel, mais le fond de la rue se perd.
            var haze = root.gameObject.AddComponent<HotelDeNuit.Game.AmbianceZone>();
            haze.bounds = new Bounds(MenuOrigin + new Vector3(0f, 15f, -15f), new Vector3(160f, 80f, 110f));
            haze.fogColor = new Color(0.035f, 0.04f, 0.065f);
            haze.fogDensity = 0.014f;
            haze.blendSpeed = 50f;

            var facadeMat = GetMaterial("FacadeMenu", Color.white, 0.25f);
            ApplyTexture(facadeMat, ProceduralTextures.Wallpaper(), new Color(0.5f, 0.42f, 0.37f), 2.5f);
            var roomLight = GetMaterial("Ampoule FenetreMenu", new Color(1f, 0.72f, 0.38f), 0.2f, new Color(1f, 0.56f, 0.22f) * 2.4f);
            var roomLightRed = GetMaterial("Ampoule FenetreMenuRouge", new Color(0.9f, 0.2f, 0.12f), 0.2f, new Color(1f, 0.12f, 0.05f) * 2.6f);
            var darkRoom = GetMaterial("FenetreSombre", new Color(0.02f, 0.025f, 0.045f), 0.9f);
            var silhouette = SilhouetteMaterial();

            BuildMenuStreet(root);

            // Façade : 5 étages, 7 fenêtres par étage.
            const float width = 30f, height = 19f;
            // Mur percé : bandeaux pleins entre les étages, trumeaux entre les fenêtres (la façade a 40 cm d'épaisseur).
            const float firstRow = 4.6f, rowStep = 2.9f, halfW = 0.8f, halfH = 1.05f;
            Box("Façade (rez-de-chaussée)", root, new Vector3(0f, (firstRow - halfH) / 2f, 0.2f), new Vector3(width, firstRow - halfH, 0.4f), facadeMat, false);
            for (int floor = 0; floor < 5; floor++)
            {
                float y = firstRow + floor * rowStep;
                float cursor = -width / 2f;
                for (int col = 0; col <= 7; col++)
                {
                    float edge = col < 7 ? -12f + col * 4f - halfW : width / 2f;
                    Box("Trumeau", root, new Vector3((cursor + edge) / 2f, y, 0.2f), new Vector3(edge - cursor, halfH * 2f, 0.4f), facadeMat, false);
                    cursor = edge + halfW * 2f;
                }
                float top = y + halfH, next = floor < 4 ? y + rowStep - halfH : height;
                Box("Bandeau", root, new Vector3(0f, (top + next) / 2f, 0.2f), new Vector3(width, next - top, 0.4f), facadeMat, false);
            }
            Box("Soubassement", root, new Vector3(0f, 1.2f, -0.05f), new Vector3(width, 2.4f, 0.2f), _stone, false);
            Box("Corniche du toit", root, new Vector3(0f, height + 0.15f, -0.1f), new Vector3(width + 0.8f, 0.3f, 1f), _molding, false);
            Box("Toit d'ardoise", root, new Vector3(0f, height + 1.4f, 1.5f), new Vector3(width + 0.8f, 0.3f, 4f), _slate, false, new Vector3(-35f, 0f, 0f));
            foreach (var x in new[] { -11f, -3f, 6f, 12f })
                Box("Cheminée", root, new Vector3(x, height + 2.2f, 2f), new Vector3(0.9f, 2.4f, 0.9f), _stone, false);

            BuildNeonSign(root, backdrop, new Vector3(0f, height + 3.3f, 0.6f));

            // Entrée : marquise rouge éclairée, porte vitrée, lanternes.
            var marquee = GetMaterial("MarquiseRouge", new Color(0.55f, 0.05f, 0.05f), 0.45f, new Color(0.5f, 0.03f, 0.02f));
            Box("Marquise", root, new Vector3(0f, 3.4f, -1.5f), new Vector3(6f, 0.3f, 2.8f), marquee, false);
            Box("Lambrequin de la marquise", root, new Vector3(0f, 3.15f, -2.9f), new Vector3(6f, 0.35f, 0.05f), marquee, false);
            Box("Liseré doré", root, new Vector3(0f, 2.96f, -2.93f), new Vector3(6f, 0.05f, 0.05f), _gold, false);
            var bulbMat = GetMaterial("AmpouleMarquise", new Color(1f, 0.85f, 0.6f), 0.5f, new Color(1f, 0.7f, 0.35f) * 4f);
            for (float bx = -2.7f; bx <= 2.71f; bx += 0.45f)
                Box("Ampoule de la marquise", root, new Vector3(bx, 3.22f, -2.95f), Vector3.one * 0.09f, bulbMat, false, null, PrimitiveType.Sphere);
            PointLight(root, "Lumière sous la marquise", new Vector3(0f, 2.8f, -1.6f), new Color(1f, 0.62f, 0.32f), 7f, 8f, false);
            PointLight(root, "Reflet rouge de la marquise", new Vector3(0f, 3.0f, -3.4f), new Color(1f, 0.15f, 0.08f), 3f, 7f, false);
            Box("Porte", root, new Vector3(0f, 1.4f, -0.12f), new Vector3(2.4f, 2.8f, 0.1f), _wainscot, false);
            Box("Vitre de la porte", root, new Vector3(0f, 1.6f, -0.18f), new Vector3(1.8f, 2f, 0.02f), GetMaterial("VitrePorteMenu", new Color(0.25f, 0.15f, 0.08f), 0.95f, new Color(0.55f, 0.3f, 0.12f)), false);
            Box("Croisillon de la porte", root, new Vector3(0f, 1.6f, -0.2f), new Vector3(0.06f, 2f, 0.02f), _wainscot, false);
            foreach (var x in new[] { -3.6f, 3.6f })
            {
                Box("Lanterne", root, new Vector3(x, 2.6f, -0.35f), new Vector3(0.3f, 0.45f, 0.3f), _bulb, false);
                PointLight(root, "Lanterne", new Vector3(x, 2.5f, -0.9f), new Color(1f, 0.7f, 0.4f), 2.5f, 7f, false);
            }

            // Fenêtres : ~40 % allumées (orangé chaud), une rouge ; les autres sombres. Monstres derrière certaines.
            int monsterIndex = 0;
            var rng = new System.Random(13);
            for (int floor = 0; floor < 5; floor++)
            {
                float y = 4.6f + floor * 2.9f;
                Box("Corniche d'étage", root, new Vector3(0f, y - 1.25f, -0.1f), new Vector3(width + 0.2f, 0.12f, 0.3f), _molding, false);
                for (int col = 0; col < 7; col++)
                {
                    float x = -12f + col * 4f;
                    bool withMonster = monsterIndex < monsters.Length - 1 && ((floor, col) is (0, 4) or (1, 2) or (1, 6) or (2, 4) or (3, 5) or (2, 1));
                    bool lit = withMonster || rng.NextDouble() < 0.3;
                    var light = !lit ? darkRoom : (withMonster && monsterIndex == 3 ? roomLightRed : roomLight);
                    var window = MenuWindow(root, new Vector3(x, y, 0f), light, lit, facadeMat);
                    if (lit) backdrop.windows.Add(window);
                    if (withMonster)
                    {
                        var (prefab, _) = monsters[monsterIndex++];
                        var shadow = MonsterSilhouette(prefab, window, silhouette);
                        if (shadow != null) backdrop.silhouettes.Add(shadow);
                    }
                }
            }

            // L'araignée, au-dessus d'une fenêtre, sur la façade.
            if (monsterIndex < monsters.Length)
            {
                var (prefab, _) = monsters[monsters.Length - 1];
                var holder = Pivot(root, "Araignée sur la façade", new Vector3(7.6f, 12.8f, -0.45f), 0f);
                var spider = MonsterSilhouette(prefab, holder, silhouette, 1.3f, -90f);
                if (spider != null) backdrop.crawler = spider;
            }

            // Clair de lune froid (il s'illumine pendant les éclairs).
            backdrop.moonLight = PointLight(root, "Clair de lune", new Vector3(-8f, 24f, -24f), new Color(0.45f, 0.55f, 0.95f), 60f, 75f, false);

            // Lumières chaudes au pied de la façade : elles la lèchent de bas en haut.
            foreach (var x in new[] { -11f, -3.5f, 3.5f, 11f })
            {
                var go = new GameObject("Projecteur de façade");
                go.transform.SetParent(root, false);
                go.transform.localPosition = new Vector3(x, 0.3f, -2.6f);
                go.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 12f, 2.6f));
                var spot = go.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.72f, 0.45f);
                spot.intensity = 110f;
                spot.range = 30f;
                spot.spotAngle = 70f;
                spot.innerSpotAngle = 25f;
                spot.shadows = LightShadows.None;
                Box("Boîtier du projecteur", root, new Vector3(x, 0.2f, -2.6f), new Vector3(0.4f, 0.25f, 0.3f), _black, false);
            }

            BuildMenuSky(root, backdrop);
            BuildMenuWeather(root);
            BuildMenuTruck(root, new Vector3(8.6f, 0f, -14.5f), -112f);
            BuildMenuAudio(root, backdrop);
        }

        // ------------------------------------------------------------------
        // La rue : asphalte mouillé (flaques brillantes, zones plus mates), trottoir, réverbères, voisins
        // ------------------------------------------------------------------

        static void BuildMenuStreet(Transform root)
        {
            var asphalt = GetMaterial("AsphalteMouille", Color.white, 0.92f);
            asphalt.SetTexture("_BaseMap", WetAsphaltTexture());
            asphalt.SetColor("_BaseColor", new Color(0.55f, 0.57f, 0.62f));
            // Brillance lue dans l'alpha de la texture : flaques presque miroir, asphalte plus mat autour.
            asphalt.SetFloat("_SmoothnessTextureChannel", 1f);
            asphalt.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            asphalt.SetTextureScale("_BaseMap", new Vector2(9f, 5f));
            EditorUtility.SetDirty(asphalt);
            var street = GameObject.CreatePrimitive(PrimitiveType.Quad);
            street.name = "Rue mouillée";
            Object.DestroyImmediate(street.GetComponent<Collider>());
            street.transform.SetParent(root, false);
            street.transform.localPosition = new Vector3(0f, 0f, -24f);
            street.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            street.transform.localScale = new Vector3(120f, 42f, 1f);
            street.GetComponent<Renderer>().sharedMaterial = asphalt;

            var curb = GetMaterial("Bordure", new Color(0.32f, 0.31f, 0.3f), 0.55f);
            var pavement = GetMaterial("TrottoirMouille", new Color(0.2f, 0.2f, 0.21f), 0.78f);
            Box("Trottoir", root, new Vector3(0f, 0.09f, -1.7f), new Vector3(120f, 0.18f, 3.4f), pavement, false);
            Box("Bordure du trottoir", root, new Vector3(0f, 0.09f, -3.45f), new Vector3(120f, 0.2f, 0.18f), curb, false);
            Box("Caniveau", root, new Vector3(0f, 0.005f, -3.75f), new Vector3(120f, 0.01f, 0.4f), GetMaterial("CaniveauEau", new Color(0.04f, 0.05f, 0.07f), 0.98f), false);
            // Trottoir d'en face, sous la caméra.
            Box("Trottoir d'en face", root, new Vector3(0f, 0.09f, -27.5f), new Vector3(120f, 0.18f, 3f), pavement, false);
            Box("Bordure d'en face", root, new Vector3(0f, 0.09f, -25.95f), new Vector3(120f, 0.2f, 0.18f), curb, false);

            // Réflexions des fenêtres et de l'enseigne dans les flaques.
            var probeGo = new GameObject("Reflets de la rue (sonde)");
            probeGo.transform.SetParent(root, false);
            probeGo.transform.localPosition = new Vector3(0f, 1.2f, -14f);
            var probe = probeGo.AddComponent<ReflectionProbe>();
            probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            probe.size = new Vector3(90f, 40f, 34f);
            probe.boxProjection = true;
            probe.resolution = 256;
            probe.hdr = true;
            probe.importance = 5;
            probe.intensity = 1.6f;
            probe.farClipPlane = 140f;
            probe.clearFlags = UnityEngine.Rendering.ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = new Color(0.02f, 0.025f, 0.05f);

            // Réverbères.
            foreach (var x in new[] { -13f, 13f })
            {
                Box("Poteau", root, new Vector3(x, 2.1f, -3.9f), new Vector3(0.14f, 2.1f, 0.14f), _black, false, null, PrimitiveType.Cylinder);
                Box("Potence", root, new Vector3(x, 4.25f, -4.25f), new Vector3(0.07f, 0.07f, 0.8f), _black, false);
                Box("Lanterne", root, new Vector3(x, 4.1f, -4.6f), new Vector3(0.32f, 0.38f, 0.32f), GetMaterial("LanterneRue", new Color(1f, 0.8f, 0.55f), 0.5f, new Color(1f, 0.7f, 0.38f) * 3f), false);
                PointLight(root, "Réverbère", new Vector3(x, 3.85f, -4.6f), new Color(1f, 0.74f, 0.45f), 6f, 14f, false);
            }

            // Immeubles voisins, plus sombres, quelques fenêtres allumées.
            var neighbour = GetMaterial("ImmeubleVoisin", new Color(0.16f, 0.15f, 0.16f), 0.3f);
            var neighbourLit = GetMaterial("FenetreVoisin", new Color(1f, 0.7f, 0.4f), 0.2f, new Color(1f, 0.55f, 0.25f) * 1.3f);
            var neighbourDark = GetMaterial("FenetreVoisinSombre", new Color(0.03f, 0.035f, 0.05f), 0.9f);
            var rng = new System.Random(31);
            foreach (var (x0, x1, h) in new[] { (-48f, -16f, 16f), (16.5f, 46f, 13f) })
            {
                Box("Immeuble voisin", root, new Vector3((x0 + x1) / 2f, h / 2f, 1.5f), new Vector3(x1 - x0, h, 3f), neighbour, false);
                for (float y = 4.2f; y < h - 1.5f; y += 2.8f)
                for (float x = x0 + 2f; x < x1 - 1.5f; x += 3.2f)
                    Box("Fenêtre voisine", root, new Vector3(x, y, -0.02f), new Vector3(1.2f, 1.7f, 0.04f), rng.NextDouble() < 0.22 ? neighbourLit : neighbourDark, false);
            }
        }

        /// <summary>Asphalte mouillé (512 px) : grain sombre, flaques. L'alpha porte la brillance.</summary>
        static Texture2D WetAsphaltTexture()
        {
            const string path = "Assets/_HotelDeNuit/Textures/AsphalteMouille.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int S = 512;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            var rng = new System.Random(7);
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float u = x / (float)S, v = y / (float)S;
                // Bruit qui boucle (somme de sinus déphasés + Perlin périodique approché).
                float n = TileNoise(u, v, 4f) * 0.55f + TileNoise(u, v, 9f) * 0.3f + TileNoise(u, v, 23f) * 0.15f;
                float grain = (float)rng.NextDouble() * 0.06f;
                float puddle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.58f, n));
                float g = 0.17f + grain - puddle * 0.07f;
                float smooth = Mathf.Lerp(0.5f + grain * 2f, 0.97f, puddle);
                px[y * S + x] = new Color(g, g, g * 1.04f, smooth);
            }
            tex.SetPixels(px);
            tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Bruit lisse qui se répète sans couture (bords opposés identiques).</summary>
        static float TileNoise(float u, float v, float freq)
        {
            float a = u * Mathf.PI * 2f, b = v * Mathf.PI * 2f;
            // Perlin sur un tore : deux cercles → coordonnées 2D continues.
            float x = Mathf.Cos(a) * freq / 6.28f + Mathf.Sin(b) * freq / 6.28f;
            float y = Mathf.Sin(a) * freq / 6.28f + Mathf.Cos(b) * freq / 6.28f;
            return Mathf.PerlinNoise(x + freq * 3.1f, y + freq * 1.7f);
        }

        // ------------------------------------------------------------------
        // L'enseigne néon : « HÔTEL DE NUIT » en Cinzel, rouge ; le « I » de NUIT a sa propre lettre (il grésille)
        // ------------------------------------------------------------------

        static void BuildNeonSign(Transform root, MenuBackdrop backdrop, Vector3 position)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(Root + "/Resources/Polices/Cinzel-Black.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shader = Shader.Find("HotelDeNuit/Neon");
            Material NeonMat(string name, Color c)
            {
                string path = Root + "/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = shader;
                mat.mainTexture = font.material.mainTexture;
                mat.SetColor("_Color", c);
                EditorUtility.SetDirty(mat);
                return mat;
            }
            var lit = NeonMat("NeonEnseigne", new Color(2.8f, 0.16f, 0.1f, 1f));
            var flicker = NeonMat("NeonEnseigneI", new Color(2.8f, 0.16f, 0.1f, 1f));

            var sign = Pivot(root, "Enseigne néon", position, 0f);
            // Support : deux montants et une barre de métal sombre et mat (un vernis brillant faisait un reflet en croix).
            var frame = GetMaterial("MetalEnseigne", new Color(0.05f, 0.045f, 0.045f), 0.25f);
            foreach (var x in new[] { -7f, 7f })
                Box("Montant de l'enseigne", sign, new Vector3(x, -1.4f, 0.35f), new Vector3(0.12f, 2.8f, 0.12f), frame, false);
            Box("Barre de l'enseigne", sign, new Vector3(0f, -1.25f, 0.35f), new Vector3(16f, 0.12f, 0.12f), frame, false);

            // Deux textes identiques superposés : l'un sans le « I » (transparent), l'autre avec seulement le « I ».
            TextMesh Letters(string name, string rich, Material mat)
            {
                var go = new GameObject(name);
                go.transform.SetParent(sign, false);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, 0f); // un TextMesh se lit depuis -z : face à la rue
                var tm = go.AddComponent<TextMesh>();
                tm.richText = true;
                tm.text = rich;
                tm.font = font;
                tm.fontSize = 120;
                tm.characterSize = 0.2f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.alignment = TextAlignment.Center;
                tm.color = Color.white;
                go.GetComponent<MeshRenderer>().sharedMaterial = mat;
                return tm;
            }
            const string hide = "<color=#00000000>", end = "</color>";
            Letters("Néon HÔTEL DE NU_T", "HÔTEL DE NU" + hide + "I" + end + "T", lit);
            var i = Letters("Néon I (grésille)", hide + "HÔTEL DE NU" + end + "I" + hide + "T" + end, flicker);
            backdrop.flickerLetter = i.GetComponent<MeshRenderer>();

            // Lueur rouge derrière les lettres et sur le toit.
            var glowTex = SoftDiscTexture();
            var glowMat = AdditiveMaterial("HaloEnseigne", "Universal Render Pipeline/Particles/Unlit", new Color(1f, 0.12f, 0.08f, 0.22f));
            glowMat.SetTexture("_BaseMap", glowTex);
            var glow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            glow.name = "Halo de l'enseigne";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(sign, false);
            glow.transform.localPosition = new Vector3(0f, 0f, 0.4f);
            glow.transform.localScale = new Vector3(24f, 6f, 1f);
            glow.GetComponent<Renderer>().sharedMaterial = glowMat;
            backdrop.signGlow = PointLight(sign, "Lumière de l'enseigne", new Vector3(0f, -0.4f, -1.2f), new Color(1f, 0.16f, 0.1f), 9f, 16f, false);

            // Bourdonnement électrique (son 3D).
            var buzz = sign.gameObject.AddComponent<AudioSource>();
            buzz.playOnAwake = false;
            buzz.loop = true;
            Spatial(buzz, 6f, 60f);
            backdrop.neonBuzz = buzz;
        }

        /// <summary>Disque très doux (halo, brume) : blanc au centre, transparent sur les bords.</summary>
        static Texture2D SoftDiscTexture()
        {
            const string path = "Assets/_HotelDeNuit/Textures/DisqueDoux.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x - 63.5f) / 63.5f, dy = (y - 63.5f) / 63.5f;
                float d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float a = Mathf.Pow(1f - d, 2.2f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------
        // Le ciel : nuages, lune voilée en haut à droite (une image, face à la caméra, sans brouillard)
        // ------------------------------------------------------------------

        static void BuildMenuSky(Transform root, MenuBackdrop backdrop)
        {
            const string matPath = Root + "/Materials/CielMenu.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(Shader.Find("HotelDeNuit/CielMenu")); AssetDatabase.CreateAsset(mat, matPath); }
            mat.mainTexture = SkyTexture();
            mat.SetFloat("_Exposure", 1f);
            mat.SetFloat("_Flash", 0f);
            EditorUtility.SetDirty(mat);
            backdrop.skyMaterial = mat;

            // Grand panneau face à la caméra, loin derrière l'hôtel : il couvre tout le champ (et un peu plus).
            var forward = (MenuCameraTarget - MenuCameraPosition).normalized;
            const float distance = 85f;
            var sky = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sky.name = "Ciel nuageux";
            Object.DestroyImmediate(sky.GetComponent<Collider>());
            sky.transform.SetParent(root, true);
            sky.transform.position = MenuCameraPosition + forward * distance;
            sky.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            sky.transform.localScale = new Vector3(400f, 160f, 1f);
            var r = sky.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        /// <summary>Ciel de nuit (2048 × 820) : dégradé, nuages étirés éclairés par la lune, lune voilée.</summary>
        static Texture2D SkyTexture()
        {
            const string path = "Assets/_HotelDeNuit/Textures/CielMenu.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int W = 2048, H = 820;
            var moon = new Vector2(0.59f, 0.7f);
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (float)W, v = y / (float)H;
                // Distance à la lune en « vraies » proportions (le panneau fait 400 × 160).
                float dx = (u - moon.x) * 2.5f, dy = v - moon.y;
                float dm = Mathf.Sqrt(dx * dx + dy * dy);
                float glow = Mathf.Exp(-dm * 9f), halo = Mathf.Exp(-dm * 3f);

                var top = new Color(0.012f, 0.016f, 0.035f);
                var horizon = new Color(0.07f, 0.06f, 0.075f); // lueur de la ville, un peu chaude
                var sky = Color.Lerp(horizon, top, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.85f, v)));
                sky += new Color(0.1f, 0.12f, 0.18f) * halo * 0.6f;

                // Nuages : bruit étiré à l'horizontale, plusieurs octaves.
                float n = 0f, amp = 0.55f, f = 2.2f;
                for (int o = 0; o < 5; o++) { n += Mathf.PerlinNoise(u * f * 2.6f + o * 13.1f, v * f + o * 7.7f) * amp; amp *= 0.5f; f *= 2.1f; }
                float cloud = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.78f, n));
                var cloudColor = new Color(0.09f, 0.1f, 0.13f) + new Color(0.32f, 0.35f, 0.42f) * glow + new Color(0.08f, 0.09f, 0.12f) * halo;
                var c = Color.Lerp(sky, cloudColor, cloud * 0.9f);

                // La lune, voilée par les nuages qui passent devant.
                float disc = Mathf.Clamp01((0.024f - dm) * 400f);
                var moonColor = new Color(0.98f, 0.97f, 0.9f);
                c = Color.Lerp(c, moonColor, disc * (0.85f - cloud * 0.6f));
                c += new Color(0.5f, 0.55f, 0.65f) * glow * 0.35f * (1f - disc);
                px[y * W + x] = new Color(Mathf.Clamp01(c.r), Mathf.Clamp01(c.g), Mathf.Clamp01(c.b), 1f);
            }
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ------------------------------------------------------------------
        // Pluie (traits fins) et brume au ras du sol
        // ------------------------------------------------------------------

        static void BuildMenuWeather(Transform root)
        {
            var rainGo = new GameObject("Pluie");
            rainGo.transform.SetParent(root, false);
            rainGo.transform.position = MenuCameraPosition + new Vector3(4f, 14f, 13f);
            var ps = rainGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = 1.3f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.022f);
            main.startColor = new Color(0.7f, 0.76f, 0.9f, 0.3f);
            main.maxParticles = 7000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0f;
            var emission = ps.emission;
            emission.rateOverTime = 4500f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(40f, 0.5f, 34f);
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-1.2f, -0.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-17f, -14f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var renderer = rainGo.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.035f;
            renderer.lengthScale = 2f;
            renderer.sharedMaterial = AdditiveMaterial("Pluie", "Universal Render Pipeline/Particles/Unlit", new Color(0.75f, 0.8f, 0.95f, 0.3f));

            // Brume : grands disques très doux, lents, au ras de la rue.
            var fog = new GameObject("Brume");
            fog.transform.SetParent(root, false);
            fog.transform.localPosition = new Vector3(0f, 0.8f, -12f);
            var fps = fog.AddComponent<ParticleSystem>();
            var fmain = fps.main;
            fmain.startLifetime = 18f;
            fmain.startSpeed = 0.12f;
            fmain.startSize = new ParticleSystem.MinMaxCurve(6f, 11f);
            fmain.startColor = new Color(0.45f, 0.5f, 0.65f, 0.05f);
            fmain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            fmain.maxParticles = 90;
            fmain.prewarm = true;
            var femission = fps.emission;
            femission.rateOverTime = 4.5f;
            var fshape = fps.shape;
            fshape.shapeType = ParticleSystemShapeType.Box;
            fshape.scale = new Vector3(50f, 0.6f, 20f);
            var fogMat = AdditiveMaterial("BrumeDouce", "Universal Render Pipeline/Particles/Unlit", new Color(0.45f, 0.5f, 0.65f, 0.05f));
            fogMat.SetTexture("_BaseMap", SoftDiscTexture());
            fog.GetComponent<ParticleSystemRenderer>().sharedMaterial = fogMat;
        }

        // ------------------------------------------------------------------
        // Le camion « Déménagements Nocturnes » garé à droite, portes arrière ouvertes
        // ------------------------------------------------------------------

        static void BuildMenuTruck(Transform root, Vector3 position, float yaw)
        {
            CreateTruckMaterials();
            var truck = Pivot(root, "Camion du menu", position, yaw);
            const float W = 2.4f, L = 6f, H = 2.5f, F = 1f;
            float hz = L / 2f;

            Box("Plancher", truck, new Vector3(0f, F - 0.06f, 0f), new Vector3(W, 0.12f, L), _truckFloor, false);
            Box("Châssis", truck, new Vector3(0f, F - 0.3f, -0.6f), new Vector3(W - 0.3f, 0.35f, L + 1.6f), _black, false);
            foreach (var side in new[] { -1f, 1f })
            {
                Box("Paroi", truck, new Vector3(side * (W / 2f + 0.04f), F + H / 2f, 0f), new Vector3(0.06f, H, L), _tole, false);
                Box("Flanc extérieur", truck, new Vector3(side * (W / 2f + 0.09f), F + H / 2f, 0f), new Vector3(0.04f, H + 0.1f, L + 0.1f), _toleOut, false);
                Box("Bandeau rouge", truck, new Vector3(side * (W / 2f + 0.115f), F + 0.35f, 0f), new Vector3(0.02f, 0.25f, L + 0.1f), _truckRed, false);
                Label3D(truck, "DÉMÉNAGEMENTS", new Vector3(side * (W / 2f + 0.13f), F + 1.75f, 0f), side * 90f, 0.055f, new Color(0.75f, 0.12f, 0.1f));
                Label3D(truck, "NOCTURNES", new Vector3(side * (W / 2f + 0.13f), F + 1.2f, 0f), side * 90f, 0.045f, new Color(0.1f, 0.12f, 0.18f));
            }
            Box("Paroi avant", truck, new Vector3(0f, F + H / 2f, -hz - 0.04f), new Vector3(W + 0.14f, H, 0.06f), _tole, false);
            Box("Toit", truck, new Vector3(0f, F + H + 0.06f, 0f), new Vector3(W + 0.24f, 0.08f, L + 0.12f), _toleOut, false);

            // Cabine, roues.
            Box("Cabine", truck, new Vector3(0f, 1.5f, -hz - 1.15f), new Vector3(W + 0.1f, 2f, 2f), _cabPaint, false);
            Box("Capot", truck, new Vector3(0f, 0.95f, -hz - 2.4f), new Vector3(W, 0.9f, 0.6f), _cabPaint, false);
            foreach (var z in new[] { -hz - 1.6f, hz - 1.4f, hz - 0.5f })
            foreach (var side in new[] { -1f, 1f })
            {
                Box("Roue", truck, new Vector3(side * (W / 2f - 0.05f), 0.45f, z), new Vector3(0.9f, 0.16f, 0.9f), _rubber, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Jante", truck, new Vector3(side * (W / 2f + 0.12f), 0.45f, z), new Vector3(0.45f, 0.02f, 0.45f), _chrome, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            }

            // Feux arrière rouges (allumés).
            Box("Pare-chocs arrière", truck, new Vector3(0f, F - 0.35f, hz + 0.08f), new Vector3(W + 0.1f, 0.18f, 0.14f), _black, false);
            var tail = GetMaterial("FeuArriereAllume", new Color(0.6f, 0.03f, 0.02f), 0.6f, new Color(4f, 0.12f, 0.06f));
            foreach (var x in new[] { -1f, 1f })
            {
                Box("Feu arrière", truck, new Vector3(x, F - 0.12f, hz + 0.06f), new Vector3(0.2f, 0.12f, 0.03f), tail, false);
                PointLight(truck, "Lueur du feu arrière", new Vector3(x, F - 0.15f, hz + 0.5f), new Color(1f, 0.08f, 0.04f), 1.6f, 4f, false);
            }

            // Portes arrière grandes ouvertes, rabattues contre les flancs.
            foreach (var side in new[] { -1f, 1f })
            {
                var door = Pivot(truck, "Porte arrière ouverte", new Vector3(side * (W / 2f + 0.06f), 0f, hz + 0.02f), side * 100f);
                float half = (W + 0.12f) / 2f;
                Box("Battant", door, new Vector3(-side * half / 2f, F + H / 2f + 0.02f, 0.03f), new Vector3(half, H + 0.1f, 0.05f), _toleOut, false);
                Box("Doublure", door, new Vector3(-side * half / 2f, F + H / 2f, -0.005f), new Vector3(half - 0.04f, H, 0.01f), _tole, false);
                Box("Bande réfléchissante", door, new Vector3(-side * half / 2f, F + 0.25f, 0.058f), new Vector3(half - 0.1f, 0.08f, 0.005f), _truckRed, false);
            }

            // Intérieur chaud : ampoule, quatre sièges, cartons.
            Box("Ampoule", truck, new Vector3(0f, F + H - 0.5f, 0.6f), new Vector3(0.08f, 0.1f, 0.08f), GetMaterial("AmpouleChantier", new Color(1f, 0.85f, 0.6f), 0.9f, new Color(4f, 2.6f, 1.2f)), false, null, PrimitiveType.Sphere);
            PointLight(truck, "Lumière chaude du camion", new Vector3(0f, F + H - 0.6f, 0.6f), new Color(1f, 0.68f, 0.36f), 4f, 8f, false);
            PointLight(truck, "Lumière qui sort du camion", new Vector3(0f, F + 1.2f, hz + 0.8f), new Color(1f, 0.62f, 0.32f), 2.2f, 5f, false);
            foreach (var side in new[] { -1f, 1f })
            foreach (var z in new[] { 0.55f, 1.75f })
            {
                Box("Assise", truck, new Vector3(side * (W / 2f - 0.27f), F + 0.42f, z), new Vector3(0.45f, 0.08f, 0.55f), _seatFabric, false);
                Box("Dossier", truck, new Vector3(side * (W / 2f - 0.05f), F + 0.85f, z), new Vector3(0.08f, 0.75f, 0.5f), _seatFabric, false);
            }
            foreach (var (x, z, s) in new[] { (-0.8f, -2.5f, 0.6f), (-0.75f, -1.9f, 0.5f), (0.8f, -2.4f, 0.55f), (0.75f, -1.8f, 0.45f), (0f, -2.6f, 0.7f) })
                Box("Carton", truck, new Vector3(x, F + s / 2f, z), new Vector3(s * 1.1f, s, s), _cardboard, false);

            // Points de la transition : devant les portes, puis dedans (regard vers la cabine).
            _menuTruckDoor = Pivot(truck, "Transition - devant les portes", new Vector3(0f, F + 1.0f, hz + 3.2f), 180f);
            _menuTruckInside = Pivot(truck, "Transition - dans le camion", new Vector3(0f, F + 1.45f, hz - 1.6f), 180f);
        }

        // ------------------------------------------------------------------
        // Sons : pluie, tonnerre lointain, musique discrète (le néon a sa source 3D)
        // ------------------------------------------------------------------

        static void BuildMenuAudio(Transform root, MenuBackdrop backdrop)
        {
            AudioSource Source(string name)
            {
                var go = new GameObject(name);
                go.transform.SetParent(root, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                return s;
            }
            backdrop.rain = Source("Pluie (son)");
            backdrop.thunder = Source("Tonnerre (son)");
            backdrop.music = Source("Musique du menu");
            backdrop.music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Horror Orchestra [FREE LOOPS]/Dead Orchestra Vol 1 - Menu 1 - music by Valerio Pellegri.wav");
        }

        /// <summary>
        /// Fenêtre percée dans la façade, avec une petite pièce derrière : fond éclairé (ou sombre), murs, rideaux.
        /// Les silhouettes se tiennent dans la pièce ; en se baissant, elles disparaissent derrière l'allège.
        /// Renvoie la fenêtre (parent des silhouettes).
        /// </summary>
        static Transform MenuWindow(Transform parent, Vector3 position, Material roomMat, bool lit, Material wall)
        {
            var root = Pivot(parent, "Fenêtre du menu", position, 0f);
            // La pièce (de z 0,4 à 1,6 derrière la façade).
            Box("Fond de la pièce", root, new Vector3(0f, 0f, 1.6f), new Vector3(1.95f, 2.3f, 0.04f), roomMat, false);
            foreach (var s in new[] { -1f, 1f })
                Box("Mur de la pièce", root, new Vector3(s * 0.97f, 0f, 1f), new Vector3(0.04f, 2.3f, 1.2f), _wallpaper, false);
            Box("Plafond de la pièce", root, new Vector3(0f, 1.15f, 1f), new Vector3(1.95f, 0.04f, 1.2f), _molding, false);
            Box("Sol de la pièce", root, new Vector3(0f, -1.15f, 1f), new Vector3(1.95f, 0.04f, 1.2f), _parquet, false);
            foreach (var s in new[] { -1f, 1f })
                Box("Rideau", root, new Vector3(s * 0.62f, 0.05f, 0.5f), new Vector3(0.36f, 2.05f, 0.03f), lit ? _velvet : darkCurtain(), false);
            // Pas de vraie lumière par fenêtre (le fond lumineux suffit) : sinon trop de lumières, et Unity coupe les projecteurs.

            // Encadrement, croisillons et rebord, sur la façade.
            Box("Encadrement (haut)", root, new Vector3(0f, 1.11f, -0.03f), new Vector3(1.86f, 0.12f, 0.08f), _molding, false);
            Box("Encadrement (bas)", root, new Vector3(0f, -1.11f, -0.03f), new Vector3(1.86f, 0.12f, 0.08f), _molding, false);
            foreach (var s in new[] { -1f, 1f })
                Box("Encadrement (côté)", root, new Vector3(s * 0.87f, 0f, -0.03f), new Vector3(0.12f, 2.34f, 0.08f), _molding, false);
            Box("Croisillon", root, new Vector3(0f, 0f, 0.02f), new Vector3(0.05f, 2.1f, 0.04f), _molding, false);
            Box("Croisillon", root, new Vector3(0f, 0.35f, 0.02f), new Vector3(1.6f, 0.05f, 0.04f), _molding, false);
            Box("Rebord", root, new Vector3(0f, -1.2f, -0.18f), new Vector3(2.05f, 0.1f, 0.35f), _molding, false);
            return root;

            Material darkCurtain() => GetMaterial("RideauSombre", new Color(0.12f, 0.03f, 0.04f), 0.2f);
        }
        static Material SilhouetteMaterial()
        {
            const string path = Root + "/Materials/Silhouette.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", new Color(0.01f, 0.008f, 0.008f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Copie « décor » d'un monstre (sans réseau ni comportement), toute noire sauf ses yeux,
        /// placée entre la fenêtre et le fond éclairé : on n'en voit que l'ombre.
        /// </summary>
        static Transform MonsterSilhouette(GameObject prefab, Transform window, Material silhouette, float height = 2.2f, float pitch = 0f)
        {
            if (prefab == null) return null;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, window);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Silhouette - " + prefab.name;
            // Retire tout ce qui n'est pas visuel. Scripts dans l'ordre inverse d'ajout : les derniers dépendent des premiers.
            var scripts = model.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = scripts.Length - 1; i >= 0; i--) Object.DestroyImmediate(scripts[i]);
            foreach (var c in model.GetComponentsInChildren<Component>(true))
                if (c is UnityEngine.AI.NavMeshAgent or Collider or AudioSource or Light) Object.DestroyImmediate(c);
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                if (t.name == "Yeux") t.gameObject.SetActive(true); // les yeux rouges des chevaliers
                if (t.name == "Chariot de ménage") Object.DestroyImmediate(t.gameObject); // il dépasserait de la fenêtre
            }

            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                bool eye = r.name.StartsWith("Oeil") || r.name.StartsWith("Œil");
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (!eye) mats[i] = silhouette;
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Mise à l'échelle et placement : le haut du corps dans la fenêtre.
            model.transform.localRotation = Quaternion.Euler(pitch, 180f, 0f); // tourné vers la rue
            var b = WorldBounds(model);
            float scale = height / Mathf.Max(0.01f, pitch != 0f ? Mathf.Max(b.size.x, b.size.z) : b.size.y);
            if (pitch == 0f) scale = Mathf.Min(scale, 1.8f / Mathf.Max(0.01f, b.size.x)); // tient dans la largeur de la pièce
            model.transform.localScale *= scale;
            b = WorldBounds(model);
            // Il doit tenir dans la profondeur de la pièce : une ombre peut être aplatie sans que ça se voie.
            if (pitch == 0f && b.size.z > 0.9f)
            {
                var s = model.transform.localScale;
                model.transform.localScale = new Vector3(s.x, s.y, s.z * 0.9f / b.size.z);
                b = WorldBounds(model);
            }
            var target = pitch != 0f ? window.position : window.position + new Vector3(0f, -0.25f, 0.95f);
            // Tête vers le haut de la fenêtre : on aligne le haut du modèle.
            var offset = pitch != 0f ? target - b.center : new Vector3(target.x - b.center.x, target.y + 0.75f - b.max.y, target.z - b.center.z);
            model.transform.position += offset;
            return model.transform;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
