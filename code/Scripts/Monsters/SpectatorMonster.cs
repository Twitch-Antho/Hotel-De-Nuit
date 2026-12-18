using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum SpectatorState : byte { Assis, Ouvreur, Debout, Retour }

    /// <summary>
    /// Un Spectateur de la Grande Soirée de 1957 (Level 9, planche de Claude Design). De dos, un vrai spectateur en
    /// tenue de soirée ; de face, un visage blanc lisse qui renvoie la lumière du film.
    /// - Film en marche : assis. Il tourne la tête vers un bruit proche et chuchote « chut » (le GameManager compte
    ///   les « chut » de chaque joueur ; au troisième, le Spectateur assis le plus proche se lève et vient l'asseoir
    ///   de force dans un fauteuil vide : c'est l'« ouvreur »).
    /// - Film arrêté : ils se lèvent tous. Ceux qui voient un joueur le chassent (marche raide) et l'assoient de force.
    ///   Quand le film reprend, chacun regagne son fauteuil.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class SpectatorMonster : NetworkBehaviour, INoiseListener
    {
        public float walkSpeed = 1.6f;
        public float huntSpeed = 2.9f;
        public float hearingRange = 7f;
        public float hearingThreshold = 0.2f;
        public float catchDistance = 1.2f;

        [Header("Corps (deux tenues : smoking, robe)")]
        public PosedRig rig;
        public Transform head;
        public GameObject[] smokingParts, robeParts;
        public Renderer face;
        public AudioSource voice;

        public readonly NetworkVariable<SpectatorState> State = new();
        public readonly NetworkVariable<byte> SeatIndex = new();
        /// <summary>Où il regarde (tête tournée) et jusqu'à quand (heure serveur).</summary>
        public readonly NetworkVariable<Vector3> LookAt = new();
        public readonly NetworkVariable<float> LookUntil = new();

        static readonly List<SpectatorMonster> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { All.Clear(); _seatedSeen = 0; _clapFrom = -100f; _crowdUp = _crowdDown = _laugh = _necks = -100f; }

        NavMeshAgent _agent;
        NaturalMover _mover;
        Vector3 _seatPos;
        Quaternion _seatRot;
        PlayerNetwork _target;
        float _sight, _stand, _giveUp, _grabAt = -1f, _grabEnd;
        PlayerNetwork _grabbed;
        int _wave = -1;
        MaterialPropertyBlock _faceBlock;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
        }

        /// <summary>Avant le Spawn (serveur) : son fauteuil.</summary>
        public void Init(int index, Transform seat)
        {
            SeatIndex.Value = (byte)index;
            _seatPos = seat.position;
            _seatRot = seat.rotation;
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            int outfit = (SeatIndex.Value * 7 + 3) % 5 < 3 ? 0 : 1;
            if (smokingParts != null) foreach (var g in smokingParts) if (g != null) g.SetActive(outfit == 0);
            if (robeParts != null) foreach (var g in robeParts) if (g != null) g.SetActive(outfit == 1);
            if (!IsServer) return;
            if (_seatPos == Vector3.zero) { _seatPos = transform.position; _seatRot = transform.rotation; }
            NoiseSystem.Register(this);
            _agent.enabled = false;
            _mover.enabled = false;
            transform.SetPositionAndRotation(_seatPos, _seatRot);
            State.Value = SpectatorState.Assis;
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            NoiseSystem.Unregister(this);
        }

        // ------------------------------------------------------------------
        // Appels du GameManager (serveur)
        // ------------------------------------------------------------------

        /// <summary>Une ombre sur l'écran : toute la salle se retourne.</summary>
        public static void AllTurnTo(Vector3 at)
        {
            foreach (var s in All)
                if (s.State.Value == SpectatorState.Assis) s.Look(at, 3f);
        }

        /// <summary>Troisième « chut » : le Spectateur assis le plus proche se lève et vient asseoir le joueur.</summary>
        public static void SendUsher(PlayerNetwork p)
        {
            SpectatorMonster best = null;
            float bestD = float.MaxValue;
            foreach (var s in All)
            {
                if (s.State.Value != SpectatorState.Assis) continue;
                float d = (s.transform.position - p.transform.position).sqrMagnitude;
                if (d < bestD) { bestD = d; best = s; }
            }
            best?.StartHunt(SpectatorState.Ouvreur, p);
        }

        void Look(Vector3 at, float seconds)
        {
            LookAt.Value = at;
            LookUntil.Value = GameManager.Instance.ServerNow + seconds;
        }

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || State.Value != SpectatorState.Assis || noise.loudness < hearingThreshold) return;
            if ((noise.position - transform.position).sqrMagnitude > hearingRange * hearingRange) return;
            // Les murs étouffent : on ne l'entend pas depuis le couloir ou les pièces.
            var ear = transform.position + Vector3.up * 1.2f;
            if (Physics.Linecast(noise.position + Vector3.up * 1.3f, ear, out var wall, ~0, QueryTriggerInteraction.Ignore) && wall.distance < Vector3.Distance(noise.position + Vector3.up * 1.3f, ear) - 0.6f
                && wall.collider.bounds.size.y > 1.6f) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.FilmRunning) return;
            Look(noise.position, 2.5f);
            // Un seul « chut » par bruit : le Spectateur le plus proche de ce bruit parle pour toute la salle.
            foreach (var s in All)
                if (s != this && s.State.Value == SpectatorState.Assis
                    && (s.transform.position - noise.position).sqrMagnitude < (transform.position - noise.position).sqrMagnitude) return;
            if (PlayerNetwork.All.TryGetValue(noise.sourceClientId, out var p)) gm.Shush(p);
        }

        // ------------------------------------------------------------------
        // Comportement (serveur)
        // ------------------------------------------------------------------

        void Update()
        {
            UpdateBody();
            if (!IsServer || !IsSpawned) return;
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool running = gm.FilmRunning;
            switch (State.Value)
            {
                case SpectatorState.Assis:
                    // Film arrêté : par vagues, et seulement les plus proches des joueurs se lèvent.
                    if (!running)
                    {
                        int wave = gm.HuntWave;
                        if (wave >= 0 && wave != _wave)
                        {
                            _wave = wave;
                            if (NearPlayer(16f) && gm.TakeHunterSlot(wave)) StartHunt(SpectatorState.Debout, null);
                        }
                    }
                    break;
                case SpectatorState.Ouvreur:
                case SpectatorState.Debout:
                    if (State.Value == SpectatorState.Debout && (running || gm.HuntWave != _wave)) { GoBack(); break; }
                    Hunt(gm);
                    break;
                case SpectatorState.Retour:
                    if (!_agent.enabled || (!_agent.pathPending && _agent.remainingDistance < 0.35f)) Sit();
                    break;
            }
        }

        void StartHunt(SpectatorState state, PlayerNetwork target)
        {
            State.Value = state;
            _target = target;
            _giveUp = 40f;
            _stand = 0.7f; // tous debout au même instant (0,6 s) : c'est ça qui fait peur
            _grabAt = -1f;
            _grabEnd = 0f;
            if (NavMesh.SamplePosition(transform.position, out var hit, 4f, NavMesh.AllAreas))
            {
                _agent.enabled = true;
                _agent.Warp(hit.position);
                _mover.enabled = true;
            }
        }

        void Hunt(GameManager gm)
        {
            if (!_agent.enabled) { GoBack(); return; }
            if (_stand > 0f) { _stand -= Time.deltaTime; _agent.isStopped = true; return; }
            if (Time.time < _grabEnd)
            {
                // Les mains s'abattent sur les épaules du joueur (0,62 s) : là seulement il est assis de force.
                _agent.isStopped = true;
                if (_grabAt > 0f && Time.time >= _grabAt)
                {
                    _grabAt = -1f;
                    if (_grabbed != null && !_grabbed.IsDead && !_grabbed.IsHidden && (_grabbed.transform.position - transform.position).sqrMagnitude < (catchDistance + 0.8f) * (catchDistance + 0.8f))
                    {
                        gm.SeatByForce(_grabbed);
                        _target = null;
                        if (State.Value == SpectatorState.Ouvreur) _backAfterGrab = true;
                    }
                }
                return;
            }
            if (_backAfterGrab) { _backAfterGrab = false; GoBack(); return; }
            _giveUp -= Time.deltaTime;
            if (_target == null || _target.IsDead || _target.IsHidden || gm.IsSeatedByAudience(_target.OwnerClientId))
            {
                _target = null;
                if (State.Value == SpectatorState.Ouvreur || _giveUp < 0f) { GoBack(); return; }
                _sight -= Time.deltaTime;
                if (_sight > 0f) { _agent.isStopped = true; return; }
                _sight = 0.4f;
                _target = Vision.Closest(transform.position + Vector3.up * 1.6f, transform.forward, 14f, 100f);
                if (_target == null) { _agent.isStopped = true; _mover.LookAround(); return; }
            }
            if (_giveUp < 0f) { GoBack(); return; }
            _agent.isStopped = false;
            _agent.speed = (State.Value == SpectatorState.Ouvreur ? walkSpeed * 1.3f : huntSpeed) * _mover.Pace;
            _agent.SetDestination(_target.transform.position);
            var flat = _target.transform.position - transform.position;
            if (Mathf.Abs(flat.y) > 1.4f) return;
            flat.y = 0f;
            if (flat.magnitude > catchDistance) return;
            _grabbed = _target;
            _grabAt = Time.time + Mathf.Max(0.2f, rig != null ? rig.Impact("Assoit") : 0.62f);
            _grabEnd = _grabAt + 0.5f;
            transform.rotation = Quaternion.LookRotation(flat.sqrMagnitude > 0.001f ? flat : transform.forward);
            GrabRpc();
        }

        bool _backAfterGrab;

        bool NearPlayer(float range)
        {
            foreach (var p in PlayerNetwork.All.Values)
                if (!p.IsDead && !p.IsHidden && (p.transform.position - transform.position).sqrMagnitude < range * range) return true;
            return false;
        }

        void GoBack()
        {
            _target = null;
            State.Value = SpectatorState.Retour;
            if (!_agent.enabled) { Sit(); return; }
            _agent.isStopped = false;
            _agent.speed = walkSpeed;
            if (NavMesh.SamplePosition(_seatPos, out var hit, 2f, NavMesh.AllAreas)) _agent.SetDestination(hit.position);
            else Sit();
        }

        void Sit()
        {
            if (_agent.enabled) _agent.enabled = false;
            _mover.enabled = false;
            transform.SetPositionAndRotation(_seatPos, _seatRot);
            State.Value = SpectatorState.Assis;
        }

        [Rpc(SendTo.Everyone)]
        void GrabRpc()
        {
            if (rig != null) rig.Play("Assoit");
            if (voice != null) voice.PlayOneShot(CinemaSounds.Shush(), 1f);
            // Le fauteuil reçoit le joueur quand les mains s'abattent (0,35 s dans le son).
            ProceduralAudio.PlayMonster("Spectateur_Assoit", transform.position + Vector3.up * 0.8f, 1f, 2f, 20f, Mathf.Max(0f, (rig != null ? rig.Impact("Assoit") : 0.62f) - 0.35f));
        }

        // La salle fait ses bruits d'un seul corps : une seule fois pour tout le monde.
        static float _crowdUp = -100f, _crowdDown = -100f, _laugh = -100f, _necks = -100f;
        bool _turned;

        static bool Once(ref float last, float pause)
        {
            if (Time.time < last + pause) return false;
            last = Time.time;
            return true;
        }

        void StateSounds(SpectatorState previous, SpectatorState state)
        {
            var at = transform.position + Vector3.up;
            if (state == SpectatorState.Debout && previous == SpectatorState.Assis && Once(ref _crowdUp, 3f)) ProceduralAudio.PlayMonster("Spectateurs_Levent", at, 1f, 5f, 45f);
            if (state == SpectatorState.Retour && previous == SpectatorState.Debout && Once(ref _crowdDown, 5f)) ProceduralAudio.PlayMonster("Spectateurs_Rassoient", at, 1f, 5f, 45f);
        }

        // ------------------------------------------------------------------
        // Corps (tous les clients) : assis / debout, tête tournée, « chut », visage qui renvoie le film
        // ------------------------------------------------------------------

        float _headYaw;
        SpectatorState _shown = SpectatorState.Assis;
        static ulong _seatedSeen;
        static float _clapFrom = -100f;

        float _idleYaw, _idleSeed = -1f;

        /// <summary>
        /// Assis, sans rien entendre : de petits mouvements de tête au hasard. Et quand le joueur passe tout près
        /// sans le regarder, il tourne lentement la tête vers lui (seulement à l'écran de ce joueur).
        /// </summary>
        float IdleYaw()
        {
            if (_idleSeed < 0f) _idleSeed = Random.value * 100f;
            float target = (Mathf.PerlinNoise(_idleSeed, Time.time * 0.12f) - 0.5f) * 36f;
            var me = PlayerNetwork.Local;
            if (me != null && !me.IsDead && me.cameraRoot != null && head != null)
            {
                var toMe = me.cameraRoot.position - head.position;
                bool watched = Vector3.Angle(me.cameraRoot.forward, -toMe) < 40f;
                if (toMe.magnitude < 5f && !watched)
                {
                    var local = transform.InverseTransformDirection(toMe);
                    target = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -150f, 150f);
                }
            }
            // Lentement : il ne faut pas qu'on le voie faire.
            _idleYaw = Mathf.MoveTowardsAngle(_idleYaw, target, Time.deltaTime * 25f);
            return _idleYaw;
        }

        void UpdateBody()
        {
            if (rig == null || !IsSpawned) return;
            var gm = GameManager.Instance;
            var state = State.Value;
            bool standing = state != SpectatorState.Assis;
            if (state != _shown)
            {
                // Rassis : la salle n'attend pas, il est de nouveau à sa place.
                if (!standing) rig.StopGesture();
                StateSounds(_shown, state);
                _shown = state;
            }
            // Trois façons d'être assis. Debout : « Leve » se joue une fois puis il reste droit, les bras collés.
            rig.Drive("Marche", standing ? "Leve" : "Assis_" + (1 + SeatIndex.Value * 5 % 3), !standing, standing ? 0.05f : 0.5f);

            if (standing && rig.StepNow()) ProceduralAudio.PlayMonster("Spectateur_Pas", transform.position, 0.6f, 1.5f, 16f);

            // La tête se tourne vers ce qu'il a entendu (au plus ~150°, comme un hibou poli).
            bool shushing = gm != null && gm.ServerNow < LookUntil.Value;
            float targetYaw = 0f;
            if (shushing)
            {
                var local = transform.InverseTransformPoint(LookAt.Value);
                targetYaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -150f, 150f);
            }
            else if (!standing) targetYaw = IdleYaw();
            // Une nuque qui craque... pas deux cents à la fois.
            if (shushing && !_turned && Once(ref _necks, 0.12f)) ProceduralAudio.PlayMonster("Spectateur_Tete", transform.position + Vector3.up * 1.2f, 0.7f, 1.5f, 14f);
            _turned = shushing;
            _headYaw = Mathf.LerpAngle(_headYaw, targetYaw, Time.deltaTime * 4f);

            // Un joueur vient d'être assis de force : toute la salle applaudit, exactement ensemble.
            bool clapping = false;
            if (gm != null)
            {
                ulong seated = gm.SeatedPlayers.Value;
                if ((seated & ~_seatedSeen) != 0)
                {
                    _clapFrom = gm.ServerNow + 0.8f;
                    // Le rire de 1957, coupé net au milieu.
                    if (Once(ref _laugh, 4f)) ProceduralAudio.PlayMonster("Spectateur_Rire", transform.position + Vector3.up * 1.5f, 0.9f, 5f, 45f, 1f);
                }
                _seatedSeen = seated;
                clapping = !standing && gm.ServerNow > _clapFrom && gm.ServerNow < _clapFrom + 4f;
            }
            if (clapping) rig.Overlay("Applaudit", true, Mathf.Repeat(gm.ServerNow, 1f));
            else rig.Overlay("Chut", shushing); // l'index devant le visage tant qu'il regarde
            if (rig.Gesture == null && (!standing || shushing)) rig.HeadLook = Quaternion.Euler(shushing ? 6f : 0f, _headYaw, 0f);

            // Le visage renvoie la lumière du film (plus fort quand l'écran est clair, blanc vif quand il s'arrête).
            if (face != null)
            {
                _faceBlock ??= new MaterialPropertyBlock();
                float glow = CinemaVisuals.Instance != null ? CinemaVisuals.Instance.ScreenBrightness : 0.6f;
                face.GetPropertyBlock(_faceBlock);
                _faceBlock.SetColor("_EmissionColor", new Color(0.75f, 0.82f, 1f) * (0.08f + glow * 0.55f));
                face.SetPropertyBlock(_faceBlock);
            }
        }
    }
}
