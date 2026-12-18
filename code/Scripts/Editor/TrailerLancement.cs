using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.EditorTools
{
    /// <summary>
    /// Menu « Hotel de Nuit > Trailer > Créer la vidéo de lancement (17,5 s) » (environ 18 s depuis que les textes restent 1,5 s) : 1080p 60 i/s, format cinéma (bandes noires).
    /// Le jeu en 15 secondes pour annoncer la sortie : le camion de l'équipe de nuit arrive devant l'hôtel, la lampe
    /// s'allume dans un couloir (l'Araignée au plafond), un monstre par étage (Chef, Chevalier, Femme de Ménage, Garde),
    /// une rafale de plans, la Pianiste, puis le titre et « Bientôt sur Steam ». Bande-son mixée à partir du pack Horror Elements.
    /// Sortie : Trailer/Lancement/HotelDeNuit_Trailer_Lancement.mp4 (+ une image par plan dans Trailer/Lancement/Apercu).
    /// </summary>
    public static class TrailerLancement
    {
        const string ScenePath = "Assets/_HotelDeNuit/Scenes/Hotel_Level1.unity";
        const string Prefabs = "Assets/_HotelDeNuit/Prefabs/";
        const int Width = 1920, Height = 1080, Fps = 60, SampleRate = 44100;
        const float Letterbox = 0.7435f; // 2,39:1 dans une image 16:9

        static readonly Color Gold = new(1f, 0.8f, 0.42f);
        static readonly Color Paper = new(0.93f, 0.9f, 0.84f);
        static readonly Color Blood = new(1f, 0.24f, 0.18f);
        static readonly Color InfoColor = new(0.9f, 0.85f, 0.76f); // sous-titre du logo : plus clair qu'avant (on le lisait mal)

        // ------------------------------------------------------------------
        // Les plans
        // ------------------------------------------------------------------

        /// <summary>Un son posé dans le mixage, à « at » secondes après le début du plan.</summary>
        struct Sfx
        {
            public string sound; public float at, length, gain, fadeIn, fadeOut, clipStart, swell;
            public Sfx(string sound, float at, float length, float gain, float fadeIn = 0.005f, float fadeOut = 0.3f, float clipStart = 0f, float swell = 0f)
            { this.sound = sound; this.at = at; this.length = length; this.gain = gain; this.fadeIn = fadeIn; this.fadeOut = fadeOut; this.clipStart = clipStart; this.swell = swell; }
        }

        enum Kind { Intro, Game, Card, Black, Title, EndCard }

        class Seg
        {
            public Kind kind;
            public string name;
            public float seconds;
            public int Frames => Mathf.RoundToInt(seconds * Fps);
            // Plan du jeu.
            public Vector3 from, to, lookFrom, lookTo;
            public bool torch;
            public float torchOnAt = -1f;      // la lampe s'allume à ce moment du plan (0 → 1)
            public bool flicker, flash;
            public float fov = 55f, exposure = 0.7f;
            public (string prefab, Vector3 position, float facing)[] monsters;
            // Carton.
            public string text;
            public Color color = Paper;
            public List<Sfx> sfx = new();
            // Animatique : texte en bas de l'image, objets du plan, animation image par image.
            public string caption;
            public float captionAt = 0.3f;
            public System.Action<List<Object>> onSetup;
            public System.Action<float, float> onFrame; // (t de 0 à 1, temps en secondes)
            // Intro (camion) et titre personnalisables.
            public (string text, float start, float end, float size, Color color)[] introLines;
            public float driveTime = 9f;
            public string titleTagline, titleInfo;
            public Color? titleColor;
            public float redAt = -1f;           // flash rouge (coup) à ce moment du plan, en secondes
            // Vidéo de lancement : planche de design par-dessus le plan (plein écran, puis fondu), coupe sèche.
            public string board;
            public float boardHold, boardFade;
            public bool hardCut;
        }

        static Seg Game(string name, float seconds, Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, bool torch = false,
            params (string, Vector3, float)[] monsters) =>
            new() { kind = Kind.Game, name = name, seconds = seconds, from = from, to = to, lookFrom = lookFrom, lookTo = lookTo, torch = torch, monsters = monsters };

        /// <summary>Plan éclair de la rafale : coupe sèche avec un flash, petite poussée de caméra.</summary>
        static Seg Flash(string name, float seconds, Vector3 from, Vector3 look, bool torch, string hit, params (string, Vector3, float)[] monsters)
        {
            var s = Game(name, seconds, from, from + (look - from).normalized * 0.7f, look, look, torch, monsters);
            s.flash = true;
            s.fov = 50f;
            s.sfx.Add(new Sfx(hit, 0f, 0.6f, 0.5f, 0.002f, 0.25f));
            return s;
        }

        static Seg Card(string text, float seconds, Color color, string hit, float gain) =>
            new() { kind = Kind.Card, name = "carton_" + text.ToLower().Replace(" ", "_").Replace(".", ""), seconds = seconds, text = text, color = color,
                sfx = { new Sfx(hit, 0f, 2.2f, gain, 0.002f, 0.8f) } };

        // Vidéo de lancement du projet (14/12/2026, d'après le plan de Claude Design) : 17,5 s calées sur
        // Musique_Lancement.wav (120 BPM, temps forts dans Musique_Lancement_temps_forts.txt).
        const string Pack = "Assets/_HotelDeNuit/Trailer/Lancement/";

        /// <summary>Plan de coulisses : la planche de design plein écran 0,5 s, puis fondu en croix vers le monstre en jeu.</summary>
        static Seg Backstage(string board, string name, Vector3 from, Vector3 to, Vector3 look, string prefab, Vector3 at, float facing,
            System.Action<List<Object>> setup = null)
        {
            var s = Game(name, 1f, from, to, look, look, true, (prefab, at, facing));
            s.board = Pack + "Coulisses/" + board + ".png";
            s.boardHold = 0.5f;
            s.boardFade = 0.35f;
            s.hardCut = true; // pas de fondu au noir entre les plans
            s.exposure = 1.4f;
            s.onSetup = setup;
            return s;
        }

        static Monsters.HumanRig RigOf(List<Object> scene, string prefab)
        {
            foreach (var o in scene)
                if (o is GameObject g && g.name.StartsWith(prefab) && g.GetComponentInChildren<Monsters.HumanRig>() is { } r) return r;
            return null;
        }

        static Seg[] BuildSegments()
        {
            var segs = new List<Seg>();

            // 0 – 2 s : le camion de l'équipe de nuit arrive devant l'hôtel.
            segs.Add(new Seg
            {
                kind = Kind.Intro, name = "intro", seconds = 2f, driveTime = 1.6f,
                introLines = new[] { ("Un hôtel abandonné. Une équipe de nuit.", 0.15f, 1.95f, 0.19f, Paper) },
            });

            // 2 – 4 s : on voit enfin l'équipe. Les 4 récupérateurs entrent dans le hall, lampes allumées.
            var team = Game("equipe", 2f, new(-5.2f, 1.5f, 0.3f), new(-5.7f, 1.5f, 0.3f), new(-10f, 1.25f, 0.3f), new(-10f, 1.3f, 0.3f), false,
                ("Joueur", new Vector3(-9.6f, 0f, -0.1f), 90f), ("Joueur", new Vector3(-10.4f, 0f, 1.1f), 90f),
                ("Joueur", new Vector3(-11.3f, 0f, -0.9f), 90f), ("Joueur", new Vector3(-12.0f, 0f, 0.5f), 90f));
            team.hardCut = true;
            team.exposure = 2.1f;
            var teamStart = new List<Vector3>();
            List<Object> teamScene = null;
            team.onSetup = scene =>
            {
                teamScene = scene;
                teamStart.Clear();
                int c = 0;
                foreach (var o in scene)
                {
                    if (o is not GameObject g || !g.name.StartsWith("Joueur")) continue;
                    teamStart.Add(g.transform.position);
                    // La couleur de combinaison de chacun (rouge, bleu, vert, jaune).
                    var p = g.GetComponent<Player.PlayerNetwork>();
                    if (p != null)
                    {
                        var block = new MaterialPropertyBlock();
                        block.SetColor("_BaseColor", Player.PlayerNetwork.SuitColors[c % Player.PlayerNetwork.SuitColors.Length]);
                        foreach (var r in p.tintedRenderers != null && p.tintedRenderers.Length > 0 ? p.tintedRenderers : p.bodyRenderers)
                            if (r != null) r.SetPropertyBlock(block);
                    }
                    // La lampe en main, allumée, qui éclaire devant lui.
                    var anim = g.GetComponent<Player.PlayerBodyAnimator>();
                    if (anim != null && anim.handTorch != null) anim.handTorch.SetActive(true);
                    var beam = new GameObject("Lampe du trailer").AddComponent<Light>();
                    beam.transform.SetParent(g.transform, false);
                    beam.transform.localPosition = new Vector3(0.25f, 1.15f, 0.5f);
                    beam.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
                    beam.type = LightType.Spot; beam.spotAngle = 48f; beam.range = 14f; beam.intensity = 18f;
                    beam.color = new Color(1f, 0.95f, 0.85f); beam.shadows = LightShadows.Soft;
                    c++;
                }
            };
            team.onFrame = (t, time) =>
            {
                if (teamScene == null) return;
                int k = 0;
                foreach (var o in teamScene)
                {
                    if (o is not GameObject g || !g.name.StartsWith("Joueur") || k >= teamStart.Count) continue;
                    float walked = time * 1.35f;
                    g.transform.position = teamStart[k] + Vector3.right * walked;
                    var rig = g.GetComponentInChildren<Monsters.HumanRig>();
                    if (rig != null)
                    {
                        rig.Snapshot(Monsters.RigPose.Marche, walked / (rig.stepLength * 2f) * Mathf.PI * 2f + k * 1.7f);
                        rig.HoldForward(1f, 12f);
                    }
                    k++;
                }
            };
            segs.Add(team);

            // 4 – 7 s : les coulisses. Planche de design → le monstre dans le jeu, même pose.
            segs.Add(Backstage("L2_Cuisto", "coulisses_cuisto", new(0.8f, 1.65f, 164.6f), new(0.6f, 1.65f, 165.4f), new(0f, 1.4f, 169.5f), "Chef", new(0f, 0f, 169.5f), 185f));
            segs.Add(Backstage("L3_Chevaliers", "coulisses_chevalier", new(0.55f, 1.65f, 306.1f), new(0.4f, 1.65f, 306.8f), new(0f, 1.6f, 310f), "Chevalier", new(0f, 0f, 310f), 180f,
                scene => { foreach (var o in scene) if (o is GameObject g && g.GetComponent<Monsters.KnightStatueRig>() is { } r) r.Preview(Monsters.KnightStatueRig.PreviewMode.ChasseVoit); }));
            segs.Add(Backstage("L4_Gardes", "coulisses_garde", new(0.5f, 1.6f, 457.5f), new(0.35f, 1.6f, 458.6f), new(0.2f, 1.55f, 463f), "Garde", new(0.2f, 0f, 462.6f), 180f,
                scene => { var r = RigOf(scene, "Garde"); if (r != null) { r.Snapshot(Monsters.RigPose.Debout, 0f); r.HoldForward(1f, -28f); } }));

            // 7 – 10 s : le jeu, un plan par mécanique.
            // Fouiller : l'armoire du bureau, la lanterne posée au sol.
            var search = Game("fouille", 1f, new(-16.2f, 1.6f, 1.6f), new(-16.9f, 1.5f, 1.1f), new(-19.3f, 1.2f, -0.2f), new(-19.3f, 1.1f, -0.2f), true);
            search.hardCut = true;
            search.exposure = 1.3f;
            search.onSetup = scene =>
            {
                var l = new GameObject("Lanterne au sol").AddComponent<Light>();
                l.transform.position = new Vector3(-18.8f, 0.12f, -1.0f);
                l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.3f); l.intensity = 2.4f; l.range = 4.5f;
                scene.Add(l.gameObject);
            };
            segs.Add(search);
            // Se cacher : accroupi dans le couloir, la lanterne du garde arrive vers nous.
            var hide = Game("cachette_garde", 1f, new(-0.9f, 0.85f, 458.6f), new(-0.95f, 0.82f, 458.9f), new(0f, 1.45f, 464f), new(0f, 1.4f, 463f), false,
                ("Garde", new Vector3(0.1f, 0f, 464.5f), 180f));
            hide.hardCut = true;
            hide.exposure = 1.1f;
            List<Object> hideScene = null;
            hide.onSetup = scene => hideScene = scene;
            hide.onFrame = (t, time) =>
            {
                var r = hideScene != null ? RigOf(hideScene, "Garde") : null;
                if (r == null) return;
                r.transform.root.position = new Vector3(0.1f, 0f, 464.5f - time * 1.3f);
                r.Snapshot(Monsters.RigPose.Marche, time * 1.3f / (r.stepLength * 2f) * Mathf.PI * 2f);
                r.HoldForward(1f, -28f);
            };
            segs.Add(hide);
            // Il vous suit du regard : un résident couché, la tête qui tourne lentement vers nous.
            var gaze = Game("resident_regard", 1f, Vector3.zero, Vector3.zero, Vector3.forward, Vector3.forward, true);
            gaze.hardCut = true;
            gaze.exposure = 1.2f;
            List<Object> gazeScene = null;
            Transform gazeLie = null;
            gaze.onSetup = scene =>
            {
                gazeScene = scene;
                HotelDeNuit.Game.LevelLayout layout = null;
                foreach (var l in Object.FindObjectsByType<HotelDeNuit.Game.LevelLayout>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (l.levelNumber == 4) layout = l;
                if (layout == null || layout.humanBedLies == null || layout.humanBedLies.Length == 0) return;
                gazeLie = layout.humanBedLies[0];
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Client.prefab");
                if (asset == null) return;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                scene.Add(go);
                var npc = go.GetComponent<Monsters.HumanNPC>();
                go.transform.position = gazeLie.position - gazeLie.right * 0.8f;
                if (npc != null && npc.body != null)
                    npc.body.SetPositionAndRotation(gazeLie.position + Vector3.up * 0.06f, Quaternion.LookRotation(gazeLie.up, gazeLie.forward) * Quaternion.Euler(5f, 0f, 0f));
                if (npc != null && npc.sheet != null)
                {
                    npc.sheet.SetActive(true);
                    npc.sheet.transform.SetPositionAndRotation(gazeLie.position + gazeLie.forward * 1.76f + Vector3.up * 0.13f, Quaternion.LookRotation(-gazeLie.forward, Vector3.up));
                    npc.sheet.transform.localScale = new Vector3(1f, 1.4f, 1f);
                }
                var side = Vector3.Cross(Vector3.up, gazeLie.forward).normalized;
                gaze.from = gazeLie.position - gazeLie.forward * 0.35f + Vector3.up * 1.55f;
                gaze.to = gaze.from + gazeLie.forward * 0.3f - Vector3.up * 0.05f;
                gaze.lookFrom = gaze.lookTo = gazeLie.position + gazeLie.forward * 1.7f + Vector3.up * 0.5f;
            };
            gaze.onFrame = (t, time) =>
            {
                var r = gazeScene != null ? RigOf(gazeScene, "Client") : null;
                if (r == null || r.head == null) return;
                r.Snapshot(Monsters.RigPose.Couche, 0f);
                // Immobile... puis la tête pivote lentement vers la caméra.
                float w = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - 0.25f) / 0.6f));
                var cam = gaze.from;
                var to = (cam - r.head.position).normalized;
                var target = Quaternion.FromToRotation(r.head.forward, to) * r.head.rotation;
                r.head.rotation = Quaternion.Slerp(r.head.rotation, target, w * 0.85f);
            };
            segs.Add(gaze);

            // 10 – 12 s : montage des monstres, une coupe sur chaque coup de la musique (qui accélère).
            var montage = new (string name, float seconds, Vector3 from, Vector3 look, string prefab, Vector3 at, float facing, bool flicker)[]
            {
                ("m_chef", 0.5f, new(0.8f, 1.65f, 161.5f), new(0f, 1.4f, 169.5f), "Chef", new(0f, 0f, 169.5f), 180f, false),
                ("m_femme_de_menage", 0.5f, new(13.6f, 1.75f, 310.4f), new(13f, 1.9f, 314f), "FemmeDeMenage", new(13f, 0f, 314.2f), 180f, false),
                ("m_chevalier", 0.25f, new(0f, 1.7f, 305.8f), new(0f, 1.9f, 312f), "Chevalier", new(0f, 0f, 310f), 180f, true),
                ("m_garde", 0.25f, new(0.4f, 1.6f, 458f), new(0.2f, 1.55f, 463f), "Garde", new(0.3f, 0f, 462.5f), 180f, false),
                ("m_araignee", 8f / 60f, new(0.2f, 1.6f, 13.2f), new(0f, 2.9f, 17.2f), "Araignee", new(0f, 3.15f, 17.2f), 180f, false),
                ("m_chef_2", 7f / 60f, new(0.3f, 1.5f, 167.2f), new(0f, 1.6f, 169.5f), "Chef", new(0f, 0f, 169.5f), 185f, false),
                ("m_femme_de_menage_2", 8f / 60f, new(13.2f, 1.7f, 312.6f), new(13f, 1.85f, 314.2f), "FemmeDeMenage", new(13f, 0f, 314.2f), 180f, true),
                ("m_chevalier_2", 7f / 60f, new(0.3f, 1.8f, 308.4f), new(0f, 2f, 310f), "Chevalier", new(0f, 0f, 310f), 180f, true),
            };
            foreach (var m in montage)
            {
                var s = Flash(m.name, m.seconds, m.from, m.look, true, null, (m.prefab, m.at, m.facing));
                s.sfx.Clear();
                s.exposure = 1.4f;
                s.flicker = m.flicker;
                if (m.prefab == "Chevalier")
                    s.onSetup = scene => { foreach (var o in scene) if (o is GameObject g && g.GetComponent<Monsters.KnightStatueRig>() is { } r) r.Preview(Monsters.KnightStatueRig.PreviewMode.ChasseVoit); };
                if (m.prefab == "FemmeDeMenage")
                    s.onSetup = scene => { foreach (var o in scene) if (o is GameObject g && g.GetComponent<Monsters.MaidRig>() is { } r) r.Preview(Monsters.MaidState.Poursuite, 0.15f, 2, 0f); };
                segs.Add(s);
            }

            // 12 – 12,5 s : silence total, noir.
            segs.Add(new Seg { kind = Kind.Black, name = "silence", seconds = 0.5f });

            // 12,5 – 13 s : le jump scare. La Pianiste, tout près, éclairée par-derrière et par-dessous.
            var scare = Game("jump_scare", 0.5f, new(0.2f, 1.6f, 44.6f), new(0.05f, 1.62f, 45.15f), new(0f, 1.55f, 46f), new(0f, 1.62f, 46f), true,
                ("PianisteMysterieuse", new Vector3(0f, 0f, 46f), 180f));
            scare.flash = true;
            scare.fov = 48f;
            scare.exposure = 1.2f;
            scare.onSetup = scene =>
            {
                var rim = new GameObject("Contre-jour").AddComponent<Light>();
                rim.transform.position = new Vector3(0.3f, 2.1f, 47.2f);
                rim.type = LightType.Point; rim.color = new Color(0.75f, 0.85f, 1f); rim.intensity = 6f; rim.range = 3f;
                var under = new GameObject("Lumière par-dessous").AddComponent<Light>();
                under.transform.position = new Vector3(0f, 0.9f, 45.3f);
                under.type = LightType.Point; under.color = new Color(1f, 0.8f, 0.6f); under.intensity = 1.2f; under.range = 1.6f;
                scene.Add(rim.gameObject);
                scene.Add(under.gameObject);
            };
            segs.Add(scare);

            // 13 – 17,5 s : le carton de fin (titre, puis les liens 1 s après).
            segs.Add(new Seg { kind = Kind.EndCard, name = "carton_fin", seconds = 4.5f });
            return segs.ToArray();
        }

        // ------------------------------------------------------------------
        // Le rendu
        // ------------------------------------------------------------------

        [MenuItem("Hotel de Nuit/Trailer/Créer le trailer de lancement (15 s)")]
        public static void CreateFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            EditorUtility.RevealInFinder(Create());
        }

        // Réglages du rendu, modifiés à chaque image.
        static ColorAdjustments _color;
        static DepthOfField _dof;
        static FilmGrain _grain;
        static Vignette _vignette;
        static ChromaticAberration _aberration;
        static Bloom _bloom;

        public static string Create()
        {
            var segs = BuildSegments();
            int total = 0;
            foreach (var s in segs) total += s.Frames;

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Trailer", "Lancement");
            string previews = Path.Combine(folder, "Apercu_Video");
            Directory.CreateDirectory(previews);
            string path = Path.Combine(folder, "HotelDeNuit_Video_Lancement.mp4");
            if (File.Exists(path)) File.Delete(path);

            var audio = BuildAudio(total, segs);
            TrailerAudio.WriteWav(Path.Combine(folder, "HotelDeNuit_Video_Lancement_Son.wav"), audio);

            var video = new VideoTrackAttributes
            {
                frameRate = new MediaRational(Fps), width = Width, height = Height, includeAlpha = false, bitRateMode = VideoBitrateMode.High,
            };
            var sound = new AudioTrackAttributes { sampleRate = new MediaRational(SampleRate), channelCount = 2, language = "fr" };
            int samplesPerFrame = SampleRate / Fps * 2;

            var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var frame = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            var temporary = new List<Object>();
            int index = 0, segStart = 0;
            Seg current = null;
            _images.Clear();

            // Le « look » du film : un volume global prioritaire.
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            temporary.Add(profile);
            _color = profile.Add<ColorAdjustments>(true);
            _dof = profile.Add<DepthOfField>(true);
            _dof.mode.Override(DepthOfFieldMode.Bokeh);
            _grain = profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Medium3);
            _vignette = profile.Add<Vignette>(true);
            _vignette.smoothness.Override(0.45f);
            _aberration = profile.Add<ChromaticAberration>(true);
            _bloom = profile.Add<Bloom>(true);
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.32f, 0.42f, 0.55f));
            split.highlights.Override(new Color(1f, 0.82f, 0.6f));
            split.balance.Override(-15f);
            var tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            var volumeGo = new GameObject("Volume du trailer cinéma");
            temporary.Add(volumeGo);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1000f;
            volume.sharedProfile = profile;

            try
            {
                using var encoder = new MediaEncoder(path, video, sound);
                using var samples = new NativeArray<float>(samplesPerFrame, Allocator.Persistent);
                var cam = MakeCamera(out var camGo, out var torch, out var fill);
                temporary.Add(camGo);
                cam.targetTexture = rt;

                void Push(string preview = null)
                {
                    RenderTexture.active = rt;
                    frame.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                    RenderTexture.active = null;
                    frame.Apply(false);
                    ApplyOverlays(frame, index / (float)Fps, current, (index - segStart) / (float)Fps);
                    if (preview != null) File.WriteAllBytes(Path.Combine(previews, preview + ".png"), frame.EncodeToPNG());
                    encoder.AddFrame(frame);
                    var slice = samples;
                    for (int i = 0; i < samplesPerFrame; i++) slice[i] = audio[index * samplesPerFrame + i];
                    encoder.AddSamples(slice);
                    index++;
                }

                void Render()
                {
                    RenderTexture.active = rt;
                    GL.Clear(true, true, Color.black);
                    RenderTexture.active = null;
                    cam.Render();
                }

                var rng = new System.Random(11);
                foreach (var seg in segs)
                {
                    current = seg;
                    segStart = index;
                    var scene = new List<Object>();
                    try
                    {
                        int frames = seg.Frames;
                        switch (seg.kind)
                        {
                            case Kind.Intro: RenderIntro(seg, cam, camGo, torch, fill, scene, Render, Push); break;
                            case Kind.Title: RenderTitle(seg, cam, camGo, torch, fill, scene, Render, Push); break;
                            case Kind.Card: RenderCard(seg, cam, camGo, torch, fill, scene, Render, Push); break;
                            case Kind.Black:
                            case Kind.EndCard:
                                SetLook(fade: 0f);
                                camGo.transform.position = new Vector3(0f, -3000f, 0f);
                                torch.enabled = fill.enabled = false;
                                for (int f = 0; f < frames; f++) { Render(); Push(seg.kind == Kind.EndCard && f == frames - 30 ? seg.name : null); }
                                break;
                            default: RenderGame(seg, cam, camGo, torch, fill, scene, Render, Push, rng); break;
                        }
                    }
                    finally
                    {
                        foreach (var o in scene) if (o != null) Object.DestroyImmediate(o);
                    }
                }
                cam.targetTexture = null;
            }
            finally
            {
                foreach (var o in temporary) if (o != null) Object.DestroyImmediate(o);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(frame);
            }
            Debug.Log($"[Hotel de Nuit] Trailer cinéma créé ({index} images, {index / (float)Fps:0.0} s) : {path}");
            return path;
        }

        /// <summary>Une image PNG 1920 × 1080 de Claude Design, avec le rectangle où elle n'est pas transparente.</summary>
        class Overlay { public Color32[] px; public int x0, y0, x1, y1; }
        static readonly Dictionary<string, Overlay> _images = new();

        static Overlay LoadOverlay(string assetPath)
        {
            if (_images.TryGetValue(assetPath, out var o)) return o;
            string full = Path.Combine(Directory.GetParent(Application.dataPath).FullName, assetPath);
            if (File.Exists(full))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(File.ReadAllBytes(full)) && tex.width == Width && tex.height == Height)
                {
                    o = new Overlay { px = tex.GetPixels32(), x0 = Width, y0 = Height, x1 = -1, y1 = -1 };
                    for (int y = 0; y < Height; y++)
                        for (int x = 0; x < Width; x++)
                            if (o.px[y * Width + x].a > 0)
                            {
                                if (x < o.x0) o.x0 = x; if (x > o.x1) o.x1 = x;
                                if (y < o.y0) o.y0 = y; if (y > o.y1) o.y1 = y;
                            }
                }
                Object.DestroyImmediate(tex);
            }
            if (o == null) Debug.LogWarning("[Hotel de Nuit] Vidéo de lancement : image introuvable ou pas en 1920 × 1080 : " + assetPath);
            _images[assetPath] = o;
            return o;
        }

        /// <summary>
        /// Les images de Claude Design par-dessus le rendu : le bandeau « En développement » (0 → 12 s, dans la bande noire),
        /// la planche des coulisses (plein écran puis fondu vers le jeu), le carton de fin (titre, puis les liens 1 s après).
        /// </summary>
        static void ApplyOverlays(Texture2D frame, float time, Seg seg, float segTime)
        {
            if (seg == null) return;
            var layers = new List<(Overlay img, float alpha)>();
            if (time < 12f)
            {
                float a = Mathf.Clamp01(time / 0.3f) * Mathf.Clamp01((12f - time) / 0.15f);
                var banner = LoadOverlay(Pack + "Bandeau_EN_DEVELOPPEMENT.png");
                if (banner != null && a > 0f) layers.Add((banner, a));
            }
            if (seg.board != null)
            {
                float a = segTime < seg.boardHold ? 1f : 1f - Mathf.Clamp01((segTime - seg.boardHold) / Mathf.Max(0.01f, seg.boardFade));
                var board = LoadOverlay(seg.board);
                if (board != null && a > 0f) layers.Insert(0, (board, a));
            }
            if (seg.kind == Kind.EndCard)
            {
                var title = LoadOverlay(Pack + "Carton_Fin_1_titre.png");
                var links = LoadOverlay(Pack + "Carton_Fin_2_liens.png");
                float ta = Mathf.Clamp01(segTime / 0.5f), la = Mathf.Clamp01((segTime - 1f) / 0.4f);
                if (title != null && ta > 0f) layers.Add((title, ta));
                if (links != null && la > 0f) layers.Add((links, la));
            }
            if (layers.Count == 0) return;
            var dst = frame.GetPixels32();
            foreach (var (img, alpha) in layers)
            {
                if (img.x1 < 0) continue;
                for (int y = img.y0; y <= img.y1; y++)
                    for (int x = img.x0; x <= img.x1; x++)
                    {
                        int i = y * Width + x;
                        var s = img.px[i];
                        float k = s.a / 255f * alpha;
                        if (k <= 0f) continue;
                        var d = dst[i];
                        dst[i] = new Color32((byte)(d.r + (s.r - d.r) * k), (byte)(d.g + (s.g - d.g) * k), (byte)(d.b + (s.b - d.b) * k), 255);
                    }
            }
            frame.SetPixels32(dst);
            frame.Apply(false);
        }

        /// <summary>Le look d'une image : fondu (0 = noir), exposition, profondeur de champ, grain, vignette.</summary>
        static void SetLook(float fade, float exposure = 0f, float focus = 10f, float aperture = 4f, float focal = 45f, float grain = 0.4f,
            float vignette = 0.42f, float aberration = 0.15f, float bloom = 0.6f, float contrast = 18f, float saturation = -12f)
        {
            fade = Mathf.Max(0f, fade);
            _color.colorFilter.Override(new Color(fade, fade, fade));
            _color.postExposure.Override(exposure);
            _color.contrast.Override(contrast);
            _color.saturation.Override(saturation);
            _dof.focusDistance.Override(focus);
            _dof.aperture.Override(aperture);
            _dof.active = aperture < 20f; // pas de flou sur les textes (ils n'écrivent pas la profondeur)
            _dof.focalLength.Override(focal);
            _grain.intensity.Override(grain);
            _vignette.intensity.Override(vignette);
            _aberration.intensity.Override(aberration);
            _bloom.intensity.Override(bloom);
            _bloom.threshold.Override(0.85f);
        }

        static Camera MakeCamera(out GameObject go, out Light torch, out Light fill)
        {
            go = new GameObject("Caméra du trailer cinéma");
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 160f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.rect = new Rect(0f, (1f - Letterbox) / 2f, 1f, Letterbox);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality = AntialiasingQuality.High;

            // La vraie lampe du joueur (son faisceau), et une lueur douce pour que le décor se lise.
            torch = null;
            var player = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "Joueur.prefab");
            var source = player != null ? player.GetComponentInChildren<Light>(true) : null;
            if (source != null)
            {
                var t = Object.Instantiate(source.gameObject, go.transform, false);
                foreach (var mb in t.GetComponents<MonoBehaviour>()) Object.DestroyImmediate(mb);
                foreach (Transform child in t.transform) Object.DestroyImmediate(child.gameObject);
                t.transform.localPosition = new Vector3(0.22f, -0.22f, 0.15f);
                t.transform.localRotation = Quaternion.identity;
                torch = t.GetComponent<Light>();
            }
            if (torch == null)
            {
                torch = new GameObject("Lampe").AddComponent<Light>();
                torch.transform.SetParent(go.transform, false);
                torch.type = LightType.Spot; torch.spotAngle = 50f; torch.range = 25f; torch.intensity = 6f;
            }
            torch.shadows = LightShadows.Soft;
            fill = new GameObject("Lueur").AddComponent<Light>();
            fill.transform.SetParent(go.transform, false);
            fill.type = LightType.Point; fill.range = 7f; fill.intensity = 1.2f;
            fill.color = new Color(1f, 0.88f, 0.75f); fill.shadows = LightShadows.None;
            return cam;
        }

        // ------------------------------------------------------------------
        // Plans du jeu
        // ------------------------------------------------------------------

        static void RenderGame(Seg seg, Camera cam, GameObject camGo, Light torch, Light fill, List<Object> scene,
            System.Action render, System.Action<string> push, System.Random rng)
        {
            if (seg.monsters != null)
                foreach (var (prefab, position, facing) in seg.monsters)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
                    if (asset == null) continue;
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                    go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facing, 0f));
                    if (prefab == "Garde") foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.enabled = true; l.intensity *= 1.5f; } // sa lanterne
                    scene.Add(go);
                }
            seg.onSetup?.Invoke(scene);
            TextMesh caption = null;
            if (!string.IsNullOrEmpty(seg.caption))
            {
                caption = Text(camGo.transform, seg.caption, new Vector3(0f, -0.55f, 3f), 0.19f, Paper, false);
                scene.Add(caption.gameObject);
            }
            cam.fieldOfView = seg.fov;
            int frames = seg.Frames;
            float flick = 1f;
            float fadeFrames = seg.flash || seg.hardCut ? 0f : Fps * 0.3f;
            for (int f = 0; f < frames; f++)
            {
                float t = frames > 1 ? f / (float)(frames - 1) : 0f;
                float e = Mathf.SmoothStep(0f, 1f, t);
                var pos = Vector3.Lerp(seg.from, seg.to, e);
                var look = Vector3.Lerp(seg.lookFrom, seg.lookTo, e);
                // Caméra à l'épaule, très douce.
                float time = f / (float)Fps;
                var shake = new Vector3(Mathf.PerlinNoise(time * 0.6f, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, time * 0.6f) - 0.5f, 0f) * 0.035f;
                camGo.transform.SetPositionAndRotation(pos + shake, Quaternion.LookRotation(look - pos));

                // La lampe : allumée, éteinte, ou qui s'allume en clignotant.
                bool lit = seg.torch && (seg.torchOnAt < 0f || t >= seg.torchOnAt);
                float torchLevel = 1f;
                if (seg.torchOnAt >= 0f && t >= seg.torchOnAt)
                {
                    float since = (t - seg.torchOnAt) * seg.seconds;
                    if (since < 0.05f || (since > 0.09f && since < 0.13f)) torchLevel = 0f; // clic... clic-clic
                }
                torch.enabled = lit && torchLevel > 0f;
                fill.enabled = seg.torch && lit;

                float fade = fadeFrames > 0f ? Mathf.Clamp01(Mathf.Min(f, frames - 1 - f) / fadeFrames) : 1f;
                float exposure = seg.exposure;
                if (seg.flash) exposure += f == 0 ? 3f : f == 1 ? 1.4f : 0f;
                if (seg.flicker)
                {
                    if (f % 5 == 0) flick = rng.NextDouble() < 0.16 ? 0.12f + (float)rng.NextDouble() * 0.35f : 1f;
                    fade *= flick;
                }
                // Avant que la lampe s'allume : presque noir, on devine juste le couloir.
                if (seg.torchOnAt >= 0f && !torch.enabled) exposure -= 1.6f;
                seg.onFrame?.Invoke(t, time);
                if (caption != null)
                {
                    var cc = Paper;
                    cc.a = Mathf.Clamp01((time - seg.captionAt) / 0.5f) * Mathf.Clamp01((seg.seconds - 0.2f - time) / 0.4f);
                    SetColor(caption, cc);
                }
                float focus = Mathf.Clamp(Vector3.Distance(pos, look), 1.5f, 30f);
                SetLook(fade, exposure, focus, seg.flash ? 2.8f : 3.5f, 42f, 0.42f, 0.42f, seg.flash ? 0.45f : 0.16f);
                if (seg.redAt >= 0f && time >= seg.redAt)
                {
                    float red = Mathf.Exp(-(time - seg.redAt) * 6f);
                    _color.colorFilter.Override(Color.Lerp(new Color(fade, fade, fade), new Color(1.6f, 0.12f, 0.08f) * Mathf.Max(fade, 0.6f), red));
                }

                render();
                if (f == 0) render(); // prépare ombres, historique et post-traitement
                push(f == frames / 2 ? seg.name : null);
            }
        }

        // ------------------------------------------------------------------
        // Intro : le camion de déménagement arrive de nuit devant l'hôtel
        // ------------------------------------------------------------------

        static void RenderIntro(Seg seg, Camera cam, GameObject camGo, Light torch, Light fill, List<Object> scene,
            System.Action render, System.Action<string> push)
        {
            var truckGo = GameObject.Find("Camion de déménagement");
            var truck = truckGo != null ? truckGo.GetComponent<World.MovingTruck>() : null;
            Vector3 restPos = truckGo != null ? truckGo.transform.position : Vector3.zero;
            Quaternion restRot = truckGo != null ? truckGo.transform.rotation : Quaternion.identity;
            Quaternion doorL = Quaternion.identity, doorR = Quaternion.identity;
            if (truck != null)
            {
                if (truck.doorLeft != null) { doorL = truck.doorLeft.localRotation; truck.doorLeft.localRotation = Quaternion.identity; }
                if (truck.doorRight != null) { doorR = truck.doorRight.localRotation; truck.doorRight.localRotation = Quaternion.identity; }
            }

            // Phares du camion (deux projecteurs blancs chauds, cabine vers -z en local).
            var beams = new List<Light>();
            if (truckGo != null)
                foreach (var x in new[] { -0.85f, 0.85f })
                {
                    var l = new GameObject("Phare du trailer").AddComponent<Light>();
                    l.transform.SetParent(truckGo.transform, false);
                    l.transform.localPosition = new Vector3(x, 0.95f, -5.8f);
                    l.transform.localRotation = Quaternion.Euler(8f, 180f, 0f);
                    l.type = LightType.Spot; l.spotAngle = 55f; l.range = 30f; l.intensity = 9f; l.color = new Color(1f, 0.92f, 0.75f);
                    l.shadows = LightShadows.Soft;
                    beams.Add(l);
                    scene.Add(l.gameObject);
                }

            // Les phrases de l'histoire (début, fin en secondes ; taille ; couleur).
            var lines = seg.introLines ?? new (string text, float start, float end, float size, Color color)[]
            {
                ("On vous paie pour tout ce que vous ramenez.", 1.0f, 4.5f, 0.15f, Paper),
                ("L'hôtel est abandonné depuis des années.", 4.8f, 8.1f, 0.15f, Paper),
                ("Une seule règle :", 8.4f, 12.6f, 0.13f, Paper),
                ("ne faites pas de bruit.", 9.7f, 12.6f, 0.24f, Blood),
            };
            var texts = new List<(TextMesh mesh, Transform t, float start, float end, Color color, Vector3 basePos)>();
            for (int i = 0; i < lines.Length; i++)
            {
                var l = lines[i];
                float y = (i == 2 ? 0.2f : i == 3 ? -0.12f : 0f) - 0.55f; // en bas de l'image, sous le camion
                var mesh = Text(camGo.transform, l.text, new Vector3(0f, y, 3f), l.size, l.color, i == 3);
                scene.Add(mesh.gameObject);
                texts.Add((mesh, mesh.transform, l.start, l.end, l.color, mesh.transform.localPosition));
            }

            seg.onSetup?.Invoke(scene);
            cam.fieldOfView = 42f;
            torch.enabled = false;
            fill.enabled = false;
            float DriveTime = seg.driveTime;
            const float Lane = -33.2f, StopX = 3.5f;
            int frames = seg.Frames;
            for (int f = 0; f < frames; f++)
            {
                float time = f / (float)Fps;
                float t = f / (float)(frames - 1);

                // Le camion descend la rue et freine devant le portail (ralentit en douceur, petit plongeon du nez).
                float s = Mathf.Clamp01(time / DriveTime);
                float x = StopX + 44f * (1f - s) * (1f - s);
                float since = time - DriveTime;
                float dip = since > 0f ? Mathf.Sin(since * 9f) * Mathf.Exp(-since * 3.5f) * 2.2f : (s > 0.75f ? (s - 0.75f) * 4f : 0f);
                float bump = Mathf.Sin(time * 11f) * 0.012f * (1f - s);
                if (truckGo != null)
                    truckGo.transform.SetPositionAndRotation(new Vector3(x, bump, Lane), Quaternion.Euler(-dip, 90f, 0f));

                // Caméra au ras du trottoir d'en face : suit le camion, puis monte vers l'enseigne de l'hôtel.
                var pos = Vector3.Lerp(new Vector3(-9f, 0.9f, -38.6f), new Vector3(-5.5f, 1.6f, -38.9f), Mathf.SmoothStep(0f, 1f, t));
                var onTruck = new Vector3(x, 1.7f, Lane);
                var onHotel = new Vector3(1f, 5.5f, -12f);
                var look = Vector3.Lerp(onTruck, onHotel, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DriveTime + 0.6f, DriveTime + 4f, time)));
                var shake = new Vector3(Mathf.PerlinNoise(time * 0.6f, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, time * 0.6f) - 0.5f, 0f) * 0.03f;
                camGo.transform.SetPositionAndRotation(pos + shake, Quaternion.LookRotation(look - pos));

                foreach (var b in beams) b.intensity = 9f * (since > 1.5f ? Mathf.Clamp01(1f - (since - 1.5f) * 2f) * 0.6f + 0.4f : 1f);
                foreach (var tx in texts)
                {
                    float a = Mathf.Clamp01((time - tx.start) / 0.7f) * Mathf.Clamp01((tx.end - time) / 0.5f);
                    var c = tx.color; c.a = a;
                    SetColor(tx.mesh, c);
                    tx.t.localPosition = tx.basePos + new Vector3(0f, (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - tx.start) / 1.2f))) * -0.03f, 0f);
                }
                seg.onFrame?.Invoke(t, time);
                float fade = Mathf.Clamp01(time / 1.2f) * Mathf.Clamp01((seg.seconds - 0.15f - time) / 0.25f);
                SetLook(fade, 1.1f, Mathf.Clamp(Vector3.Distance(pos, look), 2f, 30f), 4f, 40f, 0.42f, 0.42f, 0.18f);
                render();
                if (f == 0) render();
                push(f == Mathf.RoundToInt(10.5f * Fps) ? "intro" : f == Mathf.RoundToInt(2.5f * Fps) ? "intro_debut" : f == Mathf.RoundToInt(7f * Fps) ? "intro_camion" : null);
            }

            if (truckGo != null) truckGo.transform.SetPositionAndRotation(restPos, restRot);
            if (truck != null)
            {
                if (truck.doorLeft != null) truck.doorLeft.localRotation = doorL;
                if (truck.doorRight != null) truck.doorRight.localRotation = doorR;
            }
        }

        // ------------------------------------------------------------------
        // Cartons et titre
        // ------------------------------------------------------------------

        static void RenderCard(Seg seg, Camera cam, GameObject camGo, Light torch, Light fill, List<Object> scene,
            System.Action render, System.Action<string> push)
        {
            var origin = new Vector3(0f, -3000f, 0f);
            var mesh = Text(null, seg.text, origin + new Vector3(0f, 0f, 4f), 0.42f, seg.color, true);
            scene.Add(mesh.gameObject);
            torch.enabled = fill.enabled = false;
            cam.fieldOfView = 40f;
            int frames = seg.Frames;
            for (int f = 0; f < frames; f++)
            {
                float time = f / (float)Fps;
                float t = f / (float)(frames - 1);
                camGo.transform.SetPositionAndRotation(origin + new Vector3(0f, 0f, t * 0.35f), Quaternion.identity);
                float a = Mathf.Clamp01(time / 0.12f) * Mathf.Clamp01((seg.seconds - time) / 0.35f);
                var c = seg.color; c.a = a;
                SetColor(mesh, c);
                SetLook(1f, 0.5f, 4f, 32f, 30f, 0.45f, 0.5f, 0.35f, 0.4f, 10f, 0f);
                render();
                push(f == frames / 2 ? seg.name : null);
            }
        }

        static void RenderTitle(Seg seg, Camera cam, GameObject camGo, Light torch, Light fill, List<Object> scene,
            System.Action render, System.Action<string> push)
        {
            var origin = new Vector3(0f, -4000f, 0f);
            var root = new GameObject("Titre du trailer cinéma");
            scene.Add(root);
            root.transform.position = origin;
            var logo = seg.titleColor ?? Gold;
            var title = Text(root.transform, "HÔTEL DE NUIT", new Vector3(0f, 0.32f, 6f), 0.95f, logo, true);
            var glow = Text(root.transform, "HÔTEL DE NUIT", new Vector3(0f, 0.32f, 6.02f), 0.97f, logo, true, false); // halo doux derrière
            var tagline = Text(root.transform, seg.titleTagline ?? "Fouillez.   Ne faites pas de bruit.   Revenez vivants.", new Vector3(0f, -0.47f, 6f), 0.24f, Paper, false);
            var info = Text(root.transform, seg.titleInfo ?? "Jeu d'horreur coopératif  ·  1 à 4 joueurs  ·  En développement", new Vector3(0f, -0.95f, 6f), 0.18f, InfoColor, false);
            foreach (var m in new[] { title, glow, tagline, info }) scene.Add(m.gameObject);
            var dust = Dust(root.transform, new Vector3(0f, 0f, 5f), new Vector3(10f, 5f, 4f), 40f);
            if (dust != null) scene.Add(dust.gameObject);
            var warm = new GameObject("Lueur du titre").AddComponent<Light>();
            warm.transform.SetParent(root.transform, false);
            warm.transform.localPosition = new Vector3(0f, 1.5f, 3f);
            warm.type = LightType.Point; warm.range = 8f; warm.intensity = 2f; warm.color = Gold;
            scene.Add(warm.gameObject);

            torch.enabled = fill.enabled = false;
            cam.fieldOfView = 40f;
            // L'ampoule qui s'allume : allumée / éteinte par à-coups pendant la première seconde.
            var bulb = new[] { (0.00f, 0f), (0.10f, 0.9f), (0.16f, 0f), (0.34f, 1f), (0.40f, 0.2f), (0.46f, 0f), (0.62f, 1f), (0.70f, 0.55f), (0.78f, 1f) };
            int frames = seg.Frames;
            for (int f = 0; f < frames; f++)
            {
                float time = f / (float)Fps;
                float t = f / (float)(frames - 1);
                camGo.transform.SetPositionAndRotation(origin + new Vector3(0f, 0f, t * 0.6f), Quaternion.identity);
                float level = 1f;
                foreach (var (at, v) in bulb) if (time >= at) level = v;
                if (time > 1f) level = 0.92f + 0.08f * Mathf.PerlinNoise(time * 6f, 0.3f); // un très léger grésillement
                float end = Mathf.Clamp01((seg.seconds - time) / 0.8f);
                Color Alpha(Color c, float a) { c.a = a; return c; }
                SetColor(title, Alpha(logo * new Color(level, level, level, 1f), end));
                glow.color = Alpha(logo, 0.18f * level * end);
                SetColor(tagline, Alpha(Paper, Mathf.Clamp01((time - 0.8f) / 0.6f) * end));
                SetColor(info, Alpha(InfoColor, Mathf.Clamp01((time - 1.3f) / 0.6f) * end));
                warm.intensity = 2f * level;
                if (dust != null) dust.Simulate(1f / Fps, true, false);
                SetLook(1f, 0.2f, 6f, 32f, 30f, 0.4f, 0.48f, 0.25f, 1.4f, 12f, 0f);
                render();
                if (f == 0) render();
                push(f == Mathf.RoundToInt(3f * Fps) ? "titre" : null);
            }
        }

        // ------------------------------------------------------------------
        // Photos du site (même look que le trailer)
        // ------------------------------------------------------------------

        /// <summary>Une photo fixe : la caméra, la lampe du joueur, des monstres, et des lampes visibles dans l'image.</summary>
        struct Still
        {
            public string name;
            public Vector3 from, look;
            public float exposure, fov;
            public bool torch;
            public (string prefab, Vector3 position, float facing)[] actors;
            public (Vector3 position, Color color, float intensity, float range, Vector3 aim)[] lamps; // aim non nul : projecteur (lampe torche)
            public System.Action<List<Object>> onSetup;
        }

        [MenuItem("Hotel de Nuit/Trailer/Photos du site (armoire, monstres, piano, lampe)")]
        static void SiteStillsMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            EditorUtility.RevealInFinder(CreateSiteStills());
        }

        [MenuItem("Hotel de Nuit/Trailer/Captures du press kit (1920 × 1080)")]
        static void PressStillsMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (EditorSceneManager.GetActiveScene().path != ScenePath) EditorSceneManager.OpenScene(ScenePath);
            EditorUtility.RevealInFinder(CreatePressStills());
        }

        /// <summary>
        /// Les images du site : sujet bien visible, une vraie source de lumière dans le cadre, ambiance d'horreur gardée.
        /// Sortie : Trailer/Site/AAAA-MM-JJ/*.jpg (1280 × 720).
        /// </summary>
        public static string CreateSiteStills() =>
            RenderStills(SiteShots(), Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Trailer", "Site", System.DateTime.Now.ToString("yyyy-MM-dd")), 1280, 720);

        /// <summary>Le press kit : 5 captures en 1080p (lampe, Cuisto, chevalier, Femme de Ménage, Pianiste). Sortie : Trailer/Press/AAAA-MM-JJ.</summary>
        public static string CreatePressStills()
        {
            string[] keep = { "lampe", "chef", "chevalier", "femme-de-menage", "piano" };
            var shots = SiteShots().Where(s => keep.Contains(s.name)).ToArray();
            return RenderStills(shots, Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Trailer", "Press", System.DateTime.Now.ToString("yyyy-MM-dd")), 1920, 1080);
        }

        static Still[] SiteShots()
        {
            return new[]
            {
                // L'armoire du bureau, éclairée par une lanterne posée au sol (on devine qu'on peut s'y cacher).
                new Still { name = "armoire", from = new(-16.4f, 1.65f, 1.7f), look = new(-19.3f, 1.3f, -0.2f), exposure = 1.3f, fov = 52f, torch = true,
                    lamps = new[] { (new Vector3(-18.8f, 0.12f, -1.0f), new Color(1f, 0.62f, 0.3f), 2.4f, 4.5f, Vector3.zero) } },
                // La Femme de Ménage, masque tourné vers nous, derrière son chariot ; le plafonnier de la chambre dans le cadre.
                new Still { name = "femme-de-menage", from = new(13.9f, 1.6f, 311.0f), look = new(13f, 1.55f, 314.2f), exposure = 1.7f, fov = 50f, torch = true,
                    actors = new[] { ("FemmeDeMenage", new Vector3(13f, 0f, 314.2f), 180f) },
                    onSetup = scene => { foreach (var o in scene) if (o is GameObject g && g.GetComponent<Monsters.MaidRig>() is { } r) r.Preview(Monsters.MaidState.Poursuite, 0.15f, 1, 0f); } },
                // La Pianiste de dos, au piano, entre les deux chandeliers allumés.
                new Still { name = "piano", from = new(-2.4f, 1.5f, 45.4f), look = new(0f, 1.2f, 50.2f), exposure = 1.5f, fov = 48f, torch = false,
                    actors = new[] { ("PianisteMysterieuse", new Vector3(0f, 0f, 48.9f), 0f) } },
                // Un récupérateur avance dans le hall, sa lampe torche allumée vers nous.
                new Still { name = "lampe", from = new(-4.3f, 1.5f, -0.2f), look = new(-7f, 1.3f, 0.5f), exposure = 1.4f, fov = 50f, torch = false,
                    lamps = new[] { (new Vector3(-6.58f, 1.1f, 0.2f), new Color(1f, 0.95f, 0.85f), 40f, 14f, new Vector3(1f, -0.9f, -0.12f)) },
                    actors = new[] { ("Joueur", new Vector3(-6.9f, 0f, 0.5f), 100f) } },
                // Le Cuisto, couperet levé, qui charge entre les fourneaux.
                new Still { name = "chef", from = new(0.75f, 1.6f, 165.3f), look = new(0f, 1.4f, 169.5f), exposure = 1.5f, fov = 48f, torch = true,
                    actors = new[] { ("Chef", new Vector3(0f, 0f, 169.5f), 185f) } },
                // Un chevalier de pierre fissuré au bout du couloir, tête tournée vers nous.
                new Still { name = "chevalier", from = new(0.55f, 1.65f, 306.1f), look = new(0f, 1.6f, 310f), exposure = 1.5f, fov = 46f, torch = true,
                    actors = new[] { ("Chevalier", new Vector3(0f, 0f, 310f), 180f) },
                    onSetup = scene => { foreach (var o in scene) if (o is GameObject g && g.GetComponent<Monsters.KnightStatueRig>() is { } r) r.Preview(Monsters.KnightStatueRig.PreviewMode.ChasseVoit); } },
            };
        }

        static string RenderStills(Still[] shots, string folder, int w, int h)
        {
            Directory.CreateDirectory(folder);
            var temporary = new List<Object>();
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var frame = new Texture2D(w, h, TextureFormat.RGB24, false);

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            temporary.Add(profile);
            _color = profile.Add<ColorAdjustments>(true);
            _dof = profile.Add<DepthOfField>(true);
            _dof.mode.Override(DepthOfFieldMode.Bokeh);
            _grain = profile.Add<FilmGrain>(true);
            _grain.type.Override(FilmGrainLookup.Medium3);
            _vignette = profile.Add<Vignette>(true);
            _vignette.smoothness.Override(0.45f);
            _aberration = profile.Add<ChromaticAberration>(true);
            _bloom = profile.Add<Bloom>(true);
            var split = profile.Add<SplitToning>(true);
            split.shadows.Override(new Color(0.32f, 0.42f, 0.55f));
            split.highlights.Override(new Color(1f, 0.82f, 0.6f));
            split.balance.Override(-15f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
            var volumeGo = new GameObject("Volume des photos du site");
            temporary.Add(volumeGo);
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1000f;
            volume.sharedProfile = profile;

            var bulbMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(3f, 2.4f, 1.5f) }; // HDR : le bloom fait briller l'ampoule
            temporary.Add(bulbMat);
            try
            {
                var cam = MakeCamera(out var camGo, out var torch, out var fill);
                temporary.Add(camGo);
                cam.rect = new Rect(0f, 0f, 1f, 1f); // pas de bandes noires sur le site
                cam.targetTexture = rt;
                foreach (var shot in shots)
                {
                    var scene = new List<Object>();
                    try
                    {
                        if (shot.actors != null)
                            foreach (var (prefab, position, facing) in shot.actors)
                            {
                                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
                                if (asset == null) { Debug.LogWarning("[Hotel de Nuit] Photo du site : prefab introuvable " + prefab); continue; }
                                var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                                go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, facing, 0f));
                                foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.gameObject.SetActive(true); l.enabled = true; } // lampe du joueur
                                scene.Add(go);
                            }
                        if (shot.lamps != null)
                            foreach (var (position, color, intensity, range, aim) in shot.lamps)
                            {
                                var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                                bulb.name = "Lanterne (photo)";
                                bulb.transform.position = position;
                                bulb.transform.localScale = Vector3.one * (aim == Vector3.zero ? 0.1f : 0.06f);
                                bulb.GetComponent<MeshRenderer>().sharedMaterial = bulbMat;
                                var l = new GameObject("Lumière (photo)").AddComponent<Light>();
                                l.transform.SetParent(bulb.transform, false);
                                l.type = aim == Vector3.zero ? LightType.Point : LightType.Spot; l.color = color; l.intensity = intensity; l.range = range; l.shadows = LightShadows.Soft;
                                if (aim != Vector3.zero) { l.transform.rotation = Quaternion.LookRotation(aim); l.transform.position = position + aim.normalized * 0.06f; l.spotAngle = 55f; l.innerSpotAngle = 25f; l.shadows = LightShadows.None; } // pas d'ombre : le corps du joueur ne bouche pas son propre faisceau
                                scene.Add(bulb);
                            }
                        shot.onSetup?.Invoke(scene);

                        cam.fieldOfView = shot.fov;
                        camGo.transform.SetPositionAndRotation(shot.from, Quaternion.LookRotation(shot.look - shot.from));
                        torch.enabled = fill.enabled = shot.torch;
                        SetLook(1f, shot.exposure, Mathf.Clamp(Vector3.Distance(shot.from, shot.look), 1.5f, 30f), 4.5f, 42f, 0.35f, 0.4f, 0.12f, 0.8f);
                        RenderTexture.active = rt;
                        GL.Clear(true, true, Color.black);
                        RenderTexture.active = null;
                        cam.Render();
                        cam.Render(); // ombres et post-traitement prêts
                        RenderTexture.active = rt;
                        frame.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                        frame.Apply(false);
                        RenderTexture.active = null;
                        File.WriteAllBytes(Path.Combine(folder, shot.name + ".jpg"), frame.EncodeToJPG(90));
                    }
                    finally
                    {
                        foreach (var o in scene) if (o != null) Object.DestroyImmediate(o);
                    }
                }
                cam.targetTexture = null;
            }
            finally
            {
                foreach (var o in temporary) if (o != null) Object.DestroyImmediate(o);
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(frame);
            }
            Debug.Log("[Hotel de Nuit] Photos (" + w + " × " + h + ") : " + folder);
            return folder;
        }

        // ------------------------------------------------------------------
        // Outils
        // ------------------------------------------------------------------

        static Font _font, _fontBold;

        /// <summary>Texte dans une belle police (Book Antiqua, sinon Georgia), hauteur de ligne « height » en mètres.</summary>
        static TextMesh Text(Transform parent, string text, Vector3 position, float height, Color color, bool bold, bool outline = true)
        {
            const int size = 160;
            if (_font == null) _font = Font.CreateDynamicFontFromOSFont(new[] { "Book Antiqua", "Georgia", "Constantia", "Times New Roman" }, size);
            var go = new GameObject("Texte " + text);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = _font;
            mesh.fontSize = size;
            mesh.characterSize = height / (size * 0.1f);
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            mesh.richText = false;
            mesh.text = text;
            mesh.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = _font.material;

            // Contour noir (8 copies décalées, juste derrière) : le texte se lit sur n'importe quelle image.
            if (outline)
            {
                float o = height * 0.045f;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    var copy = new GameObject("Contour");
                    copy.transform.SetParent(go.transform, false);
                    copy.transform.localPosition = new Vector3(Mathf.Cos(a) * o, Mathf.Sin(a) * o, 0.004f);
                    var m = copy.AddComponent<TextMesh>();
                    m.font = _font; m.fontSize = size; m.characterSize = mesh.characterSize;
                    m.anchor = mesh.anchor; m.alignment = mesh.alignment; m.fontStyle = mesh.fontStyle; m.richText = false;
                    m.text = text;
                    m.color = new Color(0f, 0f, 0f, color.a);
                    copy.GetComponent<MeshRenderer>().sharedMaterial = _font.material;
                }
            }
            return mesh;
        }

        /// <summary>Couleur d'un texte et de son contour noir (même transparence).</summary>
        static void SetColor(TextMesh mesh, Color color)
        {
            mesh.color = color;
            foreach (Transform child in mesh.transform)
                if (child.name == "Contour" && child.TryGetComponent<TextMesh>(out var m)) m.color = new Color(0f, 0f, 0f, color.a);
        }

        static ParticleSystem Dust(Transform parent, Vector3 center, Vector3 size, float rate)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/_HotelDeNuit/Materials/Poussiere.mat");
            if (mat == null) return null;
            var go = new GameObject("Poussière du trailer");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.startLifetime = 12f;
            main.startSpeed = 0.04f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.016f);
            main.maxParticles = 600;
            main.loop = true;
            main.useUnscaledTime = true;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.06f;
            noise.frequency = 0.3f;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = mat;
            ps.Simulate(10f, true, true); // déjà pleine de poussière au début
            return ps;
        }

        // ------------------------------------------------------------------
        // Bande-son
        // ------------------------------------------------------------------

        static float[] BuildAudio(int frames, Seg[] segs)
        {
            int length = frames * SampleRate / Fps;
            var mix = new float[length * 2];
            var starts = new float[segs.Length];
            float time = 0f;
            for (int i = 0; i < segs.Length; i++) { starts[i] = time; time += segs[i].Frames / (float)Fps; }
            float Start(string name) { for (int i = 0; i < segs.Length; i++) if (segs[i].name == name) return starts[i]; return 0f; }
            const string Sons = "Assets/_HotelDeNuit/Resources/Sons/";
            var rng = new System.Random(7);

            // La musique de Claude Design : toutes les coupes de l'image tombent sur ses temps forts.
            TrailerAudio.LayerFile(mix, Pack + "Musique_Lancement.wav", 0f, 0f, 30f, 1f, 0f, 0f);
            // Le camion : grondement sourd sous le drone.
            TrailerAudio.Layer(mix, "Ambient/Amb_Deep_space_2", 0f, 0f, 2.1f, 0.25f, 0.4f, 0.3f);
            // L'équipe entre : les pas des quatre récupérateurs sur le vieux plancher.
            float team = Start("equipe");
            for (int k = 0; k < 14; k++)
                TrailerAudio.LayerFile(mix, Sons + $"Pas_Course_{1 + rng.Next(8)}.wav", 0f, team + 0.05f + k * 0.14f + (float)rng.NextDouble() * 0.05f, 0.5f, 0.16f + (float)rng.NextDouble() * 0.08f, 0.002f, 0.05f);
            // Coulisses : un déclic d'appareil à chaque planche.
            foreach (var n in new[] { "coulisses_cuisto", "coulisses_chevalier", "coulisses_garde" }) Click(mix, Start(n), 0.25f);
            // Le jeu : la porte de l'armoire, les clés du garde, la nuque du résident.
            TrailerAudio.LayerFile(mix, Sons + "Porte.wav", 0f, Start("fouille") + 0.1f, 0.5f, 0.45f, 0.002f, 0.1f);
            float hide = Start("cachette_garde");
            for (int k = 0; k < 3; k++) TrailerAudio.LayerFile(mix, Sons + $"Trousseau_{1 + k}.wav", 0f, hide + 0.05f + k * 0.32f, 0.5f, 0.45f, 0.002f, 0.05f);
            TrailerAudio.LayerFile(mix, Sons + "Craquement_Nuque_1.wav", 0f, Start("resident_regard") + 0.55f, 0.69f, 0.75f, 0.002f, 0.05f);
            // Montage : un battement grave sous chaque coupe.
            foreach (var s in segs) if (s.name.StartsWith("m_")) TrailerAudio.Thump(mix, Start(s.name), 0.25f);

            // Volume : environ -14 LUFS au total (mesuré en RMS sur les passages non silencieux), crête à -1 dBFS.
            float scareAt = Start("jump_scare");
            double sum = 0; int count = 0;
            for (int i = 0; i < mix.Length; i++) { double v = mix[i]; if (System.Math.Abs(v) > 0.001) { sum += v * v; count++; } }
            float rms = (float)System.Math.Sqrt(sum / System.Math.Max(1, count));
            float braamPre = 0.001f;
            for (int i = (int)(scareAt * SampleRate) * 2; i < Mathf.Min(mix.Length, (int)((scareAt + 0.5f) * SampleRate) * 2); i++) braamPre = Mathf.Max(braamPre, Mathf.Abs(mix[i]));
            // RMS -14 dBFS, mais le BRAAM reste sous -6 dB : le cri doit passer 5 dB au-dessus sans saturer.
            float gain = Mathf.Min(0.2f / Mathf.Max(0.0001f, rms), 0.5f / braamPre);
            for (int i = 0; i < mix.Length; i++) mix[i] *= gain;
            // Le cri : posé sur le BRAAM, nettement plus fort (environ +5 dB au-dessus de sa crête).
            float braam = 0.001f;
            for (int i = (int)(scareAt * SampleRate) * 2; i < Mathf.Min(mix.Length, (int)((scareAt + 0.5f) * SampleRate) * 2); i++) braam = Mathf.Max(braam, Mathf.Abs(mix[i]));
            var scream = new float[mix.Length];
            TrailerAudio.LayerFile(scream, Sons + "Cri_Resident_1.wav", 0f, scareAt, 2.5f, 1f, 0.003f, 0.6f);
            float screamPeak = 0.001f;
            foreach (var v in scream) screamPeak = Mathf.Max(screamPeak, Mathf.Abs(v));
            float screamGain = Mathf.Min(braam * 1.78f, 0.89f) / screamPeak;
            for (int i = 0; i < mix.Length; i++) mix[i] += scream[i] * screamGain;
            // Limiteur doux : rien au-dessus de -1 dBFS.
            for (int i = 0; i < mix.Length; i++)
            {
                float a = Mathf.Abs(mix[i]);
                if (a > 0.7f) mix[i] = Mathf.Sign(mix[i]) * (0.7f + 0.19f * (float)System.Math.Tanh((a - 0.7f) / 0.19f));
            }
            // La coupure nette de 12 à 12,5 s : silence numérique, comme dans la musique.
            float cut = Start("silence");
            for (int i = (int)(cut * SampleRate) * 2; i < Mathf.Min(mix.Length, (int)(scareAt * SampleRate) * 2); i++) mix[i] = 0f;
            Debug.Log($"[Hotel de Nuit] Vidéo de lancement : RMS {20f * Mathf.Log10(rms * gain):0.0} dBFS, crête du BRAAM {20f * Mathf.Log10(braam):0.0} dB, cri {20f * Mathf.Log10(Mathf.Min(braam * 1.78f, 0.89f)):0.0} dB");
            return mix;
        }

        /// <summary>Le clic d'un interrupteur de lampe torche : un claquement bref et sec.</summary>
        static void Click(float[] mix, float at, float amp)
        {
            int start = Mathf.Max(0, (int)(at * SampleRate));
            var rng = new System.Random(5);
            float prev = 0f;
            for (int k = 0; k < SampleRate / 40; k++)
            {
                int i = start + k;
                if (i * 2 + 1 >= mix.Length) break;
                float t = k / (float)SampleRate;
                float noise = (float)rng.NextDouble() * 2f - 1f;
                float hp = noise - prev; // passe-haut : un clic sec, pas un souffle
                prev = noise;
                float v = (hp * 0.6f + Mathf.Sin(2f * Mathf.PI * 2400f * t) * 0.4f) * Mathf.Exp(-t * 400f) * amp;
                mix[i * 2] += v;
                mix[i * 2 + 1] += v * 0.9f;
            }
        }
    }
}
