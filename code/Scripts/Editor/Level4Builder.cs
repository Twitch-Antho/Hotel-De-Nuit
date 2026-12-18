using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.AI;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 4 : l'étage habité (z + 450). Un étage bien éclairé où vivent des clients : 8 chambres le long
        /// d'un grand couloir, une salle des repas (2 serveurs), la porte verrouillée du sous-sol, une lingerie, la salle de sécurité
        /// (2 gardes) et le local du générateur qui alimente les 4 caméras du couloir.
        /// But : fouiller les chambres sans être vu, trouver 3 bouts de carte, revenir au spawn.
        /// </summary>
        static partial class Level4Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 450f);
            static Material _brightWall, _blueCarpet, _whitePaint, _bedding, _uniform, _waiterSkin;

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            static void CreateMaterials4()
            {
                // Murs crème unis et parquet clair : un étage propre, habité, bien éclairé.
                _brightWall = GetMaterial("MurCremeUni", new Color(0.93f, 0.89f, 0.8f), 0.25f);
                _blueCarpet = GetMaterial("ParquetClair", Color.white, 0.45f);
                ApplyTexture(_blueCarpet, ProceduralTextures.Parquet(), new Color(1.35f, 1.25f, 1.1f), 2f);
                _whitePaint = GetMaterial("PeintureBlanche", new Color(0.92f, 0.92f, 0.9f), 0.35f);
                _bedding = GetMaterial("LiterieBlanche", new Color(0.95f, 0.95f, 0.97f), 0.15f);
                _uniform = GetMaterial("UniformeSecurite", new Color(0.08f, 0.12f, 0.25f), 0.3f);
                _waiterSkin = GetMaterial("PeauServeur", new Color(0.62f, 0.66f, 0.64f), 0.4f);
            }

            // ==================================================================
            // Prefabs : clients, gardes, serveurs
            // ==================================================================

            static (GameObject root, NavMeshAgent agent) NetworkedCharacter(string name, float radius, float height)
            {
                var root = new GameObject(name);
                root.AddComponent<NetworkObject>();
                ConfigureTransform(root.AddComponent<NetworkTransform>());
                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = radius;
                agent.height = height;
                agent.acceleration = 12f;
                agent.angularSpeed = 360f;
                agent.stoppingDistance = 0.2f;
                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, height / 2f, 0f);
                col.radius = radius + 0.05f;
                col.height = height;
                return (root, agent);
            }

            /// <summary>
            /// Client : un vrai squelette articulé (bassin, hanches, genoux, chevilles, buste, épaules, coudes, tête)
            /// habillé d'un peignoir d'hôtel noué à la taille sur un pyjama, chaussons blancs. Visage complet
            /// (yeux, sourcils, nez, oreilles, bouche), 3 coiffures. Peignoir, pyjama, teint et cheveux changent
            /// selon la chambre (HumanNPC). Les animations sont dans HumanRig.
            /// </summary>
            public static GameObject BuildHumanPrefab()
            {
                CreateMaterials4();
                var (root, _) = NetworkedCharacter("Client", 0.3f, 1.75f);
                var human = root.AddComponent<HumanNPC>();
                var body = new GameObject("Corps").transform;
                body.SetParent(root.transform, false);
                var rig = BuildFigure(body,
                    GetMaterial("PeignoirClient", new Color(0.93f, 0.92f, 0.88f), 0.12f),
                    GetMaterial("PyjamaClient", new Color(0.55f, 0.65f, 0.8f), 0.2f),
                    GetMaterial("PeauClient", new Color(0.93f, 0.78f, 0.66f), 0.35f),
                    GetMaterial("CheveuxClient", new Color(0.22f, 0.14f, 0.08f), 0.35f),
                    GetMaterial("ChaussonEponge", new Color(0.96f, 0.96f, 0.94f), 0.05f));

                // Drap froissé (Claude Design) : un mesh couché, un mesh repoussé quand il se redresse.
                // Origine du mesh = tête du lit, sur le matelas ; +z vers le pied. HumanNPC le pose sur son lit.
                var sheetMat = GetMaterial("DrapLin", new Color(0.93f, 0.9f, 0.84f), 0.1f);
                var linTex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_HotelDeNuit/Models/Drap/drap_lin.png");
                if (linTex != null) sheetMat.SetTexture("_BaseMap", linTex);
                var sheet = new GameObject("Drap").transform;
                sheet.SetParent(root.transform, false);
                GameObject SheetMesh(string file, string name)
                {
                    var go = new GameObject(name);
                    go.transform.SetParent(sheet, false);
                    Mesh mesh = null;
                    foreach (var o in UnityEditor.AssetDatabase.LoadAllAssetsAtPath("Assets/_HotelDeNuit/Models/Drap/" + file))
                        if (o is Mesh m) { mesh = m; break; }
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = sheetMat;
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    return go;
                }
                SheetMesh("drap_couche.obj", "Drap couché");
                SheetMesh("drap_assis.obj", "Drap repoussé").SetActive(false);
                sheet.gameObject.SetActive(false);
                human.sheet = sheet.gameObject;
                var voice = root.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                Spatial(voice, 3f, 40f);
                human.body = body;
                human.rig = rig;
                human.voice = voice;
                return SavePrefab(root, "Client");
            }

            /// <summary>
            /// Corps articulé (pivot aux pieds, 1,8 m) sous « body » : bassin, hanches, genoux, chevilles, buste, épaules,
            /// coudes, tête avec visage et 3 coiffures (« Cheveux - Coiffure 0/1/2 »). « top » = peignoir ou veste
            /// (pièces « Haut »), « legs » = pantalon (« Pyjama »), « shoes » = chaussons ou chaussures.
            /// Renvoie le HumanRig qui l'anime.
            /// </summary>
            public static HumanRig BuildFigure(Transform body, Material robe, Material pyjama, Material skin, Material hair, Material slipper)
            {
                var eyeWhite = GetMaterial("BlancDesYeux", new Color(0.95f, 0.94f, 0.92f), 0.8f);
                var lips = GetMaterial("LevresClient", new Color(0.62f, 0.32f, 0.3f), 0.5f);
                var rig = body.gameObject.AddComponent<HumanRig>();

                // Bassin (hanches à 0,95 m).
                var pelvis = Pivot(body, "Bassin", new Vector3(0f, 0.95f, 0f), 0f);
                Visual(PrimitiveType.Capsule, "Haut (taille du peignoir)", pelvis, new Vector3(0f, -0.02f, 0f), new Vector3(0.38f, 0.15f, 0.26f), robe);
                Transform hipL = null, hipR = null, kneeL = null, kneeR = null, ankleL = null, ankleR = null;
                foreach (var side in new[] { -1f, 1f })
                {
                    var hip = Pivot(pelvis, side < 0f ? "Hanche G" : "Hanche D", new Vector3(side * 0.095f, -0.03f, 0f), 0f);
                    Visual(PrimitiveType.Capsule, "Pyjama (cuisse)", hip, new Vector3(0f, -0.22f, 0f), new Vector3(0.15f, 0.25f, 0.16f), pyjama);
                    // Pan du peignoir qui suit la cuisse (il s'ouvre quand il marche, couvre les genoux assis).
                    Visual(PrimitiveType.Capsule, "Haut (pan du peignoir)", hip, new Vector3(side * 0.01f, -0.24f, 0.005f), new Vector3(0.19f, 0.27f, 0.2f), robe);
                    var knee = Pivot(hip, side < 0f ? "Genou G" : "Genou D", new Vector3(0f, -0.45f, 0f), 0f);
                    Visual(PrimitiveType.Capsule, "Pyjama (tibia)", knee, new Vector3(0f, -0.2f, 0f), new Vector3(0.12f, 0.23f, 0.13f), pyjama);
                    var ankle = Pivot(knee, side < 0f ? "Cheville G" : "Cheville D", new Vector3(0f, -0.42f, 0f), 0f);
                    Visual(PrimitiveType.Sphere, "Peau (cheville)", ankle, new Vector3(0f, 0.01f, 0f), new Vector3(0.08f, 0.06f, 0.08f), skin);
                    Visual(PrimitiveType.Capsule, "Chausson", ankle, new Vector3(0f, -0.03f, 0.05f), new Vector3(0.105f, 0.13f, 0.07f), slipper, new Vector3(90f, 0f, 0f));
                    if (side < 0f) { hipL = hip; kneeL = knee; ankleL = ankle; } else { hipR = hip; kneeR = knee; ankleR = ankle; }
                }

                // Buste.
                var torso = Pivot(pelvis, "Buste", new Vector3(0f, 0.07f, 0f), 0f);
                Visual(PrimitiveType.Capsule, "Haut (buste du peignoir)", torso, new Vector3(0f, 0.22f, 0f), new Vector3(0.38f, 0.27f, 0.24f), robe);
                Visual(PrimitiveType.Cylinder, "Haut (ceinture nouée)", torso, new Vector3(0f, 0.02f, 0f), new Vector3(0.36f, 0.025f, 0.26f), robe);
                Visual(PrimitiveType.Cube, "Haut (nœud)", torso, new Vector3(0.07f, 0.0f, 0.13f), new Vector3(0.07f, 0.12f, 0.025f), robe, new Vector3(0f, 0f, 12f));
                Visual(PrimitiveType.Cube, "Pyjama (col)", torso, new Vector3(0f, 0.36f, 0.108f), new Vector3(0.1f, 0.1f, 0.02f), pyjama, new Vector3(0f, 0f, 45f));
                foreach (var side in new[] { -1f, 1f })
                    Visual(PrimitiveType.Cube, "Haut (revers)", torso, new Vector3(side * 0.06f, 0.33f, 0.112f), new Vector3(0.05f, 0.24f, 0.02f), robe, new Vector3(0f, 0f, side * -22f));
                Visual(PrimitiveType.Cylinder, "Peau (cou)", torso, new Vector3(0f, 0.5f, 0f), new Vector3(0.09f, 0.05f, 0.09f), skin);
                Transform shoulderL = null, shoulderR = null, elbowL = null, elbowR = null;
                foreach (var side in new[] { -1f, 1f })
                {
                    var shoulder = Pivot(torso, side < 0f ? "Épaule G" : "Épaule D", new Vector3(side * 0.215f, 0.42f, 0f), 0f);
                    Visual(PrimitiveType.Sphere, "Haut (épaule)", shoulder, Vector3.zero, new Vector3(0.12f, 0.1f, 0.12f), robe);
                    Visual(PrimitiveType.Capsule, "Haut (manche)", shoulder, new Vector3(0f, -0.15f, 0f), new Vector3(0.1f, 0.17f, 0.11f), robe);
                    var elbow = Pivot(shoulder, side < 0f ? "Coude G" : "Coude D", new Vector3(0f, -0.29f, 0f), 0f);
                    Visual(PrimitiveType.Capsule, "Haut (manche large)", elbow, new Vector3(0f, -0.09f, 0f), new Vector3(0.1f, 0.12f, 0.1f), robe);
                    Visual(PrimitiveType.Capsule, "Peau (avant-bras)", elbow, new Vector3(0f, -0.17f, 0f), new Vector3(0.065f, 0.1f, 0.065f), skin);
                    Visual(PrimitiveType.Sphere, "Peau (main)", elbow, new Vector3(0f, -0.29f, 0.01f), new Vector3(0.07f, 0.1f, 0.045f), skin);
                    Visual(PrimitiveType.Capsule, "Peau (pouce)", elbow, new Vector3(-side * 0.0f, -0.27f, 0.035f), new Vector3(0.022f, 0.035f, 0.022f), skin, new Vector3(-30f, 0f, 0f));
                    if (side < 0f) { shoulderL = shoulder; elbowL = elbow; } else { shoulderR = shoulder; elbowR = elbow; }
                }

                // Tête et visage.
                var head = Pivot(torso, "Tête", new Vector3(0f, 0.54f, 0f), 0f);
                Visual(PrimitiveType.Sphere, "Peau (crâne)", head, new Vector3(0f, 0.11f, 0.01f), new Vector3(0.2f, 0.24f, 0.22f), skin);
                Visual(PrimitiveType.Sphere, "Peau (mâchoire)", head, new Vector3(0f, 0.05f, 0.03f), new Vector3(0.15f, 0.12f, 0.15f), skin);
                Visual(PrimitiveType.Capsule, "Peau (nez)", head, new Vector3(0f, 0.1f, 0.118f), new Vector3(0.028f, 0.032f, 0.03f), skin, new Vector3(-15f, 0f, 0f));
                foreach (var side in new[] { -1f, 1f })
                {
                    Visual(PrimitiveType.Sphere, "Peau (oreille)", head, new Vector3(side * 0.1f, 0.11f, 0f), new Vector3(0.025f, 0.06f, 0.045f), skin);
                    Visual(PrimitiveType.Sphere, "Blanc de l'œil", head, new Vector3(side * 0.042f, 0.135f, 0.098f), new Vector3(0.042f, 0.028f, 0.02f), eyeWhite);
                    Visual(PrimitiveType.Sphere, "Iris", head, new Vector3(side * 0.042f, 0.135f, 0.107f), new Vector3(0.018f, 0.018f, 0.008f), _eyeBlack);
                    Visual(PrimitiveType.Cube, "Cheveux (sourcil)", head, new Vector3(side * 0.043f, 0.163f, 0.103f), new Vector3(0.045f, 0.01f, 0.012f), hair, new Vector3(0f, 0f, side * -8f));
                }
                Visual(PrimitiveType.Cube, "Lèvres", head, new Vector3(0f, 0.058f, 0.1f), new Vector3(0.055f, 0.012f, 0.015f), lips);
                // Trois coiffures (une seule visible selon la chambre) : courte, longue, chignon.
                Visual(PrimitiveType.Sphere, "Cheveux - Coiffure 0", head, new Vector3(0f, 0.17f, -0.03f), new Vector3(0.215f, 0.19f, 0.22f), hair);
                var longHair = Visual(PrimitiveType.Sphere, "Cheveux - Coiffure 1", head, new Vector3(0f, 0.17f, -0.03f), new Vector3(0.22f, 0.195f, 0.225f), hair);
                Visual(PrimitiveType.Capsule, "Cheveux (longs)", longHair.transform, new Vector3(0f, -0.55f, -0.25f), new Vector3(0.95f, 0.85f, 0.45f), hair);
                var bun = Visual(PrimitiveType.Sphere, "Cheveux - Coiffure 2", head, new Vector3(0f, 0.17f, -0.03f), new Vector3(0.215f, 0.19f, 0.22f), hair);
                Visual(PrimitiveType.Sphere, "Cheveux (chignon)", bun.transform, new Vector3(0f, 0.35f, -0.4f), new Vector3(0.45f, 0.45f, 0.45f), hair);
                longHair.SetActive(false); // la coiffure courte par défaut (HumanNPC choisit selon la chambre)
                bun.SetActive(false);

                rig.pelvis = pelvis; rig.torso = torso; rig.head = head;
                rig.hipL = hipL; rig.hipR = hipR; rig.kneeL = kneeL; rig.kneeR = kneeR; rig.ankleL = ankleL; rig.ankleR = ankleR;
                rig.shoulderL = shoulderL; rig.shoulderR = shoulderR; rig.elbowL = elbowL; rig.elbowR = elbowR;
                return rig;
            }

            /// <summary>
            /// Garde d'étage (planche de Claude Design, 13/12) : livrée bordeaux de 1957 à brandebourgs dorés, pantalon noir
            /// à galon doré, gants blancs, képi noir à plaque « MP » (Minuit Palace). Yeux FERMÉS, sourire poli, et tous
            /// le même visage (c'est voulu). Lanterne à huile tenue haut : elle balaie et sert de champ de vision.
            /// Trousseau de clés à la ceinture. Corps articulé (HumanRig) : la marche suit le déplacement réel.
            /// </summary>
            public static GameObject BuildGuardPrefab()
            {
                CreateMaterials4();
                var (root, _) = NetworkedCharacter("Garde", 0.35f, 1.9f);
                var guard = root.AddComponent<GuardMonster>();
                var t = root.transform;
                var livery = GetMaterial("LivreeBordeaux", new Color(0.478f, 0.11f, 0.149f), 0.35f);
                var trousers = GetMaterial("PantalonNoirGarde", new Color(0.07f, 0.065f, 0.08f), 0.3f);
                var wax = GetMaterial("VisageCireux", new Color(0.78f, 0.74f, 0.67f), 0.55f);
                var grey = GetMaterial("CheveuxGrisGarde", new Color(0.32f, 0.3f, 0.29f), 0.3f);
                var shoes = GetMaterial("ChaussuresCirees", new Color(0.05f, 0.05f, 0.05f), 0.8f);
                var gold = GetMaterial("BrandebourgsDores", new Color(0.85f, 0.72f, 0.38f), 0.75f);
                var gloves = GetMaterial("GantsBlancs", new Color(0.95f, 0.94f, 0.9f), 0.2f);
                var black = GetMaterial("KepiNoir", new Color(0.06f, 0.06f, 0.07f), 0.55f);
                var lid = GetMaterial("PaupiereFermee", new Color(0.25f, 0.18f, 0.16f), 0.3f);
                var glassMat = CouloirTestBuilder.GetMaterial("VerreLanterne", new Color(1f, 0.85f, 0.55f), 0.9f, new Color(1f, 0.81f, 0.44f) * 2.2f);

                var body = new GameObject("Corps").transform;
                body.SetParent(t, false);
                var rig = BuildFigure(body, livery, trousers, wax, grey, shoes);
                rig.stepLength = 0.66f; // pas réguliers, presque militaires

                Transform Find(string n)
                {
                    foreach (var tr in body.GetComponentsInChildren<Transform>(true)) if (tr.name == n) return tr;
                    return null;
                }
                // Retouches du corps de client : plus de nœud de peignoir, des gants, les yeux fermés.
                foreach (var tr in body.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name is "Haut (nœud)" or "Blanc de l'œil" or "Iris" or "Lèvres" or "Cheveux - Coiffure 1" or "Cheveux - Coiffure 2" or "Pyjama (col)")
                        tr.gameObject.SetActive(false);
                    if (tr.name is "Peau (main)" or "Peau (pouce)") tr.GetComponent<Renderer>().sharedMaterial = gloves;
                    if (tr.name == "Haut (ceinture nouée)") tr.GetComponent<Renderer>().sharedMaterial = black;
                }
                var torso = rig.torso;
                // Brandebourgs dorés et boutons, col montant, épaulettes.
                for (int i = 0; i < 5; i++)
                {
                    float y = 0.12f + i * 0.06f;
                    Visual(PrimitiveType.Cube, "Brandebourg", torso, new Vector3(0f, y, 0.122f), new Vector3(0.15f, 0.011f, 0.01f), gold);
                    foreach (var x in new[] { -0.075f, 0.075f })
                        Visual(PrimitiveType.Sphere, "Bouton doré", torso, new Vector3(x, y, 0.124f), Vector3.one * 0.02f, gold);
                }
                Visual(PrimitiveType.Cylinder, "Col montant", torso, new Vector3(0f, 0.47f, 0f), new Vector3(0.13f, 0.035f, 0.13f), livery);
                Visual(PrimitiveType.Cube, "Boucle de ceinture", torso, new Vector3(0f, 0.02f, 0.13f), new Vector3(0.045f, 0.04f, 0.01f), gold);
                foreach (var sh in new[] { rig.shoulderL, rig.shoulderR })
                    Visual(PrimitiveType.Cube, "Épaulette dorée", sh, new Vector3(0f, 0.045f, 0f), new Vector3(0.1f, 0.015f, 0.09f), gold);
                // Galon doré sur le côté du pantalon.
                foreach (var (hip, knee, side) in new[] { (rig.hipL, rig.kneeL, -1f), (rig.hipR, rig.kneeR, 1f) })
                {
                    Visual(PrimitiveType.Cube, "Galon doré", hip, new Vector3(side * 0.078f, -0.22f, 0f), new Vector3(0.006f, 0.42f, 0.02f), gold);
                    Visual(PrimitiveType.Cube, "Galon doré", knee, new Vector3(side * 0.062f, -0.2f, 0f), new Vector3(0.006f, 0.38f, 0.02f), gold);
                }
                // Trousseau de clés à la ceinture (côté gauche).
                var ring = Pivot(rig.pelvis, "Trousseau", new Vector3(-0.17f, -0.02f, 0.06f), 0f);
                Visual(PrimitiveType.Cylinder, "Anneau", ring, Vector3.zero, new Vector3(0.06f, 0.004f, 0.06f), gold, new Vector3(90f, 0f, 0f));
                for (int k = 0; k < 4; k++)
                    Visual(PrimitiveType.Cube, "Clé", ring, new Vector3(-0.015f + k * 0.01f, -0.05f, 0f), new Vector3(0.008f, 0.06f, 0.003f), gold, new Vector3(0f, 0f, -20f + k * 13f));

                // Le visage : yeux fermés (deux paupières courbes), sourire poli. Le même pour tous.
                var head = rig.head;
                foreach (var side in new[] { -1f, 1f })
                {
                    Visual(PrimitiveType.Cube, "Paupière fermée", head, new Vector3(side * 0.042f, 0.133f, 0.106f), new Vector3(0.038f, 0.006f, 0.008f), lid, new Vector3(0f, 0f, side * 10f));
                    Visual(PrimitiveType.Cube, "Cil", head, new Vector3(side * 0.06f, 0.128f, 0.104f), new Vector3(0.012f, 0.005f, 0.008f), lid, new Vector3(0f, 0f, side * -35f));
                }
                foreach (var side in new[] { -1f, 0f, 1f })
                    Visual(PrimitiveType.Cube, "Sourire poli", head, new Vector3(side * 0.02f, 0.06f + Mathf.Abs(side) * 0.006f, 0.104f), new Vector3(0.024f, 0.006f, 0.008f), lid, new Vector3(0f, 0f, side * 18f));
                // Képi noir, bandeau doré, visière, plaque « MP ».
                Visual(PrimitiveType.Cylinder, "Képi", head, new Vector3(0f, 0.25f, -0.005f), new Vector3(0.225f, 0.06f, 0.235f), black);
                Visual(PrimitiveType.Cylinder, "Bandeau doré du képi", head, new Vector3(0f, 0.205f, -0.005f), new Vector3(0.229f, 0.018f, 0.239f), gold);
                Visual(PrimitiveType.Cube, "Visière", head, new Vector3(0f, 0.19f, 0.12f), new Vector3(0.18f, 0.012f, 0.09f), black, new Vector3(12f, 0f, 0f));
                Visual(PrimitiveType.Cube, "Plaque MP", head, new Vector3(0f, 0.255f, 0.112f), new Vector3(0.06f, 0.035f, 0.006f), gold);
                Label3D(head, "MP", new Vector3(0f, 0.256f, 0.1165f), 0f, 0.0016f, new Color(0.12f, 0.08f, 0.04f));

                // Lanterne à huile dans la main droite (le bras est levé par GuardMonster).
                var lamp = Pivot(rig.elbowR, "Lanterne", new Vector3(0f, -0.36f, 0.03f), 0f);
                Visual(PrimitiveType.Cylinder, "Anse", lamp, new Vector3(0f, 0.04f, 0f), new Vector3(0.05f, 0.004f, 0.05f), black, new Vector3(0f, 0f, 90f));
                Visual(PrimitiveType.Cylinder, "Chapeau de la lanterne", lamp, new Vector3(0f, -0.02f, 0f), new Vector3(0.11f, 0.025f, 0.11f), gold);
                var glass = Visual(PrimitiveType.Cube, "Verre de la lanterne", lamp, new Vector3(0f, -0.11f, 0f), new Vector3(0.09f, 0.13f, 0.09f), glassMat);
                Visual(PrimitiveType.Cylinder, "Socle de la lanterne", lamp, new Vector3(0f, -0.19f, 0f), new Vector3(0.12f, 0.02f, 0.12f), gold);
                foreach (var x in new[] { -0.05f, 0.05f })
                foreach (var z in new[] { -0.05f, 0.05f })
                    Visual(PrimitiveType.Cube, "Montant", lamp, new Vector3(x, -0.11f, z), new Vector3(0.008f, 0.15f, 0.008f), gold);
                var glowGo = new GameObject("Halo de la flamme");
                glowGo.transform.SetParent(lamp, false);
                glowGo.transform.localPosition = new Vector3(0f, -0.11f, 0f);
                var glow = glowGo.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1f, 0.78f, 0.45f);
                glow.range = 3.5f;
                glow.intensity = 1.1f;

                // Le faisceau : un pivot fixe sur le garde, à hauteur de la lanterne levée, qui balaie (GuardLantern).
                var pivot = Pivot(t, "Pivot de la lanterne", new Vector3(0.22f, 1.78f, 0.38f), 0f);
                var spotGo = new GameObject("Faisceau de la lanterne");
                spotGo.transform.SetParent(pivot, false);
                var spot = spotGo.AddComponent<Light>();
                spot.type = LightType.Spot;
                spot.color = new Color(1f, 0.81f, 0.44f);
                spot.range = 13f;
                spot.spotAngle = 40f;
                spot.innerSpotAngle = 18f;
                spot.intensity = 14f;
                spot.shadows = LightShadows.Soft;
                var lantern = root.AddComponent<GuardLantern>();
                lantern.pivot = pivot;
                lantern.spot = spot;
                lantern.glow = glow;
                lantern.glass = glass.GetComponent<Renderer>();

                var voice = root.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                Spatial(voice, 3f, 35f);
                var stepsGo = new GameObject("Pas");
                stepsGo.transform.SetParent(t, false);
                var steps = stepsGo.AddComponent<AudioSource>();
                steps.playOnAwake = false;
                Spatial(steps, 2f, 22f);
                guard.voice = voice;
                guard.steps = steps;
                guard.lantern = lantern;
                guard.rig = rig;
                guard.walkSpeed = 1.3f;
                return SavePrefab(root, "Garde");
            }

            const string BodyguardFbx = "Assets/BodyGuards/Meshes/SkelMesh_Bodyguard_01.fbx";
            const string BodyguardTextures = "Assets/BodyGuards/Textures/";

            /// <summary>
            /// Garde du pack « BodyGuards », retouché pour l'hôtel : costume plus sombre, masque de porcelaine blanc
            /// sans expression à la place du visage, brassard rouge « SÉCURITÉ », oreillette. Bras baissés (le modèle
            /// est livré bras écartés, sans animation : la marche est faite par code, comme pour les chevaliers).
            /// </summary>
            static bool BodyguardModel(Transform parent)
            {
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(BodyguardFbx);
                if (asset == null) return false;
                var model = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset, parent);
                UnityEditor.PrefabUtility.UnpackPrefabInstance(model, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
                model.name = "Garde (modèle)";
                foreach (var a in model.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                // Matériau URP avec les textures du pack (le leur utilise le shader Standard, rose en URP).
                var suit = GetMaterial("Garde_Costume", new Color(0.72f, 0.76f, 0.92f), 0.35f);
                Texture2D Tex(string n) => UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(BodyguardTextures + n);
                const string normalPath = BodyguardTextures + "Boduguard_01_N.tga";
                if (UnityEditor.AssetImporter.GetAtPath(normalPath) is UnityEditor.TextureImporter ni && ni.textureType != UnityEditor.TextureImporterType.NormalMap)
                {
                    ni.textureType = UnityEditor.TextureImporterType.NormalMap;
                    ni.SaveAndReimport();
                }
                suit.SetTexture("_BaseMap", Tex("Boduguard_01_D.tga"));
                var normal = Tex("Boduguard_01_N.tga");
                if (normal != null) { suit.SetTexture("_BumpMap", normal); suit.EnableKeyword("_NORMALMAP"); }
                var ao = Tex("Boduguard_01_Ao.tga");
                if (ao != null) { suit.SetTexture("_OcclusionMap", ao); suit.EnableKeyword("_OCCLUSIONMAP"); }
                UnityEditor.EditorUtility.SetDirty(suit);
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = suit;
                    r.sharedMaterials = mats;
                    if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                }

                // Taille : 1,95 m, les pieds au sol.
                var bounds = RendererBoundsOf(model);
                if (bounds.size.y > 0.01f) model.transform.localScale *= 1.95f / bounds.size.y;
                bounds = RendererBoundsOf(model);
                model.transform.position += new Vector3(parent.position.x - bounds.center.x, parent.position.y - bounds.min.y, parent.position.z - bounds.center.z);

                Transform FindBone(string n)
                {
                    foreach (var tr in model.GetComponentsInChildren<Transform>(true)) if (tr.name == n || tr.name.EndsWith(":" + n)) return tr;
                    return null;
                }

                // Bras baissés le long du corps.
                foreach (var (armName, foreName, side) in new[] { ("LeftArm", "LeftForeArm", -1f), ("RightArm", "RightForeArm", 1f) })
                {
                    var arm = FindBone(armName);
                    var fore = FindBone(foreName);
                    if (arm == null || fore == null) continue;
                    var dir = (fore.position - arm.position).normalized;
                    var target = (Vector3.down + parent.right * side * 0.16f + parent.forward * 0.04f).normalized;
                    arm.rotation = Quaternion.FromToRotation(dir, target) * arm.rotation;
                }

                // Retouches : masque blanc sans visage, brassard rouge, oreillette.
                var head = FindBone("Head");
                if (head != null)
                {
                    var porcelain = GetMaterial("MasquePorcelaine", new Color(0.93f, 0.92f, 0.88f), 0.85f);
                    // Le visage : on se cale sur le maillage de la tête (le pivot de l'os n'est pas au centre du visage).
                    Renderer headMesh = null;
                    foreach (var r in model.GetComponentsInChildren<Renderer>(true)) if (r.name.Contains("Head")) headMesh = r;
                    var face = headMesh != null
                        ? new Vector3(headMesh.bounds.center.x, headMesh.bounds.center.y + 0.02f, headMesh.bounds.max.z - 0.035f)
                        : head.position + parent.up * 0.07f + parent.forward * 0.075f;
                    var mask = Visual(PrimitiveType.Sphere, "Masque de porcelaine", parent, Vector3.zero, new Vector3(0.17f, 0.22f, 0.09f), porcelain);
                    mask.transform.position = face;
                    mask.transform.rotation = parent.rotation;
                    mask.transform.SetParent(head, true);
                    foreach (var x in new[] { -0.035f, 0.035f })
                    {
                        var slit = Visual(PrimitiveType.Cube, "Fente du masque", parent, Vector3.zero, new Vector3(0.04f, 0.008f, 0.01f), _black);
                        slit.transform.position = face + parent.up * 0.03f + parent.forward * 0.045f + parent.right * x;
                        slit.transform.rotation = parent.rotation;
                        slit.transform.SetParent(head, true);
                    }
                    var ear = Visual(PrimitiveType.Sphere, "Oreillette", parent, Vector3.zero, Vector3.one * 0.025f, _black);
                    ear.transform.position = face + parent.right * 0.085f - parent.forward * 0.08f;
                    ear.transform.SetParent(head, true);
                }
                var leftArm = FindBone("LeftArm");
                var leftFore = FindBone("LeftForeArm");
                if (leftArm != null && leftFore != null)
                {
                    var red = GetMaterial("BrassardRouge", new Color(0.7f, 0.05f, 0.05f), 0.3f);
                    var band = Visual(PrimitiveType.Cylinder, "Brassard SÉCURITÉ", parent, Vector3.zero, new Vector3(0.12f, 0.04f, 0.12f), red);
                    band.transform.position = Vector3.Lerp(leftArm.position, leftFore.position, 0.45f);
                    band.transform.rotation = Quaternion.FromToRotation(Vector3.up, (leftFore.position - leftArm.position).normalized);
                    band.transform.SetParent(leftArm, true);
                }
                return true;
            }

            static Bounds RendererBoundsOf(GameObject go)
            {
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                return b;
            }

            /// <summary>Serveur : grande créature grise, très maigre, chemise blanche et gilet noir, plateau à la main.</summary>
            public static GameObject BuildWaiterPrefab()
            {
                CreateMaterials4();
                var (root, _) = NetworkedCharacter("Serveur", 0.4f, 2.3f);
                var waiter = root.AddComponent<WaiterMonster>();
                var t = root.transform;

                // Le même corps que le Maître d'hôtel du Level 2, mais ici il sert gentiment les clients.
                waiter.rig = Level2Builder.DressButler(t, "Serveur", "Attente", out _, out var rig, out var plate, out var bell);
                waiter.dish = plate.gameObject;
                waiter.bell = bell;
                // Une serviette blanche sur l'avant-bras gauche : il est là pour servir.
                Visual(PrimitiveType.Cube, "Serviette", rig.elbowL, new Vector3(0f, -0.14f, -0.07f), new Vector3(0.12f, 0.1f, 0.025f), _bedding);
                foreach (var x in new[] { -0.066f, 0.066f })
                    Visual(PrimitiveType.Cube, "Serviette (pan)", rig.elbowL, new Vector3(x, -0.14f, -0.0f), new Vector3(0.02f, 0.1f, 0.15f), _bedding);
                return SavePrefab(root, "Serveur");
            }

            // ==================================================================
            // L'étage
            // ==================================================================

            public static void Build(LevelLayout level1)
            {
                CreateMaterials4();
                var root = new GameObject("Étage habité - Level 4").transform;
                root.position = Origin;
                var ceilings = Group("Plafonds", root);
                var walls = Group("Murs", root);
                var deco = Group("Décoration", root);
                var furniture = Group("Meubles", root);
                var lights = Group("Lumières", root);
                var doors = Group("Portes", root);

                // Sol découpé pièce par pièce : Unity n'applique que 8 lumières par objet, une seule dalle géante resterait sombre.
                foreach (var r in FloorRects()) Box("Sol", root, new Vector3((r.x + r.z) / 2f, -0.1f, (r.y + r.w) / 2f), new Vector3(r.z - r.x + 0.2f, 0.2f, r.w - r.y + 0.2f), _blueCarpet);
                Box("Plafond", ceilings, new Vector3(-5f, H + 0.1f, 28f), new Vector3(34.4f, 0.2f, 76.4f), _ceiling);
                Box("Tapis du couloir", deco, new Vector3(0f, 0.012f, 30f), new Vector3(2.2f, 0.02f, 58f), _redCarpet, false);
                Checker(deco, -5f, 5f, -10f, 0f, 2f, _marble, _marbleDark);

                _wallMat = _brightWall;
                _wallHeight = H;
                // Arrivée.
                WallX(walls, -10f, -5f, 5f);
                WallZ(walls, -5f, -10f, 0f, new Vector2(-8.5f, Door)); // porte vers le salon des résidents
                WallZ(walls, 5f, -10f, 0f);
                WallX(walls, 0f, -10f, 10f, new Vector2(0f, WideDoor));
                // Couloir et chambres (portes ouvertes : pas de battant, on voit dedans depuis le couloir).
                WallZ(walls, -2f, 0f, 60f, new Vector2(2f, Door), new Vector2(12f, Door), new Vector2(22f, Door), new Vector2(32f, Door), new Vector2(50f, WideDoor));
                WallZ(walls, 2f, 0f, 60f, new Vector2(2f, Door), new Vector2(12f, Door), new Vector2(22f, Door), new Vector2(32f, Door),
                    new Vector2(51f, Door), new Vector2(57f, Door));
                WallZ(walls, -10f, 0f, 40f);
                WallZ(walls, 10f, 0f, 40f);
                foreach (var z in new[] { 10f, 20f, 30f })
                {
                    WallX(walls, z, -10f, -2f);
                    WallX(walls, z, 2f, 10f);
                }
                // Partie nord : salle des repas (ouest), réunion / lingerie / sécurité (est), générateur (fond).
                WallX(walls, 40f, -22f, -2f, new Vector2(-12f, Door)); // porte vers le couloir ouest
                WallX(walls, 40f, 2f, 12f);
                WallZ(walls, -22f, 40f, 60f);
                WallZ(walls, 12f, 40f, 60f);
                WallX(walls, 48f, 2f, 12f);
                WallX(walls, 54f, 2f, 12f);
                WallX(walls, 60f, -22f, 12f, new Vector2(0f, Door));
                WallZ(walls, -4f, 60f, 66f);
                WallZ(walls, 4f, 60f, 66f);
                WallX(walls, 66f, -4f, 4f);
                _wallMat = _wallpaper;
                // Au-dessus de chaque porte : plus de vide jusqu'au plafond, une imposte vitrée encadrée de moulures.
                foreach (var z in new[] { 2f, 12f, 22f, 32f })
                {
                    Transom(walls, new Vector3(-2f, 0f, z), false, Door);
                    Transom(walls, new Vector3(2f, 0f, z), false, Door);
                }
                Transom(walls, new Vector3(2f, 0f, 51f), false, Door);
                Transom(walls, new Vector3(2f, 0f, 57f), false, Door);
                Transom(walls, new Vector3(0f, 0f, 60f), true, Door);

                // Aile ouest : salon des résidents, couloir ouest, chambres 409 à 412.
                _wallMat = _brightWall;
                WallX(walls, -10f, -22f, -5f);
                WallZ(walls, -22f, -10f, 40f);
                WallX(walls, 0f, -22f, -10f, new Vector2(-12f, Door));
                WallZ(walls, -14f, 0f, 40f, new Vector2(2f, Door), new Vector2(12f, Door), new Vector2(22f, Door), new Vector2(32f, Door));
                foreach (var z in new[] { 10f, 20f, 30f }) WallX(walls, z, -22f, -14f);
                _wallMat = _wallpaper;
                foreach (var z in new[] { 2f, 12f, 22f, 32f }) Transom(walls, new Vector3(-14f, 0f, z), false, Door);
                Transom(walls, new Vector3(-12f, 0f, 0f), true, Door);
                Transom(walls, new Vector3(-12f, 0f, 40f), true, Door);
                Transom(walls, new Vector3(-5f, 0f, -8.5f), false, Door);

                // Spawn : ascenseur, levier de départ.
                foreach (var x in new[] { -2.4f, 2.4f })
                {
                    Box("Cadre d'ascenseur", deco, new Vector3(x, 1.4f, -9.86f), new Vector3(2.2f, 2.8f, 0.1f), _gold, false);
                    Box("Porte d'ascenseur", deco, new Vector3(x, 1.25f, -9.82f), new Vector3(1.8f, 2.5f, 0.1f), _steel, false);
                }
                Label3D(deco, "4e ÉTAGE · RÉSIDENTS", new Vector3(0f, 2.75f, -9.75f), 0f, 0.025f, new Color(0.25f, 0.2f, 0.1f));
                DepartureConsole(furniture, new Vector3(-4.2f, 0f, -5f), 90f);
                DressArrival4(deco, furniture, lights);
                Pendant(lights, new Vector3(0f, 0f, -5f), 5f, 10f);

                // Couloir lumineux.
                for (float z = 4f; z <= 56f; z += 6.5f) Pendant(lights, new Vector3(0f, 0f, z), 4.5f, 9f);
                var hidingStart = HidingSpots.Count;

                // 8 chambres de clients.
                var bedsides = new List<Transform>();
                var lies = new List<Transform>();
                var lootPoints = new List<Vector3>();
                var layoutPoints = new GameObject("LevelLayout - Level 4 (points)").transform;
                for (int i = 0; i < 8; i++)
                {
                    bool west = i < 4;
                    float z0 = (i % 4) * 10f;
                    Bedroom(deco, furniture, lights, west, z0, 401 + i, bedsides, lies, lootPoints, layoutPoints);
                    // Vraie porte (les clients et les gardes l'ouvrent en passant, les joueurs avec E).
                    AnyDoor(doors, new Vector3(west ? -2f : 2f, 0f, z0 + 2f - Door / 2f + 0.02f), 0f, west ? -95f : 95f, "la chambre " + (401 + i), false);
                }

                // Aile ouest : 4 chambres de plus (409 à 412), le couloir ouest et le salon des résidents.
                for (int i = 0; i < 4; i++)
                {
                    float z0 = i * 10f;
                    Bedroom(deco, furniture, lights, true, z0, 409 + i, bedsides, lies, lootPoints, layoutPoints, 14f, 22f);
                    AnyDoor(doors, new Vector3(-14f, 0f, z0 + 2f - Door / 2f + 0.02f), 0f, -95f, "la chambre " + (409 + i), false);
                }
                BuildWestWing(deco, furniture, lights, lootPoints);

                // Salle des repas : 4 tables rondes dressées (12 places), lustres, cheminée, buffets, la passe des cuisines.
                var seats = new List<Transform>();
                BuildDiningRoom(deco, furniture, lights, seats, layoutPoints);
                Box("Passe des cuisines", furniture, new Vector3(-21.2f, 0.55f, 50f), new Vector3(0.9f, 1.1f, 8f), _steel);
                Box("Ouverture des cuisines", deco, new Vector3(-21.88f, 1.8f, 50f), new Vector3(0.05f, 1.2f, 6f), _black, false);
                for (int k = 0; k < 4; k++)
                    Box("Plat sous cloche", deco, new Vector3(-21.2f, 1.18f, 47.5f + k * 1.6f), new Vector3(0.3f, 0.16f, 0.3f), _steel, false, null, PrimitiveType.Sphere);
                Label3D(deco, "SALLE DES REPAS", new Vector3(-1.88f, 2.6f, 52.2f), 90f, 0.02f, new Color(0.3f, 0.22f, 0.1f));
                var pass = Point(layoutPoints, "Passe des cuisines", W(-20f, 0f, 50f), 90f);
                for (int k = 0; k < 3; k++) lootPoints.Add(new Vector3(-20.5f + k * 2f, 0f, 41f));

                // L'ancienne salle de réunion : la porte du SOUS-SOL, verrouillée pour de bon (cinématique si on la touche).
                BuildBasementDoor(deco, new Vector3(1.9f, 0f, 44f));
                BuildBasementCinematic();

                // Lingerie (occupations debout des clients).
                var spots = new List<Transform>();
                BuildLaundry(deco, furniture, lights, spots, layoutPoints);
                Label3D(deco, "LINGERIE", new Vector3(1.88f, 2.6f, 52.6f), -90f, 0.016f, new Color(0.3f, 0.22f, 0.1f));
                lootPoints.Add(new Vector3(6.5f, 0f, 52.3f));

                // Caméras du couloir (4) : leurs images s'affichent dans la salle de sécurité.
                var lenses = new[]
                {
                    SecurityCam(deco, new Vector3(1.75f, 2.85f, 0.5f), 0f),
                    SecurityCam(deco, new Vector3(-1.75f, 2.85f, 18f), 0f),
                    SecurityCam(deco, new Vector3(1.75f, 2.85f, 34f), 180f),
                    SecurityCam(deco, new Vector3(-1.75f, 2.85f, 58.5f), 180f),
                };
                // Salle de sécurité : mur d'écrans en direct, bureaux, fauteuils, casiers, armoire à clés...
                BuildSecurityRoom(deco, furniture, lights, lenses);
                Label3D(deco, "SÉCURITÉ", new Vector3(1.88f, 2.6f, 58.6f), -90f, 0.016f, new Color(0.5f, 0.05f, 0.05f));
                var guardPost = Point(layoutPoints, "Poste de surveillance", W(7.5f, 0f, 58.3f), 0f);
                var guardSpawns = new[] { Point(layoutPoints, "Garde 1", W(4.5f, 0f, 56.5f), 180f), Point(layoutPoints, "Garde 2", W(9f, 0f, 56.5f), 180f) };

                // Local du générateur (au bout du couloir, à côté de la sécurité).
                BuildGenerator(furniture, deco, new Vector3(0f, 0f, 64f));
                BuildGeneratorRoom(furniture, deco, lights);
                var generatorPoint = Point(layoutPoints, "Devant le générateur", W(0f, 0f, 62.6f), 0f);
                Label3D(deco, "LOCAL TECHNIQUE", new Vector3(0f, 2.6f, 59.88f), 180f, 0.016f, new Color(0.4f, 0.3f, 0.05f));

                // L'alarme (sirène, gyrophares).
                BuildAlarm(deco, new[] { new Vector3(0f, H - 0.1f, 16f), new Vector3(0f, H - 0.1f, 46f), new Vector3(7f, H - 0.1f, 55f) });

                // Plantes et tableaux pour un étage vivant.
                foreach (var z in new[] { 7f, 17f, 27f, 37f })
                    Painting(deco, new Vector3(1.88f, 1.7f, z), -90f, 1f, 0.7f);
                foreach (var z in new[] { 6f, 26f })
                    Plant(deco, new Vector3(-1.5f, 0f, z), 0.8f);

                BuildLayout4(level1, root, ceilings, lights, layoutPoints, bedsides, lies, seats, spots, pass, guardPost, guardSpawns, lootPoints, hidingStart, doors, generatorPoint);
            }

            /// <summary>Rectangles (x0, z0, x1, z1) des pièces de l'étage, pour le sol.</summary>
            static IEnumerable<Vector4> FloorRects()
            {
                yield return new Vector4(-5f, -10f, 5f, 0f);       // arrivée
                yield return new Vector4(-2f, 0f, 2f, 60f);        // couloir
                for (int i = 0; i < 4; i++)
                {
                    yield return new Vector4(-10f, i * 10f, -2f, i * 10f + 10f);
                    yield return new Vector4(2f, i * 10f, 10f, i * 10f + 10f);
                }
                yield return new Vector4(-14f, 0f, -10f, 20f);     // couloir ouest (en 2 morceaux)
                yield return new Vector4(-14f, 20f, -10f, 40f);
                for (int i = 0; i < 4; i++) yield return new Vector4(-22f, i * 10f, -14f, i * 10f + 10f); // 409 à 412
                yield return new Vector4(-22f, -10f, -13.5f, 0f);  // salon des résidents (en 2 morceaux)
                yield return new Vector4(-13.5f, -10f, -5f, 0f);
                yield return new Vector4(-22f, 40f, -12f, 50f);    // salle des repas (en 4 morceaux)
                yield return new Vector4(-12f, 40f, -2f, 50f);
                yield return new Vector4(-22f, 50f, -12f, 60f);
                yield return new Vector4(-12f, 50f, -2f, 60f);
                yield return new Vector4(2f, 48f, 12f, 54f);       // lingerie
                yield return new Vector4(2f, 54f, 12f, 60f);       // sécurité
                yield return new Vector4(-4f, 60f, 4f, 66f);       // générateur
            }
            /// <summary>
            /// Porte du sous-sol, côté couloir : lourde porte d'acier rivetée, barrée de chaînes en croix, gros cadenas,
            /// panneau « SOUS-SOL » et « DÉFENSE D'ENTRER », veilleuse rouge en cage... et du sang qui suinte dessous.
            /// </summary>
            static void BuildBasementDoor(Transform deco, Vector3 at)
            {
                var steelDark = GetMaterial("AcierSombre", new Color(0.16f, 0.17f, 0.18f), 0.55f);
                var rustChain = GetMaterial("ChaineRouillee", new Color(0.2f, 0.13f, 0.09f), 0.6f);
                var warning = GetMaterial("PanneauDanger", new Color(0.85f, 0.65f, 0.05f), 0.4f);
                var redLamp = GetMaterial("VeilleuseRouge", new Color(1f, 0.1f, 0.05f), 0.8f, new Color(4f, 0.25f, 0.1f));
                var seep = GetMaterial("SangSousLaPorte", new Color(0.32f, 0.02f, 0.02f), 0.35f);

                var door = Box("Porte du sous-sol", deco, at + new Vector3(-0.05f, 1.15f, 0f), new Vector3(0.08f, 2.3f, 1.3f), steelDark);
                var basement = door.AddComponent<BasementDoor>();
                basement.audioSource = door.AddComponent<AudioSource>();
                basement.audioSource.playOnAwake = false;
                basement.rattle = HorrorSound("Hits/Hit_Metal");
                Spatial(basement.audioSource, 1f, 12f);
                // Cadre épais et rivets.
                Box("Cadre", deco, at + new Vector3(-0.06f, 2.36f, 0f), new Vector3(0.12f, 0.14f, 1.56f), _steel, false);
                foreach (var dz in new[] { -0.72f, 0.72f })
                    Box("Cadre", deco, at + new Vector3(-0.06f, 1.18f, dz), new Vector3(0.12f, 2.36f, 0.14f), _steel, false);
                for (int i = 0; i < 6; i++)
                foreach (var dz in new[] { -0.55f, 0.55f })
                    Box("Rivet", deco, at + new Vector3(-0.1f, 0.25f + i * 0.38f, dz), Vector3.one * 0.04f, _steel, false, null, PrimitiveType.Sphere);
                Box("Renfort", deco, at + new Vector3(-0.1f, 0.6f, 0f), new Vector3(0.02f, 0.12f, 1.2f), _steel, false);
                Box("Renfort", deco, at + new Vector3(-0.1f, 1.9f, 0f), new Vector3(0.02f, 0.12f, 1.2f), _steel, false);
                // Chaînes en croix et cadenas.
                foreach (var tilt in new[] { 52f, -52f })
                    for (int k = -9; k <= 9; k++)
                    {
                        float d = k * 0.075f;
                        var pos = at + new Vector3(-0.14f, 1.2f + d * Mathf.Cos(tilt * Mathf.Deg2Rad), d * Mathf.Sin(tilt * Mathf.Deg2Rad));
                        var link = k % 2 == 0 ? new Vector3(0.012f, 0.045f, 0.04f) : new Vector3(0.04f, 0.045f, 0.012f);
                        Box("Maillon", deco, pos, link, rustChain, false, new Vector3(tilt, 0f, 0f), PrimitiveType.Capsule);
                    }
                Box("Cadenas", deco, at + new Vector3(-0.18f, 1.12f, 0f), new Vector3(0.06f, 0.14f, 0.12f), _gold, false);
                Box("Anse du cadenas", deco, at + new Vector3(-0.18f, 1.23f, 0f), new Vector3(0.015f, 0.09f, 0.08f), _steel, false, null, PrimitiveType.Capsule);
                // Panneaux.
                Box("Panneau", deco, at + new Vector3(-0.11f, 1.62f, 0f), new Vector3(0.01f, 0.28f, 0.7f), warning, false);
                Label3D(deco, "DÉFENSE D'ENTRER", at + new Vector3(-0.12f, 1.62f, 0f), -90f, 0.008f, new Color(0.05f, 0.03f, 0.02f));
                Label3D(deco, "SOUS-SOL", at + new Vector3(-0.02f, 2.62f, 0f), -90f, 0.02f, new Color(0.55f, 0.04f, 0.04f));
                // Veilleuse rouge en cage au-dessus.
                Box("Veilleuse", deco, at + new Vector3(-0.1f, 2.9f, 0f), new Vector3(0.12f, 0.12f, 0.12f), redLamp, false, null, PrimitiveType.Sphere);
                Box("Cage", deco, at + new Vector3(-0.1f, 2.9f, 0f), new Vector3(0.16f, 0.16f, 0.02f), _steel, false);
                var glow = new GameObject("Lueur rouge (sous-sol)").AddComponent<Light>();
                glow.transform.SetParent(deco, false);
                glow.transform.localPosition = at + new Vector3(-0.35f, 2.8f, 0f);
                glow.type = LightType.Point;
                glow.range = 3.5f;
                glow.intensity = 1.5f;
                glow.color = new Color(1f, 0.08f, 0.04f);
                glow.shadows = LightShadows.None;
                // Le sang qui suinte sous la porte, dans le couloir.
                Box("Sang sous la porte", deco, at + new Vector3(-0.35f, 0.013f, 0.1f), new Vector3(0.6f, 0.002f, 1.1f), seep, false, null, PrimitiveType.Cylinder);
                Box("Coulée de sang", deco, at + new Vector3(-0.75f, 0.014f, -0.15f), new Vector3(0.35f, 0.002f, 0.22f), seep, false, new Vector3(0f, 30f, 0f), PrimitiveType.Cylinder);
            }

            /// <summary>
            /// Lingerie (x 2..12, z 48..54) : carrelage, 4 colonnes lave-linge + sèche-linge (hublots chromés, voyants),
            /// étagère de produits, grand rayonnage de serviettes de couleur, table de pliage, planche à repasser,
            /// chariots à linge, panières, séchoir, linge suspendu au plafond. 6 occupations pour les clients.
            /// </summary>
            static void BuildLaundry(Transform deco, Transform furniture, Transform lights, List<Transform> spots, Transform points)
            {
                var tileA = GetMaterial("CarrelageLingerie", new Color(0.88f, 0.9f, 0.92f), 0.75f);
                var tileB = GetMaterial("CarrelageLingerieBleu", new Color(0.58f, 0.7f, 0.8f), 0.75f);
                var enamel = GetMaterial("EmailMachine", new Color(0.95f, 0.95f, 0.96f), 0.8f);
                var drumGlass = GetMaterial("HublotVerre", new Color(0.15f, 0.22f, 0.3f), 0.97f);
                var panel = GetMaterial("PanneauMachine", new Color(0.12f, 0.13f, 0.15f), 0.6f);
                var ledGreen = GetMaterial("VoyantVert", new Color(0.2f, 1f, 0.3f), 0.8f, new Color(0.4f, 3f, 0.6f));
                var canvas = GetMaterial("ToileChariot", new Color(0.32f, 0.38f, 0.48f), 0.1f);
                var wicker = GetMaterial("Osier", new Color(0.62f, 0.46f, 0.26f), 0.15f);
                Material[] towels =
                {
                    _bedding, GetMaterial("ServietteCreme", new Color(0.93f, 0.86f, 0.7f), 0.05f),
                    GetMaterial("ServietteBleue", new Color(0.6f, 0.75f, 0.88f), 0.05f), GetMaterial("ServietteSauge", new Color(0.66f, 0.76f, 0.62f), 0.05f),
                    GetMaterial("ServietteRose", new Color(0.92f, 0.72f, 0.72f), 0.05f),
                };
                Material[] bottles =
                {
                    GetMaterial("LessiveBleue", new Color(0.1f, 0.35f, 0.85f), 0.7f), GetMaterial("LessiveOrange", new Color(0.95f, 0.45f, 0.08f), 0.7f),
                    GetMaterial("LessiveVerte", new Color(0.15f, 0.7f, 0.35f), 0.7f), _whitePaint,
                };
                var rng = new System.Random(48);

                Checker(deco, 2.1f, 11.9f, 48.1f, 53.9f, 0.6f, tileA, tileB);

                // Mur est : 4 colonnes lave-linge (en bas) + sèche-linge (au-dessus).
                for (int k = 0; k < 4; k++)
                {
                    float z = 48.8f + k * 1.4f;
                    for (int level = 0; level < 2; level++)
                    {
                        float y = level * 0.86f;
                        Box(level == 0 ? "Lave-linge" : "Sèche-linge", furniture, new Vector3(11.5f, y + 0.42f, z), new Vector3(0.72f, 0.84f, 0.76f), enamel);
                        Box("Hublot (chrome)", deco, new Vector3(11.13f, y + 0.38f, z), new Vector3(0.48f, 0.02f, 0.48f), _steel, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                        Box("Hublot (verre)", deco, new Vector3(11.115f, y + 0.38f, z), new Vector3(0.38f, 0.02f, 0.38f), level == 0 ? drumGlass : _black, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                        Box("Panneau de commande", deco, new Vector3(11.135f, y + 0.74f, z), new Vector3(0.01f, 0.12f, 0.7f), panel, false);
                        Box("Bouton", deco, new Vector3(11.125f, y + 0.74f, z + 0.2f), new Vector3(0.07f, 0.02f, 0.07f), _steel, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                        Box("Voyant", deco, new Vector3(11.125f, y + 0.74f, z - 0.22f), Vector3.one * 0.025f, ledGreen, false, null, PrimitiveType.Sphere);
                    }
                    if (k > 0) spots.Add(Point(points, "Lingerie (machines)", W(10.55f, 0f, z), 90f));
                }
                // Étagère de lessives au-dessus des machines.
                Box("Étagère murale", furniture, new Vector3(11.7f, 2.2f, 51f), new Vector3(0.4f, 0.04f, 5.6f), _wood);
                for (int i = 0; i < 14; i++)
                {
                    float h = 0.18f + (float)rng.NextDouble() * 0.12f;
                    Box("Bidon de lessive", deco, new Vector3(11.7f, 2.22f + h / 2f, 48.6f + i * 0.35f), new Vector3(0.14f, h, 0.12f), bottles[rng.Next(bottles.Length)], false,
                        null, i % 3 == 0 ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                }

                // Mur nord : grand rayonnage de serviettes et de draps pliés.
                Box("Rayonnage (fond)", furniture, new Vector3(5.6f, 1.2f, 53.75f), new Vector3(5f, 2.4f, 0.06f), _wood);
                foreach (var x in new[] { 3.15f, 5.6f, 8.05f })
                    Box("Montant", furniture, new Vector3(x, 1.2f, 53.5f), new Vector3(0.06f, 2.4f, 0.5f), _wood);
                for (int s = 0; s < 5; s++)
                {
                    float y = 0.1f + s * 0.52f;
                    Box("Tablette", furniture, new Vector3(5.6f, y, 53.5f), new Vector3(4.9f, 0.04f, 0.5f), _wood);
                    if (s == 4) break;
                    for (float x = 3.45f; x < 7.9f; x += 0.45f)
                    {
                        int pile = 2 + rng.Next(3);
                        var mat = towels[rng.Next(towels.Length)];
                        for (int p = 0; p < pile; p++)
                            Box("Serviette pliée", deco, new Vector3(x, y + 0.06f + p * 0.09f, 53.5f), new Vector3(0.38f, 0.085f, 0.4f), mat, false);
                    }
                }
                spots.Add(Point(points, "Lingerie (rayonnage)", W(5.6f, 0f, 52.8f), 0f));

                // Mur sud : table de pliage, piles de draps, panières.
                Box("Table de pliage", furniture, new Vector3(7.6f, 0.45f, 48.5f), new Vector3(2.6f, 0.9f, 0.75f), _whitePaint);
                Box("Plateau", deco, new Vector3(7.6f, 0.91f, 48.5f), new Vector3(2.7f, 0.03f, 0.8f), _wood, false);
                for (int i = 0; i < 4; i++)
                {
                    var mat = towels[rng.Next(towels.Length)];
                    int pile = 2 + rng.Next(4);
                    for (int p = 0; p < pile; p++)
                        Box("Drap plié", deco, new Vector3(6.6f + i * 0.62f, 0.97f + p * 0.07f, 48.45f), new Vector3(0.5f, 0.065f, 0.45f), mat, false,
                            new Vector3(0f, (float)rng.NextDouble() * 6f - 3f, 0f));
                }
                spots.Add(Point(points, "Lingerie (pliage)", W(7.6f, 0f, 49.3f), 180f));
                foreach (var x in new[] { 5.9f, 9.3f })
                {
                    Box("Panière", furniture, new Vector3(x, 0.22f, 48.5f), new Vector3(0.55f, 0.22f, 0.4f), wicker, true, null, PrimitiveType.Cylinder);
                    Box("Linge en vrac", deco, new Vector3(x, 0.44f, 48.5f), new Vector3(0.5f, 0.16f, 0.36f), towels[rng.Next(towels.Length)], false, null, PrimitiveType.Sphere);
                }

                // Planche à repasser et fer.
                var board = Pivot(deco, "Planche à repasser", new Vector3(4.2f, 0f, 48.65f), 0f);
                Visual(PrimitiveType.Capsule, "Plateau", board, new Vector3(0f, 0.88f, 0f), new Vector3(0.02f, 0.65f, 0.36f), GetMaterial("HousseRepassage", new Color(0.7f, 0.82f, 0.9f), 0.1f), new Vector3(0f, 0f, 90f));
                foreach (var a in new[] { 25f, -25f })
                    Visual(PrimitiveType.Cube, "Pied", board, new Vector3(0f, 0.43f, 0f), new Vector3(0.03f, 0.95f, 0.03f), _steel, new Vector3(0f, 0f, a));
                Visual(PrimitiveType.Cube, "Fer à repasser", board, new Vector3(0.35f, 0.94f, 0f), new Vector3(0.22f, 0.1f, 0.12f), _steel);
                Visual(PrimitiveType.Cube, "Chemise à repasser", board, new Vector3(-0.2f, 0.9f, 0f), new Vector3(0.5f, 0.015f, 0.3f), towels[2]);
                ColliderBox("Planche à repasser (collision)", deco, new Vector3(4.2f, 0.45f, 48.65f), new Vector3(1.4f, 0.9f, 0.4f));
                spots.Add(Point(points, "Lingerie (repassage)", W(4.2f, 0f, 49.3f), 180f));

                // Chariots à linge (cadre inox, sac de toile plein de draps).
                foreach (var p in new[] { new Vector3(3f, 0f, 53.05f), new Vector3(9.3f, 0f, 53.05f) })
                {
                    Box("Chariot (sac)", furniture, p + new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 0.7f, 0.55f), canvas);
                    Box("Chariot (cadre)", deco, p + new Vector3(0f, 0.92f, 0f), new Vector3(0.94f, 0.03f, 0.59f), _steel, false);
                    Box("Draps sales", deco, p + new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 0.2f, 0.48f), towels[rng.Next(towels.Length)], false, null, PrimitiveType.Sphere);
                    foreach (var dx in new[] { -0.4f, 0.4f })
                    foreach (var dz in new[] { -0.22f, 0.22f })
                        Box("Roulette", deco, p + new Vector3(dx, 0.07f, dz), new Vector3(0.08f, 0.03f, 0.08f), _black, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                }

                // Linge suspendu au plafond (assez haut pour passer dessous).
                Box("Corde à linge", deco, new Vector3(6.5f, 2.85f, 50.4f), new Vector3(6.6f, 0.012f, 0.012f), _wood, false);
                for (float x = 3.6f; x < 9.6f; x += 0.75f)
                {
                    var mat = towels[rng.Next(towels.Length)];
                    Box("Linge qui sèche", deco, new Vector3(x, 2.5f, 50.4f), new Vector3(0.55f, 0.7f, 0.015f), mat, false, new Vector3(0f, (float)rng.NextDouble() * 10f - 5f, 0f));
                    Box("Pince", deco, new Vector3(x, 2.86f, 50.4f), new Vector3(0.02f, 0.05f, 0.02f), _wood, false);
                }

                // Éclairage : deux suspensions et une réglette au-dessus des machines.
                Pendant(lights, new Vector3(5f, 0f, 51f), 4f, 8f);
                Pendant(lights, new Vector3(9f, 0f, 51f), 4f, 8f);
                Box("Réglette lumineuse", deco, new Vector3(11.6f, 3.0f, 51f), new Vector3(0.12f, 0.05f, 4.6f), GetMaterial("Reglette", Color.white, 0.5f, new Color(2.5f, 2.6f, 2.8f)), false);
            }

            static void Pendant(Transform parent, Vector3 position, float intensity, float range)
            {
                PackPendant(parent, "Lampe", position, H, 2, 1, intensity, range, false, out _);
            }

            /// <summary>
            /// Salle des repas (x -22..-2, z 40..60) : grand tapis bordé d'or, 4 tables rondes à nappe longue
            /// (assiettes, serviettes pliées, couverts, verres, chandelier et bouquet au centre), chaises en velours,
            /// un lustre de cristal par table, cheminée allumée et miroir au nord, buffets d'argenterie, hautes
            /// fenêtres à rideaux au sud, tableaux et plantes.
            /// </summary>
            static void BuildDiningRoom(Transform deco, Transform furniture, Transform lights, List<Transform> seats, Transform points)
            {
                var darkWood = GetMaterial("AcajouSombre", new Color(0.22f, 0.11f, 0.06f), 0.6f);
                var glass = GetMaterial("VerreACristal", new Color(0.85f, 0.9f, 0.95f, 0.5f), 0.97f);
                var flame = GetMaterial("FlammeBougie", new Color(1f, 0.75f, 0.35f), 0.5f, new Color(4f, 2.2f, 0.8f));
                var crystal = GetMaterial("Cristal", new Color(0.95f, 0.95f, 1f), 0.98f, new Color(0.4f, 0.35f, 0.25f));
                var fire = GetMaterial("FeuDeCheminee", new Color(1f, 0.45f, 0.1f), 0.3f, new Color(5f, 1.6f, 0.3f));
                var mirror = GetMaterial("Miroir", new Color(0.75f, 0.78f, 0.8f), 1f);
                Material[] napkins = { _velvet, GetMaterial("ServietteVerte", new Color(0.15f, 0.35f, 0.25f), 0.2f), GetMaterial("ServietteOr", new Color(0.8f, 0.62f, 0.25f), 0.3f) };
                var rng = new System.Random(404);

                Rug(deco, new Vector3(-12f, 0f, 50f), new Vector2(15.5f, 16.5f), _redCarpet);

                int t = 0;
                foreach (var c in new[] { new Vector3(-16.2f, 0f, 45.4f), new Vector3(-8.2f, 0f, 45.4f), new Vector3(-16.2f, 0f, 54.6f), new Vector3(-8.2f, 0f, 54.6f) })
                {
                    // Table ronde : pied central, plateau, nappe qui tombe presque au sol.
                    Box("Plateau de table", furniture, c + new Vector3(0f, 0.76f, 0f), new Vector3(1.4f, 0.02f, 1.4f), _wood, true, null, PrimitiveType.Cylinder);
                    Box("Pied de table", furniture, c + new Vector3(0f, 0.38f, 0f), new Vector3(0.18f, 0.38f, 0.18f), darkWood, true, null, PrimitiveType.Cylinder);
                    Box("Nappe", deco, c + new Vector3(0f, 0.785f, 0f), new Vector3(1.56f, 0.01f, 1.56f), _bedding, false, null, PrimitiveType.Cylinder);
                    Box("Tombé de nappe", deco, c + new Vector3(0f, 0.5f, 0f), new Vector3(1.52f, 0.28f, 1.52f), _bedding, false, null, PrimitiveType.Cylinder);
                    // Centre de table : chandelier à 3 bougies et petit bouquet.
                    Box("Chandelier", deco, c + new Vector3(0f, 0.92f, 0f), new Vector3(0.05f, 0.13f, 0.05f), _gold, false, null, PrimitiveType.Cylinder);
                    Box("Bras du chandelier", deco, c + new Vector3(0f, 1.05f, 0f), new Vector3(0.32f, 0.02f, 0.03f), _gold, false);
                    foreach (var dx in new[] { -0.15f, 0f, 0.15f })
                    {
                        float h = dx == 0f ? 0.1f : 0.07f;
                        Box("Bougie", deco, c + new Vector3(dx, 1.07f + h, 0f), new Vector3(0.03f, h, 0.03f), _bedding, false, null, PrimitiveType.Cylinder);
                        Box("Flamme", deco, c + new Vector3(dx, 1.08f + h * 2f + 0.02f, 0f), new Vector3(0.022f, 0.04f, 0.022f), flame, false, null, PrimitiveType.Sphere);
                    }
                    Box("Vase", deco, c + new Vector3(0.28f, 0.86f, 0.2f), new Vector3(0.1f, 0.07f, 0.1f), glass, false, null, PrimitiveType.Cylinder);
                    for (int f = 0; f < 5; f++)
                        Box("Fleur", deco, c + new Vector3(0.28f + (float)(rng.NextDouble() - 0.5) * 0.12f, 0.98f + (float)rng.NextDouble() * 0.06f, 0.2f + (float)(rng.NextDouble() - 0.5) * 0.12f),
                            Vector3.one * 0.06f, Pick(_flowers), false, null, PrimitiveType.Sphere);

                    // 3 places autour de la table.
                    float start = t * 30f;
                    for (int k = 0; k < 3; k++)
                    {
                        float a = (start + k * 120f) * Mathf.Deg2Rad;
                        var dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                        var chairPos = c + dir * 1.1f;
                        float facing = Mathf.Atan2(-dir.x, -dir.z) * Mathf.Rad2Deg;
                        VelvetChair(deco, chairPos, facing, darkWood);
                        seats.Add(Point(points, "Place à table", W(chairPos.x, 0f, chairPos.z), facing));
                        // Couvert : assiette, serviette pliée, fourchette, couteau, verre à pied.
                        var place = Pivot(deco, "Couvert", c + dir * 0.5f + new Vector3(0f, 0.79f, 0f), facing);
                        Visual(PrimitiveType.Cylinder, "Assiette", place, Vector3.zero, new Vector3(0.27f, 0.006f, 0.27f), _whitePaint);
                        Visual(PrimitiveType.Cylinder, "Liseré", place, new Vector3(0f, 0.002f, 0f), new Vector3(0.28f, 0.004f, 0.28f), _gold);
                        Visual(PrimitiveType.Cube, "Serviette pliée", place, new Vector3(0f, 0.04f, 0f), new Vector3(0.09f, 0.08f, 0.04f), napkins[t % napkins.Length], new Vector3(0f, 45f, 0f));
                        Visual(PrimitiveType.Cube, "Fourchette", place, new Vector3(-0.19f, 0.004f, 0f), new Vector3(0.018f, 0.004f, 0.19f), _steel);
                        Visual(PrimitiveType.Cube, "Couteau", place, new Vector3(0.19f, 0.004f, 0f), new Vector3(0.018f, 0.004f, 0.2f), _steel);
                        Visual(PrimitiveType.Cylinder, "Pied du verre", place, new Vector3(0.17f, 0.05f, 0.17f), new Vector3(0.012f, 0.05f, 0.012f), glass);
                        Visual(PrimitiveType.Sphere, "Verre", place, new Vector3(0.17f, 0.13f, 0.17f), new Vector3(0.07f, 0.08f, 0.07f), glass);
                    }

                    // Lustre de cristal au-dessus de la table.
                    var chand = Pivot(lights, "Lustre", c + new Vector3(0f, H - 0.95f, 0f), t * 15f);
                    Visual(PrimitiveType.Cylinder, "Chaîne", chand, new Vector3(0f, 0.6f, 0f), new Vector3(0.02f, 0.35f, 0.02f), _gold);
                    Visual(PrimitiveType.Sphere, "Cœur du lustre", chand, Vector3.zero, new Vector3(0.18f, 0.24f, 0.18f), _gold);
                    Visual(PrimitiveType.Cylinder, "Couronne", chand, new Vector3(0f, -0.05f, 0f), new Vector3(0.8f, 0.012f, 0.8f), _gold);
                    for (int k = 0; k < 8; k++)
                    {
                        float a = k * 45f * Mathf.Deg2Rad;
                        var p = new Vector3(Mathf.Sin(a) * 0.4f, 0f, Mathf.Cos(a) * 0.4f);
                        Visual(PrimitiveType.Cylinder, "Bougie du lustre", chand, p + new Vector3(0f, 0.04f, 0f), new Vector3(0.035f, 0.05f, 0.035f), _bedding);
                        Visual(PrimitiveType.Sphere, "Ampoule flamme", chand, p + new Vector3(0f, 0.12f, 0f), new Vector3(0.04f, 0.06f, 0.04f), flame);
                        Visual(PrimitiveType.Sphere, "Pampille", chand, p * 1.1f + new Vector3(0f, -0.14f, 0f), new Vector3(0.035f, 0.07f, 0.035f), crystal);
                        Visual(PrimitiveType.Sphere, "Pampille", chand, p * 0.6f + new Vector3(0f, -0.24f, 0f), new Vector3(0.03f, 0.06f, 0.03f), crystal);
                    }
                    Visual(PrimitiveType.Sphere, "Goutte de cristal", chand, new Vector3(0f, -0.35f, 0f), new Vector3(0.07f, 0.12f, 0.07f), crystal);
                    PointLight(chand, "Lumière du lustre", new Vector3(0f, -0.45f, 0f), new Color(1f, 0.8f, 0.55f), 7f, 10f, false);
                    t++;
                }

                // Cheminée au nord (feu allumé), miroir doré au-dessus, deux appliques.
                var fp = new Vector3(-12f, 0f, 59.65f);
                Box("Cheminée (manteau)", furniture, fp + new Vector3(0f, 0.65f, 0f), new Vector3(2.2f, 1.3f, 0.5f), _marble);
                Box("Tablette de cheminée", deco, fp + new Vector3(0f, 1.34f, -0.05f), new Vector3(2.4f, 0.08f, 0.62f), _marble, false);
                Box("Foyer", deco, fp + new Vector3(0f, 0.45f, -0.2f), new Vector3(1.2f, 0.85f, 0.14f), _black, false);
                foreach (var dx in new[] { -0.25f, 0.25f })
                    Box("Bûche", deco, fp + new Vector3(dx, 0.1f, -0.25f), new Vector3(0.1f, 0.3f, 0.1f), darkWood, false, new Vector3(0f, 0f, 90f + dx * 40f), PrimitiveType.Cylinder);
                foreach (var dx in new[] { -0.2f, 0.05f, 0.25f })
                    Box("Flamme", deco, fp + new Vector3(dx, 0.3f, -0.27f), new Vector3(0.14f, 0.24f, 0.08f), fire, false, null, PrimitiveType.Sphere);
                Box("Pare-feu", deco, fp + new Vector3(0f, 0.3f, -0.4f), new Vector3(1.3f, 0.6f, 0.01f), _black, false);
                var fireLight = PointLight(deco, "Feu de cheminée", fp + new Vector3(0f, 0.5f, -0.8f), new Color(1f, 0.55f, 0.2f), 2.5f, 7f, false);
                var flicker = fireLight.gameObject.AddComponent<FlickeringLight>();
                flicker.baseIntensity = 2.5f;
                flicker.flickerAmount = 0.25f;
                flicker.flickerSpeed = 5f;
                flicker.blackoutChance = 0f;
                Box("Cadre du miroir", deco, fp + new Vector3(0f, 2.2f, 0.18f), new Vector3(1.6f, 1.1f, 0.05f), _gold, false);
                Box("Miroir", deco, fp + new Vector3(0f, 2.2f, 0.15f), new Vector3(1.4f, 0.9f, 0.02f), mirror, false);
                foreach (var dx in new[] { -0.9f, 0.9f })
                {
                    Box("Chandelier de cheminée", deco, fp + new Vector3(dx, 1.5f, -0.05f), new Vector3(0.05f, 0.12f, 0.05f), _gold, false, null, PrimitiveType.Cylinder);
                    Box("Flamme", deco, fp + new Vector3(dx, 1.67f, -0.05f), new Vector3(0.025f, 0.045f, 0.025f), flame, false, null, PrimitiveType.Sphere);
                }
                PackSconce(lights, new Vector3(-14.6f, 2f, 59.88f), 180f, 2, 0.8f, 4f);
                PackSconce(lights, new Vector3(-9.4f, 2f, 59.88f), 180f, 2, 0.8f, 4f);

                // Buffets d'argenterie contre le mur est.
                foreach (var z in new[] { 43.4f, 56.6f })
                {
                    Box("Buffet", furniture, new Vector3(-2.45f, 0.45f, z), new Vector3(0.6f, 0.9f, 2.6f), darkWood);
                    Box("Dessus de buffet", deco, new Vector3(-2.45f, 0.915f, z), new Vector3(0.66f, 0.03f, 2.7f), _marble, false);
                    foreach (var dz in new[] { -0.65f, 0.65f })
                        Box("Porte de buffet", deco, new Vector3(-2.76f, 0.45f, z + dz), new Vector3(0.02f, 0.7f, 1.1f), _wainscot, false);
                    for (int k = 0; k < 3; k++)
                    {
                        var dish = new Vector3(-2.45f, 0.93f, z - 0.8f + k * 0.8f);
                        Box("Plat d'argent", deco, dish + new Vector3(0f, 0.01f, 0f), new Vector3(0.4f, 0.01f, 0.4f), _steel, false, null, PrimitiveType.Cylinder);
                        Box("Cloche d'argent", deco, dish + new Vector3(0f, 0.08f, 0f), new Vector3(0.32f, 0.16f, 0.32f), _steel, false, null, PrimitiveType.Sphere);
                    }
                    for (int k = 0; k < 3; k++)
                        Box("Bouteille", deco, new Vector3(-2.35f, 1.08f, z + 1.05f - k * 0.1f), new Vector3(0.07f, 0.13f, 0.07f), Pick(_bottles), false, null, PrimitiveType.Cylinder);
                    Painting(deco, new Vector3(-2.12f, 1.95f, z), -90f, 1.4f, 0.9f);
                }

                // Hautes fenêtres à rideaux de velours au sud (la nuit dehors).
                foreach (var x in new[] { -18f, -12f, -6f })
                    Window(deco, new Vector3(x, 1.65f, 40f), 0f, 1.3f, 2.1f, true);
                // Tableaux à l'ouest (de part et d'autre de la passe), plantes dans les coins.
                Painting(deco, new Vector3(-21.88f, 1.8f, 42.6f), 90f, 1.2f, 1.5f);
                Painting(deco, new Vector3(-21.88f, 1.8f, 57.4f), 90f, 1.2f, 1.5f);
                Plant(deco, new Vector3(-21.3f, 0f, 59.3f), 1.1f);
                Plant(deco, new Vector3(-2.8f, 0f, 59.3f), 1.1f);
                Plant(deco, new Vector3(-2.8f, 0f, 40.7f), 1.1f);
            }

            /// <summary>Chaise de salle à manger capitonnée (velours rouge, bois sombre), sans collision.</summary>
            /// <summary>
            /// Aile ouest : salon des résidents (x -22..-5, z -10..0, porte depuis l'arrivée) avec canapés, fauteuils,
            /// bibliothèque, table de jeu, armoires et coffres ; couloir ouest (x -14..-10, z 0..40) qui dessert les
            /// chambres 409 à 412 et remonte jusqu'à la salle des repas.
            /// </summary>
            static void BuildWestWing(Transform deco, Transform furniture, Transform lights, List<Vector3> lootPoints)
            {
                var darkWood = GetMaterial("AcajouSombre", new Color(0.22f, 0.11f, 0.06f), 0.6f);
                var felt = GetMaterial("TapisDeJeu", new Color(0.08f, 0.3f, 0.15f), 0.1f);

                // --- Salon des résidents ---
                Rug(deco, new Vector3(-16.5f, 0f, -5f), new Vector2(7f, 5.6f), _redCarpet);
                Sofa(furniture, new Vector3(-16.5f, 0f, -7.6f), 0f);
                Sofa(furniture, new Vector3(-16.5f, 0f, -2.4f), 180f);
                Armchair(furniture, new Vector3(-19.6f, 0f, -5f), 90f);
                Box("Table basse", furniture, new Vector3(-16.5f, 0.22f, -5f), new Vector3(1.6f, 0.44f, 0.9f), darkWood);
                Box("Journal", deco, new Vector3(-16.8f, 0.45f, -5.1f), new Vector3(0.4f, 0.01f, 0.3f), _bedding, false, new Vector3(0f, 20f, 0f));
                Bookshelf(furniture, new Vector3(-21.75f, 0f, -5f), 3.2f, 90f);
                Label3D(deco, "SALON DES RÉSIDENTS", new Vector3(-4.88f, 2.45f, -6.7f), 90f, 0.016f, new Color(0.3f, 0.22f, 0.1f));

                // Table de jeu (cartes en cours) près de la fenêtre est du salon.
                var table = new Vector3(-9f, 0f, -3.2f);
                Box("Table de jeu", furniture, table + new Vector3(0f, 0.74f, 0f), new Vector3(1.1f, 0.04f, 1.1f), darkWood);
                Box("Pied de la table de jeu", furniture, table + new Vector3(0f, 0.36f, 0f), new Vector3(0.14f, 0.72f, 0.14f), darkWood);
                Box("Tapis de jeu", deco, table + new Vector3(0f, 0.765f, 0f), new Vector3(0.95f, 0.01f, 0.95f), felt, false);
                for (int k = 0; k < 5; k++)
                    Box("Carte à jouer", deco, table + new Vector3(-0.25f + k * 0.12f, 0.775f, 0.05f * (k % 2)), new Vector3(0.07f, 0.003f, 0.1f), _bedding, false, new Vector3(0f, k * 17f, 0f));
                foreach (var f in new[] { 0f, 90f, 180f, 270f })
                {
                    float a = f * Mathf.Deg2Rad;
                    DiningChair(deco, table - new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.8f, f);
                }

                // Cachettes et coffres.
                Wardrobe(furniture, "le vestiaire du salon", new Vector3(-20.3f, 0f, -9.65f), 0f);
                Wardrobe(furniture, "l'armoire à jeux du salon", new Vector3(-9.5f, 0f, -9.65f), 0f);
                Container(furniture, ContainerKind.Coffre, new Vector3(-21.4f, 0f, -1f), 90f);
                Container(furniture, ContainerKind.Malle, new Vector3(-13.2f, 0f, -9.5f), 0f);
                Container(furniture, ContainerKind.CoffreFort, new Vector3(-5.6f, 0f, -0.6f), 180f);
                Plant(deco, new Vector3(-6f, 0f, -9.3f), 0.9f);
                Plant(deco, new Vector3(-21.3f, 0f, -9.2f), 0.8f);
                Painting(deco, new Vector3(-16.5f, 1.8f, -9.88f), 0f, 1.6f, 1f);
                Painting(deco, new Vector3(-17f, 1.8f, -0.12f), 180f, 1.2f, 0.8f);
                Pendant(lights, new Vector3(-16.5f, 0f, -5f), 7f, 10f);
                Pendant(lights, new Vector3(-9f, 0f, -4f), 6f, 9f);
                lootPoints.Add(new Vector3(-16.2f, 0.45f, -4.8f));
                lootPoints.Add(new Vector3(-9f, 0.77f, -3.2f));
                lootPoints.Add(new Vector3(-11f, 0f, -7.5f));

                // --- Couloir ouest ---
                Box("Tapis du couloir ouest", deco, new Vector3(-12f, 0.012f, 20f), new Vector3(2.2f, 0.02f, 39f), _redCarpet, false);
                for (float z = 4f; z <= 37f; z += 8f) Pendant(lights, new Vector3(-12f, 0f, z), 4.5f, 9f);
                foreach (var z in new[] { 7f, 17f, 27f, 37f })
                    Painting(deco, new Vector3(-10.12f, 1.7f, z), -90f, 1f, 0.7f);
                foreach (var z in new[] { 8f, 28f })
                    Plant(deco, new Vector3(-10.5f, 0f, z), 0.8f);
                Box("Console", furniture, new Vector3(-10.3f, 0.4f, 17f), new Vector3(0.5f, 0.8f, 1.4f), darkWood);
                Container(furniture, ContainerKind.Valise, new Vector3(-10.5f, 0f, 22.2f), -90f);
                lootPoints.Add(new Vector3(-10.3f, 0.81f, 17f));
            }

            static void VelvetChair(Transform parent, Vector3 position, float facing, Material wood)
            {
                var root = Pivot(parent, "Chaise en velours", position, facing);
                Visual(PrimitiveType.Cube, "Assise", root, new Vector3(0f, 0.44f, 0f), new Vector3(0.46f, 0.05f, 0.46f), wood);
                Visual(PrimitiveType.Cube, "Coussin", root, new Vector3(0f, 0.48f, 0.01f), new Vector3(0.42f, 0.05f, 0.42f), _velvet);
                Visual(PrimitiveType.Cube, "Dossier", root, new Vector3(0f, 0.85f, -0.21f), new Vector3(0.44f, 0.72f, 0.05f), wood);
                Visual(PrimitiveType.Cube, "Dossier capitonné", root, new Vector3(0f, 0.86f, -0.18f), new Vector3(0.36f, 0.6f, 0.02f), _velvet);
                Visual(PrimitiveType.Capsule, "Fronton", root, new Vector3(0f, 1.22f, -0.21f), new Vector3(0.06f, 0.24f, 0.06f), wood, new Vector3(0f, 0f, 90f));
                foreach (var x in new[] { -0.19f, 0.19f })
                foreach (var z in new[] { -0.19f, 0.19f })
                    Visual(PrimitiveType.Cube, "Pied", root, new Vector3(x, 0.21f, z), new Vector3(0.045f, 0.42f, 0.045f), wood);
            }

            /// <summary>Chaise de salle à manger sans collision (les clients s'y assoient).</summary>
            static void DiningChair(Transform parent, Vector3 position, float facing)
            {
                var root = Pivot(parent, "Chaise", position, facing);
                Visual(PrimitiveType.Cube, "Assise", root, new Vector3(0f, 0.45f, 0f), new Vector3(0.45f, 0.06f, 0.45f), _wood);
                Visual(PrimitiveType.Cube, "Dossier", root, new Vector3(0f, 0.75f, -0.21f), new Vector3(0.45f, 0.6f, 0.05f), _wood);
                foreach (var x in new[] { -0.19f, 0.19f })
                foreach (var z in new[] { -0.19f, 0.19f })
                    Visual(PrimitiveType.Cube, "Pied", root, new Vector3(x, 0.22f, z), new Vector3(0.04f, 0.44f, 0.04f), _wood);
            }

            /// <summary>
            /// Chambre de client : lit (on peut se glisser dessous), placard (cachette), table de nuit, bureau,
            /// 2 coffres (où sont cachés les bouts de carte), une lampe vive. Porte ouverte sur le couloir.
            /// </summary>
            static void Bedroom(Transform deco, Transform furniture, Transform lights, bool west, float z0, int number,
                List<Transform> bedsides, List<Transform> lies, List<Vector3> lootPoints, Transform points, float innerX = 2f, float outerX = 10f)
            {
                float s = west ? -1f : 1f;               // côté (-1 ouest, +1 est)
                float outer = outerX * s, inner = innerX * s;   // mur du fond, mur du couloir
                float zc = z0 + 5f;
                // Lit : tête contre le mur du fond.
                var bedCenter = new Vector3(outer - s * 1.15f, 0f, zc + 1.6f);
                var bed = Box("Lit", furniture, bedCenter + new Vector3(0f, 0.32f, 0f), new Vector3(2.1f, 0.25f, 1.5f), _wood);
                Box("Matelas", deco, bedCenter + new Vector3(0f, 0.5f, 0f), new Vector3(2f, 0.14f, 1.42f), _bedding, false);
                Box("Couverture", deco, bedCenter + new Vector3(-s * 0.3f, 0.58f, 0f), new Vector3(1.4f, 0.04f, 1.46f), Pick(_palette), false);
                Box("Oreiller", deco, bedCenter + new Vector3(s * 0.75f, 0.62f, 0f), new Vector3(0.35f, 0.12f, 1f), _bedding, false);
                Box("Tête de lit", deco, new Vector3(outer - s * 0.08f, 0.8f, zc + 1.6f), new Vector3(0.1f, 1.1f, 1.6f), _wood, false);
                foreach (var dx in new[] { -0.95f, 0.95f })
                foreach (var dz in new[] { -0.65f, 0.65f })
                    Box("Pied de lit", deco, bedCenter + new Vector3(dx, 0.1f, dz), new Vector3(0.08f, 0.2f, 0.08f), _wood, false);
                // Le collider du lit ne couvre que le cadre (sous le lit, on peut se glisser).
                bed.GetComponent<BoxCollider>().center = new Vector3(0f, 0.6f, 0f);
                var spot = bed.AddComponent<HidingSpot>();
                spot.spotName = "sous le lit";
                spot.prompt = "Se glisser sous le lit";
                var bedRoot = Pivot(furniture, "Sous le lit", bedCenter, west ? 90f : -90f);
                spot.hidePoint = Marker(bedRoot, "Dessous", new Vector3(0f, 0f, 0f));
                spot.viewPoint = Marker(bedRoot, "Vue (ras du sol)", new Vector3(0f, 0.18f, 1.1f));
                spot.exitPoint = Marker(bedRoot, "Sortie", new Vector3(0f, 0f, 1.7f));
                HidingSpots.Add(spot);

                // Où dort le client : les pieds au bout du matelas, la tête vers l'oreiller (le mur du fond).
                lies.Add(Point(points, "Couché " + number, W(bedCenter.x - s * 0.95f, 0.58f, bedCenter.z), west ? -90f : 90f));
                bedsides.Add(Point(points, "Lit " + number, W(bedCenter.x - s * 1.6f, 0f, bedCenter.z - 1.1f), west ? -90f : 90f));

                // Table de nuit et lampe, placard (cachette), bureau, tapis, tableau.
                Box("Table de nuit", furniture, new Vector3(outer - s * 0.35f, 0.3f, zc + 0.3f), new Vector3(0.5f, 0.6f, 0.5f), _wood);
                PackTableLamp(lights, new Vector3(outer - s * 0.35f, 0.6f, zc + 0.3f), west ? 90f : -90f, number, 1, 1.2f, 4f);
                Wardrobe(furniture, "le placard de la " + number, new Vector3(outer - s * 1.4f, 0f, z0 + 9.55f), 180f);
                Box("Bureau", furniture, new Vector3(inner + s * 2.2f, 0.4f, z0 + 9.4f), new Vector3(1.4f, 0.8f, 0.7f), _wood);
                Rug(deco, new Vector3((outer + inner) / 2f, 0f, zc), new Vector2(3f, 2.2f), Pick(_palette));
                Painting(deco, new Vector3(outer - s * 0.12f, 1.9f, zc - 2f), west ? 90f : -90f, 0.9f, 0.6f);
                Label3D(deco, number.ToString(), new Vector3(inner - s * 0.12f, 2.35f, z0 + 3.4f), west ? 90f : -90f, 0.016f, new Color(0.25f, 0.18f, 0.08f)); // côté couloir
                // Deux coffres : c'est là que sont cachés les bouts de carte.
                Container(furniture, ContainerKind.Valise, new Vector3(outer - s * 2.6f, 0f, z0 + 0.6f), 0f);
                Container(furniture, ContainerKind.Malle, new Vector3(inner + s * 0.6f, 0f, z0 + 8.5f), west ? -90f : 90f);
                Pendant(lights, new Vector3((outer + inner) / 2f, 0f, zc - 2f), 6f, 9f);
                Pendant(lights, new Vector3((outer + inner) / 2f, 0f, zc + 2.5f), 5f, 8f);
                DressBedroom4(deco, furniture, s, outer, inner, z0, bedCenter);
                lootPoints.Add(new Vector3(inner + s * 2.2f, 0.81f, z0 + 9.4f));
                lootPoints.Add(new Vector3((outer + inner) / 2f, 0f, zc - 2.5f));
            }

            /// <summary>
            /// Salle de sécurité (x 2..12, z 54..60) : mur de 6 écrans (4 en direct sur les caméras du couloir),
            /// grand bureau avec claviers, deuxième bureau d'angle avec radio et registre, deux fauteuils,
            /// casiers, armoire à clés, plan de l'étage, horloge, fontaine à eau, lampe de bureau.
            /// </summary>
            static void BuildSecurityRoom(Transform deco, Transform furniture, Transform lights, Transform[] lenses)
            {
                var screenFrame = GetMaterial("CadreEcran", new Color(0.06f, 0.06f, 0.07f), 0.5f);
                var screenMat = GetMaterial("EcranCamera", new Color(0.3f, 0.45f, 0.4f), 0.8f, new Color(0.25f, 0.6f, 0.45f));
                var staticScreen = GetMaterial("EcranPlanEtage", new Color(0.1f, 0.2f, 0.35f), 0.8f, new Color(0.15f, 0.3f, 0.55f));
                var darkMetal = GetMaterial("MetalSombre", new Color(0.22f, 0.24f, 0.27f), 0.55f);

                // Grand bureau contre le mur du fond, plateau sombre, caissons.
                Box("Bureau de surveillance", furniture, new Vector3(7.3f, 0.38f, 59.45f), new Vector3(5.6f, 0.76f, 0.9f), darkMetal);
                Box("Plateau", deco, new Vector3(7.3f, 0.775f, 59.4f), new Vector3(5.7f, 0.03f, 1f), _black, false);
                foreach (var x in new[] { 5.4f, 7.3f, 9.2f })
                {
                    Box("Clavier", deco, new Vector3(x, 0.8f, 59.1f), new Vector3(0.45f, 0.02f, 0.15f), _black, false);
                    Box("Souris", deco, new Vector3(x + 0.32f, 0.8f, 59.1f), new Vector3(0.06f, 0.02f, 0.1f), _black, false);
                }
                Box("Mug de café", deco, new Vector3(8.4f, 0.84f, 59.5f), new Vector3(0.08f, 0.1f, 0.08f), _whitePaint, false, null, PrimitiveType.Cylinder);
                Box("Registre", deco, new Vector3(6.3f, 0.8f, 59.5f), new Vector3(0.35f, 0.03f, 0.25f), GetMaterial("Registre", new Color(0.35f, 0.12f, 0.08f), 0.3f), false, new Vector3(0f, 12f, 0f));
                PackTableLamp(lights, new Vector3(4.8f, 0.79f, 59.6f), 180f, 3, 2, 1.2f, 3.5f);

                // Mur d'écrans : 2 rangées de 3. Les 4 premiers montrent les caméras en direct.
                var screens = new List<Renderer>();
                for (int row = 0; row < 2; row++)
                for (int col = 0; col < 3; col++)
                {
                    var c = new Vector3(5.6f + col * 1.7f, 1.35f + row * 0.85f, 59.86f);
                    Box("Cadre d'écran", deco, c + new Vector3(0f, 0f, 0.02f), new Vector3(1.55f, 0.78f, 0.06f), screenFrame, false);
                    int index = row * 3 + col;
                    var s = Box("Écran", deco, c, new Vector3(1.42f, 0.66f, 0.02f), index < 4 ? screenMat : staticScreen, false);
                    s.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    s.isStatic = false;
                    if (index < 4) screens.Add(s.GetComponent<Renderer>());
                    Label3D(deco, index < 4 ? $"CAM {index + 1}" : (index == 4 ? "PLAN 4e" : "GÉNÉRATEUR"), c + new Vector3(-0.55f, 0.27f, -0.02f), 180f, 0.006f, new Color(0.7f, 1f, 0.75f));
                }

                // Bureau d'angle (radio, talkies en charge) et deux fauteuils de bureau.
                Box("Bureau d'angle", furniture, new Vector3(11.45f, 0.38f, 56.8f), new Vector3(0.9f, 0.76f, 3f), darkMetal);
                Box("Radio", deco, new Vector3(11.45f, 0.9f, 57.6f), new Vector3(0.35f, 0.22f, 0.25f), _black, false);
                Box("Antenne", deco, new Vector3(11.55f, 1.15f, 57.6f), new Vector3(0.015f, 0.3f, 0.015f), _black, false);
                for (int k = 0; k < 3; k++)
                    Box("Talkie en charge", deco, new Vector3(11.4f, 0.88f, 55.8f + k * 0.18f), new Vector3(0.06f, 0.18f, 0.04f), _black, false);
                foreach (var x in new[] { 6.2f, 8.6f })
                {
                    var chair = Pivot(deco, "Fauteuil de bureau", new Vector3(x, 0f, 58.4f), 0f);
                    Visual(PrimitiveType.Cylinder, "Pied", chair, new Vector3(0f, 0.25f, 0f), new Vector3(0.06f, 0.25f, 0.06f), _metal);
                    Visual(PrimitiveType.Cylinder, "Base", chair, new Vector3(0f, 0.04f, 0f), new Vector3(0.55f, 0.03f, 0.55f), _black);
                    Visual(PrimitiveType.Cube, "Assise", chair, new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 0.08f, 0.5f), _black);
                    Visual(PrimitiveType.Cube, "Dossier", chair, new Vector3(0f, 0.9f, -0.24f), new Vector3(0.48f, 0.7f, 0.07f), _black);
                }

                // Casiers, armoire à clés, plan de l'étage, horloge, fontaine à eau.
                for (int k = 0; k < 4; k++)
                {
                    Box("Casier", furniture, new Vector3(3.6f + k * 0.62f, 1f, 54.4f), new Vector3(0.58f, 2f, 0.55f), darkMetal);
                    for (int v = 0; v < 3; v++)
                        Box("Aération", deco, new Vector3(3.6f + k * 0.62f, 1.6f + v * 0.06f, 54.69f), new Vector3(0.3f, 0.015f, 0.01f), _black, false);
                }
                Box("Armoire à clés", deco, new Vector3(11.93f, 1.7f, 55.2f), new Vector3(0.06f, 0.6f, 0.5f), _wood, false);
                for (int k = 0; k < 8; k++)
                    Box("Clé", deco, new Vector3(11.88f, 1.55f + (k / 4) * 0.25f, 55.02f + (k % 4) * 0.12f), new Vector3(0.01f, 0.07f, 0.025f), _gold, false);
                Box("Plan de l'étage", deco, new Vector3(2.12f, 1.6f, 55.4f), new Vector3(0.02f, 0.9f, 1.3f), GetMaterial("PlanEtage", new Color(0.88f, 0.86f, 0.78f), 0.2f), false);
                for (int k = 0; k < 4; k++)
                    Box("Chambres (plan)", deco, new Vector3(2.14f, 1.4f + (k % 2) * 0.35f, 54.95f + (k / 2) * 0.55f), new Vector3(0.01f, 0.25f, 0.4f), GetMaterial("PlanTrait", new Color(0.2f, 0.25f, 0.5f), 0.2f), false);
                Box("Horloge", deco, new Vector3(9.8f, 2.6f, 59.9f), new Vector3(0.4f, 0.03f, 0.4f), _whitePaint, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                Box("Fontaine à eau", furniture, new Vector3(11.4f, 0.55f, 54.6f), new Vector3(0.4f, 1.1f, 0.4f), _whitePaint);
                Box("Bonbonne", deco, new Vector3(11.4f, 1.3f, 54.6f), new Vector3(0.3f, 0.4f, 0.3f), _window, false, null, PrimitiveType.Cylinder);
                Pendant(lights, new Vector3(7f, 0f, 56.5f), 5f, 8f);
                Pendant(lights, new Vector3(4f, 0f, 57f), 3.5f, 6f);

                // Écrans en direct : une caméra de rendu sur chaque objectif du couloir.
                var feeds = new List<Camera>();
                foreach (var lens in lenses)
                {
                    if (lens == null) continue;
                    var go = new GameObject("Rendu vers la sécurité");
                    go.transform.SetParent(lens, false);
                    var feed = go.AddComponent<Camera>();
                    feed.enabled = false;
                    feed.fieldOfView = 75f;
                    feed.nearClipPlane = 0.1f;
                    feed.farClipPlane = 30f;
                    feeds.Add(feed);
                }
                var monitorsRoot = Pivot(deco, "Écrans de surveillance", new Vector3(7.3f, 1.6f, 59f), 0f);
                var monitors = monitorsRoot.gameObject.AddComponent<SecurityMonitors>();
                monitors.feeds = feeds.ToArray();
                monitors.screens = screens.ToArray();
            }

            /// <summary>Générateur : gros caisson, grille, levier rouge, voyants verts, ronronnement.</summary>
            /// <summary>
            /// Comble le haut d'une ouverture de porte (de 2,3 m au plafond) : mur, moulure épaisse en bois,
            /// imposte vitrée éclairée de l'intérieur, petits croisillons dorés. « alongX » : mur orienté selon x.
            /// </summary>
            static void Transom(Transform parent, Vector3 center, bool alongX, float width)
            {
                var glass = GetMaterial("ImposteVitree", new Color(0.95f, 0.85f, 0.6f), 0.9f, new Color(0.7f, 0.5f, 0.22f));
                Vector3 Size(float length, float height, float depth) => alongX ? new Vector3(length, height, depth) : new Vector3(depth, height, length);
                Vector3 Along(float d) => alongX ? new Vector3(d, 0f, 0f) : new Vector3(0f, 0f, d);
                const float doorTop = 2.3f;
                Box("Mur au-dessus de la porte", parent, center + new Vector3(0f, (doorTop + H) / 2f, 0f), Size(width + 0.28f, H - doorTop, T), _brightWall);
                Box("Linteau mouluré", parent, center + new Vector3(0f, doorTop + 0.07f, 0f), Size(width + 0.42f, 0.14f, T + 0.14f), _wainscot, false);
                Box("Corniche", parent, center + new Vector3(0f, doorTop + 0.17f, 0f), Size(width + 0.52f, 0.06f, T + 0.2f), _wainscot, false);
                Box("Imposte (cadre)", parent, center + new Vector3(0f, 2.78f, 0f), Size(width - 0.14f, 0.5f, T + 0.06f), _wainscot, false);
                Box("Imposte (vitre)", parent, center + new Vector3(0f, 2.78f, 0f), Size(width - 0.3f, 0.36f, T + 0.08f), glass, false);
                foreach (var d in new[] { -0.32f, 0f, 0.32f })
                    Box("Croisillon", parent, center + new Vector3(0f, 2.78f, 0f) + Along(d), Size(0.025f, 0.36f, T + 0.1f), _gold, false);
                Box("Croisillon", parent, center + new Vector3(0f, 2.78f, 0f), Size(width - 0.3f, 0.025f, T + 0.1f), _gold, false);
            }

            /// <summary>
            /// Local technique (x -4..4, z 60..66) : sol en béton avec bandes de danger, murs en panneaux gris,
            /// le groupe électrogène sur son châssis (radiateur, pot d'échappement jusqu'au plafond, réservoir),
            /// câbles vers l'armoire électrique, établi et outils, fûts d'huile, extincteur, réglettes en cage.
            /// </summary>
            static void BuildGeneratorRoom(Transform furniture, Transform deco, Transform lights)
            {
                var concrete = GetMaterial("BetonLocal", new Color(0.42f, 0.42f, 0.41f), 0.3f);
                var panel = GetMaterial("PanneauGris", new Color(0.55f, 0.57f, 0.58f), 0.35f);
                var hazardY = GetMaterial("DangerJaune", new Color(0.95f, 0.75f, 0.05f), 0.4f);
                var red = GetMaterial("RougeExtincteur", new Color(0.75f, 0.06f, 0.05f), 0.6f);
                var drum = GetMaterial("FutBleu", new Color(0.1f, 0.25f, 0.55f), 0.45f);
                var cable = GetMaterial("Cable", new Color(0.05f, 0.05f, 0.05f), 0.5f);
                var tube = GetMaterial("Reglette", Color.white, 0.5f, new Color(2.5f, 2.6f, 2.8f));
                var greenLed = GetMaterial("VoyantVert", new Color(0.2f, 1f, 0.3f), 0.8f, new Color(0.4f, 3f, 0.6f));

                // Sol béton + bandes jaunes et noires autour du groupe.
                Box("Sol en béton", deco, new Vector3(0f, 0.008f, 63f), new Vector3(7.8f, 0.016f, 5.8f), concrete, false);
                for (int i = 0; i < 18; i++)
                {
                    float x = -1.7f + i * 0.2f;
                    var m = i % 2 == 0 ? hazardY : _black;
                    Box("Bande de danger", deco, new Vector3(x, 0.018f, 62.9f), new Vector3(0.2f, 0.004f, 0.12f), m, false);
                    Box("Bande de danger", deco, new Vector3(x, 0.018f, 65.6f), new Vector3(0.2f, 0.004f, 0.12f), m, false);
                }
                // Murs habillés de panneaux gris rivetés (soubassement) et peinture grise au-dessus.
                foreach (var (pos, size) in new[]
                         {
                             (new Vector3(-3.88f, 1.6f, 63f), new Vector3(0.04f, 3.2f, 5.8f)), (new Vector3(3.88f, 1.6f, 63f), new Vector3(0.04f, 3.2f, 5.8f)),
                             (new Vector3(0f, 1.6f, 65.88f), new Vector3(7.8f, 3.2f, 0.04f)),
                         })
                    Box("Habillage gris", deco, pos, size, panel, false);
                for (float z = 60.6f; z < 65.6f; z += 1.2f)
                foreach (var x in new[] { -3.85f, 3.85f })
                    Box("Joint de panneau", deco, new Vector3(x, 1.6f, z), new Vector3(0.02f, 3.2f, 0.04f), _metal, false);

                // Établi et outils (mur ouest).
                Box("Établi", furniture, new Vector3(-3.45f, 0.45f, 61.8f), new Vector3(0.75f, 0.9f, 2f), _wood);
                Box("Plateau d'établi", deco, new Vector3(-3.45f, 0.92f, 61.8f), new Vector3(0.8f, 0.05f, 2.05f), GetMaterial("BoisBrut", new Color(0.5f, 0.36f, 0.2f), 0.2f), false);
                Box("Panneau à outils", deco, new Vector3(-3.84f, 1.6f, 61.8f), new Vector3(0.03f, 0.9f, 1.8f), GetMaterial("Isorel", new Color(0.45f, 0.35f, 0.22f), 0.1f), false);
                for (int i = 0; i < 6; i++)
                    Box(i % 2 == 0 ? "Clé" : "Tournevis", deco, new Vector3(-3.81f, 1.45f + (i % 3) * 0.2f, 61.1f + i * 0.28f), new Vector3(0.02f, 0.28f, 0.04f), i % 2 == 0 ? _steel : red, false, new Vector3(0f, 0f, 0f));
                Box("Caisse à outils", deco, new Vector3(-3.4f, 1.05f, 62.4f), new Vector3(0.3f, 0.2f, 0.55f), red, false);
                Box("Bidon d'huile", deco, new Vector3(-3.35f, 1.1f, 61.2f), new Vector3(0.18f, 0.3f, 0.12f), hazardY, false);

                // Fûts d'huile (coin nord-ouest).
                foreach (var p in new[] { new Vector3(-3.3f, 0f, 65.3f), new Vector3(-2.6f, 0f, 65.35f), new Vector3(-3.25f, 0f, 64.6f) })
                {
                    Box("Fût", furniture, p + new Vector3(0f, 0.45f, 0f), new Vector3(0.58f, 0.45f, 0.58f), drum, true, null, PrimitiveType.Cylinder);
                    foreach (var y in new[] { 0.3f, 0.6f })
                        Box("Cerclage", deco, p + new Vector3(0f, y, 0f), new Vector3(0.6f, 0.015f, 0.6f), _metal, false, null, PrimitiveType.Cylinder);
                }

                // Armoire électrique (mur est) : disjoncteurs, voyants, câbles vers le groupe.
                Box("Armoire électrique", furniture, new Vector3(3.6f, 1.1f, 63.4f), new Vector3(0.5f, 2.2f, 1.6f), panel);
                Box("Porte d'armoire", deco, new Vector3(3.34f, 1.15f, 63.4f), new Vector3(0.02f, 1.9f, 1.45f), GetMaterial("GrisClair", new Color(0.7f, 0.72f, 0.72f), 0.4f), false);
                for (int r = 0; r < 4; r++)
                for (int c = 0; c < 6; c++)
                    Box("Disjoncteur", deco, new Vector3(3.32f, 0.7f + r * 0.32f, 62.95f + c * 0.18f), new Vector3(0.03f, 0.12f, 0.1f), r == 3 && c == 5 ? red : _black, false);
                for (int c = 0; c < 4; c++)
                    Box("Voyant d'armoire", deco, new Vector3(3.32f, 1.92f, 63f + c * 0.25f), Vector3.one * 0.05f, c == 3 ? red : greenLed, false, null, PrimitiveType.Sphere);
                Label3D(deco, "HAUTE TENSION", new Vector3(3.32f, 2.05f, 63.4f), -90f, 0.008f, new Color(0.8f, 0.05f, 0.03f));
                Box("Goulotte de câbles", deco, new Vector3(2.2f, 0.03f, 64f), new Vector3(2.4f, 0.06f, 0.2f), _metal, false);
                foreach (var dz in new[] { -0.05f, 0.05f })
                    Box("Câble", deco, new Vector3(2.2f, 0.07f, 64f + dz), new Vector3(0.05f, 1.2f, 0.05f), cable, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Chemin de câbles (plafond)", deco, new Vector3(2.5f, 3.05f, 63f), new Vector3(0.3f, 0.06f, 5.6f), _metal, false);

                // Extincteur (à côté de la porte).
                Box("Extincteur", deco, new Vector3(3.7f, 0.55f, 60.6f), new Vector3(0.2f, 0.3f, 0.2f), red, false, null, PrimitiveType.Cylinder);
                Box("Tête d'extincteur", deco, new Vector3(3.7f, 0.9f, 60.6f), new Vector3(0.08f, 0.06f, 0.12f), _black, false);
                Box("Panneau extincteur", deco, new Vector3(3.86f, 1.4f, 60.6f), new Vector3(0.02f, 0.3f, 0.3f), red, false);

                // Tuyaux au plafond et réglettes en cage.
                foreach (var (x, mat) in new[] { (-1.2f, red), (-0.9f, _steel), (-0.6f, hazardY) })
                    Box("Tuyau", deco, new Vector3(x, 3.0f, 63f), new Vector3(0.1f, 2.9f, 0.1f), mat, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                foreach (var z in new[] { 61.6f, 64.4f })
                {
                    Box("Réglette", deco, new Vector3(1f, 3.08f, z), new Vector3(1.4f, 0.05f, 0.1f), tube, false);
                    Box("Cage de réglette", deco, new Vector3(1f, 3.06f, z), new Vector3(1.5f, 0.1f, 0.18f), _metal, false);
                    var l = new GameObject("Réglette (lumière)").AddComponent<Light>();
                    l.transform.SetParent(lights, false);
                    l.transform.localPosition = new Vector3(1f, 2.9f, z);
                    l.type = LightType.Point;
                    l.range = 7f;
                    l.intensity = 2.8f;
                    l.color = new Color(0.85f, 0.92f, 1f);
                    l.shadows = LightShadows.Soft;
                }
                Label3D(deco, "ACCÈS RÉSERVÉ AU PERSONNEL", new Vector3(-2.2f, 2.5f, 65.84f), 180f, 0.01f, new Color(0.7f, 0.05f, 0.03f));
            }

            static void BuildGenerator(Transform furniture, Transform deco, Vector3 position)
            {
                var root = Pivot(furniture, "Générateur", position, 180f);
                var yellow = GetMaterial("GenerateurJaune", new Color(0.8f, 0.62f, 0.12f), 0.4f);
                var box = Box("Caisson du générateur", root, new Vector3(0f, 0.95f, 0f), new Vector3(2.4f, 1.5f, 1.2f), yellow);
                // Châssis en acier, plots antivibration.
                Box("Châssis", root, new Vector3(0f, 0.1f, 0f), new Vector3(2.7f, 0.2f, 1.35f), _black, false);
                foreach (var x in new[] { -1.15f, 1.15f })
                foreach (var z in new[] { -0.5f, 0.5f })
                    Box("Plot", root, new Vector3(x, 0.22f, z), new Vector3(0.12f, 0.05f, 0.12f), _metal, false, null, PrimitiveType.Cylinder);
                // Toit arrondi, radiateur ajouré, pot d'échappement qui monte au plafond.
                Box("Toit", root, new Vector3(0f, 1.7f, 0f), new Vector3(0.5f, 1.175f, 1.2f), yellow, false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Box("Radiateur", root, new Vector3(-1.21f, 0.95f, 0f), new Vector3(0.02f, 1.2f, 1f), _black, false);
                for (int k = 0; k < 8; k++)
                    Box("Ailette", root, new Vector3(-1.23f, 0.45f + k * 0.14f, 0f), new Vector3(0.02f, 0.03f, 0.95f), _metal, false);
                Box("Pot d'échappement", root, new Vector3(0.7f, 2.5f, -0.3f), new Vector3(0.16f, 0.7f, 0.16f), _metal, false, null, PrimitiveType.Cylinder);
                Box("Manchon", root, new Vector3(0.7f, 1.95f, -0.3f), new Vector3(0.22f, 0.12f, 0.22f), _black, false, null, PrimitiveType.Cylinder);
                Box("Réservoir", root, new Vector3(-0.45f, 2.0f, -0.3f), new Vector3(0.6f, 0.25f, 0.45f), GetMaterial("Reservoir", new Color(0.5f, 0.08f, 0.06f), 0.5f), false);
                Box("Bouchon", root, new Vector3(-0.45f, 2.27f, -0.3f), new Vector3(0.1f, 0.04f, 0.1f), _metal, false, null, PrimitiveType.Cylinder);
                Box("Plaque constructeur", root, new Vector3(0.65f, 1.58f, 0.61f), new Vector3(0.5f, 0.1f, 0.01f), _gold, false);
                for (int k = 0; k < 6; k++)
                    Box("Grille", root, new Vector3(-0.8f + k * 0.18f, 1f, 0.61f), new Vector3(0.06f, 0.8f, 0.02f), _black, false);
                Box("Panneau", root, new Vector3(0.65f, 1.05f, 0.61f), new Vector3(0.7f, 0.9f, 0.02f), _metal, false);
                foreach (var (x, y) in new[] { (0.48f, 0.75f), (0.8f, 0.75f) })
                {
                    Box("Cadran", root, new Vector3(x, y, 0.625f), new Vector3(0.18f, 0.01f, 0.18f), _whitePaint, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                    Box("Aiguille", root, new Vector3(x, y, 0.635f), new Vector3(0.012f, 0.07f, 0.005f), _lever, false, new Vector3(0f, 0f, 35f));
                }
                var lever = Pivot(root, "Levier", new Vector3(0.65f, 0.95f, 0.66f), 0f);
                Box("Tige", lever, new Vector3(0f, 0.15f, 0f), new Vector3(0.04f, 0.3f, 0.04f), _black, false);
                Box("Poignée", lever, new Vector3(0f, 0.32f, 0f), new Vector3(0.14f, 0.06f, 0.06f), _lever, false);
                SetStaticRecursively(lever, false);
                var leds = new List<Renderer>();
                for (int k = 0; k < 3; k++)
                {
                    var led = Box("Voyant", root, new Vector3(0.45f + k * 0.2f, 1.4f, 0.63f), Vector3.one * 0.06f, _glow, false, null, PrimitiveType.Sphere);
                    led.isStatic = false;
                    leds.Add(led.GetComponent<Renderer>());
                }
                Label3D(root, "DANGER · 400 V", new Vector3(-0.35f, 1.55f, 0.62f), 0f, 0.01f, new Color(0.7f, 0.05f, 0.03f));
                var gen = box.AddComponent<Generator>();
                var hum = box.AddComponent<AudioSource>();
                hum.playOnAwake = false;
                Spatial(hum, 2f, 16f);
                gen.hum = hum;
                gen.lever = lever;
                gen.statusLights = leds.ToArray();
            }

            const string CameraPack = "Assets/AK Studio Art/Surveillance Camera/";

            /// <summary>
            /// Caméra du pack « Surveillance Camera », fixée au mur du couloir (son socle contre le mur), la tête
            /// tournée dans l'axe du couloir (« facing ») et inclinée vers le sol. Matériau URP refait avec ses textures ;
            /// son voyant est dans la texture d'émission (le script ne change que l'émission).
            /// </summary>
            static Transform PackSecurityCam(Transform parent, Vector3 position, float facing)
            {
                var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CameraPack + "Prefabs/Surveillance Camera.prefab");
                if (asset == null) return null;
                // Le mur le plus proche est du côté du signe de x (couloir de x -2 à 2) ; le socle s'y colle.
                float wallSide = Mathf.Sign(position.x);
                var root = Pivot(parent, "Caméra de surveillance", new Vector3(wallSide * 1.88f, position.y, position.z), wallSide > 0f ? 90f : -90f);
                var model = (GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(asset, root);
                UnityEditor.PrefabUtility.UnpackPrefabInstance(model, UnityEditor.PrefabUnpackMode.Completely, UnityEditor.InteractionMode.AutomatedAction);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;

                // Socle (« Base ») vers le mur : le pack a son socle vers +z. On recule le modèle pour qu'il touche le mur.
                var baseT = model.transform.Find("Base");
                var headT = model.transform.Find("Camera");
                if (headT == null) { Object.DestroyImmediate(root.gameObject); return null; }
                model.transform.localScale = Vector3.one * 2.2f;
                if (baseT != null)
                {
                    var bounds = RendererBoundsOf(baseT.gameObject);
                    // Le côté « mur » du socle doit être sur le plan x = ±1.9.
                    float wallFace = wallSide * 1.9f + Origin.x;
                    float baseBack = wallSide > 0f ? bounds.max.x : bounds.min.x;
                    model.transform.position += new Vector3(wallFace - baseBack, 0f, 0f);
                }

                var mat = GetMaterial("CameraSurveillance", Color.white, 0.5f, Color.white);
                Texture2D Tex(string n) => UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(CameraPack + "Textures/Surveillance Camera/" + n);
                const string normalPath = CameraPack + "Textures/Surveillance Camera/Surveillance Camera Normal.png";
                if (UnityEditor.AssetImporter.GetAtPath(normalPath) is UnityEditor.TextureImporter ni && ni.textureType != UnityEditor.TextureImporterType.NormalMap)
                {
                    ni.textureType = UnityEditor.TextureImporterType.NormalMap;
                    ni.SaveAndReimport();
                }
                mat.SetTexture("_BaseMap", Tex("Surveillance Camera BaseMap.png"));
                var normal = Tex("Surveillance Camera Normal.png");
                if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
                mat.SetTexture("_EmissionMap", Tex("Surveillance Camera Emissive.png"));
                mat.SetColor("_EmissionColor", new Color(1f, 0.05f, 0.03f) * 4f);
                mat.EnableKeyword("_EMISSION");
                UnityEditor.EditorUtility.SetDirty(mat);
                Renderer headRenderer = null;
                foreach (var r in model.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                    r.sharedMaterials = mats;
                    if (r.transform == headT || r.transform.IsChildOf(headT)) headRenderer = r;
                }

                // La tête regarde dans l'axe du couloir, inclinée vers le sol. L'objectif du pack est vers -z (à l'opposé du socle).
                var look = (Quaternion.Euler(0f, facing, 0f) * Vector3.forward + Vector3.down * 0.45f).normalized;
                headT.rotation = Quaternion.LookRotation(-look, Vector3.up);
                var lens = new GameObject("Objectif (direction filmée)").transform;
                lens.SetParent(headT, false);
                lens.rotation = Quaternion.LookRotation(look, Vector3.up);
                SetStaticRecursively(model.transform, false);

                var cam = root.gameObject.AddComponent<SecurityCamera>();
                cam.head = headT;
                cam.lens = lens;
                cam.led = headRenderer;
                cam.ledEmissionOnly = true;
                return lens;
            }

            /// <summary>Caméra de surveillance au plafond : support, boîtier, objectif, voyant rouge.</summary>
            static Transform SecurityCam(Transform parent, Vector3 position, float facing)
            {
                var packLens = PackSecurityCam(parent, position, facing);
                if (packLens != null) return packLens;
                var root = Pivot(parent, "Caméra de surveillance", position, facing);
                Box("Support", root, new Vector3(0f, 0.1f, 0f), new Vector3(0.06f, 0.2f, 0.06f), _metal, false);
                var head = Pivot(root, "Tête", new Vector3(0f, 0f, 0f), 0f);
                head.localRotation = Quaternion.Euler(22f, 0f, 0f); // inclinée vers le sol
                Box("Boîtier", head, new Vector3(0f, 0f, 0.12f), new Vector3(0.16f, 0.14f, 0.32f), _whitePaint, false);
                Box("Objectif", head, new Vector3(0f, 0f, 0.3f), new Vector3(0.1f, 0.03f, 0.1f), _black, false, new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                var led = Box("Voyant", head, new Vector3(0.05f, 0.05f, 0.27f), Vector3.one * 0.03f, _glow, false, null, PrimitiveType.Sphere);
                SetStaticRecursively(head, false);
                var cam = root.gameObject.AddComponent<SecurityCamera>();
                cam.head = head;
                cam.led = led.GetComponent<Renderer>();
                return head;
            }

            /// <summary>Sirène et gyrophares rouges (allumés pendant l'alarme générale).</summary>
            static void BuildAlarm(Transform parent, Vector3[] beaconPositions)
            {
                var root = Pivot(parent, "Alarme", Vector3.zero, 0f);
                var siren = root.gameObject.AddComponent<AlarmSiren>();
                var red = GetMaterial("GyrophareRouge", new Color(0.9f, 0.1f, 0.05f), 0.6f, new Color(1f, 0.1f, 0.05f) * 2f);
                var beacons = new List<Light>();
                var spinners = new List<Transform>();
                foreach (var p in beaconPositions)
                {
                    Box("Gyrophare", root, p, new Vector3(0.22f, 0.16f, 0.22f), red, false, null, PrimitiveType.Sphere);
                    var spinner = Pivot(root, "Rotor", p + Vector3.down * 0.05f, 0f);
                    var go = new GameObject("Faisceau rouge");
                    go.transform.SetParent(spinner, false);
                    go.transform.localRotation = Quaternion.Euler(25f, 0f, 0f);
                    var light = go.AddComponent<Light>();
                    light.type = LightType.Spot;
                    light.color = new Color(1f, 0.1f, 0.05f);
                    light.intensity = 12f;
                    light.range = 16f;
                    light.spotAngle = 60f;
                    light.enabled = false;
                    beacons.Add(light);
                    spinners.Add(spinner);
                }
                SetStaticRecursively(root, false);
                var audio = root.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0.4f; // on l'entend partout dans l'étage
                audio.volume = 0.6f;
                siren.siren = audio;
                siren.beacons = beacons.ToArray();
                siren.spinners = spinners.ToArray();
            }

            static void BuildLayout4(LevelLayout level1, Transform root, Transform ceilings, Transform lights, Transform points,
                List<Transform> bedsides, List<Transform> lies, List<Transform> seats, List<Transform> spots, Transform pass,
                Transform guardPost, Transform[] guardSpawns, List<Vector3> lootPoints, int hidingStart, Transform doors, Transform generatorPoint)
            {
                var go = new GameObject("LevelLayout - Level 4");
                var layout = go.AddComponent<LevelLayout>();
                points.SetParent(go.transform, true);
                layout.levelNumber = 4;
                layout.levelName = "l'étage habité";
                layout.mapPiecesRequired = 4;
                layout.hasPowerCuts = false;
                layout.poweredLights = lights;
                var t = go.transform;

                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f,
                    W(-1.5f, 0f, -7f), W(1.5f, 0f, -7f), W(-1.5f, 0f, -5f), W(1.5f, 0f, -5f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(3f, 0f, -7.5f), 0f);
                var loot = new Vector3[lootPoints.Count];
                for (int i = 0; i < loot.Length; i++) loot[i] = W(lootPoints[i].x, lootPoints[i].y, lootPoints[i].z);
                layout.lootPoints = Points(Group("Butin", t), 0f, loot);
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.patrolPoints = Points(Group("Patrouille", t), 0f, W(0f, 0f, 4f), W(0f, 0f, 20f), W(0f, 0f, 36f), W(0f, 0f, 50f),
                    W(-12f, 0f, 30f), W(-12f, 0f, 8f), W(-14f, 0f, -5f));
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero);

                layout.humanBedsides = bedsides.ToArray();
                layout.humanBedLies = lies.ToArray();
                layout.diningSeats = seats.ToArray();
                layout.activitySpots = spots.ToArray();
                layout.waiterPass = pass;
                layout.guardPost = guardPost;
                layout.generatorPoint = generatorPoint;
                layout.guardSpawns = guardSpawns;
                layout.guardPatrolPoints = Points(Group("Ronde des gardes", t), 0f,
                    W(0f, 0f, 56f), W(0f, 0f, 38f), W(0f, 0f, 22f), W(0f, 0f, 6f), W(0f, 0f, -4f), W(-12f, 0f, -5f),
                    W(-12f, 0f, 12f), W(-12f, 0f, 32f), W(-12f, 0f, 46f), W(0f, 0f, 50f), W(0f, 0f, 30f), W(0f, 0f, 10f));

                float oz = Origin.z;
                var rooms = new List<LevelLayout.RoomInfo>
                {
                    Room("Arrivée", -5f, 5f, -10f + oz, 0f + oz),
                    Room("Couloir", -2f, 2f, 0f + oz, 60f + oz),
                    Room("Salle des repas", -22f, -2f, 40f + oz, 60f + oz),
                    Room("Lingerie", 2f, 12f, 48f + oz, 54f + oz),
                    Room("Sécurité", 2f, 12f, 54f + oz, 60f + oz),
                    Room("Générateur", -4f, 4f, 60f + oz, 66f + oz),
                    Room("Salon des résidents", -22f, -5f, -10f + oz, 0f + oz),
                    Room("Couloir ouest", -14f, -10f, 0f + oz, 40f + oz),
                };
                for (int i = 0; i < 8; i++)
                {
                    float z0 = (i % 4) * 10f + oz;
                    rooms.Add(i < 4 ? Room((401 + i).ToString(), -10f, -2f, z0, z0 + 10f) : Room((401 + i).ToString(), 2f, 10f, z0, z0 + 10f));
                }
                for (int i = 0; i < 4; i++)
                {
                    float z0 = i * 10f + oz;
                    rooms.Add(Room((409 + i).ToString(), -22f, -14f, z0, z0 + 10f));
                }
                layout.rooms = rooms.ToArray();
                layout.mapBounds = new Bounds(W(-5f, 0f, 28f), new Vector3(35f, 10f, 77f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                layout.spawnZone = new Bounds(W(0f, 1.5f, -5f), new Vector3(10f, 3.2f, 10f));
                layout.navMeshBounds = new Bounds(W(-5f, 1.6f, 28f), new Vector3(36f, 5f, 78f));
                layout.navMeshIgnore = new[] { ceilings, doors }; // les personnages ouvrent les portes en passant

                // Étage clair : rendu lumineux, presque pas de brume.
                GraphicsQuality.CreateShopZone(new Bounds(W(-5f, H / 2f, 28f), new Vector3(35f, H + 1f, 77f)), "Level4");
            }
        }
    }
}
