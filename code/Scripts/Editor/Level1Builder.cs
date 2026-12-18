using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Network;
using HotelDeNuit.Player;
using HotelDeNuit.Voice;
using HotelDeNuit.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Menu « Hotel de Nuit > Créer le Level 1 (jeu complet) » :
    /// construit la scène jouable en multijoueur :
    /// entrée décorée (spawn) + hôtel (hall, bar, bureau, bibliothèque, lingerie, couloir,
    /// chambres, cuisine, salon du piano) + boutique (grande salle de réception),
    /// et tous les prefabs réseau (joueur, butin, chariot, araignée, Pianiste Mystérieuse).
    /// On peut relancer le menu à tout moment : tout est reconstruit à neuf.
    /// Repère : « facing » = direction vers laquelle un objet regarde (0 = +z, 90 = +x, 180 = -z, -90 = -x).
    /// </summary>
    public static partial class Level1Builder
    {
        const string Root = "Assets/_HotelDeNuit";
        const string ScenePath = Root + "/Scenes/Hotel_Level1.unity";
        const string PrefabsFolder = Root + "/Prefabs";

        const float H = 3.2f;        // hauteur sous plafond de l'hôtel
        const float ShopH = 5f;      // hauteur sous plafond de la boutique
        const float T = 0.2f;        // épaisseur des murs
        const float Door = 1.6f;     // largeur d'une porte
        const float WideDoor = 3f;   // grande porte (hall, salon du piano)

        static readonly Vector3 ShopOrigin = new(100f, 0f, 0f);

        static Material _carpet, _wallpaper, _ceiling, _wood, _bulb, _stone, _parquet, _black,
            _metal, _tint, _skin, _robe, _whiteEye, _lever, _shopWall, _thread,
            _wainscot, _molding, _gold, _marble, _marbleDark, _linen, _leaf, _pot, _hedge, _soil, _water,
            _redCarpet, _velvet, _window, _cream, _awning, _steel, _paleSkin, _mouth, _teeth, _eyeBlack, _eyeWhite,
            _paleDark, _gum;
        static Material[] _palette, _flowers, _bottles, _paintings;
        static Material _glow, _globe, _wallTiles, _wicker, _brass, _glass, _paper;
        static readonly Dictionary<Material, float> TileSizes = new();
        static readonly List<LootContainer> Containers = new();

        static void ApplyTexture(Material material, Texture2D texture, Color tint, float tileMeters)
        {
            ProceduralTextures.Apply(material, texture, tint);
            TileSizes[material] = tileMeters;
        }

        /// <summary>Texture sans couture de la planche des matières de Claude Design (09/12), répétée tous les tileMeters mètres.</summary>
        static void DesignTexture(Material material, string file, float tileMeters, Color? tint = null)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_HotelDeNuit/Textures/ClaudeDesign/" + file + ".png");
            if (texture == null) { Debug.LogWarning("Texture manquante : " + file); return; }
            ApplyTexture(material, texture, tint ?? Color.white, tileMeters);
        }

        static Material _wallMat;
        static float _wallHeight;
        static readonly List<HidingSpot> HidingSpots = new();
        static System.Random _rng;

        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root, "Settings");
            EnsureFolder(Root, "Prefabs");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ProceduralTextures.ClearMeshCache();
            CreateMaterials();
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            _doorsGroup = null;
            _rng = new System.Random(1957);

            // --- Prefabs réseau ------------------------------------------------
            var playerPrefab = BuildPlayerPrefab();
            var lootPrefab = BuildLootPrefab();
            var cartPrefab = BuildCartPrefab();
            var spiderPrefab = BuildSpiderPrefab();
            var pianoPrefab = BuildPianistPrefab();
            var chefPrefab = Level2Builder.BuildChefPrefab();
            var butlerPrefab = Level2Builder.BuildButlerPrefab();
            var knightPrefab = Level3Builder.BuildKnightPrefab();
            var maidPrefab = Level3Builder.BuildMaidPrefab();
            var humanPrefab = Level4Builder.BuildHumanPrefab();
            var guardPrefab = Level4Builder.BuildGuardPrefab();
            var waiterPrefab = Level4Builder.BuildWaiterPrefab();
            var passengerPrefab = Level6Builder.BuildPassengerPrefab();
            var watchmanPrefab = Level6Builder.BuildWatchmanPrefab();
            var crewmatePrefab = Level6Builder.BuildCrewmatePrefab();
            var ceremonyPrefab = Level6Builder.BuildCeremonyMasterPrefab(); // Level 10 (théâtre)
            var operatorPrefab = Level7Builder.BuildOperatorPrefab();
            var seamstressPrefab = Level8Builder.BuildSeamstressPrefab();
            var stagehandPrefab = Level8Builder.BuildStagehandPrefab();
            var spectatorPrefab = Level9Builder.BuildSpectatorPrefab();
            var gmPrefab = BuildGameManagerPrefab(lootPrefab, cartPrefab, spiderPrefab, pianoPrefab, chefPrefab, butlerPrefab);
            var gmComponent = gmPrefab.GetComponent<GameManager>();
            gmComponent.knightPrefab = knightPrefab.GetComponent<NetworkObject>();
            gmComponent.maidPrefab = maidPrefab.GetComponent<NetworkObject>();
            gmComponent.humanPrefab = humanPrefab.GetComponent<NetworkObject>();
            gmComponent.guardPrefab = guardPrefab.GetComponent<NetworkObject>();
            gmComponent.waiterPrefab = waiterPrefab.GetComponent<NetworkObject>();
            gmComponent.passengerPrefab = passengerPrefab.GetComponent<NetworkObject>();
            gmComponent.watchmanPrefab = watchmanPrefab.GetComponent<NetworkObject>();
            gmComponent.crewmatePrefab = crewmatePrefab.GetComponent<NetworkObject>();
            gmComponent.fifthPrefab = Level6Builder.BuildFifthMoverPrefab();
            gmComponent.operatorPrefab = operatorPrefab.GetComponent<NetworkObject>();
            gmComponent.seamstressPrefab = seamstressPrefab.GetComponent<NetworkObject>();
            gmComponent.stagehandPrefab = stagehandPrefab.GetComponent<NetworkObject>();
            gmComponent.spectatorPrefab = spectatorPrefab.GetComponent<NetworkObject>();
            gmComponent.ceremonyMasterPrefab = ceremonyPrefab.GetComponent<NetworkObject>();
            EditorUtility.SetDirty(gmPrefab);
            var allPrefabs = new[] { playerPrefab, lootPrefab, cartPrefab, spiderPrefab, pianoPrefab, chefPrefab, butlerPrefab, knightPrefab, maidPrefab, humanPrefab, guardPrefab, waiterPrefab, passengerPrefab, watchmanPrefab, crewmatePrefab, ceremonyPrefab, operatorPrefab, seamstressPrefab, stagehandPrefab, spectatorPrefab, gmPrefab };
            foreach (var prefab in allPrefabs) RefreshNetworkObjectHash(prefab);
            AssetDatabase.SaveAssets();

            // Photos des monstres pour le carnet de l'équipe de nuit (boutique).
            RenderMonsterPortraits((pianoPrefab, "Pianiste"), (spiderPrefab, "Araignee"), (chefPrefab, "Chef"),
                (butlerPrefab, "MaitreHotel"), (knightPrefab, "Chevalier"), (maidPrefab, "FemmeDeMenage"), (guardPrefab, "Garde"), (waiterPrefab, "Serveur"),
                (stagehandPrefab, "Machiniste"), (ceremonyPrefab, "MaitreCeremonie"));

            // --- Niveau ---------------------------------------------------------
            var ceilings = new GameObject("Plafonds").transform;
            BuildHotel(ceilings);
            BuildEntrance();
            BuildShop();
            var level1 = BuildLayout(ceilings);

            // --- Level 2 : les cuisines et le restaurant (plus loin dans la même scène) ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            _doorsGroup = null;
            Level2Builder.Build(level1);

            // --- Level 3 : le 3e étage hanté (z + 300) ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level3Builder.Build(level1);

            // --- Level 4 : l'étage habité (z + 450) ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level4Builder.Build(level1);

            // --- Level 6 : le parking souterrain (z + 600), après la fin de la V1 ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level6Builder.Build(level1);

            // --- Level 7 : la Direction du Minuit Palace (z + 750) ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level7Builder.Build(level1);

            // --- Level 8 : les Ateliers et la Costumerie (z + 900) ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level8Builder.Build(level1);

            // --- Level 9 : le Balcon et la Cabine de projection (z + 1050) ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level9Builder.Build(level1);

            // --- Level 10 : le Théâtre Valcourt (z + 1200), la fin : capturer le fantôme ---
            HidingSpots.Clear();
            Containers.Clear();
            Doors.Clear();
            Level10Builder.Build(level1);

            // --- Level 5 : le Jardin d'hiver (z + 1350), entre l'étage habité et le parking ---
            var garden = Etage5Builder.BuildInGame(level1);
            if (garden.rules != null)
            {
                gmComponent.gardenRulesPrefab = garden.rules;
                EditorUtility.SetDirty(gmPrefab);
                allPrefabs = allPrefabs.Concat(new[] { garden.rules.gameObject, garden.fleur != null ? garden.fleur.gameObject : null }).Where(p => p != null).ToArray();
                AssetDatabase.SaveAssets();
            }

            // Décor du menu principal : 6 monstres aux fenêtres, puis l'araignée sur la façade.
            BuildMenuBackdrop((pianoPrefab, "Pianiste"), (chefPrefab, "Chef"), (butlerPrefab, "MaitreHotel"),
                (maidPrefab, "FemmeDeMenage"), (knightPrefab, "Chevalier"), (knightPrefab, "Chevalier"), (spiderPrefab, "Araignee"));
            BuildAmbience();
            BuildTruck(); // le lobby : camion de déménagement devant l'hôtel
            PracticalLights.AddAll(); // appliques, lampadaires, lustres, clair de lune, panneaux SORTIE
            PracticalLights.ShadowBudget(); // une seule lumière avec ombres par pièce
            RotondeBuilder.Build(); // l'arène du Mode duel (après le budget d'ombres : elle a le sien, 3 lumières)
            MixerBuilder.Build(); // AudioMixer : Master / Voix / Jeu / Musique

            // --- Réseau et caméra du menu ---------------------------------------
            BuildNetworkManager(playerPrefab, gmPrefab, allPrefabs.Where(p => p != playerPrefab).ToArray());
            BuildMenuCamera();

            PlayerSettings.runInBackground = true; // indispensable pour tester à plusieurs sur un même PC

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            // Femme de Ménage et chevaliers : photos du carnet prises dans leur studio (une scène ouverte en plus :
            // seulement une fois le niveau enregistré, Unity refuse sinon).
            Level3Builder.RenderBestiaryPhotos();
            TutorialCaptures.Take(); // les images du tutoriel suivent le décor
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Hotel de Nuit] Level 1 créé : " + ScenePath + ". Appuie sur Play puis « Héberger une partie » !");
        }

        // ======================================================================
        // Matériaux
        // ======================================================================

        static void CreateMaterials()
        {
            _carpet = GetMaterial("Moquette", new Color(0.32f, 0.06f, 0.07f), 0.15f);
            _wallpaper = GetMaterial("PapierPeint", new Color(0.36f, 0.24f, 0.16f), 0.2f);
            _ceiling = GetMaterial("Plafond", new Color(0.55f, 0.5f, 0.42f), 0.1f);
            _wood = GetMaterial("BoisPorte", new Color(0.22f, 0.12f, 0.06f), 0.45f);
            _bulb = GetMaterial("Ampoule", new Color(1f, 0.85f, 0.6f), 0.5f, new Color(1f, 0.8f, 0.5f) * 2f);
            _stone = GetMaterial("Pierre", new Color(0.42f, 0.4f, 0.38f), 0.1f);
            _parquet = GetMaterial("Parquet", new Color(0.36f, 0.21f, 0.11f), 0.4f);
            _black = GetMaterial("LaqueNoire", new Color(0.03f, 0.03f, 0.03f), 0.85f);
            _metal = GetMaterial("Metal", new Color(0.6f, 0.6f, 0.65f), 0.7f);
            _tint = GetMaterial("Teinte", Color.white, 0.3f);
            _skin = GetMaterial("PeauMonstre", new Color(0.72f, 0.69f, 0.62f), 0.2f);
            _robe = GetMaterial("HabitMonstre", new Color(0.05f, 0.04f, 0.06f), 0.2f);
            _whiteEye = GetMaterial("OeilBlanc", Color.white, 0.5f, new Color(2f, 2f, 2f));
            _lever = GetMaterial("Levier", new Color(0.7f, 0.1f, 0.1f), 0.4f, new Color(0.4f, 0f, 0f));
            _shopWall = GetMaterial("MurBoutique", new Color(0.78f, 0.66f, 0.46f), 0.25f);
            _thread = GetMaterial("Toile", new Color(0.85f, 0.85f, 0.85f), 0.2f);

            _wainscot = GetMaterial("Lambris", new Color(0.17f, 0.09f, 0.05f), 0.5f);
            _molding = GetMaterial("Moulure", new Color(0.82f, 0.74f, 0.58f), 0.3f);
            _gold = GetMaterial("Laiton", new Color(0.9f, 0.68f, 0.28f), 0.85f);
            // Marbre ciré mais pas miroir : à 0,85, il reflétait surtout les fenêtres bleues et le sol du hall virait au bleu.
            _marble = GetMaterial("Marbre", new Color(0.88f, 0.86f, 0.8f), 0.4f);
            _marbleDark = GetMaterial("MarbreNoir", new Color(0.12f, 0.12f, 0.14f), 0.4f);
            _linen = GetMaterial("Linge", new Color(0.92f, 0.9f, 0.86f), 0.2f);
            _leaf = GetMaterial("Feuillage", new Color(0.13f, 0.42f, 0.16f), 0.3f);
            _pot = GetMaterial("TerreCuite", new Color(0.6f, 0.3f, 0.18f), 0.2f);
            _hedge = GetMaterial("Haie", new Color(0.08f, 0.3f, 0.1f), 0.1f);
            _soil = GetMaterial("Terre", new Color(0.18f, 0.11f, 0.06f), 0.05f);
            _water = GetMaterial("Eau", new Color(0.15f, 0.4f, 0.75f), 0.95f, new Color(0.05f, 0.25f, 0.6f));
            _redCarpet = GetMaterial("TapisRouge", new Color(0.62f, 0.05f, 0.08f), 0.15f);
            _velvet = GetMaterial("Velours", new Color(0.45f, 0.04f, 0.08f), 0.3f);
            _window = GetMaterial("Fenetre", new Color(0.12f, 0.18f, 0.35f), 0.95f, new Color(0.08f, 0.12f, 0.3f));
            _cream = GetMaterial("Facade", new Color(0.86f, 0.79f, 0.64f), 0.2f);
            _awning = GetMaterial("Auvent", new Color(0.6f, 0.05f, 0.1f), 0.3f);
            _steel = GetMaterial("Inox", new Color(0.75f, 0.77f, 0.8f), 0.9f);
            _paleSkin = GetMaterial("PeauAraignee", new Color(0.86f, 0.83f, 0.77f), 0.25f);
            _mouth = GetMaterial("Gueule", new Color(0.12f, 0.01f, 0.02f), 0.6f);
            _teeth = GetMaterial("Dents", new Color(0.95f, 0.93f, 0.82f), 0.5f);
            _eyeBlack = GetMaterial("OeilNoir", new Color(0.01f, 0.01f, 0.01f), 0.95f);
            _eyeWhite = GetMaterial("BlancOeil", new Color(0.92f, 0.9f, 0.84f), 0.6f);
            _paleDark = GetMaterial("PeauAraigneeSombre", new Color(0.55f, 0.5f, 0.44f), 0.3f);
            _gum = GetMaterial("Gencive", new Color(0.35f, 0.04f, 0.06f), 0.55f);
            _glow = GetMaterial("LueurObjet", Color.white, 0.6f, Color.white);

            // Textures générées (bois, parquet, papier peint, moquette, marbre...) et taille de répétition en mètres.
            TileSizes.Clear();
            ApplyTexture(_wood, ProceduralTextures.Wood(), Color.white, 1f);
            ApplyTexture(_wainscot, ProceduralTextures.Wainscot(), Color.white, 1f);
            ApplyTexture(_parquet, ProceduralTextures.Parquet(), Color.white, 2f);
            ApplyTexture(_wallpaper, ProceduralTextures.Wallpaper(), Color.white, 1.2f);
            ApplyTexture(_carpet, ProceduralTextures.Carpet(), Color.white, 1.5f);
            ApplyTexture(_redCarpet, ProceduralTextures.Carpet(), new Color(1.1f, 0.9f, 0.9f), 1f);
            ApplyTexture(_marble, ProceduralTextures.Marble(), Color.white, 2f);
            ApplyTexture(_marbleDark, ProceduralTextures.Marble(), new Color(0.18f, 0.18f, 0.2f), 2f);
            ApplyTexture(_stone, ProceduralTextures.Stone(), Color.white, 2f);
            ApplyTexture(_ceiling, ProceduralTextures.Ceiling(), Color.white, 2f);
            ApplyTexture(_hedge, ProceduralTextures.Hedge(), Color.white, 1f);
            ApplyTexture(_cream, ProceduralTextures.Facade(), Color.white, 2f);
            ApplyTexture(_shopWall, ProceduralTextures.Wallpaper(), new Color(1.6f, 1.5f, 1.2f), 1.2f);

            _palette = new[]
            {
                GetMaterial("Deco Bordeaux", new Color(0.5f, 0.06f, 0.1f), 0.3f),
                GetMaterial("Deco Vert", new Color(0.08f, 0.32f, 0.16f), 0.3f),
                GetMaterial("Deco Bleu", new Color(0.1f, 0.16f, 0.42f), 0.3f),
                GetMaterial("Deco Moutarde", new Color(0.78f, 0.56f, 0.14f), 0.3f),
                GetMaterial("Deco Prune", new Color(0.36f, 0.1f, 0.32f), 0.3f),
                GetMaterial("Deco Ocre", new Color(0.62f, 0.34f, 0.14f), 0.3f),
            };
            _flowers = new[]
            {
                GetMaterial("Fleur Rouge", new Color(0.9f, 0.1f, 0.15f), 0.3f),
                GetMaterial("Fleur Jaune", new Color(0.98f, 0.8f, 0.1f), 0.3f),
                GetMaterial("Fleur Violette", new Color(0.6f, 0.2f, 0.85f), 0.3f),
                GetMaterial("Fleur Rose", new Color(0.95f, 0.45f, 0.65f), 0.3f),
            };
            // Embellissement du Level 1 (14/12) : vraies toiles peintes, globe, faïence, osier, verre, papier.
            _paintings = new Material[4];
            for (int i = 0; i < 4; i++)
            {
                _paintings[i] = GetMaterial("Toile peinte " + (i + 1), Color.white, 0.35f);
                ProceduralTextures.Apply(_paintings[i], ProceduralTextures.Painting(i), Color.white);
            }
            _globe = GetMaterial("Globe ancien", Color.white, 0.55f);
            ProceduralTextures.Apply(_globe, ProceduralTextures.Globe(), Color.white);
            _wallTiles = GetMaterial("Faience cuisine", Color.white, 0.75f);
            ApplyTexture(_wallTiles, ProceduralTextures.Tiles(), Color.white, 0.6f);
            _wicker = GetMaterial("Osier", new Color(0.55f, 0.4f, 0.22f), 0.15f);
            _brass = GetMaterial("Laiton patine", new Color(0.62f, 0.46f, 0.2f), 0.7f);
            _glass = GetMaterial("Verre", new Color(0.75f, 0.85f, 0.8f), 0.95f, new Color(0.05f, 0.07f, 0.06f));
            _paper = GetMaterial("Papier jauni", new Color(0.86f, 0.8f, 0.66f), 0.1f);
            DesignTexture(_velvet, "L9_velours", 0.6f, new Color(0.85f, 0.55f, 0.55f));

            _bottles = new[]
            {
                GetMaterial("Bouteille Ambre", new Color(0.7f, 0.4f, 0.1f), 0.9f, new Color(0.25f, 0.12f, 0.02f)),
                GetMaterial("Bouteille Verte", new Color(0.1f, 0.45f, 0.2f), 0.9f, new Color(0.02f, 0.15f, 0.05f)),
                GetMaterial("Bouteille Rouge", new Color(0.55f, 0.05f, 0.1f), 0.9f, new Color(0.2f, 0.01f, 0.03f)),
            };
        }

        // ======================================================================
        // Prefabs
        // ======================================================================

        static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("Joueur");
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.3f;
            cc.skinWidth = 0.04f;
            root.AddComponent<NetworkObject>();
            ConfigureTransform(root.AddComponent<OwnerNetworkTransform>());
            var fps = root.AddComponent<FirstPersonController>();
            fps.enabled = false; // activé seulement pour le propriétaire

            var (bodyRig, bodyParts, suitParts, handTorch) = BuildScavengerBody(root.transform);
            var plate = bodyParts.First(r => r.name == "Insigne").transform;
            Label3D(plate.parent, "Nom", plate.localPosition + new Vector3(0f, 0f, 0.0075f), 0f, 0.0015f, new Color(0.08f, 0.07f, 0.06f));
            var badge = plate.parent.GetComponentInChildren<TextMesh>(true);
            bodyParts = bodyParts.Append(badge.GetComponent<Renderer>()).ToArray();

            var camGo = new GameObject("Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.05f;
            cam.fieldOfView = 70f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            // Zones d'ambiance locales (entrée, boutique) : sur le calque « Ignore Raycast » pour ne gêner aucun rayon.
            cam.GetUniversalAdditionalCameraData().volumeLayerMask = (1 << 0) | (1 << 2);
            // Un pixel invalide (NaN) ou infini, étalé par le bloom, faisait une énorme tache blanche (près de la Pianiste).
            cam.GetUniversalAdditionalCameraData().stopNaN = true;
            cam.enabled = false;
            var listener = camGo.AddComponent<AudioListener>();
            listener.enabled = false;

            var torchGo = new GameObject("LampeTorche");
            torchGo.transform.SetParent(camGo.transform, false);
            // Tenue dans la main gauche (les armes sont à droite) : le faisceau part de la tête de la lampe.
            torchGo.transform.localPosition = new Vector3(-0.2f, -0.2f, 0.42f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot;
            torch.range = 24f;
            torch.spotAngle = 55f;
            torch.innerSpotAngle = 25f;
            torch.intensity = 6f;
            torch.color = new Color(1f, 0.95f, 0.85f);
            torch.shadows = LightShadows.Soft;
            torch.shadowResolution = UnityEngine.Rendering.LightShadowResolution.High;
            torch.shadowNearPlane = 0.1f;
            torch.cookie = ProceduralTextures.FlashlightCookie(); // vrai faisceau : point chaud, anneau, halo
            torch.spotAngle = 62f;
            torch.innerSpotAngle = 20f;
            torch.intensity = 7f; // porte loin dans les grandes pièces sombres, sans éblouir de près
            var flashlight = torchGo.AddComponent<Flashlight>();
            flashlight.isLocalPlayer = false;
            flashlight.intensity = torch.intensity;
            BuildHeldTorch(flashlight);

            // Armes et objet porté, devant la caméra.
            var pivot = new GameObject("Armes").transform;
            pivot.SetParent(camGo.transform, false);
            pivot.localPosition = new Vector3(0.32f, -0.32f, 0.45f);
            var sword = new GameObject("Epee");
            sword.transform.SetParent(pivot, false);
            Visual(PrimitiveType.Cube, "Lame", sword.transform, new Vector3(0f, 0.42f, 0.05f), new Vector3(0.05f, 0.75f, 0.015f), _metal);
            Visual(PrimitiveType.Cube, "Garde", sword.transform, new Vector3(0f, 0.04f, 0.05f), new Vector3(0.18f, 0.03f, 0.03f), _gold);
            Visual(PrimitiveType.Cube, "Poignee", sword.transform, new Vector3(0f, -0.07f, 0.05f), new Vector3(0.035f, 0.18f, 0.035f), _wood);
            sword.SetActive(false);
            var bat = new GameObject("Baton");
            bat.transform.SetParent(pivot, false);
            Visual(PrimitiveType.Cylinder, "Bois", bat.transform, new Vector3(0f, 0.25f, 0.05f), new Vector3(0.06f, 0.35f, 0.06f), _wood);
            bat.SetActive(false);
            var carried = new GameObject("ObjetPorte").transform;
            carried.SetParent(camGo.transform, false);
            carried.localPosition = new Vector3(0f, -0.5f, 0.75f);

            // Voix : 3D à hauteur de bouche, talkie (2D grésillant), canal des morts (2D).
            var mouth = new GameObject("Voix");
            mouth.transform.SetParent(root.transform, false);
            mouth.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            var proximity = mouth.AddComponent<AudioSource>();
            proximity.playOnAwake = false;
            var wallFilter = mouth.AddComponent<AudioLowPassFilter>();
            wallFilter.cutoffFrequency = 22000f;

            var talkieGo = new GameObject("Talkie");
            talkieGo.transform.SetParent(root.transform, false);
            var talkie = talkieGo.AddComponent<AudioSource>();
            talkie.playOnAwake = false;
            talkie.spatialBlend = 0f;
            talkie.volume = 0.8f;
            talkieGo.AddComponent<AudioHighPassFilter>().cutoffFrequency = 500f;
            talkieGo.AddComponent<AudioLowPassFilter>().cutoffFrequency = 3500f;
            talkieGo.AddComponent<AudioDistortionFilter>().distortionLevel = 0.45f;

            var deadGo = new GameObject("VoixMorts");
            deadGo.transform.SetParent(root.transform, false);
            var dead = deadGo.AddComponent<AudioSource>();
            dead.playOnAwake = false;
            dead.spatialBlend = 0f;

            var inventory = root.AddComponent<PlayerInventory>();
            inventory.weaponPivot = pivot;
            inventory.swordVisual = sword;
            inventory.batVisual = bat;
            inventory.carriedRoot = carried;
            inventory.lootMaterial = _tint;
            inventory.lootGlowMaterial = _glow;

            root.AddComponent<PlayerInteractor>();
            var hud = root.AddComponent<PlayerHud>();
            hud.enabled = false;
            root.AddComponent<ProximityVoice>();
            var playback = root.AddComponent<VoicePlayback>();
            playback.proximitySource = proximity;
            playback.talkieSource = talkie;
            playback.deadSource = dead;
            playback.wallFilter = wallFilter;

            var player = root.AddComponent<PlayerNetwork>();
            player.badge = badge;
            player.cameraRoot = camGo.transform;
            player.playerCamera = cam;
            player.audioListener = listener;
            player.flashlight = flashlight;
            player.hud = hud;
            player.bodyRenderers = bodyParts;
            player.tintedRenderers = suitParts;
            var animator = root.AddComponent<PlayerBodyAnimator>();
            animator.rig = bodyRig;
            animator.handTorch = handTorch;
            fps.cameraRoot = camGo.transform;

            return SavePrefab(root, "Joueur");
        }

        /// <summary>
        /// La lampe torche vue en main à la 1re personne (enfant de la lumière : elle suit son balancement).
        /// Tout le modèle est derrière le point d'où part le faisceau : sinon le verre, collé à la lumière,
        /// recevrait un éclairage énorme et ferait un flash blanc devant les yeux.
        /// </summary>
        static void BuildHeldTorch(Flashlight flashlight)
        {
            var glove = GetMaterial("GantJoueur", new Color(0.24f, 0.21f, 0.18f), 0.2f);
            var glassOff = GetMaterial("VerreLampeEteinte", new Color(0.3f, 0.32f, 0.3f), 0.9f);
            var casing = GetMaterial("CorpsLampe", new Color(0.32f, 0.32f, 0.34f), 0.7f);
            var rubber = GetMaterial("CaoutchoucLampe", new Color(0.06f, 0.06f, 0.06f), 0.15f);
            var chrome = GetMaterial("ChromeLampe", new Color(0.78f, 0.78f, 0.8f), 0.95f);
            var stripe = GetMaterial("BandeLampe", new Color(0.95f, 0.72f, 0.12f), 0.4f);
            var led = GetMaterial("VoyantLampe", new Color(0.3f, 1f, 0.4f), 0.5f, new Color(0.2f, 1f, 0.3f) * 2f);
            var model = new GameObject("Lampe en main (1re personne)").transform;
            model.SetParent(flashlight.transform, false);
            // Inclinée : le manche descend vers le bas à gauche de l'écran, on voit le corps de la lampe.
            model.localRotation = Quaternion.Euler(-15f, 15f, 0f);
            var x90 = new Vector3(90f, 0f, 0f);
            // Manche alu, anneaux de caoutchouc antidérapants, bande jaune, culot moleté et dragonne.
            Visual(PrimitiveType.Cylinder, "Manche", model, new Vector3(0f, 0f, -0.15f), new Vector3(0.042f, 0.085f, 0.042f), casing, x90);
            foreach (var z in new[] { -0.215f, -0.2f, -0.185f })
                Visual(PrimitiveType.Cylinder, "Anneau antidérapant", model, new Vector3(0f, 0f, z), new Vector3(0.046f, 0.003f, 0.046f), rubber, x90);
            Visual(PrimitiveType.Cylinder, "Bande jaune", model, new Vector3(0f, 0f, -0.095f), new Vector3(0.0435f, 0.004f, 0.0435f), stripe, x90);
            Visual(PrimitiveType.Cylinder, "Culot", model, new Vector3(0f, 0f, -0.237f), new Vector3(0.047f, 0.006f, 0.047f), chrome, x90);
            Visual(PrimitiveType.Capsule, "Dragonne", model, new Vector3(0f, -0.03f, -0.255f), new Vector3(0.008f, 0.03f, 0.008f), rubber, new Vector3(-20f, 0f, 0f));
            Visual(PrimitiveType.Cube, "Clip", model, new Vector3(0.023f, 0f, -0.17f), new Vector3(0.005f, 0.012f, 0.07f), chrome);
            // Tête : col, ailettes de refroidissement, corps, bague chromée autour du verre.
            Visual(PrimitiveType.Cylinder, "Bague", model, new Vector3(0f, 0f, -0.07f), new Vector3(0.05f, 0.008f, 0.05f), _metal, x90);
            Visual(PrimitiveType.Cylinder, "Tête", model, new Vector3(0f, 0f, -0.04f), new Vector3(0.064f, 0.028f, 0.064f), casing, x90);
            foreach (var z in new[] { -0.058f, -0.047f, -0.036f })
                Visual(PrimitiveType.Cylinder, "Ailette", model, new Vector3(0f, 0f, z), new Vector3(0.068f, 0.002f, 0.068f), rubber, x90);
            Visual(PrimitiveType.Cylinder, "Bague du verre", model, new Vector3(0f, 0f, -0.014f), new Vector3(0.068f, 0.002f, 0.068f), chrome, x90);
            // Bouton et petit voyant vert de batterie.
            Visual(PrimitiveType.Cylinder, "Bouton", model, new Vector3(0f, 0.022f, -0.12f), new Vector3(0.014f, 0.006f, 0.014f), _lever);
            Visual(PrimitiveType.Sphere, "Voyant de batterie", model, new Vector3(0f, 0.022f, -0.103f), Vector3.one * 0.006f, led);
            var lens = Visual(PrimitiveType.Cylinder, "Verre", model, new Vector3(0f, 0f, -0.0105f), new Vector3(0.054f, 0.002f, 0.054f), glassOff, x90);
            // La main gantée qui la tient.
            Visual(PrimitiveType.Sphere, "Gant", model, new Vector3(-0.012f, -0.008f, -0.16f), new Vector3(0.07f, 0.065f, 0.11f), glove);
            Visual(PrimitiveType.Capsule, "Pouce", model, new Vector3(0.018f, 0.022f, -0.13f), new Vector3(0.022f, 0.035f, 0.022f), glove, new Vector3(70f, 0f, 0f));
            Visual(PrimitiveType.Capsule, "Poignet", model, new Vector3(-0.015f, -0.02f, -0.25f), new Vector3(0.06f, 0.07f, 0.06f), glove, x90);
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // ne fait pas d'ombre dans son propre faisceau
            model.gameObject.SetActive(false);
            flashlight.viewModel = model.gameObject;
            flashlight.lens = lens.GetComponent<Renderer>();
            flashlight.lensOn = _bulb;
            flashlight.lensOff = glassOff;
        }

        /// <summary>
        /// Le récupérateur (corps vu par les autres joueurs) : le squelette animé des clients du Level 4, habillé
        /// d'une combinaison de travail à la couleur du joueur (bandes réfléchissantes aux bras, au buste et aux jambes),
        /// casque de chantier avec lampe frontale, sac à dos, ceinture à outils et bottes.
        /// Renvoie le squelette, tous les morceaux (cachés quand il est mort ou caché), ceux de la combinaison
        /// (à teinter) et la lampe torche tenue en main.
        /// </summary>
        static (HumanRig rig, Renderer[] all, Renderer[] suit, GameObject torch) BuildScavengerBody(Transform root)
        {
            // La combinaison est claire : PlayerNetwork la teinte à la couleur du joueur.
            var suit = GetMaterial("CombinaisonJoueur", new Color(0.9f, 0.9f, 0.9f), 0.25f);
            var skin = GetMaterial("PeauJoueur", new Color(0.78f, 0.6f, 0.48f), 0.35f);
            var hair = GetMaterial("CheveuxJoueur", new Color(0.16f, 0.11f, 0.07f), 0.3f);
            var boots = GetMaterial("BottesJoueur", new Color(0.16f, 0.12f, 0.09f), 0.35f);
            var helmetMat = GetMaterial("CasqueJoueur", new Color(0.22f, 0.22f, 0.24f), 0.55f);
            var canvas = GetMaterial("ToileSacJoueur", new Color(0.3f, 0.25f, 0.17f), 0.15f);
            var strip = GetMaterial("BandeReflechissante", new Color(0.8f, 0.82f, 0.8f), 0.85f);

            var body = new GameObject("Corps").transform;
            body.SetParent(root, false);
            var rig = Level4Builder.BuildFigure(body, suit, suit, skin, hair, boots);
            rig.stepLength = 0.75f;

            Transform Find(string name) => body.GetComponentsInChildren<Transform>(true).First(t => t.name == name);
            var torso = Find("Buste");
            var head = Find("Tête");
            var pelvis = Find("Bassin");

            // Casque de chantier et lampe frontale.
            Visual(PrimitiveType.Sphere, "Casque", head, new Vector3(0f, 0.17f, -0.005f), new Vector3(0.25f, 0.22f, 0.27f), helmetMat);
            Visual(PrimitiveType.Cylinder, "Bord du casque", head, new Vector3(0f, 0.14f, 0.005f), new Vector3(0.29f, 0.008f, 0.31f), helmetMat);
            Visual(PrimitiveType.Cylinder, "Lampe frontale", head, new Vector3(0f, 0.2f, 0.135f), new Vector3(0.05f, 0.02f, 0.05f), _black, new Vector3(90f, 0f, 0f));
            Visual(PrimitiveType.Cylinder, "Verre de la frontale", head, new Vector3(0f, 0.2f, 0.146f), new Vector3(0.036f, 0.004f, 0.036f), _bulb, new Vector3(90f, 0f, 0f));

            // Sac à dos, bretelles, ceinture à outils.
            Visual(PrimitiveType.Cube, "Sac à dos", torso, new Vector3(0f, 0.27f, -0.17f), new Vector3(0.3f, 0.36f, 0.14f), canvas);
            Visual(PrimitiveType.Cube, "Rabat du sac", torso, new Vector3(0f, 0.43f, -0.165f), new Vector3(0.31f, 0.07f, 0.15f), canvas, new Vector3(-10f, 0f, 0f));
            Visual(PrimitiveType.Cube, "Poche du sac", torso, new Vector3(0f, 0.18f, -0.25f), new Vector3(0.2f, 0.14f, 0.05f), canvas);
            foreach (var x in new[] { -0.09f, 0.09f })
                Visual(PrimitiveType.Cube, "Bretelle", torso, new Vector3(x, 0.3f, 0.105f), new Vector3(0.04f, 0.3f, 0.02f), canvas);
            Visual(PrimitiveType.Cylinder, "Ceinture à outils", pelvis, new Vector3(0f, 0.05f, 0f), new Vector3(0.4f, 0.03f, 0.28f), boots);
            Visual(PrimitiveType.Cube, "Pochette", pelvis, new Vector3(0.17f, 0.0f, 0.06f), new Vector3(0.07f, 0.1f, 0.08f), canvas);

            // Bandes réfléchissantes.
            Visual(PrimitiveType.Cylinder, "Bande (buste)", torso, new Vector3(0f, 0.12f, 0f), new Vector3(0.39f, 0.015f, 0.25f), strip);
            foreach (var name in new[] { "Coude G", "Coude D" })
                Visual(PrimitiveType.Cylinder, "Bande (bras)", Find(name), new Vector3(0f, -0.06f, 0f), new Vector3(0.105f, 0.012f, 0.105f), strip);
            foreach (var name in new[] { "Genou G", "Genou D" })
                Visual(PrimitiveType.Cylinder, "Bande (jambe)", Find(name), new Vector3(0f, -0.14f, 0f), new Vector3(0.13f, 0.012f, 0.14f), strip);

            // Insigne de poitrine : le nom du joueur y est écrit (BuildPlayerPrefab) ; vierge sur l'Équipier.
            Visual(PrimitiveType.Cube, "Insigne", torso, new Vector3(-0.118f, 0.335f, 0.122f), new Vector3(0.085f, 0.042f, 0.012f),
                GetMaterial("InsigneJoueur", new Color(0.85f, 0.84f, 0.78f), 0.2f));

            // Lampe torche tenue dans la main droite (le bras se tend quand elle est allumée).
            var torch = new GameObject("Lampe en main");
            torch.transform.SetParent(Find("Coude D"), false);
            Visual(PrimitiveType.Cylinder, "Manche de la lampe", torch.transform, new Vector3(0f, -0.33f, 0.03f), new Vector3(0.04f, 0.08f, 0.04f), _black);
            Visual(PrimitiveType.Cylinder, "Tête de la lampe", torch.transform, new Vector3(0f, -0.42f, 0.03f), new Vector3(0.055f, 0.025f, 0.055f), _metal);
            Visual(PrimitiveType.Cylinder, "Verre de la lampe", torch.transform, new Vector3(0f, -0.446f, 0.03f), new Vector3(0.045f, 0.003f, 0.045f), _bulb);
            torch.SetActive(false);

            var all = body.GetComponentsInChildren<Renderer>(true);
            var suitParts = all.Where(r => r.sharedMaterial == suit).ToArray();
            return (rig, all, suitParts, torch);
        }

        static GameObject BuildLootPrefab()
        {
            var root = new GameObject("Butin");
            root.AddComponent<NetworkObject>();
            var box = root.AddComponent<BoxCollider>();
            var loot = root.AddComponent<LootItem>();
            loot.box = box;
            var model = new GameObject("Modele").transform;
            model.SetParent(root.transform, false);
            loot.modelRoot = model;
            loot.baseMaterial = _tint;
            loot.glowMaterial = _glow;

            var glowGo = new GameObject("Lueur");
            glowGo.transform.SetParent(root.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var glow = glowGo.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 2.5f;
            glow.intensity = 0.8f;
            glow.color = new Color(1f, 0.85f, 0.5f);
            glow.shadows = LightShadows.None;
            glow.enabled = false;
            loot.glow = glow;

            return SavePrefab(root, "Butin");
        }

        static GameObject BuildCartPrefab()
        {
            var root = new GameObject("Chariot");
            root.AddComponent<NetworkObject>();
            ConfigureTransform(root.AddComponent<OwnerNetworkTransform>());
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.75f, 0f);
            box.size = new Vector3(0.85f, 1.5f, 1.25f);
            var cart = root.AddComponent<Cart>();

            // Chariot à bagages d'hôtel de luxe : plateau en velours rouge, montants et arche en laiton,
            // barre de poussée à l'arrière, roues pivotantes à moyeu doré.
            var t = root.transform;
            const float hw = 0.4f, hd = 0.6f, deck = 0.3f, top = 1.5f;
            Visual(PrimitiveType.Cube, "Plateau", t, new Vector3(0f, deck - 0.04f, 0f), new Vector3(hw * 2f + 0.06f, 0.06f, hd * 2f + 0.06f), _wood);
            Visual(PrimitiveType.Cube, "Velours", t, new Vector3(0f, deck, 0f), new Vector3(hw * 2f - 0.02f, 0.02f, hd * 2f - 0.02f), _velvet);
            foreach (var s in new[] { -1f, 1f })
            {
                Visual(PrimitiveType.Cube, "Liseré", t, new Vector3(s * (hw + 0.035f), deck - 0.01f, 0f), new Vector3(0.03f, 0.08f, hd * 2f + 0.1f), _gold);
                Visual(PrimitiveType.Cube, "Liseré", t, new Vector3(0f, deck - 0.01f, s * (hd + 0.035f)), new Vector3(hw * 2f + 0.1f, 0.08f, 0.03f), _gold);
            }
            // Montants aux 4 coins + arche en haut (côtés) + barres basses pour retenir les objets.
            foreach (var x in new[] { -hw, hw })
            {
                foreach (var z in new[] { -hd, hd })
                {
                    Visual(PrimitiveType.Cylinder, "Montant", t, new Vector3(x, (deck + top) / 2f, z), new Vector3(0.045f, (top - deck) / 2f, 0.045f), _gold);
                    Visual(PrimitiveType.Sphere, "Boule", t, new Vector3(x, top + 0.03f, z), Vector3.one * 0.08f, _gold);
                }
                Visual(PrimitiveType.Cylinder, "Barre haute", t, new Vector3(x, top, 0f), new Vector3(0.04f, hd, 0.04f), _gold, new Vector3(90f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Barre basse", t, new Vector3(x, deck + 0.22f, 0f), new Vector3(0.025f, hd, 0.025f), _gold, new Vector3(90f, 0f, 0f));
            }
            Visual(PrimitiveType.Cylinder, "Penderie", t, new Vector3(0f, top, 0f), new Vector3(0.035f, hw, 0.035f), _gold, new Vector3(0f, 0f, 90f));
            Visual(PrimitiveType.Cylinder, "Barre avant", t, new Vector3(0f, deck + 0.22f, hd), new Vector3(0.025f, hw, 0.025f), _gold, new Vector3(0f, 0f, 90f));
            // Barre de poussée (côté joueur) avec poignée en bois.
            Visual(PrimitiveType.Cylinder, "Barre de poussée", t, new Vector3(0f, 1.05f, -hd), new Vector3(0.05f, hw, 0.05f), _gold, new Vector3(0f, 0f, 90f));
            Visual(PrimitiveType.Cylinder, "Poignée", t, new Vector3(0f, 1.05f, -hd), new Vector3(0.065f, hw * 0.6f, 0.065f), _wood, new Vector3(0f, 0f, 90f));
            // Roues pivotantes.
            foreach (var x in new[] { -hw + 0.06f, hw - 0.06f })
            foreach (var z in new[] { -hd + 0.08f, hd - 0.08f })
            {
                Visual(PrimitiveType.Cube, "Fourche", t, new Vector3(x, 0.17f, z), new Vector3(0.06f, 0.1f, 0.08f), _metal);
                Visual(PrimitiveType.Cylinder, "Roue", t, new Vector3(x, 0.09f, z), new Vector3(0.18f, 0.025f, 0.18f), _black, new Vector3(0f, 0f, 90f));
                Visual(PrimitiveType.Cylinder, "Moyeu", t, new Vector3(x, 0.09f, z), new Vector3(0.07f, 0.03f, 0.07f), _gold, new Vector3(0f, 0f, 90f));
            }

            var contents = new GameObject("Contenu").transform;
            contents.SetParent(t, false);
            contents.localPosition = new Vector3(0f, deck + 0.02f, 0f);

            var squeak = root.AddComponent<AudioSource>();
            squeak.playOnAwake = false;
            Spatial(squeak, 1.5f, 18f);

            cart.contentsRoot = contents;
            cart.contentsMaterial = _tint;
            cart.glowMaterial = _glow;
            cart.squeakSource = squeak;
            return SavePrefab(root, "Chariot");
        }

        /// <summary>
        /// L'Araignée d'après le dessin : corps pâle, tête ronde couverte d'yeux (2 gros, 8 petits),
        /// grande gueule pleine de dents avec une mâchoire qui s'ouvre, 8 longues pattes terminées par des mains.
        /// Accrochée au plafond : le point de pivot est au plafond, le corps pend dessous.
        /// Les pattes sont animées par SpiderRig : chaque main s'agrippe au plafond, ou au mur
        /// s'il y en a un sur son chemin, donc plus aucune patte ne traverse les murs.
        /// </summary>
        static GameObject BuildSpiderPrefab()
        {
            var root = new GameObject("Araignee");
            root.AddComponent<NetworkObject>();
            ConfigureTransform(root.AddComponent<NetworkTransform>());
            var agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false; // activé par le serveur au spawn
            agent.radius = 0.5f;
            agent.height = 0.6f;
            agent.speed = 2f;
            agent.acceleration = 14f;
            agent.angularSpeed = 400f;
            agent.baseOffset = 3.15f;
            agent.stoppingDistance = 0.2f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            var col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, -0.45f, 0.1f);
            col.radius = 0.6f;
            col.height = 1.4f;
            col.direction = 2;
            var spider = root.AddComponent<SpiderMonster>();
            var rig = root.AddComponent<SpiderRig>();
            var t = root.transform;

            // Pivot du corps : SpiderRig le décale quand l'araignée frôle un mur.
            var body = new GameObject("Corps").transform;
            body.SetParent(t, false);

            // Thorax, avec un plastron plus sombre visible d'en bas.
            Visual(PrimitiveType.Sphere, "Thorax", body, new Vector3(0f, -0.33f, 0.05f), new Vector3(0.46f, 0.32f, 0.56f), _paleSkin);
            Visual(PrimitiveType.Sphere, "Plastron", body, new Vector3(0f, -0.43f, 0.05f), new Vector3(0.3f, 0.12f, 0.4f), _paleDark);

            // Abdomen annelé qui « respire » (animé par SpiderRig).
            var abdomen = new GameObject("Abdomen").transform;
            abdomen.SetParent(body, false);
            abdomen.localPosition = new Vector3(0f, -0.3f, -0.22f);
            var belly = new Vector3(0f, -0.04f, -0.3f);
            var bellySize = new Vector3(0.6f, 0.5f, 0.78f);
            Visual(PrimitiveType.Sphere, "Ventre", abdomen, belly, bellySize, _paleSkin);
            foreach (var dz in new[] { 0.2f, 0f, -0.2f })
            {
                float k = Mathf.Sqrt(1f - Mathf.Pow(dz / (bellySize.z / 2f), 2f)) * 1.06f;
                Visual(PrimitiveType.Sphere, "Anneau", abdomen, belly + new Vector3(0f, 0f, dz), new Vector3(bellySize.x * k, bellySize.y * k, 0.05f), _paleDark);
            }
            foreach (var dz in new[] { 0.15f, 0f, -0.15f })
                Visual(PrimitiveType.Sphere, "Bosse", abdomen, belly + new Vector3(0f, -0.23f, dz), Vector3.one * 0.08f, _paleDark);
            Visual(PrimitiveType.Sphere, "Filiere", abdomen, belly + new Vector3(0f, -0.08f, -0.38f), Vector3.one * 0.1f, _paleDark);

            // Cou et tête couverte d'yeux.
            Bone(body, "Cou", new Vector3(0f, -0.36f, 0.26f), new Vector3(0f, -0.46f, 0.4f), 0.2f, _paleSkin);
            var headCenter = new Vector3(0f, -0.5f, 0.48f);
            Visual(PrimitiveType.Sphere, "Tete", body, headCenter, new Vector3(0.56f, 0.52f, 0.5f), _paleSkin);
            foreach (var x in new[] { -0.1f, 0.1f })
            {
                Visual(PrimitiveType.Sphere, "Gros oeil", body, new Vector3(x, -0.43f, 0.7f), Vector3.one * 0.14f, _eyeWhite);
                Visual(PrimitiveType.Sphere, "Pupille", body, new Vector3(x, -0.43f, 0.76f), Vector3.one * 0.075f, _eyeBlack);
                Visual(PrimitiveType.Sphere, "Reflet", body, new Vector3(x + 0.02f, -0.41f, 0.795f), Vector3.one * 0.022f, _whiteEye);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f + 22.5f) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 0.22f, -0.47f + Mathf.Sin(a) * 0.17f, 0.66f);
                Visual(PrimitiveType.Sphere, "Petit oeil", body, p, Vector3.one * 0.06f, _eyeWhite);
                Visual(PrimitiveType.Sphere, "Petite pupille", body, p + new Vector3(0f, 0f, 0.025f), Vector3.one * 0.035f, _eyeBlack);
            }

            // Gueule : intérieur sombre, gencive et crocs du haut (fixes).
            Visual(PrimitiveType.Sphere, "Gueule", body, new Vector3(0f, -0.64f, 0.6f), new Vector3(0.34f, 0.14f, 0.16f), _mouth);
            Visual(PrimitiveType.Sphere, "Gencive haute", body, new Vector3(0f, -0.6f, 0.64f), new Vector3(0.34f, 0.06f, 0.12f), _gum);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.14f + i * 0.035f;
                float len = 0.045f + 0.03f * (1f - Mathf.Abs(x) / 0.14f);
                Visual(PrimitiveType.Cube, "Croc", body, new Vector3(x, -0.61f - len / 2f, 0.685f - Mathf.Abs(x) * 0.25f),
                    new Vector3(0.018f, len, 0.018f), _teeth, new Vector3(0f, 0f, -x * 60f));
            }

            // Mâchoire du bas, articulée (s'ouvre pendant la poursuite et l'attaque).
            var jaw = new GameObject("Machoire").transform;
            jaw.SetParent(body, false);
            jaw.localPosition = new Vector3(0f, -0.63f, 0.47f);
            Visual(PrimitiveType.Sphere, "Menton", jaw, new Vector3(0f, -0.05f, 0.13f), new Vector3(0.36f, 0.1f, 0.26f), _paleSkin);
            Visual(PrimitiveType.Sphere, "Gencive basse", jaw, new Vector3(0f, -0.02f, 0.17f), new Vector3(0.3f, 0.05f, 0.16f), _gum);
            for (int i = 0; i < 7; i++)
            {
                float x = -0.12f + i * 0.04f;
                Visual(PrimitiveType.Cube, "Dent", jaw, new Vector3(x, 0.012f, 0.21f - Mathf.Abs(x) * 0.3f),
                    new Vector3(0.016f, 0.045f, 0.016f), _teeth, new Vector3(0f, 0f, x * 60f));
            }

            // 8 longues pattes. Les segments sont placés à chaque image par SpiderRig (IK).
            float[] rows = { 0.26f, 0.1f, -0.06f, -0.22f };
            float[] reach = { 1.05f, 0.45f, -0.35f, -0.95f };
            var legs = new List<SpiderRig.Leg>();
            foreach (var side in new[] { -1f, 1f })
                for (int i = 0; i < rows.Length; i++)
                {
                    var shoulder = new GameObject("Epaule").transform;
                    shoulder.SetParent(body, false);
                    shoulder.localPosition = new Vector3(side * 0.2f, -0.3f, rows[i]);
                    Visual(PrimitiveType.Sphere, "Hanche", shoulder, Vector3.zero, Vector3.one * 0.13f, _paleSkin);

                    legs.Add(new SpiderRig.Leg
                    {
                        shoulder = shoulder,
                        upper = Visual(PrimitiveType.Capsule, "Cuisse", t, Vector3.zero, Vector3.one * 0.1f, _paleSkin).transform,
                        lower = Visual(PrimitiveType.Capsule, "Tibia", t, Vector3.zero, Vector3.one * 0.1f, _paleSkin).transform,
                        knee = Visual(PrimitiveType.Sphere, "Genou", t, Vector3.zero, Vector3.one * 0.11f, _paleDark).transform,
                        hand = BuildSpiderHand(t),
                        restOffset = new Vector3(side * 1.15f, -0.05f, reach[i]),
                        group = (i + (side > 0f ? 1 : 0)) % 2, // pas alternés : gauche 1-3 avec droite 2-4
                        side = side,
                    });
                }

            var thread = Visual(PrimitiveType.Cube, "Fil", t, Vector3.zero, new Vector3(0.015f, 0.01f, 0.015f), _thread);
            thread.SetActive(false);

            var skitter = root.AddComponent<AudioSource>();
            skitter.playOnAwake = false;
            Spatial(skitter, 1.5f, 18f);

            spider.thread = thread.transform;
            spider.skitterSource = skitter;

            rig.body = body;
            rig.abdomen = abdomen;
            rig.jaw = jaw;
            rig.monster = spider;
            rig.legs = legs.ToArray();
            rig.SnapToRest(); // pose de repos pour que le prefab soit joli dans l'éditeur
            return SavePrefab(root, "Araignee");
        }

        /// <summary>
        /// Main d'araignée : axe Y = vers l'extérieur de la surface agrippée, axe Z = direction des doigts.
        /// La surface est juste sous la paume ; les doigts se recourbent dessus comme des griffes.
        /// </summary>
        static Transform BuildSpiderHand(Transform parent)
        {
            var hand = new GameObject("Main").transform;
            hand.SetParent(parent, false);
            var palm = new Vector3(0f, -0.03f, 0.04f);
            Visual(PrimitiveType.Sphere, "Poignet", hand, Vector3.zero, Vector3.one * 0.075f, _paleSkin);
            Visual(PrimitiveType.Sphere, "Paume", hand, palm, new Vector3(0.13f, 0.045f, 0.15f), _paleSkin);
            foreach (var angle in new[] { -28f, -9f, 9f, 28f })
            {
                var dir = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var a = palm + dir * 0.06f;
                var b = a + dir * 0.13f + Vector3.down * 0.01f;
                var c = b + dir * 0.1f + Vector3.down * 0.035f;
                Bone(hand, "Doigt", a, b, 0.028f, _paleSkin);
                Visual(PrimitiveType.Sphere, "Phalange", hand, b, Vector3.one * 0.032f, _paleDark);
                Bone(hand, "Griffe", b, c, 0.02f, _paleSkin);
            }
            var thumbDir = Quaternion.Euler(0f, -70f, 0f) * Vector3.forward;
            Bone(hand, "Pouce", palm, palm + thumbDir * 0.13f + Vector3.down * 0.02f, 0.03f, _paleSkin);
            return hand;
        }

        /// <summary>Capsule (os arrondi) entre deux points, en coordonnées locales.</summary>
        static GameObject Bone(Transform parent, string name, Vector3 from, Vector3 to, float thickness, Material mat)
        {
            var d = to - from;
            var go = Visual(PrimitiveType.Capsule, name, parent, (from + to) / 2f, new Vector3(thickness, d.magnitude / 2f, thickness), mat);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, d.normalized);
            return go;
        }

        static void Limb(Transform parent, string name, Vector3 from, Vector3 to, float thickness, Material mat)
        {
            var go = Visual(PrimitiveType.Cube, name, parent, (from + to) / 2f, new Vector3(thickness, thickness, Vector3.Distance(from, to)), mat);
            go.transform.localRotation = Quaternion.LookRotation(to - from);
        }

        /// <summary>
        /// La Pianiste Mystérieuse : une Dame Blanche en robe de mariée déchirée, longs cheveux noirs,
        /// visage blafard aux yeux noirs, bouche qui s'ouvre en hurlant, lambeaux de voile, bras longs et mains osseuses.
        /// Le pivot est au siège du piano. PianistRig l'anime (assise au piano, à l'écoute, en chasse...).
        /// </summary>
        static GameObject BuildPianistPrefab()
        {
            var root = new GameObject("PianisteMysterieuse");
            root.AddComponent<NetworkObject>();
            ConfigureTransform(root.AddComponent<NetworkTransform>());
            var agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false;
            agent.radius = 0.45f;
            agent.height = 2.1f;
            agent.speed = 4.8f;
            agent.acceleration = 25f;
            agent.angularSpeed = 600f;
            agent.stoppingDistance = 0.1f;
            var col = root.AddComponent<CapsuleCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 1.05f, 0f);
            col.radius = 0.5f;
            col.height = 2.1f;
            var monster = root.AddComponent<MysteriousPianist>();
            var rig = root.AddComponent<PianistRig>();
            var t = root.transform;

            // Ivoire sali, pas blanc pur : sous la lampe torche, un blanc presque pur « brûlait » l'image.
            // (Le gros halo blanc qu'on voyait autour d'elle venait de sa robe et de son corsage : voir LatheMesh.)
            var dress = GetMaterial("RobeMariee", new Color(0.6f, 0.57f, 0.52f), 0.1f);
            var skin = GetMaterial("PeauPianiste", new Color(0.74f, 0.71f, 0.67f), 0.3f);
            var hair = GetMaterial("CheveuxNoirs", new Color(0.05f, 0.045f, 0.04f), 0.35f);
            var blood = GetMaterial("LevresPianiste", new Color(0.3f, 0.02f, 0.03f), 0.25f);
            // Yeux et gorge mats : le noir très brillant des autres monstres, éclairé de près par la lampe,
            // faisait un reflet si intense que le bloom en tirait de grosses boules blanches.
            var eyes = GetMaterial("OeilPianiste", new Color(0.01f, 0.01f, 0.01f), 0.2f);

            // Silhouette (robe + buste) : PianistRig l'avance sur le banc quand elle joue.
            var silhouette = new GameObject("Silhouette").transform;
            silhouette.SetParent(t, false);

            // Robe longue évasée à l'ourlet déchiré (hauteur 1 m, mise à l'échelle de la taille par le rig).
            var skirt = new GameObject("Robe").transform;
            skirt.SetParent(silhouette, false);
            LatheObject("Jupe", skirt, LatheMesh("Pianiste_Jupe", new[]
                {
                    new Vector2(0.72f, 0f), new Vector2(0.62f, 0.12f), new Vector2(0.45f, 0.4f),
                    new Vector2(0.3f, 0.7f), new Vector2(0.2f, 0.92f), new Vector2(0.14f, 1.02f),
                }, 0.25f, 3), dress);

            // Buste (pivot à la taille).
            var torso = new GameObject("Buste").transform;
            torso.SetParent(silhouette, false);
            torso.localPosition = new Vector3(0f, 1f, 0f);
            LatheObject("Corsage", torso, LatheMesh("Pianiste_Corsage", new[]
                {
                    new Vector2(0.14f, 0f), new Vector2(0.12f, 0.07f), new Vector2(0.14f, 0.18f),
                    new Vector2(0.15f, 0.32f), new Vector2(0.1f, 0.42f), new Vector2(0.001f, 0.43f),
                }, 0f, 0), dress);
            foreach (var x in new[] { -0.15f, 0.15f })
                Visual(PrimitiveType.Sphere, "Epaule", torso, new Vector3(x, 0.38f, 0f), new Vector3(0.09f, 0.07f, 0.08f), dress);
            Bone(torso, "Cou", new Vector3(0f, 0.4f, 0f), new Vector3(0f, 0.53f, 0.01f), 0.065f, skin);

            // Tête : visage blafard, yeux noirs, bouche qui s'ouvre (pivot mis à l'échelle par le rig).
            var head = new GameObject("Tete").transform;
            head.SetParent(torso, false);
            head.localPosition = new Vector3(0f, 0.52f, 0.01f);
            Visual(PrimitiveType.Sphere, "Visage", head, new Vector3(0f, 0.14f, 0.02f), new Vector3(0.19f, 0.27f, 0.21f), skin);
            foreach (var x in new[] { -0.05f, 0.05f })
                Visual(PrimitiveType.Sphere, "Oeil", head, new Vector3(x, 0.2f, 0.1f), new Vector3(0.05f, 0.04f, 0.03f), eyes);
            var mouth = new GameObject("Bouche").transform;
            mouth.SetParent(head, false);
            mouth.localPosition = new Vector3(0f, 0.06f, 0.105f);
            Visual(PrimitiveType.Sphere, "Levres", mouth, new Vector3(0f, -0.02f, 0f), new Vector3(0.08f, 0.13f, 0.04f), blood);
            Visual(PrimitiveType.Sphere, "Gorge", mouth, new Vector3(0f, -0.02f, 0.006f), new Vector3(0.06f, 0.11f, 0.03f), eyes);

            // Longs cheveux noirs (13 mèches de 3 segments) qui tombent jusqu'à la taille.
            for (int i = 0; i < 13; i++)
            {
                float a = (i / 12f - 0.5f) * Mathf.PI;
                float x = Mathf.Sin(a) * 0.17f, z = -Mathf.Cos(a) * 0.15f;
                var p0 = new Vector3(x * 0.5f, 0.34f, z * 0.2f);
                var p1 = new Vector3(x * 1.05f, 0.26f, z);
                var p2 = new Vector3(x * 1.1f, -0.02f, z * 1.1f);
                var p3 = new Vector3(x * 0.95f, -0.75f + (i % 3) * 0.08f, z * 1.1f);
                Bone(head, "Meche", p0, p1, 0.024f, hair);
                Bone(head, "Meche", p1, p2, 0.024f, hair);
                Bone(head, "Meche", p2, p3, 0.022f, hair);
            }

            // Lambeaux du voile arraché, qui pendent dans le dos.
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 4f - 0.5f) * 2.2f;
                var top = new Vector3(Mathf.Sin(a) * 0.17f, 0.33f, -Mathf.Cos(a) * 0.12f);
                var mid = new Vector3(Mathf.Sin(a) * 0.3f, -0.02f, -0.25f);
                var end = new Vector3(Mathf.Sin(a) * 0.38f, -0.52f, -0.3f - i * 0.03f);
                Bone(head, "Voile", top, mid, 0.06f, dress).transform.localScale += new Vector3(0f, 0f, -0.04f);
                Bone(head, "Voile", mid, end, 0.06f, dress).transform.localScale += new Vector3(0f, 0f, -0.04f);
            }

            // Bras longs et mains osseuses (segments placés par PianistRig).
            rig.left = BuildPianistArm(t, torso, -1f, skin);
            rig.right = BuildPianistArm(t, torso, 1f, skin);

            var music = root.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.volume = 0.8f;
            Spatial(music, 4f, 35f);
            music.spatialBlend = 0.9f;

            var voiceGo = new GameObject("Cris");
            voiceGo.transform.SetParent(t, false);
            voiceGo.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            var voice = voiceGo.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            Spatial(voice, 4f, 40f);

            monster.musicSource = music;
            monster.voiceSource = voice;

            rig.monster = monster;
            rig.silhouette = silhouette;
            rig.skirt = skirt;
            rig.torso = torso;
            rig.head = head;
            rig.mouth = mouth;
            // Pose de chasse dans le prefab : c'est elle qu'on voit sur la photo du carnet et au menu.
            rig.ApplyPoseInstant(PianistState.Chasse);
            return SavePrefab(root, "PianisteMysterieuse");
        }

        static PianistRig.Arm BuildPianistArm(Transform root, Transform torso, float side, Material skin)
        {
            var shoulder = new GameObject(side < 0f ? "Epaule gauche" : "Epaule droite").transform;
            shoulder.SetParent(torso, false);
            shoulder.localPosition = new Vector3(side * 0.16f, 0.37f, 0f);

            var hand = new GameObject(side < 0f ? "Main gauche" : "Main droite").transform;
            hand.SetParent(root, false);
            // Main osseuse : axe Z = vers le bout des doigts, qui se recourbent vers le bas.
            Visual(PrimitiveType.Sphere, "Paume", hand, new Vector3(0f, 0f, 0.03f), new Vector3(0.06f, 0.025f, 0.08f), skin);
            for (int i = 0; i < 4; i++)
            {
                float off = (i - 1.5f) * 0.02f;
                var a = new Vector3(off, 0f, 0.06f);
                var b = a + new Vector3(off * 0.4f, -0.02f, 0.08f);
                var c = b + new Vector3(0f, -0.05f, 0.04f);
                Bone(hand, "Doigt", a, b, 0.014f, skin);
                Bone(hand, "Doigt", b, c, 0.011f, skin);
            }
            Bone(hand, "Pouce", new Vector3(-side * 0.03f, 0f, 0.03f), new Vector3(-side * 0.06f, -0.02f, 0.08f), 0.014f, skin);

            return new PianistRig.Arm
            {
                shoulder = shoulder,
                upper = Visual(PrimitiveType.Capsule, "Bras", root, Vector3.zero, Vector3.one * 0.05f, skin).transform,
                lower = Visual(PrimitiveType.Capsule, "Avant-bras", root, Vector3.zero, Vector3.one * 0.04f, skin).transform,
                elbow = Visual(PrimitiveType.Sphere, "Coude", root, Vector3.zero, Vector3.one * 0.05f, skin).transform,
                hand = hand,
                side = side,
            };
        }

        /// <summary>
        /// Maillage « tourné » (comme sur un tour de potier) à partir d'un profil (rayon, hauteur), visible des deux côtés.
        /// ragged &gt; 0 : l'ourlet du bas est déchiré (des pointes irrégulières). Enregistré dans Meshes/.
        /// </summary>
        static Mesh LatheMesh(string name, Vector2[] profile, float ragged, int seed, int segments = 48)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int rings = profile.Length;
            for (int s = 0; s <= segments; s++)
            {
                float a = s / (float)segments * Mathf.PI * 2f;
                float tear = ragged > 0f
                    ? Mathf.Max(0f, Mathf.Sin(a * 7f + seed) * 0.5f + Mathf.Sin(a * 13f + seed * 2.3f) * 0.3f + Mathf.Sin(a * 29f + seed * 0.7f) * 0.2f) * ragged
                    : 0f;
                for (int r = 0; r < rings; r++)
                {
                    float y = profile[r].y + (r == 0 ? tear : 0f);
                    vertices.Add(new Vector3(Mathf.Cos(a) * profile[r].x, y, Mathf.Sin(a) * profile[r].x));
                }
            }
            // L'intérieur (robe vue d'en dessous) a ses PROPRES sommets : s'il partageait ceux de l'extérieur,
            // RecalculateNormals ferait la moyenne de deux normales opposées (≈ 0), l'éclairage donnerait des pixels
            // NaN, et le bloom en faisait une énorme tache blanche à l'écran (la « lumière » de la Pianiste).
            int inner = vertices.Count;
            vertices.AddRange(vertices.ToArray());
            for (int s = 0; s < segments; s++)
            for (int r = 0; r < rings - 1; r++)
            {
                int i0 = s * rings + r, i1 = i0 + 1, i2 = i0 + rings, i3 = i2 + 1;
                triangles.AddRange(new[] { i0, i1, i2, i2, i1, i3 }); // extérieur
                triangles.AddRange(new[] { inner + i0, inner + i2, inner + i1, inner + i2, inner + i3, inner + i1 }); // intérieur
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            EnsureFolder(Root, "Meshes");
            string path = Root + "/Meshes/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.SetVertices(vertices);
                existing.SetTriangles(triangles, 0);
                existing.RecalculateNormals();
                existing.RecalculateBounds();
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static GameObject LatheObject(string name, Transform parent, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            return go;
        }

        static GameObject BuildGameManagerPrefab(GameObject loot, GameObject cart, GameObject spider, GameObject piano, GameObject chef, GameObject butler)
        {
            var root = new GameObject("GameManager");
            root.AddComponent<NetworkObject>();
            var gm = root.AddComponent<GameManager>();
            gm.lootPrefab = loot.GetComponent<NetworkObject>();
            gm.cartPrefab = cart.GetComponent<NetworkObject>();
            gm.spiderPrefab = spider.GetComponent<NetworkObject>();
            gm.pianistPrefab = piano.GetComponent<NetworkObject>();
            gm.chefPrefab = chef.GetComponent<NetworkObject>();
            gm.butlerPrefab = butler.GetComponent<NetworkObject>();
            return SavePrefab(root, "GameManager");
        }

        // ======================================================================
        // Hôtel
        // ======================================================================

        static void BuildHotel(Transform ceilings)
        {
            var hotel = new GameObject("Hotel - Level 1").transform;
            var walls = Group("Murs", hotel);
            var deco = Group("Decoration", hotel);
            var furniture = Group("Meubles", hotel);
            var lights = Group("Lumieres", hotel);
            _wallMat = _wallpaper;
            _wallHeight = H;

            // --- Sols et plafonds ---
            Box("Sol hôtel", hotel, new Vector3(0f, -0.1f, 12.5f), new Vector3(40.4f, 0.2f, 45f), _carpet);
            Box("Parquet salon du piano", hotel, new Vector3(0f, -0.1f, 45.1f), new Vector3(24.4f, 0.2f, 20.2f), _parquet);
            Box("Plafond hôtel", ceilings, new Vector3(0f, H + 0.1f, 12.5f), new Vector3(40.4f, 0.2f, 45f), _ceiling);
            Box("Plafond salon du piano", ceilings, new Vector3(0f, H + 0.1f, 45.1f), new Vector3(24.4f, 0.2f, 20.2f), _ceiling);
            Checker(deco, -10f, 10f, -10f, 5f, 2f, _marble, _marbleDark);                 // hall en marbre
            Box("Parquet bar", deco, new Vector3(-15f, 0.01f, -6.25f), new Vector3(10f, 0.02f, 7.5f), _parquet, false);
            Box("Parquet bibliothèque", deco, new Vector3(15f, 0.01f, -6.25f), new Vector3(10f, 0.02f, 7.5f), _parquet, false);
            Checker(deco, 10f, 20f, -2.5f, 5f, 1f, _linen, _steel);                        // lingerie carrelée
            Checker(deco, 1.5f, 9f, 5f, 15f, 1f, _linen, _marbleDark);                     // cuisine carrelée

            // --- Murs ---
            WallX(walls, -10f, -20f, 20f, new Vector2(0f, WideDoor));                      // façade
            WallZ(walls, -10f, -10f, 5f, new Vector2(-6.25f, Door), new Vector2(1.25f, Door));
            WallZ(walls, 10f, -10f, 5f, new Vector2(-6.25f, Door), new Vector2(1.25f, Door));
            WallZ(walls, -20f, -10f, 5f);
            WallZ(walls, 20f, -10f, 5f);
            WallX(walls, -2.5f, -20f, -10f);
            WallX(walls, -2.5f, 10f, 20f);
            WallX(walls, 5f, -20f, 20f, new Vector2(0f, WideDoor));

            var roomDoors = new[] { new Vector2(10f, Door), new Vector2(20f, Door), new Vector2(30f, Door) };
            WallZ(walls, -1.5f, 5f, 35f, roomDoors);
            WallZ(walls, 1.5f, 5f, 35f, roomDoors);
            WallZ(walls, -9f, 5f, 35f);
            WallZ(walls, 9f, 5f, 35f);
            WallX(walls, 15f, -9f, -1.5f);
            WallX(walls, 25f, -9f, -1.5f);
            WallX(walls, 15f, 1.5f, 9f);
            WallX(walls, 25f, 1.5f, 9f);

            WallX(walls, 35f, -12f, 12f, new Vector2(0f, WideDoor)); // seule entrée du salon : depuis le couloir
            WallZ(walls, -12f, 35f, 55f);
            WallZ(walls, 12f, 35f, 55f);
            WallX(walls, 55f, -12f, 12f);

            BuildHotelDoor(hotel, new Vector3(0f, 0f, -10f));
            BuildHall(deco, furniture, lights);
            BuildWings(deco, furniture, lights);
            BuildCorridorAndRooms(deco, furniture, lights);
            BuildPianoRoom(deco, furniture, lights);
        }

        internal static void BuildHotelDoor(Transform parent, Vector3 position)
        {
            // Porte double : fermée au spawn, ouverte pendant la fouille.
            var door = new GameObject("Porte de l'hôtel");
            door.transform.SetParent(parent, false);
            door.transform.localPosition = position;
            var box = door.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, H / 2f, 0f);
            box.size = new Vector3(WideDoor, H, 0.3f);
            door.AddComponent<HotelDoor>();
            var t = door.transform;
            foreach (var s in new[] { -1f, 1f })
            {
                Box("Battant", t, new Vector3(s * 0.75f, 1.45f, 0f), new Vector3(1.46f, 2.9f, 0.12f), _wood, false);
                Box("Panneau haut", t, new Vector3(s * 0.75f, 2.1f, 0f), new Vector3(1f, 1f, 0.16f), _wainscot, false);
                Box("Panneau bas", t, new Vector3(s * 0.75f, 0.75f, 0f), new Vector3(1f, 1f, 0.16f), _wainscot, false);
                Box("Poignée", t, new Vector3(s * 0.12f, 1.3f, 0f), new Vector3(0.06f, 0.5f, 0.2f), _gold, false);
            }
            Box("Imposte", t, new Vector3(0f, 3.05f, 0f), new Vector3(WideDoor, 0.3f, 0.14f), _gold, false);
        }

        static void BuildHall(Transform deco, Transform furniture, Transform lights)
        {
            // Réception.
            Box("Comptoir de réception", furniture, new Vector3(0f, 0.55f, -1f), new Vector3(4.4f, 1.1f, 0.8f), _wood);
            Box("Plateau en marbre", deco, new Vector3(0f, 1.13f, -1f), new Vector3(4.6f, 0.06f, 1f), _marble, false);
            Box("Liseré doré", deco, new Vector3(0f, 0.9f, -1.42f), new Vector3(4.3f, 0.08f, 0.04f), _gold, false);
            Container(furniture, ContainerKind.Valise, new Vector3(-3.4f, 0f, -1f), 0f);
            Box("Sonnette", deco, new Vector3(1.4f, 1.2f, -1.1f), new Vector3(0.14f, 0.08f, 0.14f), _gold, false, null, PrimitiveType.Sphere);
            // Un fond derrière les lettres : sinon, depuis l'entrée, « CHAMBRES » se lit au travers.
            Box("Enseigne de la réception", deco, new Vector3(0f, 2.46f, -0.95f), new Vector3(2.6f, 0.62f, 0.05f), _wood, false);
            Label3D(deco, "RÉCEPTION", new Vector3(0f, 2.46f, -1f), 180f, 0.03f, new Color(1f, 0.8f, 0.35f));
            // Meuble à clés posé au sol derrière la réception (casiers en façade, côté comptoir).
            Box("Meuble à clés", furniture, new Vector3(0f, 1.1f, 0.5f), new Vector3(3f, 2.2f, 0.45f), _wood);
            Box("Corniche du meuble", deco, new Vector3(0f, 2.25f, 0.5f), new Vector3(3.2f, 0.1f, 0.55f), _molding, false);
            Box("Panneau des casiers", deco, new Vector3(0f, 1.6f, 0.265f), new Vector3(2.8f, 1.2f, 0.02f), _wainscot, false);
            for (int row = 0; row < 3; row++)
            for (int i = 0; i < 8; i++)
                Box("Clé", deco, new Vector3(-1.2f + i * 0.34f, 1.25f + row * 0.35f, 0.24f), new Vector3(0.06f, 0.12f, 0.03f), _gold, false);

            // Salon d'attente du hall.
            foreach (var x in new[] { -7f, 7f })
            {
                Sofa(furniture, new Vector3(x, 0f, -7.2f), 0f);
                Box("Table basse", furniture, new Vector3(x, 0.2f, -5.6f), new Vector3(1.2f, 0.4f, 0.6f), _wood);
            }
            Rug(deco, new Vector3(0f, 0f, -5f), new Vector2(6f, 3.6f), _redCarpet);
            foreach (var x in new[] { -5f, 5f })
            foreach (var z in new[] { -4f, 2f })
                Column(furniture, new Vector3(x, 0f, z), 0.5f, H);
            foreach (var x in new[] { -9.3f, 9.3f })
            foreach (var z in new[] { -9.3f, 4.3f })
                Plant(furniture, new Vector3(x, 0f, z), 1.1f);

            Painting(deco, new Vector3(-9.87f, 1.9f, -2.5f), 90f, 1.4f, 1f);
            Painting(deco, new Vector3(9.87f, 1.9f, -2.5f), -90f, 1.4f, 1f);
            Painting(deco, new Vector3(-6f, 1.9f, 4.87f), 180f, 1.2f, 0.9f);
            Painting(deco, new Vector3(6f, 1.9f, 4.87f), 180f, 1.2f, 0.9f);

            // Panneaux au-dessus des portes.
            var signColor = new Color(1f, 0.82f, 0.4f);
            Label3D(deco, "BAR", new Vector3(-9.86f, 2.65f, -6.25f), 90f, 0.025f, signColor);
            Label3D(deco, "BUREAU", new Vector3(-9.86f, 2.65f, 1.25f), 90f, 0.025f, signColor);
            Label3D(deco, "BIBLIOTHÈQUE", new Vector3(9.86f, 2.65f, -6.25f), -90f, 0.022f, signColor);
            Label3D(deco, "LINGERIE", new Vector3(9.86f, 2.65f, 1.25f), -90f, 0.025f, signColor);
            Label3D(deco, "CHAMBRES", new Vector3(0f, 2.75f, 4.86f), 180f, 0.03f, signColor);

            Lustre(lights, new Vector3(0f, H - 0.55f, -3f), 2.5f, 11f);
            Lamp("Lampe hall", lights, new Vector3(-6f, H - 0.15f, -7f), 1.6f, 8f, false);
            Lamp("Lampe hall", lights, new Vector3(6f, H - 0.15f, -7f), 1.6f, 8f, false);
            Lamp("Lampe hall", lights, new Vector3(0f, H - 0.15f, 3f), 1.6f, 8f, true);
            DressHall(deco, furniture, lights);
        }

        static void BuildWings(Transform deco, Transform furniture, Transform lights)
        {
            // --- Bar (ouest, côté façade) ---
            Box("Comptoir du bar", furniture, new Vector3(-17.8f, 0.55f, -6.25f), new Vector3(0.9f, 1.1f, 5.5f), _wood);
            Box("Plateau du bar", deco, new Vector3(-17.8f, 1.13f, -6.25f), new Vector3(1.1f, 0.06f, 5.7f), _marble, false);
            Box("Fond d'étagères", deco, new Vector3(-19.85f, 1.9f, -6.25f), new Vector3(0.1f, 1.6f, 6.2f), _wainscot, false);
            foreach (var y in new[] { 1.4f, 1.9f, 2.4f })
            {
                Box("Étagère", deco, new Vector3(-19.75f, y, -6.25f), new Vector3(0.3f, 0.05f, 6f), _wood, false);
                for (float z = -9f; z <= -3.5f; z += 0.35f)
                    Box("Bouteille", deco, new Vector3(-19.72f, y + 0.17f, z), new Vector3(0.09f, 0.14f, 0.09f), Pick(_bottles), false, null, PrimitiveType.Cylinder);
            }
            foreach (var z in new[] { -8.5f, -7f, -5.5f, -4f })
                BarStool(furniture, new Vector3(-16.9f, 0f, z));
            RoundTable(furniture, new Vector3(-13f, 0f, -8.2f));
            RoundTable(furniture, new Vector3(-13f, 0f, -4.4f));
            Painting(deco, new Vector3(-14.5f, 1.9f, -2.63f), 180f, 1.2f, 0.9f);
            Wardrobe(furniture, "le placard de la réserve", new Vector3(-11.4f, 0f, -9.5f), 0f);
            Container(furniture, ContainerKind.Malle, new Vector3(-13.5f, 0f, -2.95f), 180f);
            Lamp("Lampe bar", lights, new Vector3(-15f, H - 0.15f, -6.25f), 1.8f, 9f, false);
            DressBar(deco);
            RoomFill(lights, new Vector3(-15f, 0f, -6.25f), 8f);

            // --- Bureau du directeur (ouest, côté chambres) ---
            Rug(deco, new Vector3(-15f, 0f, 1.25f), new Vector2(6f, 4f), _palette[1]);
            Box("Bureau", furniture, new Vector3(-15.5f, 0.4f, 1.4f), new Vector3(2.2f, 0.8f, 1f), _wood);
            Box("Sous-main", deco, new Vector3(-15.5f, 0.81f, 1.4f), new Vector3(1.6f, 0.02f, 0.6f), _palette[1], false);
            Armchair(furniture, new Vector3(-15.5f, 0f, 2.6f), 180f);
            Bookshelf(furniture, new Vector3(-15f, 0f, 4.65f), 4f, 180f);
            Box("Pied du globe", furniture, new Vector3(-11.6f, 0.45f, 3.6f), new Vector3(0.12f, 0.45f, 0.12f), _wood, true, null, PrimitiveType.Cylinder);
            Box("Globe", deco, new Vector3(-11.6f, 1.15f, 3.6f), Vector3.one * 0.45f, _globe, false, null, PrimitiveType.Sphere);
            Wardrobe(furniture, "le placard du bureau", new Vector3(-19.6f, 0f, 0f), 90f);
            Container(furniture, ContainerKind.CoffreFort, new Vector3(-19.6f, 0f, 3.8f), 90f);
            Painting(deco, new Vector3(-19.87f, 1.9f, 3f), 90f, 1f, 0.8f);
            Lamp("Lampe bureau", lights, new Vector3(-15f, H - 0.15f, 1.25f), 1.6f, 8f, true);
            DressOffice(deco, lights);
            RoomFill(lights, new Vector3(-15f, 0f, 1.25f), 8f);

            // --- Bibliothèque (est, côté façade) ---
            Bookshelf(furniture, new Vector3(19.65f, 0f, -6.25f), 6f, -90f);
            Bookshelf(furniture, new Vector3(16f, 0f, -9.65f), 6f, 0f);
            Box("Table de lecture", furniture, new Vector3(15f, 0.4f, -5.5f), new Vector3(2f, 0.8f, 1.1f), _wood);
            Armchair(furniture, new Vector3(15f, 0f, -3.5f), 180f);
            Armchair(furniture, new Vector3(17.3f, 0f, -5.5f), -90f);
            Rug(deco, new Vector3(15f, 0f, -5.5f), new Vector2(4.5f, 3.2f), _palette[2]);
            Wardrobe(furniture, "l'armoire à livres", new Vector3(11.4f, 0f, -9.6f), 0f);
            Container(furniture, ContainerKind.Coffre, new Vector3(13.6f, 0f, -8.7f), 0f);
            Lamp("Lampe bibliothèque", lights, new Vector3(15f, H - 0.15f, -6.25f), 1.8f, 9f, false);
            DressLibrary(deco, furniture, lights);
            RoomFill(lights, new Vector3(15f, 0f, -6.25f), 8f);

            // --- Lingerie (est, côté chambres) ---
            Box("Étagères à linge", furniture, new Vector3(19.65f, 1.1f, 1.5f), new Vector3(0.5f, 2.2f, 5f), _wood);
            foreach (var y in new[] { 0.55f, 1.25f, 1.95f })
                for (float z = -0.6f; z <= 3.6f; z += 0.6f)
                    Box("Serviettes", deco, new Vector3(19.35f, y, z), new Vector3(0.35f, 0.25f, 0.45f), _rng.Next(3) == 0 ? _palette[2] : _linen, false);
            for (int i = 0; i < 3; i++)
            {
                var pos = new Vector3(12.2f + i * 1.1f, 0.45f, 4.5f);
                Box("Machine à laver", furniture, pos, new Vector3(0.9f, 0.9f, 0.75f), _linen);
                Box("Hublot", deco, pos + new Vector3(0f, 0.05f, -0.38f), new Vector3(0.5f, 0.02f, 0.5f), _window, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            }
            Box("Chariot à linge", furniture, new Vector3(14f, 0.35f, 0.5f), new Vector3(1f, 0.7f, 0.6f), _linen);
            Wardrobe(furniture, "le placard à linge", new Vector3(16f, 0f, -2.1f), 0f);
            Container(furniture, ContainerKind.Valise, new Vector3(17.5f, 0f, 3.9f), 180f);
            Lamp("Lampe lingerie", lights, new Vector3(15f, H - 0.15f, 1.25f), 1.6f, 8f, true);
            DressLaundry(deco, furniture);
            RoomFill(lights, new Vector3(15f, 0f, 1.25f), 8f);
        }

        static void BuildCorridorAndRooms(Transform deco, Transform furniture, Transform lights)
        {
            // --- Couloir : tapis, tableaux, numéros des chambres ---
            Box("Tapis du couloir", deco, new Vector3(0f, 0.012f, 20f), new Vector3(2.2f, 0.02f, 30f), _redCarpet, false);
            foreach (var x in new[] { -1.12f, 1.12f })
                Box("Bordure dorée", deco, new Vector3(x, 0.014f, 20f), new Vector3(0.08f, 0.02f, 30f), _gold, false);
            foreach (var z in new[] { 7f, 15f, 25f, 33f })
            {
                Painting(deco, new Vector3(-1.37f, 1.9f, z), 90f, 1f, 0.75f);
                Painting(deco, new Vector3(1.37f, 1.9f, z), -90f, 1f, 0.75f);
            }
            string[] left = { "101", "102", "103" };
            string[] right = { "CUISINE", "104", "105" };
            for (int i = 0; i < 3; i++)
            {
                float z = 10f + i * 10f + 1.15f;
                Box("Plaque", deco, new Vector3(-1.39f, 2.25f, z), new Vector3(0.02f, 0.22f, 0.5f), _gold, false);
                Label3D(deco, left[i], new Vector3(-1.37f, 2.25f, z), 90f, 0.016f, Color.black);
                Box("Plaque", deco, new Vector3(1.39f, 2.25f, z), new Vector3(0.02f, 0.22f, right[i].Length > 3 ? 0.75f : 0.5f), _gold, false);
                Label3D(deco, right[i], new Vector3(1.37f, 2.25f, z), -90f, 0.014f, Color.black);
            }
            Label3D(deco, "SALON DU PIANO", new Vector3(0f, 2.75f, 34.86f), 180f, 0.025f, new Color(1f, 0.82f, 0.4f));

            // Portes des chambres (et de la cuisine) : à ouvrir avec E.
            string[] leftNames = { "la chambre 101", "la chambre 102", "la chambre 103" };
            string[] rightNames = { "la cuisine", "la chambre 104", "la chambre 105" };
            for (int i = 0; i < 3; i++)
            {
                float z = 10f + i * 10f;
                RoomDoor(-1.5f, z, -1f, leftNames[i]);
                RoomDoor(1.5f, z, 1f, rightNames[i]);
            }
            for (float z = 7f; z <= 33f; z += 4f)
                Lamp("Lampe couloir", lights, new Vector3(0f, H - 0.15f, z), 2.2f, 7f, z == 19f);
            DressCorridor(deco, lights);

            // --- Chambres ---
            Bedroom(deco, furniture, lights, -1f, 5f, 0);
            Bedroom(deco, furniture, lights, -1f, 15f, 1);
            Bedroom(deco, furniture, lights, -1f, 25f, 2);
            Bedroom(deco, furniture, lights, 1f, 15f, 3);
            Bedroom(deco, furniture, lights, 1f, 25f, 4);

            // --- Cuisine ---
            Box("Plan de travail", furniture, new Vector3(8.4f, 0.475f, 10f), new Vector3(1f, 0.95f, 9f), _wood);
            Box("Dessus inox", deco, new Vector3(8.4f, 0.975f, 10f), new Vector3(1.1f, 0.05f, 9.1f), _steel, false);
            foreach (var z in new[] { 7.3f, 7.9f, 8.5f })
                Box("Feu", deco, new Vector3(8.4f, 1.01f, z), new Vector3(0.28f, 0.01f, 0.28f), _black, false, null, PrimitiveType.Cylinder);
            Box("Évier", deco, new Vector3(8.4f, 1.0f, 12.8f), new Vector3(0.6f, 0.02f, 0.8f), _marbleDark, false);
            Box("Îlot", furniture, new Vector3(5f, 0.475f, 10f), new Vector3(1.2f, 0.95f, 3f), _wood);
            Box("Dessus de l'îlot", deco, new Vector3(5f, 0.975f, 10f), new Vector3(1.3f, 0.05f, 3.1f), _steel, false);
            foreach (var z in new[] { 9.1f, 10.9f })
                Box("Casserole", deco, new Vector3(5f, 1.1f, z), new Vector3(0.35f, 0.1f, 0.35f), _steel, false, null, PrimitiveType.Cylinder);
            Fridge(furniture, new Vector3(3f, 0f, 14.5f), 180f);
            Wardrobe(furniture, "le garde-manger", new Vector3(3.2f, 0f, 5.4f), 0f);
            Container(furniture, ContainerKind.Coffre, new Vector3(6.6f, 0f, 14.4f), 180f);
            Lamp("Lampe cuisine", lights, new Vector3(5.25f, H - 0.15f, 10f), 1.8f, 8f, true);
            DressKitchen(deco);
            RoomFill(lights, new Vector3(5.25f, 0f, 10f), 8f);
        }

        /// <summary>Une chambre : lit, table de nuit, armoire (cachette), fenêtre, rideaux, tableau, tapis.</summary>
        static void Bedroom(Transform deco, Transform furniture, Transform lights, float side, float z0, int index)
        {
            float bedX = side * 7f;
            float bedZ = z0 + 1.27f; // tête de lit collée au mur (demi-mur 0,1 + tête de lit + demi-lit)
            var blanket = _palette[index % _palette.Length];

            Box("Cadre du lit", furniture, new Vector3(bedX, 0.225f, bedZ), new Vector3(1.8f, 0.45f, 2.2f), _wood);
            Box("Matelas", deco, new Vector3(bedX, 0.55f, bedZ), new Vector3(1.7f, 0.2f, 2.05f), _linen, false);
            Box("Couverture", deco, new Vector3(bedX, 0.63f, bedZ + 0.35f), new Vector3(1.76f, 0.08f, 1.35f), blanket, false);
            foreach (var dx in new[] { -0.42f, 0.42f })
                Box("Oreiller", deco, new Vector3(bedX + dx, 0.72f, bedZ - 0.75f), new Vector3(0.65f, 0.15f, 0.35f), _linen, false);
            Box("Tête de lit", deco, new Vector3(bedX, 0.7f, bedZ - 1.12f), new Vector3(1.9f, 1.4f, 0.1f), _wood, false);
            Box("Table de nuit", furniture, new Vector3(bedX + side * 1.3f, 0.3f, bedZ - 0.8f), new Vector3(0.5f, 0.6f, 0.5f), _wood);
            Rug(deco, new Vector3(bedX, 0f, bedZ + 1.9f), new Vector2(2.4f, 1.4f), blanket);
            var kinds = new[] { ContainerKind.Coffre, ContainerKind.Valise, ContainerKind.Malle, ContainerKind.Coffre, ContainerKind.Valise };
            Container(furniture, kinds[index], new Vector3(bedX, 0f, bedZ + 1.75f), 0f);

            // Armoire = cachette, contre le mur du fond.
            float wardrobeX = index == 2 ? -7.6f : (index == 4 ? 7.6f : side * 4f);
            Wardrobe(furniture, "l'armoire", new Vector3(wardrobeX, 0f, z0 + 9.6f), 180f);

            // Fenêtre avec rideaux sur le mur extérieur.
            float wallX = side * 9f;
            Window(deco, new Vector3(wallX, 1.75f, z0 + 5f), side > 0 ? -90f : 90f, 1.6f, 1.5f, true);
            Painting(deco, new Vector3(side * 4.5f, 1.9f, z0 + 0.13f), 0f, 1f, 0.75f);

            Lamp("Lampe chambre", lights, new Vector3(side * 5.25f, H - 0.15f, z0 + 5f), 1.6f, 8f, index == 3);
            RoomFill(lights, new Vector3(side * 5.25f, 0f, z0 + 5f), 8f);
            // La lampe de chevet (modèle du pack) éclaire vraiment : un petit halo chaud près du lit.
            PackTableLamp(lights, new Vector3(bedX + side * 1.3f, 0.6f, bedZ - 0.8f), side > 0 ? -90f : 90f, index, 1 + index % 3, 0.9f, 4f);
            DressBedroom(deco, furniture, side, z0, index, bedX, bedZ);
        }

        static void BuildPianoRoom(Transform deco, Transform furniture, Transform lights)
        {
            // Rideaux de velours derrière le piano.
            for (int i = 0; i < 20; i++)
            {
                float x = -7f + i * 0.7f;
                Box("Rideau", deco, new Vector3(x, H / 2f, 54.82f - (i % 2) * 0.06f), new Vector3(0.62f, H, 0.12f), _velvet, false);
            }

            // Piano à queue.
            ColliderBox("Piano (collision)", furniture, new Vector3(0f, 0.55f, 50.5f), new Vector3(2.2f, 1.1f, 1.6f));
            Box("Caisse du piano", deco, new Vector3(0f, 0.92f, 50.5f), new Vector3(2.2f, 0.35f, 1.6f), _black, false);
            Box("Couvercle", deco, new Vector3(0f, 1.5f, 50.95f), new Vector3(2.1f, 0.03f, 1.4f), _black, false, new Vector3(-35f, 0f, 0f));
            foreach (var p in new[] { new Vector3(-0.9f, 0.38f, 49.9f), new Vector3(0.9f, 0.38f, 49.9f), new Vector3(0f, 0.38f, 51.1f) })
                Box("Pied", deco, p, new Vector3(0.12f, 0.38f, 0.12f), _black, false, null, PrimitiveType.Cylinder);
            Box("Clavier", deco, new Vector3(0f, 0.95f, 49.62f), new Vector3(2f, 0.06f, 0.25f), _linen, false);
            for (int i = 0; i < 14; i++)
                Box("Touche noire", deco, new Vector3(-0.9f + i * 0.14f, 0.99f, 49.58f), new Vector3(0.05f, 0.03f, 0.13f), _black, false);
            Box("Banc du piano", deco, new Vector3(0f, 0.25f, 48.9f), new Vector3(1.2f, 0.5f, 0.4f), _black, false); // le monstre s'y assoit
            foreach (var x in new[] { -0.85f, 0.85f })
            {
                Box("Chandelier", deco, new Vector3(x, 1.25f, 50.95f), new Vector3(0.08f, 0.15f, 0.08f), _gold, false, null, PrimitiveType.Cylinder);
                Box("Bougie", deco, new Vector3(x, 1.48f, 50.95f), new Vector3(0.05f, 0.08f, 0.05f), _bulb, false, null, PrimitiveType.Cylinder);
                Candle(lights, new Vector3(x, 1.6f, 50.95f));
            }

            // Tables de gala, colonnes, tableaux, fenêtres.
            Rug(deco, new Vector3(0f, 0f, 44.5f), new Vector2(18f, 10f), _redCarpet);
            Container(furniture, ContainerKind.Coffre, new Vector3(-11.62f, 0f, 44f), 90f, true);
            Container(furniture, ContainerKind.Coffre, new Vector3(11.62f, 0f, 44f), -90f, true);
            foreach (var x in new[] { -7f, 7f })
            foreach (var z in new[] { 42f, 49f })
            {
                RoundTable(furniture, new Vector3(x, 0f, z));
                for (int c = 0; c < 4; c++)
                {
                    float a = c * 90f + 45f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    Chair(furniture, new Vector3(x, 0f, z) + dir * 1.15f, a + 180f);
                }
            }
            foreach (var x in new[] { -9f, 9f })
            foreach (var z in new[] { 38f, 52f })
                Column(furniture, new Vector3(x, 0f, z), 0.6f, H);
            Painting(deco, new Vector3(-11.87f, 1.9f, 45f), 90f, 2f, 1.3f);
            Painting(deco, new Vector3(11.87f, 1.9f, 45f), -90f, 2f, 1.3f);
            foreach (var z in new[] { 40f, 50f })
            {
                Window(deco, new Vector3(-12f, 1.8f, z), 90f, 1.6f, 1.8f, true);
                Window(deco, new Vector3(12f, 1.8f, z), -90f, 1.6f, 1.8f, true);
            }

            foreach (var x in new[] { -6f, 6f })
            foreach (var z in new[] { 40f, 50f })
                Lustre(lights, new Vector3(x, H - 0.55f, z), 2f, 10f);

            // « Projecteur de scène » sur le piano : depuis la porte, on voit la Pianiste assise dans son rond de lumière.
            var stage = new GameObject("Projecteur du piano").AddComponent<Light>();
            stage.transform.SetParent(lights, false);
            stage.transform.localPosition = new Vector3(0f, H - 0.1f, 46.5f);
            stage.transform.localRotation = Quaternion.LookRotation(new Vector3(0f, 1.1f, 49.2f) - stage.transform.localPosition);
            stage.type = LightType.Spot;
            stage.spotAngle = 48f;
            stage.innerSpotAngle = 20f;
            stage.range = 7f;
            stage.intensity = 14f; // la lumière s'atténue vite : il en faut beaucoup pour un vrai rond de scène à 3,5 m
            stage.color = new Color(1f, 0.82f, 0.62f);
            stage.shadows = LightShadows.None;
        }

        // ======================================================================
        // Entrée (spawn) : parvis coloré et décoré devant la porte de l'hôtel
        // ======================================================================

        static void BuildEntrance()
        {
            var spawn = new GameObject("Entrée (spawn)").transform;
            Box("Sol du parvis", spawn, new Vector3(0f, -0.1f, -17f), new Vector3(24.4f, 0.2f, 14.4f), _stone);
            Checker(spawn, -12f, 12f, -24f, -10f, 2f, _stone, _marble);

            // Haies tout autour (pas de murs : on est dehors).
            // Haies basses surmontées d'une grille en fer forgé : on voit le jardin et la rue derrière.
            Box("Haie du fond (gauche)", spawn, new Vector3(-7.25f, 0.6f, -24.5f), new Vector3(10.5f, 1.2f, 1f), _hedge);
            Box("Haie du fond (droite)", spawn, new Vector3(7.25f, 0.6f, -24.5f), new Vector3(10.5f, 1.2f, 1f), _hedge);
            Box("Haie gauche", spawn, new Vector3(-12.5f, 0.6f, -17f), new Vector3(1f, 1.2f, 14f), _hedge);
            Box("Haie droite", spawn, new Vector3(12.5f, 0.6f, -17f), new Vector3(1f, 1.2f, 14f), _hedge);
            ColliderBox("Grille (collision)", spawn, new Vector3(0f, 1.6f, -24.5f), new Vector3(25f, 3.2f, 1f));
            ColliderBox("Grille gauche (collision)", spawn, new Vector3(-12.5f, 1.6f, -17f), new Vector3(1f, 3.2f, 14f));
            ColliderBox("Grille droite (collision)", spawn, new Vector3(12.5f, 1.6f, -17f), new Vector3(1f, 3.2f, 14f));

            // Parterres de fleurs colorées.
            Box("Parterre", spawn, new Vector3(0f, 0.12f, -23.55f), new Vector3(23f, 0.25f, 0.9f), _soil, false);
            int f = 0;
            for (float x = -11f; x <= 11f; x += 0.55f)
                Box("Fleur", spawn, new Vector3(x, 0.38f, -23.55f + (f % 2) * 0.25f - 0.12f), Vector3.one * 0.32f, _flowers[f++ % _flowers.Length], false, null, PrimitiveType.Sphere);
            foreach (var sx in new[] { -11.55f, 11.55f })
            {
                Box("Parterre", spawn, new Vector3(sx, 0.12f, -17.5f), new Vector3(0.9f, 0.25f, 11f), _soil, false);
                for (float z = -22.6f; z <= -12.4f; z += 0.55f)
                    Box("Fleur", spawn, new Vector3(sx, 0.38f, z), Vector3.one * 0.32f, _flowers[f++ % _flowers.Length], false, null, PrimitiveType.Sphere);
            }

            // Tapis rouge jusqu'à la porte.
            Box("Tapis rouge", spawn, new Vector3(0f, 0.012f, -17.1f), new Vector3(2.6f, 0.02f, 13.6f), _redCarpet, false);
            foreach (var x in new[] { -1.34f, 1.34f })
                Box("Bordure dorée", spawn, new Vector3(x, 0.014f, -17.1f), new Vector3(0.08f, 0.02f, 13.6f), _gold, false);

            // Façade : fronton, enseigne, colonnes, auvent, fenêtres éclairées.
            Box("Fronton", spawn, new Vector3(0f, H + 1.2f, -10.1f), new Vector3(40.4f, 2.4f, 0.4f), _cream, false);
            Box("Corniche", spawn, new Vector3(0f, H, -10.25f), new Vector3(40.6f, 0.18f, 0.7f), _molding, false);
            Box("Corniche haute", spawn, new Vector3(0f, H + 2.45f, -10.25f), new Vector3(40.6f, 0.15f, 0.7f), _molding, false);
            Label3D(spawn, "MINUIT PALACE", new Vector3(0f, H + 1.2f, -10.35f), 180f, 0.07f, new Color(1f, 0.78f, 0.3f));
            foreach (var x in new[] { -5.5f, -8f, -14f, -18f, 5.5f, 8f, 14f, 18f })
            {
                Window(spawn, new Vector3(x, 1.8f, -10f), 180f, 1.4f, 1.8f, false);
                Window(spawn, new Vector3(x, H + 1.2f, -10.2f), 180f, 1f, 1f, false);
            }
            foreach (var x in new[] { -2.1f, 2.1f })
                Column(spawn, new Vector3(x, 0f, -10.45f), 0.5f, H);
            Box("Auvent", spawn, new Vector3(0f, 3.4f, -11.3f), new Vector3(5f, 0.15f, 2.4f), _awning, false);
            Box("Bord de l'auvent", spawn, new Vector3(0f, 3.3f, -12.5f), new Vector3(5.1f, 0.25f, 0.05f), _gold, false);
            foreach (var x in new[] { -2.4f, 2.4f })
                Box("Poteau", spawn, new Vector3(x, 1.65f, -12.4f), new Vector3(0.07f, 1.65f, 0.07f), _gold, false, null, PrimitiveType.Cylinder);
            PointLight(spawn, "Lumière de l'auvent", new Vector3(0f, 3.05f, -11.3f), new Color(1f, 0.78f, 0.5f), 3f, 9f, true);
            foreach (var x in new[] { -3.2f, 3.2f })
            {
                Box("Lanterne murale", spawn, new Vector3(x, 2.4f, -10.25f), new Vector3(0.25f, 0.35f, 0.2f), _bulb, false);
                PointLight(spawn, "Lanterne", new Vector3(x, 2.4f, -10.6f), new Color(1f, 0.75f, 0.45f), 1.2f, 5f, false);
                Plant(spawn, new Vector3(x, 0f, -11.2f), 1.3f);
            }

            // Fontaine, bancs, réverbères.
            var fountain = new Vector3(-7f, 0f, -17f);
            Box("Bassin", spawn, fountain + new Vector3(0f, 0.3f, 0f), new Vector3(3.2f, 0.3f, 3.2f), _marble, true, null, PrimitiveType.Cylinder);
            Box("Eau", spawn, fountain + new Vector3(0f, 0.6f, 0f), new Vector3(2.8f, 0.02f, 2.8f), _water, false, null, PrimitiveType.Cylinder);
            Box("Colonne de la fontaine", spawn, fountain + new Vector3(0f, 1f, 0f), new Vector3(0.35f, 0.5f, 0.35f), _marble, false, null, PrimitiveType.Cylinder);
            Box("Vasque", spawn, fountain + new Vector3(0f, 1.5f, 0f), new Vector3(1.2f, 0.06f, 1.2f), _marble, false, null, PrimitiveType.Cylinder);
            Box("Eau haute", spawn, fountain + new Vector3(0f, 1.57f, 0f), new Vector3(1f, 0.02f, 1f), _water, false, null, PrimitiveType.Cylinder);
            PointLight(spawn, "Lumière de la fontaine", fountain + new Vector3(0f, 1.2f, 0f), new Color(0.4f, 0.6f, 1f), 1.5f, 6f, false);
            Bench(spawn, new Vector3(7f, 0f, -15f), -90f);
            Bench(spawn, new Vector3(7f, 0f, -19.5f), -90f);
            foreach (var x in new[] { -3.6f, 3.6f })
            foreach (var z in new[] { -13.5f, -21f })
                LampPost(spawn, new Vector3(x, 0f, z));

            DepartureConsole(spawn, new Vector3(-5f, 0f, -12.4f), 180f);
            BuildSurroundings(spawn);
        }

        /// <summary>
        /// Console de départ : socle en marbre, pupitre en bois cerclé de laiton, grand levier à pommeau rouge,
        /// voyant (rouge = il manque quelqu'un, vert = prêt), plaque « DÉPART », éclairage dédié.
        /// « facing » = côté où se tient le joueur.
        /// </summary>
        static void DepartureConsole(Transform parent, Vector3 position, float facing, string rule = "tous au spawn + chariot")
        {
            var root = Pivot(parent, "Console de départ", position, facing);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.8f, 0f);
            col.size = new Vector3(1f, 1.6f, 0.7f);
            var lever = root.gameObject.AddComponent<ExtractionLever>();

            // Socle et pupitre.
            Box("Socle", root, new Vector3(0f, 0.08f, 0f), new Vector3(1.1f, 0.16f, 0.8f), _marbleDark, false);
            Box("Liseré du socle", root, new Vector3(0f, 0.17f, 0f), new Vector3(1.12f, 0.03f, 0.82f), _gold, false);
            Box("Pupitre", root, new Vector3(0f, 0.6f, -0.05f), new Vector3(0.85f, 0.85f, 0.55f), _wood, false);
            Box("Panneau", root, new Vector3(0f, 0.6f, 0.23f), new Vector3(0.7f, 0.7f, 0.02f), _wainscot, false);
            foreach (var x in new[] { -0.43f, 0.43f })
                Box("Montant doré", root, new Vector3(x, 0.6f, -0.05f), new Vector3(0.04f, 0.87f, 0.57f), _gold, false);
            Box("Dessus incliné", root, new Vector3(0f, 1.07f, 0.02f), new Vector3(0.9f, 0.06f, 0.6f), _gold, false, new Vector3(-15f, 0f, 0f));

            // Fente et levier (pivot sur le dessus, le levier bascule vers le joueur).
            Box("Fente", root, new Vector3(0f, 1.1f, 0.02f), new Vector3(0.08f, 0.03f, 0.4f), _black, false, new Vector3(-15f, 0f, 0f));
            var handle = Pivot(root, "Levier", new Vector3(0f, 1.1f, -0.1f), 0f);
            handle.localRotation = Quaternion.Euler(-35f, 0f, 0f);
            Box("Tige", handle, new Vector3(0f, 0.3f, 0f), new Vector3(0.045f, 0.3f, 0.045f), _metal, false, null, PrimitiveType.Cylinder);
            Box("Pommeau", handle, new Vector3(0f, 0.62f, 0f), Vector3.one * 0.12f, _lever, false, null, PrimitiveType.Sphere);
            Box("Bague", handle, new Vector3(0f, 0.04f, 0f), new Vector3(0.1f, 0.03f, 0.1f), _gold, false, null, PrimitiveType.Cylinder);
            SetStaticRecursively(handle, false);
            lever.handle = handle;
            lever.pulledEuler = new Vector3(75f, 0f, 0f);

            // Voyant d'état + lumière.
            Box("Support du voyant", root, new Vector3(0.3f, 1.14f, -0.15f), new Vector3(0.12f, 0.04f, 0.12f), _gold, false, null, PrimitiveType.Cylinder);
            var lamp = Box("Voyant", root, new Vector3(0.3f, 1.22f, -0.15f), Vector3.one * 0.13f, _glow, false, null, PrimitiveType.Sphere);
            lamp.isStatic = false;
            lever.statusLamp = lamp.GetComponent<Renderer>();
            var light = PointLight(root, "Lumière du voyant", new Vector3(0.3f, 1.4f, -0.15f), Color.red, 1.5f, 4f, false);
            light.gameObject.isStatic = false;
            lever.statusLight = light;

            // Plaque et panneau « DÉPART » sur pied, éclairés.
            Box("Plaque", root, new Vector3(0f, 0.75f, 0.245f), new Vector3(0.5f, 0.14f, 0.01f), _gold, false);
            Label3D(root, "DÉPART", new Vector3(0f, 0.75f, 0.255f), 0f, 0.012f, new Color(0.15f, 0.08f, 0.02f));
            Box("Pied du panneau", root, new Vector3(-0.7f, 1.05f, -0.2f), new Vector3(0.05f, 1.05f, 0.05f), _gold, false, null, PrimitiveType.Cylinder);
            Box("Panneau", root, new Vector3(-0.7f, 2.2f, -0.2f), new Vector3(1.1f, 0.4f, 0.05f), _wainscot, false);
            Box("Cadre du panneau", root, new Vector3(-0.7f, 2.2f, -0.21f), new Vector3(1.18f, 0.48f, 0.04f), _gold, false);
            Label3D(root, "DÉPART", new Vector3(-0.7f, 2.22f, -0.17f), 0f, 0.03f, new Color(1f, 0.8f, 0.35f));
            Label3D(root, rule, new Vector3(-0.7f, 2.08f, -0.17f), 0f, 0.012f, new Color(0.92f, 0.88f, 0.8f));
            PointLight(root, "Spot de la console", new Vector3(0f, 2.6f, 0.6f), new Color(1f, 0.85f, 0.6f), 2f, 5f, false);

            var audio = root.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            Spatial(audio, 2f, 30f);
            lever.audioSource = audio;
        }

        // ======================================================================
        // Boutique : grande salle de réception, éclairée de partout
        // ======================================================================

        static void BuildShop()
        {
            var shop = new GameObject("Boutique").transform;
            shop.position = ShopOrigin;
            _wallMat = _shopWall;
            _wallHeight = ShopH;

            Box("Sol", shop, new Vector3(0f, -0.1f, 0f), new Vector3(30.4f, 0.2f, 22.4f), _parquet);
            Checker(shop, -15f, 15f, -11f, 11f, 2f, _marble, _marbleDark);
            Box("Plafond", shop, new Vector3(0f, ShopH + 0.1f, 0f), new Vector3(30.4f, 0.2f, 22.4f), _molding);
            WallX(shop, 11f, -15f, 15f);
            WallX(shop, -11f, -15f, 15f);
            WallZ(shop, -15f, -11f, 11f, new Vector2(ServerDoorZ, Door)); // porte de la réserve / salle serveur (fin de la V1)
            WallZ(shop, 15f, -11f, 11f, new Vector2(OfficeDoorZ, Door)); // porte du bureau des archives
            BuildBackOffice(shop);
            BuildServerRoom(shop);

            Box("Tapis rouge", shop, new Vector3(0f, 0.012f, -1f), new Vector3(3f, 0.02f, 19f), _redCarpet, false);
            foreach (var x in new[] { -1.54f, 1.54f })
                Box("Bordure dorée", shop, new Vector3(x, 0.014f, -1f), new Vector3(0.08f, 0.02f, 19f), _gold, false);

            // Comptoir (ouvre le menu d'achat) avec les articles exposés.
            var counter = Box("Comptoir (boutique)", shop, new Vector3(0f, 0.55f, 8f), new Vector3(7f, 1.1f, 1f), _wood);
            counter.AddComponent<ShopTerminal>();
            Box("Plateau en marbre", shop, new Vector3(0f, 1.13f, 8f), new Vector3(7.2f, 0.06f, 1.2f), _marble, false);
            Box("Liseré doré", shop, new Vector3(0f, 0.9f, 7.48f), new Vector3(7f, 0.08f, 0.04f), _gold, false);
            BuildShopDisplays(shop); // objets en 3D sur le comptoir et dans les vitrines
            BuildShopkeepers(shop);  // les deux vendeurs derrière le comptoir
            string[] prices = { "Lampe 40 $", "Piles 15 $", "Talkie 60 $", "Épée 120 $", "Bâton 30 $" };
            for (int i = 0; i < prices.Length; i++)
                Label3D(shop, prices[i], new Vector3(-2.6f + i * 1.3f, 0.75f, 7.45f), 180f, 0.012f, new Color(1f, 0.85f, 0.4f));
            Label3D(shop, "BOUTIQUE", new Vector3(0f, 3.9f, 10.86f), 180f, 0.09f, new Color(1f, 0.78f, 0.3f));

            // Porte de sortie (retour à l'hôtel).
            var exit = Box("Porte de sortie", shop, new Vector3(0f, 1.4f, -10.85f), new Vector3(2.6f, 2.8f, 0.2f), _wood);
            exit.AddComponent<ShopExit>();
            foreach (var s in new[] { -1f, 1f })
            {
                Box("Panneau", shop, new Vector3(s * 0.65f, 1.6f, -10.72f), new Vector3(0.9f, 1.8f, 0.06f), _wainscot, false);
                Box("Poignée", shop, new Vector3(s * 0.12f, 1.3f, -10.7f), new Vector3(0.05f, 0.4f, 0.08f), _gold, false);
            }
            Label3D(shop, "SORTIE", new Vector3(0f, 3.25f, -10.85f), 0f, 0.04f, new Color(1f, 0.78f, 0.3f));

            // Salle de réception : tables nappées, colonnes, bannières, plantes.
            foreach (var x in new[] { -7f, 7f })
            foreach (var z in new[] { -5f, 1.5f })
            {
                RoundTable(shop, new Vector3(x, 0f, z));
                for (int c = 0; c < 4; c++)
                {
                    float a = c * 90f;
                    var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                    Chair(shop, new Vector3(x, 0f, z) + dir * 1.15f, a + 180f);
                }
            }
            foreach (var x in new[] { -11f, 11f })
            foreach (var z in new[] { -7f, 0f, 7f })
                Column(shop, new Vector3(x, 0f, z), 0.6f, ShopH);
            foreach (var z in new[] { -6f, 0f, 6f })
            {
                Box("Bannière", shop, new Vector3(-14.86f, 2.8f, z), new Vector3(0.05f, 3f, 1.2f), _velvet, false);
                Box("Bannière", shop, new Vector3(14.86f, 2.8f, z), new Vector3(0.05f, 3f, 1.2f), _velvet, false);
            }
            foreach (var x in new[] { -14f, 14f })
            foreach (var z in new[] { -10f, 10f })
                Plant(shop, new Vector3(x, 0f, z), 1.4f);

            // Éclairée de partout : lustres en grille.
            foreach (var x in new[] { -10f, 0f, 10f })
            foreach (var z in new[] { -6f, 0f, 6f })
                Lustre(shop, new Vector3(x, ShopH - 0.7f, z), 3f, 14f);

            _wallMat = _wallpaper;
            _wallHeight = H;
        }

        // ======================================================================
        // Points du niveau (LevelLayout)
        // ======================================================================

        static LevelLayout BuildLayout(Transform ceilings)
        {
            var go = new GameObject("LevelLayout");
            var layout = go.AddComponent<LevelLayout>();
            layout.hasSpider = true;
            var t = go.transform;

            layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f,
                new(-1.5f, 0f, -20f), new(1.5f, 0f, -20f), new(-1.5f, 0f, -18f), new(1.5f, 0f, -18f));
            layout.shopSpawnPoints = Points(Group("Spawn boutique", t), 0f,
                ShopOrigin + new Vector3(-1.5f, 0f, -7f), ShopOrigin + new Vector3(1.5f, 0f, -7f),
                ShopOrigin + new Vector3(-1.5f, 0f, -5f), ShopOrigin + new Vector3(1.5f, 0f, -5f));
            layout.cartSpawn = Point(t, "Chariot", new Vector3(5f, 0f, -17f), 0f);

            layout.lootPoints = Points(Group("Butin", t), 0f,
                // Hall
                new(-8f, 0f, -8.6f), new(8f, 0f, -8.6f), new(-1.5f, 1.17f, -1f), new(8.5f, 0f, 3f), new(-8.5f, 0f, 3f),
                // Bar, bureau, bibliothèque, lingerie
                new(-17.8f, 1.17f, -8f), new(-13f, 0.82f, -8.2f), new(-11f, 0f, -3.2f),
                new(-15.5f, 0.82f, 1.2f), new(-11.5f, 0f, -1.8f), new(-18.5f, 0f, 4f),
                new(15f, 0.82f, -5.5f), new(11.5f, 0f, -3.2f), new(18.8f, 0f, -8.8f),
                new(14f, 0.72f, 0.5f), new(12.2f, 0.9f, 4.5f), new(18.8f, 0f, -1.8f),
                // Couloir
                new(-0.9f, 0f, 17f), new(0.9f, 0f, 32f),
                // Chambres 101, 102, 103
                new(-7f, 0.67f, 6.8f), new(-8.3f, 0f, 13.3f), new(-3f, 0f, 6f),
                new(-7f, 0.67f, 16.8f), new(-8.3f, 0f, 23.3f), new(-3f, 0f, 16f),
                new(-7f, 0.67f, 26.8f), new(-8.3f, 0f, 33f), new(-3f, 0f, 26f),
                // Cuisine
                new(8.4f, 1f, 6f), new(8.4f, 1f, 11.5f), new(5f, 1f, 10f), new(6.5f, 0f, 6f),
                // Chambres 104, 105
                new(7f, 0.67f, 16.8f), new(3f, 0f, 23.3f), new(8.3f, 0f, 16.2f),
                new(7f, 0.67f, 26.8f), new(3f, 0f, 33.3f), new(8.3f, 0f, 26.2f));
            layout.pianoRoomLootPoints = Points(Group("Butin salon du piano", t), 0f,
                new(-7f, 0.82f, 42f), new(7f, 0.82f, 42f), new(-7f, 0.82f, 49f), new(7f, 0.82f, 49f),
                new(-10.5f, 0f, 53.5f), new(10.5f, 0f, 53.5f), new(0.3f, 1.1f, 50.6f));
            layout.mapPiecePoints = Points(Group("Bouts de carte", t), 0f,
                new(-8.3f, 0f, 9.5f), new(-3f, 0f, 23.3f), new(-8.3f, 0f, 31f), new(3f, 0f, 13.6f),
                new(8.3f, 0f, 21f), new(3f, 0f, 27f), new(-18.5f, 0f, -9.3f), new(18.5f, 0f, 4.3f),
                new(-11.5f, 0f, 4.3f), new(12.6f, 0f, -3.2f));
            layout.pianoMapPiecePoint = Point(t, "Bout de carte (piano)", new Vector3(-0.3f, 1.1f, 50.6f), 0f);

            layout.spiderSpawnPoints = Points(Group("Apparition araignée", t), 0f,
                new(0f, 0f, 20f), new(-5f, 0f, 20f), new(5f, 0f, 30f), new(-5f, 0f, 10f), new(0f, 0f, 40f),
                new(-15f, 0f, -0.5f), new(15f, 0f, -6.25f), new(-14f, 0f, -6.25f), new(14f, 0f, 2f));
            layout.patrolPoints = Points(Group("Patrouille", t), 0f,
                new(-6f, 0f, -3f), new(6f, 0f, -3f), new(0f, 0f, 2f),
                new(-14f, 0f, -6.25f), new(-13f, 0f, 0f), new(13f, 0f, -6.25f), new(13f, 0f, 1.25f),
                new(0f, 0f, 8f), new(0f, 0f, 20f), new(0f, 0f, 32f),
                new(-5.25f, 0f, 10f), new(-5.25f, 0f, 20f), new(-5.25f, 0f, 30f),
                new(5.25f, 0f, 10f), new(5.25f, 0f, 20f), new(5.25f, 0f, 30f),
                new(-8f, 0f, 45f), new(8f, 0f, 45f), new(0f, 0f, 40f));
            layout.pianoSeat = Point(t, "Siège du monstre", new Vector3(0f, 0f, 48.6f), 0f);

            layout.rooms = new[]
            {
                Room("Entrée", -12f, 12f, -24f, -10f),
                Room("Hall", -10f, 10f, -10f, 5f),
                Room("Bar", -20f, -10f, -10f, -2.5f),
                Room("Bureau du directeur", -20f, -10f, -2.5f, 5f),
                Room("Bibliothèque", 10f, 20f, -10f, -2.5f),
                Room("Lingerie", 10f, 20f, -2.5f, 5f),
                Room("Couloir", -1.5f, 1.5f, 5f, 35f),
                Room("101", -9f, -1.5f, 5f, 15f),
                Room("102", -9f, -1.5f, 15f, 25f),
                Room("103", -9f, -1.5f, 25f, 35f),
                Room("Cuisine", 1.5f, 9f, 5f, 15f),
                Room("104", 1.5f, 9f, 15f, 25f),
                Room("105", 1.5f, 9f, 25f, 35f),
                Room("Salon du piano", -12f, 12f, 35f, 55f),
            };
            layout.mapBounds = new Bounds(new Vector3(0f, 0f, 15.5f), new Vector3(41f, 10f, 80f));
            layout.hidingSpots = HidingSpots.ToArray();
            layout.containers = Containers.ToArray();
            layout.doors = Doors.ToArray();

            layout.spawnZone = new Bounds(new Vector3(0f, 1.5f, -17f), new Vector3(24f, 3.2f, 14f));
            layout.pianoRoom = new Bounds(new Vector3(0f, 1.6f, 45f), new Vector3(24f, 3.4f, 20f));
            layout.navMeshBounds = new Bounds(new Vector3(0f, 1.6f, 22.6f), new Vector3(42f, 5f, 65.6f));
            // Les portes (qui bougent) ne doivent pas bloquer les chemins des monstres.
            layout.navMeshIgnore = _doorsGroup != null ? new[] { ceilings, _doorsGroup } : new[] { ceilings };
            return layout;
        }

        internal static LevelLayout.RoomInfo Room(string name, float x0, float x1, float z0, float z1) => new()
        {
            name = name,
            bounds = new Bounds(new Vector3((x0 + x1) / 2f, 1.5f, (z0 + z1) / 2f), new Vector3(x1 - x0, 4f, z1 - z0)),
        };

        // ======================================================================
        // Ambiance, réseau, caméra du menu
        // ======================================================================

        static void BuildAmbience()
        {
            RenderSettings.skybox = null;
            // Lumière ambiante en dégradé (ciel / horizon / sol) : hors des lampes, on devine les murs et les meubles.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(0x2A, 0x2F, 0x3A, 0xFF);
            RenderSettings.ambientEquatorColor = new Color32(0x1E, 0x1C, 0x1A, 0xFF);
            RenderSettings.ambientGroundColor = new Color32(0x0E, 0x0C, 0x0A, 0xFF);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.018f, 0.016f, 0.02f); // brume sombre légèrement chaude, pas un noir plat
            RenderSettings.fogDensity = 0.03f; // assez léger pour voir le décor autour du spawn
            // Rendu « cinéma » : URP, post-traitement, réflexions dans chaque pièce.
            GraphicsQuality.Apply();
            GraphicsQuality.CreateVolume();
            GraphicsQuality.AddReflectionProbes(H);
            // Dehors (parvis, jardin, rue, façade) : l'ancien rendu, préféré pour l'entrée.
            GraphicsQuality.CreateEntranceZone(new Bounds(new Vector3(0f, 15f, -55f), new Vector3(150f, 40f, 90f)));
            // Boutique et bureau des archives : clairs, pour bien voir les objets.
            GraphicsQuality.CreateShopZone(new Bounds(ShopOrigin + new Vector3(0f, ShopH / 2f, 0f), new Vector3(30f, ShopH + 1f, 22f)));
            GraphicsQuality.CreateShopZone(new Bounds(ShopOrigin + new Vector3((OfficeX0 + OfficeX1) / 2f, ShopH / 2f, (OfficeZ0 + OfficeZ1) / 2f),
                new Vector3(OfficeX1 - OfficeX0, ShopH + 1f, OfficeZ1 - OfficeZ0)), "Archives");

            // Clair de lune bleuté sur le parvis.
            var moon = new GameObject("Clair de lune");
            moon.transform.rotation = Quaternion.Euler(35f, -30f, 0f);
            var light = moon.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(0.55f, 0.62f, 0.9f);
            light.intensity = 0.3f;
            light.shadows = LightShadows.Soft;
        }

        static void BuildNetworkManager(GameObject playerPrefab, GameObject gmPrefab, GameObject[] networkPrefabs)
        {
            var go = new GameObject("NetworkManager");
            var nm = go.AddComponent<NetworkManager>();
            var transport = go.AddComponent<UnityTransport>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = transport;

            var bootstrap = go.AddComponent<NetworkBootstrap>();
            bootstrap.playerPrefab = playerPrefab;
            bootstrap.gameManagerPrefab = gmPrefab.GetComponent<NetworkObject>();
            bootstrap.networkPrefabs = networkPrefabs;
        }

        static void BuildMenuCamera()
        {
            var go = new GameObject("Camera Menu");
            // Face au décor du menu : la façade de nuit, les monstres aux fenêtres (le menu est à gauche de l'écran).
            go.transform.SetPositionAndRotation(MenuCameraPosition, Quaternion.LookRotation(MenuCameraTarget - MenuCameraPosition));
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = MenuCameraFov;
            // Elle ne voit que le décor du menu : le reste du jeu (et ses centaines de lumières) est derrière la façade.
            cam.farClipPlane = 130f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.01f, 0.01f, 0.03f);
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.GetUniversalAdditionalCameraData().stopNaN = true;
            // Zones d'ambiance locales (entrée, boutique) : sur le calque « Ignore Raycast » pour ne gêner aucun rayon.
            cam.GetUniversalAdditionalCameraData().volumeLayerMask = (1 << 0) | (1 << 2);
            go.AddComponent<AudioListener>();
            var menuCam = go.AddComponent<MenuCamera>();
            menuCam.truckDoor = _menuTruckDoor;
            menuCam.truckInside = _menuTruckInside;
        }

        // ======================================================================
        // Meubles et décor
        // ======================================================================

        /// <summary>Armoire où l'on peut se cacher (E). « facing » = côté des portes.</summary>
        static void Wardrobe(Transform parent, string spotName, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Cachette - " + spotName, position, facing);
            var body = Box("Armoire", root, new Vector3(0f, 1f, 0f), new Vector3(1.6f, 2f, 0.6f), _wood);
            Box("Corniche", root, new Vector3(0f, 2.04f, 0f), new Vector3(1.7f, 0.08f, 0.66f), _molding, false);
            Box("Séparation", root, new Vector3(0f, 1f, 0.31f), new Vector3(0.03f, 1.8f, 0.02f), _wainscot, false);
            for (float y = 0.35f; y <= 1.85f; y += 0.12f)
                Box("Latte", root, new Vector3(0f, y, 0.31f), new Vector3(1.4f, 0.03f, 0.02f), _wainscot, false);
            foreach (var x in new[] { -0.1f, 0.1f })
                Box("Bouton", root, new Vector3(x, 1.05f, 0.33f), Vector3.one * 0.06f, _gold, false, null, PrimitiveType.Sphere);

            var spot = body.AddComponent<HidingSpot>();
            spot.spotName = spotName;
            spot.hidePoint = Marker(root, "Intérieur", new Vector3(0f, 0f, 0f));
            spot.viewPoint = Marker(root, "Vue", new Vector3(0f, 1.5f, 0.36f));
            spot.exitPoint = Marker(root, "Sortie", new Vector3(0f, 0f, 0.95f));
            HidingSpots.Add(spot);
        }

        /// <summary>Grand frigo de la cuisine : cachette dont la porte s'ouvre et se referme sur le joueur.</summary>
        static void Fridge(Transform parent, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Cachette - le frigo", position, facing);
            var body = Box("Frigo", root, new Vector3(0f, 1f, -0.03f), new Vector3(1f, 2f, 0.74f), _steel);
            var door = Pivot(root, "Porte du frigo", new Vector3(-0.5f, 0f, 0.34f), 0f);
            Box("Porte", door, new Vector3(0.5f, 1f, 0.03f), new Vector3(1f, 1.98f, 0.06f), _steel, false);
            Box("Séparation", door, new Vector3(0.5f, 1.3f, 0.065f), new Vector3(0.98f, 0.02f, 0.01f), _black, false);
            Box("Poignée", door, new Vector3(0.88f, 1.15f, 0.09f), new Vector3(0.04f, 0.6f, 0.04f), _black, false);
            SetStaticRecursively(door, false);

            var spot = body.AddComponent<HidingSpot>();
            spot.spotName = "le frigo";
            spot.door = door;
            spot.doorOpenEuler = new Vector3(0f, -100f, 0f);
            spot.hidePoint = Marker(root, "Intérieur", Vector3.zero);
            spot.viewPoint = Marker(root, "Vue", new Vector3(0f, 1.5f, 0.42f));
            spot.exitPoint = Marker(root, "Sortie", new Vector3(0f, 0f, 1.1f));
            HidingSpots.Add(spot);
        }

        static readonly List<HotelRoomDoor> Doors = new();
        static Transform _doorsGroup;

        /// <summary>
        /// Porte de chambre dans le mur du couloir (x = position du mur, z = centre de l'ouverture).
        /// « side » = côté de la chambre (-1 gauche, +1 droite) : la porte s'ouvre vers l'intérieur.
        /// Laisse de la place au-dessus (l'araignée passe par le plafond).
        /// </summary>
        static void RoomDoor(float wallX, float doorZ, float side, string roomName)
        {
            if (_doorsGroup == null) _doorsGroup = new GameObject("Portes des chambres").transform;
            AnyDoor(_doorsGroup, new Vector3(wallX, 0f, doorZ - Door / 2f + 0.02f), 0f, side < 0f ? -95f : 95f, roomName, false);
        }

        /// <summary>
        /// Porte générique : « hinge » = gonds (position locale du parent), le battant part vers +z local
        /// tourné de « yaw » ; « openYaw » = rotation à l'ouverture. « locked » = il faut une clé.
        /// </summary>
        internal static void AnyDoor(Transform parent, Vector3 hinge, float yaw, float openYaw, string roomName, bool locked)
        {
            const float width = Door - 0.04f, height = 2.3f;
            var pivot = Pivot(parent, "Porte - " + roomName, hinge, yaw);
            Box("Battant", pivot, new Vector3(0f, height / 2f, width / 2f), new Vector3(0.07f, height, width), _wood);
            foreach (var y in new[] { 0.65f, 1.65f })
                Box("Panneau mouluré", pivot, new Vector3(0f, y, width / 2f), new Vector3(0.09f, 0.75f, width - 0.4f), _wainscot, false);
            foreach (var s in new[] { -1f, 1f })
            {
                Box("Poignée", pivot, new Vector3(s * 0.07f, 1.05f, width - 0.15f), new Vector3(0.05f, 0.05f, 0.12f), _gold, false);
                Box("Rosace", pivot, new Vector3(s * 0.045f, 1.05f, width - 0.15f), new Vector3(0.02f, 0.12f, 0.06f), _gold, false);
            }
            Box("Plaque de propreté", pivot, new Vector3(0f, 0.12f, width / 2f), new Vector3(0.075f, 0.2f, width - 0.1f), _gold, false);
            SetStaticRecursively(pivot, false);

            var door = pivot.gameObject.AddComponent<HotelRoomDoor>();
            door.roomName = roomName;
            door.locked = locked;
            door.openEuler = new Vector3(0f, openYaw, 0f);
            if (locked)
                foreach (var s in new[] { -1f, 1f })
                    Box("Serrure", pivot, new Vector3(s * 0.06f, 0.92f, width - 0.15f), new Vector3(0.04f, 0.1f, 0.05f), _black, false);
            SetStaticRecursively(pivot, false);
            var audio = pivot.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            Spatial(audio, 1.5f, 15f);
            door.audioSource = audio;
            Doors.Add(door);
        }

        public enum ContainerKind { Coffre, Malle, Valise, CoffreFort }

        /// <summary>
        /// Contenant qu'on ouvre avec E (bouts de carte, butin). Creux à l'intérieur pour qu'on voie ce qu'il contient.
        /// « facing » = côté de l'ouverture.
        /// </summary>
        static void Container(Transform parent, ContainerKind kind, Vector3 position, float facing, bool inPianoRoom = false, bool behindLockedDoor = false)
        {
            string name;
            Vector3 size;
            Material body, trim;
            switch (kind)
            {
                case ContainerKind.Malle: name = "la malle"; size = new Vector3(1.1f, 0.6f, 0.6f); body = _palette[5]; trim = _gold; break;
                case ContainerKind.Valise: name = "la valise"; size = new Vector3(0.75f, 0.28f, 0.48f); body = _palette[_rng.Next(3)]; trim = _gold; break;
                case ContainerKind.CoffreFort: name = "le coffre-fort"; size = new Vector3(0.7f, 0.8f, 0.6f); body = _marbleDark; trim = _steel; break;
                default: name = "le coffre"; size = new Vector3(0.9f, 0.5f, 0.55f); body = _wood; trim = _gold; break;
            }

            var root = Pivot(parent, "Contenant - " + name, position, facing);
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, size.y / 2f + 0.03f, 0f);
            col.size = new Vector3(size.x, size.y + 0.06f, size.z);
            var container = root.gameObject.AddComponent<LootContainer>();
            container.containerName = name;
            container.inPianoRoom = inPianoRoom;
            container.behindLockedDoor = behindLockedDoor;

            const float t = 0.04f;
            float w = size.x, h = size.y, d = size.z;
            // Caisse creuse : fond + 4 côtés (le coffre-fort s'ouvre par l'avant, les autres par le dessus).
            Box("Fond", root, new Vector3(0f, t / 2f, 0f), new Vector3(w, t, d), body, false);
            Box("Côté G", root, new Vector3(-w / 2f + t / 2f, h / 2f, 0f), new Vector3(t, h, d), body, false);
            Box("Côté D", root, new Vector3(w / 2f - t / 2f, h / 2f, 0f), new Vector3(t, h, d), body, false);
            Box("Arrière", root, new Vector3(0f, h / 2f, -d / 2f + t / 2f), new Vector3(w, h, t), body, false);

            Transform lid;
            if (kind == ContainerKind.CoffreFort)
            {
                Box("Dessus", root, new Vector3(0f, h - t / 2f, 0f), new Vector3(w, t, d), body, false);
                lid = Pivot(root, "Porte", new Vector3(-w / 2f, 0f, d / 2f), 0f);
                Box("Battant", lid, new Vector3(w / 2f, h / 2f, -t / 2f), new Vector3(w, h, t), body, false);
                Box("Molette", lid, new Vector3(w / 2f, h * 0.6f, 0.01f), new Vector3(0.16f, 0.02f, 0.16f), trim, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Poignée", lid, new Vector3(w * 0.8f, h * 0.45f, 0.02f), new Vector3(0.04f, 0.18f, 0.04f), trim, false);
                container.lidOpenEuler = new Vector3(0f, -100f, 0f);
            }
            else
            {
                Box("Avant", root, new Vector3(0f, h / 2f, d / 2f - t / 2f), new Vector3(w, h, t), body, false);
                lid = Pivot(root, "Couvercle", new Vector3(0f, h, -d / 2f), 0f);
                Box("Couvercle", lid, new Vector3(0f, 0.03f, d / 2f), new Vector3(w + 0.02f, 0.06f, d + 0.02f), body, false);
                Box("Serrure", lid, new Vector3(0f, -0.02f, d + 0.015f), new Vector3(0.08f, 0.08f, 0.02f), trim, false);
                foreach (var x in new[] { -w * 0.3f, w * 0.3f })
                {
                    Box("Cerclage", root, new Vector3(x, h / 2f, 0f), new Vector3(0.05f, h + 0.005f, d + 0.01f), trim, false);
                    Box("Cerclage", lid, new Vector3(x, 0.03f, d / 2f), new Vector3(0.05f, 0.07f, d + 0.03f), trim, false);
                }
                container.lidOpenEuler = new Vector3(-105f, 0f, 0f);
            }
            SetStaticRecursively(lid, false); // le couvercle bouge
            container.lid = lid;
            container.itemPoint = Marker(root, "Objet caché", new Vector3(0f, t, 0f));
            Containers.Add(container);

            // Toute petite lueur chaude pour deviner le coffre dans le noir (reste allumée pendant les coupures).
            PointLight(root, "Lueur du coffre", new Vector3(0f, h + 0.35f, d / 2f + 0.25f), new Color(1f, 0.7f, 0.4f), 0.18f, 1.6f, false);
        }

        static void SetStaticRecursively(Transform t, bool isStatic)
        {
            t.gameObject.isStatic = isStatic;
            foreach (Transform child in t) SetStaticRecursively(child, isStatic);
        }

        static void Bookshelf(Transform parent, Vector3 position, float width, float facing)
        {
            var root = Pivot(parent, "Bibliothèque", position, facing);
            Box("Meuble", root, new Vector3(0f, 1.2f, 0f), new Vector3(width, 2.4f, 0.45f), _wood);
            Box("Corniche", root, new Vector3(0f, 2.43f, 0.02f), new Vector3(width + 0.12f, 0.08f, 0.52f), _wood, false);
            Box("Liseré doré", root, new Vector3(0f, 2.37f, 0.236f), new Vector3(width, 0.025f, 0.01f), _gold, false);
            Box("Plinthe", root, new Vector3(0f, 0.05f, 0.02f), new Vector3(width + 0.06f, 0.1f, 0.5f), _wood, false);
            foreach (var x in new[] { -width / 2f + 0.03f, width / 2f - 0.03f })
                Box("Montant", root, new Vector3(x, 1.2f, 0.235f), new Vector3(0.06f, 2.4f, 0.02f), _wood, false);
            foreach (var y in new[] { 0.15f, 0.72f, 1.29f, 1.86f })
            {
                float x = -width / 2f + 0.1f;
                while (x < width / 2f - 0.15f)
                {
                    float len = Mathf.Min(0.25f + (float)_rng.NextDouble() * 0.35f, width / 2f - 0.1f - x);
                    float h = 0.3f + (float)_rng.NextDouble() * 0.15f;
                    Box("Livres", root, new Vector3(x + len / 2f, y + h / 2f, 0.1f), new Vector3(len - 0.02f, h, 0.3f), Pick(_palette), false);
                    x += len + ((float)_rng.NextDouble() < 0.15f ? 0.2f : 0f);
                }
            }
        }

        /// <summary>Canapé capitonné (14/12) : pieds tournés, coussins séparés, accoudoirs roulés. Même emprise qu'avant.</summary>
        static void Sofa(Transform parent, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Canapé", position, facing);
            ColliderBox("Assise", root, new Vector3(0f, 0.225f, 0f), new Vector3(2.2f, 0.45f, 0.9f));
            ColliderBox("Dossier", root, new Vector3(0f, 0.7f, -0.35f), new Vector3(2.2f, 0.55f, 0.2f));
            Box("Socle", root, new Vector3(0f, 0.22f, 0f), new Vector3(2.16f, 0.2f, 0.86f), _velvet, false);
            Box("Plinthe", root, new Vector3(0f, 0.13f, 0.02f), new Vector3(2.2f, 0.04f, 0.86f), _wood, false);
            foreach (var x in new[] { -1.02f, 1.02f })
            foreach (var z in new[] { -0.36f, 0.36f })
                Box("Pied", root, new Vector3(x, 0.06f, z), new Vector3(0.07f, 0.06f, 0.07f), _wood, false, null, PrimitiveType.Cylinder);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.6f + i * 0.6f;
                Box("Coussin", root, new Vector3(x, 0.38f, 0.05f), new Vector3(0.58f, 0.13f, 0.74f), _velvet, false);
                Box("Coussin de dos", root, new Vector3(x, 0.66f, -0.25f), new Vector3(0.56f, 0.42f, 0.14f), _velvet, false, new Vector3(-8f, 0f, 0f));
            }
            Box("Dossier", root, new Vector3(0f, 0.62f, -0.38f), new Vector3(2.2f, 0.66f, 0.14f), _velvet, false);
            Box("Dessus du dossier", root, new Vector3(0f, 0.95f, -0.38f), new Vector3(0.16f, 1.1f, 0.16f), _velvet, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            foreach (var x in new[] { -1f, 1f })
            {
                Box("Accoudoir", root, new Vector3(x, 0.42f, 0f), new Vector3(0.2f, 0.36f, 0.86f), _velvet, false);
                Box("Accoudoir roulé", root, new Vector3(x, 0.62f, 0f), new Vector3(0.24f, 0.44f, 0.24f), _velvet, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            }
        }

        /// <summary>Fauteuil club (14/12) : pieds, coussin, dossier arrondi, accoudoirs roulés. Même emprise qu'avant.</summary>
        static void Armchair(Transform parent, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Fauteuil", position, facing);
            ColliderBox("Assise", root, new Vector3(0f, 0.225f, 0f), new Vector3(0.9f, 0.45f, 0.9f));
            Box("Socle", root, new Vector3(0f, 0.22f, 0f), new Vector3(0.86f, 0.2f, 0.86f), _velvet, false);
            foreach (var x in new[] { -0.38f, 0.38f })
            foreach (var z in new[] { -0.36f, 0.36f })
                Box("Pied", root, new Vector3(x, 0.06f, z), new Vector3(0.06f, 0.06f, 0.06f), _wood, false, null, PrimitiveType.Cylinder);
            Box("Coussin", root, new Vector3(0f, 0.38f, 0.06f), new Vector3(0.62f, 0.13f, 0.7f), _velvet, false);
            Box("Dossier", root, new Vector3(0f, 0.72f, -0.36f), new Vector3(0.86f, 0.62f, 0.16f), _velvet, false, new Vector3(-6f, 0f, 0f));
            Box("Haut du dossier", root, new Vector3(0f, 1.02f, -0.39f), new Vector3(0.17f, 0.43f, 0.17f), _velvet, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            foreach (var x in new[] { -0.39f, 0.39f })
            {
                Box("Accoudoir", root, new Vector3(x, 0.42f, 0f), new Vector3(0.12f, 0.34f, 0.86f), _velvet, false);
                Box("Accoudoir roulé", root, new Vector3(x, 0.6f, 0.02f), new Vector3(0.17f, 0.42f, 0.17f), _velvet, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
            }
            // Boutons de capiton sur le dossier.
            for (int i = 0; i < 3; i++)
                Box("Bouton", root, new Vector3(-0.25f + i * 0.25f, 0.78f, -0.27f), Vector3.one * 0.035f, _brass, false, null, PrimitiveType.Sphere);
        }

        static void Chair(Transform parent, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Chaise", position, facing);
            ColliderBox("Assise", root, new Vector3(0f, 0.225f, 0f), new Vector3(0.45f, 0.45f, 0.45f));
            Box("Galette", root, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.06f, 0.45f), _velvet, false);
            Box("Ceinture", root, new Vector3(0f, 0.4f, 0f), new Vector3(0.43f, 0.06f, 0.43f), _wood, false);
            foreach (var x in new[] { -0.19f, 0.19f })
            foreach (var z in new[] { -0.19f, 0.19f })
                Box("Pied", root, new Vector3(x, 0.2f, z), new Vector3(0.04f, 0.4f, 0.04f), _wood, false);
            foreach (var x in new[] { -0.19f, 0.19f })
                Box("Montant", root, new Vector3(x, 0.75f, -0.2f), new Vector3(0.04f, 0.6f, 0.04f), _wood, false);
            Box("Dossier", root, new Vector3(0f, 0.86f, -0.2f), new Vector3(0.36f, 0.3f, 0.03f), _wood, false);
        }

        /// <summary>Table ronde nappée (14/12) : chemin de table, bougeoir de laiton avec sa flamme, soliflore.</summary>
        static void RoundTable(Transform parent, Vector3 position)
        {
            var root = Pivot(parent, "Table ronde", position, 0f);
            Box("Nappe", root, new Vector3(0f, 0.39f, 0f), new Vector3(1.4f, 0.39f, 1.4f), _linen, true, null, PrimitiveType.Cylinder);
            Box("Plateau", root, new Vector3(0f, 0.8f, 0f), new Vector3(1.5f, 0.02f, 1.5f), _linen, false, null, PrimitiveType.Cylinder);
            Box("Chemin de table", root, new Vector3(0f, 0.815f, 0f), new Vector3(1.2f, 0.005f, 0.3f), _velvet, false);
            Box("Bougeoir", root, new Vector3(-0.15f, 0.86f, 0f), new Vector3(0.08f, 0.05f, 0.08f), _brass, false, null, PrimitiveType.Cylinder);
            Box("Bougie", root, new Vector3(-0.15f, 0.97f, 0f), new Vector3(0.045f, 0.08f, 0.045f), _linen, false, null, PrimitiveType.Cylinder);
            Box("Flamme", root, new Vector3(-0.15f, 1.07f, 0f), new Vector3(0.025f, 0.045f, 0.025f), _bulb, false, null, PrimitiveType.Sphere);
            Box("Soliflore", root, new Vector3(0.2f, 0.9f, 0.05f), new Vector3(0.07f, 0.09f, 0.07f), _glass, false, null, PrimitiveType.Cylinder);
            Box("Fleur", root, new Vector3(0.2f, 1.05f, 0.05f), Vector3.one * 0.08f, Pick(_flowers), false, null, PrimitiveType.Sphere);
        }

        static void Bench(Transform parent, Vector3 position, float facing)
        {
            var root = Pivot(parent, "Banc", position, facing);
            Box("Assise", root, new Vector3(0f, 0.45f, 0f), new Vector3(1.8f, 0.1f, 0.5f), _wood);
            foreach (var x in new[] { -0.8f, 0.8f })
                Box("Pied", root, new Vector3(x, 0.2f, 0f), new Vector3(0.08f, 0.4f, 0.45f), _black, false);
            Box("Dossier", root, new Vector3(0f, 0.8f, -0.25f), new Vector3(1.8f, 0.45f, 0.06f), _wood, false);
        }

        /// <summary>
        /// Plante en pot (14/12) : modèle du pack de plantes si présent (mis à la bonne hauteur), sinon feuillage en boules.
        /// Le pot garde son collider.
        /// </summary>
        static void Plant(Transform parent, Vector3 position, float scale)
        {
            int hash = Mathf.Abs(Mathf.RoundToInt(position.x * 7f + position.z * 13f));
            var go = PackPlant(parent, position, hash, 1.7f * scale);
            if (go != null)
            {
                ColliderBox("Pot", parent, position + new Vector3(0f, 0.3f * scale, 0f), new Vector3(0.5f, 0.6f, 0.5f) * scale);
                return;
            }
            Box("Pot", parent, position + new Vector3(0f, 0.3f * scale, 0f), new Vector3(0.5f, 0.3f, 0.5f) * scale, _pot, true, null, PrimitiveType.Cylinder);
            Box("Feuillage", parent, position + new Vector3(0f, 1f * scale, 0f), new Vector3(0.9f, 1.1f, 0.9f) * scale, _leaf, false, null, PrimitiveType.Sphere);
            Box("Feuillage", parent, position + new Vector3(0.15f, 1.45f * scale, 0.1f), new Vector3(0.55f, 0.6f, 0.55f) * scale, _leaf, false, null, PrimitiveType.Sphere);
        }

        static void Column(Transform parent, Vector3 position, float size, float height)
        {
            Box("Colonne", parent, position + new Vector3(0f, height / 2f, 0f), new Vector3(size, height / 2f, size), _cream, true, null, PrimitiveType.Cylinder);
            Box("Base", parent, position + new Vector3(0f, 0.1f, 0f), new Vector3(size + 0.2f, 0.2f, size + 0.2f), _gold, false);
            Box("Chapiteau", parent, position + new Vector3(0f, height - 0.1f, 0f), new Vector3(size + 0.2f, 0.2f, size + 0.2f), _gold, false);
        }

        static void Painting(Transform parent, Vector3 position, float facing, float width, float height)
        {
            // 14/12 : vraie toile peinte, double cadre (doré + baguette de bois), petite lampe de tableau en laiton.
            var root = Pivot(parent, "Tableau", position, facing);
            Box("Cadre", root, Vector3.zero, new Vector3(width + 0.2f, height + 0.2f, 0.06f), _gold, false);
            Box("Baguette", root, new Vector3(0f, 0f, 0.008f), new Vector3(width + 0.06f, height + 0.06f, 0.06f), _wood, false);
            Box("Toile", root, new Vector3(0f, 0f, 0.016f), new Vector3(width, height, 0.05f), Pick(_paintings), false);
            Box("Lampe de tableau", root, new Vector3(0f, height / 2f + 0.17f, 0.09f), new Vector3(0.045f, width * 0.24f, 0.045f), _brass, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
            Box("Tube lumineux", root, new Vector3(0f, height / 2f + 0.145f, 0.1f), new Vector3(width * 0.42f, 0.012f, 0.02f), _bulb, false);
        }

        static void Window(Transform parent, Vector3 position, float facing, float width, float height, bool curtains)
        {
            var root = Pivot(parent, "Fenêtre", position, facing);
            Box("Vitre", root, Vector3.zero, new Vector3(width, height, 0.3f), _window, false);
            Box("Cadre", root, Vector3.zero, new Vector3(width + 0.16f, height + 0.16f, 0.26f), _molding, false);
            Box("Croisillon", root, Vector3.zero, new Vector3(0.05f, height, 0.32f), _molding, false);
            Box("Croisillon", root, Vector3.zero, new Vector3(width, 0.05f, 0.32f), _molding, false);
            if (!curtains) return;
            foreach (var s in new[] { -1f, 1f })
                Box("Rideau", root, new Vector3(s * (width / 2f + 0.25f), -0.1f, 0.2f), new Vector3(0.45f, height + 0.7f, 0.08f), _velvet, false);
        }

        static void Rug(Transform parent, Vector3 center, Vector2 size, Material mat)
        {
            Box("Tapis", parent, center + new Vector3(0f, 0.016f, 0f), new Vector3(size.x, 0.02f, size.y), mat, false);
            Box("Bordure du tapis", parent, center + new Vector3(0f, 0.012f, 0f), new Vector3(size.x + 0.16f, 0.02f, size.y + 0.16f), _gold, false);
        }

        static void Checker(Transform parent, float x0, float x1, float z0, float z1, float tile, Material a, Material b)
        {
            int ix = 0;
            for (float x = x0; x < x1 - 0.01f; x += tile, ix++)
            {
                int iz = 0;
                for (float z = z0; z < z1 - 0.01f; z += tile, iz++)
                {
                    float w = Mathf.Min(tile, x1 - x), d = Mathf.Min(tile, z1 - z);
                    Box("Dalle", parent, new Vector3(x + w / 2f, 0.006f, z + d / 2f), new Vector3(w, 0.012f, d), (ix + iz) % 2 == 0 ? a : b, false);
                }
            }
        }

        static void LampPost(Transform parent, Vector3 position)
        {
            Box("Poteau", parent, position + new Vector3(0f, 1.6f, 0f), new Vector3(0.12f, 1.6f, 0.12f), _black, true, null, PrimitiveType.Cylinder);
            Box("Lanterne", parent, position + new Vector3(0f, 3.4f, 0f), new Vector3(0.35f, 0.45f, 0.35f), _bulb, false);
            Box("Chapeau", parent, position + new Vector3(0f, 3.66f, 0f), new Vector3(0.45f, 0.08f, 0.45f), _black, false);
            PointLight(parent, "Réverbère", position + new Vector3(0f, 3.3f, 0f), new Color(1f, 0.78f, 0.5f), 2.2f, 9f, false);
        }

        /// <summary>Lustre doré avec bougies + lumière.</summary>
        static void Lustre(Transform parent, Vector3 position, float intensity, float range)
        {
            Box("Chaîne", parent, position + new Vector3(0f, 0.35f, 0f), new Vector3(0.03f, 0.4f, 0.03f), _gold, false);
            Box("Couronne", parent, position, new Vector3(1f, 0.03f, 1f), _gold, false, null, PrimitiveType.Cylinder);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Box("Bougie", parent, position + new Vector3(Mathf.Cos(a) * 0.45f, 0.1f, Mathf.Sin(a) * 0.45f),
                    new Vector3(0.05f, 0.08f, 0.05f), _bulb, false, null, PrimitiveType.Cylinder);
            }
            PointLight(parent, "Lustre", position + Vector3.down * 0.2f, new Color(1f, 0.8f, 0.55f), intensity, range, false);
        }

        /// <summary>
        /// Lampe de plafond : suspension du pack de lumières (position = juste sous le plafond).
        /// Sans ombres sauf si elle grésille.
        /// </summary>
        static void Lamp(string name, Transform parent, Vector3 position, float intensity, float range, bool flicker)
        {
            // Modèle choisi d'après la position : deux lampes voisines ne se ressemblent pas forcément,
            // mais une même lampe garde son modèle d'une reconstruction à l'autre.
            int hash = Mathf.Abs(Mathf.RoundToInt(position.x * 7f + position.z * 13f));
            var light = PackPendant(parent, name, position, position.y + 0.15f, hash % 4, 1 + hash / 4 % 3,
                intensity, range, flicker, out var bulb);
            if (!flicker) return;
            var f = light.gameObject.AddComponent<FlickeringLight>();
            f.baseIntensity = intensity;
            f.bulbRenderer = bulb;
        }

        /// <summary>
        /// Lumière d'appoint d'une pièce (Levels 1 et 2) : une lueur douce et large, sans ombres ni grésillement,
        /// pour qu'on distingue les meubles en entrant sans que la pièce paraisse éclairée « en plein jour ».
        /// </summary>
        static void RoomFill(Transform parent, Vector3 center, float range, Color? color = null)
        {
            PointLight(parent, "Lumière d'appoint", new Vector3(center.x, 2.1f, center.z), color ?? new Color(1f, 0.82f, 0.6f), 3.5f, range, false);
        }

        static void Candle(Transform parent, Vector3 position)
        {
            // Sans ombres : trop de lumières à ombres dépasse l'atlas d'ombres d'URP (avertissement en boucle).
            // Lumière 20 cm au-dessus de la flamme : à 4 cm (comme avant), le haut de la bougie et du bougeoir
            // recevait un éclairage énorme et le bloom en faisait deux grosses boules blanches près du piano.
            var light = PointLight(parent, "Bougie", position + Vector3.up * 0.2f, new Color(1f, 0.6f, 0.3f), 1.2f, 6f, false);
            var flicker = light.gameObject.AddComponent<FlickeringLight>();
            flicker.baseIntensity = light.intensity;
            flicker.flickerAmount = 0.2f;
            flicker.flickerSpeed = 5f;
            flicker.blackoutChance = 0f;
        }

        static Light PointLight(Transform parent, string name, Vector3 position, Color color, float intensity, float range, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            return light;
        }

        static void Label3D(Transform parent, string text, Vector3 position, float facing, float size, Color color)
        {
            // Un TextMesh se lit depuis son côté -z : on le tourne de 180° par rapport à la direction voulue.
            var go = new GameObject("Texte " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, facing + 180f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(font);
        }

        /// <summary>Matériau de texte qui ne se voit pas à travers les murs (shader HotelDeNuit/Texte3D).</summary>
        static Material TextMaterial(Font font)
        {
            const string path = Root + "/Materials/Texte3D.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("HotelDeNuit/Texte3D");
            if (shader == null) return font.material;
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = font.material.mainTexture;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ======================================================================
        // Outils
        // ======================================================================

        /// <summary>Mur le long de X (à une position z), avec ouvertures (x = centre, y = largeur), lambris et moulures.</summary>
        static void WallX(Transform parent, float z, float x0, float x1, params Vector2[] doors)
        {
            foreach (var (a, b) in Segments(x0, x1, doors))
                WallSegment(parent, new Vector3((a + b) / 2f, 0f, z), b - a, 0f);
            foreach (var d in doors)
                foreach (var edge in new[] { d.x - d.y / 2f - 0.07f, d.x + d.y / 2f + 0.07f })
                    Box("Chambranle", parent, new Vector3(edge, _wallHeight / 2f, z), new Vector3(0.14f, _wallHeight, T + 0.14f), _wainscot, false);
        }

        /// <summary>Mur le long de Z (à une position x), avec ouvertures (x = centre, y = largeur), lambris et moulures.</summary>
        static void WallZ(Transform parent, float x, float z0, float z1, params Vector2[] doors)
        {
            foreach (var (a, b) in Segments(z0, z1, doors))
                WallSegment(parent, new Vector3(x, 0f, (a + b) / 2f), b - a, 90f);
            foreach (var d in doors)
                foreach (var edge in new[] { d.x - d.y / 2f - 0.07f, d.x + d.y / 2f + 0.07f })
                    Box("Chambranle", parent, new Vector3(x, _wallHeight / 2f, edge), new Vector3(T + 0.14f, _wallHeight, 0.14f), _wainscot, false);
        }

        static void WallSegment(Transform parent, Vector3 basePosition, float length, float yaw)
        {
            var size = new Vector3(length, _wallHeight, T);
            var root = Pivot(parent, "Mur", basePosition, yaw);
            Box("Papier peint", root, new Vector3(0f, _wallHeight / 2f, 0f), size, _wallMat);
            Box("Lambris", root, new Vector3(0f, 0.5f, 0f), new Vector3(length, 1f, T + 0.06f), _wainscot, false);
            Box("Cimaise", root, new Vector3(0f, 1.02f, 0f), new Vector3(length, 0.06f, T + 0.1f), _molding, false);
            Box("Corniche", root, new Vector3(0f, _wallHeight - 0.07f, 0f), new Vector3(length, 0.14f, T + 0.1f), _molding, false);
        }

        static IEnumerable<(float, float)> Segments(float start, float end, Vector2[] doors)
        {
            float cursor = start;
            foreach (var door in doors.OrderBy(d => d.x))
            {
                float a = door.x - door.y / 2f, b = door.x + door.y / 2f;
                if (a > cursor + 0.01f) yield return (cursor, a);
                cursor = b;
            }
            if (end > cursor + 0.01f) yield return (cursor, end);
        }

        /// <summary>Boîte (cube, cylindre, sphère) placée en coordonnées locales du parent.</summary>
        static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material mat,
            bool collider = true, Vector3? euler = null, PrimitiveType type = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            // Matériau texturé : UV « au mètre » pour que la texture se répète au lieu d'être étirée.
            if (type == PrimitiveType.Cube && TileSizes.TryGetValue(mat, out float tile))
                go.GetComponent<MeshFilter>().sharedMesh = ProceduralTextures.TiledCube(size, tile);
            go.isStatic = true;
            return go;
        }

        static void ColliderBox(string name, Transform parent, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<BoxCollider>().size = size;
            go.isStatic = true;
        }

        static Transform Pivot(Transform parent, string name, Vector3 position, float facing)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, facing, 0f);
            return t;
        }

        static Transform Marker(Transform parent, string name, Vector3 localPosition)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            return t;
        }

        static Material Pick(Material[] materials) => materials[_rng.Next(materials.Length)];

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static Transform Point(Transform parent, string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return t;
        }

        static Transform[] Points(Transform parent, float yaw, params Vector3[] positions)
        {
            var result = new Transform[positions.Length];
            for (int i = 0; i < positions.Length; i++)
                result[i] = Point(parent, parent.name + " " + (i + 1), positions[i], yaw);
            return result;
        }

        static GameObject Visual(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material mat, Vector3? euler = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.Euler(euler ?? Vector3.zero);
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        static void Spatial(AudioSource source, float minDistance, float maxDistance)
        {
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = minDistance;
            source.maxDistance = maxDistance;
            source.dopplerLevel = 0f;
        }

        /// <summary>Position + rotation autour de Y seulement (pas d'échelle) : moins de données réseau.</summary>
        static void ConfigureTransform(NetworkTransform nt)
        {
            nt.SyncRotAngleX = false;
            nt.SyncRotAngleZ = false;
            nt.SyncScaleX = false;
            nt.SyncScaleY = false;
            nt.SyncScaleZ = false;
        }

        static GameObject SavePrefab(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabsFolder + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Netcode identifie chaque prefab par un numéro (GlobalObjectIdHash) calculé dans OnValidate :
        /// on le force ici, car les prefabs sont créés par code.
        /// </summary>
        static void RefreshNetworkObjectHash(GameObject prefab)
        {
            var networkObject = prefab.GetComponent<NetworkObject>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            typeof(NetworkObject).GetMethod("OnValidate", flags)?.Invoke(networkObject, null);
            EditorUtility.SetDirty(prefab);
            var hash = typeof(NetworkObject).GetField("GlobalObjectIdHash", flags)?.GetValue(networkObject);
            Debug.Log($"[Hotel de Nuit] Prefab réseau {prefab.name} : GlobalObjectIdHash = {hash}");
        }
    }
}
