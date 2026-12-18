using System.Collections.Generic;
using System.IO;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Captures de chaque état de la Femme de Ménage et des chevaliers en statue, dans un petit studio
        /// (scène temporaire, rien n'est modifié dans la scène ouverte). Dossier daté à côté du projet : Captures/AAAA-MM-JJ_hhmm.
        /// </summary>
        static void CaptureLevel3MonstersMenu()
        {
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Captures", System.DateTime.Now.ToString("yyyy-MM-dd_HHmm")));
            CaptureLevel3Monsters(folder);
            EditorUtility.RevealInFinder(folder);
        }

        public static void CaptureLevel3Monsters(string folder) => Level3Builder.CaptureMonsters(folder);

        static void BestiaryPhotosMenu() => Level3Builder.RenderBestiaryPhotos();

        static partial class Level3Builder
        {
            static readonly Vector3 Studio = new(0f, -200f, 0f);
            const int CaptureW = 1600, CaptureH = 1000;

            /// <summary>
            /// Photos carrées du carnet de l'équipe de nuit (Resources/Bestiaire) pour les monstres du Level 3, prises
            /// dans le studio des captures : le rendu « photo de prefab » de BackOffice sortait noir avec leur nouveau corps.
            /// </summary>
            public static void RenderBestiaryPhotos()
            {
                CreateMaterials();
                CreateMaterials3();
                CreateMonsterMaterials();
                var maidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/FemmeDeMenage.prefab");
                var knightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/Chevalier.prefab");
                if (maidPrefab == null || knightPrefab == null) { Debug.LogWarning("[Hotel de Nuit] Photos du carnet : prefabs du Level 3 introuvables."); return; }
                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "_HotelDeNuit/Resources/Bestiaire"));

                var previous = SceneManager.GetActiveScene();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var ambientMode = RenderSettings.ambientMode;
                var ambient = RenderSettings.ambientLight;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.16f, 0.16f, 0.18f);
                try
                {
                    var room = BuildStudio();

                    // La Femme de Ménage vient de repérer quelqu'un : arrêt net, tête tournée.
                    var maid = (GameObject)PrefabUtility.InstantiatePrefab(maidPrefab, scene);
                    maid.transform.SetPositionAndRotation(Studio + new Vector3(0.6f, 0f, -0.4f), Quaternion.Euler(0f, 30f, 0f));
                    maid.GetComponent<MaidRig>().Preview(MaidState.Poursuite, 0.15f, 0, 0f);
                    if (maid.GetComponent<MaidRig>().cart != null) maid.GetComponent<MaidRig>().cart.gameObject.SetActive(false); // le chariot la cacherait
                    Capture(folder, "FemmeDeMenage", Studio + new Vector3(2.0f, 1.65f, 2.2f), Studio + new Vector3(0.6f, 1.15f, -0.4f), 512, 512);
                    var cart = maid.GetComponent<MaidRig>().cart;
                    Object.DestroyImmediate(maid);
                    if (cart != null) Object.DestroyImmediate(cart.gameObject);

                    // Un chevalier réveillé qui vous a vu (yeux allumés).
                    Plinth(room, new Vector3(0f, 0f, -0.6f), 0f);
                    var knight = (GameObject)PrefabUtility.InstantiatePrefab(knightPrefab, scene);
                    knight.transform.SetPositionAndRotation(Studio + new Vector3(0.4f, 0f, 0.8f), Quaternion.Euler(0f, 15f, 0f));
                    foreach (var ps in knight.GetComponentsInChildren<ParticleSystem>()) ps.Clear(true);
                    knight.GetComponent<KnightStatueRig>().Preview(KnightStatueRig.PreviewMode.ChasseVoit);
                    Capture(folder, "Chevalier", Studio + new Vector3(2.2f, 1.8f, 4.0f), Studio + new Vector3(0.35f, 1.2f, 0.7f), 512, 512);
                    Object.DestroyImmediate(knight);
                }
                finally
                {
                    RenderSettings.ambientMode = ambientMode;
                    RenderSettings.ambientLight = ambient;
                    if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
                AssetDatabase.ImportAsset("Assets/_HotelDeNuit/Resources/Bestiaire/FemmeDeMenage.png");
                AssetDatabase.ImportAsset("Assets/_HotelDeNuit/Resources/Bestiaire/Chevalier.png");
                Debug.Log("[Hotel de Nuit] Photos du carnet (Level 3) mises à jour.");
            }

            public static void CaptureMonsters(string folder)
            {
                Directory.CreateDirectory(folder);
                CreateMaterials();
                CreateMaterials3();
                CreateMonsterMaterials();
                _statueName = 0;
                var maidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/FemmeDeMenage.prefab") ?? BuildMaidPrefab();
                var knightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/Chevalier.prefab") ?? BuildKnightPrefab();

                var previous = SceneManager.GetActiveScene();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                SceneManager.SetActiveScene(scene);
                var ambientMode = RenderSettings.ambientMode;
                var ambient = RenderSettings.ambientLight;
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = new Color(0.13f, 0.13f, 0.15f);
                var shots = new List<string>();
                try
                {
                    var room = BuildStudio();

                    // ---------------- Femme de Ménage ----------------
                    var maid = (GameObject)PrefabUtility.InstantiatePrefab(maidPrefab, scene);
                    var mt = maid.transform;
                    var rig = maid.GetComponent<MaidRig>();
                    void MaidShot(string name, MaidState state, float time, int cracks, float speed, float yaw, Vector3 offset, Vector3 from, Vector3 to)
                    {
                        mt.SetPositionAndRotation(Studio + new Vector3(0.6f, 0f, -0.4f), Quaternion.Euler(0f, yaw, 0f));
                        rig.Preview(state, time, cracks, speed);
                        mt.position += mt.rotation * offset; // en poursuite : elle a laissé le chariot derrière elle
                        foreach (var ps in maid.GetComponentsInChildren<ParticleSystem>()) ps.Simulate(1.2f, true, true);
                        shots.Add(Capture(folder, name, Studio + from, Studio + to));
                    }
                    var wide = new Vector3(3.0f, 1.6f, 3.2f);
                    var aim = new Vector3(0.5f, 1.2f, -0.3f);
                    MaidShot("femme_01_vers_chambre_pousse_le_chariot", MaidState.VersChambre, 3f, 0, 1.1f, 65f, Vector3.zero, wide, aim);
                    MaidShot("femme_02_menage_essuie_et_plie", MaidState.Menage, 2.4f, 0, 0f, 60f, Vector3.zero, wide, aim);
                    MaidShot("femme_03_repere_un_joueur_arret_net_tete_90", MaidState.Poursuite, 0.15f, 0, 0f, 25f, Vector3.zero, new Vector3(2.2f, 1.9f, 2.6f), new Vector3(0.6f, 1.6f, -0.2f));
                    MaidShot("femme_04_poursuite_chariot_lache", MaidState.Poursuite, 2.5f, 0, 3f, 65f, new Vector3(0f, 0f, 2f), new Vector3(3.6f, 1.7f, 4.4f), new Vector3(1.4f, 1.1f, 0.2f));
                    MaidShot("femme_05_escorte_joueur_dans_le_sac", MaidState.Escorte, 3f, 0, 1.1f, 65f, Vector3.zero, wide, aim);
                    MaidShot("femme_06_depot_du_linge_dos_tourne", MaidState.DepotLinge, 2f, 0, 0f, 200f, Vector3.zero, wide, aim);
                    MaidShot("femme_07_etourdie_mains_sur_le_masque", MaidState.Etourdie, 0.4f, 2, 0f, 25f, Vector3.zero, new Vector3(2.4f, 1.8f, 2.8f), new Vector3(0.6f, 1.5f, -0.2f));
                    MaidShot("femme_08_masque_gros_plan_3_coups", MaidState.VersChambre, 3f, 3, 0f, 15f, Vector3.zero, new Vector3(1.0f, 2.05f, 0.75f), new Vector3(0.6f, 1.98f, -0.3f));
                    // Cachée : invisible (inchangé) ; pas de capture utile.
                    var cartAfter = rig.cart;
                    Object.DestroyImmediate(maid);
                    if (cartAfter != null) Object.DestroyImmediate(cartAfter.gameObject);

                    // ---------------- Chevaliers en statue ----------------
                    Plinth(room, new Vector3(0f, 0f, -0.6f), 0f);
                    var knight = (GameObject)PrefabUtility.InstantiatePrefab(knightPrefab, scene);
                    var kt = knight.transform;
                    var krig = knight.GetComponent<KnightStatueRig>();
                    var fx = new List<GameObject>();
                    void KnightShot(string name, KnightStatueRig.PreviewMode mode, Vector3 offset, Vector3 from, Vector3 to, System.Action extra = null)
                    {
                        kt.SetPositionAndRotation(Studio + new Vector3(0f, 0f, -0.6f) + offset, Quaternion.Euler(0f, offset == Vector3.zero ? 0f : 15f, 0f));
                        foreach (var ps in knight.GetComponentsInChildren<ParticleSystem>()) ps.Clear(true);
                        krig.Preview(mode);
                        extra?.Invoke();
                        shots.Add(Capture(folder, name, Studio + from, Studio + to));
                        foreach (var f in fx) if (f != null) Object.DestroyImmediate(f);
                        fx.Clear();
                    }
                    var kWide = new Vector3(2.6f, 1.7f, 3.4f);
                    var kAim = new Vector3(0f, 1.3f, -0.4f);
                    KnightShot("chevalier_01_statue_veil_0", KnightStatueRig.PreviewMode.Statue, Vector3.zero, kWide, kAim);
                    KnightShot("chevalier_02_socle_grave", KnightStatueRig.PreviewMode.Statue, Vector3.zero, new Vector3(0.5f, 0.5f, 1.3f), new Vector3(0f, 0.2f, -0.1f));
                    KnightShot("chevalier_03_reveil_tete_poussiere", KnightStatueRig.PreviewMode.Reveil, Vector3.zero, kWide, kAim,
                        () => krig.dust.Simulate(0.5f, true, true));
                    KnightShot("chevalier_04_chasse_veil_1", KnightStatueRig.PreviewMode.Chasse, new Vector3(0.4f, 0f, 1.4f), new Vector3(2.8f, 1.6f, 4.6f), new Vector3(0.2f, 1.2f, 0.6f),
                        () => { krig.chips.transform.position = kt.position + kt.right * 0.12f; krig.chips.Emit(8); krig.chips.Simulate(0.15f, true, false); });
                    KnightShot("chevalier_05_chasse_voit_un_joueur_yeux", KnightStatueRig.PreviewMode.ChasseVoit, new Vector3(0.4f, 0f, 1.4f), new Vector3(0.9f, 2.0f, 2.7f), new Vector3(0.35f, 1.95f, 0.8f));
                    KnightShot("chevalier_06_figee_par_un_coup_etincelles", KnightStatueRig.PreviewMode.Figee, new Vector3(0.4f, 0f, 1.4f), new Vector3(2.8f, 1.6f, 4.6f), new Vector3(0.2f, 1.2f, 0.6f),
                        () =>
                        {
                            var p = kt.position + new Vector3(0f, 1.45f, 0.25f);
                            var sparks = HitFeedback.StoneSparks(p, -(Studio + new Vector3(2.8f, 1.6f, 4.6f) - p).normalized);
                            if (sparks != null) { sparks.Simulate(0.07f, true, true); fx.Add(sparks.gameObject); }
                        });
                    KnightShot("chevalier_07_attaque_coup_d_epee", KnightStatueRig.PreviewMode.Attaque, new Vector3(0.4f, 0f, 1.4f), new Vector3(3.3f, 1.5f, 3.4f), new Vector3(0.2f, 1.3f, 1f));
                    KnightShot("chevalier_08_retour_fissures_qui_s_eteignent", KnightStatueRig.PreviewMode.Retour, Vector3.zero, kWide, kAim);

                    ContactSheet(folder, "planche_femme_de_menage", shots.FindAll(s => Path.GetFileName(s).StartsWith("femme")));
                    ContactSheet(folder, "planche_chevaliers", shots.FindAll(s => Path.GetFileName(s).StartsWith("chevalier")));
                }
                finally
                {
                    RenderSettings.ambientMode = ambientMode;
                    RenderSettings.ambientLight = ambient;
                    if (previous.IsValid()) SceneManager.SetActiveScene(previous);
                    EditorSceneManager.CloseScene(scene, true);
                }
                Debug.Log("[Hotel de Nuit] " + shots.Count + " captures des monstres du Level 3 dans " + folder);
            }

            /// <summary>Un coin de chambre hantée : moquette, papier peint fané, lambris, applique, éclairage d'ambiance.</summary>
            static Transform BuildStudio()
            {
                var room = new GameObject("Studio de capture").transform;
                room.position = Studio;
                Box("Moquette", room, new Vector3(0f, -0.05f, 0f), new Vector3(12f, 0.1f, 12f), _fadedCarpet);
                Box("Mur du fond", room, new Vector3(0f, 1.6f, -2.6f), new Vector3(12f, 3.2f, 0.12f), _fadedWall);
                Box("Mur de gauche", room, new Vector3(-3.4f, 1.6f, 0f), new Vector3(0.12f, 3.2f, 12f), _fadedWall);
                Box("Lambris", room, new Vector3(0f, 0.5f, -2.52f), new Vector3(12f, 1f, 0.06f), _wainscot, false);
                Box("Lambris", room, new Vector3(-3.32f, 0.5f, 0f), new Vector3(0.06f, 1f, 12f), _wainscot, false);
                Box("Étagère à linge", room, new Vector3(1.6f, 1.2f, -2.35f), new Vector3(1.4f, 0.04f, 0.35f), _wood, false);
                Box("Étagère à linge", room, new Vector3(1.6f, 1.7f, -2.35f), new Vector3(1.4f, 0.04f, 0.35f), _wood, false);
                for (int i = 0; i < 4; i++)
                    Box("Draps pliés", room, new Vector3(1.1f + i * 0.32f, 1.27f, -2.35f), new Vector3(0.28f, 0.1f, 0.3f), i % 2 == 0 ? _linen : _stainedLinen, false);

                Light Lamp(string name, LightType type, Vector3 pos, Vector3 target, Color color, float intensity, float range, float angle = 60f)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(room, false);
                    go.transform.localPosition = pos;
                    go.transform.rotation = Quaternion.LookRotation(target - pos);
                    var l = go.AddComponent<Light>();
                    l.type = type;
                    l.color = color;
                    l.intensity = intensity;
                    l.range = range;
                    l.spotAngle = angle;
                    l.innerSpotAngle = angle * 0.5f;
                    l.shadows = LightShadows.Soft;
                    return l;
                }
                // Lampe torche d'un joueur (froide), lueur chaude d'une applique, contre-jour léger.
                Lamp("Lampe torche", LightType.Spot, new Vector3(2.8f, 1.7f, 3.8f), new Vector3(0.3f, 1.1f, -0.3f), new Color(1f, 0.95f, 0.85f), 15f, 14f, 50f);
                Lamp("Applique", LightType.Point, new Vector3(-2.6f, 2.3f, -2f), Vector3.zero, new Color(1f, 0.62f, 0.32f), 2.2f, 6f);
                Lamp("Contre-jour", LightType.Spot, new Vector3(-1.5f, 3f, -2.2f), new Vector3(0.3f, 1.2f, 0f), new Color(0.55f, 0.6f, 0.8f), 3f, 8f, 70f);
                var vol = new GameObject("Ambiance").AddComponent<Volume>();
                vol.transform.SetParent(room, false);
                vol.isGlobal = true;
                vol.priority = 50f;
                vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Settings/Ambiance_Horreur.asset");
                return room;
            }

            static string Capture(string folder, string name, Vector3 from, Vector3 to, int width = CaptureW, int height = CaptureH)
            {
                var go = new GameObject("Caméra de capture");
                go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                var cam = go.AddComponent<Camera>();
                cam.fieldOfView = 48f;
                cam.nearClipPlane = 0.03f;
                cam.farClipPlane = 60f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var rt = new RenderTexture(width, height, 24);
                cam.targetTexture = rt;
                cam.Render();
                cam.Render(); // le premier rendu prépare les ombres et le post-traitement
                RenderTexture.active = rt;
                var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                string path = Path.Combine(folder, name + ".png");
                File.WriteAllBytes(path, tex.EncodeToPNG());
                cam.targetTexture = null;
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(tex);
                Object.DestroyImmediate(go);
                return path;
            }

            /// <summary>Planche : toutes les captures d'un monstre en miniatures (4 par ligne).</summary>
            static void ContactSheet(string folder, string name, List<string> files)
            {
                if (files.Count == 0) return;
                const int tw = CaptureW / 2, th = CaptureH / 2, cols = 4, gap = 8;
                int rows = (files.Count + cols - 1) / cols;
                var sheet = new Texture2D(cols * tw + (cols + 1) * gap, rows * th + (rows + 1) * gap, TextureFormat.RGB24, false);
                var fill = new Color32[sheet.width * sheet.height];
                for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(12, 12, 14, 255);
                sheet.SetPixels32(fill);
                for (int i = 0; i < files.Count; i++)
                {
                    var src = new Texture2D(2, 2);
                    src.LoadImage(File.ReadAllBytes(files[i]));
                    int cx = gap + (i % cols) * (tw + gap);
                    int cy = sheet.height - (gap + (i / cols + 1) * (th + gap)) + gap;
                    for (int y = 0; y < th; y++)
                    for (int x = 0; x < tw; x++)
                        sheet.SetPixel(cx + x, cy + y, src.GetPixelBilinear((x + 0.5f) / tw, (y + 0.5f) / th));
                    Object.DestroyImmediate(src);
                }
                sheet.Apply();
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
        }
    }
}
