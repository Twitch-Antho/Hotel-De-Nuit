using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum OperatorState : byte { Standard, DansLesMurs, Fouille, Chasse, Traine, Recule, Etourdi }

    /// <summary>
    /// La Standardiste (Level 7, d'après la planche de Claude Design) : l'opératrice du standard en 1957, chignon serré,
    /// casque vissé sur les oreilles, tailleur gris, bouche cousue. Des dizaines de fils téléphoniques sortent de son dos
    /// et rentrent dans les murs : elle est branchée à tout l'hôtel.
    /// - Au standard : immobile, tête penchée, une fiche à la main. Elle ne voit que ce qui se passe tout près d'elle.
    /// - Un téléphone sonne 5 fois : elle disparaît dans le mur et ressort à la prise la plus proche de ce téléphone,
    ///   puis fouille la pièce. Quelqu'un a décroché : elle sait où il respire et fonce sur lui.
    /// - Elle attrape : ses fils s'enroulent autour du joueur, elle le traîne dans le mur jusqu'à la cabine du standard
    ///   (la « prison » du plan). Un coéquipier ouvre la cabine de l'extérieur. Au bout d'une minute, elle l'ouvre
    ///   elle-même en repartant dans les murs : il faut sortir à ce moment-là.
    /// - Un coup d'épée tranche un fil : elle recule dans le mur pendant 5 s et perd la ligne de la pièce.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class SwitchboardOperatorMonster : NetworkBehaviour, IHittable
    {
        public float walkSpeed = 1.6f;
        public float chaseSpeed = 3.8f;
        public float sightRange = 16f;
        public float sightAngle = 65f;
        [Tooltip("Au standard, elle ne voit que tout près (tête penchée sur ses fiches).")]
        public float seatedSightRange = 6.5f;
        public float catchDistance = 1.3f;
        [Tooltip("Vitesse dans les murs (m/s) : le temps de trajet avant de ressortir.")]
        public float wallSpeed = 9f;
        public float searchTime = 18f;
        public float loseSightTime = 4f;
        [Tooltip("Quelqu'un a décroché : elle sait où il est pendant ce temps, même sans le voir.")]
        public float heardTime = 9f;
        public float releaseDelay = 60f;
        public float doorOpenTime = 6f;
        public float swordRetreat = 5f;

        public MonsterFigure figure;
        public AudioSource voice;
        public AudioSource steps;
        [Tooltip("Ce qui disparaît quand elle est dans les murs (le corps et les fils).")]
        public GameObject bodyRoot;
        public OperatorWires wires;

        public readonly NetworkVariable<OperatorState> State = new(OperatorState.Standard);

        public static SwitchboardOperatorMonster Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        NavMeshAgent _agent;
        NaturalMover _mover;
        Collider _collider;
        LevelLayout _layout;
        PlayerNetwork _target;
        Vector3 _searchCenter, _exitAt;
        OperatorState _after;
        float _timer, _searchLeft, _sight, _lastSeen, _knowsUntil, _release = -1f, _doorTimer = -1f;
        OperatorState _shownState = (OperatorState)255;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
            _collider = GetComponent<Collider>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _agent.enabled = true;
            _agent.Warp(transform.position);
            SitDown();
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------
        // Appels du GameManager (serveur)
        // ------------------------------------------------------------------

        /// <summary>
        /// Un téléphone a sonné 5 fois (heard = null), ou quelqu'un a décroché (heard = lui) : elle passe par les murs
        /// et ressort à la prise de ce téléphone. « search » : durée de fouille (0 = réglage par défaut).
        /// </summary>
        public void Summon(int phoneIndex, PlayerNetwork heard, float search)
        {
            if (!IsServer || _layout == null) return;
            var state = State.Value;
            // Déjà sur quelqu'un, ou en train de ramener sa proie : elle ne lâche pas pour un téléphone.
            if (heard == null && state is OperatorState.Chasse or OperatorState.Traine or OperatorState.Recule) return;
            var phone = _layout.phones != null && phoneIndex >= 0 && phoneIndex < _layout.phones.Length ? _layout.phones[phoneIndex] : null;
            if (phone == null) return;
            var exit = phone.socket != null ? phone.socket.position : phone.transform.position;
            _searchCenter = phone.transform.position;
            _searchLeft = search > 0f ? search : searchTime;
            if (heard != null)
            {
                _target = heard;
                _knowsUntil = Time.time + heardTime;
                _after = OperatorState.Chasse;
            }
            else _after = OperatorState.Fouille;
            EnterWalls(exit, 0.6f);
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer || State.Value is OperatorState.DansLesMurs or OperatorState.Recule) return;
            if (weapon == ItemType.Epee)
            {
                // Un fil tranché : elle recule dans le mur et perd la ligne de cette pièce.
                GameManager.Instance?.CutNearestLine(transform.position);
                _target = null;
                CutRpc();
                State.Value = OperatorState.Recule;
                _timer = swordRetreat;
                Hide();
                return;
            }
            State.Value = OperatorState.Etourdi;
            _timer = 1.5f;
            _agent.isStopped = true;
        }

        // ------------------------------------------------------------------

        void Update()
        {
            if (!IsSpawned) return;
            UpdateBody();
            if (!IsServer || !_agent.enabled || _layout == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;

            UpdatePrisoner(gm);

            switch (State.Value)
            {
                case OperatorState.Standard:
                    // Tête penchée sur ses fiches : elle ne remarque que ceux qui viennent tout près d'elle.
                    LookForPrey(seatedSightRange, 80f);
                    break;
                case OperatorState.DansLesMurs:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) ComeOut();
                    break;
                case OperatorState.Fouille:
                    _searchLeft -= Time.deltaTime;
                    LookForPrey(sightRange, sightAngle);
                    if (State.Value != OperatorState.Fouille) break;
                    if (_searchLeft <= 0f) { GoBackToSeat(); break; }
                    if (!_agent.pathPending && _agent.remainingDistance < 0.6f) Wander();
                    break;
                case OperatorState.Chasse:
                    Chase(gm);
                    break;
                case OperatorState.Traine:
                case OperatorState.Recule:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) SitDown();
                    break;
                case OperatorState.Etourdi:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) { _searchLeft = Mathf.Max(_searchLeft, 5f); _searchCenter = transform.position; Go(OperatorState.Fouille, transform.position, walkSpeed); }
                    break;
            }
        }

        /// <summary>
        /// Quelqu'un est enfermé dans la cabine : au bout d'une minute, elle ouvre la cabine en repartant dans les murs
        /// (vers le téléphone le plus loin) ; la porte reste ouverte quelques secondes.
        /// </summary>
        void UpdatePrisoner(GameManager gm)
        {
            if (_doorTimer > 0f)
            {
                _doorTimer -= Time.deltaTime;
                if (_doorTimer <= 0f) gm.MaidOpensLaundry(false);
            }
            if (!gm.LaundryLocked.Value) { _release = -1f; return; }
            if (_release < 0f) _release = releaseDelay;
            _release -= Time.deltaTime;
            if (_release > 0f) return;
            if (State.Value is OperatorState.Chasse or OperatorState.Traine) { _release = 3f; return; }
            _release = -1f;
            gm.MaidOpensLaundry(true);
            _doorTimer = doorOpenTime;
            var far = FarthestPhone();
            if (far >= 0) Summon(far, null, searchTime);
        }

        int FarthestPhone()
        {
            var phones = _layout.phones;
            if (phones == null) return -1;
            int best = -1;
            float bestD = -1f;
            for (int i = 0; i < phones.Length; i++)
            {
                if (phones[i] == null) continue;
                float d = (phones[i].transform.position - transform.position).sqrMagnitude;
                if (d > bestD) { bestD = d; best = i; }
            }
            return best;
        }

        void LookForPrey(float range, float angle)
        {
            _sight -= Time.deltaTime;
            if (_sight > 0f) return;
            _sight = 0.25f;
            var seen = Vision.Closest(transform.position + Vector3.up * 1.55f, transform.forward, range, angle);
            if (seen == null || _layout.laundryBounds.Contains(seen.transform.position)) return;
            _target = seen;
            _lastSeen = Time.time;
            ScreechRpc();
            Go(OperatorState.Chasse, seen.transform.position, chaseSpeed);
        }

        void Chase(GameManager gm)
        {
            bool knows = Time.time < _knowsUntil;
            if (_target == null || _target.IsDead || _target.IsHidden || _layout.laundryBounds.Contains(_target.transform.position)
                || (!knows && Time.time - _lastSeen > loseSightTime))
            {
                _target = null;
                _searchLeft = Mathf.Max(_searchLeft, 6f);
                _searchCenter = transform.position;
                Go(OperatorState.Fouille, transform.position, walkSpeed);
                return;
            }
            if (Vision.CanSee(transform.position + Vector3.up * 1.55f, transform.forward, _target, sightRange, 100f)) _lastSeen = Time.time;
            _agent.isStopped = false;
            _agent.speed = chaseSpeed * _mover.Pace;
            _agent.SetDestination(_target.transform.position);
            var flat = _target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > catchDistance || Mathf.Abs(_target.transform.position.y - transform.position.y) > 1.5f) return;
            // Ses fils s'enroulent autour du joueur : elle le traîne dans le mur jusqu'à la cabine du standard.
            GrabRpc(_target.transform.position);
            gm.CaptureInLaundry(_target);
            _target = null;
            State.Value = OperatorState.Traine;
            _timer = 2.5f;
            Hide();
        }

        void Wander()
        {
            for (int k = 0; k < 6; k++)
            {
                var p = _searchCenter + new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-6f, 6f));
                if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - _searchCenter.y) > 1.5f) continue;
                Go(OperatorState.Fouille, hit.position, walkSpeed);
                if (Random.value < 0.4f) _mover.LookAround();
                return;
            }
        }

        void Go(OperatorState state, Vector3 destination, float speed)
        {
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        /// <summary>Elle rentre dans le mur le plus proche ; elle ressortira à « exit » (temps de trajet selon la distance).</summary>
        void EnterWalls(Vector3 exit, float extraDelay)
        {
            _exitAt = exit;
            State.Value = OperatorState.DansLesMurs;
            _timer = Mathf.Clamp(Vector3.Distance(transform.position, exit) / wallSpeed, 1.2f, 5f) + extraDelay;
            Hide();
            WallsRpc(transform.position);
        }

        void Hide()
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
        }

        void ComeOut()
        {
            var at = _exitAt;
            if (NavMesh.SamplePosition(at, out var hit, 2.5f, NavMesh.AllAreas)) at = hit.position;
            _agent.Warp(at);
            var look = _searchCenter - at;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            WallsRpc(at);
            if (_after == OperatorState.Chasse && _target != null)
            {
                _lastSeen = Time.time;
                Go(OperatorState.Chasse, _target.transform.position, chaseSpeed);
            }
            else Go(OperatorState.Fouille, _searchCenter, walkSpeed);
        }

        void GoBackToSeat()
        {
            if (_layout.operatorSeat == null) { SitDown(); return; }
            _after = OperatorState.Standard;
            _exitAt = _layout.operatorSeat.position;
            State.Value = OperatorState.Traine; // même chose : elle repart par le mur
            _timer = Mathf.Clamp(Vector3.Distance(transform.position, _exitAt) / wallSpeed, 1.2f, 5f);
            Hide();
            WallsRpc(transform.position);
        }

        /// <summary>De retour à son standard, assise face à la console.</summary>
        void SitDown()
        {
            if (_layout.operatorSeat != null)
            {
                _agent.Warp(_layout.operatorSeat.position);
                transform.rotation = _layout.operatorSeat.rotation;
                _mover.Face = _layout.operatorSeat.rotation;
            }
            _agent.isStopped = true;
            _target = null;
            State.Value = OperatorState.Standard;
        }

        // ------------------------------------------------------------------
        // Effets (tout le monde)
        // ------------------------------------------------------------------

        [Rpc(SendTo.Everyone)]
        void WallsRpc(Vector3 at)
        {
            if (ProceduralAudio.PlayMonster("Standardiste_Mur", at + Vector3.up, 1f, 2f, 28f)) return;
            AudioSource.PlayClipAtPoint(DirectionSounds.Wires(), at + Vector3.up, 0.9f);
        }

        [Rpc(SendTo.Everyone)]
        void GrabRpc(Vector3 at)
        {
            if (figure != null) figure.Strike();
            if (wires != null) wires.Wrap(at);
            if (ProceduralAudio.PlayMonster("Standardiste_Attrape", at + Vector3.up, 1f, 2f, 28f)) return;
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.9f);
        }

        [Rpc(SendTo.Everyone)]
        void ScreechRpc()
        {
            _voiceAt = Time.time + Random.Range(4f, 8f);
            if (ProceduralAudio.PlayMonster("Standardiste_Voix", transform.position + Vector3.up * 1.6f, 1f, 2f, 28f)) return;
            if (voice != null) voice.PlayOneShot(DirectionSounds.Ring(), 0.35f);
        }

        [Rpc(SendTo.Everyone)]
        void CutRpc()
        {
            if (ProceduralAudio.PlayMonster("Standardiste_Coupe", transform.position + Vector3.up * 1.2f, 1f, 2f, 28f)) return;
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Clang(), 0.8f);
        }

        float _voiceAt, _plugAt;
        AudioSource _wiresLoop;
        bool _wiresLoopTried;

        /// <summary>Au standard : elle branche des fiches. Elle fouille : « Ne quittez pas... ». Elle avance : ses fils traînent.</summary>
        void UpdateSounds(OperatorState state, bool inWalls)
        {
            if (!_wiresLoopTried)
            {
                _wiresLoopTried = true;
                _wiresLoop = ProceduralAudio.MonsterLoop(transform, "Standardiste_Fils", 1.5f, 18f);
                if (_wiresLoop != null) { _wiresLoop.volume = 0f; if (!_wiresLoop.isPlaying) _wiresLoop.Play(); }
                _voiceAt = Time.time + 3f;
            }
            if (_wiresLoop != null)
            {
                bool dragging = !inWalls && figure != null && figure.Speed > 0.15f;
                _wiresLoop.volume = Mathf.MoveTowards(_wiresLoop.volume, dragging ? 0.7f : 0f, Time.deltaTime * 2f);
            }
            if (state == OperatorState.Standard && Time.time >= _plugAt)
            {
                if (_plugAt > 0f) ProceduralAudio.PlayMonster("Standardiste_Fiche", transform.position + transform.forward * 0.5f + Vector3.up * 1.1f, 0.7f, 1.2f, 16f);
                _plugAt = Time.time + Random.Range(1.8f, 5f);
            }
            if (state == OperatorState.Fouille && Time.time >= _voiceAt)
            {
                _voiceAt = Time.time + Random.Range(6f, 11f);
                ProceduralAudio.PlayMonster("Standardiste_Voix", transform.position + Vector3.up * 1.6f, 0.9f, 2f, 24f);
            }
        }

        void UpdateBody()
        {
            var state = State.Value;
            bool inWalls = state is OperatorState.DansLesMurs or OperatorState.Traine or OperatorState.Recule;
            if (state != _shownState)
            {
                _shownState = state;
                if (bodyRoot != null) bodyRoot.SetActive(!inWalls);
                if (_collider != null) _collider.enabled = !inWalls;
            }
            if (wires != null) wires.SetMode(inWalls ? OperatorWires.Mode.Hidden : state == OperatorState.Standard ? OperatorWires.Mode.Seated : OperatorWires.Mode.Taut);
            UpdateSounds(state, inWalls);
            if (figure == null || inWalls) return;
            // Tête penchée au standard ; raide, le cou cassé, quand elle marche.
            figure.headPitch = state == OperatorState.Standard ? 22f : 8f;
            figure.headRoll = state == OperatorState.Standard ? -6f : 14f;
            figure.jerkyFps = state == OperatorState.Chasse ? 0f : 18f;
            figure.Drive(state == OperatorState.Standard ? RigPose.Assis : figure.Speed > 0.15f ? RigPose.Marche : RigPose.Debout, (int)state);
            figure.Gesture(state == OperatorState.Chasse ? 1f : 0f, 0f); // elle avance les bras tendus, raide
            if (steps == null || !figure.StepNow(0.6f, 0.3f)) return;
            var clips = ProceduralAudio.RunSteps();
            steps.pitch = Random.Range(1.1f, 1.25f); // talons
            steps.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.4f);
        }
    }
}
