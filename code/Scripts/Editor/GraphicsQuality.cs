using HotelDeNuit.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Rendu « cinéma » de l'hôtel, appliqué à chaque reconstruction de la scène :
    /// réglages URP (ombres, SSAO plus marqué), post-traitement (ACES, étalonnage, halo, grain,
    /// aberration chromatique), et sondes de réflexion dans chaque pièce (parquet et marbre reflètent les lampes).
    /// </summary>
    public static class GraphicsQuality
    {
        const string ProfilePath = "Assets/_HotelDeNuit/Settings/Ambiance_Cinema.asset";

        public static void Apply()
        {
            ConfigurePipelines();
            QualitySettings.realtimeReflectionProbes = true;
        }

        // ------------------------------------------------------------------
        // URP : ombres et SSAO
        // ------------------------------------------------------------------

        static void ConfigurePipelines()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset", new[] { "Assets/Settings" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetDatabase.GUIDToAssetPath(guid));
                var so = new SerializedObject(asset);
                Set(so, "m_AdditionalLightsShadowmapResolution", 4096); // assez de place pour les ombres des lampes
                Set(so, "m_AdditionalLightsPerObjectLimit", 8);          // un objet peut être éclairé par 8 lampes
                Set(so, "m_SoftShadowsSupported", true);
                Set(so, "m_ReflectionProbeBlending", true);
                Set(so, "m_ReflectionProbeBoxProjection", true);
                Set(so, "m_SupportsLightCookies", true);                // faisceau de la lampe torche
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // SSAO : ombre de contact dans les coins, sous les meubles, entre les objets.
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets/Settings" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (var feature in data.rendererFeatures)
                {
                    if (feature == null || feature.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    feature.SetActive(true);
                    var so = new SerializedObject(feature);
                    Set(so, "m_Settings.Intensity", 1.6f);
                    Set(so, "m_Settings.Radius", 0.45f);
                    Set(so, "m_Settings.DirectLightingStrength", 0.55f);
                    Set(so, "m_Settings.Falloff", 40f);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            AssetDatabase.SaveAssets();
        }

        static void Set(SerializedObject so, string path, object value)
        {
            var p = so.FindProperty(path);
            if (p == null) return;
            switch (value)
            {
                case bool b: p.boolValue = b; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
            }
        }

        // ------------------------------------------------------------------
        // Post-traitement
        // ------------------------------------------------------------------

        /// <summary>Volume global : profil refait à neuf à chaque reconstruction.</summary>
        public static void CreateVolume()
        {
            AssetDatabase.DeleteAsset(ProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);

            // Couleurs de film : ACES, contraste, couleurs un peu éteintes, ombres froides et lumières chaudes.
            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.Override(TonemappingMode.ACES);

            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.5f); // +0,5 : on devine le décor hors des lumières
            color.contrast.Override(18f);
            color.saturation.Override(-18f);

            var smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(0.94f, 0.98f, 1.06f, 0.06f));    // ombres bleutées, légèrement relevées
            smh.highlights.Override(new Vector4(1.06f, 1.0f, 0.92f, 0f));     // lumières chaudes

            var lift = profile.Add<LiftGammaGain>(true);
            lift.lift.Override(new Vector4(1f, 1f, 1f, 0f));                // noirs profonds sans être bouchés

            // Halo doux autour des ampoules.
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.9f);
            bloom.scatter.Override(0.72f);
            // Plafond : un point surexposé ne peut plus s'étaler en énorme halo sur l'écran.
            bloom.clamp.Override(12f);
            bloom.tint.Override(new Color(1f, 0.86f, 0.7f));

            // Objectif de caméra : vignettage, aberration sur les bords, très léger effet fish-eye.
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.35f); // 0,35 au maximum
            vignette.smoothness.Override(0.55f);
            vignette.color.Override(new Color(0.02f, 0.01f, 0.01f));

            var chroma = profile.Add<ChromaticAberration>(true);
            chroma.intensity.Override(0.12f);

            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(-0.08f);
            lens.scale.Override(1.02f);

            // Grain de pellicule.
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium4);
            grain.intensity.Override(0.32f);
            grain.response.Override(0.75f);

            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volumeGo = new GameObject("Ambiance (post-process)");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        const string EntranceProfilePath = "Assets/_HotelDeNuit/Settings/Ambiance_Entree.asset";

        /// <summary>
        /// L'entrée de l'hôtel (dehors) garde l'ancien rendu : un Volume local, prioritaire, qui annule les
        /// réglages « cinéma » (étalonnage, aberration, déformation) et remet l'ancien halo, vignettage et grain.
        /// Plus l'ancienne brume (AmbianceZone). L'intérieur de l'hôtel garde le nouveau rendu.
        /// </summary>
        public static void CreateEntranceZone(Bounds zone)
        {
            AssetDatabase.DeleteAsset(EntranceProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, EntranceProfilePath);

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0f);
            color.contrast.Override(0f);
            color.saturation.Override(0f);
            var smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(1f, 1f, 1f, 0f));
            smh.highlights.Override(new Vector4(1f, 1f, 1f, 0f));
            profile.Add<LiftGammaGain>(true).lift.Override(new Vector4(1f, 1f, 1f, 0f));
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.6f);
            bloom.scatter.Override(0.7f);
            bloom.clamp.Override(12f);
            bloom.tint.Override(Color.white);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.35f);
            vignette.smoothness.Override(0.5f);
            vignette.color.Override(Color.black);
            profile.Add<ChromaticAberration>(true).intensity.Override(0f);
            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);
            lens.scale.Override(1f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Medium3);
            grain.intensity.Override(0.35f);
            grain.response.Override(0.8f);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Ambiance de l'entrée (ancien rendu)");
            go.layer = 2; // « Ignore Raycast » : la zone ne gêne ni les interactions ni la vue des monstres
            go.transform.position = zone.center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = zone.size;
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.priority = 10f;
            volume.blendDistance = 2.5f; // fondu en passant la porte
            volume.sharedProfile = profile;
            var fog = go.AddComponent<AmbianceZone>();
            fog.bounds = zone;
        }

        const string ShopProfilePath = "Assets/_HotelDeNuit/Settings/Ambiance_Boutique.asset";

        /// <summary>
        /// La boutique est un lieu sûr et lumineux : image plus claire, peu de vignettage,
        /// presque pas de brume, pour bien voir les objets exposés.
        /// </summary>
        public static void CreateShopZone(Bounds zone, string label = "Boutique")
        {
            string profilePath = label == "Boutique" ? ShopProfilePath : "Assets/_HotelDeNuit/Settings/Ambiance_" + label + ".asset";
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, profilePath);

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(1.1f);
            color.contrast.Override(4f);
            color.saturation.Override(5f);
            var smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(1f, 1f, 1f, 0.05f)); // ombres débouchées
            smh.highlights.Override(new Vector4(1.04f, 1f, 0.95f, 0f));
            profile.Add<LiftGammaGain>(true).lift.Override(new Vector4(1f, 1f, 1f, 0.02f));
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.7f);
            bloom.clamp.Override(12f);
            bloom.tint.Override(new Color(1f, 0.9f, 0.75f));
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.18f);
            profile.Add<ChromaticAberration>(true).intensity.Override(0f);
            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(0f);
            lens.scale.Override(1f);
            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.Override(0.12f);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Ambiance lumineuse - " + label);
            go.layer = 2; // « Ignore Raycast »
            go.transform.position = zone.center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = zone.size;
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.priority = 10f;
            volume.blendDistance = 1f;
            volume.sharedProfile = profile;
            var fog = go.AddComponent<AmbianceZone>();
            fog.bounds = zone;
            fog.fogColor = new Color(0.05f, 0.04f, 0.035f);
            fog.fogDensity = 0.004f;
            fog.blendSpeed = 4f;
        }

        const string BasementProfilePath = "Assets/_HotelDeNuit/Settings/Ambiance_SousSol.asset";

        /// <summary>
        /// Image de la cinématique du sous-sol : noirs écrasés, couleurs tirées vers le rouge, vignettage
        /// très lourd, aberration et grain forts, objectif déformé : une vision, pas une scène.
        /// </summary>
        public static void CreateBasementZone(Bounds zone)
        {
            AssetDatabase.DeleteAsset(BasementProfilePath);
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, BasementProfilePath);

            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var color = profile.Add<ColorAdjustments>(true);
            color.postExposure.Override(0.9f);
            color.contrast.Override(30f);
            color.saturation.Override(-5f);
            color.colorFilter.Override(new Color(1f, 0.82f, 0.8f));
            var smh = profile.Add<ShadowsMidtonesHighlights>(true);
            smh.shadows.Override(new Vector4(1.15f, 0.9f, 0.9f, -0.08f));
            smh.highlights.Override(new Vector4(1.08f, 0.98f, 0.9f, 0f));
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.8f);
            bloom.intensity.Override(1.6f);
            bloom.scatter.Override(0.8f);
            bloom.tint.Override(new Color(1f, 0.6f, 0.45f));
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.Override(0.35f);
            vignette.smoothness.Override(0.6f);
            vignette.color.Override(new Color(0.08f, 0f, 0f));
            profile.Add<ChromaticAberration>(true).intensity.Override(0.45f);
            var lens = profile.Add<LensDistortion>(true);
            lens.intensity.Override(-0.22f);
            lens.scale.Override(1.05f);
            var grain = profile.Add<FilmGrain>(true);
            grain.type.Override(FilmGrainLookup.Large02);
            grain.intensity.Override(0.65f);
            grain.response.Override(0.6f);
            foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("Ambiance du sous-sol (cinématique)");
            go.layer = 2; // « Ignore Raycast »
            go.transform.position = zone.center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = zone.size;
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.priority = 20f;
            volume.sharedProfile = profile;
        }

        // ------------------------------------------------------------------
        // Réflexions
        // ------------------------------------------------------------------

        /// <summary>
        /// Une sonde de réflexion par pièce (projection en boîte) : les sols cirés, le marbre et le métal
        /// reflètent les lampes de la pièce. Calculée une fois au lancement.
        /// </summary>
        public static void AddReflectionProbes(float ceiling)
        {
            var group = new GameObject("Sondes de réflexion").transform;
            foreach (var layout in Object.FindObjectsByType<LevelLayout>())
            {
                if (layout.rooms == null) continue;
                foreach (var room in layout.rooms)
                {
                    var b = room.bounds;
                    if (b.size.x < 1f || b.size.z < 1f) continue;
                    var go = new GameObject("Réflexion - " + room.name);
                    go.transform.SetParent(group, false);
                    go.transform.position = new Vector3(b.center.x, ceiling / 2f, b.center.z);
                    var probe = go.AddComponent<ReflectionProbe>();
                    probe.mode = ReflectionProbeMode.Realtime;
                    probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
                    probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                    probe.resolution = 128;
                    probe.size = new Vector3(b.size.x, ceiling, b.size.z);
                    probe.boxProjection = true;
                    probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                    probe.backgroundColor = Color.black;
                    probe.intensity = 1f;
                    probe.blendDistance = 0.5f;
                    // Avec des ombres : sinon le clair de lune « traverse » le plafond dans le reflet
                    // et le marbre du hall paraît tout bleu.
                    probe.shadowDistance = 25f;
                }
            }
            RenderSettings.reflectionIntensity = 1f;
        }
    }
}

