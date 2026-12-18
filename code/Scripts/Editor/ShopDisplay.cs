using HotelDeNuit.Game;
using HotelDeNuit.World;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Boutique : les objets en vente modélisés en 3D (mêmes formes et couleurs que les icônes du menu),
    /// exposés sur le comptoir sous des spots et sur deux vitrines éclairées derrière le comptoir.
    /// </summary>
    public static partial class Level1Builder
    {
        static Material _itemBlack, _itemGrip, _itemLens, _itemScreen, _itemGreen, _itemRed, _itemYellow, _itemSteel, _itemGold, _itemWood, _shelfLight;

        static void CreateItemMaterials()
        {
            _itemBlack = GetMaterial("ObjetNoir", new Color(0.12f, 0.12f, 0.14f), 0.55f);
            _itemGrip = GetMaterial("ObjetCaoutchouc", new Color(0.05f, 0.05f, 0.06f), 0.2f);
            _itemLens = GetMaterial("ObjetVitreLampe", new Color(1f, 0.95f, 0.8f), 0.9f, new Color(1f, 0.9f, 0.6f) * 2.5f);
            _itemScreen = GetMaterial("ObjetEcranTalkie", new Color(0.35f, 0.75f, 0.45f), 0.8f, new Color(0.3f, 0.9f, 0.45f) * 1.2f);
            _itemGreen = GetMaterial("ObjetPile", new Color(0.15f, 0.55f, 0.3f), 0.6f);
            _itemRed = GetMaterial("ObjetRouge", new Color(0.85f, 0.15f, 0.12f), 0.5f, new Color(0.6f, 0.05f, 0.03f));
            _itemYellow = GetMaterial("ObjetJaune", new Color(0.95f, 0.75f, 0.3f), 0.6f);
            _itemSteel = GetMaterial("ObjetAcier", new Color(0.78f, 0.8f, 0.85f), 0.92f);
            _itemGold = GetMaterial("ObjetOr", new Color(0.95f, 0.72f, 0.28f), 0.85f);
            _itemWood = GetMaterial("ObjetBois", new Color(0.55f, 0.33f, 0.16f), 0.45f);
            _shelfLight = GetMaterial("VitrineLumiere", new Color(1f, 0.9f, 0.7f), 0.5f, new Color(1f, 0.85f, 0.6f) * 3f);
        }

        /// <summary>Un objet de la boutique. « position » = point posé sur l'étagère (dessous de l'objet).</summary>
        static Transform ShopItemModel(ShopOffer kind, Transform parent, Vector3 position, float yaw, float scale = 1f)
        {
            var root = Pivot(parent, ItemCatalog.OfferName(kind), position, yaw);
            root.localScale = Vector3.one * scale;
            var z90 = new Vector3(0f, 0f, 90f);
            switch (kind)
            {
                case ShopOffer.LampeTorche:
                    // Couchée : corps strié, tête évasée, vitre qui brille, bouton rouge.
                    Visual(PrimitiveType.Cylinder, "Corps", root, new Vector3(-0.03f, 0.024f, 0f), new Vector3(0.045f, 0.08f, 0.045f), _itemBlack, z90);
                    for (int i = 0; i < 4; i++)
                        Visual(PrimitiveType.Cylinder, "Strie", root, new Vector3(-0.09f + i * 0.022f, 0.024f, 0f), new Vector3(0.048f, 0.004f, 0.048f), _itemGrip, z90);
                    Visual(PrimitiveType.Cylinder, "Tête", root, new Vector3(0.075f, 0.033f, 0f), new Vector3(0.066f, 0.03f, 0.066f), _itemBlack, z90);
                    Visual(PrimitiveType.Cylinder, "Vitre", root, new Vector3(0.106f, 0.033f, 0f), new Vector3(0.056f, 0.003f, 0.056f), _itemLens, z90);
                    Visual(PrimitiveType.Cube, "Bouton", root, new Vector3(0.0f, 0.048f, 0f), new Vector3(0.018f, 0.008f, 0.014f), _itemRed);
                    break;

                case ShopOffer.Piles:
                    // Deux piles debout, vertes, fond noir, plot d'acier, « + » doré.
                    foreach (var (x, tilt) in new[] { (-0.026f, -6f), (0.026f, 6f) })
                    {
                        var pile = Pivot(root, "Pile", new Vector3(x, 0f, 0f), 0f);
                        pile.localRotation = Quaternion.Euler(0f, 0f, tilt);
                        Visual(PrimitiveType.Cylinder, "Corps", pile, new Vector3(0f, 0.045f, 0f), new Vector3(0.042f, 0.045f, 0.042f), _itemGreen);
                        Visual(PrimitiveType.Cylinder, "Fond", pile, new Vector3(0f, 0.014f, 0f), new Vector3(0.043f, 0.014f, 0.043f), _itemBlack);
                        Visual(PrimitiveType.Cylinder, "Plot", pile, new Vector3(0f, 0.094f, 0f), new Vector3(0.016f, 0.005f, 0.016f), _itemSteel);
                        Visual(PrimitiveType.Cube, "Plus", pile, new Vector3(0f, 0.06f, 0.021f), new Vector3(0.012f, 0.003f, 0.002f), _itemGold);
                        Visual(PrimitiveType.Cube, "Plus", pile, new Vector3(0f, 0.06f, 0.021f), new Vector3(0.003f, 0.012f, 0.002f), _itemGold);
                    }
                    break;

                case ShopOffer.TalkieWalkie:
                    // Debout : boîtier, écran vert, grille du haut-parleur, antenne à bout rouge, bouton jaune.
                    Visual(PrimitiveType.Cube, "Boîtier", root, new Vector3(0f, 0.08f, 0f), new Vector3(0.07f, 0.16f, 0.035f), _itemBlack);
                    Visual(PrimitiveType.Cube, "Écran", root, new Vector3(0f, 0.125f, 0.018f), new Vector3(0.048f, 0.03f, 0.003f), _itemScreen);
                    for (int i = 0; i < 5; i++)
                        Visual(PrimitiveType.Cube, "Grille", root, new Vector3(0f, 0.035f + i * 0.013f, 0.018f), new Vector3(0.046f, 0.004f, 0.002f), _itemGrip);
                    Visual(PrimitiveType.Cylinder, "Antenne", root, new Vector3(0.022f, 0.205f, 0f), new Vector3(0.011f, 0.045f, 0.011f), _itemGrip);
                    Visual(PrimitiveType.Sphere, "Bout d'antenne", root, new Vector3(0.022f, 0.252f, 0f), Vector3.one * 0.016f, _itemRed);
                    Visual(PrimitiveType.Cube, "Bouton", root, new Vector3(-0.037f, 0.1f, 0f), new Vector3(0.006f, 0.035f, 0.014f), _itemYellow);
                    break;

                case ShopOffer.Epee:
                    // À plat : lame d'acier brillante, garde et pommeau dorés, poignée de cuir.
                    Visual(PrimitiveType.Cube, "Lame", root, new Vector3(0.2f, 0.014f, 0f), new Vector3(0.68f, 0.01f, 0.045f), _itemSteel);
                    Visual(PrimitiveType.Cube, "Pointe", root, new Vector3(0.54f, 0.014f, 0f), new Vector3(0.032f, 0.01f, 0.032f), _itemSteel, new Vector3(0f, 45f, 0f));
                    Visual(PrimitiveType.Cube, "Gouttière", root, new Vector3(0.2f, 0.02f, 0f), new Vector3(0.6f, 0.002f, 0.008f), _itemGold);
                    Visual(PrimitiveType.Cube, "Garde", root, new Vector3(-0.15f, 0.016f, 0f), new Vector3(0.03f, 0.026f, 0.2f), _itemGold);
                    Visual(PrimitiveType.Cylinder, "Poignée", root, new Vector3(-0.235f, 0.016f, 0f), new Vector3(0.03f, 0.07f, 0.03f), _itemWood, z90);
                    Visual(PrimitiveType.Sphere, "Pommeau", root, new Vector3(-0.32f, 0.02f, 0f), Vector3.one * 0.045f, _itemGold);
                    break;

                case ShopOffer.Baton:
                    // Couché : batte qui s'élargit, poignée scotchée noire, deux clous plantés.
                    Visual(PrimitiveType.Cylinder, "Tête", root, new Vector3(0.17f, 0.038f, 0f), new Vector3(0.075f, 0.22f, 0.075f), _itemWood, z90);
                    Visual(PrimitiveType.Sphere, "Bout arrondi", root, new Vector3(0.39f, 0.038f, 0f), new Vector3(0.04f, 0.075f, 0.075f), _itemWood);
                    Visual(PrimitiveType.Cylinder, "Milieu", root, new Vector3(-0.12f, 0.038f, 0f), new Vector3(0.05f, 0.09f, 0.05f), _itemWood, z90);
                    Visual(PrimitiveType.Cylinder, "Poignée scotchée", root, new Vector3(-0.3f, 0.038f, 0f), new Vector3(0.04f, 0.1f, 0.04f), _itemGrip, z90);
                    Visual(PrimitiveType.Cylinder, "Pommeau", root, new Vector3(-0.405f, 0.038f, 0f), new Vector3(0.055f, 0.008f, 0.055f), _itemGrip, z90);
                    foreach (var x in new[] { 0.22f, 0.3f })
                        Visual(PrimitiveType.Cube, "Clou", root, new Vector3(x, 0.08f, 0.01f), new Vector3(0.006f, 0.04f, 0.006f), _itemSteel, new Vector3(15f, 0f, 0f));
                    break;
            }
            return root;
        }

        /// <summary>
        /// Vitrine murale : bois sombre, liseré doré, trois étagères avec un néon chaud sous chacune
        /// (une vraie lumière par étage pour bien éclairer les objets).
        /// </summary>
        static Transform DisplayShelf(Transform parent, string name, Vector3 position, float width, float facing)
        {
            var root = Pivot(parent, name, position, facing);
            Box("Fond de vitrine", root, new Vector3(0f, 1.35f, -0.2f), new Vector3(width, 2.7f, 0.06f), _velvet);
            foreach (var x in new[] { -width / 2f, width / 2f })
                Box("Montant", root, new Vector3(x, 1.35f, 0f), new Vector3(0.1f, 2.7f, 0.45f), _wood);
            Box("Corniche", root, new Vector3(0f, 2.75f, 0f), new Vector3(width + 0.2f, 0.12f, 0.5f), _wood);
            Box("Liseré doré", root, new Vector3(0f, 2.68f, 0.24f), new Vector3(width + 0.1f, 0.03f, 0.02f), _gold, false);
            Box("Socle", root, new Vector3(0f, 0.2f, 0f), new Vector3(width, 0.4f, 0.45f), _wood);
            foreach (var y in new[] { 0.4f, 1.15f, 1.9f })
            {
                Box("Étagère", root, new Vector3(0f, y, 0f), new Vector3(width - 0.1f, 0.04f, 0.42f), _wood);
                Box("Bord doré", root, new Vector3(0f, y, 0.215f), new Vector3(width - 0.1f, 0.05f, 0.012f), _gold, false);
                // Néon sous l'étagère du dessus, qui éclaire la rangée.
                Box("Néon", root, new Vector3(0f, y + 0.71f, 0.12f), new Vector3(width - 0.3f, 0.015f, 0.03f), _shelfLight, false);
                PointLight(root, "Lumière de vitrine", new Vector3(0f, y + 0.55f, 0.45f), new Color(1f, 0.88f, 0.7f), 3f, 3.2f, false);
            }
            return root;
        }

        // ======================================================================
        // Comptoir des améliorations : enchaîné jusqu'à l'étage 3
        // ======================================================================

        static Mesh _chainLink;

        /// <summary>Maillon de chaîne : anneau (tore) allongé, enregistré comme asset.</summary>
        static Mesh ChainLinkMesh()
        {
            if (_chainLink != null) return _chainLink;
            const string path = Root + "/Meshes/MaillonChaine.asset";
            if (!UnityEditor.AssetDatabase.IsValidFolder(Root + "/Meshes")) UnityEditor.AssetDatabase.CreateFolder(Root, "Meshes");
            UnityEditor.AssetDatabase.DeleteAsset(path);
            const int major = 20, minor = 8;
            const float R = 0.05f, r = 0.014f, stretch = 1.7f;
            var vertices = new Vector3[(major + 1) * (minor + 1)];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[major * minor * 6];
            for (int i = 0; i <= major; i++)
            {
                float u = i / (float)major * Mathf.PI * 2f;
                var center = new Vector3(Mathf.Cos(u) * R, Mathf.Sin(u) * R * stretch, 0f);
                var outward = new Vector3(Mathf.Cos(u), Mathf.Sin(u), 0f);
                for (int j = 0; j <= minor; j++)
                {
                    float v = j / (float)minor * Mathf.PI * 2f;
                    var n = outward * Mathf.Cos(v) + Vector3.forward * Mathf.Sin(v);
                    vertices[i * (minor + 1) + j] = center + n * r;
                    normals[i * (minor + 1) + j] = n;
                }
            }
            int k = 0;
            for (int i = 0; i < major; i++)
            for (int j = 0; j < minor; j++)
            {
                int a = i * (minor + 1) + j, b = a + minor + 1;
                triangles[k++] = a; triangles[k++] = b; triangles[k++] = a + 1;
                triangles[k++] = a + 1; triangles[k++] = b; triangles[k++] = b + 1;
            }
            _chainLink = new Mesh { name = "Maillon de chaîne", vertices = vertices, normals = normals, triangles = triangles };
            _chainLink.RecalculateBounds();
            UnityEditor.AssetDatabase.CreateAsset(_chainLink, path);
            return _chainLink;
        }

        /// <summary>Chaîne de A à B (coordonnées locales du parent) : maillons alternés à 90°.</summary>
        static void Chain(Transform parent, Vector3 from, Vector3 to, Material mat, float sag = 0.08f)
        {
            var mesh = ChainLinkMesh();
            const float step = 0.13f; // un maillon fait ~0,2 m de long : ils s'enchevêtrent
            int count = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(from, to) / step));
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                var p = Vector3.Lerp(from, to, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * sag; // la chaîne pend un peu
                var next = Vector3.Lerp(from, to, Mathf.Min(1f, t + 0.01f)) + Vector3.down * Mathf.Sin(Mathf.Min(1f, t + 0.01f) * Mathf.PI) * sag;
                var dir = (next - p).sqrMagnitude > 1e-6f ? (next - p).normalized : (to - from).normalized;
                var link = new GameObject("Maillon");
                link.transform.SetParent(parent, false);
                link.transform.localPosition = p;
                // Le maillon est allongé selon son axe Y : on l'aligne sur la chaîne, un sur deux tourné de 90°.
                link.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir) * Quaternion.Euler(0f, i % 2 == 0 ? 0f : 90f, 0f);
                link.AddComponent<MeshFilter>().sharedMesh = mesh;
                link.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
        }

        /// <summary>Gros cadenas (corps, anse, trou de serrure) ; « position » = centre du corps.</summary>
        static void BigPadlock(Transform parent, Vector3 position, float yaw, float size, Material body, Material shackle)
        {
            var root = Pivot(parent, "Cadenas", position, yaw);
            root.localScale = Vector3.one * size;
            Visual(PrimitiveType.Cube, "Corps", root, Vector3.zero, new Vector3(0.32f, 0.3f, 0.12f), body);
            Visual(PrimitiveType.Cube, "Bordure", root, new Vector3(0f, 0.14f, 0f), new Vector3(0.34f, 0.04f, 0.13f), shackle);
            var anse = new GameObject("Anse");
            anse.transform.SetParent(root, false);
            anse.transform.localPosition = new Vector3(0f, 0.19f, 0f);
            anse.transform.localScale = new Vector3(2.1f, 1.2f, 1.6f);
            anse.AddComponent<MeshFilter>().sharedMesh = ChainLinkMesh();
            anse.AddComponent<MeshRenderer>().sharedMaterial = shackle;
            Visual(PrimitiveType.Cylinder, "Serrure", root, new Vector3(0f, -0.02f, -0.062f), new Vector3(0.05f, 0.004f, 0.05f), _black, new Vector3(90f, 0f, 0f));
            Visual(PrimitiveType.Cube, "Fente", root, new Vector3(0f, -0.06f, -0.062f), new Vector3(0.018f, 0.06f, 0.006f), _black);
        }

        /// <summary>
        /// Comptoir des améliorations, contre le mur ouest de la boutique : bois sombre et marbre, enseigne,
        /// étagère d'exposition (fioles, plan, haltères). Chaînes en croix et gros cadenas tant que l'étage 3 n'est pas réussi.
        /// </summary>
        static void BuildUpgradeCounter(Transform shop)
        {
            var root = Pivot(shop, "Comptoir des améliorations", new Vector3(-12.6f, 0f, 3.1f), 90f); // face à la salle (+x)
            var counter = Box("Comptoir (améliorations)", root, new Vector3(0f, 0.55f, 0f), new Vector3(3.6f, 1.1f, 1f), _wainscot);
            Box("Plateau en marbre", root, new Vector3(0f, 1.13f, 0f), new Vector3(3.8f, 0.06f, 1.2f), _marbleDark, false);
            Box("Liseré doré", root, new Vector3(0f, 0.95f, 0.51f), new Vector3(3.6f, 0.06f, 0.03f), _gold, false);
            Box("Liseré doré", root, new Vector3(0f, 0.15f, 0.51f), new Vector3(3.6f, 0.06f, 0.03f), _gold, false);
            var component = counter.AddComponent<UpgradeCounter>();
            BuildUpgradeKeeper(root); // l'intendant, derrière le comptoir

            // Étagère au mur, derrière : ce qu'on vend ici.
            Box("Étagère murale", root, new Vector3(0f, 1.75f, -1.95f), new Vector3(3.2f, 0.05f, 0.35f), _wood);
            var potion = GetMaterial("FioleRouge", new Color(0.75f, 0.08f, 0.1f), 0.85f, new Color(0.5f, 0.03f, 0.03f));
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector3(-1.3f + i * 0.28f, 1.86f, -1.95f);
                Visual(PrimitiveType.Sphere, "Fiole", root, p, Vector3.one * 0.16f, potion);
                Visual(PrimitiveType.Cylinder, "Goulot", root, p + new Vector3(0f, 0.12f, 0f), new Vector3(0.05f, 0.05f, 0.05f), potion);
                Visual(PrimitiveType.Cylinder, "Bouchon", root, p + new Vector3(0f, 0.18f, 0f), new Vector3(0.055f, 0.02f, 0.055f), _wood);
            }
            Visual(PrimitiveType.Cube, "Plan déplié", root, new Vector3(0.3f, 1.79f, -1.95f), new Vector3(0.5f, 0.01f, 0.32f), GetMaterial("PlanParchemin", new Color(0.9f, 0.82f, 0.6f), 0.1f), new Vector3(0f, 12f, 0f));
            foreach (var x in new[] { 0.95f, 1.35f })
            {
                Visual(PrimitiveType.Cylinder, "Haltère (barre)", root, new Vector3(x, 1.83f, -1.95f), new Vector3(0.03f, 0.16f, 0.03f), _steel, new Vector3(90f, 0f, 0f));
                foreach (var z in new[] { -0.13f, 0.13f })
                    Visual(PrimitiveType.Cylinder, "Haltère (poids)", root, new Vector3(x, 1.83f, -1.95f + z), new Vector3(0.1f, 0.03f, 0.1f), _black, new Vector3(90f, 0f, 0f));
            }
            Label3D(root, "AMÉLIORATIONS", new Vector3(0f, 2.7f, -2.08f), 0f, 0.035f, new Color(1f, 0.78f, 0.3f));
            var spot = new GameObject("Spot du comptoir");
            spot.transform.SetParent(root, false);
            spot.transform.localPosition = new Vector3(0f, ShopH - 0.4f, 1.2f);
            spot.transform.localRotation = Quaternion.Euler(70f, 180f, 0f);
            var light = spot.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(1f, 0.85f, 0.6f);
            light.intensity = 9f;
            light.range = 8f;
            light.spotAngle = 70f;
            light.shadows = LightShadows.None;
            component.unlockedLight = light;

            // Chaînes en croix sur la façade, une chaîne sur le plateau, et le gros cadenas au croisement.
            var chains = new GameObject("Chaînes et cadenas").transform;
            chains.SetParent(root, false);
            var iron = GetMaterial("Chaine", new Color(0.32f, 0.32f, 0.35f), 0.75f);
            var lockBody = GetMaterial("CadenasLaiton", new Color(0.72f, 0.55f, 0.22f), 0.8f);
            Chain(chains, new Vector3(-1.75f, 1.1f, 0.56f), new Vector3(1.75f, 0.12f, 0.56f), iron, 0.05f);
            Chain(chains, new Vector3(1.75f, 1.1f, 0.56f), new Vector3(-1.75f, 0.12f, 0.56f), iron, 0.05f);
            Chain(chains, new Vector3(-1.85f, 1.19f, 0.1f), new Vector3(1.85f, 1.19f, -0.1f), iron, 0f);
            BigPadlock(chains, new Vector3(0f, 0.6f, 0.66f), 0f, 1.6f, lockBody, iron);
            BigPadlock(chains, new Vector3(1.2f, 1.36f, 0.05f), 25f, 0.9f, lockBody, iron);
            var redGlow = PointLight(chains, "Lueur rouge", new Vector3(0f, 1.6f, 1.2f), new Color(0.8f, 0.15f, 0.1f), 1.2f, 3.5f, false);
            redGlow.gameObject.isStatic = false;
            Label3D(chains, $"FERMÉ JUSQU'À L'ÉTAGE {HotelDeNuit.Game.Upgrades.UnlockFloor}", new Vector3(0f, 1.5f, 0.62f), 0f, 0.012f, new Color(1f, 0.3f, 0.2f));
            SetStaticRecursively(chains, false);
            component.chains = chains.gameObject;

            var audio = counter.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            Spatial(audio, 2f, 18f);
            component.audioSource = audio;
        }

        /// <summary>Les objets en vente : vitrines garnies derrière le comptoir, et un exemplaire de chaque sous un spot.</summary>
        static void BuildShopDisplays(Transform shop)
        {
            CreateItemMaterials();
            BuildUpgradeCounter(shop);

            // Vitrine de gauche : lampes, piles, talkies. Vitrine de droite : épées, bâtons, et un peu de tout.
            var left = DisplayShelf(shop, "Vitrine (lampes, piles, talkies)", new Vector3(-6f, 0f, 10.65f), 5f, 180f);
            var right = DisplayShelf(shop, "Vitrine (armes)", new Vector3(6f, 0f, 10.65f), 5f, 180f);
            for (int i = 0; i < 6; i++)
            {
                float x = -2f + i * 0.8f;
                ShopItemModel(ShopOffer.LampeTorche, left, new Vector3(x, 1.92f, 0.02f), -20f + i * 8f, 1.6f);
                ShopItemModel(ShopOffer.Piles, left, new Vector3(x, 1.17f, 0f), 10f, 1.7f);
                ShopItemModel(ShopOffer.TalkieWalkie, left, new Vector3(x, 0.42f, 0f), 0f, 1.6f);
            }
            for (int i = 0; i < 3; i++)
            {
                // Épées dressées en biais : posées à plat sur l'étagère du haut, on ne les voyait pas d'en bas.
                var sword = ShopItemModel(ShopOffer.Epee, right, new Vector3(-1.5f + i * 1.45f, 1.92f + 0.2f * 1.1f, -0.05f), 0f, 1.1f);
                sword.localRotation = Quaternion.Euler(0f, 0f, 38f);
                ShopItemModel(ShopOffer.Baton, right, new Vector3(-1.5f + i * 1.5f, 1.17f, 0f), 6f - i * 6f, 1.3f);
            }
            ShopItemModel(ShopOffer.LampeTorche, right, new Vector3(-1.5f, 0.42f, 0f), 30f, 1.6f);
            ShopItemModel(ShopOffer.TalkieWalkie, right, new Vector3(-0.5f, 0.42f, 0f), -10f, 1.6f);
            ShopItemModel(ShopOffer.Piles, right, new Vector3(0.5f, 0.42f, 0f), 0f, 1.7f);
            ShopItemModel(ShopOffer.Piles, right, new Vector3(1.4f, 0.42f, 0f), 25f, 1.7f);

            // Comptoir : un exemplaire de chaque, sous un spot, avec son prix.
            var offers = new[] { ShopOffer.LampeTorche, ShopOffer.Piles, ShopOffer.TalkieWalkie, ShopOffer.Epee, ShopOffer.Baton };
            for (int i = 0; i < offers.Length; i++)
            {
                var pos = new Vector3(-2.6f + i * 1.3f, 1.16f, 8f);
                Box("Présentoir", shop, pos + new Vector3(0f, 0.01f, 0f), new Vector3(0.9f, 0.02f, 0.7f), _velvet, false);
                ShopItemModel(offers[i], shop, pos + new Vector3(0f, 0.02f, 0f), 180f + (i % 2 == 0 ? 15f : -15f),
                    offers[i] is ShopOffer.Epee or ShopOffer.Baton ? 1f : 1.8f);
                var spot = new GameObject("Spot sur " + ItemCatalog.OfferName(offers[i]));
                spot.transform.SetParent(shop, false);
                spot.transform.localPosition = pos + new Vector3(0f, 2.3f, -0.5f);
                spot.transform.localRotation = Quaternion.LookRotation((pos - spot.transform.localPosition).normalized);
                var light = spot.AddComponent<Light>();
                light.type = LightType.Spot;
                light.color = new Color(1f, 0.92f, 0.78f);
                light.intensity = 4f;
                light.range = 4.5f;
                light.spotAngle = 38f;
                light.innerSpotAngle = 18f;
                light.shadows = LightShadows.None;
            }
        }
    }
}
