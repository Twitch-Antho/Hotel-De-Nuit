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
    /// Outils partagés par les constructeurs de niveaux (dossiers, matériaux, blocs, plafonniers, volume d'ambiance).
    /// (Historique : ce fichier construisait aussi la première scène d'essai, le « couloir de test », retirée.)
    /// </summary>
    public static class CouloirTestBuilder
    {
        const string Root = "Assets/_HotelDeNuit";
        const string MaterialsFolder = Root + "/Materials";
        const string ProfilePath = Root + "/Settings/Ambiance_Horreur.asset";

        internal static void CeilingLamp(string name, Transform parent, Vector3 position, Material bulbMat, bool flicker)
        {
            var bulb = Block(name, parent, position, new Vector3(0.35f, 0.08f, 0.35f), bulbMat);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());

            var lightGo = new GameObject("Lumiere");
            lightGo.transform.SetParent(bulb.transform, false);
            lightGo.transform.position = position + Vector3.down * 0.2f;
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.75f, 0.45f);
            light.range = flicker ? 7f : 5f;
            light.intensity = flicker ? 1.6f : 0.6f;
            light.shadows = LightShadows.Soft;

            if (flicker)
            {
                var f = lightGo.AddComponent<FlickeringLight>();
                f.baseIntensity = light.intensity;
                f.bulbRenderer = bulb.GetComponent<Renderer>();
            }
        }

        internal static GameObject Block(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        internal static Material GetMaterial(string name, Color color, float smoothness, Color? emission = null)
        {
            string path = MaterialsFolder + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static void CreatePostProcessVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);

                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.45f);
                vignette.smoothness.Override(0.5f);
                AssetDatabase.AddObjectToAsset(vignette, profile);

                var grain = profile.Add<FilmGrain>(true);
                grain.type.Override(FilmGrainLookup.Medium3);
                grain.intensity.Override(0.35f);
                AssetDatabase.AddObjectToAsset(grain, profile);

                var tonemap = profile.Add<Tonemapping>(true);
                tonemap.mode.Override(TonemappingMode.ACES);
                AssetDatabase.AddObjectToAsset(tonemap, profile);

                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.6f);
                bloom.threshold.Override(1f);
                AssetDatabase.AddObjectToAsset(bloom, profile);

                EditorUtility.SetDirty(profile);
            }

            var volumeGo = new GameObject("Ambiance (post-process)");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
        }

        internal static void EnsureFolder(string parent, string child)
        {
            if (!AssetDatabase.IsValidFolder(parent))
            {
                int slash = parent.LastIndexOf('/');
                EnsureFolder(parent.Substring(0, slash), parent.Substring(slash + 1));
            }
            if (!AssetDatabase.IsValidFolder(parent + "/" + child))
                AssetDatabase.CreateFolder(parent, child);
        }

        internal static void AddSceneToBuild(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