namespace HotelDeNuit.EditorTools
{
    using System.Collections.Generic;
    using System.Linq;
    using HotelDeNuit.World;
    using static CouloirTestBuilder;

    /// <summary>
    /// Lampes « pratiques » ajoutées dans chaque étage après sa construction (d'après les pièces de son LevelLayout) :
    /// appliques tous les 7 m dans les couloirs (une sur trois grésille), lampe de chevet ou lampadaire dans les chambres
    /// et petites pièces, lustre dans les grandes salles, lueur rouge des panneaux SORTIE, clair de lune froid aux fenêtres.
    /// Une pièce sur cinq reste volontairement noire. Seuls les lustres projettent des ombres ; les portées restent courtes
    /// pour ne pas dépasser ~8 lumières temps réel visibles en même temps.
    /// </summary>
    public static class PracticalLights
    {
        static readonly Color Warm = new Color32(0xFF, 0xB8, 0x68, 0xFF);
        static readonly Color Moon = new Color32(0x8A, 0xA4, 0xFF, 0xFF);
        static readonly Color ExitRed = new(1f, 0.16f, 0.1f);
        static Material _brass, _shade, _pole;
        static int _count;
        static bool _wallLit;

        public static void AddAll()
        {
            Physics.SyncTransforms();
            _brass = GetMaterial("AppliqueLaiton", new Color(0.78f, 0.58f, 0.25f), 0.8f);
            _shade = GetMaterial("AppliqueAbatJour", new Color(1f, 0.85f, 0.6f), 0.3f, new Color(1f, 0.72f, 0.41f) * 2.2f);
            _pole = GetMaterial("LampadairePied", new Color(0.12f, 0.1f, 0.08f), 0.6f);
            _count = 0;
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include).ToList();
            foreach (var layout in Object.FindObjectsByType<LevelLayout>())
            {
                if (layout.rooms == null) continue;
                if (layout.levelNumber == 6) continue; // le parking n'a que ses néons
                var parent = layout.poweredLights != null ? layout.poweredLights : layout.transform;
                var root = new GameObject("Lampes pratiques (étage " + layout.levelNumber + ")").transform;
                root.SetParent(parent, false);
                root.position = Vector3.zero;
                root.rotation = Quaternion.identity;
                foreach (var room in layout.rooms) Light(room, root, lights);
            }
            ExitSigns();
            Debug.Log("[Hotel de Nuit] Lampes pratiques ajoutées : " + _count);
        }

