using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum SeamstressState : byte { Cachee, Glisse, Traque, Fouille, Couture, Mesure, Etourdie }

    /// <summary>
    /// La Costumière (Level 8, d'après la planche de Claude Design) : une vieille couturière fondue dans un mannequin
    /// de couture. Buste en toile sur un pied à roulettes, tête-pelote hérissée d'épingles, deux mètres-rubans à la
    /// place des bras, terminés par des ciseaux. Elle ne marche pas : elle roule, sans bruit.
    /// - Cachée parmi les mannequins de la costumerie, immobile, les rubans enroulés. On ne la repère qu'à ses
    ///   épingles qui frémissent et au fil rouge qui traîne derrière elle. Elle change de place quand personne ne regarde.
    /// - Quelqu'un passe près d'elle sans la regarder : elle se déroule et le traque (seul le « tchic » de ses
    ///   ciseaux l'annonce).
    /// - Elle attrape : elle l'enroule dans son ruban et prend ses mesures. Il reste immobilisé jusqu'à ce qu'un
    ///   coéquipier coupe le ruban à l'épée.
    /// - Une machine à coudre qui démarre l'attire 20 s : elle va finir la couture. Le fracas du monte-charge aussi.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class SeamstressMonster : NetworkBehaviour, IHittable, INoiseListener
    {
        public float glideSpeed = 2.2f;
        public float chaseSpeed = 3.4f;
        [Tooltip("Cachée : elle remarque ceux qui passent à cette distance.")]
        public float ambushRange = 7f;
        public float sightRange = 15f;
        public float sightAngle = 70f;
        public float catchDistance = 1.3f;
        public float loseSightTime = 4f;
        public float searchTime = 11f;
        public float measureTime = 4f;
        [Tooltip("Temps passé immobile avant de changer de mannequin (quand personne ne regarde).")]
        public Vector2 relocateInterval = new(18f, 32f);
        [Tooltip("Un bruit plus fort que ça, à moins de 18 m, la fait venir.")]
        public float hearingThreshold = 0.4f;

        [Header("Corps")]
        public Transform body;
        public Transform head;
        public Transform[] pins;
        public Transform armLeft, armRight;
        public Transform[] scissors;
        public Transform[] wheels;
        public LineRenderer thread;
        public AudioSource voice;

        public readonly NetworkVariable<SeamstressState> State = new();

        public static SeamstressMonster Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        NavMeshAgent _agent;
        NaturalMover _mover;
        LevelLayout _layout;
        PlayerNetwork _target;
        Transform _spot;
        Vector3 _searchCenter, _lurePos;
        float _timer, _sight, _lastSeen, _relocate, _unroll;
        readonly List<Vector3> _trail = new();
        Vector3 _lastPos;
        Quaternion[] _pinRest;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
            if (pins != null)
            {
                _pinRest = new Quaternion[pins.Length];
                for (int i = 0; i < pins.Length; i++) _pinRest[i] = pins[i] != null ? pins[i].localRotation : Quaternion.identity;
            }
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            NoiseSystem.Register(this);
            _agent.enabled = true;
            _agent.Warp(transform.position);
            _spot = NearestSpot(transform.position, null);
            Hide();
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            NoiseSystem.Unregister(this);
        }

        // ------------------------------------------------------------------
        // Appels extérieurs (serveur)
        // ------------------------------------------------------------------

        /// <summary>Une machine à coudre démarre : elle va finir la couture pendant « duration » secondes.</summary>
        public void Lure(Vector3 seat, float duration)
        {
            if (!IsServer || State.Value is SeamstressState.Mesure) return;
            _target = null;
            _lurePos = seat;
            _timer = duration + 6f; // le temps d'y aller
            Go(SeamstressState.Couture, seat, chaseSpeed * 0.8f);
        }

        /// <summary>Un grand bruit (le monte-charge) : elle va voir.</summary>
        public void Investigate(Vector3 at)
        {
            // Elle ne quitte pas la costumerie : les autres étages, c'est le Machiniste.
            if (OffFloor(at)) return;
            if (!IsServer || State.Value is SeamstressState.Traque or SeamstressState.Mesure or SeamstressState.Couture or SeamstressState.Etourdie) return;
            _searchCenter = at;
            _timer = searchTime;
            Go(SeamstressState.Fouille, at, glideSpeed * 1.3f);
        }

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || noise.loudness < hearingThreshold) return;
            if ((noise.position - transform.position).sqrMagnitude > 18f * 18f) return;
            // À travers un plancher, elle n'entend que les gros bruits (un monte-charge qui s'écrase).
            if (Mathf.Abs(noise.position.y - transform.position.y) > 2.5f && noise.loudness < 0.85f) return;
            Investigate(noise.position);
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            _target = null;
            State.Value = SeamstressState.Etourdie;
            _timer = weapon == ItemType.Epee ? 3f : 1.5f;
            _unroll = 0f;
            _agent.isStopped = true;
            SnipRpc(0.6f);
        }

        // ------------------------------------------------------------------

        void Update()
        {
            if (!IsSpawned) return;
            UpdateBody();
            if (!IsServer || !_agent.enabled || _layout == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;

            switch (State.Value)
            {
                case SeamstressState.Cachee:
                    Ambush(gm);
                    break;
                case SeamstressState.Glisse:
                    if (LookForPrey(gm, sightRange, sightAngle)) break;
                    if (Arrived()) Hide();
                    break;
                case SeamstressState.Traque:
                    Chase(gm);
                    break;
                case SeamstressState.Fouille:
                    _timer -= Time.deltaTime;
                    if (LookForPrey(gm, sightRange, sightAngle)) break;
                    if (_timer <= 0f) { GoToSpot(NearestSpot(transform.position, null)); break; }
                    if (Arrived()) Wander();
                    break;
                case SeamstressState.Couture:
                    _timer -= Time.deltaTime;
                    // Absorbée par sa couture : elle ne remarque que ceux qui la frôlent.
                    if (LookForPrey(gm, 2.2f, 180f)) break;
                    if (Arrived()) _mover.Face = Quaternion.LookRotation(Flat(_lurePos - transform.position, transform.forward));
                    if (_timer <= 0f || (gm.SewingMachineOn.Value < 0 && _timer < 14f)) GoToSpot(NearestSpot(transform.position, null));
                    break;
                case SeamstressState.Mesure:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) GoToSpot(FarthestSpot());
                    break;
                case SeamstressState.Etourdie:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) { _searchCenter = transform.position; _timer = searchTime * 0.6f; Go(SeamstressState.Fouille, transform.position, glideSpeed); }
                    break;
            }
        }

        /// <summary>Cachée : on attend qu'un joueur passe près d'elle sans la regarder ; de temps en temps, on change de place.</summary>
        void Ambush(GameManager gm)
        {
            _sight -= Time.deltaTime;
            if (_sight > 0f) return;
            _sight = 0.25f;
            var eye = transform.position + Vector3.up * 1.5f;
            bool watched = false;
            PlayerNetwork prey = null;
            float best = float.MaxValue;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || gm.IsBound(p.OwnerClientId)) continue;
                if (!Vision.CanSee(eye, transform.forward, p, ambushRange + 8f, 180f)) continue;
                if (IsWatching(p)) { watched = true; continue; }
                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d < ambushRange * ambushRange && d < best) { best = d; prey = p; }
            }
            if (prey != null && !watched)
            {
                StartChase(prey);
                return;
            }
            _relocate -= 0.25f;
            if (_relocate > 0f || watched) return;
            // Personne ne regarde : elle roule jusqu'à un autre mannequin.
            var spot = RandomSpot();
            if (spot != null && spot != _spot) GoToSpot(spot);
            else _relocate = 5f;
        }

        /// <summary>Le joueur a-t-il les yeux sur elle ?</summary>
        bool IsWatching(PlayerNetwork p)
        {
            var from = p.cameraRoot != null ? p.cameraRoot : p.transform;
            var to = transform.position + Vector3.up * 1.2f - from.position;
            if (to.magnitude > 16f) return false;
            return Vector3.Angle(Flat(from.forward, p.transform.forward), Flat(to, to)) < 28f;
        }

        bool LookForPrey(GameManager gm, float range, float angle)
        {
            _sight -= Time.deltaTime;
            if (_sight > 0f) return false;
            _sight = 0.25f;
            PlayerNetwork seen = null;
            float best = float.MaxValue;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (gm.IsBound(p.OwnerClientId)) continue;
                if (!Vision.CanSee(transform.position + Vector3.up * 1.5f, transform.forward, p, range, angle)) continue;
                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d < best) { best = d; seen = p; }
            }
            if (seen == null) return false;
            StartChase(seen);
            return true;
        }

        void StartChase(PlayerNetwork prey)
        {
            _target = prey;
            _lastSeen = Time.time;
            // Elle était cachée : elle se déroule d'abord (la tête, un ruban, puis l'autre), sans bouger de place.
            bool wasHidden = State.Value == SeamstressState.Cachee;
            if (!wasHidden) SnipRpc(1f);
            Go(SeamstressState.Traque, prey.transform.position, chaseSpeed);
            if (!wasHidden) return;
            _unroll = UnrollTime;
            _agent.isStopped = true;
        }

        const float UnrollTime = 1.2f;

        void Chase(GameManager gm)
        {
            if (_unroll > 0f)
            {
                _unroll -= Time.deltaTime;
                _agent.isStopped = true;
                if (_target != null) _mover.Face = Quaternion.LookRotation(Flat(_target.transform.position - transform.position, transform.forward));
                if (_unroll > 0f) return;
                _mover.Face = null;
                _lastSeen = Time.time;
            }
            if (_target == null || _target.IsDead || _target.IsHidden || gm.IsBound(_target.OwnerClientId) || Time.time - _lastSeen > loseSightTime || OffFloor(_target.transform.position))
            {
                _target = null;
                _searchCenter = transform.position;
                _timer = searchTime;
                Go(SeamstressState.Fouille, transform.position, glideSpeed);
                return;
            }
            if (Vision.CanSee(transform.position + Vector3.up * 1.5f, transform.forward, _target, sightRange, 110f)) _lastSeen = Time.time;
            _agent.isStopped = false;
            _agent.speed = chaseSpeed * _mover.Pace;
            _agent.SetDestination(_target.transform.position);
            var flat = _target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > catchDistance || Mathf.Abs(_target.transform.position.y - transform.position.y) > 1.5f) return;
            // Le ruban s'enroule autour du joueur ; elle prend ses mesures.
            gm.Bind(_target);
            GrabRpc(_target.transform.position);
            _mover.Face = Quaternion.LookRotation(Flat(flat, transform.forward));
            _target = null;
            _agent.isStopped = true;
            State.Value = SeamstressState.Mesure;
            _timer = measureTime;
        }

        void Wander()
        {
            for (int k = 0; k < 6; k++)
            {
                var p = _searchCenter + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - _searchCenter.y) > 1.5f) continue;
                Go(SeamstressState.Fouille, hit.position, glideSpeed);
                if (Random.value < 0.4f) _mover.LookAround();
                return;
            }
        }

        /// <summary>Hors de son étage (la costumerie) : elle ne suit pas.</summary>
        bool OffFloor(Vector3 at) => _layout != null && _layout.seamstressStart != null && Mathf.Abs(at.y - _layout.seamstressStart.position.y) > 2.5f;

        bool Arrived() => !_agent.pathPending && _agent.remainingDistance < 0.5f;

        void Go(SeamstressState state, Vector3 destination, float speed)
        {
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        void GoToSpot(Transform spot)
        {
            if (spot == null) { Hide(); return; }
            _spot = spot;
            Go(SeamstressState.Glisse, spot.position, glideSpeed);
        }

        /// <summary>Immobile à sa place, tournée comme les autres mannequins, rubans enroulés.</summary>
        void Hide()
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
            if (_spot != null) _mover.Face = _spot.rotation;
            State.Value = SeamstressState.Cachee;
            _relocate = Random.Range(relocateInterval.x, relocateInterval.y);
        }

        Transform[] Spots => _layout != null ? _layout.seamstressSpots : null;

        Transform NearestSpot(Vector3 from, Transform except)
        {
            Transform best = null;
            float bestD = float.MaxValue;
            if (Spots == null) return null;
            foreach (var s in Spots)
            {
                if (s == null || s == except) continue;
                float d = (s.position - from).sqrMagnitude + Mathf.Abs(s.position.y - from.y) * 50f;
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }

        Transform FarthestSpot()
        {
            Transform best = null;
            float bestD = -1f;
            if (Spots == null) return null;
            foreach (var s in Spots)
            {
                if (s == null) continue;
                float d = (s.position - transform.position).sqrMagnitude;
                if (d > bestD) { bestD = d; best = s; }
            }
            return best;
        }

        /// <summary>Un autre mannequin libre que personne ne regarde, pas trop loin.</summary>
        Transform RandomSpot()
        {
            if (Spots == null || Spots.Length == 0) return null;
            for (int k = 0; k < 8; k++)
            {
                var s = Spots[Random.Range(0, Spots.Length)];
                if (s == null || s == _spot || Mathf.Abs(s.position.y - transform.position.y) > 1.5f) continue;
                bool seen = false;
                foreach (var p in PlayerNetwork.All.Values)
                    if (!p.IsDead && (p.transform.position - s.position).sqrMagnitude < 6f * 6f) { seen = true; break; }
                if (!seen) return s;
            }
            return null;
        }

        static Vector3 Flat(Vector3 v, Vector3 fallback)
        {
            v.y = 0f;
            if (v.sqrMagnitude < 0.0001f) { v = fallback; v.y = 0f; }
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }

        // ------------------------------------------------------------------
        // Effets (tout le monde)
        // ------------------------------------------------------------------

        [Rpc(SendTo.Everyone)]
        void SnipRpc(float volume)
        {
            if (ProceduralAudio.PlayMonster("Costumiere_Tchic", transform.position + Vector3.up * 1.4f, volume, 2f, 20f)) return;
            if (voice != null) voice.PlayOneShot(CostumeSounds.Snip(), volume);
        }

        [Rpc(SendTo.Everyone)]
        void GrabRpc(Vector3 at)
        {
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.6f);
            if (!ProceduralAudio.PlayMonster("Costumiere_Ruban", at + Vector3.up, 1f, 2f, 22f) && voice != null) voice.PlayOneShot(CostumeSounds.Snip(), 1f);
        }

        PoseLibrary _sheet;
        SeamstressState _shown = SeamstressState.Cachee;
        PoseLibrary.Clip _clip, _clipFrom;
        float _clipTime, _clipFromTime, _clipFade = 1f, _rolled;
        AudioSource _pinsLoop, _measureLoop;

        struct Posture { public Vector3 body, head, left, right; public float scissorsL, scissorsR; }

        static Posture Read(PoseLibrary.Clip clip, float time) => new()
        {
            body = clip.Vector3At("body", time), head = clip.Vector3At("head", time),
            left = clip.Vector3At("armLeft", time), right = clip.Vector3At("armRight", time),
            scissorsL = clip.At("scissorsL", time), scissorsR = clip.At("scissorsR", time),
        };

        void StartClip(string name)
        {
            if (!_sheet.clips.TryGetValue(name, out var next) || next == _clip) return;
            _clipFrom = _clip;
            _clipFromTime = _clipTime;
            _clip = next;
            _clipTime = 0f;
            _clipFade = _clipFrom == null ? 1f : 0f;
        }

        /// <summary>Vrai si la boucle vient de passer ce moment de la fiche.</summary>
        static bool Passed(float before, float now, float moment, float length)
        {
            if (length <= 0f) return false;
            before = Mathf.Repeat(before, length);
            now = Mathf.Repeat(now, length);
            return before <= now ? before < moment && now >= moment : before < moment || now >= moment;
        }

        /// <summary>La fiche d'animation de Claude Design : immobile longtemps, puis un morceau du corps à la fois, d'un coup.</summary>
        void SheetBody(SeamstressState state)
        {
            if (state != _shown || _clip == null)
            {
                bool wakes = _shown == SeamstressState.Cachee && state == SeamstressState.Traque && _clip != null;
                _shown = state;
                StartClip(wakes ? "Deroule" : state switch
                {
                    SeamstressState.Cachee => "Cachee",
                    SeamstressState.Mesure => "Mesure",
                    SeamstressState.Couture => "Couture",
                    SeamstressState.Etourdie => "Etourdie",
                    SeamstressState.Glisse => "Cachee", // elle change de place sans rien dérouler : un mannequin qui roule
                    _ => "Traque",
                });
            }
            if (_clip == null) return;
            float before = _clipTime;
            _clipTime += Time.deltaTime;
            _clipFromTime += Time.deltaTime;
            if (_clip.name == "Deroule" && _clipTime >= _clip.duration) StartClip("Traque");
            // Les coups de ciseaux tombent avec l'image.
            if (_clip.name == "Traque" && (Passed(before, _clipTime, 0.5f, _clip.duration) || Passed(before, _clipTime, 1.5f, _clip.duration)))
                Snip(0.75f);
            if (_clip.name == "Couture" && (Passed(before, _clipTime, 0.3f, _clip.duration) || Passed(before, _clipTime, 0.9f, _clip.duration) || Passed(before, _clipTime, 1.5f, _clip.duration)))
                Snip(0.85f);

            var p = Read(_clip, _clipTime);
            if (_clipFade < 1f && _clipFrom != null)
            {
                _clipFade = Mathf.Min(1f, _clipFade + Time.deltaTime / (_clip.name == "Deroule" ? 0.05f : 0.3f));
                var q = Read(_clipFrom, _clipFromTime);
                float k = Mathf.SmoothStep(0f, 1f, _clipFade);
                p.body = new Vector3(Mathf.Lerp(q.body.x, p.body.x, k), Mathf.LerpAngle(q.body.y, p.body.y, k), Mathf.Lerp(q.body.z, p.body.z, k));
                p.head = Vector3.Lerp(q.head, p.head, k);
                p.left = Vector3.Lerp(q.left, p.left, k);
                p.right = Vector3.Lerp(q.right, p.right, k);
                p.scissorsL = Mathf.Lerp(q.scissorsL, p.scissorsL, k);
                p.scissorsR = Mathf.Lerp(q.scissorsR, p.scissorsR, k);
            }
            Show(p);
        }

        void Show(Posture p)
        {
            if (body != null)
            {
                body.localRotation = Quaternion.Euler(p.body);
                LevelBase(p.body);
            }
            if (head != null) head.localRotation = Quaternion.Euler(p.head);
            Ribbon(armLeft, p.left);
            Ribbon(armRight, p.right);
            if (scissors == null) return;
            Open(0, p.scissorsL);
            Open(1, p.scissorsR);
        }

        Transform[] _legs;
        Vector3[] _legAt;
        Quaternion[] _legTurn;

        /// <summary>Le buste se penche, mais le pied à roulettes reste posé (il entrait dans le sol).</summary>
        void LevelBase(Vector3 euler)
        {
            if (wheels == null) return;
            if (_legs == null)
            {
                _legs = new Transform[wheels.Length];
                _legAt = new Vector3[wheels.Length];
                _legTurn = new Quaternion[wheels.Length];
                for (int i = 0; i < wheels.Length; i++)
                {
                    if (wheels[i] == null || wheels[i].parent == null || wheels[i].parent == body) continue;
                    _legs[i] = wheels[i].parent;
                    _legAt[i] = _legs[i].localPosition;
                    _legTurn[i] = _legs[i].localRotation;
                }
            }
            var full = Quaternion.Euler(euler);
            var undo = Quaternion.Inverse(full) * Quaternion.Slerp(Quaternion.Euler(0f, euler.y, 0f), full, 0.08f);
            for (int i = 0; i < _legs.Length; i++)
            {
                if (_legs[i] == null) continue;
                _legs[i].localPosition = undo * _legAt[i];
                _legs[i].localRotation = undo * _legTurn[i];
            }
        }

        /// <summary>Ruban : 0° pend vers le bas, négatif = il se lève vers l'avant ; puis l'angle de côté et la longueur (m).</summary>
        static void Ribbon(Transform arm, Vector3 v)
        {
            if (arm == null) return;
            arm.localRotation = Quaternion.Euler(90f + v.x, v.y, 0f);
            arm.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, v.z));
        }

        Transform[] _blades;

        /// <summary>Les deux lames de chaque paire s'écartent de part et d'autre (construites ouvertes de 18°).</summary>
        void Open(int pair, float angle)
        {
            if (_blades == null)
            {
                _blades = new Transform[scissors.Length * 2];
                for (int i = 0; i < scissors.Length; i++)
                {
                    int blade = 0;
                    if (scissors[i] == null) continue;
                    foreach (Transform part in scissors[i])
                        if (blade < 2 && part.name == "Lame") _blades[i * 2 + blade++] = part;
                }
            }
            for (int k = 0; k < 2; k++)
            {
                var blade = pair * 2 + k < _blades.Length ? _blades[pair * 2 + k] : null;
                if (blade != null) blade.localRotation = Quaternion.Euler(0f, (k == 0 ? 1f : -1f) * (2f + angle * 0.5f), 0f);
            }
        }

        void Snip(float volume)
        {
            if (ProceduralAudio.PlayMonster("Costumiere_Tchic", transform.position + Vector3.up * 1.4f, volume, 2f, 20f)) return;
            if (voice != null) voice.PlayOneShot(CostumeSounds.Snip(), volume);
        }

        /// <summary>Éditeur : une pose de la fiche (captures de contrôle).</summary>
        public void Preview(string clip, float time)
        {
            _sheet = PoseLibrary.Load("Costumiere");
            if (_sheet != null && _sheet.clips.TryGetValue(clip, out var c)) Show(Read(c, time));
        }

        /// <summary>Rubans, ciseaux et buste d'après la fiche ; épingles qui frémissent ; roulettes ; fil rouge.</summary>
        void UpdateBody()
        {
            var state = State.Value;
            bool hidden = state == SeamstressState.Cachee;
            _sheet ??= PoseLibrary.Load("Costumiere");
            if (_sheet != null) SheetBody(state);
            // Épingles : elles frémissent quand quelqu'un est près d'elle (le seul indice quand elle est cachée).
            var me = PlayerNetwork.Local;
            float near = me != null ? Vector3.Distance(me.transform.position, transform.position) : 99f;
            float tremble = hidden ? Mathf.Clamp01((9f - near) / 6f) : 0.6f;
            if (pins != null && _pinRest != null)
                for (int i = 0; i < pins.Length; i++)
                    if (pins[i] != null)
                        pins[i].localRotation = _pinRest[i] * Quaternion.Euler(Mathf.Sin(Time.time * 37f + i * 1.7f) * 9f * tremble, 0f, Mathf.Cos(Time.time * 29f + i) * 9f * tremble);
            // Les roulettes tournent, et on les entend grincer de près.
            float speed = _agent != null && _agent.enabled ? _agent.velocity.magnitude : 0f;
            if (!IsServer) speed = (transform.position - _lastPos).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
            _lastPos = transform.position;
            UpdateLoops(state, speed, near);
            if (wheels != null)
                foreach (var w in wheels)
                    if (w != null) w.Rotate(speed * 400f * Time.deltaTime, 0f, 0f, Space.Self);
            UpdateThread();
        }

        /// <summary>Épingles qui tintent à peine, mesures chuchotées, roulettes.</summary>
        void UpdateLoops(SeamstressState state, float speed, float near)
        {
            if (_pinsLoop == null) _pinsLoop = ProceduralAudio.MonsterLoop(transform, "Costumiere_Epingles", 1f, 9f);
            if (_measureLoop == null) _measureLoop = ProceduralAudio.MonsterLoop(transform, "Costumiere_Mesures", 1.5f, 16f);
            // Cachée, ce tintement est le seul indice : on ne l'entend que tout près.
            if (_pinsLoop != null) _pinsLoop.volume = Mathf.MoveTowards(_pinsLoop.volume, near > 9f || state == SeamstressState.Mesure ? 0f : 0.5f, Time.deltaTime);
            if (_measureLoop != null)
            {
                bool measuring = state == SeamstressState.Mesure;
                if (measuring && _measureLoop.volume <= 0f) _measureLoop.time = 0f; // elle commence par le tour de poitrine
                _measureLoop.volume = Mathf.MoveTowards(_measureLoop.volume, measuring ? 0.9f : 0f, Time.deltaTime * 3f);
            }
            _rolled += speed < 20f ? speed * Time.deltaTime : 0f;
            if (_rolled < 2.6f) return;
            _rolled = 0f;
            ProceduralAudio.PlayMonster("Costumiere_Roulettes", transform.position + Vector3.up * 0.1f, state == SeamstressState.Traque ? 0.45f : 0.3f, 1f, 11f);
        }

        /// <summary>Le fil rouge qui traîne derrière elle, sur le sol.</summary>
        void UpdateThread()
        {
            if (thread == null) return;
            var foot = transform.position + Vector3.up * 0.02f;
            if (_trail.Count == 0 || (_trail[^1] - foot).sqrMagnitude > 0.25f * 0.25f) _trail.Add(foot);
            while (_trail.Count > 14) _trail.RemoveAt(0);
            thread.positionCount = _trail.Count + 1;
            for (int i = 0; i < _trail.Count; i++) thread.SetPosition(i, _trail[i]);
            thread.SetPosition(_trail.Count, transform.position + Vector3.up * 0.35f - transform.forward * 0.05f);
        }
    }
}
