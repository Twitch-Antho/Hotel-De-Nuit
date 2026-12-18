using UnityEditor;
using UnityEditor.SceneManagement;
using HotelDeNuit.World;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        static Material _grass, _asphalt, _slate, _iron, _litWindow, _bark, _foliage, _carPaint, _chrome, _headlight;

        /// <summary>
        /// Décor de nuit tout autour du spawn du Level 1 (hors de la zone jouable) :
        /// façade de l'hôtel sur plusieurs étages avec fenêtres éclairées, toit et enseigne lumineuse,
        /// pelouse et arbres, grille en fer forgé avec portail, guirlandes lumineuses au-dessus de la cour,
        /// rue avec trottoirs, réverbères, voiture ancienne, immeubles au loin et lune.
        /// </summary>
        static void BuildSurroundings(Transform spawn)
        {
            CreateSurroundingMaterials();
            var decor = Group("Décor autour du spawn", spawn);

            // --- Sol : pelouse, allée, trottoirs, rue ---
            Box("Pelouse", decor, new Vector3(0f, -0.12f, -55f), new Vector3(140f, 0.2f, 90f), _grass, false);
            Box("Allée du portail", decor, new Vector3(0f, 0.005f, -26.6f), new Vector3(3.6f, 0.03f, 3.2f), _stone, false);
            Box("Trottoir (côté hôtel)", decor, new Vector3(0f, 0.06f, -29f), new Vector3(140f, 0.15f, 2.4f), _stone, false);
            Box("Rue", decor, new Vector3(0f, -0.01f, -33.5f), new Vector3(140f, 0.04f, 6.6f), _asphalt, false);
            Box("Trottoir (en face)", decor, new Vector3(0f, 0.06f, -38f), new Vector3(140f, 0.15f, 2.4f), _stone, false);
            for (float x = -66f; x <= 66f; x += 5f)
                Box("Marquage", decor, new Vector3(x, 0.015f, -33.5f), new Vector3(2.4f, 0.01f, 0.15f), _linen, false);

            BuildIronFence(decor);
            BuildStringLights(decor);
            BuildFacadeUpperFloors(decor);

            // --- Rue : réverbères, voiture ancienne ---
            foreach (var x in new[] { -32f, -16f, 16f, 32f })
                LampPost(decor, new Vector3(x, 0f, -28.3f));
            foreach (var x in new[] { -24f, 0f, 24f })
                LampPost(decor, new Vector3(x, 0f, -38.7f));
            VintageCar(decor, new Vector3(9f, 0f, -31.6f), 90f);

            // --- Immeubles au loin, fenêtres allumées au hasard ---
            float bx = -60f;
            int index = 0;
            while (bx < 60f)
            {
                float width = 12f + (float)_rng.NextDouble() * 8f;
                float height = 8f + (float)_rng.NextDouble() * 9f;
                DistantBuilding(decor, new Vector3(bx + width / 2f, 0f, -46f), width, height, index++);
                bx += width + 1.5f;
            }

            // --- Arbres autour de la cour et le long de la rue ---
            foreach (var side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 7; i++)
                {
                    float x = side * (16f + (i % 3) * 5.5f + (float)_rng.NextDouble() * 2f);
                    float z = -12f - (i / 3) * 5.5f - (float)_rng.NextDouble() * 2f;
                    Tree(decor, new Vector3(x, 0f, z), 0.9f + (float)_rng.NextDouble() * 0.5f);
                }
                for (float x = 8f; x < 64f; x += 9f + (float)_rng.NextDouble() * 4f)
                    Tree(decor, new Vector3(side * x, 0f, -40.8f), 1f + (float)_rng.NextDouble() * 0.4f);
            }

            // --- La lune, haute et pâle (le brouillard l'adoucit) ---
            var moonMat = GetMaterial("Lune", new Color(0.9f, 0.92f, 1f), 0.2f, new Color(5f, 5.2f, 6f));
            Box("Lune", decor, new Vector3(-24f, 28f, -58f), Vector3.one * 5f, moonMat, false, null, PrimitiveType.Sphere);
        }

        static void CreateSurroundingMaterials()
        {
            _grass = GetMaterial("Gazon", new Color(0.3f, 0.5f, 0.25f), 0.1f);
            ApplyTexture(_grass, ProceduralTextures.Hedge(), new Color(0.75f, 1f, 0.7f), 2f);
            _asphalt = GetMaterial("Bitume", Color.white, 0.35f);
            ApplyTexture(_asphalt, ProceduralTextures.Stone(), new Color(0.25f, 0.25f, 0.28f), 1.2f);
            _slate = GetMaterial("Ardoise", new Color(0.12f, 0.13f, 0.17f), 0.5f);
            _iron = GetMaterial("FerForge", new Color(0.04f, 0.04f, 0.045f), 0.7f);
            _litWindow = GetMaterial("FenetreAllumee", new Color(1f, 0.8f, 0.45f), 0.6f, new Color(2.2f, 1.5f, 0.6f));
            _bark = GetMaterial("Ecorce", new Color(0.18f, 0.11f, 0.07f), 0.1f);
            _foliage = GetMaterial("FeuillageNuit", new Color(0.06f, 0.22f, 0.09f), 0.2f);
            _carPaint = GetMaterial("Carrosserie", new Color(0.35f, 0.02f, 0.05f), 0.9f);
            _chrome = GetMaterial("Chrome", new Color(0.85f, 0.85f, 0.9f), 0.95f);
            _headlight = GetMaterial("Phare", new Color(1f, 0.95f, 0.8f), 0.9f, new Color(3f, 2.8f, 2f));
        }

        /// <summary>Grille en fer forgé sur les haies basses, et portail fermé entre deux piliers de pierre.</summary>
        static void BuildIronFence(Transform parent)
        {
            void Bars(Vector3 from, Vector3 to)
            {
                float length = Vector3.Distance(from, to);
                int count = Mathf.RoundToInt(length / 0.32f);
                for (int i = 0; i <= count; i++)
                {
                    var p = Vector3.Lerp(from, to, i / (float)count);
                    Box("Barreau", parent, p + new Vector3(0f, 1.95f, 0f), new Vector3(0.035f, 0.75f, 0.035f), _iron, false, null, PrimitiveType.Cylinder);
                    if (i % 6 == 0) Box("Pommeau", parent, p + new Vector3(0f, 2.75f, 0f), Vector3.one * 0.09f, _gold, false, null, PrimitiveType.Sphere);
                }
                var mid = (from + to) / 2f;
                var size = to - from;
                Box("Lisse haute", parent, mid + new Vector3(0f, 2.55f, 0f), new Vector3(Mathf.Abs(size.x) + 0.05f, 0.05f, Mathf.Abs(size.z) + 0.05f), _iron, false);
                Box("Lisse basse", parent, mid + new Vector3(0f, 1.3f, 0f), new Vector3(Mathf.Abs(size.x) + 0.05f, 0.05f, Mathf.Abs(size.z) + 0.05f), _iron, false);
            }

            Bars(new Vector3(-12.5f, 0f, -24.5f), new Vector3(-2.7f, 0f, -24.5f));
            Bars(new Vector3(2.7f, 0f, -24.5f), new Vector3(12.5f, 0f, -24.5f));
            Bars(new Vector3(-12.5f, 0f, -24.3f), new Vector3(-12.5f, 0f, -10.3f));
            Bars(new Vector3(12.5f, 0f, -24.3f), new Vector3(12.5f, 0f, -10.3f));

            // Portail : deux piliers surmontés de lanternes, deux battants en fer forgé (fermés).
            foreach (var x in new[] { -2.4f, 2.4f })
            {
                Box("Pilier", parent, new Vector3(x, 1.5f, -24.5f), new Vector3(0.7f, 3f, 0.7f), _cream, false);
                Box("Chapeau du pilier", parent, new Vector3(x, 3.08f, -24.5f), new Vector3(0.85f, 0.16f, 0.85f), _molding, false);
                Box("Lanterne", parent, new Vector3(x, 3.45f, -24.5f), new Vector3(0.3f, 0.45f, 0.3f), _bulb, false);
                PointLight(parent, "Lanterne du portail", new Vector3(x, 3.5f, -24.2f), new Color(1f, 0.75f, 0.45f), 1.6f, 7f, false);
            }
            // Deux battants sur charnières (près des piliers) : ils s'ouvrent pendant la cinématique de départ (HotelGate).
            const float hinge = 1.99f;
            var gate = new GameObject("Portail de l'hôtel").AddComponent<HotelGate>();
            gate.transform.SetParent(parent, false);
            gate.leftLeaf = Pivot(gate.transform, "Battant gauche du portail", new Vector3(-hinge, 0f, -24.5f), 0f);
            gate.rightLeaf = Pivot(gate.transform, "Battant droit du portail", new Vector3(hinge, 0f, -24.5f), 0f);
            for (float x = -1.95f; x <= 1.96f; x += 0.22f)
            {
                float h = 2.2f + 0.5f * Mathf.Cos(x / 2f * Mathf.PI / 2f); // arche du portail
                var leaf = x < 0f ? gate.leftLeaf : gate.rightLeaf;
                Box("Barreau du portail", leaf, new Vector3(x - (x < 0f ? -hinge : hinge), h / 2f, 0f), new Vector3(0.04f, h / 2f, 0.04f), _iron, false, null, PrimitiveType.Cylinder);
            }
            foreach (var y in new[] { 0.4f, 1.4f })
            {
                Box("Traverse du portail", gate.leftLeaf, new Vector3(hinge / 2f, y, 0f), new Vector3(hinge, 0.06f, 0.06f), _iron, false);
                Box("Traverse du portail", gate.rightLeaf, new Vector3(-hinge / 2f, y, 0f), new Vector3(hinge, 0.06f, 0.06f), _iron, false);
            }
            // Une plaque dorée sur chaque battant : elles se rejoignent au centre quand le portail est fermé.
            Box("Médaillon", gate.leftLeaf, new Vector3(hinge - 0.15f, 1.9f, 0f), new Vector3(0.3f, 0.6f, 0.05f), _gold, false);
            Box("Médaillon", gate.rightLeaf, new Vector3(-hinge + 0.15f, 1.9f, 0f), new Vector3(0.3f, 0.6f, 0.05f), _gold, false);
            SetStaticRecursively(gate.transform, false);
        }

        /// <summary>Guirlandes d'ampoules chaudes tendues au-dessus de la cour.</summary>
        static void BuildStringLights(Transform parent)
        {
            foreach (var z in new[] { -13.5f, -17.5f, -21.5f })
            {
                const int bulbs = 22;
                for (int i = 0; i <= bulbs; i++)
                {
                    float k = i / (float)bulbs;
                    float x = Mathf.Lerp(-11.8f, 11.8f, k);
                    float y = 3.6f - Mathf.Sin(k * Mathf.PI) * 0.9f; // le fil qui pend
                    Box("Ampoule de guirlande", parent, new Vector3(x, y, z), Vector3.one * 0.09f, _bulb, false, null, PrimitiveType.Sphere);
                    if (i < bulbs)
                    {
                        float x2 = Mathf.Lerp(-11.8f, 11.8f, (i + 1) / (float)bulbs);
                        float y2 = 3.6f - Mathf.Sin((i + 1) / (float)bulbs * Mathf.PI) * 0.9f;
                        Limb(parent, "Fil", new Vector3(x, y + 0.05f, z), new Vector3(x2, y2 + 0.05f, z), 0.012f, _iron);
                    }
                }
                foreach (var x in new[] { -6f, 0f, 6f })
                    PointLight(parent, "Lumière de guirlande", new Vector3(x, 2.8f, z), new Color(1f, 0.78f, 0.45f), 0.7f, 6f, false);
                foreach (var x in new[] { -12f, 12f })
                    Box("Mât de guirlande", parent, new Vector3(x, 1.85f, z), new Vector3(0.08f, 1.85f, 0.08f), _iron, false, null, PrimitiveType.Cylinder);
            }
        }

        /// <summary>Étages de l'hôtel au-dessus de l'entrée : fenêtres (certaines allumées), corniches, toit d'ardoise, enseigne.</summary>
        static void BuildFacadeUpperFloors(Transform parent)
        {
            const float baseY = H + 2.4f;
            Box("Étages de la façade", parent, new Vector3(0f, baseY + 4f, -10.2f), new Vector3(40.4f, 8f, 0.6f), _cream, false);
            for (int floor = 0; floor < 3; floor++)
            {
                float y = baseY + 1.3f + floor * 2.5f;
                Box("Corniche d'étage", parent, new Vector3(0f, y - 1.15f, -10.55f), new Vector3(40.6f, 0.12f, 0.25f), _molding, false);
                for (float x = -18f; x <= 18.1f; x += 3f)
                {
                    if (Mathf.Abs(x) < 1f && floor == 0) continue; // place pour l'horloge au-dessus de l'entrée
                    Window(parent, new Vector3(x, y, -10.4f), 180f, 1.1f, 1.5f, false);
                    if (_rng.NextDouble() < 0.4)
                        Box("Lumière de chambre", parent, new Vector3(x, y, -10.58f), new Vector3(1.05f, 1.45f, 0.02f), _litWindow, false);
                    Box("Balconnet", parent, new Vector3(x, y - 0.85f, -10.75f), new Vector3(1.3f, 0.08f, 0.4f), _iron, false);
                }
            }

            // Horloge au-dessus de l'entrée.
            Box("Cadran", parent, new Vector3(0f, baseY + 1.3f, -10.55f), new Vector3(1.4f, 0.05f, 1.4f), _linen, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Cadre du cadran", parent, new Vector3(0f, baseY + 1.3f, -10.52f), new Vector3(1.6f, 0.04f, 1.6f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Aiguille", parent, new Vector3(0f, baseY + 1.55f, -10.6f), new Vector3(0.05f, 0.5f, 0.02f), _black, false);
            Box("Aiguille", parent, new Vector3(0.15f, baseY + 1.3f, -10.6f), new Vector3(0.35f, 0.05f, 0.02f), _black, false);

            // Toit d'ardoise, cheminées, enseigne lumineuse.
            Box("Corniche du toit", parent, new Vector3(0f, baseY + 8.05f, -10.5f), new Vector3(41f, 0.25f, 0.9f), _molding, false);
            Box("Toit d'ardoise", parent, new Vector3(0f, baseY + 9.2f, -8.6f), new Vector3(41f, 0.3f, 4.6f), _slate, false, new Vector3(-30f, 0f, 0f));
            foreach (var x in new[] { -14f, -5f, 9f, 16f })
                Box("Cheminée", parent, new Vector3(x, baseY + 10.6f, -7.5f), new Vector3(0.9f, 2f, 0.9f), _stone, false);
            Label3D(parent, "MINUIT PALACE", new Vector3(0f, baseY + 11.3f, -9.2f), 180f, 0.16f, new Color(1f, 0.18f, 0.15f));
            PointLight(parent, "Halo de l'enseigne", new Vector3(0f, baseY + 11.3f, -10.5f), new Color(1f, 0.2f, 0.15f), 2.5f, 10f, false);

            // Projecteurs au sol qui éclairent la façade.
            foreach (var x in new[] { -9f, 9f })
            {
                var go = new GameObject("Projecteur de façade");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(x, 0.3f, -14f);
                go.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 9f, 4f));
                var spot = go.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.85f, 0.65f);
                spot.intensity = 6f;
                spot.range = 18f;
                spot.spotAngle = 55f;
                spot.shadows = LightShadows.None;
                Box("Boîtier", parent, new Vector3(x, 0.15f, -14f), new Vector3(0.4f, 0.3f, 0.4f), _iron, false);
            }
        }

        static void Tree(Transform parent, Vector3 position, float scale)
        {
            Box("Tronc", parent, position + new Vector3(0f, 1.6f * scale, 0f), new Vector3(0.35f, 1.6f, 0.35f) * scale, _bark, false, null, PrimitiveType.Cylinder);
            Box("Feuillage", parent, position + new Vector3(0f, 3.8f * scale, 0f), new Vector3(3f, 2.6f, 3f) * scale, _foliage, false, null, PrimitiveType.Sphere);
            Box("Feuillage", parent, position + new Vector3(0.6f * scale, 4.7f * scale, 0.3f * scale), new Vector3(2.1f, 1.9f, 2.1f) * scale, _foliage, false, null, PrimitiveType.Sphere);
            Box("Feuillage", parent, position + new Vector3(-0.7f * scale, 4.4f * scale, -0.4f * scale), new Vector3(1.9f, 1.7f, 1.9f) * scale, _leaf, false, null, PrimitiveType.Sphere);
        }

        /// <summary>Voiture ancienne garée (années 30) : carrosserie bordeaux, chromes, phares allumés.</summary>
        static void VintageCar(Transform parent, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Voiture ancienne", position, facing);
            Box("Châssis", root, new Vector3(0f, 0.55f, 0f), new Vector3(1.7f, 0.5f, 4.2f), _carPaint, false);
            Box("Capot", root, new Vector3(0f, 0.85f, 1.2f), new Vector3(1.3f, 0.35f, 1.6f), _carPaint, false);
            Box("Habitacle", root, new Vector3(0f, 1.15f, -0.5f), new Vector3(1.55f, 0.75f, 1.9f), _carPaint, false);
            Box("Vitres", root, new Vector3(0f, 1.2f, -0.5f), new Vector3(1.57f, 0.45f, 1.7f), _window, false);
            Box("Calandre", root, new Vector3(0f, 0.8f, 2.05f), new Vector3(0.8f, 0.6f, 0.08f), _chrome, false);
            foreach (var z in new[] { -2.12f, 2.12f })
                Box("Pare-chocs", root, new Vector3(0f, 0.38f, z), new Vector3(1.8f, 0.1f, 0.1f), _chrome, false);
            foreach (var x in new[] { -0.55f, 0.55f })
                Box("Phare", root, new Vector3(x, 0.95f, 2.05f), Vector3.one * 0.22f, _headlight, false, null, PrimitiveType.Sphere);
            foreach (var x in new[] { -0.82f, 0.82f })
            foreach (var z in new[] { -1.35f, 1.35f })
            {
                Box("Roue", root, new Vector3(x, 0.38f, z), new Vector3(0.76f, 0.12f, 0.76f), _black, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Enjoliveur", root, new Vector3(x * 1.17f, 0.38f, z), new Vector3(0.3f, 0.02f, 0.3f), _chrome, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Aile", root, new Vector3(x * 0.95f, 0.72f, z), new Vector3(0.35f, 0.12f, 0.9f), _carPaint, false);
            }
            var light = new GameObject("Faisceau des phares");
            light.transform.SetParent(root, false);
            light.transform.localPosition = new Vector3(0f, 0.9f, 2.2f);
            light.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var spot = light.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.92f, 0.75f);
            spot.intensity = 4f;
            spot.range = 14f;
            spot.spotAngle = 45f;
            spot.shadows = LightShadows.None;
        }

        /// <summary>Immeuble au loin : un bloc avec une grille de fenêtres, certaines allumées.</summary>
        static void DistantBuilding(Transform parent, Vector3 position, float width, float height, int index)
        {
            var mat = index % 3 == 0 ? _stone : (index % 3 == 1 ? _cream : _wainscot);
            Box("Immeuble", parent, position + new Vector3(0f, height / 2f, 0f), new Vector3(width, height, 10f), mat, false);
            Box("Toit", parent, position + new Vector3(0f, height + 0.15f, 0f), new Vector3(width + 0.4f, 0.3f, 10.4f), _slate, false);
            for (float y = 2f; y < height - 1f; y += 2.6f)
                for (float x = -width / 2f + 1.5f; x < width / 2f - 1f; x += 2.2f)
                {
                    bool lit = _rng.NextDouble() < 0.3;
                    Box(lit ? "Fenêtre allumée" : "Fenêtre", parent, position + new Vector3(x, y, 5.02f), new Vector3(1f, 1.3f, 0.05f), lit ? _litWindow : _black, false);
                }
        }
    }
}

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Le lobby : un camion de déménagement « DÉMÉNAGEMENTS NOCTURNES » garé en marche arrière devant le portail
    /// de l'hôtel. Caisson de 6 × 2,4 × 2,5 m en tôle ondulée, plancher en bois, rails d'arrimage et sangles jaunes,
    /// cartons FRAGILE, meubles sous des draps blancs, tapis roulé, horloge, ampoule de chantier grillagée,
    /// 4 sièges face à face, portes arrière entrouvertes sur la façade et son enseigne rouge.
    /// </summary>
    public static partial class Level1Builder
    {
        const string TruckName = "Camion de déménagement";
        static Material _tole, _toleOut, _truckFloor, _strap, _cardboard, _sheet, _rubber, _cabPaint, _truckRed, _seatFabric, _cage;

        [MenuItem("Hotel de Nuit/Lobby - Camion/Construire")]
        static void BuildTruckMenu()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.path.EndsWith("Hotel_Level1.unity"))
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            CreateMaterials();
            CreateSurroundingMaterials();
            BuildTruck();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Hotel de Nuit] Camion du lobby construit.");
        }

        static void CreateTruckMaterials()
        {
            _tole = GetMaterial("ToleInterieur", Color.white, 0.45f);
            ApplyTexture(_tole, ProceduralTextures.Corrugated(), new Color(0.62f, 0.66f, 0.68f), 0.6f);
            _toleOut = GetMaterial("ToleExterieur", Color.white, 0.5f);
            ApplyTexture(_toleOut, ProceduralTextures.Corrugated(), new Color(0.9f, 0.9f, 0.86f), 0.6f);
            _truckFloor = GetMaterial("PlancherCamion", Color.white, 0.25f);
            ApplyTexture(_truckFloor, ProceduralTextures.Wood(), new Color(0.62f, 0.5f, 0.38f), 1.2f);
            _strap = GetMaterial("SangleJaune", new Color(0.95f, 0.72f, 0.08f), 0.3f);
            _cardboard = GetMaterial("Carton", new Color(0.62f, 0.45f, 0.27f), 0.1f);
            _sheet = GetMaterial("DrapBlanc", new Color(0.86f, 0.85f, 0.8f), 0.15f);
            _rubber = GetMaterial("Pneu", new Color(0.05f, 0.05f, 0.05f), 0.25f);
            _cabPaint = GetMaterial("CabineCamion", new Color(0.12f, 0.16f, 0.22f), 0.6f);
            _truckRed = GetMaterial("RougeCamion", new Color(0.72f, 0.12f, 0.1f), 0.5f);
            _seatFabric = GetMaterial("SiegeCamion", new Color(0.2f, 0.17f, 0.14f), 0.2f);
            _cage = GetMaterial("GrilleAmpoule", new Color(0.12f, 0.12f, 0.12f), 0.6f);
        }

        /// <summary>
        /// Construit (ou reconstruit) le camion dans la scène ouverte. Repère local : le plancher du caisson est à
        /// y = 1, l'arrière (portes) vers +z, la cabine vers -z. Placé en travers de la rue, l'arrière contre le trottoir.
        /// </summary>
        static void BuildTruck()
        {
            CreateRuntimeMaterials();
            var old = GameObject.Find(TruckName);
            if (old != null) Object.DestroyImmediate(old);
            CreateTruckMaterials();

            var root = new GameObject(TruckName).transform;
            root.position = new Vector3(2.5f, 0f, -32.6f);
            var truck = root.gameObject.AddComponent<MovingTruck>();

            const float W = 2.4f, L = 6f, H = 2.5f, F = 1f; // caisson intérieur, hauteur du plancher
            float hz = L / 2f;

            // --- Caisson : plancher, parois, toit ---
            Box("Plancher", root, new Vector3(0f, F - 0.06f, 0f), new Vector3(W, 0.12f, L), _truckFloor);
            Box("Châssis", root, new Vector3(0f, F - 0.3f, -0.6f), new Vector3(W - 0.3f, 0.35f, L + 1.6f), _black, false);
            Box("Paroi gauche", root, new Vector3(-W / 2f - 0.04f, F + H / 2f, 0f), new Vector3(0.06f, H, L), _tole);
            Box("Paroi droite", root, new Vector3(W / 2f + 0.04f, F + H / 2f, 0f), new Vector3(0.06f, H, L), _tole);
            Box("Paroi avant", root, new Vector3(0f, F + H / 2f, -hz - 0.04f), new Vector3(W + 0.14f, H, 0.06f), _tole);
            Box("Toit", root, new Vector3(0f, F + H + 0.04f, 0f), new Vector3(W + 0.14f, 0.06f, L + 0.06f), _tole);
            // Habillage extérieur (blanc) et bandeau rouge.
            foreach (var side in new[] { -1f, 1f })
            {
                Box("Flanc extérieur", root, new Vector3(side * (W / 2f + 0.09f), F + H / 2f, 0f), new Vector3(0.04f, H + 0.1f, L + 0.1f), _toleOut, false);
                Box("Bandeau rouge", root, new Vector3(side * (W / 2f + 0.115f), F + 0.35f, 0f), new Vector3(0.02f, 0.25f, L + 0.1f), _truckRed, false);
                Label3D(root, "DÉMÉNAGEMENTS", new Vector3(side * (W / 2f + 0.13f), F + 1.75f, 0f), side * 90f, 0.055f, new Color(0.75f, 0.12f, 0.1f));
                Label3D(root, "NOCTURNES", new Vector3(side * (W / 2f + 0.13f), F + 1.2f, 0f), side * 90f, 0.045f, new Color(0.1f, 0.12f, 0.18f));
            }
            Box("Toit extérieur", root, new Vector3(0f, F + H + 0.09f, 0f), new Vector3(W + 0.24f, 0.04f, L + 0.12f), _toleOut, false);

            // Rails d'arrimage et sangles jaunes sur les parois.
            foreach (var side in new[] { -1f, 1f })
            {
                foreach (var y in new[] { 0.9f, 1.9f })
                    Box("Rail d'arrimage", root, new Vector3(side * (W / 2f - 0.02f), F + y, 0f), new Vector3(0.03f, 0.08f, L - 0.1f), _steel, false);
                foreach (var z in new[] { -2.4f, -1.2f })
                    Box("Sangle", root, new Vector3(side * (W / 2f - 0.04f), F + 1.4f, z), new Vector3(0.012f, 1.05f, 0.05f), _strap, false, new Vector3(18f * side, 0f, 0f));
            }

            // --- Cabine, roues, pare-chocs ---
            var cab = Group("Cabine", root);
            Box("Cabine", cab, new Vector3(0f, 1.5f, -hz - 1.15f), new Vector3(W + 0.1f, 2f, 2f), _cabPaint);
            Box("Capot", cab, new Vector3(0f, 0.95f, -hz - 2.4f), new Vector3(W, 0.9f, 0.6f), _cabPaint);
            Box("Pare-brise", cab, new Vector3(0f, 2.05f, -hz - 2.16f), new Vector3(W - 0.2f, 0.7f, 0.04f), _window, false, new Vector3(-12f, 0f, 0f));
            foreach (var side in new[] { -1f, 1f })
                Box("Vitre latérale", cab, new Vector3(side * (W / 2f + 0.06f), 2f, -hz - 1.3f), new Vector3(0.02f, 0.6f, 1.1f), _window, false);
            Box("Pare-chocs avant", cab, new Vector3(0f, 0.5f, -hz - 2.72f), new Vector3(W + 0.1f, 0.22f, 0.1f), _chrome, false);
            foreach (var x in new[] { -0.85f, 0.85f })
            {
                Box("Phare", cab, new Vector3(x, 0.95f, -hz - 2.71f), new Vector3(0.28f, 0.2f, 0.04f), _headlight, false);
            }
            Box("Pare-chocs arrière", root, new Vector3(0f, F - 0.35f, hz + 0.08f), new Vector3(W + 0.1f, 0.18f, 0.14f), _black, false);
            foreach (var x in new[] { -1f, 1f })
                Box("Feu arrière", root, new Vector3(x, F - 0.12f, hz + 0.06f), new Vector3(0.18f, 0.1f, 0.03f), GetMaterial("FeuArriereCamion", new Color(0.5f, 0.02f, 0.02f), 0.6f, new Color(0.9f, 0.05f, 0.03f)), false);
            foreach (var z in new[] { -hz - 1.6f, hz - 1.4f, hz - 0.5f })
            foreach (var side in new[] { -1f, 1f })
            {
                Box("Roue", root, new Vector3(side * (W / 2f - 0.05f), 0.45f, z), new Vector3(0.9f, 0.16f, 0.9f), _rubber, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Jante", root, new Vector3(side * (W / 2f + 0.12f), 0.45f, z), new Vector3(0.45f, 0.02f, 0.45f), _chrome, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            }

            // --- Portes arrière (pivots des charnières), entrouvertes ---
            truck.doorLeft = Pivot(root, "Porte arrière gauche", new Vector3(-W / 2f - 0.06f, 0f, hz + 0.02f), 0f);
            truck.doorRight = Pivot(root, "Porte arrière droite", new Vector3(W / 2f + 0.06f, 0f, hz + 0.02f), 0f);
            foreach (var (door, side) in new[] { (truck.doorLeft, 1f), (truck.doorRight, -1f) })
            {
                float half = (W + 0.12f) / 2f;
                Box("Battant", door, new Vector3(side * half / 2f, F + H / 2f + 0.02f, 0.03f), new Vector3(half, H + 0.1f, 0.05f), _toleOut);
                Box("Doublure", door, new Vector3(side * half / 2f, F + H / 2f, -0.005f), new Vector3(half - 0.04f, H, 0.01f), _tole, false);
                foreach (var y in new[] { 0.4f, H - 0.4f })
                    Box("Charnière", door, new Vector3(side * 0.03f, F + y, 0.05f), new Vector3(0.05f, 0.14f, 0.05f), _steel, false);
                Box("Barre de fermeture", door, new Vector3(side * (half - 0.2f), F + H / 2f, 0.07f), new Vector3(0.03f, H - 0.1f, 0.03f), _steel, false, null, PrimitiveType.Cylinder);
                Box("Bande réfléchissante", door, new Vector3(side * half / 2f, F + 0.25f, 0.058f), new Vector3(half - 0.1f, 0.08f, 0.005f), _truckRed, false);
                SetDynamic(door);
            }

            // --- Sièges : deux de chaque côté, face à face, côté portes (on voit l'hôtel dehors) ---
            var seats = Group("Sièges", root);
            float[] seatZ = { 0.55f, 1.75f };
            int index = 0;
            foreach (var side in new[] { -1f, 1f })
            foreach (var z in seatZ)
            {
                float x = side * (W / 2f - 0.27f);
                Box("Assise", seats, new Vector3(x, F + 0.42f, z), new Vector3(0.45f, 0.08f, 0.55f), _seatFabric);
                Box("Pied", seats, new Vector3(x, F + 0.2f, z), new Vector3(0.35f, 0.38f, 0.05f), _steel, false);
                Box("Dossier", seats, new Vector3(side * (W / 2f - 0.05f), F + 0.85f, z), new Vector3(0.08f, 0.75f, 0.5f), _seatFabric, false);
                Box("Ceinture", seats, new Vector3(side * (W / 2f - 0.1f), F + 0.85f, z + 0.2f), new Vector3(0.01f, 0.6f, 0.05f), _black, false, new Vector3(0f, 0f, side * 8f));
                // Le joueur assis regarde l'allée (vers l'autre rangée).
                truck.seats[index++] = Pivot(seats, "Siège " + index, new Vector3(x + side * 0.05f, F, z), side < 0f ? 90f : -90f);
            }

            // --- Chargement (moitié avant) : cartons FRAGILE, meubles sous draps, tapis roulé, horloge ---
            var cargo = Group("Chargement", root);
            var rng = new System.Random(12);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var boxes = new (float x, float z, float y, float s)[]
            {
                (-0.8f, -2.6f, 0f, 0.55f), (-0.8f, -2.6f, 0.55f, 0.5f), (-0.75f, -1.95f, 0f, 0.6f), (-0.8f, -2.6f, 1.05f, 0.42f),
                (0.85f, -2.65f, 0f, 0.5f), (0.8f, -2.05f, 0f, 0.45f), (0.82f, -2.05f, 0.45f, 0.4f), (0.75f, -0.6f, 0f, 0.4f),
                (-0.85f, -0.55f, 0f, 0.42f),
            };
            foreach (var b in boxes)
            {
                float sx = b.s * R(0.95f, 1.25f), sz = b.s * R(0.9f, 1.1f);
                var carton = Box("Carton", cargo, new Vector3(b.x, F + b.y + b.s / 2f, b.z), new Vector3(sx, b.s, sz), _cardboard, true, new Vector3(0f, R(-8f, 8f), 0f));
                Box("Scotch", carton.transform, new Vector3(0f, 0.505f, 0f), new Vector3(0.12f, 0.01f, 1.01f), GetMaterial("Scotch", new Color(0.75f, 0.6f, 0.35f), 0.5f), false);
                if (rng.NextDouble() < 0.6)
                {
                    Label3D(carton.transform, "FRAGILE", new Vector3(0f, 0.1f, 0.505f), 0f, 0.012f / b.s, new Color(0.75f, 0.08f, 0.06f));
                    Label3D(carton.transform, "FRAGILE", new Vector3(0f, 0.1f, -0.505f), 180f, 0.012f / b.s, new Color(0.75f, 0.08f, 0.06f));
                }
            }
            // Armoire et fauteuil sous des draps blancs (formes adoucies : boîtes + dessus arrondi).
            Box("Armoire sous drap", cargo, new Vector3(0.05f, F + 0.95f, -2.75f), new Vector3(0.9f, 1.9f, 0.45f), _sheet);
            Box("Drap (pli)", cargo, new Vector3(0.05f, F + 1.88f, -2.72f), new Vector3(0.95f, 0.12f, 0.5f), _sheet, false, new Vector3(0f, 0f, 90f), PrimitiveType.Capsule);
            Box("Drap (bas)", cargo, new Vector3(0.05f, F + 0.08f, -2.5f), new Vector3(1f, 0.16f, 0.25f), _sheet, false, new Vector3(8f, 0f, 0f));
            Box("Fauteuil sous drap", cargo, new Vector3(0.1f, F + 0.42f, -1.6f), new Vector3(0.8f, 0.8f, 0.75f), _sheet, true, new Vector3(0f, 25f, 0f));
            Box("Dossier du fauteuil", cargo, new Vector3(0.0f, F + 0.85f, -1.85f), new Vector3(0.78f, 0.7f, 0.25f), _sheet, false, new Vector3(-10f, 25f, 0f));
            Box("Accoudoir", cargo, new Vector3(-0.28f, F + 0.75f, -1.48f), new Vector3(0.2f, 0.45f, 0.2f), _sheet, false, new Vector3(90f, 25f, 0f), PrimitiveType.Capsule);
            Box("Accoudoir", cargo, new Vector3(0.45f, F + 0.75f, -1.75f), new Vector3(0.2f, 0.45f, 0.2f), _sheet, false, new Vector3(90f, 25f, 0f), PrimitiveType.Capsule);
            // Tapis roulé, posé en travers, attaché par une sangle.
            Box("Tapis roulé", cargo, new Vector3(-0.1f, F + 0.17f, -0.85f), new Vector3(0.34f, 0.95f, 0.34f), _carpet, true, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            Box("Sangle du tapis", cargo, new Vector3(-0.1f, F + 0.17f, -0.85f), new Vector3(0.36f, 0.04f, 0.36f), _strap, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            // Horloge de parquet, calée contre la paroi.
            var clock = Pivot(cargo, "Horloge", new Vector3(-0.95f, F, -1.3f), 90f);
            Box("Caisse de l'horloge", clock, new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 1.9f, 0.3f), _wood);
            Box("Cadran", clock, new Vector3(0f, 1.6f, 0.16f), new Vector3(0.3f, 0.01f, 0.3f), _linen, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Vitre du balancier", clock, new Vector3(0f, 0.85f, 0.155f), new Vector3(0.28f, 0.9f, 0.01f), _window, false);
            Box("Balancier", clock, new Vector3(0f, 0.6f, 0.13f), new Vector3(0.1f, 0.01f, 0.1f), _gold, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            Box("Sangle de l'horloge", clock, new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 0.05f, 0.34f), _strap, false);

            // --- Ampoule de chantier grillagée qui se balance ---
            truck.bulbPivot = Pivot(root, "Ampoule (pivot)", new Vector3(0f, F + H, 0.6f), 0f);
            Box("Fil", truck.bulbPivot, new Vector3(0f, -0.2f, 0f), new Vector3(0.012f, 0.2f, 0.012f), _black, false, null, PrimitiveType.Cylinder);
            Box("Douille", truck.bulbPivot, new Vector3(0f, -0.42f, 0f), new Vector3(0.05f, 0.05f, 0.05f), _black, false, null, PrimitiveType.Cylinder);
            Box("Ampoule", truck.bulbPivot, new Vector3(0f, -0.5f, 0f), new Vector3(0.07f, 0.09f, 0.07f), GetMaterial("AmpouleChantier", new Color(1f, 0.85f, 0.6f), 0.9f, new Color(4f, 2.6f, 1.2f)), false, null, PrimitiveType.Sphere);
            for (int i = 0; i < 4; i++)
                Box("Grille", truck.bulbPivot, new Vector3(0f, -0.5f, 0f), new Vector3(0.11f, 0.075f, 0.006f), _cage, false, new Vector3(0f, i * 45f, 0f), PrimitiveType.Cylinder);
            Box("Grille (anneau)", truck.bulbPivot, new Vector3(0f, -0.5f, 0f), new Vector3(0.12f, 0.004f, 0.12f), _cage, false, null, PrimitiveType.Cylinder);
            truck.bulbLight = PointLight(truck.bulbPivot, "Lumière de l'ampoule", new Vector3(0f, -0.56f, 0f), new Color(1f, 0.72f, 0.41f), 2.2f, 7f, true);
            SetDynamic(truck.bulbPivot);
            // Un peu de lumière froide de la rue qui entre par les portes.
            PointLight(root, "Lumière de la rue", new Vector3(0f, F + 1.8f, hz + 1.2f), new Color(0.55f, 0.65f, 1f), 0.8f, 5f, false);

            // --- Poussière en suspension dans la lumière ---
            var dust = new GameObject("Poussière");
            dust.transform.SetParent(root, false);
            dust.transform.localPosition = new Vector3(0f, F + 1.4f, 0.2f);
            var ps = dust.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 8f;
            main.startSpeed = 0.03f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.015f);
            main.startColor = new Color(1f, 0.9f, 0.7f, 0.5f);
            main.maxParticles = 150;
            main.prewarm = true;
            var emission = ps.emission;
            emission.rateOverTime = 18f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(W - 0.3f, H - 0.4f, L - 0.6f);
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.04f;
            noise.frequency = 0.3f;
            dust.GetComponent<ParticleSystemRenderer>().sharedMaterial = TruckSparkMaterial();

            // --- Effets d'apparition, moteur ---
            truck.beamMaterial = TruckBeamMaterial();
            truck.sparkMaterial = TruckSparkMaterial();
            truck.rainMaterial = AdditiveMaterial("Pluie", "Universal Render Pipeline/Particles/Unlit", new Color(0.75f, 0.8f, 0.95f, 0.3f));
            var engine = root.gameObject.AddComponent<AudioSource>();
            engine.playOnAwake = false;
            Spatial(engine, 2f, 25f);
            truck.engine = engine;
        }

        static void SetDynamic(Transform t)
        {
            foreach (var child in t.GetComponentsInChildren<Transform>(true)) child.gameObject.isStatic = false;
        }

        /// <summary>Colonne de lumière dorée : Unlit transparent additif.</summary>
        static Material TruckBeamMaterial() => AdditiveMaterial("ColonneDoree", "Universal Render Pipeline/Unlit", new Color(1f, 0.75f, 0.32f, 0.35f));

        /// <summary>Particules dorées et poussière : Particles/Unlit additif.</summary>
        static Material TruckSparkMaterial() => AdditiveMaterial("EtincellesDorees", "Universal Render Pipeline/Particles/Unlit", new Color(1f, 0.85f, 0.55f, 1f));

        static Material AdditiveMaterial(string name, string shader, Color color)
        {
            string path = "Assets/_HotelDeNuit/Materials/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // additif
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>Matériaux chargés par le code du jeu (Resources) : gouttes de sang des impacts.</summary>
        static void CreateRuntimeMaterials()
        {
            const string folder = "Assets/_HotelDeNuit/Resources";
            const string path = folder + "/SangImpact.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f); // alpha
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.SetColor("_BaseColor", new Color(0.6f, 0.03f, 0.03f, 1f));
            EditorUtility.SetDirty(mat);
        }
    }
}