        /// <summary>
        /// Budget d'ombres (PC visé : GTX 1060, 60 i/s en 1080p à 4 joueurs) : dans chaque pièce, seule la lumière
        /// la plus forte projette des ombres ; les autres passent en « No Shadows » avec une portée un peu réduite.
        /// Les projecteurs (spots) et la lune gardent leurs ombres.
        /// </summary>
        [MenuItem("Hotel de Nuit/Éclairage/Appliquer le budget d'ombres (scène ouverte)")]
        static void ShadowBudgetMenu()
        {
            ShadowBudget();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }

        public static void ShadowBudget()
        {
            var lights = Object.FindObjectsByType<Light>(FindObjectsInactive.Include);
            var keep = new System.Collections.Generic.HashSet<Light>();
            foreach (var layout in Object.FindObjectsByType<LevelLayout>())
            foreach (var room in layout.rooms)
            {
                Light best = null;
                float bestScore = 0f;
                foreach (var l in lights)
                {
                    if (l.type != LightType.Point || l.shadows == LightShadows.None || !room.bounds.Contains(l.transform.position)) continue;
                    float score = l.intensity * l.range;
                    if (score > bestScore) { bestScore = score; best = l; }
                }
                if (best != null) keep.Add(best);
            }
            int kept = 0, removed = 0;
            foreach (var l in lights)
            {
                if (l.type != LightType.Point) { if (l.shadows != LightShadows.None) kept++; continue; }
                if (l.shadows == LightShadows.None) continue;
                if (keep.Contains(l)) { kept++; continue; }
                l.shadows = LightShadows.None;
                l.range = Mathf.Max(2.5f, l.range * 0.85f);
                EditorUtility.SetDirty(l);
                removed++;
            }
            Debug.Log("[Hotel de Nuit] Budget d'ombres : " + kept + " lumières gardent leurs ombres, " + removed + " passent sans ombre.");
        }

