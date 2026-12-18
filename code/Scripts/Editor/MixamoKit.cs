using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Outils communs pour brancher un personnage Mixamo sur un monstre (Femme de Ménage, Chevaliers...).
    /// Dossier attendu : le personnage en FBX « With Skin » + des animations « In Place » en FBX « Without Skin »,
    /// reconnues à leur nom de fichier (mots-clés anglais ou français).
    /// </summary>
    public static class MixamoKit
    {
        /// <summary>Un état de l'Animator : son nom, l'animation (et celle de secours), les valeurs du paramètre « Etat » qui y mènent.</summary>
        public struct StateSpec
        {
            public string name, clip, fallback;
            public int[] etats;
            public float blend;
            public StateSpec(string name, string clip, string fallback, float blend, params int[] etats)
            { this.name = name; this.clip = clip; this.fallback = fallback; this.blend = blend; this.etats = etats; }
        }

        /// <summary>
        /// Monte le personnage Mixamo du dossier sous « parent » (mis à la hauteur « height », pieds au sol), avec son Animator
        /// et un contrôleur construit d'après « states ». Renvoie null si le dossier n'a pas encore de personnage.
        /// « clipKeywords » : nom logique → mots-clés du nom de fichier ; « loops » : animations qui bouclent.
        /// </summary>
        public static Animator Mount(Transform parent, string folder, string controllerName, float height,
            Dictionary<string, string[]> clipKeywords, ICollection<string> loops, StateSpec[] states,
            Dictionary<string, (string clip, float threshold)[]> blends, out Dictionary<string, AnimationClip> clips, string characterKeyword = null)
        {
            clips = new Dictionary<string, AnimationClip>();
            if (!AssetDatabase.IsValidFolder(folder)) return null;
            var fbxs = Directory.GetFiles(folder, "*.fbx", SearchOption.AllDirectories).Select(p => p.Replace('\\', '/')).ToList();
            if (fbxs.Count == 0) return null;

            // Personnages = FBX avec un vrai maillage (plusieurs possibles : Passager_Homme / Passager_Femme).
            var characters = fbxs.Where(p =>
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                return go != null && go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Any(r => r.sharedMesh != null && r.sharedMesh.vertexCount > 500);
            }).ToList();
            string character = characterKeyword == null ? characters.FirstOrDefault()
                : characters.FirstOrDefault(p => Path.GetFileNameWithoutExtension(p).ToLowerInvariant().Contains(characterKeyword.ToLowerInvariant()));
            if (character == null)
            {
                Debug.LogWarning("[Hotel de Nuit] " + folder + " : aucun FBX « With Skin » (personnage) : on garde le modèle provisoire.");
                return null;
            }
            var importer = (ModelImporter)AssetImporter.GetAtPath(character);
            if (importer.animationType != ModelImporterAnimationType.Human || importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.SaveAndReimport();
            }
            var avatar = AssetDatabase.LoadAllAssetsAtPath(character).OfType<Avatar>().FirstOrDefault();
            if (avatar == null || !avatar.isHuman)
            {
                Debug.LogWarning("[Hotel de Nuit] " + character + " : pas d'avatar Humanoid valide, on garde le modèle provisoire.");
                return null;
            }

            foreach (var path in fbxs.Where(p => !characters.Contains(p)))
            {
                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                var key = clipKeywords.FirstOrDefault(k => k.Value.Any(file.Contains)).Key;
                if (key == null) { Debug.LogWarning("[Hotel de Nuit] Animation Mixamo non reconnue (renomme-la) : " + path); continue; }
                ConfigureAnimation(path, avatar, loops.Contains(key));
                var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview"));
                if (clip != null && !clips.ContainsKey(key)) clips[key] = clip;
            }
            foreach (var k in clipKeywords.Keys)
                if (!clips.ContainsKey(k)) Debug.LogWarning("[Hotel de Nuit] " + folder + " : animation manquante « " + k + " » (mots-clés : " + string.Join(", ", clipKeywords[k]) + ").");

            var controller = BuildController(folder + "/" + controllerName + ".controller", clips, states, blends);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(character));
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Modèle (Mixamo)";
            model.transform.SetParent(parent, false);
            var renderers = model.GetComponentsInChildren<Renderer>();
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float scale = height / Mathf.Max(0.1f, bounds.size.y);
            model.transform.localScale *= scale;
            model.transform.localPosition = new Vector3(0f, -bounds.min.y * scale, 0f);

            var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            Debug.Log("[Hotel de Nuit] Mixamo monté depuis " + folder + " : " + Path.GetFileName(character) + " + " + clips.Count + " animation(s).");
            return animator;
        }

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
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            }
            importer.clipAnimations = defaults;
            importer.SaveAndReimport();
        }

        /// <summary>Contrôleur : paramètres Speed (float), Etat (int), Frappe (trigger) ; transitions depuis « Any State » selon Etat.</summary>
        static AnimatorController BuildController(string path, Dictionary<string, AnimationClip> clips, StateSpec[] states,
            Dictionary<string, (string clip, float threshold)[]> blends)
        {
            AssetDatabase.DeleteAsset(path);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Etat", AnimatorControllerParameterType.Int);
            controller.AddParameter("Frappe", AnimatorControllerParameterType.Trigger);
            var sm = controller.layers[0].stateMachine;
            AnimationClip Clip(string key, string fallback) => key != null && clips.TryGetValue(key, out var c) ? c : fallback != null && clips.TryGetValue(fallback, out var f) ? f : clips.Values.FirstOrDefault();

            AnimatorState first = null;
            foreach (var spec in states)
            {
                var st = sm.AddState(spec.name);
                if (blends != null && blends.TryGetValue(spec.name, out var speedBlend))
                {
                    var tree = new BlendTree { name = spec.name, blendParameter = "Speed", blendType = BlendTreeType.Simple1D, useAutomaticThresholds = false };
                    AssetDatabase.AddObjectToAsset(tree, controller);
                    foreach (var (clip, threshold) in speedBlend)
                        if (Clip(clip, spec.fallback) is { } c) tree.AddChild(c, threshold);
                    st.motion = tree;
                }
                else st.motion = Clip(spec.clip, spec.fallback);
                first ??= st;
                foreach (var etat in spec.etats)
                {
                    var tr = sm.AddAnyStateTransition(st);
                    tr.AddCondition(AnimatorConditionMode.Equals, etat, "Etat");
                    tr.duration = spec.blend;
                    tr.hasExitTime = false;
                    tr.canTransitionToSelf = false;
                }
            }
            if (first != null) sm.defaultState = first;
            // Coup (Frappe) depuis n'importe où, puis retour à l'état par défaut.
            if (clips.ContainsKey("Coup"))
            {
                var strike = sm.AddState("Coup");
                strike.motion = clips["Coup"];
                var tr = sm.AddAnyStateTransition(strike);
                tr.AddCondition(AnimatorConditionMode.If, 0f, "Frappe");
                tr.duration = 0.08f;
                tr.hasExitTime = false;
                if (first != null)
                {
                    var back = strike.AddTransition(first);
                    back.hasExitTime = true;
                    back.exitTime = 0.9f;
                    back.duration = 0.2f;
                }
            }
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>Un repère attaché à un os, aligné sur le personnage (pas sur l'axe de l'os) et à l'échelle 1.</summary>
        public static Transform Attach(Animator animator, HumanBodyBones bone, string name, Transform character)
        {
            var b = animator.GetBoneTransform(bone);
            if (b == null) return null;
            var a = new GameObject(name).transform;
            a.SetParent(b, false);
            a.SetPositionAndRotation(b.position, character.rotation);
            a.localScale = Vector3.one * (1f / Mathf.Max(0.0001f, b.lossyScale.x));
            return a;
        }
    }
}
