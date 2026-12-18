using System.Collections.Generic;
using HotelDeNuit.Monsters;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Level 3 : les deux monstres redessinés (v3).
        /// - La Femme de Ménage : 2,20 m, très mince, longue robe noire victorienne, tablier et bonnet tachés,
        ///   masque de porcelaine fêlé au sourire rouge, longs gants jaunes qui gouttent, trousseau de clés (clé rouge),
        ///   chariot à linge avec sac de toile (le prisonnier y est pendant l'Escorte) et roues qui grincent.
        /// - Les chevaliers en statue : armure complète en calcaire gris, mousse dans les creux, fissures (braise #FF6A1A
        ///   quand ils chassent), deux yeux dans la fente du heaume, épée plantée devant les pieds, socle gravé à leur nom.
        /// Modèles provisoires en formes simples (pivots animés par MaidRig / KnightStatueRig), remplacés par les
        /// personnages Mixamo dès qu'ils sont déposés dans Models/Maid et Models/Knight (même méthode que le Cuisto).
        /// </summary>
        static partial class Level3Builder
        {
            const string MaidFolder = Root + "/Models/Maid";
            const string KnightFolder = Root + "/Models/Knight";

            /// <summary>Noms gravés sur les socles (le 1er : la statue « modèle » de la fiche).</summary>
            static readonly string[] StatueNames =
                { "GARDIEN", "VEILLEUR", "SILENCE", "CENDRE", "BRAISE", "PATIENCE", "FIDÈLE", "ROMPU", "OUBLI", "SOMMEIL" };
            static int _statueName;

            static Material _limestone, _moss, _crack, _porcelain, _smile, _maskCrack, _rubber, _dress, _stainedLinen,
                _brass, _redKey, _canvas, _chips, _drops, _softDust;

            static void CreateMonsterMaterials()
            {
                _limestone = GetMaterial("CalcaireStatue", Color.white, 0.12f);
                ApplyTexture(_limestone, ProceduralTextures.Limestone(), new Color(0.72f, 0.71f, 0.67f), 1f);
                _moss = GetMaterial("MousseStatue", new Color(0.2f, 0.3f, 0.1f), 0.05f);
                // Fissures et yeux : presque noirs, l'émission (braise) est réglée par KnightStatueRig.
                _crack = GetMaterial("FissureBraise", new Color(0.025f, 0.022f, 0.02f), 0.1f, Color.black);
                _porcelain = GetMaterial("PorcelaineMasque", Color.white, 0.85f);
                ApplyTexture(_porcelain, ProceduralTextures.Porcelain(), new Color(0.95f, 0.93f, 0.88f), 1f);
                _smile = GetMaterial("SourireRouge", new Color(0.62f, 0.02f, 0.03f), 0.75f);
                _maskCrack = GetMaterial("FeluresMasque", new Color(0.07f, 0.055f, 0.045f), 0.2f);
                _rubber = GetMaterial("GantsCaoutchouc", new Color(0.93f, 0.74f, 0.06f), 0.88f);
                _dress = GetMaterial("RobeNoireVictorienne", new Color(0.035f, 0.033f, 0.04f), 0.28f);
                _stainedLinen = GetMaterial("LingeTache", Color.white, 0.15f);
                ApplyTexture(_stainedLinen, ProceduralTextures.StainedLinen(), Color.white, 1f);
                _brass = GetMaterial("LaitonTrousseau", new Color(0.66f, 0.5f, 0.22f), 0.7f);
                _redKey = GetMaterial("CleRouge", new Color(0.72f, 0.04f, 0.04f), 0.6f);
                _canvas = GetMaterial("ToileSacLinge", new Color(0.58f, 0.53f, 0.43f), 0.05f);
                _chips = ParticleMaterial("EclatsPierre", new Color(0.62f, 0.61f, 0.57f, 1f));
                _drops = ParticleMaterial("GouttesGants", new Color(0.9f, 0.82f, 0.45f, 0.75f));
                _softDust = ParticleMaterial("PoussiereReveil", new Color(0.8f, 0.77f, 0.7f, 0.45f));
                foreach (var folder in new[] { "Models", "Models/Maid", "Models/Knight" })
                {
                    string parent = folder.Contains("/") ? Root + "/" + folder.Substring(0, folder.LastIndexOf('/')) : Root;
                    string name = folder.Substring(folder.LastIndexOf('/') + 1);
                    if (!AssetDatabase.IsValidFolder(Root + "/" + folder)) AssetDatabase.CreateFolder(parent, name);
                }
            }

            static Material ParticleMaterial(string name, Color color)
            {
                string path = Root + "/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                    if (shader == null) return _dust;
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.SetColor("_BaseColor", color);
                // Transparent, particule ronde et douce (pas de carrés).
                mat.SetTexture("_BaseMap", SoftDot());
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetFloat("_ZWrite", 0f);
                mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                EditorUtility.SetDirty(mat);
                return mat;
            }

            /// <summary>Disque flou 64×64 (alpha dégradé), enregistré une fois dans Materials.</summary>
            static Texture2D SoftDot()
            {
                string path = Root + "/Materials/ParticuleDouce.asset";
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (tex != null) return tex;
                tex = new Texture2D(64, 64, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float a = Mathf.Clamp01(1f - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
                tex.Apply();
                AssetDatabase.CreateAsset(tex, path);
                return tex;
            }

            static ParticleSystem Particles(Transform parent, string name, Vector3 position, Material mat, Color color,
                float size, float life, float speed, float gravity, int burst, float rate, ParticleSystemShapeType shape, float radius, bool loop)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.playOnAwake = loop;
                main.loop = loop;
                main.duration = 1f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
                main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
                main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
                main.startColor = color;
                main.gravityModifier = gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 200;
                var emission = ps.emission;
                emission.rateOverTime = rate;
                if (burst > 0) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)burst) });
                var sh = ps.shape;
                sh.shapeType = shape;
                sh.radius = radius;
                if (shape == ParticleSystemShapeType.Cone) { sh.angle = 35f; sh.rotation = new Vector3(-90f, 0f, 0f); }
                go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
                return ps;
            }

            /// <summary>Fissure en zigzag posée sur une surface (axe z local de la surface = vers l'extérieur).</summary>
            static GameObject Crack(Transform parent, List<Renderer> list, Material mat, Vector3 position, float yaw, int seed,
                float length = 0.26f, int segments = 3, float width = 0.016f, float roll = 0f)
            {
                var face = new GameObject("Fissure").transform;
                face.SetParent(parent, false);
                face.localPosition = position;
                face.localRotation = Quaternion.Euler(0f, yaw, roll);
                var rng = new System.Random(seed);
                var p = Vector2.zero;
                float seg = length / segments;
                for (int i = 0; i < segments; i++)
                {
                    float angle = (float)(rng.NextDouble() * 80.0 - 40.0);
                    var dir = new Vector2(Mathf.Sin(angle * Mathf.Deg2Rad), -Mathf.Cos(angle * Mathf.Deg2Rad));
                    var mid = p + dir * (seg / 2f);
                    var go = Visual(PrimitiveType.Cube, "Fêlure", face, new Vector3(mid.x, mid.y, 0f),
                        new Vector3(width * (1f - i * 0.2f), seg * 1.1f, 0.012f), mat, new Vector3(0f, 0f, angle));
                    list?.Add(go.GetComponent<Renderer>());
                    p += dir * seg;
                    if (rng.NextDouble() < 0.45) // petite branche
                    {
                        float b = angle + (rng.NextDouble() < 0.5 ? -55f : 55f);
                        var bd = new Vector2(Mathf.Sin(b * Mathf.Deg2Rad), -Mathf.Cos(b * Mathf.Deg2Rad));
                        var br = Visual(PrimitiveType.Cube, "Fêlure", face, new Vector3(p.x + bd.x * seg * 0.3f, p.y + bd.y * seg * 0.3f, 0f),
                            new Vector3(width * 0.6f, seg * 0.6f, 0.01f), mat, new Vector3(0f, 0f, b));
                        list?.Add(br.GetComponent<Renderer>());
                    }
                }
                return face.gameObject;
            }

            static void Moss(Transform parent, Vector3 position, Vector3 size) =>
                Visual(PrimitiveType.Sphere, "Mousse", parent, position, size, _moss);

            // ==================================================================
            // Chevalier en statue
            // ==================================================================

            /// <summary>
            /// Le corps du chevalier (formes simples, ~2,1 m, bassin à 1 m) avec ses pivots, ses fissures et ses yeux,
            /// relié à « rig ». Debout en pose neutre (bras le long du corps) : c'est le rig qui le met en statue.
            /// </summary>
            static void KnightStatueBody(Transform root, KnightStatueRig rig)
            {
                var cracks = new List<Renderer>();
                var model = Pivot(root, "Modèle", Vector3.zero, 0f);
                var pelvis = Pivot(model, "Bassin", new Vector3(0f, 1f, 0f), 0f);
                Visual(PrimitiveType.Cube, "Ceinture", pelvis, new Vector3(0f, 0.02f, 0f), new Vector3(0.46f, 0.07f, 0.3f), _limestone);
                foreach (var x in new[] { -0.12f, 0.12f })
                    Visual(PrimitiveType.Cube, "Tassette", pelvis, new Vector3(x, -0.12f, 0.14f), new Vector3(0.2f, 0.22f, 0.035f), _limestone, new Vector3(-10f, 0f, 0f));
                Visual(PrimitiveType.Cube, "Braconnière", pelvis, new Vector3(0f, -0.1f, -0.12f), new Vector3(0.4f, 0.2f, 0.06f), _limestone, new Vector3(8f, 0f, 0f));
                Moss(pelvis, new Vector3(0.18f, -0.01f, 0.15f), new Vector3(0.09f, 0.04f, 0.04f));

                // Jambes (cuissards, genouillères, grèves, solerets).
                Transform hipL = null, hipR = null, kneeL = null, kneeR = null;
                foreach (var side in new[] { -1f, 1f })
                {
                    var hip = Pivot(pelvis, side < 0 ? "Hanche G" : "Hanche D", new Vector3(side * 0.12f, -0.05f, 0f), 0f);
                    Visual(PrimitiveType.Capsule, "Cuissard", hip, new Vector3(0f, -0.22f, 0f), new Vector3(0.2f, 0.24f, 0.2f), _limestone);
                    var knee = Pivot(hip, "Genou", new Vector3(0f, -0.45f, 0f), 0f);
                    Visual(PrimitiveType.Sphere, "Genouillère", knee, new Vector3(0f, 0f, 0.07f), new Vector3(0.15f, 0.14f, 0.1f), _limestone);
                    Visual(PrimitiveType.Capsule, "Grève", knee, new Vector3(0f, -0.22f, 0f), new Vector3(0.17f, 0.24f, 0.17f), _limestone);
                    Visual(PrimitiveType.Cube, "Soleret", knee, new Vector3(0f, -0.44f, 0.06f), new Vector3(0.17f, 0.1f, 0.31f), _limestone);
                    Moss(knee, new Vector3(side * 0.03f, 0.06f, 0.06f), new Vector3(0.07f, 0.03f, 0.04f));
                    Moss(knee, new Vector3(0f, -0.39f, 0.16f), new Vector3(0.12f, 0.03f, 0.06f));
                    Crack(hip, cracks, _crack, new Vector3(side * 0.02f, -0.08f, 0.1f), 0f, 11 + (int)side);
                    Crack(knee, cracks, _crack, new Vector3(0f, -0.12f, 0.087f), 0f, 21 + (int)side, 0.2f);
                    if (side < 0) { hipL = hip; kneeL = knee; } else { hipR = hip; kneeR = knee; }
                }

                // Buste : cuirasse bombée, faudes, gorgerin.
                var torso = Pivot(pelvis, "Buste", new Vector3(0f, 0.08f, 0f), 0f);
                Visual(PrimitiveType.Cube, "Faudes", torso, new Vector3(0f, 0.08f, 0f), new Vector3(0.42f, 0.17f, 0.27f), _limestone);
                Visual(PrimitiveType.Cube, "Dos", torso, new Vector3(0f, 0.36f, -0.02f), new Vector3(0.48f, 0.42f, 0.28f), _limestone);
                Visual(PrimitiveType.Sphere, "Cuirasse", torso, new Vector3(0f, 0.36f, 0.02f), new Vector3(0.5f, 0.48f, 0.36f), _limestone);
                Visual(PrimitiveType.Cube, "Arête", torso, new Vector3(0f, 0.38f, 0.19f), new Vector3(0.025f, 0.34f, 0.02f), _limestone);
                Visual(PrimitiveType.Cylinder, "Gorgerin", torso, new Vector3(0f, 0.6f, 0f), new Vector3(0.24f, 0.05f, 0.24f), _limestone);
                Moss(torso, new Vector3(0f, 0.61f, 0.08f), new Vector3(0.18f, 0.035f, 0.08f));
                Moss(torso, new Vector3(-0.18f, 0.16f, 0.12f), new Vector3(0.1f, 0.05f, 0.05f));
                Moss(torso, new Vector3(0.14f, 0.0f, 0.12f), new Vector3(0.12f, 0.03f, 0.05f));
                Crack(torso, cracks, _crack, new Vector3(-0.1f, 0.5f, 0.19f), 0f, 1, 0.32f, 4);
                Crack(torso, cracks, _crack, new Vector3(0.12f, 0.42f, 0.19f), 0f, 2, 0.26f);
                Crack(torso, cracks, _crack, new Vector3(0.02f, 0.2f, 0.17f), 0f, 3, 0.16f, 2);
                Crack(torso, cracks, _crack, new Vector3(0.05f, 0.5f, -0.165f), 180f, 4, 0.3f, 4);

                // Heaume (fente noire, deux braises), cimier.
                var head = Pivot(torso, "Tête", new Vector3(0f, 0.66f, 0f), 0f);
                Visual(PrimitiveType.Cylinder, "Heaume", head, new Vector3(0f, 0.16f, 0f), new Vector3(0.27f, 0.17f, 0.29f), _limestone);
                Visual(PrimitiveType.Sphere, "Calotte", head, new Vector3(0f, 0.33f, 0f), new Vector3(0.27f, 0.15f, 0.29f), _limestone);
                Visual(PrimitiveType.Cube, "Cimier", head, new Vector3(0f, 0.42f, 0f), new Vector3(0.035f, 0.08f, 0.3f), _limestone);
                Visual(PrimitiveType.Cube, "Fente du heaume", head, new Vector3(0f, 0.18f, 0.142f), new Vector3(0.2f, 0.028f, 0.02f), _black);
                Visual(PrimitiveType.Cube, "Mézail", head, new Vector3(0f, 0.08f, 0.14f), new Vector3(0.025f, 0.12f, 0.02f), _limestone);
                var eyes = new List<Renderer>();
                foreach (var x in new[] { -0.048f, 0.048f })
                    eyes.Add(Visual(PrimitiveType.Sphere, "Œil (braise)", head, new Vector3(x, 0.18f, 0.153f), new Vector3(0.042f, 0.017f, 0.008f), _crack).GetComponent<Renderer>());
                var eyeLight = new GameObject("Lueur des yeux").AddComponent<Light>();
                eyeLight.transform.SetParent(head, false);
                eyeLight.transform.localPosition = new Vector3(0f, 0.18f, 0.3f);
                eyeLight.type = LightType.Point;
                eyeLight.color = new Color(1f, 0.416f, 0.102f);
                eyeLight.range = 3f;
                eyeLight.intensity = 0f;
                eyeLight.shadows = LightShadows.None;
                eyeLight.enabled = false;
                Moss(head, new Vector3(0.08f, 0.4f, 0.05f), new Vector3(0.1f, 0.04f, 0.1f));
                Moss(head, new Vector3(-0.11f, 0.02f, 0.06f), new Vector3(0.06f, 0.04f, 0.05f));
                Crack(head, cracks, _crack, new Vector3(-0.07f, 0.31f, 0.13f), -25f, 5, 0.12f, 2, 0.012f);
                Crack(head, cracks, _crack, new Vector3(0.09f, 0.14f, 0.11f), 35f, 6, 0.12f, 2, 0.012f);

                // Bras : épaulières, canons, gantelets.
                Transform shL = null, shR = null, elL = null, elR = null, handL = null, handR = null;
                foreach (var side in new[] { -1f, 1f })
                {
                    var sh = Pivot(torso, side < 0 ? "Épaule G" : "Épaule D", new Vector3(side * 0.31f, 0.52f, 0f), 0f);
                    Visual(PrimitiveType.Sphere, "Épaulière", sh, new Vector3(side * 0.02f, 0.02f, 0f), new Vector3(0.26f, 0.19f, 0.26f), _limestone);
                    Visual(PrimitiveType.Capsule, "Canon de bras", sh, new Vector3(0f, -0.17f, 0f), new Vector3(0.15f, 0.18f, 0.15f), _limestone);
                    var el = Pivot(sh, "Coude", new Vector3(0f, -0.33f, 0f), 0f);
                    Visual(PrimitiveType.Sphere, "Cubitière", el, Vector3.zero, Vector3.one * 0.13f, _limestone);
                    Visual(PrimitiveType.Capsule, "Avant-bras", el, new Vector3(0f, -0.15f, 0f), new Vector3(0.13f, 0.16f, 0.13f), _limestone);
                    var hand = Marker(el, "Main", new Vector3(0f, -0.31f, 0f));
                    Visual(PrimitiveType.Cube, "Gantelet", hand, new Vector3(0f, -0.02f, 0.01f), new Vector3(0.1f, 0.12f, 0.11f), _limestone);
                    Moss(sh, new Vector3(side * 0.05f, 0.09f, 0.03f), new Vector3(0.1f, 0.03f, 0.08f));
                    Crack(sh, cracks, _crack, new Vector3(side * 0.04f, 0.06f, 0.11f), side * 20f, 31 + (int)side, 0.14f, 2);
                    Crack(el, cracks, _crack, new Vector3(0f, -0.1f, 0.066f), 0f, 41 + (int)side, 0.16f, 2, 0.012f);
                    if (side < 0) { shL = sh; elL = el; handL = hand; } else { shR = sh; elR = el; handR = hand; }
                }

                // L'épée (placée par le rig : plantée entre les mains, ou levée dans la main droite).
                var sword = Pivot(root, "Épée", new Vector3(0f, 1.3f, 0.45f), 0f);
                Visual(PrimitiveType.Sphere, "Pommeau", sword, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.07f, _limestone);
                Visual(PrimitiveType.Cylinder, "Fusée", sword, new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.09f, 0.04f), _limestone);
                Visual(PrimitiveType.Cube, "Garde", sword, new Vector3(0f, -0.09f, 0f), new Vector3(0.36f, 0.045f, 0.06f), _limestone);
                Visual(PrimitiveType.Cube, "Lame", sword, new Vector3(0f, -0.71f, 0f), new Vector3(0.075f, 1.2f, 0.018f), _limestone);
                Moss(sword, new Vector3(0.1f, -0.08f, 0f), new Vector3(0.08f, 0.03f, 0.05f));
                Crack(sword, cracks, _crack, new Vector3(0f, -0.4f, 0.0095f), 0f, 51, 0.3f, 3, 0.01f);

                rig.model = model;
                rig.pelvis = pelvis;
                rig.torso = torso;
                rig.head = head;
                rig.hipL = hipL; rig.hipR = hipR; rig.kneeL = kneeL; rig.kneeR = kneeR;
                rig.shoulderL = shL; rig.shoulderR = shR; rig.elbowL = elL; rig.elbowR = elR;
                rig.handL = handL; rig.handR = handR;
                rig.sword = sword;
                rig.cracks = cracks.ToArray();
                rig.eyes = eyes.ToArray();
                rig.eyeLight = eyeLight;
            }

            /// <summary>Le chevalier en Mixamo (Models/Knight) : pierre partout, fissures et yeux sur les os. False s'il n'y est pas encore.</summary>
            static bool KnightMixamoBody(Transform root, KnightStatueRig rig)
            {
                var model = Pivot(root, "Modèle", Vector3.zero, 0f);
                var animator = MixamoKit.Mount(model, KnightFolder, "Chevalier", 2.1f,
                    new Dictionary<string, string[]>
                    {
                        ["Repos"] = new[] { "idle", "repos", "statue", "stand" },
                        ["Marche"] = new[] { "walk", "marche" },
                        ["Coup"] = new[] { "attack", "slash", "strike", "coup", "sword" },
                    },
                    new[] { "Repos", "Marche" },
                    new[]
                    {
                        new MixamoKit.StateSpec("Statue", "Repos", null, 0.3f, (int)KnightState.Statue),
                        new MixamoKit.StateSpec("Marche", null, "Repos", 0.4f, (int)KnightState.Chasse, (int)KnightState.Retour),
                    },
                    new Dictionary<string, (string, float)[]> { ["Marche"] = new[] { ("Repos", 0f), ("Marche", 0.9f) } },
                    out _);
                if (animator == null) { Object.DestroyImmediate(model.gameObject); return false; }
                foreach (var r in animator.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = new Material[r.sharedMaterials.Length];
                    for (int i = 0; i < mats.Length; i++) mats[i] = _limestone;
                    r.sharedMaterials = mats;
                    if (r is SkinnedMeshRenderer skinned) skinned.updateWhenOffscreen = true;
                }
                var cracks = new List<Renderer>();
                var eyes = new List<Renderer>();
                var t = animator.transform;
                var headBone = MixamoKit.Attach(animator, HumanBodyBones.Head, "Fissures (tête)", t);
                if (headBone != null)
                {
                    foreach (var x in new[] { -0.04f, 0.04f })
                        eyes.Add(Visual(PrimitiveType.Sphere, "Œil (braise)", headBone, new Vector3(x, 0.08f, 0.11f), new Vector3(0.035f, 0.015f, 0.008f), _crack).GetComponent<Renderer>());
                    Crack(headBone, cracks, _crack, new Vector3(0.06f, 0.14f, 0.09f), 30f, 5, 0.1f, 2, 0.01f);
                }
                var bones = new[] { (HumanBodyBones.Chest, 0.13f, 0.3f), (HumanBodyBones.Spine, 0.13f, 0.2f), (HumanBodyBones.LeftUpperArm, 0.06f, 0.14f),
                    (HumanBodyBones.RightUpperArm, 0.06f, 0.14f), (HumanBodyBones.LeftUpperLeg, 0.08f, 0.2f), (HumanBodyBones.RightUpperLeg, 0.08f, 0.2f) };
                int seed = 60;
                foreach (var (bone, depth, length) in bones)
                {
                    var a = MixamoKit.Attach(animator, bone, "Fissures", t);
                    if (a == null) continue;
                    Crack(a, cracks, _crack, new Vector3(0f, bone is HumanBodyBones.LeftUpperLeg or HumanBodyBones.RightUpperLeg ? -0.1f : 0.08f, depth), 0f, seed++, length);
                }
                var eyeLight = new GameObject("Lueur des yeux").AddComponent<Light>();
                eyeLight.transform.SetParent(headBone != null ? headBone : root, false);
                eyeLight.transform.localPosition = new Vector3(0f, 0.08f, 0.3f);
                eyeLight.type = LightType.Point;
                eyeLight.color = new Color(1f, 0.416f, 0.102f);
                eyeLight.range = 3f;
                eyeLight.enabled = false;

                var sword = Pivot(root, "Épée", new Vector3(0f, 1.3f, 0.45f), 0f);
                Visual(PrimitiveType.Sphere, "Pommeau", sword, new Vector3(0f, 0.12f, 0f), Vector3.one * 0.07f, _limestone);
                Visual(PrimitiveType.Cylinder, "Fusée", sword, new Vector3(0f, 0.02f, 0f), new Vector3(0.04f, 0.09f, 0.04f), _limestone);
                Visual(PrimitiveType.Cube, "Garde", sword, new Vector3(0f, -0.09f, 0f), new Vector3(0.36f, 0.045f, 0.06f), _limestone);
                Visual(PrimitiveType.Cube, "Lame", sword, new Vector3(0f, -0.71f, 0f), new Vector3(0.075f, 1.2f, 0.018f), _limestone);

                rig.animator = animator;
                rig.model = model;
                rig.sword = sword;
                rig.cracks = cracks.ToArray();
                rig.eyes = eyes.ToArray();
                rig.eyeLight = eyeLight;
                return true;
            }

            public static GameObject BuildKnightPrefab()
            {
                CreateMaterials3();
                CreateMonsterMaterials();
                var root = new GameObject("Chevalier");
                root.AddComponent<NetworkObject>();
                ConfigureTransform(root.AddComponent<Unity.Netcode.Components.NetworkTransform>());
                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = 0.45f;
                agent.height = 2.1f;
                agent.speed = 0.9f;
                agent.acceleration = 6f;
                agent.angularSpeed = 120f;
                agent.stoppingDistance = 0.3f;
                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 1.05f, 0f);
                col.radius = 0.45f;
                col.height = 2.1f;
                var knight = root.AddComponent<KnightMonster>();
                var rig = root.AddComponent<KnightStatueRig>();
                rig.monster = knight;
                if (!KnightMixamoBody(root.transform, rig)) KnightStatueBody(root.transform, rig);

                rig.dust = Particles(root.transform, "Poussière du réveil", new Vector3(0f, 0.35f, 0f), _softDust,
                    new Color(0.78f, 0.75f, 0.68f, 0.6f), 0.7f, 2.4f, 0.7f, -0.02f, 70, 0f, ParticleSystemShapeType.Hemisphere, 0.6f, false);
                rig.chips = Particles(root.transform, "Éclats de pierre", new Vector3(0f, 0.05f, 0f), _chips,
                    new Color(0.62f, 0.61f, 0.57f), 0.05f, 0.9f, 2.2f, 1.3f, 0, 0f, ParticleSystemShapeType.Cone, 0.1f, false);

                var steps = root.AddComponent<AudioSource>();
                steps.playOnAwake = false;
                Spatial(steps, 2f, 22f);
                knight.eyes = null; // la lueur des yeux est gérée par KnightStatueRig
                knight.stepSource = steps;
                knight.stepVolume = 0.6f; // choc sourd à chaque pas
                return SavePrefab(root, "Chevalier");
            }

            /// <summary>Socle de pierre (0,3 m) gravé « SIR · NOM » sur sa face avant.</summary>
            static void Plinth(Transform parent, Vector3 position, float facing)
            {
                var root = Pivot(parent, "Socle", position, facing);
                Box("Socle de pierre", root, new Vector3(0f, 0.15f, 0f), new Vector3(0.95f, 0.3f, 0.95f), _limestone);
                Box("Moulure", root, new Vector3(0f, 0.29f, 0f), new Vector3(1f, 0.04f, 1f), _limestone, false);
                Box("Plinthe", root, new Vector3(0f, 0.02f, 0f), new Vector3(1.02f, 0.04f, 1.02f), _limestone, false);
                var mossA = Visual(PrimitiveType.Sphere, "Mousse", root, new Vector3(0.38f, 0.04f, 0.42f), new Vector3(0.22f, 0.06f, 0.12f), _moss);
                mossA.isStatic = true;
                var mossB = Visual(PrimitiveType.Sphere, "Mousse", root, new Vector3(-0.42f, 0.3f, -0.3f), new Vector3(0.14f, 0.04f, 0.2f), _moss);
                mossB.isStatic = true;
                string name = StatueNames[_statueName++ % StatueNames.Length];
                Label3D(root, "SIR · " + name, new Vector3(0f, 0.16f, 0.478f), 0f, 0.0075f, new Color(0.16f, 0.15f, 0.14f));
                Crack(root, null, _black, new Vector3(-0.3f, 0.26f, 0.477f), 0f, name.Length * 7, 0.2f, 2, 0.01f).isStatic = true;
            }

            /// <summary>Socles des 7 statues qui se réveillent (le monstre apparaît dessus). Ignorés par la NavMesh.</summary>
            static Transform KnightPlinths(Transform parent, Transform[] spawnPoints)
            {
                var group = Group("Socles des statues", parent);
                foreach (var p in spawnPoints) Plinth(group, group.InverseTransformPoint(p.position), p.eulerAngles.y - group.eulerAngles.y);
                return group;
            }

            // ==================================================================
            // Femme de Ménage
            // ==================================================================

            /// <summary>Masque de porcelaine (sourire rouge peint, fêlures). Renvoie les fêlures dans l'ordre d'apparition.</summary>
            static GameObject[] PorcelainMask(Transform head, Vector3 center, float scale)
            {
                var mask = Pivot(head, "Masque de porcelaine", center, 0f);
                mask.localScale = Vector3.one * scale;
                Visual(PrimitiveType.Sphere, "Masque", mask, Vector3.zero, new Vector3(0.19f, 0.25f, 0.07f), _porcelain);
                foreach (var x in new[] { -0.045f, 0.045f })
                {
                    Visual(PrimitiveType.Sphere, "Orbite", mask, new Vector3(x, 0.035f, 0.03f), new Vector3(0.04f, 0.022f, 0.012f), _eyeBlack);
                    Visual(PrimitiveType.Sphere, "Joue rose", mask, new Vector3(x * 1.4f, -0.02f, 0.026f), new Vector3(0.035f, 0.02f, 0.008f), GetMaterial("JoueRose", new Color(0.85f, 0.45f, 0.45f), 0.8f));
                }
                // Sourire rouge peint, trop large.
                Visual(PrimitiveType.Cube, "Sourire", mask, new Vector3(0f, -0.068f, 0.031f), new Vector3(0.05f, 0.007f, 0.005f), _smile);
                foreach (var s in new[] { -1f, 1f })
                {
                    Visual(PrimitiveType.Cube, "Sourire", mask, new Vector3(s * 0.04f, -0.061f, 0.029f), new Vector3(0.036f, 0.007f, 0.005f), _smile, new Vector3(0f, 0f, s * 22f));
                    Visual(PrimitiveType.Cube, "Coin du sourire", mask, new Vector3(s * 0.064f, -0.048f, 0.024f), new Vector3(0.018f, 0.006f, 0.005f), _smile, new Vector3(0f, s * -25f, s * 45f));
                }
                // Fêlures : la 1re est d'origine, une de plus à chaque coup.
                var cracks = new List<GameObject>
                {
                    Crack(mask, null, _maskCrack, new Vector3(0.03f, 0.11f, 0.03f), 0f, 101, 0.11f, 3, 0.005f),
                    Crack(mask, null, _maskCrack, new Vector3(-0.06f, 0.08f, 0.026f), -20f, 102, 0.09f, 3, 0.005f),
                    Crack(mask, null, _maskCrack, new Vector3(0.07f, 0.0f, 0.024f), 25f, 103, 0.1f, 3, 0.005f),
                    Crack(mask, null, _maskCrack, new Vector3(-0.02f, -0.03f, 0.033f), 0f, 104, 0.08f, 3, 0.005f, 140f),
                    Crack(mask, null, _maskCrack, new Vector3(-0.07f, -0.02f, 0.022f), -30f, 105, 0.11f, 3, 0.006f, 60f),
                    Crack(mask, null, _maskCrack, new Vector3(0.0f, 0.12f, 0.03f), 0f, 106, 0.2f, 4, 0.006f, 10f),
                };
                return cracks.ToArray();
            }

            static void Bonnet(Transform head, Vector3 center, float scale)
            {
                var b = Pivot(head, "Bonnet", center, 0f);
                b.localScale = Vector3.one * scale;
                Visual(PrimitiveType.Sphere, "Bonnet", b, Vector3.zero, new Vector3(0.25f, 0.15f, 0.27f), _stainedLinen);
                Visual(PrimitiveType.Cylinder, "Volant", b, new Vector3(0f, -0.035f, 0.02f), new Vector3(0.29f, 0.012f, 0.29f), _stainedLinen, new Vector3(-18f, 0f, 0f));
                Visual(PrimitiveType.Cube, "Ruban", b, new Vector3(0f, -0.05f, -0.13f), new Vector3(0.05f, 0.12f, 0.01f), _stainedLinen, new Vector3(-15f, 0f, 0f));
            }

            /// <summary>Trousseau de clés à la ceinture (anneau en laiton, une clé rouge).</summary>
            static void KeyRing(Transform parent, Vector3 position, float scale)
            {
                var ring = Pivot(parent, "Trousseau de clés", position, 0f);
                ring.localScale = Vector3.one * scale;
                Visual(PrimitiveType.Cylinder, "Anneau", ring, Vector3.zero, new Vector3(0.09f, 0.004f, 0.09f), _brass, new Vector3(90f, 0f, 0f));
                for (int i = 0; i < 5; i++)
                {
                    float a = -40f + i * 20f;
                    var mat = i == 3 ? _redKey : _brass;
                    var key = Pivot(ring, i == 3 ? "Clé rouge" : "Clé", new Vector3(Mathf.Sin(a * Mathf.Deg2Rad) * 0.04f, -0.04f, 0.004f * i), 0f);
                    key.localRotation = Quaternion.Euler(0f, 0f, a * 0.6f);
                    Visual(PrimitiveType.Cylinder, "Anneau de clé", key, new Vector3(0f, 0.005f, 0f), new Vector3(0.025f, 0.003f, 0.025f), mat, new Vector3(90f, 0f, 0f));
                    Visual(PrimitiveType.Cube, "Tige", key, new Vector3(0f, -0.04f, 0f), new Vector3(0.008f, 0.07f, 0.004f), mat);
                    Visual(PrimitiveType.Cube, "Panneton", key, new Vector3(0.008f, -0.068f, 0f), new Vector3(0.012f, 0.014f, 0.004f), mat);
                }
            }

            /// <summary>Chariot à linge (pièce à part) : cadre de bois, roues, sac de toile ; « bulge » = le sac plein (le prisonnier).</summary>
            static Transform LaundryCart(Transform parent, Vector3 position, out GameObject bulge)
            {
                var cart = Pivot(parent, "Chariot à linge", position, 0f);
                var frame = _wood;
                Visual(PrimitiveType.Cube, "Fond", cart, new Vector3(0f, 0.2f, 0f), new Vector3(0.62f, 0.04f, 0.9f), frame);
                foreach (var x in new[] { -0.3f, 0.3f })
                foreach (var z in new[] { -0.43f, 0.43f })
                {
                    Visual(PrimitiveType.Cylinder, "Montant", cart, new Vector3(x, 0.6f, z), new Vector3(0.035f, 0.4f, 0.035f), frame);
                    Visual(PrimitiveType.Cylinder, "Roue", cart, new Vector3(x * 0.9f, 0.08f, z * 0.92f), new Vector3(0.16f, 0.025f, 0.16f), _black, new Vector3(0f, 0f, 90f));
                    Visual(PrimitiveType.Cube, "Fourche", cart, new Vector3(x * 0.9f, 0.15f, z * 0.92f), new Vector3(0.03f, 0.1f, 0.03f), _metal);
                }
                foreach (var z in new[] { -0.43f, 0.43f })
                    Visual(PrimitiveType.Cube, "Traverse", cart, new Vector3(0f, 1f, z), new Vector3(0.64f, 0.04f, 0.04f), frame);
                foreach (var x in new[] { -0.3f, 0.3f })
                    Visual(PrimitiveType.Cube, "Longeron", cart, new Vector3(x, 1f, 0f), new Vector3(0.04f, 0.04f, 0.9f), frame);
                // Poignée (côté -z, celui de la Femme de Ménage).
                foreach (var x in new[] { -0.24f, 0.24f })
                    Visual(PrimitiveType.Cylinder, "Montant de poignée", cart, new Vector3(x, 1.09f, -0.45f), new Vector3(0.03f, 0.1f, 0.03f), _metal);
                Visual(PrimitiveType.Cylinder, "Poignée", cart, new Vector3(0f, 1.18f, -0.45f), new Vector3(0.035f, 0.27f, 0.035f), _black, new Vector3(0f, 0f, 90f));
                // Sac de toile (pend dans le cadre), linge sale qui dépasse.
                Visual(PrimitiveType.Sphere, "Sac de toile", cart, new Vector3(0f, 0.62f, 0f), new Vector3(0.58f, 0.8f, 0.86f), _canvas);
                Visual(PrimitiveType.Cube, "Bord du sac", cart, new Vector3(0f, 0.97f, 0f), new Vector3(0.58f, 0.06f, 0.84f), _canvas);
                Visual(PrimitiveType.Sphere, "Linge", cart, new Vector3(-0.1f, 0.98f, 0.15f), new Vector3(0.3f, 0.1f, 0.35f), _stainedLinen);
                Visual(PrimitiveType.Sphere, "Linge", cart, new Vector3(0.12f, 0.99f, -0.12f), new Vector3(0.25f, 0.09f, 0.3f), _linen);
                Visual(PrimitiveType.Cube, "Drap qui pend", cart, new Vector3(0.31f, 0.75f, 0.1f), new Vector3(0.01f, 0.45f, 0.3f), _stainedLinen, new Vector3(0f, 0f, 4f));
                // Escorte : le sac est gonflé (quelqu'un dedans), une chaussure dépasse.
                var b = new GameObject("Sac plein (prisonnier)");
                b.transform.SetParent(cart, false);
                Visual(PrimitiveType.Sphere, "Sac gonflé", b.transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.6f, 0.5f, 0.82f), _canvas);
                Visual(PrimitiveType.Sphere, "Forme d'épaule", b.transform, new Vector3(0.1f, 1.22f, 0.15f), new Vector3(0.3f, 0.2f, 0.3f), _canvas);
                Visual(PrimitiveType.Cube, "Chaussure", b.transform, new Vector3(-0.15f, 1.3f, -0.25f), new Vector3(0.1f, 0.09f, 0.24f), _black, new Vector3(-35f, 10f, 0f));
                b.SetActive(false);
                bulge = b;
                return cart;
            }

            /// <summary>Le corps de la Femme de Ménage en formes simples (2,20 m), relié à « rig ».</summary>
            static void MaidBody(Transform root, MaidRig rig)
            {
                var body = Pivot(root, "Corps", Vector3.zero, 0f);
                // Longue robe noire victorienne jusqu'au sol (pieds cachés), tablier taché.
                Visual(PrimitiveType.Cylinder, "Robe", body, new Vector3(0f, 0.58f, 0f), new Vector3(0.6f, 0.58f, 0.54f), _dress);
                Visual(PrimitiveType.Cylinder, "Ourlet", body, new Vector3(0f, 0.03f, 0f), new Vector3(0.68f, 0.03f, 0.6f), _dress);
                Visual(PrimitiveType.Cylinder, "Taille", body, new Vector3(0f, 1.12f, 0f), new Vector3(0.36f, 0.06f, 0.3f), _dress);
                Visual(PrimitiveType.Cube, "Tablier", body, new Vector3(0f, 0.66f, 0.277f), new Vector3(0.42f, 0.88f, 0.015f), _stainedLinen, new Vector3(-3f, 0f, 0f));
                Visual(PrimitiveType.Cube, "Ceinture du tablier", body, new Vector3(0f, 1.1f, 0f), new Vector3(0.38f, 0.05f, 0.32f), _stainedLinen);
                Visual(PrimitiveType.Cube, "Nœud du tablier", body, new Vector3(0f, 1.08f, -0.17f), new Vector3(0.16f, 0.07f, 0.03f), _stainedLinen);
                KeyRing(body, new Vector3(0.2f, 1.02f, 0.17f), 1f);

                var torso = Pivot(body, "Buste", new Vector3(0f, 1.12f, 0f), 0f);
                Visual(PrimitiveType.Capsule, "Corsage", torso, new Vector3(0f, 0.27f, 0f), new Vector3(0.3f, 0.3f, 0.22f), _dress);
                Visual(PrimitiveType.Cube, "Bavette du tablier", torso, new Vector3(0f, 0.24f, 0.11f), new Vector3(0.22f, 0.3f, 0.012f), _stainedLinen);
                Visual(PrimitiveType.Cylinder, "Col blanc", torso, new Vector3(0f, 0.56f, 0f), new Vector3(0.15f, 0.025f, 0.14f), _linen);
                Visual(PrimitiveType.Cylinder, "Cou (col montant)", torso, new Vector3(0f, 0.64f, 0f), new Vector3(0.075f, 0.08f, 0.075f), _dress);
                var head = Pivot(torso, "Tête", new Vector3(0f, 0.73f, 0f), 0f);
                Visual(PrimitiveType.Sphere, "Crâne", head, new Vector3(0f, 0.13f, -0.01f), new Vector3(0.19f, 0.25f, 0.21f), _paleSkin);
                Visual(PrimitiveType.Sphere, "Chignon", head, new Vector3(0f, 0.17f, -0.11f), Vector3.one * 0.12f, _black);
                var maskCracks = PorcelainMask(head, new Vector3(0f, 0.13f, 0.075f), 1f);
                Bonnet(head, new Vector3(0f, 0.25f, -0.02f), 1f);

                Transform shL = null, shR = null, elL = null, elR = null;
                foreach (var side in new[] { -1f, 1f })
                {
                    var sh = Pivot(torso, side < 0 ? "Épaule G" : "Épaule D", new Vector3(side * 0.165f, 0.48f, 0f), 0f);
                    Visual(PrimitiveType.Sphere, "Manche bouffante", sh, new Vector3(side * 0.01f, -0.01f, 0f), new Vector3(0.12f, 0.11f, 0.12f), _dress);
                    Visual(PrimitiveType.Capsule, "Bras", sh, new Vector3(0f, -0.15f, 0f), new Vector3(0.07f, 0.16f, 0.07f), _dress);
                    var el = Pivot(sh, "Coude", new Vector3(0f, -0.3f, 0f), 0f);
                    // Longs gants de caoutchouc jaunes jusqu'au coude, qui gouttent.
                    Visual(PrimitiveType.Cylinder, "Revers du gant", el, new Vector3(0f, -0.01f, 0f), new Vector3(0.09f, 0.025f, 0.09f), _rubber);
                    Visual(PrimitiveType.Capsule, "Gant", el, new Vector3(0f, -0.15f, 0f), new Vector3(0.065f, 0.16f, 0.065f), _rubber);
                    Visual(PrimitiveType.Sphere, "Main", el, new Vector3(0f, -0.32f, 0.005f), new Vector3(0.07f, 0.1f, 0.045f), _rubber);
                    for (int f = 0; f < 3; f++)
                        Visual(PrimitiveType.Capsule, "Doigt", el, new Vector3((f - 1) * 0.02f, -0.4f, 0.008f), new Vector3(0.017f, 0.045f, 0.017f), _rubber);
                    Visual(PrimitiveType.Sphere, "Goutte", el, new Vector3(0f, -0.45f, 0.01f), new Vector3(0.012f, 0.02f, 0.012f), _rubber);
                    Particles(el, "Gouttes", new Vector3(0f, -0.44f, 0.01f), _drops, new Color(0.9f, 0.82f, 0.45f, 0.75f),
                        0.02f, 0.7f, 0.05f, 1f, 0, 1.6f, ParticleSystemShapeType.Sphere, 0.015f, true);
                    if (side < 0) { shL = sh; elL = el; } else { shR = sh; elR = el; }
                }

                rig.body = body;
                rig.torso = torso;
                rig.head = head;
                rig.shoulderL = shL; rig.shoulderR = shR; rig.elbowL = elL; rig.elbowR = elR;
                rig.maskCracks = maskCracks;
            }

            /// <summary>La Femme de Ménage en Mixamo (Models/Maid) : masque, bonnet et trousseau sur les os. False si absent.</summary>
            static bool MaidMixamoBody(Transform root, MaidRig rig)
            {
                var states = new[]
                {
                    new MixamoKit.StateSpec("Pousse", null, "Marche", 0.3f, (int)MaidState.VersChambre, (int)MaidState.Escorte,
                        (int)MaidState.RetourLingerie, (int)MaidState.SortieLingerie),
                    new MixamoKit.StateSpec("Ménage", "Menage", "Repos", 0.3f, (int)MaidState.Menage),
                    new MixamoKit.StateSpec("Course", null, "Marche", 0.15f, (int)MaidState.Poursuite, (int)MaidState.Retraite),
                    new MixamoKit.StateSpec("Rangement", "Range", "Menage", 0.3f, (int)MaidState.DepotLinge),
                    new MixamoKit.StateSpec("Étourdie", "Etourdie", "Repos", 0.1f, (int)MaidState.Etourdie),
                    new MixamoKit.StateSpec("Cachée", "Repos", null, 0.2f, (int)MaidState.Cachee),
                };
                var keywords = new Dictionary<string, string[]>
                {
                    ["Repos"] = new[] { "idle", "repos", "breathing" },
                    ["Marche"] = new[] { "walk", "marche" },
                    ["Pousse"] = new[] { "push", "pousse", "cart", "chariot" },
                    ["Course"] = new[] { "run", "course", "sprint" },
                    ["Menage"] = new[] { "clean", "wipe", "menage", "mop", "sweep", "scrub" },
                    ["Range"] = new[] { "fold", "plie", "range", "shelf", "picking", "put" },
                    ["Etourdie"] = new[] { "stun", "dizzy", "etourdi", "hurt", "head hit" },
                };
                var animator = MixamoKit.Mount(root, MaidFolder, "FemmeDeMenage", 2.2f, keywords,
                    new[] { "Repos", "Marche", "Pousse", "Course", "Menage", "Range", "Etourdie" }, states,
                    new Dictionary<string, (string, float)[]>
                    {
                        ["Pousse"] = new[] { ("Repos", 0f), ("Pousse", 1.2f) },
                        ["Course"] = new[] { ("Repos", 0f), ("Course", 3f) },
                    },
                    out _);
                if (animator == null) return false;
                // Très mince.
                var s = animator.transform.localScale;
                animator.transform.localScale = new Vector3(s.x * 0.85f, s.y, s.z * 0.85f);
                foreach (var r in animator.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
                var t = animator.transform;
                var headBone = MixamoKit.Attach(animator, HumanBodyBones.Head, "Accessoires (tête)", t);
                if (headBone != null)
                {
                    rig.maskCracks = PorcelainMask(headBone, new Vector3(0f, 0.09f, 0.1f), 1f);
                    Bonnet(headBone, new Vector3(0f, 0.18f, -0.01f), 1f);
                }
                var hips = MixamoKit.Attach(animator, HumanBodyBones.Hips, "Accessoires (ceinture)", t);
                if (hips != null) KeyRing(hips, new Vector3(0.17f, 0f, 0.13f), 1f);
                foreach (var bone in new[] { HumanBodyBones.LeftHand, HumanBodyBones.RightHand })
                {
                    var hand = MixamoKit.Attach(animator, bone, "Gouttes", t);
                    if (hand != null)
                        Particles(hand, "Gouttes", new Vector3(0f, -0.08f, 0f), _drops, new Color(0.9f, 0.82f, 0.45f, 0.75f),
                            0.02f, 0.7f, 0.05f, 1f, 0, 1.6f, ParticleSystemShapeType.Sphere, 0.015f, true);
                }
                rig.animator = animator;
                return true;
            }

            public static GameObject BuildMaidPrefab()
            {
                CreateMaterials3();
                CreateMonsterMaterials();
                var root = new GameObject("FemmeDeMenage");
                root.AddComponent<NetworkObject>();
                ConfigureTransform(root.AddComponent<Unity.Netcode.Components.NetworkTransform>());
                var agent = root.AddComponent<NavMeshAgent>();
                agent.enabled = false;
                agent.radius = 0.4f;
                agent.height = 1.75f;
                agent.speed = 1.7f;
                agent.acceleration = 10f;
                agent.angularSpeed = 300f;
                agent.stoppingDistance = 0.3f;
                var col = root.AddComponent<CapsuleCollider>();
                col.isTrigger = true;
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.45f;
                col.height = 1.8f;
                var maid = root.AddComponent<MaidMonster>();
                var rig = root.AddComponent<MaidRig>();
                rig.monster = maid;
                if (!MaidMixamoBody(root.transform, rig)) MaidBody(root.transform, rig);

                rig.cart = LaundryCart(root.transform, new Vector3(0f, 0f, 0.95f), out var bulge);
                rig.bagBulge = bulge;
                // Roues qui grincent : son 3D en boucle, sur le chariot (on l'entend avant de la voir).
                var squeak = rig.cart.gameObject.AddComponent<AudioSource>();
                squeak.playOnAwake = false;
                Spatial(squeak, 2f, 24f);
                maid.cartSource = squeak;
                // Fredonnement.
                var hum = (rig.head != null ? rig.head : root.transform).gameObject.AddComponent<AudioSource>();
                hum.playOnAwake = false;
                Spatial(hum, 1.5f, 14f);
                rig.hum = hum;
                return SavePrefab(root, "FemmeDeMenage");
            }

            /// <summary>Statue de chevalier dans laquelle on peut se cacher (elle ne bougera jamais) : même corps que les monstres.</summary>
            static void StatueHidingSpot(Transform parent, Vector3 position, float facing)
            {
                var root = Pivot(parent, "Statue-cachette", position, facing);
                Plinth(root, Vector3.zero, 0f);
                var statue = Pivot(root, "Statue", Vector3.zero, 0f);
                var rig = statue.gameObject.AddComponent<KnightStatueRig>();
                KnightStatueBody(statue, rig);
                rig.Preview(KnightStatueRig.PreviewMode.Statue); // pose de statue figée dans la scène
                Object.DestroyImmediate(rig);
                foreach (var r in statue.GetComponentsInChildren<Renderer>()) r.gameObject.isStatic = true;
                var light = statue.GetComponentInChildren<Light>();
                if (light != null) Object.DestroyImmediate(light.gameObject);

                var body = new GameObject("Corps de la statue");
                body.transform.SetParent(root, false);
                var col = body.AddComponent<BoxCollider>();
                col.center = new Vector3(0f, 1.2f, 0f);
                col.size = new Vector3(0.95f, 2.4f, 0.95f);
                var spot = body.AddComponent<HotelDeNuit.World.HidingSpot>();
                spot.spotName = "la statue de chevalier";
                spot.hidePoint = Marker(root, "Intérieur", Vector3.zero);
                spot.viewPoint = Marker(root, "Vue (fente du heaume)", new Vector3(0f, 2.1f, 0.35f));
                spot.exitPoint = Marker(root, "Sortie", new Vector3(0f, 0f, 0.95f));
                HidingSpots.Add(spot);
            }
        }
    }
}