        static void Light(LevelLayout.RoomInfo room, Transform root, List<Light> existing)
        {
            var b = room.bounds;
            float w = b.size.x, l = b.size.z, area = w * l;
            string n = room.name.ToLowerInvariant();
            if (n.Contains("ascenseur") || n.Contains("arrivée") || n.Contains("entrée")) return; // déjà éclairées
            int already = existing.Count(x => x != null && x.enabled && x.type != LightType.Directional && Inside(b, x.transform.position));
            bool corridor = n.Contains("couloir") || n.Contains("aile") || n == "service" || Mathf.Max(w, l) / Mathf.Max(0.1f, Mathf.Min(w, l)) > 3.2f && Mathf.Min(w, l) <= 4.5f;
            int hash = Mathf.Abs(room.name.GetHashCode());
            if (!corridor && hash % 5 == 0) return; // zone volontairement sombre

            _wallLit = existing.Any(x => x != null && x.enabled && x.type == LightType.Point && Inside(b, x.transform.position) && x.transform.position.y < 2.3f);
            if (corridor) Sconces(b, root, already);
            else if (area >= 120f) { if (already < 2) Chandelier(b, root); }
            else if (already < 1) FloorLamp(b, root, hash);
            MoonWindow(b, root);
        }

        static bool Inside(Bounds b, Vector3 p) => p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z && p.y > -1f && p.y < 8f;

