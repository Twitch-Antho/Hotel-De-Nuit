using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.World
{
    /// <summary>
    /// L'arrivée du camion (storyboard de Claude Design, 18/12), chez chaque joueur, quand l'hôte lance la partie. 7,2 s, six plans :
    ///   1. les phares dans la pluie au coin de la rue ; 2. les secousses dans la caisse ; 3. il recule devant l'hôtel ;
    ///   4. les portes s'ouvrent sur la façade ; 5. tout le monde saute, les lampes s'allument une à une ;
    ///   6. la caméra monte vers l'enseigne, une phrase avec le nom de l'étage, noir, et la partie commence.
    /// Version courte (plans 4 à 6, 3,2 s) quand on l'a déjà vue depuis le lancement du jeu de l'hôte.
    /// On passe en maintenant Espace (tous les joueurs, ou l'hôte seul).
    /// Ajoutée au camion par MovingTruck ; le HUD et le menu du lobby sont masqués pendant qu'elle tourne.
    /// </summary>
    public class TruckCinematic : MonoBehaviour
    {
        public const float FullDuration = 7.2f, BriefFrom = 4f;
        const float HoldToSkip = 0.6f;

        public static bool IsPlaying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsPlaying = false;

        bool _playing, _arrived;
        float _start, _from, _endAt, _held, _lastFilm;
        bool _voted;
        Camera _cam;
        MovingTruck _truck;
        Vector3 _home;
        Quaternion _homeRot;
        AudioSource _audio, _engine, _rainSound;
        AudioLowPassFilter _muffled;
        Light[] _headlights;
        Light _reverse, _stop;
        ParticleSystem _rain;
        string _title = "";
        readonly List<(Renderer r, bool off)> _hidden = new(), _truckParts = new();
        readonly List<Mover> _movers = new();

        class Mover
        {
            public Transform root;
            public HumanRig rig;
            public GameObject torch;
            public Light lamp;
            public Vector3 seat, door, last;
            public Quaternion seatRot;
            public int index;
        }

        void Awake()
        {
            _truck = GetComponent<MovingTruck>();
            _home = transform.position;
            _homeRot = transform.rotation;
            _audio = Source("Sons du camion (cinématique)", false);
            _engine = Source("Moteur du camion (cinématique)", true);
            _muffled = _engine.gameObject.AddComponent<AudioLowPassFilter>();
            _muffled.cutoffFrequency = 800f;
            _muffled.enabled = false;
            _rainSound = Source("Pluie (cinématique)", true);
        }

        AudioSource Source(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var a = go.AddComponent<AudioSource>();
            a.playOnAwake = false;
            a.loop = loop;
            a.spatialBlend = 0f;
            return a;
        }

        void OnDestroy()
        {
            if (_playing) Stop();
        }

        /// <summary>Repère du camion garé : x à droite, y depuis la rue, z vers l'hôtel.</summary>
        Vector3 T(float x, float y, float z) => _home + _homeRot * new Vector3(x, y, z);

        /// <summary>Repère M du storyboard : le trottoir devant le portail, x le long de la façade, z vers la rue.</summary>
        Vector3 M(float x, float y, float z) => T(x, y, 6.8f - z);

        // ------------------------------------------------------------------
        // Lancement
        // ------------------------------------------------------------------

        public void PlayDeparture(int level, bool brief)
        {
            if (_playing) Stop();
            _playing = IsPlaying = true;
            _arrived = _voted = false;
            _held = 0f;
            _from = brief ? BriefFrom : 0f;
            _lastFilm = _from - 0.001f;
            _start = Time.time;
            _endAt = FullDuration;
            var layout = level > 1 ? LevelLayout.Get(level) : null;
            _title = layout != null && !string.IsNullOrEmpty(layout.levelName) ? char.ToUpper(layout.levelName[0]) + layout.levelName.Substring(1) : "Minuit Palace, bonne nuit et bonne fouille";
            if (_cam == null)
            {
                var go = new GameObject("Caméra de la cinématique du camion");
                go.transform.SetParent(transform.parent, false);
                _cam = go.AddComponent<Camera>();
                _cam.depth = 50f;
                _cam.nearClipPlane = 0.05f;
                _cam.farClipPlane = 300f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                BuildLights();
            }
            foreach (var r in GetComponentsInChildren<Renderer>()) if (r is not ParticleSystemRenderer) _truckParts.Add((r, r.forceRenderingOff));
            _cam.enabled = true;
            HideBodies();
            SpawnMovers();
            if (!brief)
            {
                _engine.clip = TruckSounds.Engine();
                _engine.volume = 0f;
                _engine.Play();
                _rainSound.clip = MenuSounds.Rain();
                _rainSound.volume = 0f;
                _rainSound.Play();
            }
            LateUpdate();
        }

        void BuildLights()
        {
            Light Make(string name, LightType type, Vector3 at, Color color, float intensity, float range)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                go.transform.localPosition = at;
                var l = go.AddComponent<Light>();
                l.type = type;
                l.color = color;
                l.intensity = intensity;
                l.range = range;
                l.enabled = false;
                return l;
            }
            _headlights = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var l = _headlights[i] = Make("Phare (lumière)", LightType.Spot, new Vector3(i == 0 ? -0.85f : 0.85f, 0.95f, -5.85f), new Color(1f, 0.93f, 0.78f), 60f, 30f);
                l.spotAngle = 55f;
                l.transform.localRotation = Quaternion.Euler(5f, 180f, 0f);
            }
            _reverse = Make("Feux de recul", LightType.Point, new Vector3(0f, 0.9f, 3.7f), new Color(0.95f, 0.97f, 1f), 3f, 7f);
            _stop = Make("Feux stop", LightType.Point, new Vector3(0f, 0.9f, 3.7f), new Color(1f, 0.08f, 0.04f), 6f, 7f);
            if (_truck.rainMaterial == null) return;
            var rain = new GameObject("Pluie");
            rain.transform.SetParent(transform.parent, false);
            _rain = rain.AddComponent<ParticleSystem>();
            _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = _rain.main;
            main.loop = true;
            main.startLifetime = 0.5f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.01f, 0.018f);
            main.startColor = new Color(0.75f, 0.8f, 0.92f, 0.45f);
            main.maxParticles = 600;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = _rain.emission;
            emission.rateOverTime = 1200f;
            var shape = _rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(8f, 0.2f, 7f);
            var fall = _rain.velocityOverLifetime;
            fall.enabled = true;
            fall.space = ParticleSystemSimulationSpace.World;
            fall.x = new ParticleSystem.MinMaxCurve(-1.2f, -0.8f);
            fall.y = new ParticleSystem.MinMaxCurve(-15f, -12f);
            fall.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var renderer = rain.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.02f;
            renderer.lengthScale = 2f;
            renderer.sharedMaterial = _truck.rainMaterial;
        }

        /// <summary>Téléportés devant l'hôtel (sous le noir) : on rend la caméra du joueur et on range le décor.</summary>
        void PackUp()
        {
            if (_cam != null) _cam.enabled = false;
            transform.SetPositionAndRotation(_home, _homeRot);
            MovingTruck.DoorsOverride = null;
            foreach (var (r, off) in _hidden) if (r != null) r.forceRenderingOff = off;
            foreach (var (r, off) in _truckParts) if (r != null) r.forceRenderingOff = off;
            _hidden.Clear();
            _truckParts.Clear();
            foreach (var m in _movers) if (m.root != null) Destroy(m.root.gameObject);
            _movers.Clear();
            if (HotelGate.Instance != null) HotelGate.Instance.SetOpen(0f);
            if (_headlights != null) foreach (var l in _headlights) l.enabled = false;
            if (_reverse != null) _reverse.enabled = _stop.enabled = false;
            if (_rain != null) _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_engine != null) _engine.Stop();
            if (_rainSound != null) _rainSound.Stop();
        }

        void Stop()
        {
            PackUp();
            _playing = IsPlaying = false;
        }

        /// <summary>Les vrais joueurs sont cachés le temps du film : des copies jouent leur rôle.</summary>
        void HideBodies()
        {
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p == null || p.bodyRenderers == null) continue;
                foreach (var r in p.bodyRenderers)
                    if (r != null)
                    {
                        _hidden.Add((r, r.forceRenderingOff));
                        r.forceRenderingOff = true;
                    }
            }
        }

        /// <summary>Une copie du corps de chaque joueur, dans la couleur de sa combinaison.</summary>
        void SpawnMovers()
        {
            var players = new List<PlayerNetwork>(PlayerNetwork.All.Values);
            players.Sort((a, b) => a.Seat.Value.CompareTo(b.Seat.Value));
            foreach (var p in players)
            {
                if (p == null || p.IsDead || _movers.Count >= 5) continue;
                var body = p.GetComponent<PlayerBodyAnimator>();
                if (body == null || body.rig == null) continue;
                var source = body.rig;
                var copy = Instantiate(source.gameObject);
                copy.name = "Copie de " + p.DisplayName;
                foreach (var c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
                var rig = copy.GetComponent<HumanRig>();
                rig.CopyRest(source);
                // Couleur de la combinaison (passée par un bloc de propriétés, que la copie n'a pas).
                var src = source.GetComponentsInChildren<Renderer>(true);
                var dst = copy.GetComponentsInChildren<Renderer>(true);
                var block = new MaterialPropertyBlock();
                for (int r = 0; r < src.Length && r < dst.Length; r++)
                {
                    src[r].GetPropertyBlock(block);
                    dst[r].SetPropertyBlock(block);
                    dst[r].forceRenderingOff = false;
                }
                var mover = new Mover { root = copy.transform, rig = rig, index = _movers.Count };
                if (body.handTorch != null)
                {
                    var from = source.GetComponentsInChildren<Transform>(true);
                    var to = copy.GetComponentsInChildren<Transform>(true);
                    int at = System.Array.IndexOf(from, body.handTorch.transform);
                    if (at >= 0 && at < to.Length) mover.torch = to[at].gameObject;
                }
                if (mover.torch != null) mover.torch.SetActive(false);
                var lamp = new GameObject("Faisceau").AddComponent<Light>();
                lamp.transform.SetParent(copy.transform, false);
                lamp.type = LightType.Spot;
                lamp.spotAngle = 42f;
                lamp.innerSpotAngle = 14f;
                lamp.range = 34f;
                lamp.intensity = 90f;
                lamp.color = new Color(1f, 0.95f, 0.84f);
                lamp.enabled = false;
                mover.lamp = lamp;
                int seat = Mathf.Clamp(p.Seat.Value, 0, _truck.seats.Length - 1);
                mover.seat = _truck.seats[seat] != null ? _truck.seats[seat].position : T(0f, 1f, 0f);
                mover.seatRot = _truck.seats[seat] != null ? _truck.seats[seat].rotation : _homeRot;
                _movers.Add(mover);
            }
            // De front au bord du plancher, dans la largeur des portes.
            for (int i = 0; i < _movers.Count; i++) _movers[i].door = T((i - (_movers.Count - 1) / 2f) * 0.56f, 1f, 2.6f);
        }

        // ------------------------------------------------------------------
        // Le film
        // ------------------------------------------------------------------

        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        void LateUpdate()
        {
            if (!_playing) return;
            float t = _from + Time.time - _start;
            var gm = GameManager.Instance;
            // Passé, ou l'hôte est en avance : la partie a déjà commencé.
            if (!_arrived && (t >= FullDuration || gm != null && gm.Phase.Value != GamePhase.Attente))
            {
                _arrived = true;
                _endAt = Mathf.Min(t, FullDuration);
                PackUp();
            }
            if (_arrived)
            {
                if (t >= _endAt + 1.4f) Stop();
                return;
            }
            Skip(gm, t);
            Sounds(t);
            Truck(t);
            foreach (var m in _movers) Move(m, t);
            Shot(t);
            _lastFilm = t;
        }

        void Skip(GameManager gm, float t)
        {
            bool held = Keyboard.current != null && Keyboard.current.spaceKey.isPressed && t - _from > 0.5f;
            _held = held ? _held + Time.deltaTime : 0f;
            if (_voted || _held < HoldToSkip || gm == null) return;
            _voted = true;
            gm.SkipTruckRpc();
        }

        bool Now(float at, float t) => _lastFilm < at && t >= at;

        void Play(string file, System.Func<AudioClip> otherwise, float volume)
        {
            var clip = file != null ? ProceduralAudio.Custom(file) : null;
            if (clip == null) clip = otherwise?.Invoke();
            if (clip != null) _audio.PlayOneShot(clip, volume);
        }

        void Sounds(float t)
        {
            bool inside = t is > 1.6f and < 3f;
            _muffled.enabled = inside;
            _engine.volume = t < 4f ? 0.6f * Mathf.Clamp01(t / 0.4f) : Mathf.Lerp(0.6f, 0f, (t - 4f) / 0.5f);
            _engine.pitch = t < 1.6f ? 1.15f : t < 3f ? 1f : t < 3.7f ? 0.95f : 0.8f;
            _rainSound.volume = (inside ? 0.12f : 0.4f) * Mathf.Clamp01(t / 0.4f) * (1f - Smooth(3.9f, 5f, t));
            if (Now(2f, t)) Play(null, ProceduralAudio.Clang, 0.35f);
            if (Now(2.9f, t)) Play(null, ProceduralAudio.Clang, 0.18f);
            if (Now(3f, t) || Now(3.4f, t)) Play(null, TruckSounds.ReverseBeep, 0.35f);
            if (Now(3.62f, t)) Play("Camion_Frein", TruckSounds.Brake, 0.9f);
            if (Now(4f, t)) Play("Camion_Portes_Ouvrent", ProceduralAudio.DoorCreak, 1f);
            for (int i = 0; i < _movers.Count; i++)
            {
                if (Now(5.7f + i * 0.05f, t)) Play(null, ProceduralAudio.StoneStep, 0.35f);
                if (Now(LampAt(i) + 0.45f, t)) Play("Lampe_Torche_On_" + (i % 4 + 1), null, 0.9f);
            }
            if (Now(6.6f, t)) Play(null, ProceduralAudio.Stinger, 0.15f);
        }

        static float JumpAt(int i) => 5.2f + i * 0.05f;
        static float LampAt(int i) => 5.5f + i * 0.15f;

        void Truck(float t)
        {
            Vector3 at = _home;
            var rot = _homeRot;
            if (t < 1.6f)
            {
                // Il arrive par le bout de la rue, l'avant vers nous.
                at = M(Mathf.Lerp(-34f, -22f, t / 1.6f), 0f, 7.5f);
                rot = _homeRot * Quaternion.Euler(Mathf.Sin(t * 9f) * 0.3f, -90f, Mathf.Sin(t * 6f) * 0.4f);
            }
            else if (t is >= 3f and < 4f)
            {
                // Il recule jusqu'au trottoir ; la caisse pique du nez au coup de frein.
                float k = Mathf.Clamp01((t - 3f) / 0.7f);
                at = T(0f, 0f, -2.4f * (1f - k) * (1f - k * 0.4f));
                rot = _homeRot * Quaternion.Euler(t > 3.62f ? Mathf.Sin((t - 3.62f) / 0.38f * Mathf.PI) * 1f : 0f, 0f, 0f);
            }
            transform.SetPositionAndRotation(at, rot);
            foreach (var l in _headlights) l.enabled = t < 1.6f || t is >= 3f and < 4f;
            _reverse.enabled = t is >= 3f and < 3.6f;
            _stop.enabled = t is >= 3.6f and < 4f;
            // Les deux battants partent à 4,15 et claquent contre la caisse à 5,15.
            float open = Mathf.Clamp01((t - 4.15f) / 1f);
            MovingTruck.DoorsOverride = open * open * (3f - 2f * open) * 165f;
            if (Now(2f, t)) _truck.Jolt(28f);
            if (Now(2.9f, t)) _truck.Jolt(-14f);
            if (HotelGate.Instance != null) HotelGate.Instance.SetOpen(Smooth(5f, 6.4f, t));
            if (_rain != null)
            {
                bool rains = t < 1.6f || t is >= 3f and < 4f;
                if (rains && !_rain.isPlaying) _rain.Play();
                else if (!rains && _rain.isPlaying) _rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            // Le dernier plan est derrière l'équipe : le camion n'est plus dans le champ.
            bool hide = t >= 6.45f;
            foreach (var (r, off) in _truckParts) if (r != null) r.forceRenderingOff = hide || off;
        }

        void Move(Mover m, float t)
        {
            var sheet = PoseLibrary.Load("Equipe");
            PoseLibrary.Clip Clip(string name) => sheet != null && sheet.clips.TryGetValue(name, out var c) ? c : null;
            var toHotel = _homeRot;
            float jump = JumpAt(m.index), lampAt = LampAt(m.index);
            bool lit = false;
            m.root.gameObject.SetActive(t >= 1.6f && t < 3f || t >= 4f);
            Vector3 at;
            if (t < 4.3f)
            {
                // Assis sur les bancs : les secousses, chacun avec un petit décalage.
                m.root.SetPositionAndRotation(m.seat, m.seatRot);
                m.rig.Animate(RigPose.Debout, 0f, 0f);
                m.rig.ApplySheet(Clip("Cabine"), Mathf.Max(0f, t - 1.6f) + (t > 3f ? 1.55f : 0f) + m.index * 0.05f);
                m.last = m.seat;
                return;
            }
            if (t < jump)
            {
                // Debout, en silhouette, jusqu'au bord du plancher.
                float k = Smooth(4.3f, jump - 0.05f, t);
                at = Vector3.Lerp(m.seat, m.door, k);
                m.root.SetPositionAndRotation(at, Quaternion.Slerp(m.seatRot, toHotel, Smooth(4.3f, 4.7f, t)));
                float step = Vector3.Distance(at, m.last);
                m.last = at;
                m.rig.Animate(RigPose.Marche, step / Mathf.Max(Time.deltaTime, 0.001f), step);
                m.rig.ApplySheet(Clip("Cabine"), 0.2f, true, Vector3.zero, 1f - Smooth(4.3f, 4.75f, t));
                return;
            }
            // Le saut (la fiche fait tomber le corps de 1 m et avancer de 1 m), puis la lampe.
            at = new Vector3(m.door.x, _home.y, m.door.z) + toHotel * Vector3.forward * 0.15f;
            m.root.SetPositionAndRotation(at, toHotel);
            m.rig.Animate(RigPose.Debout, 0f, 0f);
            m.rig.ApplySheet(Clip("Saut"), t - jump);
            var light = Clip("AllumeLampe");
            if (t >= lampAt) m.rig.ApplySheet(light, t - lampAt, false, Vector3.zero, Mathf.Clamp01((t - lampAt) / 0.15f));
            lit = t >= lampAt + 0.45f;
            if (m.torch != null && m.torch.activeSelf != lit) m.torch.SetActive(lit);
            m.lamp.enabled = lit;
            if (!lit) return;
            var hand = m.rig.elbowR != null ? m.rig.elbowR.TransformPoint(new Vector3(0f, -0.3f, 0.1f)) : at + Vector3.up * 1.2f;
            // Braquée vers l'objectif au moment du clic, puis vers la façade.
            var aim = Vector3.Slerp(_cam.transform.position - hand, toHotel * new Vector3((m.index - 1.5f) * 0.12f, 0.16f, 1f), Smooth(lampAt + 0.6f, 6.5f, t));
            m.lamp.transform.SetPositionAndRotation(hand + aim.normalized * 0.12f, Quaternion.LookRotation(aim));
        }

        void Shot(float t)
        {
            Vector3 eye, look;
            float fov, shake = 0f;
            if (t < 1.6f) { eye = M(-19f, 0.35f, 9.5f); look = M(-27f, 1f, 7.5f); fov = 50f; shake = Smooth(0.9f, 1.5f, t) * 0.02f; }
            else if (t < 3f)
            {
                eye = T(0f, 2.45f, 2.6f);
                look = T(0f, 2.05f, -2.4f);
                fov = 62f;
                shake = 0.006f + 0.05f * Mathf.Max(Bump(t, 2f), 0.5f * Bump(t, 2.9f));
            }
            else if (t < 4f) { eye = M(6f, 0.9f, 2f); look = M(0f, 1.4f, 6.5f); fov = 45f; shake = 0.03f * Bump(t, 3.62f); }
            else if (t < 5.2f) { eye = T(0f, 2.6f, -0.6f); look = T(-0.5f, 3.1f, 8.6f); fov = 55f; }
            else if (t < 6.45f) { eye = M(0.6f, 1.2f, 1.2f); look = M(0f, 1.45f, 5f); fov = 50f; }
            else
            {
                float k = Mathf.Clamp01((t - 6.45f) / 0.75f);
                eye = M(0f, Mathf.Lerp(1.6f, 2.6f, k), Mathf.Lerp(6f, 6.4f, k));
                look = T(-1.6f, 5.6f, 20f);
                fov = 48f;
            }
            eye += new Vector3(Mathf.PerlinNoise(t * 30f, 1f) - 0.5f, Mathf.PerlinNoise(2f, t * 30f) - 0.5f, 0f) * (shake * 2f);
            _cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye));
            _cam.fieldOfView = fov;
            if (_rain != null) _rain.transform.position = eye + Vector3.ProjectOnPlane(look - eye, Vector3.up).normalized * 4f + Vector3.up * 4f;
        }

        static float Bump(float t, float at) => t < at ? 0f : Mathf.Exp(-(t - at) * 9f);

        // ------------------------------------------------------------------
        // Fondus, bandeau de l'étage, « Maintenir Espace »
        // ------------------------------------------------------------------

        void OnGUI()
        {
            if (!_playing) return;
            float t = _from + Time.time - _start;
            GUI.depth = -1000;
            var old = GUI.color;
            float black = _arrived ? 1f - Mathf.Clamp01((t - _endAt - 0.4f) / 0.7f)
                : Mathf.Max(1f - Mathf.Clamp01((t - _from) / 0.25f), Smooth(6.9f, FullDuration, t));
            if (black > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, black);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            GUI.color = old;
            float s = Screen.height / 1080f, w = Screen.width;
            // Une seule phrase : le nom de l'étage (elle reste pendant le noir, le temps d'être lue).
            float band = _arrived ? 1f - Mathf.Clamp01((t - _endAt - 0.8f) / 0.5f) : Smooth(6.5f, 6.65f, t);
            if (band > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, band);
                var r = new Rect(w / 2f - 430f * s, Screen.height * 0.74f, 860f * s, 76f * s);
                UiKit.Panel(r, new Color32(0xFF, 0xD1, 0x26, 255), new Color32(0xFF, 0xD1, 0x26, 255), 4, 0);
                var style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(34f * s), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                style.normal.textColor = new Color32(0x2A, 0x1A, 0x08, 255);
                GUI.Label(r, _title, style);
                GUI.color = old;
            }
            if (_arrived || t - _from < 0.5f || t > 6.4f) return;
            var hint = new Rect(w - 360f * s, Screen.height - 74f * s, 320f * s, 40f * s);
            var small = new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(20f * s), alignment = TextAnchor.MiddleRight };
            small.normal.textColor = new Color(1f, 1f, 1f, 0.75f);
            GUI.Label(hint, _voted ? "On attend les autres..." : "Maintenir Espace", small);
            if (_held > 0f && !_voted)
            {
                GUI.color = new Color(1f, 0.82f, 0.15f, 0.9f);
                GUI.DrawTexture(new Rect(hint.x + hint.width * (1f - Mathf.Clamp01(_held / HoldToSkip)), hint.yMax, hint.width * Mathf.Clamp01(_held / HoldToSkip), 3f * s), Texture2D.whiteTexture);
                GUI.color = old;
            }
        }
    }
}
