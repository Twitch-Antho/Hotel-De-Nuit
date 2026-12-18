using System.Collections.Generic;
using System.IO;
using System.Linq;
using HotelDeNuit.Monsters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        static partial class Level2Builder
        {
            // ==================================================================
            // Le Cuisto en vrai modèle Mixamo
            // ==================================================================
            //
            // Fichiers attendus dans Assets/_HotelDeNuit/Models/Chef/ (téléchargés sur Mixamo) :
            //   - le personnage en FBX « With Skin » (celui qui contient un maillage) ;
            //   - 6 animations « In Place » en FBX « Without Skin ». On les reconnaît à leur nom (anglais ou français) :
            //       marche (walk), idle, course (run), coup vers le bas (attack / strike / melee),
            //       réaction à un coup (hit / reaction), cri (scream / yell / roar).
            // Le builder règle l'import (Humanoid, avatar créé depuis le personnage, pas de root motion),
            // crée l'Animator Controller « ChefAnimator », puis monte le prefab : modèle mis à 2 m,
            // peau « brûlée », toque + bandeau de gaze sur la tête, tablier sur la colonne, couperet dans la main droite.

            const string MixamoFolder = "Assets/_HotelDeNuit/Models/Chef";
            const string ControllerPath = MixamoFolder + "/ChefAnimator.controller";

            enum ChefClip { Marche, Idle, Course, Coup, Touche, Cri }

            static readonly Dictionary<ChefClip, string[]> ClipKeywords = new()
            {
                { ChefClip.Marche, new[] { "walk", "marche" } },
                { ChefClip.Idle, new[] { "idle", "breath", "repos" } },
                { ChefClip.Course, new[] { "run", "course", "sprint", "charge" } },
                { ChefClip.Coup, new[] { "attack", "strike", "melee", "swing", "stab", "slash", "punch", "coup", "frappe" } },
                { ChefClip.Touche, new[] { "hit", "reaction", "impact", "stun", "touche", "react" } },
                { ChefClip.Cri, new[] { "scream", "yell", "roar", "shout", "taunt", "cri" } },
            };

            [MenuItem("Hotel de Nuit/Cuisto/Brancher le modèle Mixamo (reconstruit le prefab du Chef)")]
            static void RebuildChefMenu()
            {
                var prefab = BuildChefPrefab();
                Debug.Log("[Hotel de Nuit] Prefab du Chef reconstruit : " + AssetDatabase.GetAssetPath(prefab));
            }

            /// <summary>Monte le corps Mixamo sous le Chef. Faux (rien n'est fait) si le modèle n'est pas encore là.</summary>
            static bool BuildMixamoChef(GameObject root, ChefRig rig, Material skin, Material apron, Material gauze, Material toque,
                                        Material blade, Material blood, Material handle, Material metal)
            {
                if (!AssetDatabase.IsValidFolder(MixamoFolder)) return false;
                var fbxs = Directory.GetFiles(MixamoFolder, "*.fbx", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).ToList();
                if (fbxs.Count == 0) return false;

                // 1) Le personnage = le FBX qui a un maillage avec os.
                string character = fbxs.FirstOrDefault(p =>
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    return go != null && go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.sharedMesh != null && r.sharedMesh.vertexCount > 500);
                });
                if (character == null)
                {
                    Debug.LogWarning("[Hotel de Nuit] Models/Chef : aucun FBX « With Skin » (personnage) trouvé, le Chef reste procédural.");
                    return false;
                }

                // 2) Import Humanoid : avatar depuis le personnage, les animations le copient.
                var charImporter = (ModelImporter)AssetImporter.GetAtPath(character);
                if (charImporter.animationType != ModelImporterAnimationType.Human || charImporter.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
                {
                    charImporter.animationType = ModelImporterAnimationType.Human;
                    charImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    charImporter.SaveAndReimport();
                }
                var avatar = AssetDatabase.LoadAllAssetsAtPath(character).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isHuman)
                {
                    Debug.LogWarning("[Hotel de Nuit] Le personnage Mixamo n'a pas d'avatar Humanoid valide : le Chef reste procédural.");
                    return false;
                }

                var clips = new Dictionary<ChefClip, AnimationClip>();
                foreach (var path in fbxs.Where(p => p != character))
                {
                    string name = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    var kind = ClipKeywords.Where(k => k.Value.Any(name.Contains)).Select(k => (ChefClip?)k.Key).FirstOrDefault();
                    if (kind == null) { Debug.LogWarning("[Hotel de Nuit] Animation Mixamo non reconnue (renomme-la) : " + path); continue; }
                    bool loop = kind is ChefClip.Marche or ChefClip.Idle or ChefClip.Course;
                    ConfigureAnimation(path, avatar, loop);
                    var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                    if (clip != null && !clips.ContainsKey(kind.Value)) clips[kind.Value] = clip;
                }
                foreach (ChefClip k in System.Enum.GetValues(typeof(ChefClip)))
                    if (!clips.ContainsKey(k)) Debug.LogWarning("[Hotel de Nuit] Animation du Cuisto manquante : " + k + " (mets le FBX dans " + MixamoFolder + ").");

                var controller = BuildController(clips);

                // 3) Le modèle, mis à environ 2 m.
                var t = root.transform;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(character));
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.name = "Modèle (Mixamo)";
                model.transform.SetParent(t, false);
                var renderers = model.GetComponentsInChildren<Renderer>();
                var bounds = renderers[0].bounds;
                foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                float scale = 2f / Mathf.Max(0.1f, bounds.size.y);
                model.transform.localScale *= scale;
                model.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);

                var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
                animator.avatar = avatar;
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

                // 4) Peau brûlée : les matériaux de peau (nom « skin / body / face / head ») reçoivent la texture brûlée.
                foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                        if (mats.Length == 1 || n.Contains("skin") || n.Contains("body") || n.Contains("face") || n.Contains("head")) mats[i] = skin;
                    }
                    r.sharedMaterials = mats;
                }

                // 5) Habillage attaché aux os (repères alignés sur le Chef, pas sur l'axe des os Mixamo).
                Transform Attach(HumanBodyBones bone, string name)
                {
                    var b = animator.GetBoneTransform(bone);
                    if (b == null) return null;
                    var a = new GameObject(name).transform;
                    a.SetParent(b, false);
                    a.SetPositionAndRotation(b.position, t.rotation);
                    a.localScale = Vector3.one * (1f / Mathf.Max(0.0001f, b.lossyScale.x));
                    return a;
                }
                var head = Attach(HumanBodyBones.Head, "Attache tête");
                if (head != null)
                {
                    Visual(PrimitiveType.Cylinder, "Bandeau de gaze", head, new Vector3(0f, 0.1f, 0.02f), new Vector3(0.21f, 0.035f, 0.23f), gauze, new Vector3(-6f, 0f, 0f));
                    foreach (var x in new[] { -0.035f, 0.035f })
                        Visual(PrimitiveType.Sphere, "Sang sous la gaze", head, new Vector3(x, 0.1f, 0.125f), new Vector3(0.05f, 0.04f, 0.006f), blood);
                    Visual(PrimitiveType.Sphere, "Nœud", head, new Vector3(0.02f, 0.11f, -0.1f), new Vector3(0.045f, 0.04f, 0.03f), gauze);
                    var hat = new GameObject("Toque").transform;
                    hat.SetParent(head, false);
                    hat.localPosition = new Vector3(0.02f, 0.2f, -0.02f);
                    hat.localRotation = Quaternion.Euler(-10f, 0f, -14f);
                    Visual(PrimitiveType.Cylinder, "Bandeau de la toque", hat, Vector3.zero, new Vector3(0.22f, 0.06f, 0.23f), toque);
                    Visual(PrimitiveType.Sphere, "Champignon (froissé)", hat, new Vector3(0.02f, 0.12f, 0f), new Vector3(0.3f, 0.18f, 0.28f), toque);
                    Visual(PrimitiveType.Sphere, "Pli affaissé", hat, new Vector3(0.1f, 0.1f, 0.04f), new Vector3(0.13f, 0.1f, 0.13f), toque);
                }
                var spine = Attach(HumanBodyBones.Spine, "Attache tablier");
                if (spine != null)
                {
                    Visual(PrimitiveType.Cube, "Tablier", spine, new Vector3(0f, -0.25f, 0.2f), new Vector3(0.5f, 0.75f, 0.015f), apron, new Vector3(-4f, 0f, 0f));
                    Visual(PrimitiveType.Cube, "Bavette", spine, new Vector3(0f, 0.18f, 0.19f), new Vector3(0.3f, 0.3f, 0.015f), apron, new Vector3(-12f, 0f, 0f));
                }
                var hand = Attach(HumanBodyBones.RightHand, "Attache couperet");
                if (hand != null)
                {
                    // Manche dans le poing (axe vertical du Chef au repos), lame vers l'avant.
                    var cleaver = new GameObject("Couperet").transform;
                    cleaver.SetParent(hand, false);
                    cleaver.localPosition = new Vector3(0.02f, -0.06f, 0.03f);
                    cleaver.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Visual(PrimitiveType.Cylinder, "Manche", cleaver, Vector3.zero, new Vector3(0.035f, 0.07f, 0.03f), handle);
                    foreach (var y in new[] { -0.035f, 0.025f })
                        Visual(PrimitiveType.Sphere, "Rivet", cleaver, new Vector3(0f, y, 0f), new Vector3(0.04f, 0.01f, 0.01f), metal);
                    Visual(PrimitiveType.Cube, "Lame", cleaver, new Vector3(0f, 0.22f, 0.06f), new Vector3(0.01f, 0.3f, 0.17f), blade);
                    Visual(PrimitiveType.Cube, "Sang sur le tranchant", cleaver, new Vector3(0f, 0.25f, 0.125f), new Vector3(0.014f, 0.2f, 0.045f), blood);
                }

                // 6) Comportement : ChefAnimator (animation + couches procédurales). ChefRig reste, sans membres, pour les sons.
                var anim = root.AddComponent<ChefAnimator>();
                anim.monster = root.GetComponent<ChefMonster>();
                anim.animator = animator;

                // Pose de la photo du carnet : un instant de la course.
                if (clips.TryGetValue(ChefClip.Course, out var run))
                {
                    try { run.SampleAnimation(model, run.length * 0.3f); }
                    catch (System.Exception e) { Debug.Log("[Hotel de Nuit] Pose de photo non appliquée : " + e.Message); }
                }
                Debug.Log("[Hotel de Nuit] Cuisto Mixamo monté : " + Path.GetFileName(character) + " + " + clips.Count + " animation(s).");
                return true;
            }

            /// <summary>Animation Mixamo : Humanoid (avatar du personnage), sur place (pas de root motion).</summary>
            static void ConfigureAnimation(string path, Avatar avatar, bool loop)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatar;
                importer.importAnimation = true;
                var defaults = importer.defaultClipAnimations;
                foreach (var c in defaults)
                {
                    c.loopTime = loop;
                    c.lockRootRotation = true;
                    c.lockRootHeightY = true;
                    c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                }
                importer.clipAnimations = defaults;
                importer.SaveAndReimport();
            }

            /// <summary>
            /// Animator Controller « ChefAnimator » : paramètres Speed (float) et Etat (int = ChefState).
            /// États : Patrouille (idle / marche / course selon Speed), Écoute, Alerte (cri), Charge (course),
            /// Frappe (coup vers le bas), Étourdi (réaction). Transitions depuis « Any State » selon Etat.
            /// </summary>
            static AnimatorController BuildController(Dictionary<ChefClip, AnimationClip> clips)
            {
                AssetDatabase.DeleteAsset(ControllerPath);
                var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
                controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
                controller.AddParameter("Etat", AnimatorControllerParameterType.Int);
                var layers = controller.layers;
                layers[0].iKPass = true; // tête vers le bruit, main sur les murs
                controller.layers = layers;
                var sm = controller.layers[0].stateMachine;

                AnimationClip Clip(ChefClip k, ChefClip fallback) => clips.TryGetValue(k, out var c) ? c : clips.TryGetValue(fallback, out var f) ? f : null;

                // Patrouille : mélange idle → marche lourde → course.
                var patrol = sm.AddState("Patrouille");
                var tree = new BlendTree { name = "Idle-Marche-Course", blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
                AssetDatabase.AddObjectToAsset(tree, controller);
                if (Clip(ChefClip.Idle, ChefClip.Marche) is { } idle) tree.AddChild(idle, 0f);
                if (Clip(ChefClip.Marche, ChefClip.Idle) is { } walk) tree.AddChild(walk, 1.2f);
                if (Clip(ChefClip.Course, ChefClip.Marche) is { } run) tree.AddChild(run, 4.5f);
                patrol.motion = tree;
                sm.defaultState = patrol;

                var listen = sm.AddState("Ecoute");
                listen.motion = Clip(ChefClip.Idle, ChefClip.Marche);
                var alert = sm.AddState("Alerte");
                alert.motion = Clip(ChefClip.Cri, ChefClip.Idle);
                var charge = sm.AddState("Charge");
                charge.motion = Clip(ChefClip.Course, ChefClip.Marche);
                var strike = sm.AddState("Frappe");
                strike.motion = Clip(ChefClip.Coup, ChefClip.Idle);
                var stunned = sm.AddState("Etourdi");
                stunned.motion = Clip(ChefClip.Touche, ChefClip.Idle);

                void Go(AnimatorState to, ChefState state, float duration = 0.18f)
                {
                    var tr = sm.AddAnyStateTransition(to);
                    tr.AddCondition(AnimatorConditionMode.Equals, (int)state, "Etat");
                    tr.duration = duration;
                    tr.hasExitTime = false;
                    tr.canTransitionToSelf = false;
                }
                Go(patrol, ChefState.Errance);
                Go(patrol, ChefState.Enquete);
                Go(listen, ChefState.Ecoute, 0.3f);
                Go(alert, ChefState.Alerte, 0.08f); // la tête claque : transition très courte
                Go(charge, ChefState.Chasse, 0.12f);
                Go(strike, ChefState.Frappe, 0.1f);
                Go(stunned, ChefState.Etourdi, 0.08f);
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
                return controller;
            }
        }
    }
}