        // --- Couloirs : appliques tous les 7 m, en quinconce ---
        static void Sconces(Bounds b, Transform root, int already)
        {
            bool alongZ = b.size.z >= b.size.x;
            float length = alongZ ? b.size.z : b.size.x;
            int count = Mathf.FloorToInt((length - 2f) / 7f) + 1;
            if (_wallLit) return; // le couloir a déjà des appliques à hauteur des murs
            for (int i = 0; i < count; i++)
            {
                float along = (alongZ ? b.min.z : b.min.x) + 1.5f + i * 7f + (length - 3f - (count - 1) * 7f) / 2f;
                var center = alongZ ? new Vector3(b.center.x, 1.95f, along) : new Vector3(along, 1.95f, b.center.z);
                var dir = (alongZ ? Vector3.right : Vector3.forward) * (i % 2 == 0 ? -1f : 1f);
                if (!Physics.Raycast(center, dir, out var hit, 4f) || Vector3.Dot(hit.normal, dir) > -0.5f) continue;
                Sconce(root, hit.point + hit.normal * 0.02f, hit.normal, i % 3 == 1);
            }
        }

        static void Sconce(Transform root, Vector3 wall, Vector3 normal, bool flicker)
        {
            var t = new GameObject("Applique").transform;
            t.SetParent(root, false);
            t.position = wall;
            t.rotation = Quaternion.LookRotation(normal);
            Part(t, PrimitiveType.Cube, new Vector3(0f, 0f, 0.015f), new Vector3(0.12f, 0.22f, 0.03f), _brass);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.1f), new Vector3(0.025f, 0.08f, 0.025f), _brass, new Vector3(90f, 0f, 0f));
            var shade = Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0.18f), new Vector3(0.16f, 0.07f, 0.16f), _shade);
            var light = AddLight(t, new Vector3(0f, 0.05f, 0.3f), Warm, 2f, 5f, false);
            if (flicker)
            {
                var fl = light.gameObject.AddComponent<FlickeringLight>();
                fl.baseIntensity = 2f;
                fl.flickerAmount = 0.35f;
                fl.blackoutChance = 0.12f;
                fl.bulbRenderer = shade.GetComponent<Renderer>();
            }
        }

        // --- Grandes salles : lustre (seule lumière avec ombres) ---
        static void Chandelier(Bounds b, Transform root)
        {
            var c = new Vector3(b.center.x, 1.5f, b.center.z);
            float ceiling = Physics.Raycast(c, Vector3.up, out var hit, 8f) ? hit.point.y : 3.2f;
            var t = new GameObject("Lustre").transform;
            t.SetParent(root, false);
            t.position = new Vector3(c.x, ceiling, c.z);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, -0.3f, 0f), new Vector3(0.02f, 0.3f, 0.02f), _brass);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, -0.65f, 0f), new Vector3(0.7f, 0.02f, 0.7f), _brass);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Part(t, PrimitiveType.Cylinder, new Vector3(Mathf.Cos(a) * 0.33f, -0.58f, Mathf.Sin(a) * 0.33f), new Vector3(0.05f, 0.06f, 0.05f), _shade);
            }
            float range = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) * 0.45f, 7f, 11f);
            AddLight(t, new Vector3(0f, -0.8f, 0f), Warm, 3f, range, true);
        }

        // --- Chambres et petites pièces : lampadaire dans un coin ---
        static void FloorLamp(Bounds b, Transform root, int hash)
        {
            var c = new Vector3(b.center.x, 0.8f, b.center.z);
            var corner = new Vector3((hash & 1) == 0 ? -1f : 1f, 0f, (hash & 2) == 0 ? -1f : 1f).normalized;
            float reach = Physics.Raycast(c, corner, out var hit, 12f) ? hit.distance - 0.55f : Mathf.Min(b.extents.x, b.extents.z) - 0.6f;
            if (reach < 0.5f) return;
            var p = c + corner * reach;
            if (!Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var floor, 3f)) return;
            var t = new GameObject("Lampadaire").transform;
            t.SetParent(root, false);
            t.position = floor.point;
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0f), new Vector3(0.28f, 0.015f, 0.28f), _pole);
            Part(t, PrimitiveType.Cylinder, new Vector3(0f, 0.75f, 0f), new Vector3(0.03f, 0.75f, 0.03f), _pole);
            var shade = Part(t, PrimitiveType.Cylinder, new Vector3(0f, 1.55f, 0f), new Vector3(0.38f, 0.14f, 0.38f), _shade);
            AddLight(t, new Vector3(0f, 1.45f, 0f), Warm, 1.4f, 4.5f, false);
        }

        // --- Clair de lune froid par une fenêtre de la pièce ---
        static void MoonWindow(Bounds b, Transform root)
        {
            var grown = new Bounds(b.center, b.size + new Vector3(1f, 0f, 1f));
            var window = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)
                .FirstOrDefault(r => r.name == "Vitre" && r.sharedMaterial != null && r.sharedMaterial.name == "Fenetre" && Inside(grown, r.bounds.center));
            if (window == null) return;
            var w = window.bounds.center;
            var inward = new Vector3(b.center.x - w.x, 0f, b.center.z - w.z).normalized;
            AddLight(root, w + inward * 0.9f, Moon, 0.7f, 4.5f, false, "Clair de lune");
        }

        // --- Panneaux SORTIE : texte rouge et petite lueur rouge ---
        static void ExitSigns()
        {
            foreach (var tm in Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
            {
                if (tm.text == null || !tm.text.Contains("SORTIE")) continue;
                tm.color = new Color(1f, 0.2f, 0.12f);
                AddLight(tm.transform, new Vector3(0f, 0f, -0.35f), ExitRed, 0.9f, 2.8f, false, "Lueur SORTIE");
            }
        }

        static Light AddLight(Transform parent, Vector3 local, Color color, float intensity, float range, bool shadows, string name = "Lumière")
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            l.renderMode = shadows ? LightRenderMode.ForcePixel : LightRenderMode.Auto;
            _count++;
            return l;
        }

        static GameObject Part(Transform parent, PrimitiveType type, Vector3 local, Vector3 scale, Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }
    }
}
