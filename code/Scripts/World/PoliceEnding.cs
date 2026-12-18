using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Monsters;
using HotelDeNuit.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HotelDeNuit.World
{
    /// <summary>
    /// La fin du Level 10 (45 s, chez chaque joueur, lancée par GameManager.EndingStart), devant l'hôtel du Level 1 :
    ///   1. le fourgon de police arrive dans la rue, gyrophares, coup de frein ; deux agents descendent ;
    ///   2. l'équipe sort de l'hôtel avec le « fantôme », mains liées, la lampe-projecteur encore sur la tête ;
    ///   3. gros plan : un déménageur lui retire le masque (éclair) — c'est Edmond Valcourt, le directeur ;
    ///   4. traversée jusqu'au fourgon, plan large sous les gyrophares ; l'arrestation, sa dernière réplique ;
    ///   5. les portes claquent, le fourgon repart, l'équipe salue sur le trottoir ; carton final.
    /// Acteurs : copies des corps des joueurs (couleur de leur combinaison) et des modèles du builder (Valcourt, agents).
    /// Le camion du lobby est caché le temps du film.
    /// </summary>
    public class PoliceEnding : MonoBehaviour
    {
        public const float Duration = 33.5f;

    // Les 30 secondes de cinématique, puis 3,5 secondes de carton final.
    const float WalkStart = 6.2f;
    const float UnmaskAt = 10.3f;
    const float UnmaskEnd = 13.6f;
    const float Board = 16.6f;
    const float DoorsShut = 23.4f;
    const float VanLeaves = 26f;

    const float FadeOut = 29f;
    const float CardAt = 30f;

        [Tooltip("Modèles inactifs (Level10Builder) : Edmond Valcourt et les deux agents.")]
        public HumanRig valcourtModel;
        public HumanRig[] agentModels;

        public static bool IsPlaying { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsPlaying = false;

        // Repères du Level 1 : porte de l'hôtel, portail, trottoir, rue.
        static readonly Vector3 HotelDoor = new(0f, 0f, -10.6f);
        static readonly Vector3 Gate = new(0f, 0f, -25.2f);
        static readonly Vector3 Sidewalk = new(-1.4f, 0f, -29.6f);
        const float StreetZ = -34f, VanStopX = 2f, WalkSpeed = 1.6f;
        static readonly Vector3 VanBack = new(-1.15f, 0f, StreetZ);

        // Le minutage.
        const float WalkStart = 9.5f, UnmaskAt = 13.2f, UnmaskEnd = 16.2f, Board = 31.4f, DoorsShut = 33.2f, VanLeaves = 35.6f;
        const float FadeOut = 41.2f, CardAt = 41.8f;

        class Actor
        {
            public Transform root;
            public HumanRig rig;
            public Vector3 last;
            public bool hasLast;
        }

        float _start = -1f;
        Camera _cam;
        AudioSource _siren, _sfx, _engine;
        Transform _set;
        StageKit.Van _van;
        Actor _valcourt;
        readonly List<Actor> _police = new();
        readonly List<Actor> _team = new();
        readonly List<(Renderer r, bool off)> _hidden = new();
        Transform _mask, _rope;
        Light _maskLight, _fill, _faceLight, _rimLight, _flash, _vanLamp, _arrestKey, _arrestRim;
        FilmMix _mix;
        Renderer _ceilingLamp;
        bool _teamLined;
        bool _brakeSound, _doorsOpenSound, _doorsShutSound, _flashSound, _cabSound;
        Vector3[] _teamAtVan;

        float Now => GameManager.Instance != null ? GameManager.Instance.ServerNow : Time.time;

        void Update()
        {
            var gm = GameManager.Instance;
            float start = gm != null ? gm.EndingStart.Value : -1f;
            bool playing = start >= 0f && Now - start < Duration + 0.5f;
            if (playing && !Mathf.Approximately(start, _start)) Begin(start);
            if (!playing && _start >= 0f) Stop();
        }

        // ------------------------------------------------------------------
        // Mise en place
        // ------------------------------------------------------------------

        void Begin(float start)
        {
            Stop();
            _start = start;
            IsPlaying = true;
            if (_cam == null)
            {
                var go = new GameObject("Caméra de la fin (police)");
                go.transform.SetParent(transform, false);
                _cam = go.AddComponent<Camera>();
                _cam.depth = 60f;
                _cam.nearClipPlane = 0.05f;
                _cam.farClipPlane = 300f;
                var data = go.AddComponent<UniversalAdditionalCameraData>();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                _siren = NewSource(true);
                _engine = NewSource(true);
                _sfx = NewSource(false);
            }
            _mix ??= new FilmMix(gameObject);
            _teamLined = false;
            _cam.enabled = true;
            var me = PlayerNetwork.Local;
            if (me != null) me.Controller.inputLocked = true;

            if (MovingTruck.Instance != null)
                foreach (var r in MovingTruck.Instance.GetComponentsInChildren<Renderer>())
                {
                    _hidden.Add((r, r.forceRenderingOff));
                    r.forceRenderingOff = true;
                }

            _set = new GameObject("Décor de la fin (police)").transform;
            _van = StageKit.PoliceVan(_set);
            _valcourt = SpawnModel(valcourtModel, "Edmond Valcourt", new Color(0.08f, 0.08f, 0.09f));
            for (int i = 0; i < 2; i++)
                _police.Add(SpawnModel(agentModels != null && i < agentModels.Length ? agentModels[i] : null, "Agent " + (i + 1), new Color(0.08f, 0.1f, 0.22f)));
            SpawnTeam();
            _teamAtVan = null;

            // Le masque du fantôme : la lampe-projecteur de laiton, allumée.
            _mask = new GameObject("Masque du fantôme").transform;
            _mask.SetParent(_set, false);
            var brass = StageKit.Mat("LaitonMasque", new Color(0.42f, 0.3f, 0.12f), 0.5f);
            StageKit.Part(PrimitiveType.Cube, "Boîtier", _mask, Vector3.zero, new Vector3(0.28f, 0.26f, 0.3f), brass);
            StageKit.Part(PrimitiveType.Cylinder, "Cheminée", _mask, new Vector3(0f, 0.17f, -0.04f), new Vector3(0.09f, 0.06f, 0.09f), brass);
            StageKit.Part(PrimitiveType.Cylinder, "Objectif", _mask, new Vector3(0f, 0f, 0.19f), new Vector3(0.17f, 0.05f, 0.17f),
                StageKit.Mat("LentilleMasque", new Color(1f, 0.95f, 0.8f), 0.9f, new Color(0.45f, 0.4f, 0.3f)), new Vector3(90f, 0f, 0f));
            _maskLight = NewLight(_mask, "Lueur du masque", new Vector3(0f, 0f, 0.9f), new Color(1f, 0.92f, 0.75f), 1.5f, 4f);
            _rope = StageKit.Part(PrimitiveType.Cylinder, "Corde aux poignets", _set, Vector3.zero, new Vector3(0.07f, 0.09f, 0.07f),
                StageKit.Mat("CordeMains", new Color(0.62f, 0.5f, 0.3f), 0.1f)).transform;

            // Lumières de tournage : une douce qui suit le groupe, une pour le gros plan, l'éclair du démasquage.
            _fill = NewLight(_set, "Lumière qui suit le groupe", Vector3.zero, new Color(1f, 0.82f, 0.62f), 0f, 7f);
            // Gros plan : une lumière chaude de côté qui éclaire, une froide derrière qui détache.
            _faceLight = NewLight(_set, "Lumière du gros plan (de côté)", Vector3.zero, new Color(1f, 0.78f, 0.59f), 0f, 3f);
            _rimLight = NewLight(_set, "Contre-jour du gros plan", Vector3.zero, new Color(0.47f, 0.59f, 1f), 0f, 3.5f);
            // L'arrestation : l'intérieur du fourgon est allumé derrière lui.
            _arrestKey = NewLight(_set, "Lumière de l'arrestation", new Vector3(-3.6f, 2.3f, StreetZ + 2.1f), new Color(1f, 0.8f, 0.6f), 0f, 6f);
            _arrestRim = NewLight(_set, "Contre-jour de l'arrestation", new Vector3(0.2f, 2.1f, StreetZ), new Color(1f, 0.88f, 0.7f), 0f, 4.5f);
            _ceilingLamp = StageKit.Part(PrimitiveType.Cube, "Plafonnier du fourgon", _van.root, new Vector3(0.2f, 2.34f, 0f), new Vector3(2.2f, 0.04f, 0.9f),
                StageKit.Mat("PlafonnierFourgon", new Color(1f, 0.93f, 0.8f), 0.3f, new Color(3.2f, 2.7f, 2f))).GetComponent<Renderer>();
            StageKit.Part(PrimitiveType.Cube, "Fond éclairé du fourgon", _van.root, new Vector3(1.27f, 1.5f, 0f), new Vector3(0.02f, 1.7f, 1.8f),
                StageKit.Mat("FondFourgonAllume", new Color(0.8f, 0.72f, 0.6f), 0.2f, new Color(0.5f, 0.42f, 0.3f)));
            _flash = NewLight(_set, "Éclair du démasquage", Vector3.zero, Color.white, 0f, 9f);
            _vanLamp = NewLight(_set, "Lampe à l'arrière du fourgon", Vector3.zero, new Color(0.85f, 0.9f, 1f), 0f, 6f);

            _siren.clip = StageKit.Siren();
            _siren.volume = 0f;
            _siren.Play();
            _engine.clip = TruckSounds.Engine();
            _engine.volume = 0f;
            _engine.Play();
            _brakeSound = _doorsOpenSound = _doorsShutSound = _flashSound = _cabSound = false;
            Pose(0f);
        }

        AudioSource NewSource(bool loop)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.spatialBlend = 0f;
            a.loop = loop;
            a.playOnAwake = false;
            return a;
        }

        static Light NewLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            return l;
        }

        void Stop()
        {
            if (_cam != null) _cam.enabled = false;
            if (_siren != null) _siren.Stop();
            if (_engine != null) _engine.Stop();
            _mix?.Stop();
            foreach (var (r, off) in _hidden) if (r != null) r.forceRenderingOff = off;
            _hidden.Clear();
            _team.Clear();
            _police.Clear();
            _valcourt = null;
            if (_set != null) Destroy(_set.gameObject);
            _set = null;
            if (HotelGate.Instance != null) HotelGate.Instance.SetOpen(0f);
            if (_start >= 0f && PlayerNetwork.Local != null) PlayerNetwork.Local.Controller.inputLocked = false;
            _start = -1f;
            IsPlaying = false;
        }

        void OnDestroy()
        {
            if (_start >= 0f) Stop();
        }

        /// <summary>Copie d'un modèle du builder ; à défaut, le corps du joueur local, teint dans « fallback ».</summary>
        Actor SpawnModel(HumanRig model, string name, Color fallback)
        {
            if (model == null) return CopyPlayerBody(name, fallback);
            var copy = Instantiate(model.gameObject, _set);
            copy.name = name;
            copy.SetActive(true);
            return new Actor { root = copy.transform, rig = copy.GetComponent<HumanRig>() };
        }

        Actor CopyPlayerBody(string name, Color color)
        {
            var me = PlayerNetwork.Local;
            var body = me != null ? me.GetComponent<PlayerBodyAnimator>() : null;
            if (body == null || body.rig == null) return null;
            var copy = Instantiate(body.rig.gameObject, _set);
            copy.name = name;
            foreach (var c in copy.GetComponentsInChildren<Collider>()) Destroy(c);
            var rig = copy.GetComponent<HumanRig>();
            rig.CopyRest(body.rig);
            var block = new MaterialPropertyBlock();
            var src = body.rig.GetComponentsInChildren<Renderer>(true);
            var dst = copy.GetComponentsInChildren<Renderer>(true);
            for (int r = 0; r < src.Length && r < dst.Length; r++)
            {
                src[r].GetPropertyBlock(block);
                if (!block.isEmpty) block.SetColor("_BaseColor", color);
                dst[r].SetPropertyBlock(block);
                dst[r].forceRenderingOff = false;
            }
            foreach (var child in copy.GetComponentsInChildren<Transform>(true))
                if (child.name.Contains("Lampe")) child.gameObject.SetActive(false);
            return new Actor { root = copy.transform, rig = rig };
        }

        /// <summary>L'équipe : une copie du corps de chaque joueur, dans la couleur de sa combinaison.</summary>
        void SpawnTeam()
        {
            var players = new List<PlayerNetwork>(PlayerNetwork.All.Values);
            players.Sort((a, b) => a.OwnerClientId.CompareTo(b.OwnerClientId));
            if (players.Count == 0 && PlayerNetwork.Local != null) players.Add(PlayerNetwork.Local);
            for (int i = 0; i < players.Count && i < 4; i++)
            {
                var a = CopyPlayerBody("Déménageur " + players[i].DisplayName, players[i].PlayerColor);
                if (a != null) _team.Add(a);
            }
        }

        // ------------------------------------------------------------------
        // Trajets
        // ------------------------------------------------------------------

        /// <summary>Distance parcourue par le groupe depuis la porte de l'hôtel (il s'arrête pour le démasquage).</summary>
        static float WalkDistance(float t)
        {
            if (t < WalkStart) return 0f;
            if (t < UnmaskAt) return (t - WalkStart) * WalkSpeed;
            if (t < UnmaskEnd) return (UnmaskAt - WalkStart) * WalkSpeed;
            return (t - UnmaskEnd + UnmaskAt - WalkStart) * WalkSpeed;
        }

        static readonly Vector3[] Path = { HotelDoor, Gate, Sidewalk, VanBack };

        static Vector3 PathPoint(float d, out Vector3 dir, out bool arrived)
        {
            arrived = false;
            for (int i = 0; i < Path.Length - 1; i++)
            {
                float len = Vector3.Distance(Path[i], Path[i + 1]);
                dir = (Path[i + 1] - Path[i]).normalized;
                if (d <= len) return Path[i] + dir * d;
                d -= len;
            }
            dir = Vector3.right;
            arrived = true;
            return VanBack;
        }

        static float PathLength()
        {
            float total = 0f;
            for (int i = 0; i < Path.Length - 1; i++) total += Vector3.Distance(Path[i], Path[i + 1]);
            return total;
        }

        static float ArriveTime => UnmaskEnd + PathLength() / WalkSpeed - (UnmaskAt - WalkStart);

        static float Smooth(float a, float b, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, t));

        /// <summary>Déplace un acteur et l'anime (il marche s'il a bougé depuis la dernière image).</summary>
        static void Place(Actor a, Vector3 pos, Quaternion rot, bool visible)
        {
            if (a == null) return;
            if (a.root.gameObject.activeSelf != visible) a.root.gameObject.SetActive(visible);
            if (!visible) { a.hasLast = false; return; }
            float dist = a.hasLast ? Vector3.Distance(new Vector3(pos.x, 0f, pos.z), new Vector3(a.last.x, 0f, a.last.z)) : 0f;
            a.root.SetPositionAndRotation(pos, rot);
            bool moving = dist > 0.0015f && Time.deltaTime > 0f;
            float speed = moving ? dist / Mathf.Max(Time.deltaTime, 0.001f) : 0f;
            a.rig.Animate(moving ? RigPose.Marche : RigPose.Debout, speed, dist);
            a.last = pos;
            a.hasLast = true;
        }

        // ------------------------------------------------------------------
        // Le film
        // ------------------------------------------------------------------

        void LateUpdate()
        {
            if (_start < 0f || _set == null) return;
            Pose(Now - _start);
        }

        void Pose(float t)
        {
            float arrive = ArriveTime;

            // --- Le fourgon : il arrive (1,5 → 7,6 s), coup de frein, puis repart (33,6 s →) ---
            float vanX;
            if (t < 7.6f) vanX = Mathf.Lerp(-48f, VanStopX, 1f - Mathf.Pow(1f - Mathf.Clamp01((t - 1.5f) / 6.1f), 2.4f));
            else if (t < VanLeaves) vanX = VanStopX;
            else { float u = t - VanLeaves; vanX = VanStopX + u * u * 1.6f; }
            float dip = t > 7.3f && t < 8.4f ? -Mathf.Sin((t - 7.3f) / 1.1f * Mathf.PI) * 1.8f : 0f;
            if (t > VanLeaves && t < VanLeaves + 1f) dip = Mathf.Sin((t - VanLeaves) * Mathf.PI) * 1.2f;
            float prevX = _van.root.position.x;
            _van.root.SetPositionAndRotation(new Vector3(vanX, 0f, StreetZ), Quaternion.Euler(0f, 0f, dip));
            foreach (var w in _van.wheels) w.Rotate(0f, 0f, -(vanX - prevX) / 0.38f * Mathf.Rad2Deg, Space.Self);
            StageKit.Flash(_van, t, true);
            float doors = Smooth(DoorsShut - 9f, DoorsShut - 8.3f, t) * (1f - Smooth(DoorsShut - 0.4f, DoorsShut, t));
            _van.doorLeft.localRotation = Quaternion.Euler(0f, -doors * 115f, 0f);
            _van.doorRight.localRotation = Quaternion.Euler(0f, doors * 115f, 0f);

            // Sons.
            if (t > 7.3f && !_brakeSound) { _brakeSound = true; _sfx.PlayOneShot(TruckSounds.Brake(), 0.8f); }
            if (t > 8.5f && !_cabSound) { _cabSound = true; _sfx.PlayOneShot(ProceduralAudio.DoorClose(), 0.6f); }
            if (t > DoorsShut - 9f && !_doorsOpenSound) { _doorsOpenSound = true; _sfx.PlayOneShot(ProceduralAudio.DoorCreak(), 0.7f); }
            if (t > DoorsShut - 0.1f && !_doorsShutSound) { _doorsShutSound = true; _sfx.PlayOneShot(ProceduralAudio.DoorClose(), 1f); }
            _siren.volume = t < 7.6f ? Mathf.Lerp(0.1f, 0.55f, t / 7.6f) : t < 9f ? Mathf.Lerp(0.55f, 0f, (t - 7.6f) / 1.4f)
                : t < VanLeaves ? 0f : Mathf.Lerp(0.55f, 0.05f, (t - VanLeaves) / 7f);
            _engine.volume = t < 8f ? 0.35f : t < VanLeaves ? Mathf.Lerp(0.16f, 0.26f, Smooth(arrive - 6f, arrive, t)) : Mathf.Lerp(0.4f, 0.05f, (t - VanLeaves) / 7f);
            // Le fond de la scène : la nuit, les pas, les gyrophares, la radio de police ; une note grave sous le démasquage.
            _mix.Frame(t, false);
            _mix.Bed("nuit", FilmSounds.Night, 0.5f);
            if (t > 8f && t < VanLeaves) _mix.Bed("gyrophare", FilmSounds.Neon, 0.05f);
            if (t > UnmaskAt - 0.6f && t < UnmaskEnd + 1.5f) _mix.Bed("grave", FilmSounds.Drone, 0.9f);
            if (t > arrive && t < Board) _mix.Bed("grave", FilmSounds.Drone, 0.5f);
            for (float s = WalkStart; s < arrive; s += 0.44f)
                if (s < UnmaskAt || s > UnmaskEnd) _mix.Hit(s, ProceduralAudio.StoneStep, 0.16f);
            foreach (var at in new[] { 10.2f, 17.4f, 20.6f, 23.6f, 32.4f }) _mix.Hit(at, () => ProceduralAudio.CustomVariant("Equipier_Talkie"), 0.22f);
            _mix.Hit(UnmaskAt + 0.15f, FilmSounds.Stretch, 0.25f);
            _mix.Hit(UnmaskAt + 0.7f, FilmSounds.Snap, 0.6f);
            _mix.Hit(UnmaskAt + 0.85f, ProceduralAudio.Gasp, 0.3f);
            _mix.Hit(arrive + 0.3f, ProceduralAudio.KeyJingle, 0.35f);
            _mix.Hit(Board + 0.2f, ProceduralAudio.StoneStep, 0.35f);
            _mix.Hit(Board + 0.7f, FilmSounds.Bricks, 0.08f);
            _engine.pitch = t > VanLeaves ? 1f + Mathf.Clamp01((t - VanLeaves) / 3f) * 0.4f : 0.9f;

            // Le portail s'ouvre devant le groupe.
            float gateAt = UnmaskEnd + (Vector3.Distance(HotelDoor, Gate) - (UnmaskAt - WalkStart) * WalkSpeed) / WalkSpeed;
            if (HotelGate.Instance != null) HotelGate.Instance.SetOpen(Smooth(gateAt - 2.6f, gateAt - 1f, t));

            // --- Valcourt ---
            var center = PathPoint(WalkDistance(t), out var dir, out bool arrived);
            var facing = Quaternion.LookRotation(arrived ? Vector3.right : dir);
            // Au fourgon, il se retourne vers nous : l'intérieur allumé derrière lui.
            var arrestCam = new Vector3(-4.9f, 1.25f, StreetZ - 1.35f);
            if (t > arrive)
            {
                var back = Quaternion.LookRotation(new Vector3(arrestCam.x - VanBack.x, 0f, arrestCam.z - VanBack.z));
                facing = Quaternion.Slerp(facing, back, Smooth(arrive, arrive + 0.9f, t) * (1f - Smooth(Board - 0.2f, Board + 0.4f, t)));
            }
            bool shown = t > WalkStart - 0.4f;
            bool inVan = t > DoorsShut - 0.5f;
            Vector3 vPos = center;
            if (t > Board)
            {
                // Il monte : un pas sur le pare-chocs, puis il disparaît dans le noir du fourgon.
                float k = Smooth(Board, DoorsShut - 0.6f, t);
                vPos = Vector3.Lerp(VanBack, new Vector3(0.7f, 0.5f, StreetZ), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.15f;
            }
            if (_valcourt != null)
            {
                Place(_valcourt, vPos, facing, shown && !inVan);
                if (shown && !inVan)
                {
                    _valcourt.rig.HandsTied(1f);
                    // Tête basse sous le masque ; démasqué, il regarde l'objectif ; au fourgon, il se retourne vers nous.
                    if (t > UnmaskAt + 1.2f && t < UnmaskEnd + 0.4f) _valcourt.rig.LookAt(_cam.transform.position, 1f);
                    else if (t > arrive + 0.2f && t < Board) _valcourt.rig.LookAt(_cam.transform.position, 1f);
                    else _valcourt.rig.LookAt(vPos + facing * Vector3.forward * 3f + Vector3.down * 1.5f, 0.6f);
                    // La corde entre les deux mains.
                    var hl = _valcourt.rig.elbowL.TransformPoint(new Vector3(0f, -0.27f, 0.01f));
                    var hr = _valcourt.rig.elbowR.TransformPoint(new Vector3(0f, -0.27f, 0.01f));
                    _rope.gameObject.SetActive(true);
                    _rope.position = (hl + hr) / 2f;
                    var across = hr - hl;
                    _rope.rotation = across.sqrMagnitude > 1e-6f ? Quaternion.FromToRotation(Vector3.up, across.normalized) : Quaternion.identity;
                }
                else _rope.gameObject.SetActive(false);
            }

            // --- L'équipe : autour de lui, puis en ligne sur le trottoir ---
            var offsets = new[] { new Vector3(-0.6f, 0f, -0.15f), new Vector3(0.6f, 0f, -0.15f), new Vector3(-0.45f, 0f, -1.2f), new Vector3(0.45f, 0f, -1.2f) };
            if (_teamAtVan == null && t >= arrive)
            {
                _teamAtVan = new Vector3[_team.Count];
                for (int i = 0; i < _team.Count; i++) _teamAtVan[i] = center + facing * offsets[i];
            }
            for (int i = 0; i < _team.Count; i++)
            {
                var a = _team[i];
                Vector3 at;
                Quaternion rot = facing;
                if (t < arrive || _teamAtVan == null) at = center + facing * offsets[i];
                else
                {
                    // Pendant l'arrestation, ils regardent en arrière-plan, à gauche, sans jamais passer devant lui.
                    bool lined = t > DoorsShut + 0.3f;
                    if (lined && !_teamLined && a != null) a.hasLast = false; // changement de plan : pas de course
                    at = lined ? new Vector3(-2.7f - i * 0.85f, 0f, -30.5f + (i % 2) * 0.25f)
                        : Vector3.Lerp(_teamAtVan[i], new Vector3(0.2f + i * 0.75f, 0f, -31.6f + (i % 2) * 0.3f), Mathf.Clamp01((t - arrive) / 1.9f));
                    var lookAt = t < VanLeaves ? new Vector3(-0.5f, 0f, StreetZ) : new Vector3(vanX, 0f, StreetZ);
                    var d = lookAt - at;
                    d.y = 0f;
                    rot = Quaternion.Slerp(facing, Quaternion.LookRotation(d), Mathf.Clamp01((t - arrive) / 1.2f));
                }
                if (t >= arrive && i == _team.Count - 1) _teamLined = t > DoorsShut + 0.3f;
                Place(a, at, rot, shown);
                if (!shown) continue;
                // Le premier lui enlève le masque ; les deux du devant le tiennent par le bras.
                if (i == 0)
                {
                    float lift = Smooth(UnmaskAt + 0.2f, UnmaskAt + 0.9f, t) * (1f - Smooth(UnmaskAt + 1.6f, UnmaskAt + 2.4f, t));
                    a.rig.HoldForward(Mathf.Max(lift, t < UnmaskAt ? 0.45f : 0f), -25f);
                }
                else if (i == 1 && t < arrive) a.rig.HoldForward(0.45f, 10f);
                // Au revoir au fourgon.
                float wave = Smooth(VanLeaves + 0.3f, VanLeaves + 1.2f, t) * (1f - Smooth(VanLeaves + 4.6f, VanLeaves + 5.6f, t));
                if (wave > 0f) a.rig.Wave(wave * (i % 2 == 0 ? 1f : 0.8f));
                if (t > arrive && t < VanLeaves) a.rig.LookAt(new Vector3(-0.3f, 1.5f, StreetZ), 0.8f);
            }

            // --- Le masque : sur sa tête, puis arraché, puis sous le bras du premier déménageur ---
            if (_valcourt != null)
            {
                var head = _valcourt.rig.head;
                var onHead = head.position + head.rotation * new Vector3(0f, 0.12f, 0.02f);
                var headRot = head.rotation;
                Vector3 held;
                Quaternion heldRot;
                if (_team.Count > 0)
                {
                    var c = _team[0].root;
                    held = c.position + c.rotation * new Vector3(-0.32f, 1.02f, 0.12f);
                    heldRot = c.rotation * Quaternion.Euler(0f, -90f, 0f);
                }
                else { held = onHead + Vector3.left * 2f; heldRot = Quaternion.identity; }
                float off = Smooth(UnmaskAt + 0.4f, UnmaskAt + 1.3f, t);
                var lifted = onHead + Vector3.up * 0.55f + (held - onHead) * 0.3f;
                Vector3 mpos = off < 0.5f ? Vector3.Lerp(onHead, lifted, off * 2f) : Vector3.Lerp(lifted, held, (off - 0.5f) * 2f);
                _mask.gameObject.SetActive(shown);
                _mask.SetPositionAndRotation(mpos, Quaternion.Slerp(headRot, heldRot, off));
                _maskLight.intensity = Mathf.Lerp(1.5f, 0f, off) * (0.85f + Mathf.PerlinNoise(t * 9f, 0f) * 0.3f);
                // Le visage reste caché sous le masque tant qu'il est posé.
                foreach (var r in head.GetComponentsInChildren<Renderer>()) r.enabled = off > 0.25f;
                if (t > UnmaskAt + 0.7f && !_flashSound) { _flashSound = true; _sfx.PlayOneShot(ProceduralAudio.DoorCreak(), 0.3f); }
                _flash.transform.position = head.position + facing * (Vector3.forward * 0.8f);
                _flash.intensity = t > UnmaskAt + 0.7f ? Mathf.Max(0f, 1f - (t - UnmaskAt - 0.7f) / 0.4f) * 2.5f : 0f;
            }

            // --- Les agents : descendent du fourgon, attendent à l'arrière, remontent dans la cabine ---
            for (int i = 0; i < _police.Count; i++)
            {
                var p = _police[i];
                if (p == null) continue;
                float side = i == 0 ? 1f : -1f;
                var cab = new Vector3(VanStopX + 1.9f, 0f, StreetZ + side * 1.25f);
                var spot = new Vector3(-1.45f, 0f, StreetZ + (i == 0 ? 1.3f : -1.25f));
                bool there = t > 8.4f && t < VanLeaves - 0.6f;
                float go = Smooth(8.7f, 12f, t), back = Smooth(DoorsShut + 0.4f, VanLeaves - 0.8f, t);
                var at = Vector3.Lerp(Vector3.Lerp(cab, spot, go), cab, back);
                var toward = back > 0f ? cab - spot : go < 1f ? spot - cab : (i == 0 ? new Vector3(-1f, 0f, 2f) : new Vector3(-0.2f, 0f, 1f));
                if (go >= 1f && back <= 0f && t > arrive - 3f) toward = vPos - at;
                toward.y = 0f;
                Place(p, at, Quaternion.LookRotation(toward.sqrMagnitude > 1e-4f ? toward : Vector3.left), there);
                if (!there) continue;
                if (i == 0 && t > Board - 0.4f && t < DoorsShut) p.rig.HoldForward(Smooth(Board - 0.4f, Board + 0.2f, t), 15f); // « Montez. »
                if (i == 1 && t > arrive - 2f && t < Board) p.rig.HandToShoulder(Smooth(arrive - 2f, arrive - 1.4f, t)); // le talkie
                if (t > 12f && t < DoorsShut && _valcourt != null) p.rig.LookAt(_valcourt.root.position + Vector3.up * 1.6f, 0.9f);
            }

            // --- Lumières ---
            _fill.transform.position = center + Vector3.up * 2.6f + facing * new Vector3(0.8f, 0f, 2.2f);
            bool closeUp = t > UnmaskAt && t < UnmaskEnd;
            _fill.intensity = shown && t < DoorsShut ? closeUp ? 0.5f : t > arrive ? 1f : 5.5f : 0f;
            _fill.range = 7f;
            if (t >= DoorsShut) { _fill.transform.position = new Vector3(-4.2f, 2.8f, -32.6f); _fill.intensity = 5f; _fill.range = 9f; }
            _vanLamp.transform.position = _van.root.TransformPoint(new Vector3(-1.4f, 2.2f, 0f));
            bool arrest = t > arrive - 1.2f && t < DoorsShut + 0.2f;
            _vanLamp.intensity = t > ArriveTime - 6f && t < DoorsShut + 0.2f ? 3f : 0f;
            _ceilingLamp.enabled = t > DoorsShut - 9.2f && t < DoorsShut;
            _arrestKey.intensity = arrest ? 9f : 0f;
            _arrestRim.intensity = arrest ? 4f : 0f;

            // --- Les plans ---
            ShotFor(t, center, facing, vanX, out var camPos, out var look, out float fov);
            // Caméra à l'épaule : un léger flottement.
            float n = t * 0.35f;
            camPos += new Vector3(Mathf.PerlinNoise(n, 1f) - 0.5f, Mathf.PerlinNoise(n, 2f) - 0.5f, Mathf.PerlinNoise(n, 3f) - 0.5f) * 0.05f;
            _cam.transform.SetPositionAndRotation(camPos, Quaternion.LookRotation(look - camPos) * Quaternion.Euler(0f, 0f, (Mathf.PerlinNoise(n, 4f) - 0.5f) * 0.8f));
            _cam.fieldOfView = fov;
            _faceLight.intensity = closeUp ? 2.2f : 0f;
            _rimLight.intensity = closeUp ? 2.4f : 0f;
            if (_valcourt != null)
            {
                var face = _valcourt.rig.head.position + Vector3.up * 0.1f;
                _faceLight.transform.position = face + facing * new Vector3(0.8f, 0.45f, 0.55f);
                _rimLight.transform.position = face + facing * new Vector3(-0.75f, 0.5f, -0.6f);
            }
        }

        void ShotFor(float t, Vector3 center, Quaternion facing, float vanX, out Vector3 pos, out Vector3 look, out float fov)
        {
            float arrive = ArriveTime;
            if (t < 8.2f)
            {
                // 1. Au ras du trottoir d'en face : le fourgon déboule et pile.
                pos = new Vector3(-7.5f + t * 0.12f, 0.75f, -37.8f);
                look = new Vector3(Mathf.Max(vanX, -30f) + 1.2f, 1.1f, StreetZ);
                fov = 44f;
            }
            else if (t < WalkStart + 0.2f)
            {
                // 2. Les agents descendent de la cabine.
                pos = new Vector3(7.2f, 1.45f, StreetZ + 3.4f);
                look = new Vector3(3.2f, 1.25f, StreetZ + 0.9f);
                fov = 42f;
            }
            else if (t < UnmaskAt)
            {
                // 3. Ils sortent de l'hôtel : travelling arrière devant le groupe.
                var lead = PathPoint(WalkDistance(t), out _, out _);
                pos = lead + new Vector3(1.6f, 1.75f, -3.6f + (t - WalkStart) * 0.15f);
                look = lead + Vector3.up * 1.45f;
                fov = 40f;
            }
            else if (t < UnmaskEnd)
            {
                // 4. Gros plan : on lui retire le masque.
                var head = _valcourt != null ? _valcourt.rig.head.position : center + Vector3.up * 1.7f;
                float k = Smooth(UnmaskAt, UnmaskEnd, t);
                pos = head + facing * new Vector3(0.28f, -0.02f, Mathf.Lerp(1.45f, 1.0f, k));
                look = head + Vector3.up * Mathf.Lerp(0.22f, 0.1f, k);
                fov = 32f;
            }
            else if (t < arrive - 4.4f)
            {
                // 5. Vers le portail, de l'autre côté du groupe.
                var lead = PathPoint(WalkDistance(t), out _, out _);
                pos = lead + new Vector3(-1.9f, 1.8f, -4f);
                look = lead + Vector3.up * 1.35f;
                fov = 42f;
            }
            else if (t < arrive - 0.6f)
            {
                // 6. Plan large depuis le trottoir d'en face : les gyrophares balaient la façade.
                pos = new Vector3(-7.4f, 1.7f, -37.9f);
                look = Vector3.Lerp(new Vector3(-1.5f, 1.4f, -28.5f), new Vector3(-0.6f, 1.2f, -32.5f), Smooth(arrive - 5.2f, arrive + 0.4f, t));
                fov = 34f;
            }
            else if (t < DoorsShut + 0.3f)
            {
                // 7. À l'arrière du fourgon, à hauteur de poitrine : l'arrestation, sa réplique (on se rapproche), il monte.
                float k = Smooth(arrive + 2f, Board - 0.6f, t) * (1f - Smooth(Board, Board + 0.6f, t));
                pos = Vector3.Lerp(new Vector3(-4.9f, 1.25f, StreetZ - 1.35f), new Vector3(-3.5f, 1.45f, StreetZ - 0.9f), k);
                look = Vector3.Lerp(new Vector3(-0.7f, 1.35f, StreetZ + 0.3f), new Vector3(VanBack.x, 1.5f, StreetZ + 0.1f), k);
                fov = Mathf.Lerp(42f, 34f, k);
            }
            else
            {
                // 8. La grue monte au-dessus de l'équipe pendant que le fourgon s'en va.
                float k = Smooth(DoorsShut + 0.3f, FadeOut, t);
                pos = Vector3.Lerp(new Vector3(-7.6f, 1.9f, -28.4f), new Vector3(-8.4f, 3.6f, -27.2f), k);
                look = Vector3.Lerp(new Vector3(-3.6f, 1.4f, -31.4f), new Vector3(Mathf.Min(vanX, 22f) * 0.5f, 1.0f, StreetZ), k);
                fov = 42f;
            }
        }

        // ------------------------------------------------------------------
        // Bandes noires, sous-titres, cartons
        // ------------------------------------------------------------------

        void OnGUI()
        {
            if (_start < 0f) return;
            float t = Now - _start;
            GUI.depth = -950;
            float sw = Screen.width, sh = Screen.height, s = sh / 1080f;
            var old = GUI.color;
            float bars = sh * 0.11f;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0f, 0f, sw, bars), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0f, sh - bars, sw, bars), Texture2D.whiteTexture);
            // Fondus au noir, éclair blanc du démasquage.
            float black = t < 2.4f ? 1f - Smooth(1.6f, 2.4f, t) : Smooth(FadeOut, CardAt, t);
            if (black > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, black);
                GUI.DrawTexture(new Rect(0f, 0f, sw, sh), Texture2D.whiteTexture);
            }
            float flash = t > UnmaskAt + 0.7f ? Mathf.Max(0f, 1f - (t - UnmaskAt - 0.7f) / 0.3f) * 0.35f : 0f;
            if (flash > 0f)
            {
                GUI.color = new Color(1f, 1f, 1f, flash);
                GUI.DrawTexture(new Rect(0f, 0f, sw, sh), Texture2D.whiteTexture);
            }
            GUI.color = old;
            var frame = new Rect(0f, 0f, sw, sh);
            float arrive = ArriveTime;
            FilmGui.Card(frame, "Quelques minutes plus tard", "Devant l'hôtel...", Smooth(0f, 0.4f, t) * (1f - Smooth(1.7f, 2.2f, t)), 0f);
            FilmGui.Card(frame, "Le Minuit Palace est libéré", "Un nouveau disque vous attend dans la salle serveur.", Smooth(CardAt, CardAt + 0.5f, t) * (1f - Smooth(Duration - 0.5f, Duration, t)), 0f);
            const float low = 0.125f; // juste au-dessus de la bande noire
            FilmGui.Subtitle(frame, "", "Sous le masque du fantôme : le directeur lui-même. Edmond Valcourt.", t, UnmaskAt + 1.1f, UnmaskEnd + 1.6f, low);
            FilmGui.Subtitle(frame, "L'AGENT", "« Edmond Valcourt ? Vous êtes en état d'arrestation. »", t, arrive - 1.6f, arrive + 0.9f, low);
            FilmGui.Subtitle(frame, "L'AGENT", "« On vous cherche depuis 1957. »", t, arrive + 1f, arrive + 2.5f, low);
            FilmGui.Subtitle(frame, "VALCOURT", "« Et j'aurais réussi... sans ces fichus déménageurs ! »", t, arrive + 2.6f, DoorsShut - 0.5f, low);
            FilmGui.Subtitle(frame, "", "Pour la première fois depuis 1957, le Minuit Palace est silencieux.", t, VanLeaves + 1f, FadeOut, low);
        }
    }
}
