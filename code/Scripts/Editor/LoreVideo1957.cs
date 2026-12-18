using System.Collections.Generic;
using System.IO;
using HotelDeNuit.Monsters;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.EditorTools
{
    public static partial class Level1Builder
    {
        /// <summary>
        /// Menu « Hotel de Nuit > Vidéo de lore > 13 novembre 1957 » : le film d'archive (≈ 2 min, 25 i/s, format
        /// 1,37:1 dans une image 1080p) qui raconte comment l'hôtel est devenu hanté. Décors faits à la volée loin de
        /// la scène (façade, hall, bureau de Valcourt, théâtre), puis détruits. Look « vieille pellicule » fait sur
        /// l'image elle-même : sépia, scintillement, rayures, poussières, tremblement du cadre, brûlure finale.
        /// Son mono « optique » : piano de fête, foule, applaudissements, larsen, cri, feu.
        /// Sortie : Trailer/Lore1957/ (dossier ignoré par git). Aperçu : 3 images par plan dans Trailer/Lore1957/Apercu_date.
        /// </summary>
        public static class LoreVideo1957
        {
            const int Width = 1920, Height = 1080, Fps = 25, SampleRate = 44100, Spf = SampleRate / Fps;
            const int ImgW = 1480, ImgH = 1080, OffX = (Width - ImgW) / 2;

            static readonly Vector3 ExtO = new(6000f, 0f, 0f), HallO = new(6100f, 0f, 0f), OfficeO = new(6200f, 0f, 0f),
                TheatreO = new(6300f, 0f, 0f), TextO = new(6400f, -50f, 0f);

            [MenuItem("Hotel de Nuit/Vidéo de lore/13 novembre 1957 (aperçu : 3 images par plan)")]
            static void PreviewMenu() => EditorUtility.RevealInFinder(Create(true));

            [MenuItem("Hotel de Nuit/Vidéo de lore/13 novembre 1957 (film complet)")]
            static void FilmMenu() => EditorUtility.RevealInFinder(Create(false));

            // ==================================================================
            // Plans
            // ==================================================================

            sealed class Shot
            {
                public string name;
                public float seconds, start, exposure;
                public Transform set;
                public Color ambient;
                public bool card;
                public System.Action<float, float, float> frame; // (t 0→1, temps du plan, temps du film)
                public int Frames => Mathf.RoundToInt(seconds * Fps);
            }

            struct Sub
            {
                public float from, to, height, y;
                public string text;
                public FontStyle style;
            }

            static readonly List<Shot> _shots = new();
            static readonly List<Sub> _subs = new();

            static float Start(string name)
            {
                foreach (var s in _shots) if (s.name == name) return s.start;
                return 0f;
            }

            static void Add(string name, float seconds, Transform set, float exposure, Color ambient, System.Action<float, float, float> frame, bool card = false)
            {
                float start = 0f;
                if (_shots.Count > 0) { var last = _shots[_shots.Count - 1]; start = last.start + last.Frames / (float)Fps; }
                _shots.Add(new Shot { name = name, seconds = seconds, start = start, set = set, exposure = exposure, ambient = ambient, frame = frame, card = card });
            }

            static void Subtitle(string shot, float from, float to, string text, FontStyle style = FontStyle.Normal, float height = 0.5f, float y = -4.0f)
            {
                float s = Start(shot);
                _subs.Add(new Sub { from = s + from, to = s + to, text = text, style = style, height = height, y = y });
            }

            // Moments clés (temps du film), calculés après le découpage.
            static float T6, T7, T8, T9, T10, T11, T12, T13, T14, TCri, T16, T17, T18, TReveal;

            static void DefineShots()
            {
                _shots.Clear();
                _subs.Clear();
                var night = new Color(0.06f, 0.065f, 0.085f);
                var warm = new Color(0.22f, 0.18f, 0.14f);
                var office = new Color(0.11f, 0.09f, 0.075f);
                var house = new Color(0.17f, 0.14f, 0.12f);

                // 1. L'hôtel vivant.
                Add("carton", 2.8f, null, 0f, Color.black, (t, s, T) => _fade = Mathf.Clamp01(s / 0.3f) * Mathf.Clamp01((2.8f - s) / 0.3f), card: true);
                Add("facade", 6f, _ext, 1.3f, night, (t, s, T) =>
                {
                    UpdateExterior(s);
                    var car = _car.localPosition + new Vector3(0f, 1f, 0f);
                    CamMove(_ext, new Vector3(-13f, 1.1f, -2.5f), new Vector3(0f, 4.2f, -8f), car, new Vector3(0f, 5f, 8f), t, 42f, 0.02f,
                        lookBlend: Mathf.SmoothStep(0f, 1f, (s - 1.2f) / 3.2f));
                });
                Add("hall", 4f, _hall, 0.9f, warm, (t, s, T) =>
                {
                    UpdateHall(T);
                    CamMove(_hall, new Vector3(0.5f, 2.3f, -5.4f), new Vector3(0f, 1.9f, -3f), new Vector3(-0.5f, 1.6f, 5f), new Vector3(0f, 1.6f, 5f), t, 48f, 0.012f);
                });
                Add("pianiste", 3.5f, _hall, 0.9f, warm, (t, s, T) =>
                {
                    UpdateHall(T);
                    CamMove(_hall, new Vector3(-7.2f, 1.6f, -1.5f), new Vector3(-7.7f, 1.45f, -1.1f), new Vector3(-9f, 1.1f, -0.1f), new Vector3(-9.1f, 1.15f, 0.2f), t, 36f, 0.01f);
                });
                Add("restaurant", 3.2f, _hall, 0.9f, warm, (t, s, T) =>
                {
                    UpdateHall(T);
                    CamMove(_hall, new Vector3(5.5f, 1.75f, -2.6f), new Vector3(7.4f, 1.7f, -2.4f), new Vector3(9.5f, 1f, 2f), new Vector3(10.4f, 1.3f, 6f), t, 42f, 0.012f);
                });
                // Plan rapproché : deux convives à table, pour l'échelle humaine.
                Add("convives", 2.6f, _hall, 0.9f, warm, (t, s, T) =>
                {
                    UpdateHall(T);
                    Vector3 a = _diners[0].home, b = _diners[1].home, mid = (a + b) / 2f;
                    var side = Vector3.Cross(Vector3.up, (b - a).normalized);
                    if (side.z > 0f) side = -side;
                    var from = mid + side * 2.1f + (b - a).normalized * 0.5f;
                    from.y = 1.35f;
                    var look = mid;
                    look.y = 0.98f;
                    CamMove(_hall, from, from - side * 0.35f, look, look, t, 40f, 0.01f);
                });

                // 2. Le bureau de Valcourt.
                Add("bureau", 4f, _office, 1.5f, office, (t, s, T) =>
                {
                    UpdateOffice(T);
                    CamMove(_office, new Vector3(2.4f, 1.65f, -1.9f), new Vector3(2.0f, 1.55f, -1.4f), new Vector3(-0.7f, 1.2f, 0f), new Vector3(-0.6f, 1.1f, 0.05f), t, 44f, 0.008f);
                });
                // Gros plan : le dossier « SECRET » sous sa main.
                Add("dossier", 3.5f, _office, 1.1f, office, (t, s, T) =>
                {
                    UpdateOffice(T);
                    CamMove(_office, new Vector3(-0.3f, 1.42f, 0.75f), new Vector3(-0.36f, 1.32f, 0.62f), new Vector3(-0.5f, 0.8f, 0.02f), new Vector3(-0.5f, 0.8f, 0.04f), t, 40f, 0.006f);
                    _aperture = 14f;
                });
                Add("boiserie", 7.6f, _office, 2.7f, office, (t, s, T) =>
                {
                    UpdateOffice(T);
                    // Cadré à la taille : lui dans le tiers droit, ses yeux sur la ligne du tiers supérieur.
                    CamMove(_office, new Vector3(-1.1f, 1.3f, -0.1f), new Vector3(-0.5f, 1.35f, 0.35f), new Vector3(0.75f, 1.25f, 2.6f), new Vector3(1.35f, 1.3f, 2.9f), t, 46f, 0.008f);
                });
                Add("mur", 5.6f, _office, 1.7f, office, (t, s, T) =>
                {
                    UpdateOffice(T);
                    CamMove(_office, new Vector3(2.45f, 1.55f, 1.75f), new Vector3(2.3f, 1.5f, 1.95f), new Vector3(1.5f, 1.25f, 3.1f), new Vector3(1.5f, 1.25f, 3.1f), t, 42f, 0.01f);
                });
                Add("sourire", 4f, _office, 1.3f, office, (t, s, T) =>
                {
                    UpdateOffice(T);
                    CamMove(_office, new Vector3(2.66f, 1.7f, 2.88f), new Vector3(2.5f, 1.71f, 2.84f), new Vector3(1.6f, 1.66f, 2.45f), new Vector3(1.6f, 1.68f, 2.45f), t, 36f, 0.006f);
                });

                // 3. L'inauguration du théâtre.
                Add("theatre", 5f, _theatre, 1.7f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(0f, 5.6f, -13.5f), new Vector3(0f, 5f, -11.2f), new Vector3(0f, 5f, 4f), new Vector3(0f, 4.8f, 4f), t, 46f, 0.01f);
                });
                Add("discours", 6.6f, _theatre, 1.4f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    // Le visage reste dans la moitié haute : le sous-titre passe dessous.
                    CamMove(_theatre, new Vector3(1.8f, 2.45f, -2.3f), new Vector3(1.2f, 2.5f, -1.1f), new Vector3(0f, 2.4f, 2.3f), new Vector3(0f, 2.5f, 2.3f), t, 34f, 0.008f);
                });
                // D'abord la source : lui, debout sur la passerelle, sa lampe à la place de la tête.
                Add("cintres", 4.2f, _theatre, 2.0f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(1.4f, 5.2f, -0.4f), new Vector3(1.0f, 5.6f, 0.3f), new Vector3(-1.5f, 9.2f, 7.6f), new Vector3(-1.5f, 9.4f, 7.6f), t, 25f, 0.008f);
                });
                Add("reverence", 3.6f, _theatre, 1.1f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(0.2f, 7.4f, 2.4f), new Vector3(-0.1f, 7.7f, 3.1f), new Vector3(-1.5f, 9.3f, 7.6f), new Vector3(-1.5f, 9.2f, 7.6f), t, 34f, 0.008f);
                });
                Add("regards", 4f, _theatre, 2.4f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    _hideCone = s < 2f;
                    if (s < 2f)
                        CamMove(_theatre, new Vector3(1.2f, 2.4f, -1.2f), new Vector3(1.0f, 2.3f, -1.5f), new Vector3(0f, 1.2f, -8f), new Vector3(0f, 1.4f, -8f), s / 2f, 40f, 0.008f);
                    else
                    {
                        _expo = 1.6f;
                        CamMove(_theatre, new Vector3(0.95f, 2.25f, 0.95f), new Vector3(0.85f, 2.2f, 1.05f), new Vector3(0f, 2.85f, 2.3f), new Vector3(0f, 2.95f, 2.3f), (s - 2f) / 2f, 30f, 0.006f);
                    }
                });

                // 4. La catastrophe.
                Add("cri", 3.6f, _theatre, 1.3f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    float k = Mathf.Clamp01((T - TCri) / 0.3f);
                    CamMove(_theatre, new Vector3(-3.2f, 2.3f, -6f), new Vector3(-3f, 2.2f, -5.6f), new Vector3(-1.5f, 9f, 7.6f), new Vector3(-1.5f, 9.6f, 7.6f), t, 42f, 0.01f + 0.06f * k);
                    if (T >= TCri) _expo += Mathf.Exp(-(T - TCri) * 7f) * 2.2f; // l'éclair blanc du visage
                });
                Add("chute", 5f, _theatre, 1.7f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(6f, 4f, -5f), new Vector3(5.2f, 4.2f, -4.3f), new Vector3(0f, 6f, 4.5f), new Vector3(0f, 5.5f, 4.5f), t, 48f, 0.05f);
                });
                Add("panique", 4f, _theatre, 1.9f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(9.3f, 1.8f, -11f), new Vector3(9.3f, 1.9f, -10f), new Vector3(0f, 3.5f, 3f), new Vector3(0f, 3.8f, 3f), t, 50f, 0.09f);
                });
                // Valcourt, seul debout au milieu du feu, regarde la salle se vider... et sourit.
                Add("directeur", 3.2f, _theatre, 1.5f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(0.9f, 2.45f, 0.55f), new Vector3(0.6f, 2.55f, 0.95f), new Vector3(0f, 2.85f, 2.3f), new Vector3(0f, 2.85f, 2.3f), t, 30f, 0.012f);
                });
                Add("jamais", 6f, _theatre, 0.85f, house, (t, s, T) =>
                {
                    UpdateTheatre(T);
                    CamMove(_theatre, new Vector3(-1.5f, 10.3f, 4.6f), new Vector3(-1.5f, 10.25f, 5.2f), new Vector3(-1.5f, 9.7f, 7.6f), new Vector3(-1.5f, 9.7f, 7.6f), t, 34f, 0.02f);
                    _burn = Mathf.Max(0f, (s - 3.7f) / 2.0f);
                });

                // 5. Le carton final.
                // L'hôtel, après l'incendie : éteint, des fenêtres qui rougeoient, la fumée. Le texte est dessus, pas sur du noir.
                Add("fin", 5.5f, _ext, 0.9f, night * 0.7f, (t, s, T) =>
                {
                    UpdateAfterFire(s, T);
                    CamMove(_ext, new Vector3(-3f, 3.4f, -13f), new Vector3(-2f, 3.6f, -12f), new Vector3(0f, 7.5f, 10f), new Vector3(0f, 7.8f, 10f), t, 50f, 0.01f);
                    _white = Mathf.Clamp01(1f - s / 0.6f);
                    _fade = Mathf.Clamp01((5.5f - s) / 0.6f);
                });

                T6 = Start("bureau"); T7 = Start("boiserie"); T8 = Start("mur"); T9 = Start("sourire");
                T10 = Start("theatre"); T11 = Start("discours"); T12 = Start("cintres"); T13 = Start("reverence"); T14 = Start("regards");
                TCri = Start("cri") + 0.45f; T16 = Start("chute"); T17 = Start("panique"); T18 = Start("jamais");
                TReveal = T12 + 0.6f;

                Subtitle("carton", 0.2f, 2.7f, "13 novembre 1957", FontStyle.Normal, 0.95f, 0.25f);
                Subtitle("carton", 0.5f, 2.7f, "Soirée d'inauguration du théâtre", FontStyle.Normal, 0.45f, -0.9f);
                Subtitle("discours", 0.3f, 2.7f, "« Mesdames et messieurs… bienvenue. »");
                Subtitle("discours", 2.9f, 6.5f, "« Ce soir, une représentation\nque vous n'oublierez jamais. »");
                Subtitle("cri", 0.7f, 3.5f, "« FUYEZ, SOMBRES FOUS ! »", FontStyle.Bold, 0.6f);
                Subtitle("jamais", 0.8f, 3.6f, "« Ne revenez jamais. »", FontStyle.Bold, 0.56f);
                Subtitle("fin", 0.7f, 5f, "Cette nuit-là, 11 clients\net 4 employés ont disparu.", FontStyle.Normal, 0.52f, -2.9f);
            }

            // ==================================================================
            // Rendu
            // ==================================================================

            static Camera _cam, _textCam;
            static GameObject _camGo;
            static RenderTexture _rt, _textRt;
            static Texture2D _read;
            static Color32[] _src, _dst;
            static float _expo, _focus = 8f, _fade = 1f, _white, _burn, _clock, _aperture = 4f;
            static int _slip;
            static bool _hideCone;
            static ColorAdjustments _color;
            static DepthOfField _dof;
            static FilmGrain _grain;
            static Bloom _bloom;
            static readonly List<Object> _temp = new();

            public static string Create(bool preview)
            {
                // En mode Play, les corps des personnages se montent mal (film du 14/12 : tous enfoncés dans le sol).
                if (Application.isPlaying) throw new System.InvalidOperationException("Film de 1957 : quitte d'abord le mode Play.");
                _temp.Clear();
                string root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Trailer", "Lore1957");
                string stamp = System.DateTime.Now.ToString("yyyy-MM-dd_HHmm");
                string stills = Path.Combine(root, "Apercu_" + stamp);
                Directory.CreateDirectory(preview ? stills : root);
                string video = Path.Combine(root, "HotelDeNuit_13novembre1957_" + stamp + ".mp4");

                // Réglages de la scène ouverte : rendus à la fin.
                var ambientMode = RenderSettings.ambientMode;
                var ambientLight = RenderSettings.ambientLight;
                bool fog = RenderSettings.fog;
                var reflectionMode = RenderSettings.defaultReflectionMode;
                var reflection = RenderSettings.customReflectionTexture;
                var reflectionIntensity = RenderSettings.reflectionIntensity;
                var directional = new List<Light>();
                foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                    if (l.enabled && l.type == LightType.Directional) { l.enabled = false; directional.Add(l); }

                int written = 0;
                try
                {
                    RenderSettings.ambientMode = AmbientMode.Flat;
                    RenderSettings.fog = false;
                    var cube = new Cubemap(16, TextureFormat.RGBA32, false);
                    var dark = new Color[16 * 16];
                    for (int i = 0; i < dark.Length; i++) dark[i] = new Color(0.05f, 0.04f, 0.03f);
                    foreach (CubemapFace f in System.Enum.GetValues(typeof(CubemapFace))) if (f != CubemapFace.Unknown) cube.SetPixels(dark, f);
                    cube.Apply();
                    _temp.Add(cube);
                    RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
                    RenderSettings.customReflectionTexture = cube;
                    RenderSettings.reflectionIntensity = 0.6f;

                    if (_eyeBlack == null) _eyeBlack = CouloirTestBuilder.GetMaterial("OeilNoir", new Color(0.01f, 0.01f, 0.01f), 0.95f);
                    BuildMaterials();
                    BuildExterior();
                    BuildHall();
                    BuildOffice();
                    BuildTheatre();
                    DefineShots();
                    InitFilm();
                    MakeCameras();
                    _texts.Clear();

                    _read = new Texture2D(ImgW, ImgH, TextureFormat.RGBA32, false);
                    var output = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                    _temp.Add(_read);
                    _temp.Add(output);
                    _src = new Color32[ImgW * ImgH];
                    _dst = new Color32[Width * Height];
                    for (int i = 0; i < _dst.Length; i++) _dst[i] = new Color32(0, 0, 0, 255);
                    _film = new System.Random(1957);
                    _scratches.Clear();

                    int total = 0;
                    foreach (var s in _shots) total += s.Frames;

                    if (preview)
                    {
                        int shotIndex = 0;
                        foreach (var shot in _shots)
                        {
                            shotIndex++;
                            foreach (float k in new[] { 0.12f, 0.5f, 0.9f })
                            {
                                int f = Mathf.RoundToInt(k * (shot.Frames - 1));
                                RenderFrame(shot, f, Mathf.RoundToInt(shot.start * Fps) + f, true);
                                output.SetPixels32(_dst);
                                output.Apply(false);
                                File.WriteAllBytes(Path.Combine(stills, $"{shotIndex:00}_{shot.name}_{Mathf.RoundToInt(k * 100):00}.png"), output.EncodeToPNG());
                                written++;
                            }
                        }
                        Debug.Log($"[Hotel de Nuit] Vidéo 1957 : {written} images d'aperçu dans {stills}");
                        return stills;
                    }

                    var audio = BuildAudio(total);
                    TrailerAudio.WriteWav(Path.Combine(root, "HotelDeNuit_13novembre1957_" + stamp + "_son.wav"), audio);
                    var videoAttr = new VideoTrackAttributes
                    {
                        frameRate = new MediaRational(Fps), width = Width, height = Height, includeAlpha = false, bitRateMode = VideoBitrateMode.High,
                    };
                    var soundAttr = new AudioTrackAttributes { sampleRate = new MediaRational(SampleRate), channelCount = 2, language = "fr" };
                    using (var encoder = new MediaEncoder(video, videoAttr, soundAttr))
                    using (var samples = new NativeArray<float>(Spf * 2, Allocator.Persistent))
                    {
                        int index = 0;
                        foreach (var shot in _shots)
                        {
                            for (int f = 0; f < shot.Frames; f++)
                            {
                                RenderFrame(shot, f, index, f == 0);
                                output.SetPixels32(_dst);
                                output.Apply(false);
                                encoder.AddFrame(output);
                                var slice = samples;
                                for (int i = 0; i < Spf * 2; i++) slice[i] = audio[index * Spf * 2 + i];
                                encoder.AddSamples(slice);
                                index++;
                                if (f == shot.Frames / 2)
                                {
                                    Directory.CreateDirectory(Path.Combine(root, "Images_" + stamp));
                                    File.WriteAllBytes(Path.Combine(root, "Images_" + stamp, shot.name + ".png"), output.EncodeToPNG());
                                }
                            }
                        }
                        written = index;
                    }
                    Debug.Log($"[Hotel de Nuit] Vidéo 1957 créée ({written} images, {written / (float)Fps:0.0} s) : {video}");
                    return video;
                }
                finally
                {
                    if (_graph.IsValid()) _graph.Destroy();
                    _clip = null;
                    if (_cam != null) _cam.targetTexture = null;
                    if (_textCam != null) _textCam.targetTexture = null;
                    foreach (var o in _temp) if (o != null) Object.DestroyImmediate(o);
                    _temp.Clear();
                    foreach (var t in _texts.Values) { }
                    _texts.Clear();
                    RenderSettings.ambientMode = ambientMode;
                    RenderSettings.ambientLight = ambientLight;
                    RenderSettings.fog = fog;
                    RenderSettings.defaultReflectionMode = reflectionMode;
                    RenderSettings.customReflectionTexture = reflection;
                    RenderSettings.reflectionIntensity = reflectionIntensity;
                    foreach (var l in directional) if (l != null) l.enabled = true;
                }
            }

            static void MakeCameras()
            {
                _camGo = new GameObject("Caméra 1957");
                _temp.Add(_camGo);
                _cam = _camGo.AddComponent<Camera>();
                _cam.nearClipPlane = 0.04f;
                _cam.farClipPlane = 120f;
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = Color.black;
                var data = _camGo.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                data.antialiasingQuality = AntialiasingQuality.High;
                _rt = new RenderTexture(ImgW, ImgH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
                _temp.Add(_rt);
                _cam.targetTexture = _rt;

                var textGo = new GameObject("Caméra des textes 1957");
                _temp.Add(textGo);
                textGo.transform.SetPositionAndRotation(TextO, Quaternion.identity);
                _textCam = textGo.AddComponent<Camera>();
                _textCam.orthographic = true;
                _textCam.orthographicSize = ImgH / 200f;
                _textCam.nearClipPlane = 0.1f;
                _textCam.farClipPlane = 12f;
                _textCam.clearFlags = CameraClearFlags.SolidColor;
                _textCam.backgroundColor = Color.black;
                textGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
                _textRt = new RenderTexture(ImgW, ImgH, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                _temp.Add(_textRt);
                _textCam.targetTexture = _textRt;

                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _temp.Add(profile);
                _color = profile.Add<ColorAdjustments>(true);
                _dof = profile.Add<DepthOfField>(true);
                _dof.mode.Override(DepthOfFieldMode.Bokeh);
                _grain = profile.Add<FilmGrain>(true);
                _grain.type.Override(FilmGrainLookup.Large01);
                _grain.response.Override(0.6f);
                _bloom = profile.Add<Bloom>(true);
                _bloom.threshold.Override(0.9f);
                _bloom.scatter.Override(0.75f);
                var vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0f);
                var tone = profile.Add<Tonemapping>(true);
                tone.mode.Override(TonemappingMode.ACES);
                var volumeGo = new GameObject("Volume 1957");
                _temp.Add(volumeGo);
                var volume = volumeGo.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 2000f;
                volume.sharedProfile = profile;
            }

            static void RenderFrame(Shot shot, int f, int globalFrame, bool warm)
            {
                float s = f / (float)Fps;
                float t = shot.Frames > 1 ? f / (float)(shot.Frames - 1) : 0f;
                float T = shot.start + s;
                _clock = T;
                foreach (var set in new[] { _ext, _hall, _office, _theatre }) set.gameObject.SetActive(set == shot.set);
                _expo = shot.exposure;
                _fade = 1f;
                _white = 0f;
                _burn = 0f;
                _slip = 0;
                _hideCone = false;
                _aperture = 4.5f;
                RenderSettings.ambientLight = shot.ambient;
                shot.frame(t, s, T);

                if (shot.set != null)
                {
                    _color.postExposure.Override(_expo);
                    _color.contrast.Override(22f);
                    _color.saturation.Override(0f);
                    _dof.focusDistance.Override(_focus);
                    _dof.aperture.Override(_aperture);
                    _dof.focalLength.Override(40f);
                    _grain.intensity.Override(0.75f);
                    _bloom.intensity.Override(0.9f);
                    _cam.Render();
                    if (warm) _cam.Render(); // ombres, historique et post-traitement prêts
                    RenderTexture.active = _rt;
                    _read.ReadPixels(new Rect(0, 0, ImgW, ImgH), 0, 0);
                    RenderTexture.active = null;
                    _read.Apply(false);
                    var px = _read.GetPixels32();
                    System.Array.Copy(px, _src, _src.Length);
                }
                else
                {
                    for (int i = 0; i < _src.Length; i++) _src[i] = new Color32(6, 5, 4, 255);
                    if (shot.card && shot.name == "carton") CardFrame(_fade);
                }

                foreach (var sub in _subs)
                {
                    if (T < sub.from || T > sub.to) continue;
                    float a = Mathf.Clamp01((T - sub.from) / 0.25f) * Mathf.Clamp01((sub.to - T) / 0.3f);
                    CompositeText(sub, a);
                }
                FilmPass(globalFrame, f == 0);
            }

            /// <summary>Caméra : trajet de p0 à p1, regard de l0 à l1 (coordonnées du décor), légère caméra à l'épaule.</summary>
            static void CamMove(Transform set, Vector3 p0, Vector3 p1, Vector3 l0, Vector3 l1, float t, float fov, float shake, float lookBlend = -1f)
            {
                float e = Mathf.SmoothStep(0f, 1f, t);
                var p = set.position + Vector3.Lerp(p0, p1, e);
                var l = set.position + Vector3.Lerp(l0, l1, lookBlend >= 0f ? Mathf.Clamp01(lookBlend) : e);
                _camGo.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p));
                float n = _clock;
                var tr = _camGo.transform;
                float sx = (Mathf.PerlinNoise(n * 0.8f, 1.3f) - 0.5f) + (Mathf.PerlinNoise(n * 9f, 4.1f) - 0.5f) * (shake > 0.04f ? 0.6f : 0f);
                float sy = (Mathf.PerlinNoise(2.7f, n * 0.8f) - 0.5f) + (Mathf.PerlinNoise(5.3f, n * 9f) - 0.5f) * (shake > 0.04f ? 0.6f : 0f);
                tr.rotation = tr.rotation * Quaternion.Euler(sy * shake * 40f, sx * shake * 40f, 0f);
                _cam.fieldOfView = fov;
                _focus = Mathf.Clamp(Vector3.Distance(p, l), 0.6f, 40f);
            }

            // ==================================================================
            // Textes (rendus à part, puis incrustés dans l'image avant la pellicule)
            // ==================================================================

            sealed class TextImage { public Color32[] color; public byte[] alpha; public int y0, y1; }
            static readonly Dictionary<string, TextImage> _texts = new();
            static Font _font;

            static TextMesh MakeText(Transform parent, string text, Vector3 position, float height, Color color, FontStyle style)
            {
                const int size = 128;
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
                mesh.fontStyle = style;
                mesh.richText = false;
                mesh.text = text;
                mesh.color = color;
                go.GetComponent<MeshRenderer>().sharedMaterial = _font.material;
                return mesh;
            }

            static TextImage GetText(Sub sub)
            {
                string key = sub.text + "|" + sub.height + "|" + sub.y + "|" + sub.style;
                if (_texts.TryGetValue(key, out var img)) return img;
                var root = new GameObject("Texte 1957");
                root.transform.position = TextO + new Vector3(0f, 0f, 5f);
                var main = MakeText(root.transform, sub.text, new Vector3(0f, sub.y, 0f), sub.height, new Color(1f, 0.97f, 0.9f), sub.style);
                var outline = new List<TextMesh>();
                float o = sub.height * 0.06f;
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    var m = MakeText(root.transform, sub.text, new Vector3(Mathf.Cos(a) * o, sub.y + Mathf.Sin(a) * o, 0.01f), sub.height, Color.black, sub.style);
                    outline.Add(m);
                }
                img = new TextImage { color = ReadText(), alpha = new byte[ImgW * ImgH] };
                foreach (var m in outline) m.color = Color.white;
                var mask = ReadText();
                img.y0 = ImgH; img.y1 = -1;
                for (int y = 0; y < ImgH; y++)
                    for (int x = 0; x < ImgW; x++)
                    {
                        int i = y * ImgW + x;
                        byte a = (byte)Mathf.Max(mask[i].r, img.color[i].r);
                        img.alpha[i] = a;
                        if (a > 0) { if (y < img.y0) img.y0 = y; if (y > img.y1) img.y1 = y; }
                    }
                Object.DestroyImmediate(root);
                _texts[key] = img;
                return img;
            }

            static Color32[] ReadText()
            {
                _textCam.Render();
                RenderTexture.active = _textRt;
                _read.ReadPixels(new Rect(0, 0, ImgW, ImgH), 0, 0);
                RenderTexture.active = null;
                _read.Apply(false);
                return _read.GetPixels32();
            }

            static void CompositeText(Sub sub, float fade)
            {
                var img = GetText(sub);
                if (img.y1 < 0 || fade <= 0f) return;
                int k = Mathf.RoundToInt(fade * 256f);
                for (int y = img.y0; y <= img.y1; y++)
                    for (int x = 0; x < ImgW; x++)
                    {
                        int i = y * ImgW + x;
                        int a = img.alpha[i] * k >> 8;
                        if (a == 0) continue;
                        var c = img.color[i];
                        var d = _src[i];
                        _src[i] = new Color32((byte)(d.r + ((c.r - d.r) * a >> 8)), (byte)(d.g + ((c.g - d.g) * a >> 8)), (byte)(d.b + ((c.b - d.b) * a >> 8)), 255);
                    }
            }

            /// <summary>Cadre art déco du carton d'ouverture (deux filets et des coins).</summary>
            static void CardFrame(float fade)
            {
                byte v = (byte)(200 * Mathf.Clamp01(fade));
                var c = new Color32(v, (byte)(v * 0.95f), (byte)(v * 0.85f), 255);
                void Rect(int x0, int y0, int x1, int y1, int w)
                {
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                            if (x < x0 + w || x > x1 - w || y < y0 + w || y > y1 - w) _src[y * ImgW + x] = c;
                }
                Rect(150, 260, ImgW - 151, ImgH - 261, 3);
                Rect(170, 280, ImgW - 171, ImgH - 281, 1);
                foreach (var (cx, cy) in new[] { (150, 260), (ImgW - 151, 260), (150, ImgH - 261), (ImgW - 151, ImgH - 261) })
                    for (int y = -14; y <= 14; y++)
                        for (int x = -14; x <= 14; x++)
                            if (Mathf.Abs(x) + Mathf.Abs(y) <= 14 && Mathf.Abs(x) + Mathf.Abs(y) >= 10) _src[(cy + y) * ImgW + cx + x] = c;
                for (int x = ImgW / 2 - 160; x <= ImgW / 2 + 160; x++) _src[(ImgH / 2 - 25) * ImgW + x] = c;
            }

            // ==================================================================
            // Pellicule : sépia, scintillement, cadre qui tremble, rayures, poussières, brûlure
            // ==================================================================

            static Color32[] _lut;
            static ushort[] _vig;
            static System.Random _film;

            sealed class Scratch { public float x, vx; public int life, y0, y1, width; public bool dark; public float alpha; }
            static readonly List<Scratch> _scratches = new();

            static float Hash(int n)
            {
                uint h = (uint)n * 747796405u + 2891336453u;
                h = ((h >> (int)((h >> 28) + 4u)) ^ h) * 277803737u;
                h = (h >> 22) ^ h;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }

            static void InitFilm()
            {
                _lut = new Color32[256];
                var shadow = new Color(0.035f, 0.022f, 0.012f);
                var mid = new Color(0.56f, 0.43f, 0.29f);
                var high = new Color(1f, 0.95f, 0.85f);
                for (int i = 0; i < 256; i++)
                {
                    float l = i / 255f;
                    var c = l < 0.5f ? Color.Lerp(shadow, mid, l / 0.5f) : Color.Lerp(mid, high, (l - 0.5f) / 0.5f);
                    _lut[i] = c;
                }
                _vig = new ushort[ImgW * ImgH];
                const float radius = 34f;
                for (int y = 0; y < ImgH; y++)
                    for (int x = 0; x < ImgW; x++)
                    {
                        float nx = (x - ImgW * 0.5f) / (ImgW * 0.5f), ny = (y - ImgH * 0.5f) / (ImgH * 0.5f);
                        float r = Mathf.Sqrt(nx * nx * 0.85f + ny * ny);
                        float v = 1f - 0.62f * Mathf.SmoothStep(0f, 1f, (r - 0.42f) / 0.85f);
                        // Coins arrondis de la fenêtre du projecteur.
                        float dx = Mathf.Max(0f, Mathf.Abs(x - ImgW * 0.5f + 0.5f) - (ImgW * 0.5f - radius));
                        float dy = Mathf.Max(0f, Mathf.Abs(y - ImgH * 0.5f + 0.5f) - (ImgH * 0.5f - radius));
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        v *= Mathf.Clamp01(radius - d);
                        _vig[y * ImgW + x] = (ushort)(v * 256f);
                    }
            }

            static void FilmPass(int frame, bool cut)
            {
                var rng = _film;
                // Le cadre tremble un peu (la pellicule dans le couloir du projecteur) ; parfois un raccord saute.
                int wx = Mathf.RoundToInt((Mathf.PerlinNoise(frame * 0.21f, 1.7f) - 0.5f) * 5f);
                int wy = Mathf.RoundToInt((Mathf.PerlinNoise(3.1f, frame * 0.17f) - 0.5f) * 7f) + _slip;
                if (cut && frame > 0) wy += 26;
                float flick = 1f + (Hash(frame) - 0.5f) * 0.13f + Mathf.Sin(frame * 1.7f) * 0.02f;
                if (cut) flick *= 1.25f;
                flick *= _fade;
                int fl = Mathf.RoundToInt(flick * 256f);
                int white = Mathf.RoundToInt(Mathf.Clamp01(_white) * 256f);

                for (int y = 0; y < ImgH; y++)
                {
                    int sy = y - wy;
                    int row = y * Width + OffX;
                    if (sy < 0 || sy >= ImgH)
                    {
                        for (int x = 0; x < ImgW; x++) _dst[row + x] = new Color32(8, 6, 4, 255);
                        continue;
                    }
                    int srow = sy * ImgW;
                    int vrow = y * ImgW;
                    for (int x = 0; x < ImgW; x++)
                    {
                        int sx = x - wx;
                        if (sx < 0 || sx >= ImgW) { _dst[row + x] = new Color32(0, 0, 0, 255); continue; }
                        var c = _src[srow + sx];
                        int l = (c.r * 77 + c.g * 150 + c.b * 29) >> 8;
                        l = l * fl >> 8;
                        if (l > 255) l = 255;
                        var s = _lut[l];
                        // 12 % de la couleur d'origine : le feu reste un peu orangé.
                        int r = (s.r * 225 + (c.r * fl >> 8) * 31) >> 8;
                        int g = (s.g * 225 + (c.g * fl >> 8) * 31) >> 8;
                        int b = (s.b * 225 + (c.b * fl >> 8) * 31) >> 8;
                        if (white > 0) { r += (255 - r) * white >> 8; g += (248 - g) * white >> 8; b += (230 - b) * white >> 8; }
                        int v = _vig[vrow + x];
                        r = r * v >> 8; g = g * v >> 8; b = b * v >> 8;
                        _dst[row + x] = new Color32((byte)Mathf.Min(r, 255), (byte)Mathf.Min(g, 255), (byte)Mathf.Min(b, 255), 255);
                    }
                }

                if (_burn > 0f) Burn(_burn);
                Scratches(rng);
                Dust(rng, frame);
            }

            static int Out(int x, int y) => y * Width + OffX + x;

            static void Blend(int x, int y, Color32 c, float a)
            {
                if (x < 0 || x >= ImgW || y < 0 || y >= ImgH || a <= 0f) return;
                int i = Out(x, y);
                var d = _dst[i];
                if (d.r == 0 && d.g == 0 && d.b == 0) return; // hors de la fenêtre (coins)
                _dst[i] = Color32.Lerp(d, c, a);
            }

            static void Scratches(System.Random rng)
            {
                // Par épisodes : quelques secondes de rayures, puis plus rien, sinon on ne les voit plus.
                bool episode = Hash(Mathf.FloorToInt(_clock / 2.9f) + 4001) < 0.42f;
                if (episode && _scratches.Count < 3 && rng.NextDouble() < 0.07)
                {
                    int y0 = rng.NextDouble() < 0.6 ? 0 : rng.Next(ImgH / 2);
                    _scratches.Add(new Scratch
                    {
                        x = rng.Next(40, ImgW - 40), vx = (float)(rng.NextDouble() - 0.5) * 1.2f, life = rng.Next(6, 40),
                        y0 = y0, y1 = y0 + rng.Next(ImgH / 3, ImgH), width = rng.Next(1, 3), dark = rng.NextDouble() < 0.35,
                        alpha = 0.18f + (float)rng.NextDouble() * 0.3f,
                    });
                }
                for (int k = _scratches.Count - 1; k >= 0; k--)
                {
                    var s = _scratches[k];
                    var c = s.dark ? new Color32(18, 11, 5, 255) : new Color32(250, 240, 215, 255);
                    for (int y = s.y0; y < Mathf.Min(s.y1, ImgH); y++)
                    {
                        int x = Mathf.RoundToInt(s.x + Mathf.Sin(y * 0.004f + s.x) * 2f);
                        for (int w = 0; w < s.width; w++) Blend(x + w, y, c, s.alpha * (0.6f + 0.4f * Mathf.PerlinNoise(y * 0.05f, s.x)));
                    }
                    s.x += s.vx;
                    if (--s.life <= 0) _scratches.RemoveAt(k);
                }
            }

            static void Dust(System.Random rng, int frame)
            {
                int count = rng.Next(0, 5);
                for (int n = 0; n < count; n++)
                {
                    int cx = rng.Next(ImgW), cy = rng.Next(ImgH);
                    float r = 1.5f + (float)rng.NextDouble() * 4.5f;
                    bool light = rng.NextDouble() < 0.3;
                    var c = light ? new Color32(245, 235, 210, 255) : new Color32(12, 8, 4, 255);
                    for (int y = -7; y <= 7; y++)
                        for (int x = -7; x <= 7; x++)
                        {
                            float d = Mathf.Sqrt(x * x * (1f + (cx % 3) * 0.3f) + y * y);
                            if (d <= r) Blend(cx + x, cy + y, c, 0.75f * Mathf.Clamp01(r - d + 0.5f));
                        }
                }
                // Un cheveu coincé dans la fenêtre, de temps en temps.
                if (Hash(frame / 3 + 977) < 0.035f)
                {
                    var hr = new System.Random(frame / 3);
                    float x = hr.Next(100, ImgW - 100), y = hr.Next(80, ImgH - 80), a = (float)hr.NextDouble() * 6.28f;
                    for (int i = 0; i < 260; i++)
                    {
                        a += (float)(hr.NextDouble() - 0.5) * 0.25f;
                        x += Mathf.Cos(a); y += Mathf.Sin(a);
                        Blend(Mathf.RoundToInt(x), Mathf.RoundToInt(y), new Color32(10, 6, 3, 255), 0.85f);
                    }
                }
            }

            /// <summary>La pellicule fond dans le projecteur : des trous s'ouvrent (bord orange, puis blanc aveuglant).</summary>
            static void Burn(float b)
            {
                var holes = new[] { (0.56f, 0.46f, 0f, 1.7f), (0.34f, 0.64f, 0.22f, 4.3f), (0.72f, 0.3f, 0.4f, 2.9f) };
                for (int y = 0; y < ImgH; y++)
                    for (int x = 0; x < ImgW; x++)
                    {
                        float best = 99f;
                        foreach (var (hx, hy, start, seed) in holes)
                        {
                            float r = Mathf.Max(0f, b - start) * ImgW * 1.05f;
                            if (r <= 0f) continue;
                            float dx = x - hx * ImgW, dy = y - hy * ImgH;
                            float ang = Mathf.Atan2(dy, dx);
                            float wob = 1f + 0.2f * Mathf.Sin(ang * 5f + seed) + 0.1f * Mathf.Sin(ang * 11f + seed * 2f) + 0.05f * Mathf.Sin(ang * 23f + seed * 3f);
                            float d = Mathf.Sqrt(dx * dx + dy * dy) / (r * wob);
                            if (d < best) best = d;
                        }
                        if (best >= 1.5f) continue;
                        int i = Out(x, y);
                        var c = _dst[i];
                        if (best < 1f) c = new Color32(255, 248, 228, 255);
                        else if (best < 1.07f) c = Color32.Lerp(new Color32(255, 230, 150, 255), new Color32(255, 140, 40, 255), (best - 1f) / 0.07f);
                        else if (best < 1.25f) c = Color32.Lerp(new Color32(70, 30, 6, 255), c, (best - 1.07f) / 0.18f * 0.5f);
                        else c = Color32.Lerp(new Color32(120, 70, 25, 255), c, 0.55f + (best - 1.25f) / 0.25f * 0.45f);
                        _dst[i] = c;
                    }
            }

            // ==================================================================
            // Matériaux et personnages
            // ==================================================================

            static Material Mat(Color c, float smooth = 0.3f, Color? emission = null)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                m.SetColor("_BaseColor", c);
                m.SetFloat("_Smoothness", smooth);
                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                _temp.Add(m);
                return m;
            }

            static GameObject Bx(Transform parent, Vector3 position, Vector3 size, Material mat, string name = "Bloc", Vector3? euler = null, PrimitiveType type = PrimitiveType.Cube)
            {
                var go = Box(name, parent, position, size, mat, false, euler, type);
                go.isStatic = false;
                return go;
            }

            static Transform SetRoot(string name, Vector3 at)
            {
                var t = new GameObject(name).transform;
                t.position = at;
                _temp.Add(t.gameObject);
                return t;
            }

            static Material[] _skins, _hairs, _suits, _dresses;
            static Material _grey, _shirt, _blackCloth, _whiteJacket, _burgundy, _valcourtSuit, _shoes, _gold, _glassMat, _fireMat, _smokeMat;

            static void BuildMaterials()
            {
                _skins = new[]
                {
                    Mat(new Color(0.93f, 0.78f, 0.66f), 0.35f), Mat(new Color(0.86f, 0.68f, 0.55f), 0.35f),
                    Mat(new Color(0.96f, 0.84f, 0.74f), 0.35f), Mat(new Color(0.7f, 0.5f, 0.36f), 0.35f),
                };
                _hairs = new[]
                {
                    Mat(new Color(0.16f, 0.1f, 0.06f), 0.5f), Mat(new Color(0.05f, 0.04f, 0.035f), 0.55f),
                    Mat(new Color(0.35f, 0.2f, 0.1f), 0.45f), Mat(new Color(0.75f, 0.6f, 0.35f), 0.45f),
                };
                _grey = Mat(new Color(0.62f, 0.6f, 0.57f), 0.4f);
                _suits = new[]
                {
                    Mat(new Color(0.09f, 0.09f, 0.1f), 0.3f), Mat(new Color(0.07f, 0.08f, 0.15f), 0.3f),
                    Mat(new Color(0.16f, 0.12f, 0.08f), 0.3f), Mat(new Color(0.03f, 0.03f, 0.03f), 0.35f),
                };
                _dresses = new[]
                {
                    Mat(new Color(0.5f, 0.05f, 0.08f), 0.55f), Mat(new Color(0.05f, 0.28f, 0.2f), 0.55f),
                    Mat(new Color(0.85f, 0.74f, 0.52f), 0.6f), Mat(new Color(0.08f, 0.1f, 0.3f), 0.55f),
                    Mat(new Color(0.02f, 0.02f, 0.02f), 0.6f), Mat(new Color(0.85f, 0.6f, 0.62f), 0.55f),
                };
                _shirt = Mat(new Color(0.93f, 0.92f, 0.88f), 0.3f);
                _blackCloth = Mat(new Color(0.025f, 0.025f, 0.028f), 0.35f);
                _whiteJacket = Mat(new Color(0.92f, 0.9f, 0.85f), 0.25f);
                _burgundy = Mat(new Color(0.35f, 0.05f, 0.07f), 0.35f);
                _valcourtSuit = Mat(new Color(0.07f, 0.07f, 0.075f), 0.35f);
                _shoes = Mat(new Color(0.02f, 0.02f, 0.02f), 0.85f);
                _gold = Mat(new Color(0.78f, 0.6f, 0.28f), 0.8f);
                _glassMat = Mat(new Color(0.8f, 0.85f, 0.85f), 0.95f, new Color(0.25f, 0.22f, 0.15f));

                // Feu : particules additives (sinon simple transparence).
                var dot = CeremonyMasterFigure.DotTexture();
                _temp.Add(dot);
                var add = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (add != null)
                {
                    _fireMat = new Material(add);
                    _fireMat.SetFloat("_Surface", 1f);
                    _fireMat.SetFloat("_Blend", 2f);
                    _fireMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    _fireMat.SetFloat("_DstBlend", (float)BlendMode.One);
                    _fireMat.SetFloat("_ZWrite", 0f);
                    _fireMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    _fireMat.SetTexture("_BaseMap", dot);
                    _fireMat.SetColor("_BaseColor", Color.white);
                    _fireMat.renderQueue = 3100;
                }
                else _fireMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = dot };
                _temp.Add(_fireMat);
                _smokeMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = dot };
                _temp.Add(_smokeMat);
            }

            enum Kind { Homme, Femme, Serveur, Cuisinier, Valcourt, Pianiste, Portier }

            sealed class Person
            {
                public Transform root, lips, glass, skirt, tool;
                public HumanRig rig;
                public float seed;
                public Vector3 home;
                public float yaw;
                public int row;
            }

            static Person MakePerson(Transform parent, string name, Kind kind, Vector3 position, float yaw, int seed)
            {
                var rng = new System.Random(seed);
                var p = new Person { seed = seed * 1.37f % 50f, home = position, yaw = yaw };
                p.root = Pivot(parent, name, position, yaw);
                var body = Group("Corps", p.root);
                var skin = _skins[rng.Next(_skins.Length)];
                var hair = _hairs[rng.Next(_hairs.Length)];
                if (rng.NextDouble() < 0.18) hair = _grey;
                Material top, legs;
                switch (kind)
                {
                    case Kind.Femme: top = legs = _dresses[rng.Next(_dresses.Length)]; break;
                    case Kind.Serveur: top = _whiteJacket; legs = _blackCloth; break;
                    case Kind.Cuisinier: top = legs = _whiteJacket; break;
                    case Kind.Portier: top = legs = _burgundy; break;
                    case Kind.Valcourt: top = legs = _valcourtSuit; hair = _grey; skin = _skins[0]; break;
                    case Kind.Pianiste: top = legs = _blackCloth; break;
                    default: top = legs = _suits[rng.Next(_suits.Length)]; break;
                }
                p.rig = Level4Builder.BuildFigure(body, top, legs, skin, hair, _shoes);
                float h = kind == Kind.Valcourt ? 1.03f : 0.95f + (float)rng.NextDouble() * 0.09f;
                if (kind == Kind.Femme) h *= 0.95f;
                body.localScale = Vector3.one * h;
                int coiffure = kind == Kind.Femme ? 1 + rng.Next(2) : 0;
                foreach (var tr in body.GetComponentsInChildren<Transform>(true))
                {
                    switch (tr.name)
                    {
                        case "Haut (nœud)": tr.gameObject.SetActive(false); break;
                        case "Pyjama (col)": tr.GetComponent<Renderer>().sharedMaterial = kind == Kind.Cuisinier ? _whiteJacket : _shirt; break;
                        case "Haut (pan du peignoir)":
                            if (kind != Kind.Femme)
                            {
                                tr.localScale = new Vector3(0.18f, 0.13f, 0.19f);
                                tr.localPosition = new Vector3(tr.localPosition.x, -0.11f, tr.localPosition.z);
                            }
                            break;
                        case "Cheveux - Coiffure 0": tr.gameObject.SetActive(coiffure == 0); break;
                        case "Cheveux - Coiffure 1": tr.gameObject.SetActive(coiffure == 1); break;
                        case "Cheveux - Coiffure 2": tr.gameObject.SetActive(coiffure == 2); break;
                        case "Lèvres": p.lips = tr; break;
                    }
                }
                var torso = p.rig.torso;
                if (kind is Kind.Homme or Kind.Valcourt or Kind.Pianiste or Kind.Serveur)
                {
                    Visual(PrimitiveType.Cube, "Plastron", torso, new Vector3(0f, 0.33f, 0.112f), new Vector3(0.09f, 0.2f, 0.012f), _shirt);
                    Visual(PrimitiveType.Cube, "Nœud papillon", torso, new Vector3(0f, 0.43f, 0.122f), new Vector3(0.1f, 0.035f, 0.025f), kind == Kind.Valcourt ? _burgundy : _blackCloth);
                }
                if (kind == Kind.Femme)
                {
                    p.skirt = Visual(PrimitiveType.Cylinder, "Jupe", p.rig.pelvis, new Vector3(0f, -0.36f, 0f), new Vector3(0.5f, 0.31f, 0.44f), top).transform;
                    Visual(PrimitiveType.Cube, "Collier", torso, new Vector3(0f, 0.44f, 0.08f), new Vector3(0.1f, 0.012f, 0.05f), _shirt);
                }
                if (kind == Kind.Valcourt)
                {
                    Visual(PrimitiveType.Cube, "Moustache", p.rig.head, new Vector3(0f, 0.08f, 0.112f), new Vector3(0.068f, 0.014f, 0.016f), _grey);
                    Visual(PrimitiveType.Cube, "Pochette", torso, new Vector3(-0.11f, 0.33f, 0.115f), new Vector3(0.05f, 0.03f, 0.01f), _burgundy);
                }
                if (kind == Kind.Cuisinier)
                {
                    Visual(PrimitiveType.Cylinder, "Toque", p.rig.head, new Vector3(0f, 0.3f, -0.01f), new Vector3(0.22f, 0.09f, 0.22f), _whiteJacket);
                    Visual(PrimitiveType.Sphere, "Toque (haut)", p.rig.head, new Vector3(0f, 0.41f, -0.01f), new Vector3(0.28f, 0.14f, 0.28f), _whiteJacket);
                }
                if (kind == Kind.Portier)
                {
                    Visual(PrimitiveType.Cylinder, "Képi", p.rig.head, new Vector3(0f, 0.27f, -0.01f), new Vector3(0.22f, 0.04f, 0.22f), _burgundy);
                    Visual(PrimitiveType.Cube, "Visière", p.rig.head, new Vector3(0f, 0.245f, 0.1f), new Vector3(0.18f, 0.01f, 0.08f), _shoes);
                }
                return p;
            }

            static void Bone(Transform b, float pitch, float yaw = 0f, float roll = 0f)
            {
                if (b != null) b.localRotation = Quaternion.Euler(pitch, yaw, roll);
            }

            static void Stand(Person p, float time, float look = 18f)
            {
                p.rig.Snapshot(RigPose.Debout, 0f);
                Bone(p.rig.head, Mathf.Sin(time * 0.4f + p.seed) * 4f, Mathf.Sin(time * 0.23f + p.seed * 2f) * look);
            }

            static void Walk(Person p, Vector3 position, float yaw, float distance)
            {
                p.root.localPosition = position;
                p.root.localRotation = Quaternion.Euler(0f, yaw, 0f);
                p.rig.Snapshot(RigPose.Marche, distance / (p.rig.stepLength * 2f) * Mathf.PI * 2f + p.seed);
            }

            static void Sit(Person p)
            {
                p.rig.Snapshot(RigPose.Assis, 0f);
                Bone(p.rig.shoulderL, -12f, 0f, -4f);
                Bone(p.rig.shoulderR, -12f, 0f, 4f);
                Bone(p.rig.elbowL, -55f);
                Bone(p.rig.elbowR, -55f);
                if (p.skirt != null) p.skirt.gameObject.SetActive(false);
            }

            static Transform Glass(Person p)
            {
                var g = new GameObject("Coupe").transform;
                g.SetParent(p.rig.elbowR, false);
                g.localPosition = new Vector3(0f, -0.31f, 0.04f);
                Visual(PrimitiveType.Cylinder, "Pied", g, new Vector3(0f, 0.05f, 0f), new Vector3(0.012f, 0.05f, 0.012f), _glassMat);
                Visual(PrimitiveType.Sphere, "Coupe", g, new Vector3(0f, 0.11f, 0f), new Vector3(0.09f, 0.035f, 0.09f), _glassMat);
                return g;
            }

            static void Drink(Person p, float time)
            {
                float sip = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.35f + p.seed)), 8f);
                Bone(p.rig.shoulderR, -30f - 25f * sip, 0f, 8f);
                Bone(p.rig.elbowR, -100f - 30f * sip);
                if (p.glass != null) p.glass.rotation = p.root.rotation;
            }

            // ==================================================================
            // Décor 1 : la façade, une nuit de novembre 1957
            // ==================================================================

            static Transform _ext, _car;
            static Person[] _walkers;
            static Person _doorman;

            static void BuildExterior()
            {
                var r = _ext = SetRoot("1957 - Façade", ExtO);
                var asphalt = Mat(new Color(0.05f, 0.05f, 0.055f), 0.82f);
                var curb = Mat(new Color(0.3f, 0.29f, 0.27f), 0.2f);
                var stone = Mat(new Color(0.5f, 0.45f, 0.37f), 0.15f);
                var stoneLight = Mat(new Color(0.64f, 0.58f, 0.48f), 0.2f);
                var roof = Mat(new Color(0.12f, 0.13f, 0.15f), 0.4f);
                var winLit = Mat(new Color(1f, 0.8f, 0.5f), 0.6f, new Color(1f, 0.72f, 0.4f) * 2.4f);
                var winDim = Mat(new Color(0.6f, 0.45f, 0.3f), 0.6f, new Color(1f, 0.6f, 0.3f) * 0.7f);
                var winDark = Mat(new Color(0.03f, 0.035f, 0.05f), 0.9f);
                var doorGlow = Mat(new Color(1f, 0.85f, 0.6f), 0.5f, new Color(1f, 0.8f, 0.5f) * 4.5f);
                var bulb = Mat(Color.white, 0.5f, new Color(1f, 0.85f, 0.55f) * 7f);
                var metal = Mat(new Color(0.06f, 0.06f, 0.065f), 0.6f);
                var carpet = Mat(new Color(0.45f, 0.05f, 0.05f), 0.15f);

                Bx(r, new Vector3(0f, -0.05f, 0f), new Vector3(90f, 0.1f, 40f), asphalt, "Rue");
                Bx(r, new Vector3(0f, 0.08f, 8.25f), new Vector3(90f, 0.16f, 4.5f), curb, "Trottoir");
                Bx(r, new Vector3(0f, 0.17f, 8.4f), new Vector3(3.2f, 0.02f, 4.2f), carpet, "Tapis rouge");
                Bx(r, new Vector3(0f, 9.5f, 11f), new Vector3(42f, 19f, 1f), stone, "Façade");
                Bx(r, new Vector3(0f, 20.2f, 12.6f), new Vector3(42.5f, 2.6f, 3.2f), roof, "Toit", new Vector3(-20f, 0f, 0f));
                Bx(r, new Vector3(0f, 4.2f, 10.3f), new Vector3(42f, 0.35f, 0.6f), stoneLight, "Bandeau");
                var rng = new System.Random(57);
                for (int f = 0; f < 4; f++)
                {
                    float y = 5.8f + f * 3.3f;
                    Bx(r, new Vector3(0f, y + 1.55f, 10.35f), new Vector3(42f, 0.22f, 0.4f), stoneLight, "Corniche");
                    for (int i = 0; i < 15; i++)
                    {
                        float x = -17.5f + i * 2.5f;
                        double v = rng.NextDouble();
                        Bx(r, new Vector3(x, y, 10.47f), new Vector3(1.1f, 1.8f, 0.04f), v < 0.55 ? winLit : v < 0.8 ? winDim : winDark, "Fenêtre");
                        Bx(r, new Vector3(x, y - 1f, 10.4f), new Vector3(1.4f, 0.12f, 0.22f), stoneLight, "Appui");
                        Bx(r, new Vector3(x, y + 1.05f, 10.42f), new Vector3(1.3f, 0.18f, 0.12f), stoneLight, "Linteau");
                    }
                }
                foreach (float x in new[] { -16f, -11.5f, -7f, 7f, 11.5f, 16f })
                {
                    Bx(r, new Vector3(x, 2.1f, 10.47f), new Vector3(2.8f, 3f, 0.04f), winLit, "Grande fenêtre");
                    Bx(r, new Vector3(x, 2.1f, 10.44f), new Vector3(0.08f, 3f, 0.06f), metal, "Meneau");
                    Bx(r, new Vector3(x, 3.75f, 10.4f), new Vector3(3.2f, 0.25f, 0.2f), stoneLight, "Linteau");
                }
                Bx(r, new Vector3(0f, 1.8f, 10.47f), new Vector3(3.4f, 3.6f, 0.04f), doorGlow, "Portes ouvertes");
                foreach (float x in new[] { -2.3f, 2.3f })
                    Bx(r, new Vector3(x, 2f, 10.2f), new Vector3(0.45f, 2f, 0.45f), stoneLight, "Colonne", null, PrimitiveType.Cylinder);
                Bx(r, new Vector3(0f, 3.9f, 8.4f), new Vector3(7.5f, 0.3f, 4.2f), metal, "Marquise");
                for (int i = 0; i < 16; i++)
                    Bx(r, new Vector3(-3.6f + i * 0.48f, 3.7f, 6.32f), Vector3.one * 0.13f, bulb, "Ampoule", null, PrimitiveType.Sphere);
                PointLight(r, "Marquise", new Vector3(0f, 3.2f, 7.4f), new Color(1f, 0.8f, 0.55f), 9f, 9f, true);
                PointLight(r, "Hall (portes)", new Vector3(0f, 1.8f, 9.6f), new Color(1f, 0.78f, 0.5f), 5f, 7f, false);
                // Le seul moment où le film nomme l'hôtel : grandes lettres de néon sur la marquise.
                Bx(r, new Vector3(0f, 4.72f, 6.5f), new Vector3(7.5f, 1.3f, 0.16f), Mat(new Color(0.06f, 0.05f, 0.045f), 0f), "Panneau de l'enseigne");
                _sign = MakeText(r, "MINUIT PALACE", new Vector3(0f, 4.72f, 6.4f), 0.78f, new Color(1f, 0.93f, 0.72f), FontStyle.Bold);
                _sign.gameObject.name = "Enseigne";
                _signGlow = PointLight(r, "Néon de l'enseigne", new Vector3(0f, 4.7f, 3.6f), new Color(1f, 0.8f, 0.5f), 4f, 7f, false);
                _extLit = new[] { winLit, winDim, doorGlow, bulb };
                _extLitColors = new Color[_extLit.Length];
                for (int i = 0; i < _extLit.Length; i++) _extLitColors[i] = _extLit[i].GetColor("_EmissionColor");
                _ruinSmoke = new[]
                {
                    Particles(r, "Fumée après l'incendie", new Vector3(-5f, 17f, 9.5f), new Vector3(7f, 1f, 1f), _smokeMat, 16f, 6f,
                        new Vector2(1.2f, 3.2f), new Color(0.5f, 0.48f, 0.45f, 0.3f), new Color(0.3f, 0.29f, 0.28f, 0.2f), new Vector3(0.5f, 1.9f, 0f), 0f, 61, 200),
                    Particles(r, "Fumée après l'incendie", new Vector3(6f, 9f, 9.8f), new Vector3(5f, 1f, 1f), _smokeMat, 13f, 5f,
                        new Vector2(0.9f, 2.4f), new Color(0.5f, 0.48f, 0.45f, 0.28f), new Color(0.3f, 0.29f, 0.28f, 0.2f), new Vector3(0.4f, 1.7f, 0f), 0f, 62, 200),
                };
                _ruinGlow = new[]
                {
                    PointLight(r, "Braises", new Vector3(-5f, 12f, 8.6f), new Color(1f, 0.45f, 0.15f), 0f, 9f, false),
                    PointLight(r, "Braises", new Vector3(6f, 8f, 8.6f), new Color(1f, 0.45f, 0.15f), 0f, 8f, false),
                };

                foreach (float x in new[] { -14f, -6f, 6f, 14f })
                {
                    Bx(r, new Vector3(x, 2.3f, 6.4f), new Vector3(0.14f, 2.3f, 0.14f), metal, "Réverbère", null, PrimitiveType.Cylinder);
                    Bx(r, new Vector3(x, 4.75f, 6.4f), new Vector3(0.36f, 0.5f, 0.36f), bulb, "Lanterne", null, PrimitiveType.Sphere);
                    Bx(r, new Vector3(x, 5.05f, 6.4f), new Vector3(0.5f, 0.1f, 0.5f), metal, "Chapeau", null, PrimitiveType.Cylinder);
                    PointLight(r, "Réverbère", new Vector3(x, 4.5f, 6.1f), new Color(1f, 0.82f, 0.55f), 6f, 11f, false);
                }
                var moon = new GameObject("Lune").AddComponent<Light>();
                moon.transform.SetParent(r, false);
                moon.type = LightType.Directional;
                moon.color = new Color(0.55f, 0.65f, 0.9f);
                moon.intensity = 0.22f;
                moon.shadows = LightShadows.Soft;
                moon.transform.rotation = Quaternion.Euler(32f, 28f, 0f);

                Car(r, new Vector3(-10.5f, 0f, 4.7f), 90f, new Color(0.88f, 0.84f, 0.72f), new Color(0.45f, 0.06f, 0.08f), false);
                Car(r, new Vector3(8.5f, 0f, 4.7f), 90f, new Color(0.04f, 0.04f, 0.045f), new Color(0.04f, 0.04f, 0.045f), false);
                Car(r, new Vector3(15f, 0f, 4.7f), -90f, new Color(0.45f, 0.62f, 0.72f), new Color(0.9f, 0.9f, 0.86f), false);
                _car = Car(r, new Vector3(-34f, 0f, 3.6f), 90f, new Color(0.1f, 0.1f, 0.12f), new Color(0.82f, 0.8f, 0.74f), true);

                _walkers = new Person[6];
                for (int i = 0; i < _walkers.Length; i++)
                    _walkers[i] = MakePerson(r, "Invité", i % 2 == 0 ? Kind.Homme : Kind.Femme, Vector3.zero, 90f, 300 + i);
                _doorman = MakePerson(r, "Portier", Kind.Portier, new Vector3(2.1f, 0.16f, 9.3f), 200f, 333);
            }

            static Transform Car(Transform parent, Vector3 position, float yaw, Color body, Color top, bool lights)
            {
                var c = Pivot(parent, "Voiture 1957", position, yaw);
                var paint = Mat(body, 0.88f);
                var roofPaint = Mat(top, 0.88f);
                var chrome = Mat(new Color(0.85f, 0.85f, 0.88f), 0.95f);
                var glass = Mat(new Color(0.04f, 0.05f, 0.07f), 0.95f);
                var tyre = Mat(new Color(0.03f, 0.03f, 0.03f), 0.3f);
                var whitewall = Mat(new Color(0.88f, 0.88f, 0.85f), 0.4f);
                var head = Mat(Color.white, 0.6f, lights ? new Color(1f, 0.92f, 0.75f) * 6f : new Color(0.3f, 0.28f, 0.22f));
                var tail = Mat(new Color(0.6f, 0.05f, 0.05f), 0.6f, new Color(1f, 0.1f, 0.05f) * (lights ? 2.5f : 0.3f));
                Visual(PrimitiveType.Cube, "Caisse", c, new Vector3(0f, 0.66f, 0f), new Vector3(1.95f, 0.62f, 5.3f), paint);
                Visual(PrimitiveType.Cube, "Bande", c, new Vector3(0f, 0.7f, 0f), new Vector3(1.97f, 0.06f, 4.6f), chrome);
                Visual(PrimitiveType.Cube, "Habitacle", c, new Vector3(0f, 1.2f, -0.35f), new Vector3(1.7f, 0.5f, 2.3f), roofPaint);
                Visual(PrimitiveType.Cube, "Vitres", c, new Vector3(0f, 1.2f, -0.35f), new Vector3(1.72f, 0.34f, 2.05f), glass);
                Visual(PrimitiveType.Cube, "Pare-brise", c, new Vector3(0f, 1.2f, 0.85f), new Vector3(1.6f, 0.42f, 0.05f), glass, new Vector3(-28f, 0f, 0f));
                foreach (float x in new[] { -0.86f, 0.86f })
                {
                    Visual(PrimitiveType.Cube, "Aileron", c, new Vector3(x, 1.02f, -2.2f), new Vector3(0.08f, 0.22f, 1f), paint, new Vector3(12f, 0f, 0f));
                    Visual(PrimitiveType.Sphere, "Phare", c, new Vector3(x * 0.85f, 0.8f, 2.62f), new Vector3(0.24f, 0.24f, 0.1f), head);
                    Visual(PrimitiveType.Cube, "Feu arrière", c, new Vector3(x, 0.95f, -2.67f), new Vector3(0.08f, 0.18f, 0.05f), tail);
                    foreach (float z in new[] { -1.65f, 1.6f })
                    {
                        Visual(PrimitiveType.Cylinder, "Pneu", c, new Vector3(x * 1.07f, 0.36f, z), new Vector3(0.72f, 0.12f, 0.72f), tyre, new Vector3(0f, 0f, 90f));
                        Visual(PrimitiveType.Cylinder, "Flanc blanc", c, new Vector3(x * 1.09f, 0.36f, z), new Vector3(0.52f, 0.12f, 0.52f), whitewall, new Vector3(0f, 0f, 90f));
                        Visual(PrimitiveType.Cylinder, "Enjoliveur", c, new Vector3(x * 1.11f, 0.36f, z), new Vector3(0.3f, 0.12f, 0.3f), chrome, new Vector3(0f, 0f, 90f));
                    }
                }
                Visual(PrimitiveType.Cube, "Pare-chocs avant", c, new Vector3(0f, 0.42f, 2.68f), new Vector3(2.02f, 0.16f, 0.14f), chrome);
                Visual(PrimitiveType.Cube, "Pare-chocs arrière", c, new Vector3(0f, 0.42f, -2.68f), new Vector3(2.02f, 0.16f, 0.14f), chrome);
                Visual(PrimitiveType.Cube, "Calandre", c, new Vector3(0f, 0.66f, 2.66f), new Vector3(1.3f, 0.26f, 0.04f), chrome);
                if (lights)
                    foreach (float x in new[] { -0.73f, 0.73f })
                    {
                        var l = new GameObject("Phare (lumière)").AddComponent<Light>();
                        l.transform.SetParent(c, false);
                        l.transform.localPosition = new Vector3(x, 0.8f, 2.75f);
                        l.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
                        l.type = LightType.Spot;
                        l.spotAngle = 55f;
                        l.range = 26f;
                        l.intensity = 30f;
                        l.color = new Color(1f, 0.9f, 0.72f);
                    }
                return c;
            }

            static TextMesh _sign;
            static Light _signGlow;
            static Light[] _ruinGlow;
            static Material[] _extLit;
            static Color[] _extLitColors;
            static ParticleSystem[] _ruinSmoke;

            /// <summary>Après l'incendie : plus une lumière, plus personne ; deux foyers rougeoient encore et la fumée monte.</summary>
            static void UpdateAfterFire(float s, float T)
            {
                UpdateExterior(30f);
                for (int i = 0; i < _extLit.Length; i++) _extLit[i].SetColor("_EmissionColor", i == 1 ? new Color(0.55f, 0.16f, 0.04f) * (0.7f + 0.3f * Mathf.PerlinNoise(T * 3f, 2f)) : Color.black);
                foreach (var l in _ext.GetComponentsInChildren<Light>(true)) if (l.type == LightType.Point) l.enabled = false;
                for (int i = 0; i < _ruinGlow.Length; i++) { _ruinGlow[i].enabled = true; _ruinGlow[i].intensity = 14f * (0.7f + 0.5f * Mathf.PerlinNoise(T * 4f, i * 7f)); }
                _sign.color = new Color(0.2f, 0.18f, 0.16f);
                foreach (var w in _walkers) w.root.gameObject.SetActive(false);
                _doorman.root.gameObject.SetActive(false);
                _car.gameObject.SetActive(false);
                foreach (var p in _ruinSmoke) Sim(p, s + 7f);
            }

            static void UpdateExterior(float s)
            {
                if (s < 29f) foreach (var p in _ruinSmoke) Sim(p, -1f);
                float u = Mathf.Clamp01(s / 4.6f);
                _car.localPosition = new Vector3(-34f + 32.5f * (1f - (1f - u) * (1f - u)), 0f, 3.6f);
                for (int i = 0; i < _walkers.Length; i++)
                {
                    var p = _walkers[i];
                    bool fromLeft = i < 4;
                    float startX = fromLeft ? -13f - (i / 2) * 3.2f : 12f + (i - 4) * 1.4f;
                    float side = (i % 2) * 0.55f;
                    float d = 1.25f * (s + 0.3f * i);
                    float x = fromLeft ? startX + d : startX - d;
                    var pos = new Vector3(x, 0.16f, 7.7f + side);
                    if (fromLeft ? x > -0.6f : x < 0.6f)
                    {
                        float into = Mathf.Abs(x) - 0.6f;
                        pos = new Vector3(fromLeft ? -0.6f : 0.6f, 0.16f, 7.7f + side + Mathf.Abs(into));
                        Walk(p, pos, 0f, d);
                    }
                    else Walk(p, pos, fromLeft ? 90f : -90f, d);
                    p.root.gameObject.SetActive(pos.z < 10.3f);
                }
                Stand(_doorman, s, 10f);
                Bone(_doorman.rig.shoulderR, -20f, 0f, 30f + Mathf.Sin(s * 1.3f) * 5f);
            }

            // ==================================================================
            // Décor 2 : le hall, le pianiste, le restaurant
            // ==================================================================

            static Transform _hall;
            static readonly List<Person> _crowd = new(), _diners = new();
            static Person _pianist, _cook;
            static Person[] _waiters;

            static void BuildHall()
            {
                _crowd.Clear();
                _diners.Clear();
                var r = _hall = SetRoot("1957 - Hall", HallO);
                var checker = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Repeat };
                checker.SetPixels(new[] { new Color(0.86f, 0.83f, 0.76f), new Color(0.1f, 0.09f, 0.08f), new Color(0.1f, 0.09f, 0.08f), new Color(0.86f, 0.83f, 0.76f) });
                checker.Apply();
                _temp.Add(checker);
                var floor = Mat(Color.white, 0.85f);
                floor.SetTexture("_BaseMap", checker);
                floor.SetTextureScale("_BaseMap", new Vector2(7.5f, 4.5f));
                var wall = Mat(new Color(0.72f, 0.62f, 0.48f), 0.25f);
                var wood = Mat(new Color(0.2f, 0.11f, 0.05f), 0.55f);
                var ceiling = Mat(new Color(0.55f, 0.48f, 0.37f), 0.2f);
                var marble = Mat(new Color(0.85f, 0.82f, 0.76f), 0.75f);
                var glow = Mat(new Color(1f, 0.9f, 0.7f), 0.5f, new Color(1f, 0.82f, 0.55f) * 6f);
                var redCarpet = Mat(new Color(0.42f, 0.04f, 0.05f), 0.15f);
                var cloth = Mat(new Color(0.95f, 0.94f, 0.9f), 0.2f);
                var pianoBlack = Mat(new Color(0.015f, 0.015f, 0.015f), 0.92f);
                var keys = Mat(new Color(0.95f, 0.93f, 0.86f), 0.6f);
                var plant = Mat(new Color(0.08f, 0.2f, 0.08f), 0.3f);
                var kitchen = Mat(Color.white, 0.4f, new Color(1f, 0.95f, 0.85f) * 3.5f);

                Bx(r, new Vector3(0f, -0.05f, 2f), new Vector3(30f, 0.1f, 18f), floor, "Sol en marbre");
                Bx(r, new Vector3(0f, 4f, 11f), new Vector3(30f, 8f, 0.4f), wall, "Mur du fond");
                Bx(r, new Vector3(-15f, 4f, 2f), new Vector3(0.4f, 8f, 18f), wall, "Mur gauche");
                Bx(r, new Vector3(15f, 4f, 2f), new Vector3(0.4f, 8f, 18f), wall, "Mur droit");
                Bx(r, new Vector3(0f, 8.1f, 2f), new Vector3(30f, 0.3f, 18f), ceiling, "Plafond");
                Bx(r, new Vector3(0f, 0.6f, 10.75f), new Vector3(30f, 1.2f, 0.12f), wood, "Lambris");
                Bx(r, new Vector3(-14.75f, 0.6f, 2f), new Vector3(0.12f, 1.2f, 18f), wood, "Lambris");
                Bx(r, new Vector3(14.75f, 0.6f, 2f), new Vector3(0.12f, 1.2f, 18f), wood, "Lambris");
                Bx(r, new Vector3(0f, 7.8f, 10.7f), new Vector3(30f, 0.3f, 0.3f), _gold, "Corniche");
                for (float x = -12f; x <= 12.1f; x += 4f)
                {
                    Bx(r, new Vector3(x, 4f, 10.72f), new Vector3(0.5f, 8f, 0.25f), marble, "Pilastre");
                    Bx(r, new Vector3(x, 7.3f, 10.6f), new Vector3(0.7f, 0.4f, 0.35f), _gold, "Chapiteau");
                }
                foreach (var (x, z) in new[] { (-5f, 0.5f), (5f, 0.5f), (-5f, 6f), (5f, 6f) })
                {
                    Bx(r, new Vector3(x, 4f, z), new Vector3(0.8f, 4f, 0.8f), marble, "Colonne", null, PrimitiveType.Cylinder);
                    Bx(r, new Vector3(x, 7.75f, z), new Vector3(1.1f, 0.5f, 1.1f), _gold, "Chapiteau");
                    Bx(r, new Vector3(x, 0.2f, z), new Vector3(1.1f, 0.4f, 1.1f), marble, "Base");
                }
                // Grand escalier au fond.
                for (int i = 0; i < 12; i++)
                {
                    float y = (i + 1) * 0.25f;
                    Bx(r, new Vector3(0f, y / 2f, 6.6f + i * 0.33f), new Vector3(5f, y, 0.33f), marble, "Marche");
                    Bx(r, new Vector3(0f, y + 0.005f, 6.6f + i * 0.33f), new Vector3(2.4f, 0.012f, 0.33f), redCarpet, "Tapis");
                }
                foreach (float x in new[] { -2.5f, 2.5f })
                    Bx(r, new Vector3(x, 2.4f, 8.4f), new Vector3(0.08f, 0.08f, 4.6f), _gold, "Rampe", new Vector3(-37f, 0f, 0f));
                // Lustres.
                foreach (float x in new[] { -6f, 6f })
                {
                    Bx(r, new Vector3(x, 6.3f, 3f), Vector3.one * 0.6f, glow, "Lustre", null, PrimitiveType.Sphere);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * Mathf.PI * 2f / 10f;
                        Bx(r, new Vector3(x + Mathf.Cos(a) * 0.95f, 6.05f, 3f + Mathf.Sin(a) * 0.95f), Vector3.one * 0.17f, glow, "Bougie", null, PrimitiveType.Sphere);
                    }
                    Bx(r, new Vector3(x, 6.05f, 3f), new Vector3(1.9f, 0.04f, 1.9f), _gold, "Couronne", null, PrimitiveType.Cylinder);
                    Bx(r, new Vector3(x, 7.2f, 3f), new Vector3(0.05f, 0.9f, 0.05f), _gold, "Chaîne", null, PrimitiveType.Cylinder);
                    PointLight(r, "Lustre", new Vector3(x, 5.7f, 3f), new Color(1f, 0.8f, 0.55f), 11f, 20f, x < 0f);
                }
                foreach (float x in new[] { -10f, -6.5f, 6.5f, 10f })
                {
                    Bx(r, new Vector3(x, 3.2f, 10.65f), Vector3.one * 0.18f, glow, "Applique", null, PrimitiveType.Sphere);
                    PointLight(r, "Applique", new Vector3(x, 3.1f, 10.2f), new Color(1f, 0.78f, 0.5f), 1.6f, 4.5f, false);
                }
                Bx(r, new Vector3(-10f, 0.55f, 7.6f), new Vector3(4f, 1.1f, 1f), wood, "Réception");
                Bx(r, new Vector3(-10f, 1.13f, 7.6f), new Vector3(4.1f, 0.06f, 1.1f), marble, "Comptoir");
                Bx(r, new Vector3(-10f, 2.2f, 10.7f), new Vector3(2.6f, 1.6f, 0.1f), wood, "Tableau des clés");
                for (int i = 0; i < 18; i++)
                    Bx(r, new Vector3(-11.1f + (i % 6) * 0.44f, 1.75f + (i / 6) * 0.45f, 10.62f), new Vector3(0.05f, 0.12f, 0.02f), _gold, "Clé");
                foreach (float x in new[] { -13.4f, 13.4f })
                {
                    Bx(r, new Vector3(x, 0.4f, 9.2f), new Vector3(0.7f, 0.4f, 0.7f), _gold, "Pot", null, PrimitiveType.Cylinder);
                    Bx(r, new Vector3(x, 1.4f, 9.2f), new Vector3(1.2f, 1.6f, 1.2f), plant, "Palmier", null, PrimitiveType.Sphere);
                }

                // Le piano à queue.
                Bx(r, new Vector3(-9f, 0.86f, 1.6f), new Vector3(1.5f, 0.34f, 2f), pianoBlack, "Piano");
                Bx(r, new Vector3(-9.35f, 1.45f, 1.7f), new Vector3(1.4f, 0.03f, 1.85f), pianoBlack, "Couvercle", new Vector3(0f, 0f, -38f));
                foreach (var (x, z) in new[] { (-9.6f, 0.8f), (-8.4f, 0.8f), (-9f, 2.4f) })
                    Bx(r, new Vector3(x, 0.35f, z), new Vector3(0.12f, 0.35f, 0.12f), pianoBlack, "Pied", null, PrimitiveType.Cylinder);
                Bx(r, new Vector3(-9f, 0.92f, 0.5f), new Vector3(1.3f, 0.06f, 0.22f), keys, "Clavier");
                for (int i = 0; i < 26; i++)
                    if (i % 7 != 2 && i % 7 != 6)
                        Bx(r, new Vector3(-9.6f + i * 0.048f, 0.96f, 0.53f), new Vector3(0.022f, 0.025f, 0.12f), pianoBlack, "Touche noire");
                Bx(r, new Vector3(-9f, 1.15f, 0.65f), new Vector3(0.7f, 0.3f, 0.02f), pianoBlack, "Pupitre", new Vector3(-15f, 0f, 0f));
                Bx(r, new Vector3(-9f, 0.46f, -0.25f), new Vector3(0.9f, 0.07f, 0.38f), pianoBlack, "Banc");
                PointLight(r, "Lampe du piano", new Vector3(-8.6f, 1.6f, 0.3f), new Color(1f, 0.82f, 0.55f), 1.6f, 3.5f, false);
                _pianist = MakePerson(r, "Pianiste", Kind.Pianiste, new Vector3(-9f, -0.43f, -0.33f), 0f, 400);

                // Les invités, par petits groupes.
                var rng = new System.Random(19);
                var groups = new[] { new Vector3(-3f, 0f, -1f), new Vector3(1.5f, 0f, 0.3f), new Vector3(-1.2f, 0f, 3.4f), new Vector3(2.8f, 0f, 4.4f), new Vector3(-4f, 0f, 5.6f), new Vector3(-6.5f, 0f, 2f) };
                int seed = 500;
                foreach (var g in groups)
                {
                    int n = 2 + rng.Next(2);
                    float a0 = (float)rng.NextDouble() * 6.28f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = a0 + i * Mathf.PI * 2f / n;
                        var pos = g + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.6f;
                        float yaw = Mathf.Atan2(g.x - pos.x, g.z - pos.z) * Mathf.Rad2Deg;
                        var p = MakePerson(r, "Invité", (seed % 2 == 0) ? Kind.Homme : Kind.Femme, pos, yaw, seed++);
                        if (rng.NextDouble() < 0.6) p.glass = Glass(p);
                        _crowd.Add(p);
                    }
                }

                // Le restaurant.
                foreach (var t in new[] { new Vector3(9f, 0f, 0f), new Vector3(12.2f, 0f, 0.6f), new Vector3(9.4f, 0f, 3.6f), new Vector3(12.5f, 0f, 4.6f) })
                {
                    Bx(r, t + new Vector3(0f, 0.38f, 0f), new Vector3(1.2f, 0.38f, 1.2f), cloth, "Nappe", null, PrimitiveType.Cylinder);
                    Bx(r, t + new Vector3(0f, 0.86f, 0f), new Vector3(0.04f, 0.08f, 0.04f), cloth, "Bougie", null, PrimitiveType.Cylinder);
                    Bx(r, t + new Vector3(0f, 0.97f, 0f), new Vector3(0.035f, 0.06f, 0.035f), glow, "Flamme", null, PrimitiveType.Sphere);
                    PointLight(r, "Bougie", t + new Vector3(0f, 1.05f, 0f), new Color(1f, 0.7f, 0.4f), 0.9f, 2.6f, false);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Bx(r, t + new Vector3(side * 0.32f, 0.77f, 0f), new Vector3(0.24f, 0.012f, 0.24f), cloth, "Assiette", null, PrimitiveType.Cylinder);
                        Bx(r, t + new Vector3(side * 0.9f, 0.45f, 0f), new Vector3(0.5f, 0.06f, 0.5f), wood, "Chaise");
                        Bx(r, t + new Vector3(side * 1.12f, 0.85f, 0f), new Vector3(0.06f, 0.8f, 0.5f), wood, "Dossier");
                        var d = MakePerson(r, "Dîneur", (seed % 2 == 0) ? Kind.Homme : Kind.Femme, t + new Vector3(side * 0.95f, -0.43f, 0f), side < 0f ? 90f : -90f, seed++);
                        _diners.Add(d);
                    }
                }
                // La porte des cuisines, en plein service.
                Bx(r, new Vector3(11.5f, 1.3f, 10.76f), new Vector3(1.8f, 2.6f, 0.06f), kitchen, "Cuisines (porte ouverte)");
                PointLight(r, "Cuisines", new Vector3(11.5f, 1.6f, 9.9f), new Color(1f, 0.95f, 0.85f), 4f, 6f, false);
                _cook = MakePerson(r, "Cuisinier", Kind.Cuisinier, new Vector3(11.2f, 0f, 10.25f), 160f, 450);
                _waiters = new[]
                {
                    MakePerson(r, "Serveur", Kind.Serveur, Vector3.zero, 90f, 460),
                    MakePerson(r, "Serveur", Kind.Serveur, Vector3.zero, -90f, 461),
                };
                foreach (var w in _waiters)
                {
                    var tray = new GameObject("Plateau").transform;
                    tray.SetParent(w.rig.torso, false);
                    tray.localPosition = new Vector3(0f, 0.28f, 0.5f);
                    Visual(PrimitiveType.Cylinder, "Plateau", tray, Vector3.zero, new Vector3(0.45f, 0.01f, 0.45f), _gold);
                    for (int i = 0; i < 4; i++)
                        Visual(PrimitiveType.Cylinder, "Coupe", tray, new Vector3(Mathf.Cos(i * 1.57f) * 0.12f, 0.06f, Mathf.Sin(i * 1.57f) * 0.12f), new Vector3(0.05f, 0.05f, 0.05f), _glassMat);
                    w.tool = tray;
                }
            }

            static void UpdateHall(float T)
            {
                float time = T;
                foreach (var p in _crowd)
                {
                    Stand(p, time);
                    if (p.glass != null) Drink(p, time);
                    else
                    {
                        float talk = Mathf.Max(0f, Mathf.Sin(time * 0.5f + p.seed * 3f));
                        Bone(p.rig.shoulderL, -25f * talk, 0f, -10f * talk);
                        Bone(p.rig.elbowL, -60f * talk + Mathf.Sin(time * 3f + p.seed) * 8f * talk);
                    }
                }
                // Le pianiste : mains sur le clavier, le buste qui suit la musique.
                Sit(_pianist);
                Bone(_pianist.rig.torso, 10f + Mathf.Sin(time * 2.2f) * 3f, Mathf.Sin(time * 1.1f) * 5f);
                Bone(_pianist.rig.head, 18f + Mathf.Sin(time * 2.2f + 0.5f) * 4f, Mathf.Sin(time * 0.7f) * 8f);
                Bone(_pianist.rig.shoulderL, -44f + Mathf.Sin(time * 7f) * 4f, 0f, -4f + Mathf.Sin(time * 2.3f) * 6f);
                Bone(_pianist.rig.shoulderR, -44f + Mathf.Sin(time * 8f + 1f) * 4f, 0f, 4f + Mathf.Sin(time * 2.9f) * 6f);
                Bone(_pianist.rig.elbowL, -48f + Mathf.Sin(time * 11f) * 6f);
                Bone(_pianist.rig.elbowR, -48f + Mathf.Sin(time * 12f + 2f) * 6f);
                foreach (var d in _diners)
                {
                    Sit(d);
                    float k = (Mathf.Sin(time * 0.9f + d.seed) + 1f) * 0.5f;
                    Bone(d.rig.shoulderR, -30f - 35f * k, 0f, 10f);
                    Bone(d.rig.elbowR, -60f - 65f * k);
                    Bone(d.rig.head, 8f, Mathf.Sin(time * 0.3f + d.seed) * 25f);
                }
                Stand(_cook, time, 10f);
                Bone(_cook.rig.shoulderR, -60f, 0f, 10f);
                Bone(_cook.rig.elbowR, -40f);
                float s5 = T - Start("restaurant");
                float d0 = 1.35f * (s5 + 1.5f), d1 = 1.2f * (s5 + 0.5f);
                Walk(_waiters[0], new Vector3(4f + d0, 0f, 1.9f), 90f, d0);
                Walk(_waiters[1], new Vector3(13.6f - d1, 0f, 6.2f), -90f, d1);
                foreach (var w in _waiters)
                {
                    Bone(w.rig.shoulderL, -45f, 0f, -5f);
                    Bone(w.rig.shoulderR, -45f, 0f, 5f);
                    Bone(w.rig.elbowL, -55f);
                    Bone(w.rig.elbowR, -55f);
                    w.tool.localRotation = Quaternion.Inverse(w.rig.torso.localRotation);
                }
            }

            // ==================================================================
            // Décor 3 : le bureau de Valcourt et la porte murée
            // ==================================================================

            static Transform _office, _panel;
            static Person _valcourt;
            static Light _deskLamp, _cold;
            static Material _shade, _crack;
            static readonly List<Transform> _plaster = new();
            static readonly List<Vector3> _plasterHome = new();
            static readonly List<float> _plasterFall = new();
            static ParticleSystem _dust, _breath;

            static void BuildOffice()
            {
                _plaster.Clear(); _plasterHome.Clear(); _plasterFall.Clear();
                var r = _office = SetRoot("1957 - Bureau de Valcourt", OfficeO);
                var parquet = Mat(new Color(0.26f, 0.14f, 0.07f), 0.6f);
                var woodDark = Mat(new Color(0.15f, 0.08f, 0.04f), 0.45f);
                var panelMat = Mat(new Color(0.23f, 0.12f, 0.06f), 0.55f);
                var ceiling = Mat(new Color(0.4f, 0.36f, 0.3f), 0.2f);
                var stoneDark = Mat(new Color(0.12f, 0.11f, 0.1f), 0.1f);
                var mortar = Mat(new Color(0.45f, 0.42f, 0.38f), 0.05f);
                var leather = Mat(new Color(0.2f, 0.06f, 0.04f), 0.45f);
                var night = Mat(new Color(0.03f, 0.04f, 0.07f), 0.95f, new Color(0.04f, 0.06f, 0.12f));
                var partyGlow = Mat(new Color(0.5f, 0.3f, 0.15f), 0.5f, new Color(1f, 0.6f, 0.3f) * 0.8f);
                var paper = Mat(new Color(0.9f, 0.87f, 0.78f), 0.2f);
                var painting = Mat(new Color(0.12f, 0.09f, 0.06f), 0.4f);
                _shade = Mat(new Color(0.05f, 0.35f, 0.15f), 0.7f, new Color(0.2f, 0.9f, 0.4f) * 1.2f);
                _crack = Mat(new Color(0.1f, 0.12f, 0.15f), 0.2f, Color.black);

                Bx(r, new Vector3(0f, -0.05f, 0.5f), new Vector3(7f, 0.1f, 6f), parquet, "Parquet");
                Bx(r, new Vector3(0f, 3.45f, 0.5f), new Vector3(7f, 0.1f, 6f), ceiling, "Plafond");
                Bx(r, new Vector3(-3.1f, 1.7f, 0.5f), new Vector3(0.2f, 3.4f, 6f), woodDark, "Mur gauche");
                Bx(r, new Vector3(3.1f, 1.7f, 0.5f), new Vector3(0.2f, 3.4f, 6f), woodDark, "Mur droit");
                Bx(r, new Vector3(0f, 1.7f, -2.6f), new Vector3(7f, 3.4f, 0.2f), woodDark, "Mur de la porte");
                Bx(r, new Vector3(-1f, 1.7f, 3.1f), new Vector3(4f, 3.4f, 0.2f), woodDark, "Mur du fond");
                Bx(r, new Vector3(2.6f, 1.7f, 3.1f), new Vector3(0.8f, 3.4f, 0.2f), woodDark, "Mur du fond");
                Bx(r, new Vector3(1.6f, 2.9f, 3.1f), new Vector3(1.2f, 1f, 0.2f), woodDark, "Mur du fond");
                Bx(r, new Vector3(0f, 3.3f, 2.95f), new Vector3(6f, 0.12f, 0.12f), panelMat, "Corniche");
                foreach (float x in new[] { -2.4f, 0.2f })
                {
                    Bx(r, new Vector3(x, 1.25f, 2.98f), new Vector3(1.0f, 2.2f, 0.04f), panelMat, "Boiserie");
                    Bx(r, new Vector3(x, 1.25f, 2.965f), new Vector3(0.8f, 2.0f, 0.02f), woodDark, "Moulure");
                }
                // Le tableau (Valcourt jeune ?) et la fenêtre sur la fête.
                Bx(r, new Vector3(-1.1f, 1.9f, 2.98f), new Vector3(0.8f, 1f, 0.04f), _gold, "Cadre");
                Bx(r, new Vector3(-1.1f, 1.9f, 2.955f), new Vector3(0.66f, 0.86f, 0.02f), painting, "Portrait");
                Bx(r, new Vector3(-2.99f, 1.85f, 0.6f), new Vector3(0.04f, 1.8f, 1.3f), night, "Fenêtre");
                Bx(r, new Vector3(-2.985f, 1.05f, 0.6f), new Vector3(0.03f, 0.22f, 1.3f), partyGlow, "Lumières de la fête");
                Bx(r, new Vector3(-2.97f, 1.85f, 0.6f), new Vector3(0.03f, 1.8f, 0.05f), woodDark, "Croisillon");
                Bx(r, new Vector3(-2.97f, 2.1f, 0.6f), new Vector3(0.03f, 0.05f, 1.3f), woodDark, "Croisillon");
                PointLight(r, "Lueur de la fête", new Vector3(-2.6f, 1.1f, 0.6f), new Color(1f, 0.65f, 0.35f), 0.8f, 3f, false);
                // Bibliothèque.
                Bx(r, new Vector3(2.8f, 1.2f, 0f), new Vector3(0.4f, 2.4f, 2.2f), woodDark, "Bibliothèque");
                var books = new System.Random(3);
                for (int shelf = 0; shelf < 5; shelf++)
                    for (float z = -1f; z < 1f;)
                    {
                        float w = 0.04f + (float)books.NextDouble() * 0.05f;
                        float h = 0.25f + (float)books.NextDouble() * 0.12f;
                        Bx(r, new Vector3(2.58f, 0.15f + shelf * 0.46f + h / 2f, z + w / 2f), new Vector3(0.22f, h, w), Mat(Color.HSVToRGB((float)books.NextDouble(), 0.5f, 0.25f), 0.3f), "Livre");
                        z += w + 0.005f;
                    }

                // La boiserie qui glisse.
                _panel = Pivot(r, "Boiserie secrète", new Vector3(1.6f, 0f, 2.95f), 0f);
                Bx(_panel, new Vector3(0f, 1.25f, 0f), new Vector3(1.2f, 2.42f, 0.06f), woodDark, "Panneau");
                Bx(_panel, new Vector3(0f, 1.25f, -0.03f), new Vector3(1.0f, 2.2f, 0.04f), panelMat, "Boiserie");
                Bx(_panel, new Vector3(0f, 1.25f, -0.045f), new Vector3(0.8f, 2.0f, 0.02f), woodDark, "Moulure");

                // Derrière : une porte murée, briques et plâtre.
                Bx(r, new Vector3(0.95f, 1.2f, 3.45f), new Vector3(0.1f, 2.4f, 0.7f), stoneDark, "Embrasure");
                Bx(r, new Vector3(2.25f, 1.2f, 3.45f), new Vector3(0.1f, 2.4f, 0.7f), stoneDark, "Embrasure");
                Bx(r, new Vector3(1.6f, 2.45f, 3.45f), new Vector3(1.4f, 0.1f, 0.7f), stoneDark, "Linteau");
                Bx(r, new Vector3(1.6f, 1.2f, 3.3f), new Vector3(1.2f, 2.4f, 0.05f), mortar, "Mortier");
                var bricks = new[] { Mat(new Color(0.42f, 0.17f, 0.1f), 0.15f), Mat(new Color(0.36f, 0.14f, 0.08f), 0.15f), Mat(new Color(0.48f, 0.22f, 0.13f), 0.15f) };
                var brng = new System.Random(11);
                for (int i = 0; i < 26; i++)
                {
                    float y = 0.05f + i * 0.092f;
                    float offset = (i % 2) * 0.12f;
                    for (float x0 = 1.0f - offset; x0 < 2.2f; x0 += 0.245f)
                    {
                        float a = Mathf.Max(x0, 1.0f), b = Mathf.Min(x0 + 0.235f, 2.2f);
                        if (b - a < 0.03f) continue;
                        Bx(r, new Vector3((a + b) / 2f, y, 3.22f), new Vector3(b - a, 0.085f, 0.1f), bricks[brng.Next(bricks.Length)], "Brique");
                    }
                }
                // Les fissures d'où vient la lumière froide.
                var crng = new System.Random(5);
                for (int i = 0; i < 16; i++)
                {
                    float x = 1.2f + (float)crng.NextDouble() * 0.8f, y = 0.6f + (float)crng.NextDouble() * 1.4f;
                    bool vertical = crng.NextDouble() < 0.4;
                    Bx(r, new Vector3(x, y, 3.165f), vertical ? new Vector3(0.012f, 0.2f + (float)crng.NextDouble() * 0.2f, 0.006f) : new Vector3(0.18f + (float)crng.NextDouble() * 0.25f, 0.012f, 0.006f), _crack, "Fissure");
                }
                // Gris moyen, en petits éclats irréguliers (de grandes plaques blanches ressemblaient à des feuilles de papier).
                var plasterMats = new[] { Mat(new Color(0.25f, 0.235f, 0.21f), 0f), Mat(new Color(0.21f, 0.2f, 0.18f), 0f), Mat(new Color(0.28f, 0.265f, 0.24f), 0f) };
                var center = new Vector2(1.55f, 1.35f);
                for (int i = 0; i < 10; i++)
                    for (int j = 0; j < 20; j++)
                    {
                        var pos = new Vector3(1.06f + i * 0.12f, 0.07f + j * 0.12f, 3.145f + (i * 3 + j * 5) % 4 * 0.0015f);
                        var go = Bx(r, pos, new Vector3(0.128f, 0.128f, 0.03f), plasterMats[(i * 5 + j * 3) % 3], "Plâtre");
                        float dist = Vector2.Distance(new Vector2(pos.x, pos.y), center);
                        _plaster.Add(go.transform);
                        _plasterHome.Add(pos);
                        _plasterFall.Add(dist < 0.62f + (i * 7 + j * 11) % 5 * 0.04f ? 0.5f + dist * 5.2f + (i * 7 + j * 3) % 5 * 0.16f : 999f);
                    }

                // Bureau, lampe de banquier, fauteuil.
                Bx(r, new Vector3(-0.6f, 0.76f, 0.2f), new Vector3(1.9f, 0.06f, 0.95f), panelMat, "Bureau");
                Bx(r, new Vector3(-1.45f, 0.38f, 0.2f), new Vector3(0.12f, 0.75f, 0.9f), woodDark, "Caisson");
                Bx(r, new Vector3(0.25f, 0.38f, 0.2f), new Vector3(0.12f, 0.75f, 0.9f), woodDark, "Caisson");
                Bx(r, new Vector3(-0.6f, 0.45f, 0.62f), new Vector3(1.7f, 0.6f, 0.05f), woodDark, "Façade du bureau");
                Bx(r, new Vector3(-1.1f, 0.805f, 0.45f), new Vector3(0.18f, 0.03f, 0.12f), _gold, "Pied de lampe");
                Bx(r, new Vector3(-1.1f, 0.95f, 0.45f), new Vector3(0.02f, 0.13f, 0.02f), _gold, "Tige", null, PrimitiveType.Cylinder);
                Bx(r, new Vector3(-1.1f, 1.1f, 0.4f), new Vector3(0.16f, 0.2f, 0.16f), _shade, "Abat-jour", new Vector3(0f, 0f, 90f), PrimitiveType.Cylinder);
                _deskLamp = PointLight(r, "Lampe de bureau", new Vector3(-1.1f, 0.98f, 0.38f), new Color(1f, 0.82f, 0.55f), 3.2f, 7f, true);
                Bx(r, new Vector3(-0.05f, 0.8f, 0.2f), new Vector3(0.3f, 0.01f, 0.4f), paper, "Papiers", new Vector3(0f, 12f, 0f));
                SecretFile(r, paper);
                Bx(r, new Vector3(0.0f, 0.83f, 0.4f), new Vector3(0.22f, 0.08f, 0.16f), _shoes, "Téléphone");
                Bx(r, new Vector3(0.75f, 0.45f, -0.95f), new Vector3(0.6f, 0.1f, 0.55f), leather, "Fauteuil", new Vector3(0f, -35f, 0f));
                Bx(r, new Vector3(0.91f, 0.85f, -1.18f), new Vector3(0.6f, 0.75f, 0.1f), leather, "Dossier du fauteuil", new Vector3(0f, -35f, 0f));
                PointLight(r, "Applique", new Vector3(-2.8f, 2.4f, -1.8f), new Color(1f, 0.75f, 0.5f), 0.7f, 4f, false);
                PointLight(r, "Applique (boiserie)", new Vector3(0.6f, 2.5f, 2.4f), new Color(1f, 0.75f, 0.5f), 1.2f, 4.5f, false);

                _cold = PointLight(r, "Lumière froide", new Vector3(1.6f, 1.35f, 3.0f), new Color(0.55f, 0.72f, 1f), 0f, 4.5f, false);
                _valcourt = MakePerson(r, "Valcourt", Kind.Valcourt, new Vector3(-2.3f, 0f, 0.8f), -90f, 777);
                _valcourt.glass = Glass(_valcourt);
                var opener = new GameObject("Coupe-papier").transform;
                opener.SetParent(_valcourt.rig.elbowR, false);
                opener.localPosition = new Vector3(0f, -0.33f, 0.06f);
                Visual(PrimitiveType.Cube, "Lame", opener, new Vector3(0f, -0.06f, 0.06f), new Vector3(0.015f, 0.02f, 0.2f), Mat(new Color(0.8f, 0.8f, 0.82f), 0.95f), new Vector3(20f, 0f, 0f));
                _valcourt.tool = opener;

                _dust = Particles(r, "Poussière de plâtre", new Vector3(1.6f, 1.35f, 3.05f), new Vector3(0.6f, 0.8f, 0.05f), _smokeMat, 110f, 2.5f,
                    new Vector2(0.015f, 0.09f), new Color(0.85f, 0.82f, 0.75f, 0.8f), new Color(0.7f, 0.68f, 0.62f, 0.6f), new Vector3(0f, -0.25f, -0.1f), 0.08f, 21, 400);
                _breath = Particles(r, "Souffle froid", new Vector3(1.6f, 1.3f, 3.05f), new Vector3(0.7f, 1.2f, 0.05f), _smokeMat, 140f, 2.2f,
                    new Vector2(0.06f, 0.18f), new Color(0.75f, 0.85f, 1f, 0.22f), new Color(0.6f, 0.7f, 0.9f, 0.12f), new Vector3(0f, 0.05f, -1.3f), 0f, 22, 500);
            }

            /// <summary>Le dossier « SECRET » sur le bureau : chemise kraft, tampon rouge, plan du théâtre qui dépasse.</summary>
            static void SecretFile(Transform r, Material paper)
            {
                var kraft = Mat(new Color(0.72f, 0.57f, 0.33f), 0.15f);
                var red = Mat(new Color(0.6f, 0.06f, 0.04f), 0.2f);
                var ink = Mat(new Color(0.08f, 0.08f, 0.12f), 0.2f);
                Bx(r, new Vector3(-0.42f, 0.797f, 0.14f), new Vector3(0.3f, 0.006f, 0.42f), paper, "Plan du théâtre", new Vector3(0f, -24f, 0f));
                for (int i = 0; i < 5; i++)
                    Bx(r, new Vector3(-0.3f + i * 0.012f, 0.801f, 0.28f + i * 0.005f), new Vector3(0.002f, 0.002f, 0.12f), ink, "Trait du plan", new Vector3(0f, -24f + i * 9f, 0f));
                Bx(r, new Vector3(-0.5f, 0.8f, 0.04f), new Vector3(0.44f, 0.012f, 0.32f), kraft, "Dossier");
                Bx(r, new Vector3(-0.5f, 0.807f, 0.065f), new Vector3(0.25f, 0.002f, 0.004f), red, "Tampon (haut)");
                Bx(r, new Vector3(-0.5f, 0.807f, 0.005f), new Vector3(0.25f, 0.002f, 0.004f), red, "Tampon (bas)");
                Bx(r, new Vector3(-0.373f, 0.807f, 0.035f), new Vector3(0.004f, 0.002f, 0.064f), red, "Tampon (côté)");
                Bx(r, new Vector3(-0.627f, 0.807f, 0.035f), new Vector3(0.004f, 0.002f, 0.064f), red, "Tampon (côté)");
                var stamp = MakeText(r, "SECRET", new Vector3(-0.5f, 0.808f, 0.035f), 0.05f, new Color(0.4f, 0.02f, 0.01f), FontStyle.Bold);
                stamp.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
                var label = MakeText(r, "DOSSIER N° 13 — SOUS LA SCÈNE", new Vector3(-0.5f, 0.808f, -0.06f), 0.017f, new Color(0.1f, 0.08f, 0.06f), FontStyle.Normal);
                label.transform.localRotation = Quaternion.Euler(90f, 180f, 0f);
                Bx(r, new Vector3(-0.5f, 0.807f, -0.1f), new Vector3(0.006f, 0.003f, 0.06f), red, "Ficelle");
            }

            static void UpdateOffice(float T)
            {
                var v = _valcourt;
                var desk = new Vector3(-0.5f, 0f, -0.52f);
                var corner = new Vector3(0.8f, 0f, -0.3f);
                var wall = new Vector3(1.6f, 0f, 2.52f);
                const float speed = 1.3f;
                float walkStart = T7 + 0.2f;
                float leg1 = Vector3.Distance(desk, corner), leg2 = Vector3.Distance(corner, wall);
                float arrive = walkStart + (leg1 + leg2) / speed;
                v.glass.gameObject.SetActive(false);
                v.tool.gameObject.SetActive(T >= T8);
                if (T < walkStart)
                {
                    // Penché sur le dossier secret, les mains à plat ; puis il relève la tête vers le mur.
                    v.root.localPosition = desk;
                    v.root.localRotation = Quaternion.identity;
                    Stand(v, T, 0f);
                    float look = Mathf.SmoothStep(0f, 1f, (T - (T7 - 1.2f)) / 0.8f);
                    float tap = T > Start("dossier") + 1f && T < Start("dossier") + 2.6f ? Mathf.Max(0f, Mathf.Sin(T * 9f)) : 0f;
                    Bone(v.rig.torso, 22f * (1f - 0.6f * look), 0f);
                    Bone(v.rig.head, Mathf.Lerp(30f, -2f, look), 45f * look);
                    Bone(v.rig.shoulderL, -38f, 0f, -6f);
                    Bone(v.rig.elbowL, -28f);
                    Bone(v.rig.shoulderR, -42f - 6f * tap, 0f, 6f);
                    Bone(v.rig.elbowR, -32f - 10f * tap);
                }
                else if (T < arrive)
                {
                    float d = (T - walkStart) * speed;
                    Vector3 pos, dir;
                    if (d < leg1) { pos = Vector3.Lerp(desk, corner, d / leg1); dir = corner - desk; }
                    else { pos = Vector3.Lerp(corner, wall, (d - leg1) / leg2); dir = wall - corner; }
                    float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    float endTurn = Mathf.SmoothStep(0f, 1f, (T - (arrive - 0.6f)) / 0.6f);
                    Walk(v, pos, Mathf.LerpAngle(yaw, 0f, endTurn), d);
                }
                else
                {
                    v.root.localPosition = wall;
                    v.root.localRotation = Quaternion.identity;
                    Stand(v, T, 0f);
                    float push0 = T7 + 4.4f, push1 = T7 + 7.2f;
                    if (T < push0)
                    {
                        // Il tâte la boiserie : elle sonne creux.
                        float k = Mathf.SmoothStep(0f, 1f, (T - (T7 + 3.5f)) / 0.4f);
                        Bone(v.rig.shoulderR, -75f * k, 0f, 8f);
                        Bone(v.rig.elbowR, -25f * k + Mathf.Max(0f, Mathf.Sin(T * 14f)) * 12f * k);
                        Bone(v.rig.head, 6f, -8f);
                    }
                    else if (T < T8)
                    {
                        float k = Mathf.Clamp01((T - push0) / 0.4f) * (1f - Mathf.SmoothStep(0f, 1f, (T - push1) / 0.6f));
                        Bone(v.rig.shoulderR, -80f * k, 0f, 18f * k);
                        Bone(v.rig.elbowR, -15f * k);
                        Bone(v.rig.shoulderL, -70f * k, 0f, -5f);
                        Bone(v.rig.elbowL, -20f * k);
                        Bone(v.rig.torso, 6f * k, 10f * k);
                        Bone(v.rig.head, 4f, 0f);
                    }
                    else if (T < T9)
                    {
                        // Il gratte le plâtre au coupe-papier, la main gauche à plat sur le mur.
                        float scrape = T < T8 + 5.4f ? 1f : 0f;
                        Bone(v.rig.torso, 8f);
                        Bone(v.rig.shoulderL, -72f, 0f, -12f);
                        Bone(v.rig.elbowL, -18f);
                        Bone(v.rig.shoulderR, -70f + Mathf.Sin(T * 9f) * 14f * scrape, 0f, 14f);
                        Bone(v.rig.elbowR, -38f + Mathf.Sin(T * 9f + 1f) * 16f * scrape);
                        Bone(v.rig.head, 10f, 0f);
                        if (T > T8 + 4.2f) Bone(v.rig.torso, 8f - Mathf.Clamp01((T - T8 - 4.2f) / 0.4f) * 12f); // le souffle froid le fait reculer
                    }
                    else
                    {
                        // Il recule d'un pas, éclairé par la lumière froide... et sourit.
                        v.root.localPosition = wall - new Vector3(0f, 0f, 0.12f);
                        Bone(v.rig.head, -6f - Mathf.SmoothStep(0f, 1f, (T - T9 - 1.5f) / 2f) * 6f, 0f);
                        Bone(v.rig.shoulderR, -8f, 0f, 6f);
                        Bone(v.rig.elbowR, -30f);
                        float smile = Mathf.SmoothStep(0f, 1f, (T - T9 - 1.4f) / 1f);
                        v.lips.localScale = new Vector3(0.055f * (1f + 0.55f * smile), 0.012f * (1f - 0.25f * smile), 0.015f);
                    }
                }
                if (T < T9) v.lips.localScale = new Vector3(0.055f, 0.012f, 0.015f);

                // La boiserie glisse.
                _panel.localPosition = new Vector3(1.6f + 1.2f * Mathf.SmoothStep(0f, 1f, (T - (T7 + 4.6f)) / 2.8f), 0f, 2.95f);

                // Le plâtre tombe, la lumière froide passe par les fissures.
                for (int i = 0; i < _plaster.Count; i++)
                {
                    float fall = T - (T8 + _plasterFall[i]);
                    var home = _plasterHome[i];
                    if (fall <= 0f) { _plaster[i].localPosition = home; _plaster[i].localRotation = Quaternion.identity; continue; }
                    float y = home.y - 4.9f * fall * fall;
                    float z = home.z - 0.35f * fall;
                    if (y < 0.02f) { y = 0.02f + i % 4 * 0.012f; z = home.z - (0.2f + i % 7 * 0.07f) * Mathf.Sqrt(home.y / 4.9f); }
                    _plaster[i].localPosition = new Vector3(home.x, y, z);
                    _plaster[i].localRotation = y <= 0.02f ? Quaternion.Euler(90f, i * 37f, 0f) : Quaternion.Euler(fall * 220f, 0f, fall * 90f * ((i % 2) * 2 - 1));
                }
                float cold = Mathf.Clamp01((T - (T8 + 0.8f)) / 4.5f);
                if (T >= T9) cold = 1f + 0.15f * Mathf.Sin(T * 3f);
                _cold.intensity = cold * 1.8f;
                _crack.SetColor("_EmissionColor", new Color(0.6f, 0.8f, 1f) * (cold * 5f));

                // L'ampoule de la lampe grésille, puis s'éteint.
                float lamp = 1f;
                if (T > T8 + 2.2f)
                {
                    int frame = Mathf.FloorToInt(T * Fps);
                    lamp = Hash(frame) < 0.35f ? 0.1f + Hash(frame + 5) * 0.4f : 1f;
                    if (T > T8 + 4.9f) lamp = 0f;
                }
                _deskLamp.intensity = 3.2f * lamp;
                _shade.SetColor("_EmissionColor", new Color(0.2f, 0.9f, 0.4f) * (1.2f * lamp));

                Sim(_dust, T >= T8 + 0.3f && T < T9 + 2f ? T - (T8 + 0.3f) : -1f);
                Sim(_breath, T >= T8 + 4.2f ? T - (T8 + 4.2f) : -1f, 0.9f);
            }

            // ==================================================================
            // Décor 4 : le théâtre de l'hôtel
            // ==================================================================

            static Transform _theatre, _ropeSnap, _hatFly;
            static Transform[] _curtainL, _curtainR, _battens, _lampsA;
            static Vector3[] _lampsAHome;
            static readonly List<Person> _audience = new(), _runners = new();
            static Person _valcourtStage;
            static CeremonyMasterFigure _master;
            static Light _house, _follow, _work;
            static Light[] _foot, _fireLights, _stageWash;
            static Material _curtainMat, _ropeMat, _workBulb;
            static ParticleSystem[] _ropeFires, _sparks;
            static ParticleSystem _curtainFireL, _curtainFireR, _smoke, _embers, _masterEmbers;
            static Transform _cone;
            static Material _coneMat;

            static void BuildTheatre()
            {
                _audience.Clear(); _runners.Clear();
                var r = _theatre = SetRoot("1957 - Théâtre", TheatreO);
                var stageWood = Mat(new Color(0.2f, 0.12f, 0.07f), 0.45f);
                var carpet = Mat(new Color(0.28f, 0.04f, 0.05f), 0.1f);
                var wallRed = Mat(new Color(0.3f, 0.05f, 0.06f), 0.25f);
                var velvet = Mat(new Color(0.55f, 0.04f, 0.06f), 0.3f);
                var seat = Mat(new Color(0.4f, 0.04f, 0.05f), 0.25f);
                var black = Mat(new Color(0.02f, 0.02f, 0.02f), 0.3f);
                var metal = Mat(new Color(0.05f, 0.05f, 0.05f), 0.55f);
                var backdrop = Mat(new Color(0.1f, 0.12f, 0.2f), 0.1f);
                var footGlow = Mat(Color.white, 0.4f, new Color(1f, 0.82f, 0.55f) * 4f);
                var glow = Mat(new Color(1f, 0.9f, 0.7f), 0.5f, new Color(1f, 0.82f, 0.55f) * 5f);
                var lens = Mat(Color.white, 0.6f, new Color(1f, 0.85f, 0.6f) * 1.1f);
                _curtainMat = Mat(new Color(0.55f, 0.04f, 0.06f), 0.3f, Color.black);
                _ropeMat = Mat(new Color(0.5f, 0.42f, 0.3f), 0.1f, Color.black);
                _workBulb = Mat(Color.white, 0.5f, Color.black);

                // Scène et cadre de scène.
                Bx(r, new Vector3(0f, 0.55f, 5f), new Vector3(20f, 1.1f, 10f), stageWood, "Scène");
                Bx(r, new Vector3(0f, 0.55f, -0.03f), new Vector3(20f, 1.1f, 0.08f), wallRed, "Devant de scène");
                Bx(r, new Vector3(0f, -0.05f, -9f), new Vector3(26f, 0.1f, 18f), carpet, "Sol de la salle");
                Bx(r, new Vector3(-9.75f, 7f, 0.7f), new Vector3(5.5f, 14f, 0.6f), wallRed, "Cadre de scène");
                Bx(r, new Vector3(9.75f, 7f, 0.7f), new Vector3(5.5f, 14f, 0.6f), wallRed, "Cadre de scène");
                Bx(r, new Vector3(0f, 12.25f, 0.7f), new Vector3(14f, 3.5f, 0.6f), wallRed, "Cadre de scène");
                Bx(r, new Vector3(-7.1f, 5.8f, 0.37f), new Vector3(0.3f, 9.4f, 0.15f), _gold, "Dorure");
                Bx(r, new Vector3(7.1f, 5.8f, 0.37f), new Vector3(0.3f, 9.4f, 0.15f), _gold, "Dorure");
                Bx(r, new Vector3(0f, 10.6f, 0.37f), new Vector3(14.5f, 0.3f, 0.15f), _gold, "Dorure");
                Bx(r, new Vector3(0f, 12.4f, 0.37f), new Vector3(3f, 1.4f, 0.12f), _gold, "Blason", null, PrimitiveType.Cylinder);
                Bx(r, new Vector3(0f, 10.0f, 1.05f), new Vector3(14.4f, 1.1f, 0.25f), velvet, "Lambrequin");
                Bx(r, new Vector3(0f, 9.42f, 1.05f), new Vector3(14.4f, 0.08f, 0.27f), _gold, "Frange");
                Bx(r, new Vector3(0f, 8f, 10.2f), new Vector3(26f, 16f, 0.4f), black, "Mur du lointain");
                Bx(r, new Vector3(-10.2f, 8f, 5f), new Vector3(0.4f, 16f, 10.5f), black, "Cage de scène");
                Bx(r, new Vector3(10.2f, 8f, 5f), new Vector3(0.4f, 16f, 10.5f), black, "Cage de scène");
                Bx(r, new Vector3(0f, 16.2f, 5f), new Vector3(20.8f, 0.4f, 10.6f), black, "Gril");
                Bx(r, new Vector3(0f, 5.6f, 9.8f), new Vector3(15f, 9f, 0.1f), backdrop, "Toile de fond");
                for (int i = 0; i < 9; i++)
                    Bx(r, new Vector3(0f, 2.2f, 9.72f), new Vector3(0.18f, 9f, 0.02f), _gold, "Rayon", new Vector3(0f, 0f, -60f + i * 15f));
                Bx(r, new Vector3(0f, 2.2f, 9.7f), new Vector3(2.2f, 2.2f, 0.03f), _gold, "Soleil", new Vector3(90f, 0f, 0f), PrimitiveType.Cylinder);
                foreach (float x in new[] { -5.5f, 5.5f })
                    Bx(r, new Vector3(x, 3.6f, 7.5f), new Vector3(0.7f, 2.5f, 0.7f), Mat(new Color(0.75f, 0.7f, 0.6f), 0.4f), "Colonne de décor", null, PrimitiveType.Cylinder);
                // Micro sur pied.
                Bx(r, new Vector3(0f, 1.85f, 1.75f), new Vector3(0.03f, 0.75f, 0.03f), metal, "Pied de micro", null, PrimitiveType.Cylinder);
                Bx(r, new Vector3(0f, 2.65f, 1.75f), new Vector3(0.08f, 0.13f, 0.06f), Mat(new Color(0.7f, 0.7f, 0.72f), 0.9f), "Micro");

                // Rampe.
                for (float x = -6f; x <= 6.01f; x += 1f)
                {
                    Bx(r, new Vector3(x, 1.16f, 0.22f), new Vector3(0.85f, 0.12f, 0.22f), metal, "Rampe");
                    Bx(r, new Vector3(x, 1.2f, 0.34f), new Vector3(0.7f, 0.04f, 0.04f), footGlow, "Rampe (lampes)");
                }
                _foot = new[]
                {
                    PointLight(r, "Rampe", new Vector3(-5f, 1.4f, 0.6f), new Color(1f, 0.8f, 0.55f), 0f, 6f, false),
                    PointLight(r, "Rampe", new Vector3(0f, 1.4f, 0.6f), new Color(1f, 0.8f, 0.55f), 0f, 6f, false),
                    PointLight(r, "Rampe", new Vector3(5f, 1.4f, 0.6f), new Color(1f, 0.8f, 0.55f), 0f, 6f, false),
                };

                // Rideau : deux moitiés de 15 plis.
                _curtainL = new Transform[15];
                _curtainR = new Transform[15];
                for (int i = 0; i < 15; i++)
                {
                    _curtainL[i] = Visual(PrimitiveType.Cylinder, "Rideau", r, Vector3.zero, new Vector3(0.62f, 4.7f, 0.3f), _curtainMat).transform;
                    _curtainR[i] = Visual(PrimitiveType.Cylinder, "Rideau", r, Vector3.zero, new Vector3(0.62f, 4.7f, 0.3f), _curtainMat).transform;
                }

                // Cintres : trois perches avec leurs projecteurs, les cordes, la passerelle.
                _battens = new Transform[3];
                _lampsA = new Transform[5];
                _lampsAHome = new Vector3[5];
                float[] battenZ = { 2.5f, 4.5f, 6.5f };
                for (int b = 0; b < 3; b++)
                {
                    var bt = _battens[b] = Pivot(r, "Perche", new Vector3(-7f, 9.3f, battenZ[b]), 0f);
                    Visual(PrimitiveType.Cylinder, "Tube", bt, new Vector3(7f, 0f, 0f), new Vector3(0.08f, 7f, 0.08f), metal, new Vector3(0f, 0f, 90f));
                    for (int j = 0; j < 5; j++)
                    {
                        var lamp = new GameObject("Projecteur").transform;
                        lamp.SetParent(bt, false);
                        lamp.localPosition = new Vector3(1.6f + j * 2.7f, -0.3f, 0f);
                        lamp.localRotation = Quaternion.Euler(-35f, 0f, 0f);
                        Visual(PrimitiveType.Cylinder, "Corps", lamp, Vector3.zero, new Vector3(0.3f, 0.2f, 0.3f), black, new Vector3(90f, 0f, 0f));
                        Visual(PrimitiveType.Sphere, "Lentille", lamp, new Vector3(0f, 0f, -0.2f), new Vector3(0.24f, 0.24f, 0.04f), lens);
                        Visual(PrimitiveType.Cube, "Lyre", lamp, new Vector3(0f, 0.2f, 0f), new Vector3(0.04f, 0.3f, 0.04f), metal);
                        if (b == 0) { _lampsA[j] = lamp; _lampsAHome[j] = lamp.localPosition; }
                    }
                    foreach (float x in new[] { -6.7f, 6.7f })
                    {
                        var rope = Visual(PrimitiveType.Cylinder, "Corde", r, new Vector3(x, 9.3f + 3.3f, battenZ[b]), new Vector3(0.035f, 3.3f, 0.035f), _ropeMat).transform;
                        if (b == 1 && x > 0f) _ropeSnap = rope;
                    }
                }
                Bx(r, new Vector3(0f, 8.35f, 7.6f), new Vector3(13f, 0.08f, 1.1f), metal, "Passerelle");
                Bx(r, new Vector3(0f, 9.35f, 7.05f), new Vector3(13f, 0.05f, 0.05f), metal, "Garde-corps");
                Bx(r, new Vector3(0f, 8.85f, 7.05f), new Vector3(13f, 0.04f, 0.04f), metal, "Lisse");
                for (float x = -6.5f; x <= 6.51f; x += 1.3f)
                {
                    Bx(r, new Vector3(x, 8.85f, 7.05f), new Vector3(0.05f, 1f, 0.05f), metal, "Poteau");
                    Bx(r, new Vector3(x, 12.3f, 8.1f), new Vector3(0.02f, 3.9f, 0.02f), metal, "Suspente", null, PrimitiveType.Cylinder);
                }
                Bx(r, new Vector3(2.5f, 9.7f, 7.4f), Vector3.one * 0.12f, _workBulb, "Baladeuse", null, PrimitiveType.Sphere);
                // Le fond de scène se détache : sans elles, seuls les projecteurs se voyaient dans le noir.
                PointLight(r, "Contre-jour de scène", new Vector3(-5f, 6f, 5.2f), new Color(1f, 0.8f, 0.58f), 11f, 13f, false);
                PointLight(r, "Contre-jour de scène", new Vector3(5f, 6f, 5.2f), new Color(1f, 0.8f, 0.58f), 11f, 13f, false);
                PointLight(r, "Lueur de la salle", new Vector3(0f, 5f, -4f), new Color(1f, 0.78f, 0.55f), 8f, 15f, false);
                _work = PointLight(r, "Baladeuse", new Vector3(2.5f, 9.6f, 7.2f), new Color(1f, 0.8f, 0.5f), 0f, 7f, true);

                // La salle : rangs en gradins, fauteuils de velours, le public.
                var rng = new System.Random(1957);
                int seed = 900;
                for (int i = 0; i < 7; i++)
                {
                    float z = -2.6f - i * 1.55f, h = i * 0.24f;
                    if (i > 0) Bx(r, new Vector3(0f, h / 2f, z - 0.1f), new Vector3(24f, h, 1.55f), carpet, "Gradin");
                    for (int j = 0; j < 13; j++)
                    {
                        float x = -6.9f + j * 1.15f;
                        Bx(r, new Vector3(x, h + 0.75f, z + 0.4f), new Vector3(0.6f, 0.8f, 0.1f), seat, "Dossier");
                        Bx(r, new Vector3(x, h + 0.45f, z + 0.05f), new Vector3(0.58f, 0.1f, 0.55f), seat, "Assise");
                        if (rng.NextDouble() < 0.82)
                        {
                            var p = MakePerson(r, "Spectateur", seed % 2 == 0 ? Kind.Homme : Kind.Femme, new Vector3(x, h - 0.43f, z + 0.2f), 0f, seed++);
                            p.row = i;
                            _audience.Add(p);
                        }
                    }
                }
                for (int i = 0; i < 10; i++)
                {
                    var p = MakePerson(r, "Fuyard", i % 2 == 0 ? Kind.Femme : Kind.Homme, Vector3.zero, 180f, 1300 + i);
                    p.row = i;
                    _runners.Add(p);
                }
                foreach (float x in new[] { -12.6f, 12.6f })
                {
                    Bx(r, new Vector3(x, 7f, -9f), new Vector3(0.4f, 14f, 18f), wallRed, "Mur de la salle");
                    for (float z = -16f; z <= -1f; z += 3f)
                    {
                        Bx(r, new Vector3(x * 0.98f, 7f, z), new Vector3(0.3f, 14f, 0.4f), _gold, "Pilastre");
                        Bx(r, new Vector3(x * 0.96f, 4f, z + 1.5f), Vector3.one * 0.2f, glow, "Applique", null, PrimitiveType.Sphere);
                    }
                    Bx(r, new Vector3(x * 0.88f, 4.4f, -1.8f), new Vector3(1.6f, 1f, 2.5f), _gold, "Loge");
                }
                Bx(r, new Vector3(0f, 7f, -18.2f), new Vector3(26f, 14f, 0.4f), wallRed, "Mur du fond");
                Bx(r, new Vector3(0f, 14.2f, -9f), new Vector3(26f, 0.4f, 18f), Mat(new Color(0.18f, 0.12f, 0.08f), 0.3f), "Plafond");
                Bx(r, new Vector3(0f, 4.6f, -14.5f), new Vector3(25f, 1f, 0.25f), _gold, "Balcon");
                Bx(r, new Vector3(0f, 4.05f, -16.3f), new Vector3(25f, 0.2f, 3.6f), carpet, "Balcon (sol)");
                Bx(r, new Vector3(0f, 11.6f, -8f), Vector3.one * 1.1f, glow, "Lustre", null, PrimitiveType.Sphere);
                for (int i = 0; i < 14; i++)
                {
                    float a = i * Mathf.PI * 2f / 14f;
                    Bx(r, new Vector3(Mathf.Cos(a) * 1.6f, 11.2f, -8f + Mathf.Sin(a) * 1.6f), Vector3.one * 0.22f, glow, "Bougie", null, PrimitiveType.Sphere);
                }
                _house = PointLight(r, "Lustre de la salle", new Vector3(0f, 10.8f, -8f), new Color(1f, 0.8f, 0.55f), 9f, 26f, false);
                _stageWash = new[]
                {
                    SpotAt(r, "Face (scène)", new Vector3(-4f, 9f, -3f), new Vector3(0f, 1.1f, 3f), 60f, 0f, new Color(1f, 0.85f, 0.65f)),
                    SpotAt(r, "Face (scène)", new Vector3(4f, 9f, -3f), new Vector3(0f, 1.1f, 3f), 60f, 0f, new Color(1f, 0.85f, 0.65f)),
                };
                _follow = SpotAt(r, "Poursuite", new Vector3(0f, 6.2f, -15f), new Vector3(0f, 2.75f, 2.3f), 7f, 0f, new Color(1f, 0.95f, 0.85f));
                _follow.shadows = LightShadows.Soft;

                _valcourtStage = MakePerson(r, "Valcourt", Kind.Valcourt, new Vector3(0f, 1.1f, 2.3f), 180f, 777);

                // Le Maître de Cérémonie, sur la passerelle.
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_HotelDeNuit/Prefabs/MaitreCeremonie.prefab");
                if (asset != null)
                {
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                    PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                    go.transform.SetParent(r, false);
                    go.transform.localPosition = new Vector3(-1.5f, 8.39f, 7.6f);
                    go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    _master = go.GetComponent<CeremonyMasterFigure>();
                    if (_master != null)
                    {
                        _master.EditorSetup();
                        _master.viewCamera = null;
                        if (_master.halo != null)
                        {
                            var halo = new Material(_master.halo.sharedMaterial) { mainTexture = CeremonyMasterFigure.HaloTexture() };
                            _temp.Add(halo);
                            _master.halo.sharedMaterial = halo;
                            _master.halo.enabled = true;
                        }
                        if (_master.beam != null) _master.beam.cookie = CeremonyMasterFigure.CookieTexture();
                        if (_master.hat != null) _hatFly = _master.hat;
                        _masterEmbers = Particles(go.transform, "Braises", new Vector3(0f, 0.95f, 0f), new Vector3(0.55f, 1.5f, 0.35f), _fireMat, 6f, 2.5f,
                            new Vector2(0.015f, 0.04f), new Color(1f, 0.55f, 0.15f), new Color(1f, 0.8f, 0.35f), new Vector3(0f, 0.3f, 0f), -0.03f, 31, 300);
                    }
                }
                _coneMat = new Material(Shader.Find("Sprites/Default"));
                _temp.Add(_coneMat);
                _cone = BeamCone(r);

                // Le feu.
                _ropeFires = new ParticleSystem[6];
                int k = 0;
                foreach (float z in battenZ)
                    foreach (float x in new[] { -6.7f, 6.7f })
                        _ropeFires[k++] = Particles(r, "Feu de corde", new Vector3(x, 12f, z), new Vector3(0.15f, 4.5f, 0.15f), _fireMat, 70f, 0.9f,
                            new Vector2(0.25f, 0.6f), new Color(1f, 0.75f, 0.3f), new Color(1f, 0.4f, 0.1f), new Vector3(0f, 1.6f, 0f), -0.05f, 40 + k, 400);
                _curtainFireL = Particles(r, "Feu du rideau", new Vector3(-6.4f, 5f, 1.1f), new Vector3(1.6f, 8f, 0.4f), _fireMat, 260f, 1.1f,
                    new Vector2(0.5f, 1.3f), new Color(1f, 0.7f, 0.25f), new Color(1f, 0.35f, 0.08f), new Vector3(0f, 2f, 0f), -0.1f, 51, 900);
                _curtainFireR = Particles(r, "Feu du rideau", new Vector3(6.4f, 5f, 1.1f), new Vector3(1.6f, 8f, 0.4f), _fireMat, 260f, 1.1f,
                    new Vector2(0.5f, 1.3f), new Color(1f, 0.7f, 0.25f), new Color(1f, 0.35f, 0.08f), new Vector3(0f, 2f, 0f), -0.1f, 52, 900);
                _smoke = Particles(r, "Fumée", new Vector3(0f, 9f, 3f), new Vector3(14f, 3f, 5f), _smokeMat, 40f, 5f,
                    new Vector2(1.5f, 3.5f), new Color(0.08f, 0.07f, 0.06f, 0.5f), new Color(0.15f, 0.13f, 0.1f, 0.35f), new Vector3(0f, 0.6f, -0.6f), 0f, 53, 400);
                _embers = Particles(r, "Escarbilles", new Vector3(0f, 12f, 3f), new Vector3(14f, 1f, 6f), _fireMat, 80f, 3.5f,
                    new Vector2(0.03f, 0.08f), new Color(1f, 0.7f, 0.3f), new Color(1f, 0.45f, 0.1f), new Vector3(0f, -1.2f, 0f), 0.1f, 54, 500);
                _sparks = new ParticleSystem[5];
                for (int j = 0; j < 5; j++)
                {
                    _sparks[j] = Particles(r, "Étincelles", new Vector3(-7f + _lampsAHome[j].x, 1.2f, 2.5f), new Vector3(0.2f, 0.05f, 0.2f), _fireMat, 0f, 0.8f,
                        new Vector2(0.03f, 0.07f), new Color(1f, 0.9f, 0.6f), new Color(1f, 0.6f, 0.2f), new Vector3(0f, 2.5f, 0f), 1.2f, 60 + j, 200);
                    var em = _sparks[j].emission;
                    em.SetBursts(new[] { new ParticleSystem.Burst(0f, 70) });
                    var main = _sparks[j].main;
                    main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 5f);
                    var shape = _sparks[j].shape;
                    shape.shapeType = ParticleSystemShapeType.Hemisphere;
                    shape.rotation = new Vector3(-90f, 0f, 0f);
                }
                _fireLights = new[]
                {
                    PointLight(r, "Feu", new Vector3(-6f, 6f, 1.6f), new Color(1f, 0.5f, 0.15f), 0f, 16f, true),
                    PointLight(r, "Feu", new Vector3(6f, 6f, 1.6f), new Color(1f, 0.5f, 0.15f), 0f, 16f, false),
                    PointLight(r, "Feu", new Vector3(0f, 11f, 4.5f), new Color(1f, 0.45f, 0.12f), 0f, 14f, false),
                };
            }

            static Light SpotAt(Transform parent, string name, Vector3 position, Vector3 target, float angle, float intensity, Color color)
            {
                var l = new GameObject(name).AddComponent<Light>();
                l.transform.SetParent(parent, false);
                l.transform.localPosition = position;
                l.transform.localRotation = Quaternion.LookRotation(target - position);
                l.type = LightType.Spot;
                l.spotAngle = angle;
                l.range = 40f;
                l.intensity = intensity;
                l.color = color;
                return l;
            }

            /// <summary>Cône de lumière visible (le faisceau du visage dans la poussière).</summary>
            static Transform BeamCone(Transform parent)
            {
                const int seg = 28;
                var mesh = new Mesh { name = "Cône du faisceau" };
                var v = new List<Vector3>();
                var c = new List<Color>();
                var tri = new List<int>();
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2f / seg;
                    var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    v.Add(dir * 0.02f); c.Add(new Color(1f, 0.95f, 0.82f, 0.07f));
                    v.Add(dir * 0.35f + new Vector3(0f, 0f, 0.35f)); c.Add(new Color(1f, 0.95f, 0.82f, 0.04f));
                    v.Add(dir + Vector3.forward); c.Add(new Color(1f, 0.95f, 0.82f, 0f));
                }
                for (int i = 0; i < seg; i++)
                {
                    int a = i * 3, b = (i + 1) * 3;
                    tri.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1, a + 1, b + 1, a + 2, b + 1, b + 2, a + 2 });
                }
                mesh.SetVertices(v);
                mesh.SetColors(c);
                mesh.SetTriangles(tri, 0);
                mesh.RecalculateBounds();
                _temp.Add(mesh);
                var go = new GameObject("Faisceau visible");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = _coneMat;
                return go.transform;
            }

            static void UpdateTheatre(float T)
            {
                float s10 = T - T10;
                // Le rideau s'ouvre.
                float open = Mathf.SmoothStep(0f, 1f, (s10 - 0.3f) / 3.2f);
                float burnStart = T16 + 1.4f;
                for (int i = 0; i < 15; i++)
                {
                    float closed = -7f + 0.233f + i * 0.467f;
                    float bunched = -7.25f + i * 0.1f;
                    float x = Mathf.Lerp(closed, bunched, open);
                    float z = 1.15f + (i % 2) * 0.08f;
                    PlaceStrip(_curtainL[i], new Vector3(x, 0f, z), T, burnStart + i * 0.06f, i);
                    PlaceStrip(_curtainR[i], new Vector3(-x, 0f, z), T, burnStart + 0.5f + i * 0.05f, i + 15);
                }

                // Lumières : la salle s'éteint, la scène s'allume, la poursuite sur Valcourt.
                float houseLevel = Mathf.Lerp(9f, 1.4f, Mathf.SmoothStep(0f, 1f, (s10 - 0.5f) / 2.5f));
                float stage = Mathf.SmoothStep(0f, 1f, (s10 - 1f) / 2f);
                bool chaos = T >= TCri;
                if (chaos)
                {
                    int frame = Mathf.FloorToInt(T * Fps);
                    stage *= T < TCri + 1.5f ? (Hash(frame) < 0.5f ? 0.15f : 1f) : 0.12f;
                    houseLevel = T < TCri + 1.2f ? houseLevel : houseLevel * (Hash(frame + 9) < 0.3f ? 0.2f : 0.7f);
                }
                _house.intensity = houseLevel;
                foreach (var l in _foot) l.intensity = 2.6f * stage;
                foreach (var l in _stageWash) l.intensity = 60f * stage;
                float follow = Mathf.SmoothStep(0f, 1f, (T - (T11 - 2.2f)) / 0.6f) * (T < TCri + 0.2f ? 1f : 0f);
                _follow.intensity = 110f * follow;

                // Valcourt : son discours, puis il lève les yeux.
                var v = _valcourtStage;
                v.root.gameObject.SetActive(T >= T10 + 1.2f);
                v.lips.localScale = new Vector3(0.055f, 0.012f, 0.015f);
                Stand(v, T, 0f);
                if (T < T13 + 2f)
                {
                    float speak = Mathf.Clamp01((T - T11) / 0.6f);
                    float arms = 0.5f + 0.5f * Mathf.Sin(T * 1.4f);
                    Bone(v.rig.shoulderL, -25f * speak, 0f, -(35f + 15f * arms) * speak);
                    Bone(v.rig.shoulderR, -25f * speak, 0f, (35f + 15f * (1f - arms)) * speak);
                    Bone(v.rig.elbowL, -25f * speak);
                    Bone(v.rig.elbowR, -25f * speak);
                    Bone(v.rig.head, Mathf.Sin(T * 2.3f) * 4f * speak, Mathf.Sin(T * 0.6f) * 20f * speak);
                }
                else
                {
                    float up = Mathf.SmoothStep(0f, 1f, (T - (T14 + 2.1f)) / 1f);
                    Bone(v.rig.head, -38f * up, 160f * 0f + 12f * up);
                    Bone(v.rig.torso, -6f * up);
                    if (chaos)
                    {
                        // Il ne fuit pas. Il regarde, immobile.
                        Bone(v.rig.head, 2f, 18f); // il regarde le public fuir
                        // ... et il sourit : c'est lui qui a voulu ça.
                        float smile = Mathf.SmoothStep(0f, 1f, (T - (TCri + 1.5f)) / 1.5f);
                        v.lips.localScale = new Vector3(0.055f * (1f + 0.6f * smile), 0.012f * (1f - 0.25f * smile), 0.015f);
                    }
                }

                // Le public.
                float panic = TCri + 0.9f;
                foreach (var p in _audience)
                {
                    float r = Hash(p.row * 31 + Mathf.RoundToInt(p.home.x * 10f));
                    if (T >= panic + r * 1.6f)
                    {
                        // Debout, bras levés ou mains sur la tête.
                        p.root.localPosition = p.home + new Vector3(0f, 0.43f, -0.15f);
                        p.root.localRotation = Quaternion.Euler(0f, (r - 0.5f) * 120f + (r > 0.6f ? 180f : 0f), 0f);
                        p.rig.Snapshot(RigPose.Debout, 0f);
                        if (p.skirt != null) p.skirt.gameObject.SetActive(true);
                        if (r < 0.5f)
                        {
                            Bone(p.rig.shoulderL, -150f, 0f, -25f);
                            Bone(p.rig.shoulderR, -150f, 0f, 25f);
                            Bone(p.rig.elbowL, -100f);
                            Bone(p.rig.elbowR, -100f);
                        }
                        else
                        {
                            Bone(p.rig.shoulderL, -40f + Mathf.Sin(T * 6f + r * 9f) * 25f, 0f, -20f);
                            Bone(p.rig.shoulderR, -40f - Mathf.Sin(T * 6f + r * 9f) * 25f, 0f, 20f);
                        }
                        Bone(p.rig.head, -25f, Mathf.Sin(T * 2f + r * 5f) * 40f);
                        continue;
                    }
                    p.root.localPosition = p.home;
                    p.root.localRotation = Quaternion.identity;
                    Sit(p);
                    float look = Mathf.SmoothStep(0f, 1f, (T - (T14 + 0.1f + p.row * 0.1f + r * 0.8f)) / 0.6f);
                    float toward = Mathf.Atan2(-1.5f - p.home.x, 7.6f - p.home.z) * Mathf.Rad2Deg;
                    Bone(p.rig.head, Mathf.Lerp(Mathf.Sin(T * 0.3f + r * 6f) * 3f, -32f, look), Mathf.Lerp(Mathf.Sin(T * 0.2f + r * 4f) * 10f, toward * 0.5f, look));
                    Bone(p.rig.torso, Mathf.Lerp(0f, -8f, look));
                }
                for (int i = 0; i < _runners.Count; i++)
                {
                    var p = _runners[i];
                    float start = panic + 0.5f + i * 0.35f;
                    bool on = T >= start;
                    p.root.gameObject.SetActive(on);
                    if (!on) continue;
                    float d = (T - start) * 3.6f;
                    float x = i % 2 == 0 ? 8.0f : -8.0f;
                    if (i >= 6) x = i % 2 == 0 ? 8.7f : -8.7f;
                    var pos = new Vector3(x + Mathf.Sin(d * 0.7f + i) * 0.2f, 0.02f + Mathf.Max(0f, (-2.6f - (-0.5f - d)) / 1.55f) * 0.0f, -0.5f - d);
                    Walk(p, pos, 180f, d * 0.75f);
                    Bone(p.rig.torso, 18f);
                    Bone(p.rig.head, -10f, (i % 3 - 1) * 50f);
                    p.root.gameObject.SetActive(pos.z > -17.5f);
                }

                // Baladeuse : elle s'allume en grésillant juste avant lui... et claque au cri.
                float work = 0f;
                if (T >= T12 + 0.2f)
                {
                    int frame = Mathf.FloorToInt(T * Fps);
                    work = T < T12 + 0.6f ? (Hash(frame + 3) < 0.5f ? 0f : 1f) : 1f;
                    if (T >= TCri) work = 0f;
                }
                _work.intensity = 6f * work;
                _workBulb.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.55f) * (4f * work));

                UpdateMaster(T);

                // Les perches tombent, les projecteurs aussi.
                float snap = T16 + 0.5f;
                float angle = 0f;
                if (T > snap)
                {
                    float dt = T - snap;
                    angle = Mathf.Min(37f, 0.5f * 2.6f * dt * dt * Mathf.Rad2Deg);
                    float hit = Mathf.Sqrt(37f * Mathf.Deg2Rad * 2f / 2.6f);
                    if (dt > hit) angle = 37f - 4f * Mathf.Exp(-(dt - hit) * 5f) * Mathf.Abs(Mathf.Sin((dt - hit) * 18f));
                }
                _battens[1].localRotation = Quaternion.Euler(0f, 0f, -angle);
                _ropeSnap.localScale = new Vector3(0.035f, T > snap ? 1.2f : 3.3f, 0.035f);
                _ropeSnap.localPosition = new Vector3(6.7f, T > snap ? 14.8f : 12.6f, 4.5f);
                for (int j = 0; j < 5; j++)
                {
                    float drop = T16 + 0.2f + ((j * 3) % 5) * 0.45f;
                    var home = _lampsAHome[j];
                    if (T <= drop) { _lampsA[j].localPosition = home; _lampsA[j].localRotation = Quaternion.Euler(-35f, 0f, 0f); Sim(_sparks[j], -1f); continue; }
                    float dt = T - drop;
                    float floor = 1.25f - 9.3f;
                    float y = home.y - 4.9f * dt * dt;
                    float land = Mathf.Sqrt((home.y - floor) / 4.9f);
                    if (y < floor) y = floor;
                    _lampsA[j].localPosition = new Vector3(home.x, y, 0f);
                    _lampsA[j].localRotation = y <= floor ? Quaternion.Euler(-80f, j * 40f, 15f) : Quaternion.Euler(-35f + dt * 300f, 0f, dt * 120f);
                    Sim(_sparks[j], dt > land ? dt - land : -1f);
                }

                // Le feu : les cordes, puis le rideau, la fumée, les escarbilles.
                for (int i = 0; i < _ropeFires.Length; i++)
                {
                    float ignite = TCri + 0.35f + i * 0.4f;
                    Sim(_ropeFires[i], T >= ignite ? T - ignite : -1f);
                }
                float rope = Mathf.Clamp01((T - (TCri + 0.35f)) / 3f);
                _ropeMat.SetColor("_EmissionColor", new Color(1f, 0.45f, 0.1f) * (rope * 3f));
                Sim(_curtainFireL, T >= burnStart ? T - burnStart : -1f);
                Sim(_curtainFireR, T >= burnStart + 0.5f ? T - burnStart - 0.5f : -1f);
                Sim(_smoke, T >= TCri + 1f ? T - TCri - 1f : -1f);
                Sim(_embers, T >= TCri + 1.5f ? T - TCri - 1.5f : -1f);
                float fire = Mathf.Clamp01((T - (TCri + 0.4f)) / 3f);
                for (int i = 0; i < _fireLights.Length; i++)
                    _fireLights[i].intensity = fire * (18f + 4f * (Mathf.PerlinNoise(T * 11f, i * 3.7f) - 0.5f) * 2f);
            }

            static void PlaceStrip(Transform strip, Vector3 position, float T, float ignite, int index)
            {
                float burn = Mathf.Clamp01((T - ignite) / 4f);
                float height = 9.4f * (1f - 0.55f * Mathf.SmoothStep(0.3f, 1f, burn));
                strip.localPosition = new Vector3(position.x, 10.5f - height / 2f, position.z);
                strip.localScale = new Vector3(0.62f, height / 2f, 0.3f);
                var rend = strip.GetComponent<Renderer>();
                var block = new MaterialPropertyBlock();
                float flick = 0.75f + 0.25f * Mathf.PerlinNoise(T * 9f, index * 1.3f);
                block.SetColor("_EmissionColor", new Color(1f, 0.4f, 0.08f) * (burn * 2.5f * flick));
                block.SetColor("_BaseColor", Color.Lerp(new Color(0.55f, 0.04f, 0.06f), new Color(0.06f, 0.03f, 0.02f), burn));
                rend.SetPropertyBlock(block);
            }

            // ------------------------------------------------------------------
            // Le Maître (silhouette provisoire, ou le modèle Mixamo s'il est là)
            // ------------------------------------------------------------------

            static PlayableGraph _graph;
            static AnimationPlayableOutput _output;
            static AnimationClipPlayable _clipPlayable;
            static AnimationClip _clip;

            static void SampleClip(string stateName, float t, bool loop)
            {
                var animator = _master.animator;
                if (animator == null || !(animator.runtimeAnimatorController is AnimatorController controller)) return;
                AnimationClip clip = null;
                foreach (var layer in controller.layers)
                    foreach (var child in layer.stateMachine.states)
                        if (child.state.name == stateName) clip = child.state.motion as AnimationClip;
                if (clip == null) return;
                if (!_graph.IsValid())
                {
                    _graph = PlayableGraph.Create("Vidéo 1957");
                    _graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    _output = AnimationPlayableOutput.Create(_graph, "Maître", animator);
                }
                if (clip != _clip)
                {
                    if (_clipPlayable.IsValid()) _clipPlayable.Destroy();
                    _clipPlayable = AnimationClipPlayable.Create(_graph, clip);
                    _output.SetSourcePlayable(_clipPlayable);
                    _clip = clip;
                }
                float length = Mathf.Max(clip.length, 0.01f);
                _clipPlayable.SetTime(loop ? t % length : Mathf.Min(t, length - 0.001f));
                _graph.Evaluate();
            }

            static void UpdateMaster(float T)
            {
                if (_master == null) return;
                var go = _master.gameObject;
                // Il apparaît comme une image qui saute : quelques images présentes, absentes, puis là.
                bool visible = T >= TReveal;
                if (visible && T < TReveal + 0.4f) visible = Hash(Mathf.FloorToInt(T * Fps) + 77) < 0.6f;
                go.SetActive(visible);
                _cone.gameObject.SetActive(false);
                if (!visible) { Sim(_masterEmbers, -1f); return; }
                _master.viewCamera = _cam;

                // Saccades de pellicule : la pose reste figée 3 images de temps en temps.
                int block = Mathf.FloorToInt(T * Fps / 3f);
                float held = Hash(block + 501) < 0.12f ? block * 3f / Fps : T;

                CeremonyState state;
                float stateT;
                Vector3? target = null;
                float rev = T13 + 0.3f, attack = T18 + 3.0f;
                if (held < rev) { state = CeremonyState.Annonce; stateT = held - TReveal; }
                else if (held < TCri - 0.25f) { state = CeremonyState.Reverence; stateT = held - rev; target = _theatre.position + new Vector3(0f, 1.2f, -8f); }
                else if (held < TCri) { state = CeremonyState.Annonce; stateT = held - rev; }
                else if (held < T18) { state = CeremonyState.Cri; stateT = held - TCri; }
                else if (held < attack) { state = CeremonyState.Annonce; stateT = held - T18; }
                else { state = CeremonyState.Attaque; stateT = held - attack; }

                string clipName = state switch { CeremonyState.Reverence => "Révérence", CeremonyState.Etourdi => "Étourdi", _ => state.ToString() };
                SampleClip(clipName, stateT, state is CeremonyState.Annonce or CeremonyState.Course or CeremonyState.Cherche);

                // Chapeau : sur la tête, à la main pendant la révérence, envolé au cri.
                if (_hatFly != null)
                {
                    if (T < TCri)
                    {
                        if (_hatFly.parent == _theatre) _hatFly.SetParent(_master.hatHead, false);
                        _master.EditorHat(state == CeremonyState.Reverence);
                    }
                    else
                    {
                        if (_hatFly.parent != _theatre) _hatFly.SetParent(_theatre, true);
                        float dt = T - TCri;
                        var p0 = new Vector3(-1.5f, 10.35f, 7.6f);
                        var p = p0 + new Vector3(0.6f, 5f, 0.75f) * dt + 0.5f * new Vector3(0f, -9.8f, 0f) * dt * dt;
                        if (p.y < 1.2f) p.y = 1.2f;
                        _hatFly.localPosition = p;
                        _hatFly.localRotation = p.y <= 1.2f ? Quaternion.Euler(0f, 40f, 75f) : Quaternion.Euler(dt * 400f, dt * 150f, dt * 260f);
                    }
                }

                _master.EditorPose(state, stateT, held, target);

                // Faisceau visible.
                if (_master.beam != null && _master.beam.enabled && !_hideCone)
                {
                    _cone.gameObject.SetActive(true);
                    float len = state == CeremonyState.Cri ? 9f : 16f;
                    float radius = Mathf.Tan(_master.beam.spotAngle * 0.5f * Mathf.Deg2Rad) * len * 0.8f;
                    _cone.SetPositionAndRotation(_master.beam.transform.position, _master.beam.transform.rotation);
                    _cone.localScale = new Vector3(radius, radius, len);
                }
                Sim(_masterEmbers, T - TReveal, state == CeremonyState.Cri || state == CeremonyState.Attaque ? 7f : 1f);
            }

            // ==================================================================
            // Particules (simulées à la demande : chaque image est reproductible)
            // ==================================================================

            static ParticleSystem Particles(Transform parent, string name, Vector3 position, Vector3 box, Material mat, float rate, float lifetime,
                Vector2 size, Color c0, Color c1, Vector3 velocity, float gravity, int seed, int max)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                ps.useAutoRandomSeed = false;
                ps.randomSeed = (uint)seed;
                var main = ps.main;
                main.loop = true;
                main.playOnAwake = false;
                main.duration = 30f;
                main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
                main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
                main.startColor = new ParticleSystem.MinMaxGradient(c0, c1);
                main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.maxParticles = max;
                main.gravityModifier = gravity;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var emission = ps.emission;
                emission.rateOverTime = rate;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = box;
                var vel = ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = new ParticleSystem.MinMaxCurve(velocity.x - 0.1f, velocity.x + 0.1f);
                vel.y = new ParticleSystem.MinMaxCurve(velocity.y * 0.7f, velocity.y * 1.3f);
                vel.z = new ParticleSystem.MinMaxCurve(velocity.z - 0.1f, velocity.z + 0.1f);
                var col = ps.colorOverLifetime;
                col.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.9f, 0.7f, 0.5f), 0.6f), new GradientColorKey(new Color(0.4f, 0.3f, 0.2f), 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
                col.color = gradient;
                var sizeLife = ps.sizeOverLifetime;
                sizeLife.enabled = true;
                sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.3f));
                var noise = ps.noise;
                noise.enabled = true;
                noise.strength = 0.35f;
                noise.frequency = 0.8f;
                var rend = go.GetComponent<ParticleSystemRenderer>();
                rend.sharedMaterial = mat;
                return ps;
            }

            /// <summary>État des particules « t » secondes après leur départ (t &lt; 0 : rien).</summary>
            static void Sim(ParticleSystem ps, float t, float rateScale = -1f)
            {
                if (ps == null) return;
                if (t <= 0f) { ps.Clear(true); return; }
                ps.Simulate(Mathf.Min(t, 25f), true, true, true);
            }

            // ==================================================================
            // Bande-son (mono, comme une piste optique de 1957)
            // ==================================================================

            static float[] BuildAudio(int frames)
            {
                int n = frames * Spf;
                var mono = new float[n];
                float duration = n / (float)SampleRate;
                var stereo = new float[n * 2];
                var tmp = new float[n * 2];

                float s2 = Start("facade"), s3 = Start("hall"), s5 = Start("restaurant"), s6 = T6, s7 = T7, s8 = T8, s9 = T9;
                float s10 = T10, s11 = T11, s12 = T12, s13 = T13, s14 = T14, s15 = Start("cri"), s16 = T16, s17 = T17, s18 = T18, s19 = Start("fin");

                // La fête : piano jazz, foule, verres.
                var piano = PartyPiano(s10 + 1f);
                for (int i = 0; i < piano.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    int k = Mathf.RoundToInt(t * SampleRate);
                    if (k >= n) break;
                    float gain = t < s2 ? 0.32f * Mathf.Clamp01(t / 1.5f) : t < s3 ? 0.38f : t < s6 ? (t >= Start("pianiste") && t < s5 ? 0.75f : 0.5f) : 0f;
                    mono[k] += piano[i] * gain;
                }
                // Dans le bureau : la fête en bas, étouffée.
                var muffled = new float[n];
                for (int i = 0; i < piano.Length; i++)
                {
                    float t = i / (float)SampleRate;
                    int k = Mathf.RoundToInt(t * SampleRate);
                    if (k >= n) break;
                    if (t >= s6 && t < s10) muffled[k] += piano[i] * 0.3f * Mathf.Clamp01((s9 + 2f - t) / 2f);
                }
                Murmur(muffled, s6, s10 - s6, 0.12f, 8, 0.4f);
                LowPass(muffled, 500f);
                LowPass(muffled, 700f);
                Mix(mono, muffled, 1f);

                Murmur(mono, s2, s3 - s2, 0.04f, 8, 0.4f);
                // Le hall et le restaurant : seulement le piano, le service et le repas
                // (pas de bruit filtré : il sonnait comme une averse).
                Dinner(mono, s3, s6 - s3);
                Engine(mono, s2, 6.2f, 0.07f);

                // Le bureau : pas, boiserie, grattement, souffle, ampoule.
                for (float t = s7 + 0.25f; t < s7 + 3.5f; t += 0.46f) Step(mono, t, 0.22f);
                Layer(tmp, "Hits/Hit_Suspens", 0f, Start("dossier") + 0.2f, 4.5f, 0.35f, 0.05f, 1f);
                Knock(mono, s7 + 3.6f, 0.35f); Knock(mono, s7 + 3.85f, 0.3f); Knock(mono, s7 + 4.1f, 0.32f);
                Scrape(mono, s7 + 4.6f, 2.8f, 0.12f, 0.6f, 600f);
                Layer(tmp, "Hits/Hit_Piano", 0f, s7 + 7f, 5f, 0.55f, 0.003f, 1.5f);
                Layer(tmp, "Ambient/Amb_darkroom", 2f, s6 + 2f, s10 - s6 - 2f, 0.32f, 2f, 1.5f, 0.5f);
                Scrape(mono, s8 + 0.3f, 5.1f, 0.22f, 4.5f, 2500f);
                for (int i = 0; i < 12; i++) Step(mono, s8 + 0.9f + i * 0.38f, 0.08f);
                Crackle(mono, s8 + 2.2f, 2.7f, 0.18f);
                Pop(mono, s8 + 4.9f, 0.3f);
                Layer(tmp, "Misc/Misc_breath", 0f, s8 + 4.1f, 3f, 0.8f, 0.05f, 1f);
                Layer(tmp, "Ambient/Amb_Deep_space_1", 0f, s8, s10 - s8 + 0.5f, 0.45f, 1.5f, 1f, 0.6f);
                Layer(tmp, "Hits/Hit_Piano_4", 0f, s9 + 1.4f, 5f, 0.45f, 0.003f, 2f);

                // Le théâtre : la salle, le rideau, le discours.
                Murmur(mono, s10, s11 - s10 + 0.4f, 0.2f, 18, 0.35f);
                Applause(mono, s10 + 1.6f, 4.5f, 0.32f, 1);
                Voice(mono, s11 + 0.3f, 2.3f, 0.3f, 118f, 4);
                Voice(mono, s11 + 2.9f, 3.4f, 0.3f, 112f, 5);
                Applause(mono, s11 + 6.2f, 1.8f, 0.22f, 2);
                Murmur(mono, s12 + 1.4f, s13 - s12, 0.05f, 10, 0.3f);
                Crackle(mono, s12 + 0.2f, 0.6f, 0.12f);
                Layer(tmp, "Misc/Misc_Ghost", 0f, TReveal, 5f, 0.55f, 0.2f, 1.5f);
                Layer(tmp, "Ambient/Amb_Creepy_monster", 0f, TReveal, TCri - TReveal, 0.45f, 1f, 0.2f, 0.6f);
                Stinger(mono, TReveal, 0.4f);
                Layer(tmp, "Hits/Hit_Suspens", 0f, s13 + 0.3f, 6f, 0.5f, 0.01f, 1f);
                Layer(tmp, "Misc/Misc_Whisper", 0f, s13 + 0.5f, 5f, 0.35f, 0.5f, 1f);
                Layer(tmp, "Ambient/Amb_claustrophobia", 0f, s14, TCri - s14, 0.4f, 0.5f, 0.1f, 0.7f);
                Layer(tmp, "Hits/Hit_Piano_2", 0f, s14 + 2f, 3f, 0.4f, 0.003f, 1f);

                // Le cri, le feu, la panique.
                Layer(tmp, "Misc/Misc_horrific", 0f, TCri - 0.05f, 4.2f, 1f, 0.01f, 1f);
                Larsen(mono, TCri, 3.8f, 0.28f);
                Layer(tmp, "Hits/Hit_Drama", 0f, TCri, 5f, 0.9f, 0.003f, 1.5f);
                Layer(tmp, "Hits/Hit_Dark", 0f, TCri, 6f, 0.6f, 0.003f, 2f);
                Layer(tmp, "Ambient/Amb_Burn", 0f, TCri + 0.5f, s19 - TCri - 0.5f, 0.75f, 1.5f, 0.4f, 0.6f);
                Layer(tmp, "Hits/Hit_Metal", 0f, s16 + 0.5f, 4f, 0.7f, 0.003f, 1f);
                Layer(tmp, "Hits/Hit_upstair_boom", 0f, s16 + 0.5f + 0.75f, 1.2f, 0.9f, 0.003f, 0.3f);
                for (int j = 0; j < 5; j++)
                {
                    float drop = s16 + 0.2f + ((j * 3) % 5) * 0.45f + Mathf.Sqrt((9.3f - 0.3f - 1.25f) / 4.9f);
                    Layer(tmp, j % 2 == 0 ? "Hits/Hit_Anvil" : "Hits/Hit_metalic", 0f, drop, 1.5f, 0.35f, 0.002f, 0.8f);
                }
                Layer(tmp, "Misc/Misc_Cry", 0f, TCri + 1f, s18 + 1f - TCri - 1f, 0.7f, 0.4f, 1f);
                Layer(tmp, "Ambient/Amb_Run_2", 0f, s16 + 1.5f, s18 - s16 - 1f, 0.55f, 0.3f, 1f);
                Murmur(mono, TCri + 1f, s18 - TCri, 0.3f, 24, 0.9f);
                Layer(tmp, "Hits/Hit_stress", 0f, s16, s18 + 3.5f - s16, 0.5f, 3f, 0.2f, 0.8f);

                // « Ne revenez jamais. » Puis la pellicule brûle et le projecteur s'emballe.
                Layer(tmp, "Misc/Misc_Ghost", 2f, s18 + 0.7f, 3.2f, 0.75f, 0.1f, 0.8f);
                Voice(mono, s18 + 0.8f, 2.6f, 0.35f, 70f, 9);
                Layer(tmp, "Hits/Hit_Dark", 0f, s18 + 3f, 4f, 0.8f, 0.003f, 1f);
                Layer(tmp, "Misc/Misc_Laugh", 0f, s18 + 2.9f, 2f, 0.35f, 0.05f, 0.6f);

                // Carton final.
                Layer(tmp, "Hits/Hit_Piano_3", 0f, s19 + 1.1f, 6f, 0.4f, 0.003f, 2f);
                Layer(tmp, "Ambient/Amb_bell", 0f, s19 + 1f, 6f, 0.15f, 0.5f, 1.5f);

                // Le projecteur, tout le long (il s'emballe à la brûlure, puis la pellicule claque en bout de bobine).
                Projector(mono, 0f, s18 + 3.7f, 0.012f, 24f);
                Runout(mono, s18 + 3.7f, s19 + 3.5f - (s18 + 3.7f), 0.12f);

                // Pistes du pack (stéréo) ramenées en mono.
                for (int i = 0; i < n; i++) mono[i] += (tmp[i * 2] + tmp[i * 2 + 1]) * 0.5f;

                // Son « optique » : bande étroite, souffle, craquements.
                HighPass(mono, 110f);
                LowPass(mono, 6500f);
                var rng = new System.Random(9);
                for (int i = 0; i < n; i++)
                {
                    mono[i] += ((float)rng.NextDouble() * 2f - 1f) * 0.0012f;
                    if (rng.NextDouble() < 0.00004) mono[i] += ((float)rng.NextDouble() - 0.5f) * 0.12f;
                }
                float peak = 0.001f;
                Level(mono, TCri);
                for (int i = 0; i < n; i++) { mono[i] = (float)System.Math.Tanh(mono[i] * 1.3f); peak = Mathf.Max(peak, Mathf.Abs(mono[i])); }
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float fade = Mathf.Clamp01(t / 0.4f) * Mathf.Clamp01((duration - t) / 0.8f);
                    float v = mono[i] / peak * 0.89f * fade;
                    stereo[i * 2] = v;
                    stereo[i * 2 + 1] = v;
                }
                return stereo;
            }

            static void Layer(float[] mix, string sound, float clipStart, float at, float length, float gain, float fadeIn, float fadeOut, float swell = 0f)
                => TrailerAudio.Layer(mix, sound, clipStart, at, length, gain, fadeIn, fadeOut, swell);

            /// <summary>
            /// Niveau : chaque passage est ramené vers le même volume perçu (≈ −18 dB), en douceur. Avant, l'incendie arrivait
            /// 17 dB plus fort que la fête. Seul le cri (« peak ») garde un sursaut.
            /// </summary>
            static void Level(float[] x, float peak)
            {
                int hop = SampleRate / 10, count = x.Length / hop + 1;
                var rms = new float[count];
                for (int b = 0; b < count; b++)
                {
                    double sum = 0;
                    int from = Mathf.Max(0, (b - 12) * hop), to = Mathf.Min(x.Length, (b + 13) * hop); // fenêtre de 2,5 s
                    for (int i = from; i < to; i += 4) sum += x[i] * x[i];
                    rms[b] = (float)System.Math.Sqrt(sum * 4 / Mathf.Max(1, to - from));
                }
                var gain = new float[count];
                for (int b = 0; b < count; b++)
                {
                    float t = b * hop / (float)SampleRate;
                    float goal = 0.125f * (1f + 1.1f * Mathf.Exp(-Mathf.Abs(t - peak - 0.4f) * 1.6f));
                    gain[b] = Mathf.Clamp(goal / Mathf.Max(rms[b], 0.004f), 0.12f, 5f);
                }
                for (int i = 0; i < x.Length; i++)
                {
                    float p = i / (float)hop;
                    int b = Mathf.Min(count - 1, (int)p), c = Mathf.Min(count - 1, b + 1);
                    x[i] *= Mathf.Lerp(gain[b], gain[c], p - b);
                }
            }

            static void Mix(float[] dst, float[] src, float gain) { for (int i = 0; i < dst.Length; i++) dst[i] += src[i] * gain; }

            static void LowPass(float[] x, float cutoff)
            {
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SampleRate), y = 0f;
                for (int i = 0; i < x.Length; i++) { y += a * (x[i] - y); x[i] = y; }
            }

            static void HighPass(float[] x, float cutoff)
            {
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SampleRate), low = 0f;
                for (int i = 0; i < x.Length; i++) { low += a * (x[i] - low); x[i] -= low; }
            }

            static void Put(float[] mono, float at, int k, float v)
            {
                int i = Mathf.RoundToInt(at * SampleRate) + k;
                if (i >= 0 && i < mono.Length) mono[i] += v;
            }

            static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

            static void PianoNote(float[] buf, float freq, float at, float velocity, float decay = 2.6f)
            {
                int start = Mathf.RoundToInt(at * SampleRate), len = Mathf.RoundToInt(SampleRate * 2.2f);
                for (int i = 0; i < len; i++)
                {
                    int k = start + i;
                    if (k < 0 || k >= buf.Length) break;
                    float t = i / (float)SampleRate;
                    float env = Mathf.Exp(-t * decay) * Mathf.Min(1f, t * 300f);
                    float s = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.45f * Mathf.Exp(-t * 3f) * Mathf.Sin(4f * Mathf.PI * freq * t)
                              + 0.2f * Mathf.Exp(-t * 6f) * Mathf.Sin(6f * Mathf.PI * freq * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * freq * 1.002f * t);
                    buf[k] += s * env * velocity;
                }
            }

            /// <summary>Petit air de piano « swing » des années 50 : I-vi-ii-V en do, basse « stride », mélodie en croches swinguées.</summary>
            static float[] PartyPiano(float seconds)
            {
                var buf = new float[Mathf.RoundToInt(seconds * SampleRate)];
                const float beat = 60f / 138f;
                int[][] chords = { new[] { 60, 64, 67, 69 }, new[] { 57, 61, 64, 67 }, new[] { 62, 65, 69, 72 }, new[] { 55, 59, 62, 65 } };
                int[] roots = { 36, 33, 38, 31 };
                var rng = new System.Random(1957);
                int bar = 0;
                for (float t = 0f; t < seconds; t += beat * 4f, bar++)
                {
                    int c = bar % 4;
                    for (int b = 0; b < 4; b++)
                    {
                        float at = t + b * beat;
                        if (b % 2 == 0) PianoNote(buf, Freq(roots[c] + (b == 2 ? 7 : 0)), at, 0.32f, 3f);
                        else foreach (int note in chords[c]) PianoNote(buf, Freq(note - 12 + 12), at, 0.09f, 5f);
                        // Mélodie : notes de l'accord une octave plus haut, croches swinguées, quelques silences.
                        for (int e = 0; e < 2; e++)
                        {
                            if (rng.NextDouble() < 0.28) continue;
                            int note = chords[c][rng.Next(4)] + 12 + (rng.NextDouble() < 0.2 ? 2 : 0);
                            PianoNote(buf, Freq(note), at + (e == 0 ? 0f : beat * 0.66f), e == 0 ? 0.2f : 0.15f, 3.5f);
                        }
                    }
                }
                float peak = 0.001f;
                foreach (var v in buf) peak = Mathf.Max(peak, Mathf.Abs(v));
                for (int i = 0; i < buf.Length; i++) buf[i] = buf[i] / peak * 0.7f;
                return buf;
            }

            static void Stinger(float[] mono, float at, float gain)
            {
                var buf = new float[SampleRate * 3];
                foreach (int nte in new[] { 36, 37, 48, 49, 61, 66 }) PianoNote(buf, Freq(nte), 0f, 0.3f, 1.2f);
                for (int i = 0; i < buf.Length; i++) Put(mono, at, i, buf[i] * gain);
            }

            /// <summary>Foule qui parle : bruit filtré dans la bande de la voix, modulé en syllabes.</summary>
            static void Murmur(float[] mono, float at, float length, float gain, int voices, float rate)
            {
                int count = Mathf.RoundToInt(length * SampleRate);
                var rng = new System.Random(Mathf.RoundToInt(at * 100f) + voices);
                for (int v = 0; v < voices; v++)
                {
                    float lp1 = 0f, lp2 = 0f, env = 0f, target = 0f;
                    float a1 = 1f - Mathf.Exp(-2f * Mathf.PI * (900f + (float)rng.NextDouble() * 700f) / SampleRate);
                    float a2 = 1f - Mathf.Exp(-2f * Mathf.PI * 220f / SampleRate);
                    int nextSyllable = 0;
                    float level = 0.5f + (float)rng.NextDouble() * 0.5f;
                    for (int i = 0; i < count; i++)
                    {
                        if (i >= nextSyllable)
                        {
                            nextSyllable = i + Mathf.RoundToInt(SampleRate * (0.12f + (float)rng.NextDouble() * 0.18f));
                            target = rng.NextDouble() < 0.25 ? 0f : (float)rng.NextDouble();
                        }
                        env += (target - env) * 0.0015f;
                        float noise = (float)rng.NextDouble() * 2f - 1f;
                        lp1 += a1 * (noise - lp1);
                        lp2 += a2 * (lp1 - lp2);
                        float t = i / (float)count;
                        float fade = Mathf.Clamp01(t * length / rate) * Mathf.Clamp01((1f - t) * length / rate);
                        Put(mono, at, i, (lp1 - lp2) * env * env * level * gain * fade * 2.2f);
                    }
                }
            }

            static void Voice(float[] mono, float at, float length, float gain, float pitch, int seed)
            {
                int count = Mathf.RoundToInt(length * SampleRate);
                var rng = new System.Random(seed);
                float phase = 0f, lp = 0f, lp2 = 0f, env = 0f, target = 0f;
                int next = 0;
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * 1400f / SampleRate), b = 1f - Mathf.Exp(-2f * Mathf.PI * 300f / SampleRate);
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)SampleRate;
                    if (i >= next)
                    {
                        next = i + Mathf.RoundToInt(SampleRate * (0.09f + (float)rng.NextDouble() * 0.14f));
                        target = rng.NextDouble() < 0.18 ? 0f : 0.5f + (float)rng.NextDouble() * 0.5f;
                    }
                    env += (target - env) * 0.003f;
                    float f0 = pitch * (1f + 0.08f * Mathf.Sin(t * 2.1f) - 0.1f * t / length);
                    phase += f0 / SampleRate;
                    float saw = 2f * (phase - Mathf.Floor(phase + 0.5f));
                    float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.25f;
                    lp += a * (saw + noise - lp);
                    lp2 += b * (lp - lp2);
                    float fade = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((length - t) / 0.2f);
                    Put(mono, at, i, (lp - lp2) * env * gain * fade);
                }
            }

            static void Applause(float[] mono, float at, float length, float gain, int seed)
            {
                var rng = new System.Random(seed * 13);
                int claps = Mathf.RoundToInt(length * 140f);
                for (int c = 0; c < claps; c++)
                {
                    float t = (float)rng.NextDouble() * length;
                    float env = Mathf.Clamp01(t / 0.6f) * Mathf.Clamp01((length - t) / 1.2f);
                    float amp = gain * env * (0.4f + (float)rng.NextDouble() * 0.6f);
                    float prev = 0f;
                    for (int k = 0; k < SampleRate / 50; k++)
                    {
                        float noise = (float)rng.NextDouble() * 2f - 1f;
                        float hp = noise - prev * 0.7f;
                        prev = noise;
                        Put(mono, at + t, k, hp * amp * Mathf.Exp(-k / (float)SampleRate * 180f));
                    }
                }
            }

            /// <summary>Un dîner chic : couverts sur la porcelaine, assiettes posées par les serveurs,
            /// verres qui trinquent, pas feutrés des serveurs et conversations à voix basse (voisées, sans souffle).</summary>
            static void Dinner(float[] mono, float at, float length)
            {
                var rng = new System.Random(1311);
                float Fade(float t) => Mathf.Clamp01(t / 1.2f) * Mathf.Clamp01((length - t) / 0.8f);

                // Couverts : petits « tink » de fourchette et de couteau sur les assiettes, par grappes.
                for (float t = 0.2f; t < length; t += 0.18f + (float)rng.NextDouble() * 0.5f)
                {
                    int burst = 1 + rng.Next(3);
                    for (int b = 0; b < burst; b++)
                        Porcelain(mono, at + t + b * (0.07f + (float)rng.NextDouble() * 0.1f), 1700f + (float)rng.NextDouble() * 1500f,
                                  (0.025f + (float)rng.NextDouble() * 0.03f) * Fade(t), 38f, rng.Next());
                }
                // Les serveurs posent les assiettes (petit choc sourd + résonance de la porcelaine).
                for (float t = 0.9f; t < length; t += 1.6f + (float)rng.NextDouble() * 1.8f)
                {
                    float g = 0.07f * Fade(t);
                    Thud(mono, at + t, 160f + (float)rng.NextDouble() * 60f, g);
                    Porcelain(mono, at + t, 950f + (float)rng.NextDouble() * 400f, g * 0.6f, 11f, rng.Next());
                    // Ses pas feutrés juste avant.
                    for (int s = 3; s >= 1; s--) Step(mono, at + t - s * 0.42f, 0.04f * Fade(t));
                }
                // Verres qui trinquent, de temps en temps.
                for (float t = 2.5f; t < length - 1f; t += 3.2f + (float)rng.NextDouble() * 2.5f)
                {
                    Clinks(mono, at + t, 0.15f, 2, 0.07f * Fade(t), rng.Next(100));
                }
                // Les convives : voix basses qui se chevauchent, des hommes et des femmes.
                int seed = 40;
                for (float t = 0f; t < length - 0.8f; t += 0.45f + (float)rng.NextDouble() * 0.7f)
                {
                    float len = 1.2f + (float)rng.NextDouble() * 2.2f;
                    len = Mathf.Min(len, length - t);
                    float pitch = rng.NextDouble() < 0.5 ? 95f + (float)rng.NextDouble() * 35f : 175f + (float)rng.NextDouble() * 50f;
                    Voice(mono, at + t, len, 0.045f * Fade(t), pitch, seed++);
                }
            }

            /// <summary>Résonance de porcelaine : modes inharmoniques qui s'éteignent vite, attaque très nette.</summary>
            static void Porcelain(float[] mono, float at, float f, float gain, float decay, int seed)
            {
                var rng = new System.Random(seed);
                float[] ratios = { 1f, 2.32f, 4.25f, 6.63f };
                float[] amps = { 1f, 0.55f, 0.3f, 0.15f };
                float detune = 0.98f + (float)rng.NextDouble() * 0.04f;
                int len = SampleRate / 3;
                for (int k = 0; k < len; k++)
                {
                    float x = k / (float)SampleRate;
                    float s = 0f;
                    for (int m = 0; m < ratios.Length; m++)
                        s += amps[m] * Mathf.Sin(2f * Mathf.PI * f * ratios[m] * detune * x) * Mathf.Exp(-x * decay * (1f + m * 0.6f));
                    if (k < 60) s += ((float)rng.NextDouble() * 2f - 1f) * (1f - k / 60f) * 0.6f;
                    Put(mono, at, k, s * gain);
                }
            }

            static void Thud(float[] mono, float at, float f, float gain)
            {
                for (int k = 0; k < SampleRate / 8; k++)
                {
                    float x = k / (float)SampleRate;
                    Put(mono, at, k, Mathf.Sin(2f * Mathf.PI * f * x) * Mathf.Exp(-x * 40f) * gain);
                }
            }

            static void Clinks(float[] mono, float at, float length, int count, float gain, int seed)
            {
                var rng = new System.Random(seed);
                for (int c = 0; c < count; c++)
                {
                    float t = at + (float)rng.NextDouble() * length;
                    float f = 2600f + (float)rng.NextDouble() * 1800f;
                    for (int k = 0; k < SampleRate / 3; k++)
                    {
                        float x = k / (float)SampleRate;
                        Put(mono, t, k, (Mathf.Sin(2f * Mathf.PI * f * x) + 0.5f * Mathf.Sin(2f * Mathf.PI * f * 1.51f * x)) * Mathf.Exp(-x * 14f) * gain * 0.5f);
                    }
                }
            }

            static void Engine(float[] mono, float at, float length, float gain)
            {
                var rng = new System.Random(4);
                float lp = 0f, phase = 0f;
                for (int i = 0; i < length * SampleRate; i++)
                {
                    float t = i / (float)SampleRate;
                    float u = Mathf.Clamp01(t / 4.6f);
                    float rpm = Mathf.Lerp(38f, 22f, u);
                    phase += rpm / SampleRate;
                    float pulse = Mathf.Pow(Mathf.Abs(Mathf.Sin(phase * Mathf.PI * 2f)), 6f);
                    lp += 0.02f * (((float)rng.NextDouble() * 2f - 1f) - lp);
                    float env = Mathf.Clamp01(t / 1.5f) * (t < 4.6f ? 1f : Mathf.Clamp01(1f - (t - 4.6f) / 1.5f) * 0.5f);
                    Put(mono, at, i, (pulse * 0.6f + lp * 3f) * env * gain);
                }
            }

            static void Step(float[] mono, float at, float gain)
            {
                var rng = new System.Random(Mathf.RoundToInt(at * 1000f));
                float lp = 0f;
                for (int k = 0; k < SampleRate / 8; k++)
                {
                    float t = k / (float)SampleRate;
                    lp += 0.08f * (((float)rng.NextDouble() * 2f - 1f) - lp);
                    Put(mono, at, k, (lp * 3f + Mathf.Sin(2f * Mathf.PI * 90f * t) * 0.6f) * Mathf.Exp(-t * 45f) * gain);
                }
            }

            static void Knock(float[] mono, float at, float gain)
            {
                for (int k = 0; k < SampleRate / 6; k++)
                {
                    float t = k / (float)SampleRate;
                    Put(mono, at, k, (Mathf.Sin(2f * Mathf.PI * 180f * t) + 0.5f * Mathf.Sin(2f * Mathf.PI * 410f * t)) * Mathf.Exp(-t * 32f) * gain);
                }
            }

            static void Scrape(float[] mono, float at, float length, float gain, float strokes, float band)
            {
                var rng = new System.Random(Mathf.RoundToInt(at * 10f));
                float lp = 0f, lp2 = 0f;
                float a = 1f - Mathf.Exp(-2f * Mathf.PI * band / SampleRate), b = 1f - Mathf.Exp(-2f * Mathf.PI * band * 0.25f / SampleRate);
                for (int i = 0; i < length * SampleRate; i++)
                {
                    float t = i / (float)SampleRate;
                    float noise = (float)rng.NextDouble() * 2f - 1f;
                    lp += a * (noise - lp);
                    lp2 += b * (lp - lp2);
                    float stroke = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * strokes * Mathf.PI)), 2f);
                    float grit = 0.7f + 0.3f * Mathf.PerlinNoise(t * 60f, 1f);
                    float fade = Mathf.Clamp01(t / 0.1f) * Mathf.Clamp01((length - t) / 0.2f);
                    Put(mono, at, i, (lp - lp2) * stroke * grit * gain * fade * 3f);
                }
            }

            static void Crackle(float[] mono, float at, float length, float gain)
            {
                var rng = new System.Random(Mathf.RoundToInt(at * 7f));
                int count = Mathf.RoundToInt(length * 30f);
                for (int c = 0; c < count; c++)
                {
                    float t = at + (float)rng.NextDouble() * length;
                    for (int k = 0; k < SampleRate / 200; k++) Put(mono, t, k, ((float)rng.NextDouble() * 2f - 1f) * gain * Mathf.Exp(-k / 40f));
                    for (int k = 0; k < SampleRate / 20; k++) Put(mono, t, k, Mathf.Sin(2f * Mathf.PI * 100f * k / SampleRate) * gain * 0.2f * Mathf.Exp(-k / 400f));
                }
            }

            static void Pop(float[] mono, float at, float gain)
            {
                var rng = new System.Random(77);
                for (int k = 0; k < SampleRate / 10; k++)
                {
                    float t = k / (float)SampleRate;
                    Put(mono, at, k, (((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 60f) + Mathf.Sin(2f * Mathf.PI * 60f * t) * Mathf.Exp(-t * 20f)) * gain);
                }
            }

            /// <summary>Le larsen du cri : une note aiguë qui siffle et monte, saturée.</summary>
            static void Larsen(float[] mono, float at, float length, float gain)
            {
                float phase = 0f;
                for (int i = 0; i < length * SampleRate; i++)
                {
                    float t = i / (float)SampleRate;
                    float f = 2350f + 450f * (t / length) + 25f * Mathf.Sin(t * 37f);
                    phase += f / SampleRate;
                    float s = Mathf.Sin(phase * Mathf.PI * 2f) + 0.35f * Mathf.Sin(phase * Mathf.PI * 4f + 0.3f);
                    float env = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((length - t) / 0.6f) * (0.8f + 0.2f * Mathf.Sin(t * 13f));
                    Put(mono, at, i, (float)System.Math.Tanh(s * 2.5f) * env * gain);
                }
            }

            /// <summary>Le projecteur : 24 claquements de griffe par seconde et le ronron du moteur.</summary>
            static void Projector(float[] mono, float at, float length, float gain, float rate)
            {
                var rng = new System.Random(24);
                for (float t = 0f; t < length; t += 1f / rate)
                {
                    float amp = gain * (0.7f + (float)rng.NextDouble() * 0.3f);
                    float prev = 0f;
                    for (int k = 0; k < SampleRate / 250; k++)
                    {
                        float noise = (float)rng.NextDouble() * 2f - 1f;
                        Put(mono, at + t, k, (noise - prev) * amp * Mathf.Exp(-k / 35f));
                        prev = noise;
                    }
                }
                for (int i = 0; i < length * SampleRate; i++)
                {
                    float t = i / (float)SampleRate;
                    Put(mono, at, i, (Mathf.Sin(2f * Mathf.PI * 50f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 100f * t) * 0.3f) * gain * 0.25f);
                }
            }

            /// <summary>Fin de bobine : la pellicule claque, de plus en plus lentement, puis plus rien.</summary>
            static void Runout(float[] mono, float at, float length, float gain)
            {
                var rng = new System.Random(31);
                float t = 0f;
                while (t < length)
                {
                    float u = t / length;
                    float amp = gain * (1f - u * 0.7f);
                    for (int k = 0; k < SampleRate / 60; k++)
                        Put(mono, at + t, k, ((float)rng.NextDouble() * 2f - 1f) * amp * Mathf.Exp(-k / 120f));
                    t += Mathf.Lerp(1f / 22f, 1f / 6f, u);
                }
            }
        }
    }
}
