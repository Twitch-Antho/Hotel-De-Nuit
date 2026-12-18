using HotelDeNuit.World;
using UnityEditor;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Modèles des packs importés : lampes (Gogo Casual Free Light Pack) et toiles d'araignées (PolyOne Cobwebs Pack).
    /// Les lampes du pack utilisent un shader absent du projet : on leur redonne des matériaux URP
    /// (même texture palette). La partie lumineuse s'appelle « Ampoule … » pour que les coupures de courant l'éteignent.
    /// </summary>
    public static partial class Level1Builder
    {
        const string LightPack = "Assets/Gogo Casual Pack/Gogo Casual Free Light Pack/Prefabs/";
        const string CobwebPack = "Assets/PolyOne/Cobwebs Pack/Prefabs/";

        static Material _gogoTex, _gogoGlow, _gogoGlass;

        static void CreatePackMaterials()
        {
            var palette = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Gogo Casual Pack/Gogo Casual Free Light Pack/Materials/color pallete.png");
            _gogoTex = GetMaterial("Gogo Lampe", Color.white, 0.35f);
            _gogoGlow = GetMaterial("Ampoule Gogo", Color.white, 0.6f, new Color(1f, 0.82f, 0.55f) * 2.2f);
            _gogoGlass = GetMaterial("Gogo Verre", new Color(1f, 0.95f, 0.85f), 0.9f, new Color(1f, 0.85f, 0.6f) * 0.8f);
            if (palette != null)
            {
                _gogoTex.SetTexture("_BaseMap", palette);
                _gogoGlow.SetTexture("_BaseMap", palette);
                _gogoGlow.SetTexture("_EmissionMap", palette);
            }
            EditorUtility.SetDirty(_gogoTex);
            EditorUtility.SetDirty(_gogoGlow);
        }

        /// <summary>Instancie un prefab de pack (dépaqueté, sans collider), position locale du parent.</summary>
        static GameObject PackModel(string path, Transform parent, Vector3 localPosition, float yaw, float scale = 1f)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var col in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            return go;
        }

        const string PlantPack = "Assets/Gogo Casual Pack/Gogo Casual Free Plants Pack/Prefabs/";
        static Material _gogoPlant;

        /// <summary>
        /// Plante en pot du pack de plantes (14/12), mise à la hauteur voulue, matériaux URP (même palette).
        /// « variant » choisit le modèle. Renvoie null si le pack est absent.
        /// </summary>
        static GameObject PackPlant(Transform parent, Vector3 position, int variant, float height)
        {
            string[] models = { "Decoration_Plant_03_01", "Decoration_Plant_05_01", "Decoration_Plant_07_01", "Decoration_Plant_09_01" };
            var go = PackModel(PlantPack + models[Mathf.Abs(variant) % models.Length] + ".prefab", parent, position, Mathf.Abs(variant) * 37f % 360f);
            if (go == null) return null;
            if (_gogoPlant == null)
            {
                _gogoPlant = GetMaterial("Gogo Plante", Color.white, 0.25f);
                var palette = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Gogo Casual Pack/Gogo Casual Free Plants Pack/Materials/color pallete.png");
                if (palette != null) _gogoPlant.SetTexture("_BaseMap", palette);
                // Un peu assombrie : les couleurs du pack sont vives pour un hôtel la nuit.
                _gogoPlant.SetColor("_BaseColor", new Color(0.75f, 0.78f, 0.72f));
                EditorUtility.SetDirty(_gogoPlant);
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = _gogoPlant;
                r.sharedMaterials = mats;
                r.gameObject.isStatic = true;
            }
            // Hauteur de tous les morceaux (pot + feuillage) : on ne tourne qu'autour de y, la hauteur monde suffit.
            float top = float.MinValue, bottom = float.MaxValue;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                top = Mathf.Max(top, r.bounds.max.y);
                bottom = Mathf.Min(bottom, r.bounds.min.y);
            }
            float scaleY = parent != null ? parent.lossyScale.y : 1f;
            if (top - bottom > 0.01f) go.transform.localScale = Vector3.one * (height * scaleY / (top - bottom));
            return go;
        }

        /// <summary>Remplace les matériaux roses du pack de lampes. Renvoie le renderer qui porte l'ampoule.</summary>
        static Renderer FixLampMaterials(GameObject model)
        {
            if (_gogoTex == null) CreatePackMaterials();
            Renderer bulb = null;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    string n = mats[i] != null ? mats[i].name : "";
                    if (n.Contains("Emissive")) { mats[i] = _gogoGlow; bulb = r; }
                    else if (n.Contains("Transparent")) mats[i] = _gogoGlass;
                    else if (n.Contains("Mirror")) mats[i] = _steel;
                    else mats[i] = _gogoTex;
                }
                r.sharedMaterials = mats;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.gameObject.isStatic = true;
            }
            return bulb;
        }

        // Suspensions du pack : (nom, hauteur du modèle).
        static readonly (string name, float height)[] Pendants =
        {
            ("Decoration_Light_CeilingLamp_01", 0.57f), ("Decoration_Light_CeilingLamp_02", 0.88f),
            ("Decoration_Light_CeilingLamp_03", 0.57f), ("Decoration_Light_CeilingLamp_04", 0.99f),
        };

        /// <summary>
        /// Suspension du pack accrochée au plafond (« ceilingY » en local du parent) + lumière sous l'abat-jour.
        /// « style » choisit le modèle (0 à 3), « color » la variante de couleur (1 à 3).
        /// </summary>
        static Light PackPendant(Transform parent, string name, Vector3 position, float ceilingY, int style, int color,
            float intensity, float range, bool shadows, out Renderer bulb)
        {
            var (model, height) = Pendants[Mathf.Abs(style) % Pendants.Length];
            var root = Pivot(parent, name, new Vector3(position.x, ceilingY, position.z), 0f);
            var go = PackModel(LightPack + model + "_0" + Mathf.Clamp(color, 1, 3) + ".prefab", root, Vector3.zero, 0f);
            bulb = go != null ? FixLampMaterials(go) : null;
            if (go == null)
            {
                var fallback = Box("Ampoule", root, new Vector3(0f, -0.15f, 0f), new Vector3(0.35f, 0.08f, 0.35f), _bulb, false);
                bulb = fallback.GetComponent<Renderer>();
                height = 0.2f;
            }
            return PointLight(root, "Lumière", new Vector3(0f, -height - 0.1f, 0f), new Color(1f, 0.78f, 0.5f), intensity, range, shadows);
        }

        /// <summary>Applique du mur du pack (face vers +z local du pivot), avec une petite lumière.</summary>
        static Light PackSconce(Transform parent, Vector3 position, float facing, int color, float intensity, float range)
        {
            var root = Pivot(parent, "Applique", position, facing);
            var go = PackModel(LightPack + "Decoration_Light_WallLamp_01_0" + Mathf.Clamp(color, 1, 3) + ".prefab", root, Vector3.zero, 0f);
            if (go != null) FixLampMaterials(go);
            return PointLight(root, "Lumière de l'applique", new Vector3(0f, -0.1f, 0.3f), new Color(1f, 0.74f, 0.45f), intensity, range, false);
        }

        /// <summary>Lampe de chevet du pack posée sur un meuble (position = dessus du meuble).</summary>
        static Light PackTableLamp(Transform parent, Vector3 position, float facing, int style, int color, float intensity, float range)
        {
            var root = Pivot(parent, "Lampe de chevet", position, facing);
            string model = style % 2 == 0 ? "Decoration_Light_TableLamp_02" : "Decoration_Light_TableLamp_03";
            var go = PackModel(LightPack + model + "_0" + Mathf.Clamp(color, 1, 3) + ".prefab", root, Vector3.zero, 0f);
            if (go != null) FixLampMaterials(go);
            return PointLight(root, "Lumière de chevet", new Vector3(0f, 0.42f, 0f), new Color(1f, 0.7f, 0.42f), intensity, range, false);
        }

        /// <summary>
        /// Toile d'araignée du pack tendue en travers d'un coin du plafond (« yaw » = vers l'intérieur de la pièce).
        /// « width » = largeur voulue de la toile. Renvoie false si le pack est absent.
        /// </summary>
        static bool PackCobweb(Transform parent, Vector3 corner, float yaw, float width, int variant)
        {
            string path = CobwebPack + "SM_Cobwebs_" + (Mathf.Abs(variant) % 16 + 1).ToString("00") + ".prefab";
            var root = Pivot(parent, "Toile d'araignée", corner, yaw);
            var go = PackModel(path, root, Vector3.zero, 0f);
            if (go == null)
            {
                Object.DestroyImmediate(root.gameObject);
                return false;
            }
            var r = go.GetComponentInChildren<Renderer>();
            var b = LocalBounds(go);
            float scale = width / Mathf.Max(0.1f, b.size.x);
            go.transform.localScale = Vector3.one * scale;
            // Coin à 45° : pour toucher les deux murs, le centre est à une demi-largeur du coin (+ épaisseur des murs).
            float halfW = b.size.x * scale / 2f;
            var center = new Vector3(0f, -(b.size.y * scale / 2f + 0.01f), halfW + 0.14f);
            go.transform.localPosition = center - b.center * scale;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return true;
        }

        /// <summary>Boîte englobante du maillage dans le repère du modèle (indépendante de sa rotation).</summary>
        static Bounds LocalBounds(GameObject go)
        {
            var mf = go.GetComponentInChildren<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return new Bounds(Vector3.zero, Vector3.one);
            var b = mf.sharedMesh.bounds;
            if (mf.transform == go.transform) return b;
            // Maillage dans un enfant : on ramène ses coins dans le repère du modèle.
            var result = new Bounds(go.transform.InverseTransformPoint(mf.transform.TransformPoint(b.center)), Vector3.zero);
            for (int i = 0; i < 8; i++)
            {
                var corner = b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                result.Encapsulate(go.transform.InverseTransformPoint(mf.transform.TransformPoint(corner)));
            }
            var s = go.transform.localScale;
            result.center = Vector3.Scale(result.center, s);
            result.size = Vector3.Scale(result.size, s);
            return result;
        }

        /// <summary>Toile du pack posée librement (sur un meuble, entre deux objets), orientée par « euler ».</summary>
        static void PackCobwebFree(Transform parent, Vector3 position, Vector3 euler, float width, int variant)
        {
            string path = CobwebPack + "SM_Cobwebs_" + (Mathf.Abs(variant) % 16 + 1).ToString("00") + ".prefab";
            var go = PackModel(path, parent, position, 0f);
            if (go == null) return;
            go.transform.localRotation = Quaternion.Euler(euler);
            var r = go.GetComponentInChildren<Renderer>();
            go.transform.localScale = Vector3.one * (width / Mathf.Max(0.1f, LocalBounds(go).size.x));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
