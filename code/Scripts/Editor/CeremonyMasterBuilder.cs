using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Monsters;
using UnityEditor;
using UnityEngine;
using static HotelDeNuit.EditorTools.CouloirTestBuilder;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        static partial class Level6Builder
        {
            const string CeremonyFolder = "Assets/_HotelDeNuit/Models/MaitreCeremonie";

            /// <summary>Matériau « vieille pellicule » (shader HotelDeNuit/VieillePellicule).</summary>
            static Material Film(string name, Color color, float sepia = 0.55f, float emission = 0.35f)
            {
                string path = "Assets/_HotelDeNuit/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                var shader = Shader.Find("HotelDeNuit/VieillePellicule");
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.shader = shader;
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Sepia", sepia);
                mat.SetFloat("_Emission", emission);
                mat.SetFloat("_Alpha", 0.9f);
                EditorUtility.SetDirty(mat);
                return mat;
            }

            static Material SpriteMaterial(string name)
            {
                string path = "Assets/_HotelDeNuit/Materials/" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Sprites/Default"));
                    AssetDatabase.CreateAsset(mat, path);
                }
                return mat;
            }

            /// <summary>
            /// Le Maître de Cérémonie (fantôme), d'après la planche de Claude Design : 1,85 m (2,05 m avec le haut-de-forme),
            /// queue-de-pie sépia à longues basques, plastron et gants blanc cassé, nœud papillon, boutons de laiton, œillet
            /// rouge, canne à pommeau doré ; tout le corps en « vieille pellicule » ; à la place du visage, la lampe
            /// d'un projecteur (sphère éblouissante + halo) d'où sort le faisceau qui est sa vue.
            /// Modèle Mixamo dans Models/MaitreCeremonie s'il y est, sinon silhouette provisoire.
            /// </summary>
            public static GameObject BuildCeremonyMasterPrefab()
            {
                CreateMaterials6();
                var (root, _) = Character("MaitreCeremonie", 0.3f, 2.05f);
                var monster = root.AddComponent<CeremonyMasterMonster>();
                var figure = root.AddComponent<CeremonyMasterFigure>();
                var body = Body(root);

                var keywords = new Dictionary<string, string[]>
                {
                    ["Reverence"] = new[] { "bow", "reverence" },
                    ["Cri"] = new[] { "scream", "roar", "cri" },
                    ["Attaque"] = new[] { "attack", "attaque" },
                    ["Cherche"] = new[] { "look", "cherche" },
                    ["Course"] = new[] { "run", "course" },
                    ["Annonce"] = new[] { "announce", "talking", "presenting", "annonce" },
                };
                // Pas de fondu entre les états (durée 0) : c'est le code qui fait « sauter l'image ».
                var states = new[]
                {
                    new MixamoKit.StateSpec("Annonce", "Annonce", null, 0f, (int)CeremonyState.Annonce),
                    new MixamoKit.StateSpec("Révérence", "Reverence", "Annonce", 0f, (int)CeremonyState.Reverence),
                    new MixamoKit.StateSpec("Cri", "Cri", "Annonce", 0f, (int)CeremonyState.Cri),
                    new MixamoKit.StateSpec("Course", "Course", "Annonce", 0f, (int)CeremonyState.Course),
                    new MixamoKit.StateSpec("Attaque", "Attaque", "Cri", 0f, (int)CeremonyState.Attaque),
                    new MixamoKit.StateSpec("Cherche", "Cherche", "Annonce", 0f, (int)CeremonyState.Cherche),
                    new MixamoKit.StateSpec("Étourdi", "Cherche", "Annonce", 0f, (int)CeremonyState.Etourdi),
                };

                var coat = Film("PelliculeQueueDePie", Hex("6E5536"));
                var trousers = Film("PelliculePantalon", Hex("4A3A28"));
                var white = Film("PelliculeBlancCasse", Hex("EFE2C4"), 0.35f, 0.45f);
                var blackFilm = Film("PelliculeNoire", Hex("16110A"), 0.3f, 0.1f);
                var brass = Film("PelliculeLaiton", Hex("C9A860"), 0.3f, 0.45f);
                var carnation = Film("PelliculeOeillet", Hex("A81E1E"), 0.1f, 0.4f);
                var burnt = Film("PelliculeBrulee", Hex("D2701E"), 0f, 0.9f);
                var hatBlack = GetMaterial("HautDeFormeNoir", Hex("16110A"), 0.35f);
                var ribbon = GetMaterial("RubanBordeaux", Hex("6A1818"), 0.3f);
                var gold = GetMaterial("PommeauDore", Hex("C9A860"), 0.7f, Hex("C9A860") * 0.15f);
                var faceMat = GetMaterial("VisageProjecteur", Color.white, 0f, new Color(1f, 0.96f, 0.85f) * 8f);
                var rimLight = GetMaterial("LisereLumiere", Hex("3A2A18"), 0.2f, Hex("FFD890") * 0.45f);
                var handLight = GetMaterial("MainsLumiere", Color.white, 0f, new Color(1f, 0.92f, 0.75f) * 6f);

                Transform hat = null, hatHead = null, hatHand = null;
                Renderer face = null;
                Light faceGlow = null;
                var tails = new List<Transform>();
                var depths = new List<int>();
                var glows = new List<GameObject>();

                var v = BuildVariant(body, "Maître de Cérémonie", CeremonyFolder, "MaitreCeremonie_Animator", null, 1.85f, keywords,
                    new[] { "Annonce", "Course", "Cherche" }, states, null,
                    t =>
                    {
                        var rig = Level4Builder.BuildFigure(t, coat, trousers, white, blackFilm, blackFilm);
                        // 1,85 m, mince et très droit.
                        t.localScale = new Vector3(0.93f, 1.06f, 0.93f);
                        // Pas de visage (la lampe le remplace), pas de cheveux, pas de ceinture de peignoir.
                        foreach (var tr in t.GetComponentsInChildren<Transform>(true))
                            if (tr.name.StartsWith("Cheveux") || tr.name is "Peau (crâne)" or "Peau (mâchoire)" or "Peau (nez)" or "Peau (oreille)"
                                or "Blanc de l'œil" or "Iris" or "Lèvres" or "Haut (ceinture nouée)" or "Haut (nœud)" or "Pyjama (col)")
                                tr.gameObject.SetActive(false);
                        return (rig, new Renderer[0]);
                    },
                    a =>
                    {
                        // --- Le visage-projecteur ---
                        face = Visual(PrimitiveType.Sphere, "Visage-projecteur", a.head, new Vector3(0f, 0.12f, 0.03f), Vector3.one * 0.2f, faceMat).GetComponent<Renderer>();
                        face.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        var glowGo = new GameObject("Lueur du visage");
                        glowGo.transform.SetParent(face.transform, false);
                        glowGo.transform.localPosition = new Vector3(0f, 0f, 0.8f);
                        faceGlow = glowGo.AddComponent<Light>();
                        faceGlow.type = LightType.Point;
                        faceGlow.range = 2.6f;
                        faceGlow.intensity = 2.2f;
                        faceGlow.color = Hex("FFE9C0");
                        faceGlow.shadows = LightShadows.None;

                        // --- Haut-de-forme : sombre, liseré de lumière sous le bord (il se découpe sur la lueur) ---
                        hatHead = new GameObject("Place du chapeau (tête)").transform;
                        hatHead.SetParent(a.head, false);
                        hatHead.localPosition = new Vector3(0f, 0.34f, -0.005f);
                        hatHead.localRotation = Quaternion.Euler(-4f, 0f, 0f);
                        hat = new GameObject("Haut-de-forme").transform;
                        hat.SetParent(hatHead, false);
                        Visual(PrimitiveType.Cylinder, "Bord", hat, new Vector3(0f, -0.1f, 0f), new Vector3(0.34f, 0.008f, 0.34f), hatBlack);
                        Visual(PrimitiveType.Cylinder, "Liseré de lumière", hat, new Vector3(0f, -0.106f, 0f), new Vector3(0.345f, 0.003f, 0.345f), rimLight);
                        Visual(PrimitiveType.Cylinder, "Calotte", hat, new Vector3(0f, 0.02f, 0f), new Vector3(0.21f, 0.11f, 0.21f), hatBlack);
                        Visual(PrimitiveType.Cylinder, "Ruban bordeaux", hat, new Vector3(0f, -0.07f, 0f), new Vector3(0.216f, 0.02f, 0.216f), ribbon);
                        // Place du chapeau dans la main droite (révérence) : tenu devant lui, calotte vers le sol.
                        hatHand = new GameObject("Place du chapeau (main)").transform;
                        hatHand.SetParent(a.handR, false);
                        hatHand.localPosition = new Vector3(0f, a.handY - 0.05f, 0.14f);
                        hatHand.localRotation = Quaternion.Euler(-100f, 0f, 0f);

                        // --- Plastron, nœud papillon, boutons de laiton, œillet ---
                        Visual(PrimitiveType.Cube, "Plastron", a.chest, new Vector3(0f, a.chestY - 0.02f, 0.118f), new Vector3(0.12f, 0.25f, 0.014f), white);
                        foreach (var side in new[] { -1f, 1f })
                            Visual(PrimitiveType.Cube, "Nœud papillon", a.chest, new Vector3(side * 0.028f, a.chestY + 0.1f, 0.13f), new Vector3(0.05f, 0.035f, 0.015f), blackFilm, new Vector3(0f, 0f, side * 12f));
                        for (int row = 0; row < 2; row++)
                            foreach (var x in new[] { -0.05f, 0.05f })
                                Visual(PrimitiveType.Sphere, "Bouton de laiton", a.chest, new Vector3(x, a.chestY - 0.12f - row * 0.08f, 0.122f), Vector3.one * 0.022f, brass);
                        Visual(PrimitiveType.Sphere, "Œillet rouge", a.chest, new Vector3(0.095f, a.chestY + 0.04f, 0.12f), Vector3.one * 0.038f, carnation);

                        // --- Basques de la queue-de-pie : 3 segments rigides chacune, qui claquent en courant ---
                        foreach (var side in new[] { -1f, 1f })
                        {
                            var j0 = new GameObject(side < 0f ? "Basque G" : "Basque D").transform;
                            j0.SetParent(a.hips, false);
                            j0.localPosition = new Vector3(side * 0.075f, 0.02f, -0.13f);
                            Visual(PrimitiveType.Cube, "Basque (haut)", j0, new Vector3(0f, -0.1f, 0f), new Vector3(0.13f, 0.2f, 0.02f), coat);
                            var j1 = new GameObject("Basque (milieu)").transform;
                            j1.SetParent(j0, false);
                            j1.localPosition = new Vector3(0f, -0.2f, 0f);
                            Visual(PrimitiveType.Cube, "Basque (milieu)", j1, new Vector3(0f, -0.09f, 0f), new Vector3(0.12f, 0.18f, 0.02f), coat);
                            var j2 = new GameObject("Basque (bout)").transform;
                            j2.SetParent(j1, false);
                            j2.localPosition = new Vector3(0f, -0.18f, 0f);
                            Visual(PrimitiveType.Cube, "Basque (bout)", j2, new Vector3(0f, -0.05f, 0f), new Vector3(0.11f, 0.1f, 0.02f), coat);
                            // Bouts de pellicule brûlée qui pendent (bord orange).
                            for (int k = 0; k < 3; k++)
                                Visual(PrimitiveType.Cube, "Pellicule effilochée", j2, new Vector3((k - 1) * 0.035f, -0.12f - (k % 2) * 0.02f, 0f),
                                    new Vector3(0.022f, 0.05f, 0.012f), burnt, new Vector3(0f, 0f, (k - 1) * 10f));
                            int s = side < 0f ? -1 : 1;
                            tails.AddRange(new[] { j0, j1, j2 });
                            depths.AddRange(new[] { 1 * s, 2 * s, 3 * s });
                        }

                        // --- Canne noire à pommeau doré (main gauche) ---
                        Visual(PrimitiveType.Sphere, "Pommeau doré", a.handL, new Vector3(0f, a.handY + 0.01f, 0.05f), Vector3.one * 0.045f, gold);
                        Visual(PrimitiveType.Cylinder, "Canne", a.handL, new Vector3(0f, a.handY - 0.42f, 0.05f), new Vector3(0.022f, 0.42f, 0.022f), blackFilm);

                        // --- Mains de lumière (Attaque) ---
                        foreach (var hand in new[] { a.handL, a.handR })
                        {
                            var g = Visual(PrimitiveType.Sphere, "Main de lumière", hand, new Vector3(0f, a.handY - 0.02f, 0.02f), Vector3.one * 0.13f, handLight);
                            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                            var l = new GameObject("Lumière de la main").AddComponent<Light>();
                            l.transform.SetParent(g.transform, false);
                            l.type = LightType.Point;
                            l.range = 2.2f;
                            l.intensity = 3f;
                            l.color = Hex("FFE9C0");
                            l.shadows = LightShadows.None;
                            g.SetActive(false);
                            glows.Add(g);
                        }
                        return null;
                    });

                // Modèle Mixamo : tout le corps passe en « vieille pellicule » (texture d'origine, teinte sépia).
                if (v.animator != null)
                    foreach (var smr in v.animator.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    {
                        var mats = smr.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            var src = mats[i];
                            var m = Film("Pellicule_Mixamo_" + i + "_" + smr.name.Replace(' ', '_'), src != null && src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Hex("6E5536"));
                            var tex = src == null ? null : src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
                            if (tex != null) m.SetTexture("_MainTex", tex);
                            mats[i] = m;
                        }
                        smr.sharedMaterials = mats;
                    }

                figure.animator = v.animator;
                figure.rig = v.rig;
                figure.visualRoot = v.root.transform;
                figure.face = face;
                figure.faceGlow = faceGlow;
                figure.hat = hat;
                figure.hatHead = hatHead;
                figure.hatHand = hatHand;
                figure.tailJoints = tails.ToArray();
                figure.tailDepth = depths.ToArray();
                figure.handGlows = glows.ToArray();
                figure.particleMaterial = SpriteMaterial("ParticulePellicule");

                // Le faisceau : sa vue (35°, 15 m, blanc chaud). Orienté à chaque image par CeremonyMasterFigure.
                var beamGo = new GameObject("Faisceau (sa vue)");
                beamGo.transform.SetParent(root.transform, false);
                beamGo.transform.localPosition = new Vector3(0f, monster.faceHeight, 0.12f);
                var beam = beamGo.AddComponent<Light>();
                beam.type = LightType.Spot;
                beam.spotAngle = monster.beamAngle;
                beam.innerSpotAngle = monster.beamAngle * 0.55f;
                beam.range = monster.beamRange;
                beam.color = Hex("FFF4CC");
                beam.intensity = figure.beamIntensity;
                beam.shadows = LightShadows.Soft;
                figure.beam = beam;
                figure.beamPitch = monster.beamPitch;

                // Halo (texture faite au lancement) : caché tant que le jeu ne tourne pas.
                var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                halo.name = "Halo du visage";
                Object.DestroyImmediate(halo.GetComponent<Collider>());
                halo.transform.SetParent(root.transform, false);
                halo.transform.localPosition = new Vector3(0f, monster.faceHeight, 0.1f);
                var haloR = halo.GetComponent<Renderer>();
                haloR.sharedMaterial = SpriteMaterial("HaloProjecteur");
                haloR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                haloR.enabled = false;
                figure.halo = haloR;

                figure.voice = Voice(root, 2f, 24f);
                figure.hum = Voice(root, 1f, 12f);
                monster.figure = figure;
                return SavePrefab(root, "MaitreCeremonie");
            }
        }
    }
}
