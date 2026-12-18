using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HotelDeNuit.Game;
using HotelDeNuit.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Menu « Hotel de Nuit > Tutoriel > Prendre les images du tutoriel » : photographie le vrai Level 1
    /// (spawn, coffre, armoire, couloir, chariot, levier, boutique) pour la page Tutoriel du menu.
    /// Les images vont dans Resources/Tutoriel, avec « reperes.txt » : la position à l'écran de chaque chose
    /// montrée (le coffre, le levier...), pour que les flèches du tutoriel tombent pile dessus.
    /// Relancé automatiquement à chaque « Créer le Level 1 ».
    /// </summary>
    public static class TutorialCaptures
    {
        const string ScenePath = "Assets/_HotelDeNuit/Scenes/Hotel_Level1.unity";
        const string Folder = "Assets/_HotelDeNuit/Resources/Tutoriel";
        const string PrefabsFolder = "Assets/_HotelDeNuit/Prefabs";
        const int Width = 1600, Height = 900;

        static readonly StringBuilder Reperes = new();
        static Camera _cam;

        [MenuItem("Hotel de Nuit/Tutoriel/Prendre les images du tutoriel")]
        public static void TakeFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            Take();
        }

        /// <summary>Prend toutes les images dans la scène du Level 1 déjà ouverte (sans la modifier).</summary>
        public static void Take()
        {
            CouloirTestBuilder.EnsureFolder("Assets/_HotelDeNuit", "Resources");
            CouloirTestBuilder.EnsureFolder("Assets/_HotelDeNuit/Resources", "Tutoriel");
            Reperes.Clear();
            var temporary = new List<GameObject>();
            try
            {
                // Le spawn : l'hôtel, le levier de départ et le chariot (posé à sa place de départ).
                temporary.Add(Place("Chariot", new Vector3(5f, 0f, -17f), 0f));
                Shot("spawn", new Vector3(0.5f, 1.75f, -22.8f), new Vector3(0f, 1.5f, -12f), false,
                    ("porte", new Vector3(0f, 1.3f, -10f)), ("levier", new Vector3(-5f, 1.2f, -12.4f)), ("chariot", new Vector3(5f, 0.8f, -17f)));
                var console = GameObject.Find("Console de départ");
                var knob = console != null ? FindDeep(console.transform, "Pommeau") : null;
                var lamp = console != null ? FindDeep(console.transform, "Voyant") : null;
                Shot("levier", new Vector3(-4.3f, 1.75f, -14.3f), new Vector3(-5f, 1.05f, -12.4f), false,
                    ("levier", knob != null ? knob.position : new Vector3(-5f, 1.6f, -12.3f)),
                    ("voyant", lamp != null ? lamp.position : new Vector3(-5.3f, 1.22f, -12.25f)));
                Shot("chariot", new Vector3(3.2f, 1.7f, -19.4f), new Vector3(5f, 0.6f, -17f), false,
                    ("chariot", new Vector3(5f, 0.75f, -17f)));

                // Dans la chambre 101 : le coffre au pied du lit, l'armoire (cachette).
                Shot("coffre", new Vector3(-5.6f, 1.6f, 11.1f), new Vector3(-7f, 0.45f, 8.02f), true,
                    ("coffre", new Vector3(-7f, 0.45f, 8.02f)));
                Shot("armoire", new Vector3(-4.6f, 1.6f, 11.8f), new Vector3(-4f, 1.15f, 14.6f), true,
                    ("armoire", new Vector3(-4f, 1.2f, 14.5f)));

                // Le couloir des chambres : éclairé (écran de jeu), puis « dans le noir » : seul reste le rond de la lampe.
                Shot("couloir", new Vector3(0f, 1.65f, 6.5f), new Vector3(0f, 1.4f, 30f), true);
                _beam = new Vector2(0.5f, 0.6f);
                Shot("couloir_noir", new Vector3(0f, 1.65f, 9f), new Vector3(0f, 1.2f, 22f), true);
                _beam = null;

                // La boutique, depuis l'endroit où l'on y apparaît : les vendeurs au comptoir.
                var layout = Level1Layout();
                var keeper = Object.FindFirstObjectByType<Shopkeeper>();
                if (layout != null && layout.shopSpawnPoints != null && layout.shopSpawnPoints.Length > 1)
                {
                    var a = layout.shopSpawnPoints[0];
                    var from = (a.position + layout.shopSpawnPoints[1].position) / 2f + Vector3.up * 1.7f;
                    var to = keeper != null ? keeper.transform.position + Vector3.up * 1.3f : from + a.forward * 10f;
                    var marks = new List<(string, Vector3)>();
                    if (keeper != null) marks.Add(("vendeur", keeper.transform.position + Vector3.up * 1.5f));
                    Shot("boutique", from, to, false, marks.ToArray());
                }
            }
            finally
            {
                foreach (var go in temporary) if (go != null) Object.DestroyImmediate(go);
            }

            File.WriteAllText(FullPath(Folder + "/reperes.txt"), Reperes.ToString(), Encoding.UTF8);
            AssetDatabase.Refresh();
            foreach (var png in Directory.GetFiles(FullPath(Folder), "*.png"))
            {
                string path = Folder + "/" + Path.GetFileName(png);
                if (AssetImporter.GetAtPath(path) is not TextureImporter importer) continue;
                if (!importer.mipmapEnabled && importer.npotScale == TextureImporterNPOTScale.None) continue;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None; // garde le 16/9 net
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            Debug.Log("[Hotel de Nuit] Images du tutoriel enregistrées dans " + Folder);
        }

        static LevelLayout Level1Layout()
        {
            foreach (var l in Object.FindObjectsByType<LevelLayout>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.levelNumber <= 1) return l;
            return null;
        }

        static GameObject Place(string prefabName, Vector3 position, float facing)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsFolder + "/" + prefabName + ".prefab");
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facing, 0f));
            return go;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child, name);
                if (found != null) return found;
            }
            return null;
        }

        static void Shot(string name, Vector3 from, Vector3 to, bool torchOn, params (string mark, Vector3 world)[] marks)
        {
            var go = new GameObject("Caméra du tutoriel");
            go.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            _cam = go.AddComponent<Camera>();
            _cam.fieldOfView = 68f;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 150f;
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0.01f, 0.01f, 0.02f);
            _cam.aspect = Width / (float)Height;
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            if (torchOn)
            {
                // La lampe torche du joueur, allumée (mêmes réglages que celle du joueur).
                var torchGo = new GameObject("Lampe torche");
                torchGo.transform.SetParent(go.transform, false);
                torchGo.transform.localPosition = new Vector3(0.25f, -0.25f, 0.2f);
                var torch = torchGo.AddComponent<Light>();
                torch.type = LightType.Spot; torch.range = 16f; torch.spotAngle = 55f; torch.innerSpotAngle = 25f;
                torch.intensity = 5f; torch.color = new Color(1f, 0.95f, 0.85f); torch.shadows = LightShadows.Soft;
                // Lumière de prise de vue : douce, sans ombres, pour que les meubles se lisent sur la photo.
                var fill = new GameObject("Lumière de prise de vue").AddComponent<Light>();
                fill.transform.SetParent(go.transform, false);
                fill.type = LightType.Point; fill.range = 9f; fill.intensity = 2.5f;
                fill.color = new Color(1f, 0.9f, 0.8f); fill.shadows = LightShadows.None;
            }

            var rt = new RenderTexture(Width, Height, 24);
            _cam.targetTexture = rt;
            _cam.Render();
            _cam.Render(); // le premier rendu prépare les ombres et le post-traitement
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            RenderTexture.active = null;
            Develop(tex);
            File.WriteAllBytes(FullPath(Folder + "/" + name + ".png"), tex.EncodeToPNG());

            // Repères : position dans l'image (0..1, origine en haut à gauche).
            foreach (var (mark, world) in marks)
            {
                var v = _cam.WorldToViewportPoint(world);
                if (v.z <= 0f) continue;
                Reperes.Append(name).Append(';').Append(mark).Append(';')
                    .Append(v.x.ToString("0.0000", CultureInfo.InvariantCulture)).Append(';')
                    .Append((1f - v.y).ToString("0.0000", CultureInfo.InvariantCulture)).Append('\n');
            }

            _cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }

        /// <summary>Si renseigné, la photo est assombrie hors d'un rond (le faisceau de la lampe), centré ici (0..1).</summary>
        static Vector2? _beam;

        /// <summary>
        /// « Développe » la photo : les ombres sont éclaircies (sur un écran de tutoriel, le noir du jeu ne se lit pas),
        /// et pour la page de la lampe, tout est plongé dans le noir sauf le faisceau.
        /// </summary>
        static void Develop(Texture2D tex)
        {
            var pixels = tex.GetPixels32();
            var curve = new byte[256];
            for (int i = 0; i < 256; i++) curve[i] = (byte)Mathf.RoundToInt(Mathf.Pow(i / 255f, 0.78f) * 255f);
            float aspect = Width / (float)Height;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int k = y * Width + x;
                var p = pixels[k];
                float factor = 1f;
                if (_beam.HasValue)
                {
                    // y de la texture part du bas, celui du repère part du haut.
                    float dx = (x / (float)Width - _beam.Value.x) * aspect;
                    float dy = (1f - y / (float)Height) - _beam.Value.y;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    factor = Mathf.Lerp(1.15f, 0.06f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.18f, 0.42f, d)));
                }
                pixels[k] = new Color32(
                    (byte)Mathf.Min(255, curve[p.r] * factor),
                    (byte)Mathf.Min(255, curve[p.g] * factor),
                    (byte)Mathf.Min(255, curve[p.b] * factor), 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply();
        }

        static string FullPath(string assetPath) =>
            Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
    }
}
