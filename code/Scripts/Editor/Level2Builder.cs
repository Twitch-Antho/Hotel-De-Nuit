using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.World;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 2 : les cuisines et le restaurant, construits dans la même scène, plus loin (z + 150).
        /// Arrivée par l'ascenseur de service (le spawn), couloir de service avec le tableau électrique,
        /// grande cuisine (le Chef), cave à vin / chambre froide / bureau du chef / salon privé verrouillés,
        /// plonge, restaurant (le Maître d'hôtel) et vestiaire. Coupures de courant.
        /// </summary>
        static partial class Level2Builder
        {
            static readonly Vector3 Origin = new(0f, 0f, 150f);
            static Material _tiles, _kitchenWall, _coldLight;

            static Vector3 W(float x, float y, float z) => Origin + new Vector3(x, y, z);

            // ==================================================================
            // Prefabs des monstres
            // ==================================================================

            static Material ChefMat(string name, Texture2D texture, float smoothness, Color? tint = null)
            {
                var mat = GetMaterial(name, Color.white, smoothness);
                ProceduralTextures.Apply(mat, texture, tint ?? Color.white);
                return mat;
            }

            /// <summary>
            /// Le Chef : colosse voûté d'environ 2 m, visage brûlé, bandeau de gaze ensanglanté sur les yeux, oreille
            /// à moitié fondue, bouche tordue aux dents jaunes, veste croisée blanc cassé (suie, sang), tablier gris
            /// avec des coulures, toque noircie de travers, grosses mains brûlées, couperet à la lame rougie.
            /// Bras et jambes sont des segments placés par IK (ChefRig) : pas de squelette.
            /// </summary>
            public static GameObject BuildChefPrefab()
            {
                var skin = ChefMat("Chef - Peau brûlée", ProceduralTextures.BurnedSkin(), 0.35f);
                var jacket = ChefMat("Chef - Veste", ProceduralTextures.ChefJacket(), 0.15f);
                var apron = ChefMat("Chef - Tablier", ProceduralTextures.ChefApron(), 0.2f);
                var gauze = ChefMat("Chef - Gaze", ProceduralTextures.Gauze(), 0.1f);
                var toque = ChefMat("Chef - Toque", ProceduralTextures.SootLinen(), 0.1f);
                var blade = ChefMat("Chef - Lame", ProceduralTextures.BloodySteel(), 0.75f);
                var trousers = ChefMat("Chef - Pantalon", ProceduralTextures.Houndstooth(), 0.15f);
                var boots = GetMaterial("Chef - Sabots", new Color(0.08f, 0.07f, 0.06f), 0.45f);
                var blood = GetMaterial("Chef - Sang", new Color(0.3f, 0.02f, 0.02f), 0.85f);
                var raw = GetMaterial("Chef - Chair à vif", new Color(0.55f, 0.12f, 0.1f), 0.7f);
                var teeth = GetMaterial("Chef - Dents", new Color(0.72f, 0.62f, 0.3f), 0.5f);
                var mouth = GetMaterial("Chef - Gorge", new Color(0.08f, 0.01f, 0.01f), 0.3f);
                var buttons = GetMaterial("Chef - Boutons", new Color(0.55f, 0.52f, 0.45f), 0.6f);
                var handle = GetMaterial("Chef - Manche", new Color(0.12f, 0.08f, 0.05f), 0.4f);

                var root = new GameObject("Chef");
                root.AddComponent<NetworkObject>();
                ConfigureTransform(root.AddComponent<NetworkTransform>());
                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = 0.5f;
                agent.height = 2.2f;
                agent.speed = 1.2f;
                agent.acceleration = 12f;
                agent.angularSpeed = 300f;
                agent.stoppingDistance = 0.3f;
                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.1f, 0f);
                col.radius = 0.6f;
                col.height = 2.2f;
                var chef = root.AddComponent<ChefMonster>();
                var t = root.transform;
                var rig = root.AddComponent<ChefRig>();
                rig.monster = chef;
                rig.thigh = 0.46f;
                rig.shin = 0.43f;

                Transform Node(string name, Transform parent, Vector3 position)
                {
                    var n = new GameObject(name).transform;
                    n.SetParent(parent, false);
                    n.localPosition = position;
                    return n;
                }

                // Vrai modèle Mixamo s'il est là (Assets/_HotelDeNuit/Models/Chef), sinon le corps procédural ci-dessous.
                if (!BuildMixamoChef(root, rig, skin, apron, gauze, toque, blade, blood, handle, buttons))
                {
                // --- Bassin et jambes ---
                var hips = Node("Hanches", t, new Vector3(0f, 1f, 0f));
                Visual(PrimitiveType.Sphere, "Bassin", hips, new Vector3(0f, -0.02f, 0f), new Vector3(0.58f, 0.36f, 0.44f), trousers);
                Visual(PrimitiveType.Cube, "Tablier (bas)", hips, new Vector3(0f, -0.3f, 0.29f), new Vector3(0.66f, 0.72f, 0.02f), apron, new Vector3(-4f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Cordon du tablier", hips, new Vector3(0f, 0.08f, 0.01f), new Vector3(0.62f, 0.02f, 0.5f), apron);
                Visual(PrimitiveType.Cube, "Torchon", hips, new Vector3(0.3f, -0.12f, 0.12f), new Vector3(0.05f, 0.32f, 0.16f), jacket, new Vector3(0f, 0f, 8f));

                rig.leftLeg.root = Node("Hanche gauche", hips, new Vector3(-0.17f, -0.06f, 0f));
                rig.rightLeg.root = Node("Hanche droite", hips, new Vector3(0.17f, -0.06f, 0f));
                foreach (var (limb, side) in new[] { (rig.leftLeg, "gauche"), (rig.rightLeg, "droite") })
                {
                    limb.upper = Visual(PrimitiveType.Capsule, "Cuisse " + side, t, Vector3.zero, Vector3.one * 0.2f, trousers).transform;
                    limb.lower = Visual(PrimitiveType.Capsule, "Tibia " + side, t, Vector3.zero, Vector3.one * 0.16f, trousers).transform;
                    limb.joint = Visual(PrimitiveType.Sphere, "Genou " + side, t, Vector3.zero, Vector3.one * 0.17f, trousers).transform;
                    limb.end = Node("Pied " + side, t, Vector3.zero);
                    Visual(PrimitiveType.Cube, "Sabot", limb.end, new Vector3(0f, -0.02f, 0.07f), new Vector3(0.16f, 0.12f, 0.32f), boots);
                    Visual(PrimitiveType.Sphere, "Bout du sabot", limb.end, new Vector3(0f, -0.02f, 0.22f), new Vector3(0.16f, 0.12f, 0.12f), boots);
                }

                // --- Buste (pivote à la taille) ---
                var torso = Node("Buste", hips, new Vector3(0f, 0.05f, 0f));
                Visual(PrimitiveType.Sphere, "Ventre", torso, new Vector3(0f, 0.2f, 0.06f), new Vector3(0.66f, 0.56f, 0.52f), jacket);
                Visual(PrimitiveType.Capsule, "Poitrine", torso, new Vector3(0f, 0.48f, 0f), new Vector3(0.7f, 0.3f, 0.46f), jacket, new Vector3(0f, 0f, 90f));
                Visual(PrimitiveType.Sphere, "Bosse", torso, new Vector3(0f, 0.6f, -0.12f), new Vector3(0.56f, 0.38f, 0.36f), jacket);
                Visual(PrimitiveType.Sphere, "Trapèzes", torso, new Vector3(0f, 0.68f, -0.03f), new Vector3(0.62f, 0.2f, 0.34f), jacket);
                Visual(PrimitiveType.Cube, "Bavette du tablier", torso, new Vector3(0f, 0.4f, 0.27f), new Vector3(0.34f, 0.3f, 0.02f), apron, new Vector3(-22f, 0f, 0f));
                Visual(PrimitiveType.Cube, "Revers croisé", torso, new Vector3(0.06f, 0.5f, 0.235f), new Vector3(0.22f, 0.34f, 0.015f), jacket, new Vector3(0f, 0f, -12f));
                for (int row = 0; row < 3; row++)
                foreach (var x in new[] { -0.1f, 0.14f })
                    Visual(PrimitiveType.Sphere, "Bouton", torso, new Vector3(x, 0.6f - row * 0.08f, 0.235f), new Vector3(0.035f, 0.035f, 0.02f), buttons);
                Visual(PrimitiveType.Cylinder, "Col", torso, new Vector3(0f, 0.76f, 0.03f), new Vector3(0.26f, 0.035f, 0.24f), jacket);
                Visual(PrimitiveType.Cylinder, "Cou", torso, new Vector3(0f, 0.8f, 0.06f), new Vector3(0.18f, 0.07f, 0.18f), skin, new Vector3(25f, 0f, 0f));

                rig.leftArm.root = Node("Épaule gauche", torso, new Vector3(-0.36f, 0.66f, 0f));
                rig.rightArm.root = Node("Épaule droite", torso, new Vector3(0.36f, 0.66f, 0f));
                foreach (var shoulder in new[] { rig.leftArm.root, rig.rightArm.root })
                    Visual(PrimitiveType.Sphere, "Épaule", shoulder, Vector3.zero, new Vector3(0.2f, 0.19f, 0.2f), jacket);
                foreach (var (limb, side, s) in new[] { (rig.leftArm, "gauche", -1f), (rig.rightArm, "droit", 1f) })
                {
                    limb.upper = Visual(PrimitiveType.Capsule, "Bras " + side, t, Vector3.zero, Vector3.one * 0.15f, jacket).transform;
                    limb.lower = Visual(PrimitiveType.Capsule, "Avant-bras " + side, t, Vector3.zero, Vector3.one * 0.13f, skin).transform;
                    limb.joint = Visual(PrimitiveType.Sphere, "Manche retroussée " + side, t, Vector3.zero, new Vector3(0.17f, 0.17f, 0.17f), jacket).transform;
                    limb.end = Node("Main " + (side == "droit" ? "droite" : "gauche"), t, Vector3.zero);
                    // Main : axe Z le long de l'avant-bras, axe Y vers l'avant du Chef.
                    Visual(PrimitiveType.Sphere, "Paume", limb.end, new Vector3(0f, 0f, 0.07f), new Vector3(0.12f, 0.1f, 0.15f), skin);
                    Visual(PrimitiveType.Sphere, "Pouce", limb.end, new Vector3(-s * 0.05f, 0.04f, 0.08f), new Vector3(0.045f, 0.045f, 0.09f), skin, new Vector3(-30f, 0f, 0f));
                    for (int f = 0; f < 4; f++)
                    {
                        float fx = (f - 1.5f) * 0.028f;
                        bool closed = side == "droit";
                        Visual(PrimitiveType.Capsule, "Doigt", limb.end,
                            closed ? new Vector3(fx, 0.04f, 0.14f) : new Vector3(fx * 1.4f, 0.01f, 0.18f),
                            new Vector3(0.03f, closed ? 0.04f : 0.055f, 0.03f), skin,
                            closed ? new Vector3(0f, 0f, 90f) : new Vector3(75f + f * 4f, 0f, (f - 1.5f) * 8f));
                    }
                    Visual(PrimitiveType.Sphere, "Cloque", limb.end, new Vector3(s * 0.03f, 0.05f, 0.05f), new Vector3(0.04f, 0.025f, 0.04f), raw);
                }

                // Couperet dans la main droite : manche le long de l'axe Y de la main, lame qui pend (+Z).
                var cleaver = Node("Couperet", rig.rightArm.end, new Vector3(0f, 0.02f, 0.11f));
                Visual(PrimitiveType.Cylinder, "Manche", cleaver, Vector3.zero, new Vector3(0.04f, 0.08f, 0.035f), handle);
                foreach (var y in new[] { -0.04f, 0.03f })
                    Visual(PrimitiveType.Sphere, "Rivet", cleaver, new Vector3(0f, y, 0f), new Vector3(0.045f, 0.012f, 0.012f), buttons);
                Visual(PrimitiveType.Cube, "Lame", cleaver, new Vector3(0f, 0.24f, 0.06f), new Vector3(0.012f, 0.32f, 0.18f), blade);
                Visual(PrimitiveType.Cube, "Sang sur le tranchant", cleaver, new Vector3(0f, 0.27f, 0.13f), new Vector3(0.016f, 0.22f, 0.05f), blood);

                // --- Tête (voûtée, en avant) ---
                var head = Node("Tête", torso, new Vector3(0f, 0.86f, 0.12f));
                Visual(PrimitiveType.Sphere, "Crâne", head, new Vector3(0f, 0.12f, 0f), new Vector3(0.27f, 0.31f, 0.29f), skin);
                Visual(PrimitiveType.Sphere, "Mâchoire", head, new Vector3(0.01f, 0.02f, 0.015f), new Vector3(0.24f, 0.15f, 0.21f), skin, new Vector3(0f, 0f, 7f));
                Visual(PrimitiveType.Sphere, "Nez", head, new Vector3(0f, 0.1f, 0.14f), new Vector3(0.04f, 0.05f, 0.035f), raw);
                Visual(PrimitiveType.Cylinder, "Bandeau de gaze", head, new Vector3(0f, 0.16f, 0.005f), new Vector3(0.29f, 0.045f, 0.305f), gauze, new Vector3(-4f, 0f, 0f));
                Visual(PrimitiveType.Cylinder, "Gaze (2e tour)", head, new Vector3(0.005f, 0.19f, 0.0f), new Vector3(0.285f, 0.02f, 0.3f), gauze, new Vector3(-2f, 0f, 6f));
                foreach (var x in new[] { -0.055f, 0.06f })
                    Visual(PrimitiveType.Sphere, "Sang sous la gaze", head, new Vector3(x, 0.155f, 0.146f), new Vector3(0.07f, 0.055f, 0.006f), blood);
                Visual(PrimitiveType.Sphere, "Nœud", head, new Vector3(0.03f, 0.17f, -0.15f), new Vector3(0.06f, 0.05f, 0.04f), gauze);
                foreach (var x in new[] { 0f, 0.05f })
                    Visual(PrimitiveType.Cube, "Pan de gaze", head, new Vector3(0.02f + x, 0.09f, -0.155f), new Vector3(0.035f, 0.14f, 0.008f), gauze, new Vector3(-10f, 0f, x * 200f));
                // Bouche tordue (coin gauche tiré vers le bas), dents jaunes.
                Visual(PrimitiveType.Cube, "Bouche", head, new Vector3(0.01f, 0.025f, 0.142f), new Vector3(0.11f, 0.03f, 0.03f), mouth, new Vector3(0f, 0f, 14f));
                for (int i = 0; i < 6; i++)
                {
                    float u = (i - 2.5f) * 0.017f;
                    Visual(PrimitiveType.Cube, "Dent", head, new Vector3(0.01f + u, 0.035f + u * 0.24f + (i % 2) * 0.004f, 0.155f), new Vector3(0.011f, 0.013f + (i % 3) * 0.004f, 0.008f), teeth, new Vector3(0f, 0f, 14f + (i - 2.5f) * 5f));
                }
                Visual(PrimitiveType.Sphere, "Lèvre fondue", head, new Vector3(-0.045f, 0.012f, 0.122f), new Vector3(0.05f, 0.018f, 0.02f), raw);
                // Oreilles : la gauche à moitié fondue (moignon plat), la droite boursouflée.
                Visual(PrimitiveType.Sphere, "Oreille fondue", head, new Vector3(-0.135f, 0.08f, -0.01f), new Vector3(0.03f, 0.05f, 0.06f), raw, new Vector3(0f, 0f, 20f));
                Visual(PrimitiveType.Sphere, "Coulure d'oreille", head, new Vector3(-0.13f, 0.04f, 0.0f), new Vector3(0.025f, 0.05f, 0.03f), skin);
                Visual(PrimitiveType.Sphere, "Oreille", head, new Vector3(0.14f, 0.12f, -0.01f), new Vector3(0.03f, 0.08f, 0.055f), skin);
                foreach (var (p, s) in new[] { (new Vector3(-0.098f, 0.07f, 0.088f), 0.045f), (new Vector3(0.105f, 0.05f, 0.075f), 0.035f), (new Vector3(0.06f, 0.245f, 0.1f), 0.05f) })
                    Visual(PrimitiveType.Sphere, "Plaie", head, p, new Vector3(s, s * 0.7f, s * 0.15f), raw, new Vector3(0f, p.x * 300f, 0f));
                // Toque noircie, de travers.
                var hat = Node("Toque", head, new Vector3(0.03f, 0.27f, -0.03f));
                hat.localRotation = Quaternion.Euler(-10f, 0f, -14f);
                Visual(PrimitiveType.Cylinder, "Bandeau de la toque", hat, Vector3.zero, new Vector3(0.27f, 0.07f, 0.28f), toque);
                Visual(PrimitiveType.Sphere, "Champignon", hat, new Vector3(0.02f, 0.14f, 0f), new Vector3(0.36f, 0.22f, 0.34f), toque);
                Visual(PrimitiveType.Sphere, "Pli affaissé", hat, new Vector3(0.12f, 0.12f, 0.04f), new Vector3(0.16f, 0.12f, 0.16f), toque);

                rig.hips = hips;
                rig.torso = torso;
                rig.head = head;
                }

                var voice = root.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                Spatial(voice, 2f, 25f);
                rig.voice = voice;
                var clang = root.AddComponent<AudioSource>();
                clang.playOnAwake = false;
                Spatial(clang, 3f, 30f);
                chef.clangSource = clang;
                chef.cleaverArm = null;

                // Pose de chasse (couperet levé) pour le prefab et la photo du carnet.
                rig.ApplyPoseInstant(ChefState.Chasse);
                return SavePrefab(root, "Chef");
            }

            /// <summary>Le Maître d'hôtel : très grand serveur fantôme en queue-de-pie, masque blanc souriant, plateau d'argent.</summary>
            public static GameObject BuildButlerPrefab()
            {
                var root = new GameObject("MaitreDHotel");
                root.AddComponent<NetworkObject>();
                ConfigureTransform(root.AddComponent<NetworkTransform>());
                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = 0.4f;
                agent.height = 2.3f;
                agent.speed = 1.2f;
                agent.acceleration = 30f;
                agent.angularSpeed = 720f;
                agent.stoppingDistance = 0.2f;
                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.15f, 0f);
                col.radius = 0.45f;
                col.height = 2.3f;
                var butler = root.AddComponent<ButlerMonster>();
                var t = root.transform;

                butler.rig = DressButler(t, "MaitreHotel", "Fige_2", out var head, out _, out var plate, out var bell);
                plate.gameObject.SetActive(false); // chez lui, la cloche reste fermée : on ne sait pas ce qu'il y a dessous
                butler.head = head;
                butler.tray = butler.rig.level;
                return SavePrefab(root, "MaitreDHotel");
            }

            /// <summary>
            /// Le corps articulé du Maître d'hôtel et des Serveurs (2,30 m) : queue-de-pie, masque blanc souriant, gants,
            /// plateau d'argent dans la main gauche. « sheet » : sa fiche d'animation ; « pose » : la pose du prefab (photos, menu).
            /// </summary>
            public static PosedRig DressButler(Transform root, string sheet, string pose, out Transform head, out HumanRig rig, out Transform plate, out Transform bell)
            {
                const float scale = 2.3f / 1.8f;
                var body = new GameObject("Corps").transform;
                body.SetParent(root, false);
                body.localScale = Vector3.one * scale;
                var shoes = GetMaterial("ChaussuresCirees", new Color(0.05f, 0.05f, 0.05f), 0.8f);
                rig = Level4Builder.BuildFigure(body, _black, _black, _linen, _black, shoes);
                rig.neutralRest = true;
                rig.neutralPelvis = rig.pelvis.localPosition;
                foreach (var tr in body.GetComponentsInChildren<Transform>(true))
                    if (tr.name is "Haut (nœud)" or "Haut (ceinture nouée)" or "Blanc de l'œil" or "Iris" or "Lèvres" or "Pyjama (col)" or "Cheveux - Coiffure 1" or "Cheveux - Coiffure 2"
                        or "Cheveux (sourcil)" or "Peau (nez)" or "Peau (oreille)" or "Peau (mâchoire)" or "Peau (crâne)" or "Haut (revers)")
                        tr.gameObject.SetActive(false);
                var torso = rig.torso;
                Visual(PrimitiveType.Cube, "Plastron", torso, new Vector3(0f, 0.25f, 0.112f), new Vector3(0.14f, 0.36f, 0.03f), _linen);
                Visual(PrimitiveType.Cube, "Nœud papillon", torso, new Vector3(0f, 0.45f, 0.125f), new Vector3(0.12f, 0.04f, 0.03f), _black);
                for (int i = 0; i < 3; i++)
                    Visual(PrimitiveType.Sphere, "Bouton", torso, new Vector3(0f, 0.14f + i * 0.09f, 0.13f), Vector3.one * 0.016f, _black);
                // Les deux pans de la queue-de-pie, accrochés au bassin.
                foreach (var x in new[] { -0.075f, 0.075f })
                    Visual(PrimitiveType.Cube, "Queue-de-pie", rig.pelvis, new Vector3(x, -0.2f, -0.135f), new Vector3(0.13f, 0.5f, 0.025f), _black, new Vector3(7f, 0f, 0f));
                head = rig.head;
                Visual(PrimitiveType.Sphere, "Cheveux", head, new Vector3(0f, 0.16f, -0.03f), new Vector3(0.24f, 0.18f, 0.23f), _black);
                Visual(PrimitiveType.Sphere, "Masque", head, new Vector3(0f, 0.1f, 0.035f), new Vector3(0.225f, 0.29f, 0.17f), _linen);
                foreach (var x in new[] { -0.046f, 0.046f })
                    Visual(PrimitiveType.Sphere, "Œil", head, new Vector3(x, 0.14f, 0.115f), new Vector3(0.046f, 0.024f, 0.016f), _eyeBlack);
                // Un sourire trop large, en trois morceaux.
                Visual(PrimitiveType.Cube, "Sourire", head, new Vector3(0f, 0.035f, 0.114f), new Vector3(0.06f, 0.008f, 0.008f), _eyeBlack);
                foreach (var x in new[] { -1f, 1f })
                    Visual(PrimitiveType.Cube, "Sourire", head, new Vector3(x * 0.045f, 0.045f, 0.107f), new Vector3(0.04f, 0.008f, 0.008f), _eyeBlack, new Vector3(0f, x * 20f, x * 32f));
                // Le plateau, sur la main gauche (le code le garde horizontal).
                var tray = new GameObject("Plateau d'argent").transform;
                tray.SetParent(rig.elbowL, false);
                tray.localPosition = new Vector3(0f, -0.31f, 0.05f);
                Visual(PrimitiveType.Cylinder, "Plateau", tray, Vector3.zero, new Vector3(0.4f, 0.008f, 0.4f), _steel);
                plate = new GameObject("Assiette garnie").transform;
                plate.SetParent(tray, false);
                Visual(PrimitiveType.Cylinder, "Assiette", plate, new Vector3(0f, 0.016f, 0f), new Vector3(0.22f, 0.006f, 0.22f), _linen);
                Visual(PrimitiveType.Sphere, "Plat du jour", plate, new Vector3(0f, 0.03f, 0f), new Vector3(0.13f, 0.06f, 0.11f), _wood);
                bell = new GameObject("Cloche").transform;
                bell.SetParent(tray, false);
                Visual(PrimitiveType.Sphere, "Dôme", bell, new Vector3(0f, 0.02f, 0f), new Vector3(0.25f, 0.25f, 0.25f), _steel);
                Visual(PrimitiveType.Sphere, "Bouton de cloche", bell, new Vector3(0f, 0.155f, 0f), Vector3.one * 0.035f, _steel);
                var posed = body.gameObject.AddComponent<PosedRig>();
                posed.rig = rig;
                posed.sheet = sheet;
                posed.level = tray;
                posed.Snapshot(pose, 0f);
                return posed;
            }

            // ==================================================================
            // Construction du niveau
            // ==================================================================

            public static void Build(LevelLayout level1)
            {
                _tiles = GetMaterial("Carrelage", Color.white, 0.6f);
                ApplyTexture(_tiles, ProceduralTextures.Tiles(), Color.white, 1.5f);
                _kitchenWall = GetMaterial("Faïence", Color.white, 0.5f);
                ApplyTexture(_kitchenWall, ProceduralTextures.Tiles(), new Color(0.85f, 0.95f, 0.9f), 1f);
                _coldLight = GetMaterial("Givre", new Color(0.7f, 0.85f, 1f), 0.9f, new Color(0.2f, 0.35f, 0.6f));

                var root = new GameObject("Cuisines - Level 2").transform;
                root.position = Origin;
                var ceilings = Group("Plafonds", root);
                var walls = Group("Murs", root);
                var deco = Group("Décoration", root);
                var furniture = Group("Meubles", root);
                var powered = Group("Lumières (courant)", root);
                var emergency = Group("Lumières de secours", root);
                var doors = Group("Portes", root);

                BuildShell(root, ceilings, walls, deco);
                BuildLobby(root, deco, furniture, powered, emergency);
                BuildKitchen(deco, furniture, powered, emergency);
                BuildBackRooms(deco, furniture, powered, doors);
                BuildRestaurant(deco, furniture, powered, emergency, doors);
                BuildExitStairs(deco, furniture, emergency);
                BuildStoreroom(root, ceilings, walls, deco, furniture, powered);
                BuildBanquetHall(root, ceilings, walls, deco, furniture, powered, emergency);
                BuildLayout2(level1, ceilings, doors, powered);
            }

            static void BuildShell(Transform root, Transform ceilings, Transform walls, Transform deco)
            {
                Box("Sol", root, new Vector3(0f, -0.1f, 21f), new Vector3(40.4f, 0.2f, 66.4f), _tiles);
                Box("Plafond", ceilings, new Vector3(0f, H + 0.1f, 21f), new Vector3(40.4f, 0.2f, 66.4f), _ceiling);

                // Sols décoratifs selon les pièces.
                Checker(deco, -6f, 6f, -12f, 0f, 2f, _marble, _marbleDark);
                Box("Parquet du restaurant", deco, new Vector3(0f, 0.01f, 36f), new Vector3(32f, 0.02f, 20f), _parquet, false);
                Box("Pierre de la cave", deco, new Vector3(-16f, 0.01f, 12.5f), new Vector3(8f, 0.02f, 9f), _stone, false);
                Box("Parquet du bureau", deco, new Vector3(16f, 0.01f, 21.5f), new Vector3(8f, 0.02f, 9f), _parquet, false);
                Box("Moquette du salon", deco, new Vector3(-11f, 0.01f, 50f), new Vector3(10f, 0.02f, 8f), _carpet, false);
                Box("Moquette du vestiaire", deco, new Vector3(11f, 0.01f, 50f), new Vector3(10f, 0.02f, 8f), _carpet, false);

                // Murs : faïence dans le service, papier peint au restaurant.
                _wallMat = _kitchenWall;
                _wallHeight = H;
                WallX(walls, -12f, -6f, 6f);                                                       // fond de l'ascenseur
                WallZ(walls, -6f, -12f, 0f);
                WallZ(walls, 6f, -12f, 0f);
                WallX(walls, 0f, -6f, 6f, new Vector2(0f, WideDoor));                               // porte vers le service
                WallZ(walls, -1.5f, 0f, 8f);
                WallZ(walls, 1.5f, 0f, 8f);
                WallX(walls, 8f, -20f, 20f, new Vector2(0f, WideDoor));                             // cuisine (sud)
                WallZ(walls, -12f, 8f, 26f, new Vector2(12.5f, Door), new Vector2(21.5f, Door));   // cuisine (ouest)
                WallZ(walls, 12f, 8f, 26f, new Vector2(12.5f, Door), new Vector2(21.5f, Door));    // cuisine (est)
                WallZ(walls, -20f, 8f, 26f, new Vector2(19.9f, Door));                             // plonge → réserve
                WallZ(walls, 20f, 8f, 26f);
                WallX(walls, 17f, -20f, -12f);
                WallX(walls, 17f, 12f, 20f);
                WallX(walls, 26f, -20f, 20f, new Vector2(-6f, 2f), new Vector2(6f, 2f));            // cuisine → restaurant

                _wallMat = _wallpaper;
                WallZ(walls, -16f, 26f, 54f);
                WallZ(walls, 16f, 26f, 54f, new Vector2(30.5f, Door));                             // restaurant → salle de banquet
                WallX(walls, 46f, -16f, 16f, new Vector2(-11f, Door), new Vector2(0f, 1.9f), new Vector2(11f, Door));
                WallX(walls, 54f, -16f, 16f);
                WallZ(walls, -6f, 46f, 54f);
                WallZ(walls, 6f, 46f, 54f);
            }

            static void BuildLobby(Transform root, Transform deco, Transform furniture, Transform powered, Transform emergency)
            {
                // Ascenseur de service (décor) : deux portes en acier dans des cadres dorés.
                foreach (var x in new[] { -2.6f, 2.6f })
                {
                    Box("Cadre d'ascenseur", deco, new Vector3(x, 1.4f, -11.86f), new Vector3(2.3f, 2.8f, 0.1f), _gold, false);
                    Box("Porte d'ascenseur", deco, new Vector3(x, 1.25f, -11.82f), new Vector3(1.9f, 2.5f, 0.1f), _steel, false);
                    Box("Jointure", deco, new Vector3(x, 1.25f, -11.76f), new Vector3(0.02f, 2.5f, 0.02f), _black, false);
                    Box("Voyant d'étage", deco, new Vector3(x, 2.95f, -11.8f), new Vector3(0.5f, 0.18f, 0.04f), _glow, false);
                }
                Label3D(deco, "ASCENSEUR DE SERVICE", new Vector3(0f, 2.75f, -11.75f), 0f, 0.025f, new Color(1f, 0.8f, 0.35f));
                Label3D(deco, "CUISINES", new Vector3(0f, 2.75f, -0.14f), 180f, 0.03f, new Color(1f, 0.8f, 0.35f));
                Plant(furniture, new Vector3(-5.3f, 0f, -11.3f), 1.1f);
                Plant(furniture, new Vector3(5.3f, 0f, -11.3f), 1.1f);
                Bench(furniture, new Vector3(5.4f, 0f, -6f), -90f);
                // Cachette du hall, pour échapper au Chef sans retourner au spawn.
                Wardrobe(furniture, "le vestiaire du personnel", new Vector3(-5.6f, 0f, -6f), 90f);

                BuildHotelDoor(root, new Vector3(0f, 0f, 0f));
                Container(furniture, ContainerKind.Valise, new Vector3(4.6f, 0f, -1.2f), 180f);

                Lustre(powered, new Vector3(0f, H - 0.55f, -6f), 2.2f, 10f);
                PointLight(emergency, "Secours ascenseur", new Vector3(0f, H - 0.3f, -2f), new Color(1f, 0.25f, 0.2f), 0.8f, 8f, false);

                // Couloir de service : tableau électrique, lumière de secours.
                FuseBoxPanel(furniture, new Vector3(-1.25f, 0f, 4f), 90f);
                Lamp("Lampe service", powered, new Vector3(0f, H - 0.15f, 4f), 1.8f, 7f, false);
                PointLight(emergency, "Secours service", new Vector3(0f, H - 0.3f, 6f), new Color(1f, 0.25f, 0.2f), 0.6f, 6f, false);
            }

            static void BuildKitchen(Transform deco, Transform furniture, Transform powered, Transform emergency)
            {
                // Îlots, fourneaux, plans de travail, étagères, frigo (cachette).
                foreach (var x in new[] { -5f, 5f })
                {
                    Box("Îlot", furniture, new Vector3(x, 0.475f, 17f), new Vector3(1.4f, 0.95f, 5f), _steel);
                    Box("Rail à casseroles", deco, new Vector3(x, 2.3f, 17f), new Vector3(0.05f, 0.05f, 4.5f), _steel, false);
                    for (int i = 0; i < 5; i++)
                        Box("Casserole suspendue", deco, new Vector3(x, 2.05f, 15f + i), new Vector3(0.3f, 0.12f, 0.3f), _steel, false, null, PrimitiveType.Cylinder);
                }
                Box("Fourneaux", furniture, new Vector3(0f, 0.475f, 25.3f), new Vector3(8f, 0.95f, 0.9f), _black);
                for (int i = 0; i < 8; i++)
                    Box("Feu", deco, new Vector3(-3.5f + i, 0.96f, 25.3f), new Vector3(0.35f, 0.01f, 0.35f), _steel, false, null, PrimitiveType.Cylinder);
                Box("Hotte", deco, new Vector3(0f, 2.5f, 25.35f), new Vector3(8.2f, 0.6f, 1.1f), _steel, false);
                foreach (var x in new[] { -8f, 8f })
                    Box("Plan de travail", furniture, new Vector3(x, 0.475f, 8.6f), new Vector3(6f, 0.95f, 0.9f), _steel);
                Box("Étagère à épices", furniture, new Vector3(-11.6f, 1f, 17f), new Vector3(0.6f, 2f, 3f), _wood);
                BuildKitchenCenter(deco, furniture);
                Fridge(furniture, new Vector3(11.55f, 0f, 17f), -90f);
                // Deux placards de plus dans la grande cuisine (côté est et près des fourneaux).
                Wardrobe(furniture, "le placard à provisions", new Vector3(11.6f, 0f, 19.6f), -90f);
                Wardrobe(furniture, "le placard à vaisselle", new Vector3(9.4f, 0f, 25.6f), 180f);
                Container(furniture, ContainerKind.Coffre, new Vector3(-11.6f, 0f, 24.7f), 90f);
                Container(furniture, ContainerKind.Malle, new Vector3(11.6f, 0f, 24.5f), -90f);
                Label3D(deco, "CAVE À VIN", new Vector3(-11.86f, 2.6f, 12.5f), 90f, 0.02f, new Color(1f, 0.8f, 0.35f));
                Label3D(deco, "PLONGE", new Vector3(-11.86f, 2.6f, 21.5f), 90f, 0.02f, new Color(1f, 0.8f, 0.35f));
                Label3D(deco, "CHAMBRE FROIDE", new Vector3(11.86f, 2.6f, 12.5f), -90f, 0.02f, new Color(1f, 0.8f, 0.35f));
                Label3D(deco, "BUREAU DU CHEF", new Vector3(11.86f, 2.6f, 21.5f), -90f, 0.02f, new Color(1f, 0.8f, 0.35f));
                Label3D(deco, "RESTAURANT", new Vector3(0f, 2.7f, 25.86f), 180f, 0.025f, new Color(1f, 0.8f, 0.35f));

                foreach (var x in new[] { -6f, 0f, 6f })
                foreach (var z in new[] { 12f, 21f })
                    Lamp("Néon de cuisine", powered, new Vector3(x, H - 0.15f, z), 1.8f, 8f, false);
                foreach (var z in new[] { 12f, 21f })
                    RoomFill(powered, new Vector3(0f, 0f, z), 12f, new Color(0.9f, 0.95f, 1f));
                PointLight(emergency, "Veilleuse des fourneaux", new Vector3(0f, 1.2f, 24.6f), new Color(0.3f, 0.5f, 1f), 0.5f, 5f, false);
                DressKitchen2(deco, furniture);
            }

            /// <summary>
            /// Le milieu de la cuisine (il était vide) : la passe chaude et ses lampes, un chariot de service,
            /// des caisses de légumes, des sacs de farine, une planche à découper, une marmite, un seau, la grille d'évacuation.
            /// Les allées restent libres (entre les îlots et autour de la passe) pour le Chef et les joueurs.
            /// </summary>
            static void BuildKitchenCenter(Transform deco, Transform furniture)
            {
                var greens = GetMaterial("Legumes verts", new Color(0.25f, 0.5f, 0.2f), 0.3f);
                var carrots = GetMaterial("Carottes", new Color(0.85f, 0.42f, 0.1f), 0.3f);
                var sack = GetMaterial("Toile de sac", new Color(0.72f, 0.64f, 0.48f), 0.1f);
                var heat = GetMaterial("Lampe chauffante", new Color(1f, 0.45f, 0.2f), 0.5f, new Color(1f, 0.35f, 0.1f) * 1.5f);

                // La passe chaude : table inox, étagère haute, lampes chauffantes, assiettes prêtes à partir.
                Box("Passe chaude", furniture, new Vector3(0f, 0.475f, 12f), new Vector3(1f, 0.95f, 2.6f), _steel);
                Box("Étagère de la passe", deco, new Vector3(0f, 1.45f, 12f), new Vector3(0.6f, 0.04f, 2.4f), _steel, false);
                foreach (var z in new[] { 11f, 13f })
                {
                    Box("Montant", deco, new Vector3(0f, 1.2f, z), new Vector3(0.04f, 0.5f, 0.04f), _steel, false);
                    Box("Lampe chauffante", deco, new Vector3(0f, 1.9f, z), new Vector3(0.5f, 0.06f, 0.3f), heat, false);
                    PointLight(deco, "Lueur des lampes chauffantes", new Vector3(0f, 1.6f, z), new Color(1f, 0.5f, 0.25f), 0.8f, 3f, false);
                }
                for (int i = 0; i < 4; i++)
                    Box("Assiette", deco, new Vector3(0f, 0.97f, 10.9f + i * 0.7f), new Vector3(0.32f, 0.02f, 0.32f), _linen, false, null, PrimitiveType.Cylinder);

                // Chariot de service et ses piles d'assiettes.
                Box("Chariot de service", furniture, new Vector3(2.2f, 0.45f, 21.5f), new Vector3(0.9f, 0.9f, 0.55f), _steel);
                Box("Plateau bas", deco, new Vector3(2.2f, 0.18f, 21.5f), new Vector3(0.85f, 0.03f, 0.5f), _steel, false);
                for (int i = 0; i < 3; i++)
                    Box("Pile d'assiettes", deco, new Vector3(1.95f + i * 0.25f, 0.97f, 21.5f), new Vector3(0.22f, 0.08f + i * 0.03f, 0.22f), _linen, false, null, PrimitiveType.Cylinder);

                // Caisses de légumes et sacs de farine.
                for (int i = 0; i < 3; i++)
                {
                    var crate = new Vector3(-2.4f + (i % 2) * 0.7f, 0.18f + (i / 2) * 0.36f, 22.6f);
                    Box("Caisse de légumes", furniture, crate, new Vector3(0.6f, 0.35f, 0.45f), _wood);
                    for (int k = 0; k < 4; k++)
                        Box("Légume", deco, crate + new Vector3(-0.18f + k * 0.12f, 0.2f, 0f), new Vector3(0.1f, 0.08f, 0.1f), i == 1 ? carrots : greens, false, null, PrimitiveType.Sphere);
                }
                foreach (var x in new[] { -8.8f, -8.1f })
                    Box("Sac de farine", furniture, new Vector3(x, 0.3f, 25.2f), new Vector3(0.55f, 0.6f, 0.4f), sack, true, null, PrimitiveType.Capsule);

                // Sur les îlots : planche à découper et couteau, marmite.
                Box("Planche à découper", deco, new Vector3(-5f, 0.97f, 16f), new Vector3(0.6f, 0.03f, 0.4f), _wood, false);
                Box("Couteau", deco, new Vector3(-4.85f, 0.995f, 16.05f), new Vector3(0.03f, 0.01f, 0.28f), _steel, false, new Vector3(0f, 20f, 0f));
                Box("Marmite", deco, new Vector3(5f, 1.12f, 18.2f), new Vector3(0.45f, 0.18f, 0.45f), _steel, false, null, PrimitiveType.Cylinder);

                // Seau et serpillière, grille d'évacuation au sol.
                Box("Seau", furniture, new Vector3(3f, 0.18f, 9.7f), new Vector3(0.32f, 0.18f, 0.32f), _metal, true, null, PrimitiveType.Cylinder);
                Box("Manche de serpillière", deco, new Vector3(3.1f, 0.6f, 9.7f), new Vector3(0.03f, 0.6f, 0.03f), _wood, false, new Vector3(0f, 0f, 12f), PrimitiveType.Cylinder);
                Box("Grille d'évacuation", deco, new Vector3(0f, 0.012f, 17f), new Vector3(0.6f, 0.01f, 0.6f), _black, false);
            }

            static void BuildBackRooms(Transform deco, Transform furniture, Transform powered, Transform doors)
            {
                // Cave à vin (verrouillée) : casiers à bouteilles et tonneaux.
                AnyDoor(doors, new Vector3(-12f, 0f, 12.5f - Door / 2f + 0.02f), 0f, -95f, "la cave à vin", true);
                Box("Casier à vin", furniture, new Vector3(-19.6f, 1.1f, 12.5f), new Vector3(0.6f, 2.2f, 7f), _wood);
                for (float y = 0.3f; y < 2.1f; y += 0.3f)
                    for (float z = 9.4f; z < 15.8f; z += 0.35f)
                        Box("Bouteille", deco, new Vector3(-19.25f, y, z), new Vector3(0.09f, 0.14f, 0.09f), Pick(_bottles), false, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                foreach (var z in new[] { 10f, 14.5f })
                    Box("Tonneau", furniture, new Vector3(-14.5f, 0.55f, z), new Vector3(1.1f, 0.7f, 1.1f), _wood, true, new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                Container(furniture, ContainerKind.Malle, new Vector3(-16f, 0f, 16.4f), 180f, false, true);
                Lamp("Lampe de cave", powered, new Vector3(-16f, H - 0.15f, 12.5f), 1.2f, 7f, false);
                RoomFill(powered, new Vector3(-16f, 0f, 12.5f), 8f);

                // Plonge : éviers, piles d'assiettes, placard (cachette).
                AnyDoor(doors, new Vector3(-12f, 0f, 21.5f - Door / 2f + 0.02f), 0f, -95f, "la plonge", false);
                // Les éviers laissent la place à la porte de la réserve (z 19,1 à 20,7).
                Box("Éviers", furniture, new Vector3(-19.5f, 0.475f, 23.25f), new Vector3(0.8f, 0.95f, 3.5f), _steel);
                for (int i = 0; i < 4; i++)
                    Box("Pile d'assiettes", deco, new Vector3(-19.5f, 1.05f, 22f + i * 0.9f), new Vector3(0.3f, 0.1f + i * 0.03f, 0.3f), _linen, false, null, PrimitiveType.Cylinder);
                Wardrobe(furniture, "le placard à balais", new Vector3(-19.6f, 0f, 18f), 90f);
                Container(furniture, ContainerKind.Coffre, new Vector3(-14f, 0f, 25.4f), 180f);
                Lamp("Lampe de plonge", powered, new Vector3(-16f, H - 0.15f, 21.5f), 1.4f, 7f, false);
                RoomFill(powered, new Vector3(-16f, 0f, 21.5f), 8f);

                // Chambre froide (verrouillée) : lumière bleue, étagères givrées, carcasses suspendues.
                AnyDoor(doors, new Vector3(12f, 0f, 12.5f - Door / 2f + 0.02f), 0f, 95f, "la chambre froide", true);
                Box("Étagères givrées", furniture, new Vector3(19.6f, 1f, 12.5f), new Vector3(0.6f, 2f, 7f), _steel);
                for (int i = 0; i < 4; i++)
                {
                    float z = 10f + i * 1.6f;
                    Box("Crochet", deco, new Vector3(15.5f, 2.9f, z), new Vector3(0.03f, 0.4f, 0.03f), _steel, false);
                    Box("Carcasse", furniture, new Vector3(15.5f, 1.95f, z), new Vector3(0.45f, 0.75f, 0.35f), _paleSkin, true, null, PrimitiveType.Capsule);
                }
                Container(furniture, ContainerKind.Coffre, new Vector3(17.5f, 0f, 8.4f), 0f, false, true);
                foreach (var z in new[] { 10f, 15f })
                    PointLight(powered, "Lumière froide", new Vector3(16f, H - 0.3f, z), new Color(0.55f, 0.75f, 1f), 1.6f, 7f, false);
                RoomFill(powered, new Vector3(16f, 0f, 12.5f), 8f, new Color(0.6f, 0.8f, 1f));
                Box("Givre au plafond", deco, new Vector3(16f, H - 0.02f, 12.5f), new Vector3(7.6f, 0.02f, 8.6f), _coldLight, false);

                // Bureau du chef (verrouillé) : bureau, livres de recettes, coffre-fort.
                AnyDoor(doors, new Vector3(12f, 0f, 21.5f - Door / 2f + 0.02f), 0f, 95f, "le bureau du chef", true);
                Box("Bureau", furniture, new Vector3(16.5f, 0.4f, 20.5f), new Vector3(2f, 0.8f, 1f), _wood);
                Armchair(furniture, new Vector3(16.5f, 0f, 21.8f), 180f);
                Bookshelf(furniture, new Vector3(16f, 0f, 25.65f), 5f, 180f);
                Container(furniture, ContainerKind.CoffreFort, new Vector3(19.6f, 0f, 18.2f), -90f, false, true);
                Painting(deco, new Vector3(19.87f, 1.9f, 22f), -90f, 1.2f, 0.9f);
                Lamp("Lampe du bureau", powered, new Vector3(16f, H - 0.15f, 21.5f), 1.4f, 7f, false);
                RoomFill(powered, new Vector3(16f, 0f, 21.5f), 8f);
                DressBackRooms(deco, furniture, powered);
            }

            static void BuildRestaurant(Transform deco, Transform furniture, Transform powered, Transform emergency, Transform doors)
            {
                // Grande salle : tables nappées, bar, pupitre du maître d'hôtel, lustres, fenêtres.
                Rug(deco, new Vector3(0f, 0f, 37f), new Vector2(20f, 14f), _redCarpet);
                foreach (var x in new[] { -9f, 0f, 9f })
                foreach (var z in new[] { 32f, 41f })
                {
                    if (x == 0f && z == 41f) continue; // place pour l'escalier de sortie
                    RoundTable(furniture, new Vector3(x, 0f, z));
                    for (int c = 0; c < 4; c++)
                    {
                        float a = c * 90f + 45f;
                        var dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                        Chair(furniture, new Vector3(x, 0f, z) + dir * 1.15f, a + 180f);
                    }
                }
                Box("Bar", furniture, new Vector3(14.9f, 0.55f, 36f), new Vector3(1f, 1.1f, 8f), _wood);
                Box("Plateau du bar", deco, new Vector3(14.9f, 1.13f, 36f), new Vector3(1.2f, 0.06f, 8.2f), _marble, false);
                Box("Pupitre du maître d'hôtel", furniture, new Vector3(-3f, 0.55f, 28f), new Vector3(0.8f, 1.1f, 0.6f), _wood);
                Label3D(deco, "Le Grand Restaurant", new Vector3(0f, 2.6f, 45.85f), 180f, 0.035f, new Color(1f, 0.8f, 0.35f));
                foreach (var z in new[] { 31f, 41f })
                {
                    Window(deco, new Vector3(-16f, 1.8f, z), 90f, 1.6f, 1.8f, true);
                    Painting(deco, new Vector3(15.87f, 2.1f, z == 31f ? 35f : z), -90f, 1.4f, 1f); // pas au-dessus de la porte de la salle de banquet
                }
                Container(furniture, ContainerKind.Valise, new Vector3(-15.4f, 0f, 36f), 90f);
                Container(furniture, ContainerKind.Coffre, new Vector3(15.4f, 0f, 43.5f), -90f);
                Plant(furniture, new Vector3(-15f, 0f, 45f), 1.2f);
                Plant(furniture, new Vector3(-15f, 0f, 27f), 1.2f);
                // Les buffets de la salle (cachettes) : un de chaque côté.
                Wardrobe(furniture, "le buffet de la salle", new Vector3(-15.6f, 0f, 33.8f), 90f);
                Wardrobe(furniture, "le buffet du bar", new Vector3(15.6f, 0f, 28.2f), -90f);

                foreach (var x in new[] { -8f, 0f, 8f })
                foreach (var z in new[] { 31f, 41f })
                    Lustre(powered, new Vector3(x, H - 0.55f, z), 1.8f, 9f);
                foreach (var x in new[] { -8f, 8f })
                foreach (var z in new[] { 31f, 41f })
                    RoomFill(powered, new Vector3(x, 0f, z), 10f);
                // Quelques bougies restent allumées pendant les coupures.
                foreach (var x in new[] { -9f, 9f })
                    PointLight(emergency, "Bougie de table", new Vector3(x, 1.1f, 32f), new Color(1f, 0.6f, 0.3f), 0.6f, 4f, false);

                // Salon privé (verrouillé) et vestiaire (cachettes).
                AnyDoor(doors, new Vector3(-11f - Door / 2f + 0.02f, 0f, 46f), 90f, -95f, "le salon privé", true);
                Box("Table du salon", furniture, new Vector3(-11f, 0.4f, 50.5f), new Vector3(2.4f, 0.8f, 1.2f), _wood);
                Sofa(furniture, new Vector3(-11f, 0f, 52.8f), 180f);
                Container(furniture, ContainerKind.Coffre, new Vector3(-14.8f, 0f, 53.4f), 180f, false, true);
                Painting(deco, new Vector3(-11f, 2f, 53.87f), 180f, 1.6f, 1f);
                Lamp("Lampe du salon", powered, new Vector3(-11f, H - 0.15f, 50f), 1.4f, 7f, false);
                RoomFill(powered, new Vector3(-11f, 0f, 50f), 8f);

                AnyDoor(doors, new Vector3(11f - Door / 2f + 0.02f, 0f, 46f), 90f, -95f, "le vestiaire", false);
                Wardrobe(furniture, "l'armoire du vestiaire", new Vector3(8f, 0f, 53.6f), 180f);
                Wardrobe(furniture, "le grand placard", new Vector3(15.6f, 0f, 50f), -90f);
                Container(furniture, ContainerKind.Valise, new Vector3(11f, 0f, 53.4f), 180f);
                Lamp("Lampe du vestiaire", powered, new Vector3(11f, H - 0.15f, 50f), 1.4f, 7f, false);
                RoomFill(powered, new Vector3(11f, 0f, 50f), 8f);
                DressRestaurant(deco, furniture, powered);
            }

            /// <summary>
            /// Agrandissement (ouest) : la réserve derrière la plonge (x -34..-20, z 8..26). Des rangées d'étagères
            /// métalliques forment des allées (on s'y faufile pour semer le Chef), sacs, caisses et conserves,
            /// un monte-charge grillagé au fond, néons qui grésillent, une armoire à balais (cachette) et des coffres.
            /// </summary>
            static void BuildStoreroom(Transform root, Transform ceilings, Transform walls, Transform deco, Transform furniture, Transform powered)
            {
                const float x0 = -34f, x1 = -20f, z0 = 8f, z1 = 26f;
                float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
                // Sol en 6 dalles : Unity limite le nombre de lumières par objet, une seule grande dalle resterait noire.
                for (int i = 0; i < 2; i++)
                for (int j = 0; j < 3; j++)
                {
                    float a = x0 + (x1 - x0) * i / 2f, b = x0 + (x1 - x0) * (i + 1) / 2f;
                    float c = z0 + (z1 - z0) * j / 3f, d = z0 + (z1 - z0) * (j + 1) / 3f;
                    Box("Sol de la réserve", root, new Vector3((a + b) / 2f, -0.1f, (c + d) / 2f), new Vector3(b - a + 0.2f, 0.2f, d - c + 0.2f), _stone);
                }
                Box("Plafond de la réserve", ceilings, new Vector3(cx, H + 0.1f, cz), new Vector3(x1 - x0 + 0.4f, 0.2f, z1 - z0 + 0.4f), _ceiling);
                _wallMat = _kitchenWall;
                _wallHeight = H;
                WallZ(walls, x0, z0, z1);
                WallX(walls, z0, x0, x1);
                WallX(walls, z1, x0, x1);
                Label3D(deco, "RÉSERVE", new Vector3(-19.86f, 2.6f, 19.9f), 90f, 0.02f, new Color(1f, 0.8f, 0.35f));

                var cans = GetMaterial("Conserves", new Color(0.6f, 0.55f, 0.5f), 0.6f);
                // Acier peint sombre : un métal clair, de près sous la lampe torche, faisait une grosse tache blanche.
                var shelfSteel = GetMaterial("EtagereReserve", new Color(0.2f, 0.23f, 0.25f), 0.35f);
                var sack = GetMaterial("Toile de sac", new Color(0.72f, 0.64f, 0.48f), 0.1f);
                // Trois rangées d'étagères (allées est-ouest entre elles), avec des passages au milieu et aux bouts.
                foreach (var x in new[] { -30.5f, -27f, -23.5f })
                foreach (var (za, zb) in new[] { (10f, 15.6f), (17.4f, 23.8f) })
                {
                    float len = zb - za, mid = (za + zb) / 2f;
                    Box("Étagère métallique", furniture, new Vector3(x, 1.1f, mid), new Vector3(0.6f, 2.2f, len), shelfSteel);
                    for (float y = 0.45f; y < 2.1f; y += 0.55f)
                        for (float z = za + 0.3f; z < zb - 0.2f; z += 0.5f)
                        {
                            int kind = Mathf.Abs(Mathf.RoundToInt(x * 7f + z * 3f + y * 11f)) % 3;
                            if (kind == 0) Box("Conserves", deco, new Vector3(x, y + 0.12f, z), new Vector3(0.45f, 0.22f, 0.3f), cans, false);
                            else if (kind == 1) Box("Carton", deco, new Vector3(x, y + 0.15f, z), new Vector3(0.5f, 0.28f, 0.4f), _wood, false);
                        }
                }
                // Sacs de farine et de pommes de terre, palette, caisses.
                for (int i = 0; i < 6; i++)
                    Box("Sac", furniture, new Vector3(-33.2f + (i % 3) * 0.6f, 0.3f + (i / 3) * 0.45f, 24.8f), new Vector3(0.55f, 0.55f, 0.4f), sack, true, null, PrimitiveType.Capsule);
                Box("Palette", furniture, new Vector3(-21.4f, 0.08f, 10f), new Vector3(1.2f, 0.16f, 1f), _wood);
                for (int i = 0; i < 3; i++)
                    Box("Caisse", furniture, new Vector3(-21.4f, 0.4f + i * 0.5f, 10f), new Vector3(0.9f - i * 0.1f, 0.48f, 0.8f), _wood);

                // Monte-charge grillagé au fond (décor) : cabine, grille, bouton d'appel.
                var lift = new Vector3(-32.6f, 0f, 9.5f);
                Box("Cabine du monte-charge", deco, lift + new Vector3(0f, 1.3f, 0f), new Vector3(2.2f, 2.6f, 2.4f), _steel, true);
                for (int i = 0; i < 9; i++)
                    Box("Grille", deco, lift + new Vector3(1.12f, 1.3f, -1.1f + i * 0.275f), new Vector3(0.03f, 2.5f, 0.03f), _black, false);
                Box("Bouton d'appel", deco, lift + new Vector3(1.15f, 1.3f, 1.4f), new Vector3(0.02f, 0.2f, 0.12f), _lever, false);
                Label3D(deco, "MONTE-CHARGE", lift + new Vector3(1.16f, 2.75f, 0f), 90f, 0.012f, new Color(1f, 0.85f, 0.4f));

                // Cachette, coffres.
                Wardrobe(furniture, "l'armoire à balais", new Vector3(-33.6f, 0f, 17f), 90f);
                Container(furniture, ContainerKind.Coffre, new Vector3(-25.2f, 0f, 16.5f), 0f);
                Container(furniture, ContainerKind.Malle, new Vector3(-28.8f, 0f, 24.9f), 180f);
                Container(furniture, ContainerKind.Valise, new Vector3(-21.6f, 0f, 24.7f), 180f);

                // Néons de réserve (froids, qui grésillent un peu) et une lueur d'appoint.
                foreach (var z in new[] { 11f, 17f, 23f })
                    Lamp("Néon de la réserve", powered, new Vector3(-27f, H - 0.15f, z), 3f, 9f, z > 20f);
                foreach (var z in new[] { 11.5f, 17.5f, 23.5f })
                    PointLight(powered, "Lumière d'appoint", new Vector3(-27f, 2.1f, z), new Color(0.85f, 0.92f, 1f), 8f, 8f, false);
            }

            /// <summary>
            /// Agrandissement (est) : la salle de banquet, derrière une porte du restaurant (x 16..34, z 26..46).
            /// Une longue table dressée et ses chaises, une petite scène avec rideau et micro, un buffet,
            /// deux lustres, des fenêtres, deux placards (cachettes) et des coffres.
            /// </summary>
            static void BuildBanquetHall(Transform root, Transform ceilings, Transform walls, Transform deco, Transform furniture, Transform powered, Transform emergency)
            {
                const float x0 = 16f, x1 = 34f, z0 = 26f, z1 = 46f;
                float cx = (x0 + x1) / 2f, cz = (z0 + z1) / 2f;
                // Sol en 4 dalles (même raison que la réserve : limite de lumières par objet).
                float fw = x1 - x0 - 3.6f, fd = z1 - z0 + 0.4f;      // même emprise qu'avant : centrée en (cx + 2, cz)
                for (int i = 0; i < 2; i++)
                for (int j = 0; j < 2; j++)
                {
                    var center = new Vector3(cx + 2f + (i - 0.5f) * fw / 2f, -0.1f, cz + (j - 0.5f) * fd / 2f);
                    Box("Sol de la salle de banquet", root, center, new Vector3(fw / 2f + 0.05f, 0.2f, fd / 2f + 0.05f), _parquet);
                }
                Box("Plafond de la salle de banquet", ceilings, new Vector3(cx + 2f, H + 0.1f, cz), new Vector3(x1 - x0 - 3.6f, 0.2f, z1 - z0 + 0.4f), _ceiling);
                _wallMat = _wallpaper;
                _wallHeight = H;
                WallZ(walls, x1, z0, z1);
                WallX(walls, z0, 20f, x1);
                WallX(walls, z1, x0, x1);
                Label3D(deco, "SALLE DE BANQUET", new Vector3(15.86f, 2.65f, 30.5f), -90f, 0.018f, new Color(1f, 0.8f, 0.35f));

                // Grande table dressée (nappe, chandeliers, assiettes) et chaises des deux côtés.
                Rug(deco, new Vector3(24.5f, 0f, 36f), new Vector2(6f, 15f), _redCarpet);
                Box("Table de banquet", furniture, new Vector3(24.5f, 0.4f, 36f), new Vector3(1.6f, 0.8f, 12f), _wood);
                Box("Nappe", deco, new Vector3(24.5f, 0.81f, 36f), new Vector3(1.75f, 0.02f, 12.1f), _linen, false);
                for (int i = 0; i < 8; i++)
                {
                    float z = 30.8f + i * 1.5f;
                    Chair(furniture, new Vector3(23.1f, 0f, z), 90f);
                    Chair(furniture, new Vector3(25.9f, 0f, z), -90f);
                    foreach (var x in new[] { 24f, 25f })
                        Box("Assiette", deco, new Vector3(x, 0.83f, z), new Vector3(0.3f, 0.01f, 0.3f), _linen, false, null, PrimitiveType.Cylinder);
                }
                foreach (var z in new[] { 32f, 36f, 40f })
                    Candle(emergency, new Vector3(24.5f, 1.05f, z));

                // Petite scène au fond (côté est) : estrade, rideau de velours, pied de micro.
                Box("Estrade", furniture, new Vector3(32f, 0.2f, 36f), new Vector3(3.8f, 0.4f, 8f), _wood);
                Box("Nez de l'estrade", deco, new Vector3(30.1f, 0.39f, 36f), new Vector3(0.05f, 0.03f, 8f), _gold, false);
                for (int i = 0; i < 12; i++)
                    Box("Rideau de scène", deco, new Vector3(33.75f - (i % 2) * 0.06f, H / 2f, 32.3f + i * 0.65f), new Vector3(0.12f, H, 0.6f), _velvet, false);
                Box("Pied de micro", deco, new Vector3(31f, 1.05f, 36f), new Vector3(0.03f, 0.65f, 0.03f), _black, false, null, PrimitiveType.Cylinder);
                Box("Micro", deco, new Vector3(31f, 1.72f, 36f), new Vector3(0.06f, 0.1f, 0.06f), _metal, false, null, PrimitiveType.Sphere);

                // Buffet le long du mur nord, plantes, fenêtres et tableaux.
                Box("Buffet", furniture, new Vector3(23f, 0.45f, 45.3f), new Vector3(6f, 0.9f, 0.8f), _wood);
                for (int i = 0; i < 5; i++)
                    Box("Plat", deco, new Vector3(20.6f + i * 1.2f, 0.95f, 45.3f), new Vector3(0.45f, 0.1f, 0.45f), _steel, false, null, PrimitiveType.Cylinder);
                Plant(furniture, new Vector3(17f, 0f, 45f), 1.2f);
                Plant(furniture, new Vector3(29.5f, 0f, 27f), 1.2f);
                foreach (var x in new[] { 22f, 28f })
                    Window(deco, new Vector3(x, 1.8f, 26f), 0f, 1.6f, 1.8f, true);
                Painting(deco, new Vector3(20f, 2f, 45.87f), 180f, 1.6f, 1.1f);

                // Cachettes et coffres.
                Wardrobe(furniture, "l'armoire à nappes", new Vector3(33.6f, 0f, 28.5f), -90f);
                Wardrobe(furniture, "le placard de la scène", new Vector3(33.6f, 0f, 43.5f), -90f);
                Container(furniture, ContainerKind.Coffre, new Vector3(17f, 0f, 41f), 90f);
                Container(furniture, ContainerKind.Malle, new Vector3(32.5f, 0.4f, 39f), -90f);
                Container(furniture, ContainerKind.Valise, new Vector3(19.5f, 0f, 27f), 0f);

                foreach (var z in new[] { 31f, 41f })
                    Lustre(powered, new Vector3(24.5f, H - 0.55f, z), 2.2f, 10f);
                // Lumières d'appoint chaudes, réparties dans la salle (20 m de long, les lustres seuls ne suffisent pas).
                foreach (var x in new[] { 21f, 29f })
                foreach (var z in new[] { 30f, 36f, 42f })
                    PointLight(powered, "Lumière d'appoint", new Vector3(x, 2.1f, z), new Color(1f, 0.82f, 0.6f), 7f, 8f, false);
            }

            /// <summary>
            /// Escalier du restaurant vers la porte de sortie (contre le mur du fond) : 5 marches, palier,
            /// rambardes dorées, double porte scellée avec voyant (rouge / vert), panneau « SORTIE ».
            /// </summary>
            static void BuildExitStairs(Transform deco, Transform furniture, Transform emergency)
            {
                const float stepH = 0.2f, stepD = 0.4f, width = 4f, top = 1f;
                for (int i = 0; i < 5; i++)
                {
                    float h = stepH * (i + 1);
                    Box("Marche", furniture, new Vector3(0f, h / 2f, 41.2f + i * stepD), new Vector3(width, h, stepD), _wood);
                    Box("Nez de marche", deco, new Vector3(0f, h + 0.005f, 41.02f + i * stepD), new Vector3(width, 0.01f, 0.04f), _gold, false);
                }
                Box("Palier", furniture, new Vector3(0f, top / 2f, 44.55f), new Vector3(width, top, 3.1f), _wood);
                Box("Tapis du palier", deco, new Vector3(0f, top + 0.01f, 44.55f), new Vector3(width - 0.4f, 0.02f, 2.8f), _redCarpet, false);
                foreach (var x in new[] { -width / 2f, width / 2f })
                {
                    Box("Rambarde", furniture, new Vector3(x, top + 0.45f, 44.55f), new Vector3(0.06f, 0.9f, 3.1f), _gold);
                    Box("Rampe", furniture, new Vector3(x, 0.75f, 42f), new Vector3(0.06f, 0.06f, 2.2f), _gold, true, new Vector3(-27f, 0f, 0f));
                    Box("Poteau", deco, new Vector3(x, 0.5f, 41.05f), new Vector3(0.08f, 1f, 0.08f), _gold, false);
                }

                // Double porte dans le mur du fond (z = 46), au niveau du palier.
                var root = Pivot(furniture, "Porte de sortie", new Vector3(0f, top, 46f), 0f);
                var col = root.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 1.1f, 0f);
                col.size = new Vector3(1.9f, 2.2f, 0.3f);
                var exit = root.gameObject.AddComponent<ExitDoor>();
                var left = Pivot(root, "Battant gauche", new Vector3(-0.92f, 0f, 0f), 0f);
                var right = Pivot(root, "Battant droit", new Vector3(0.92f, 0f, 0f), 0f);
                Box("Bois", left, new Vector3(0.46f, 1.1f, 0f), new Vector3(0.9f, 2.2f, 0.1f), _wood, false);
                Box("Bois", right, new Vector3(-0.46f, 1.1f, 0f), new Vector3(0.9f, 2.2f, 0.1f), _wood, false);
                Box("Poignée", left, new Vector3(0.82f, 1.05f, -0.07f), new Vector3(0.05f, 0.35f, 0.05f), _gold, false);
                Box("Poignée", right, new Vector3(-0.82f, 1.05f, -0.07f), new Vector3(0.05f, 0.35f, 0.05f), _gold, false);
                Box("Sceau", left, new Vector3(0.88f, 1.5f, -0.06f), new Vector3(0.12f, 0.3f, 0.03f), _lever, false);
                SetStaticRecursively(left, false);
                SetStaticRecursively(right, false);
                Box("Encadrement", deco, new Vector3(0f, top + 1.15f, 46.05f), new Vector3(2.2f, 2.35f, 0.08f), _gold, false);
                // Le passage derrière la porte (sol de l'escalier de service).
                Box("Sol de l'escalier de service", furniture, new Vector3(0f, top / 2f, 50f), new Vector3(12f, top, 8f), _stone);

                var lamp = Box("Voyant de sortie", root, new Vector3(0f, 2.45f, -0.08f), Vector3.one * 0.14f, _glow, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                exit.statusLamp = lamp.GetComponent<Renderer>();
                var light = PointLight(emergency, "Lumière de sortie", new Vector3(0f, top + 2.3f, 45.3f), Color.red, 1.2f, 6f, false);
                light.gameObject.isStatic = false;
                exit.statusLight = light;
                Label3D(deco, "SORTIE", new Vector3(0f, top + 2.75f, 45.9f), 180f, 0.03f, new Color(1f, 0.8f, 0.35f));
                exit.leftLeaf = left;
                exit.rightLeaf = right;
                var audio = root.gameObject.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                Spatial(audio, 2f, 25f);
                exit.audioSource = audio;
            }
            /// <summary>Tableau électrique mural : coffret, voyant, panneau « DANGER », lumière dédiée.</summary>
            static void FuseBoxPanel(Transform parent, Vector3 position, float facing)
            {
                var root = Pivot(parent, "Tableau électrique", position, facing);
                var box = Box("Coffret", root, new Vector3(0f, 1.45f, 0f), new Vector3(0.7f, 0.9f, 0.25f), _metal);
                var fuseBox = box.AddComponent<FuseBox>();
                Box("Porte du coffret", root, new Vector3(0f, 1.45f, 0.13f), new Vector3(0.62f, 0.82f, 0.02f), _steel, false);
                Box("Panneau danger", root, new Vector3(0f, 1.75f, 0.145f), new Vector3(0.3f, 0.12f, 0.01f), _lever, false);
                Box("Manette", root, new Vector3(0.22f, 1.35f, 0.17f), new Vector3(0.05f, 0.2f, 0.05f), _black, false);
                var lamp = Box("Voyant", root, new Vector3(-0.2f, 1.2f, 0.16f), Vector3.one * 0.07f, _glow, false, null, PrimitiveType.Sphere);
                lamp.isStatic = false;
                fuseBox.statusLamp = lamp.GetComponent<Renderer>();
                var light = PointLight(root, "Lumière du tableau", new Vector3(0f, 1.6f, 0.5f), Color.green, 0.8f, 3f, false);
                light.gameObject.isStatic = false;
                fuseBox.statusLight = light;
                Label3D(root, "TABLEAU ÉLECTRIQUE", new Vector3(0f, 2.05f, 0.14f), 0f, 0.012f, new Color(1f, 0.85f, 0.4f));
            }

            static void BuildLayout2(LevelLayout level1, Transform ceilings, Transform doors, Transform powered)
            {
                var go = new GameObject("LevelLayout - Level 2");
                var layout = go.AddComponent<LevelLayout>();
                layout.levelNumber = 2;
                layout.levelName = "les cuisines et le restaurant";
                layout.hasPowerCuts = true;
                layout.poweredLights = powered;
                var t = go.transform;

                layout.playerSpawnPoints = Points(Group("Spawn joueurs", t), 0f,
                    W(-1.5f, 0f, -9f), W(1.5f, 0f, -9f), W(-1.5f, 0f, -7f), W(1.5f, 0f, -7f));
                layout.shopSpawnPoints = level1.shopSpawnPoints;
                layout.cartSpawn = Point(t, "Chariot", W(3.5f, 0f, -8f), 0f);

                layout.lootPoints = Points(Group("Butin", t), 0f,
                    // Cuisine
                    W(-5f, 0.97f, 15f), W(-5f, 0.97f, 19f), W(5f, 0.97f, 15f), W(5f, 0.97f, 19f),
                    W(-8f, 0.97f, 8.6f), W(8f, 0.97f, 8.6f), W(-10f, 0f, 12f), W(10f, 0f, 21f), W(2.5f, 0f, 23.5f),
                    // Couloir, plonge, cave, chambre froide, bureau
                    W(0.9f, 0f, 2f), W(-19.5f, 0.97f, 24.5f), W(-15f, 0f, 19f),
                    W(-16f, 0f, 9.5f), W(-13.5f, 0f, 15.5f), W(18.5f, 0f, 15.5f), W(14f, 0f, 9.5f),
                    W(16.5f, 0.82f, 20.5f), W(13.5f, 0f, 24.5f),
                    // Restaurant
                    W(-9f, 0.82f, 32f), W(0f, 0.82f, 32f), W(9f, 0.82f, 32f), W(-9f, 0.82f, 41f), W(9f, 0.82f, 41f),
                    W(14.9f, 1.17f, 34f), W(14.9f, 1.17f, 38f), W(-3f, 1.12f, 28f),
                    // Salon privé, vestiaire
                    W(-11f, 0.82f, 50.5f), W(-8f, 0f, 47.5f), W(13f, 0f, 47.5f), W(9f, 0f, 49f),
                    // Réserve (agrandissement ouest)
                    W(-30.5f, 0f, 16.5f), W(-23.5f, 0f, 16.5f), W(-27f, 0f, 9f), W(-33f, 0f, 21f), W(-22f, 0f, 22f),
                    // Salle de banquet (agrandissement est)
                    W(24f, 0.83f, 31.5f), W(25f, 0.83f, 39f), W(32f, 0.4f, 34f), W(21f, 0.92f, 45.3f), W(30f, 0f, 44.5f), W(18f, 0f, 33f));
                // Fusibles : à des endroits visibles et accessibles (jamais derrière une porte verrouillée).
                layout.fusePoints = Points(Group("Fusibles", t), 0f,
                    W(0.9f, 0f, 6.5f), W(-5f, 0.97f, 17f), W(5f, 0.97f, 17f), W(-19.5f, 0.97f, 22.4f),
                    W(14.9f, 1.17f, 36f), W(4f, 0f, -3f), W(-9f, 0.82f, 41f),
                    W(-25.2f, 0f, 19.5f), W(23f, 0.92f, 45.3f));
                // Une lampe torche cachée dans la cuisine : sous un îlot, derrière l'étagère à épices, au bout d'un plan de travail.
                layout.flashlightPoints = Points(Group("Lampe torche cachée", t), 0f,
                    W(-5.85f, 0.02f, 15.2f), W(5.85f, 0.02f, 18.8f), W(-11.1f, 0.02f, 18.7f), W(10.6f, 0.97f, 8.6f), W(-2.6f, 0.02f, 24.6f));
                layout.pianoRoomLootPoints = new Transform[0];
                layout.mapPiecePoints = new Transform[0];
                layout.spiderSpawnPoints = new Transform[0];
                layout.patrolPoints = Points(Group("Patrouille", t), 0f,
                    W(0f, 0f, 4f), W(0f, 0f, 12f), W(0f, 0f, 21f), W(-8f, 0f, 12f), W(-8f, 0f, 22f), W(8f, 0f, 12f), W(8f, 0f, 22f),
                    W(-16f, 0f, 21.5f), W(-16f, 0f, 12.5f), W(16f, 0f, 12.5f), W(16f, 0f, 21.5f),
                    W(-6f, 0f, 29f), W(6f, 0f, 29f), W(0f, 0f, 36f), W(-12f, 0f, 37f), W(12f, 0f, 37f),
                    // Réserve et salle de banquet
                    W(-25.2f, 0f, 12f), W(-25.2f, 0f, 22f), W(-32f, 0f, 16.5f), W(-21.5f, 0f, 16.5f),
                    W(21f, 0f, 31f), W(21f, 0f, 42f), W(28f, 0f, 30f), W(28f, 0f, 43f));
                // Le Chef commence au restaurant avec le Maître d'hôtel et y reste au moins 15 s.
                layout.chefSpawn = Point(t, "Apparition du Chef", W(-6f, 0f, 36f), 180f);
                layout.butlerSpawn = Point(t, "Apparition du Maître d'hôtel", W(8f, 0f, 43f), 180f);
                layout.chefStartArea = new Bounds(W(0f, 1.5f, 36f), new Vector3(32f, 4f, 20f));
                layout.chefStartPoints = Points(Group("Restaurant (début du Chef)", t), 0f,
                    W(-12f, 0f, 30f), W(-4f, 0f, 29f), W(4f, 0f, 29f), W(12f, 0f, 30f), W(-12f, 0f, 43f), W(5f, 0f, 37f), W(-5f, 0f, 37f));

                // Fin de l'étage : porte en haut de l'escalier du restaurant (3/3 bouts de carte).
                layout.hasExitDoor = true;
                layout.exitZone = new Bounds(W(0f, 1.5f, 42.5f), new Vector3(9f, 4f, 7.6f));

                float oz = Origin.z;
                layout.rooms = new[]
                {
                    Room("Ascenseur", -6f, 6f, -12f + oz, 0f + oz),
                    Room("Service", -1.5f, 1.5f, 0f + oz, 8f + oz),
                    Room("Grande cuisine", -12f, 12f, 8f + oz, 26f + oz),
                    Room("Cave à vin", -20f, -12f, 8f + oz, 17f + oz),
                    Room("Plonge", -20f, -12f, 17f + oz, 26f + oz),
                    Room("Chambre froide", 12f, 20f, 8f + oz, 17f + oz),
                    Room("Bureau du chef", 12f, 20f, 17f + oz, 26f + oz),
                    Room("Restaurant", -16f, 16f, 26f + oz, 46f + oz),
                    Room("Salon privé", -16f, -6f, 46f + oz, 54f + oz),
                    Room("Vestiaire", 6f, 16f, 46f + oz, 54f + oz),
                    Room("Réserve", -34f, -20f, 8f + oz, 26f + oz),
                    Room("Salle de banquet", 16f, 34f, 26f + oz, 46f + oz),
                };
                layout.mapBounds = new Bounds(W(0f, 0f, 21f), new Vector3(69f, 10f, 68f));
                layout.hidingSpots = HidingSpots.ToArray();
                layout.containers = Containers.ToArray();
                layout.doors = Doors.ToArray();
                // Les portes de cet étage sont dans « doors » (pas dans Doors via RoomDoor) : on les récupère.
                layout.doors = doors.GetComponentsInChildren<HotelRoomDoor>();

                layout.spawnZone = new Bounds(W(0f, 1.5f, -6f), new Vector3(12f, 3.2f, 12f));
                layout.pianoRoom = new Bounds(W(0f, -50f, 0f), Vector3.zero); // pas de salle du piano ici
                layout.navMeshBounds = new Bounds(W(0f, 1.6f, 21f), new Vector3(70f, 5f, 68f));
                layout.navMeshIgnore = new[] { ceilings, doors };
            }
        }
    }
}
