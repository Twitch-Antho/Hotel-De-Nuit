using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum StagehandState : byte { Ronde, Enquete, Chasse, Cordes, Etourdi }

    /// <summary>
    /// Le Machiniste (Level 8, deuxième monstre des Ateliers). Un grand machiniste de théâtre en bleu de travail,
    /// un sac de sable en toile de jute à la place de la tête (deux croix cousues pour les yeux), des cordes
    /// enroulées sur l'épaule, un crochet de levage à la main. Il fait la ronde des trois étages.
    /// - Il entend les pas (pas à travers les planchers, sauf les gros bruits : un monte-charge, un objet lâché).
    /// - Il voit à 14 m ; s'il voit un joueur, il le poursuit et frappe avec son crochet.
    /// - On lui échappe en changeant d'étage... sauf qu'il prend les cordes de la cage du monte-charge :
    ///   on l'entend grincer, puis il réapparaît à l'étage du joueur, près de la cage.
    /// - Un coup (épée, batte, pied de biche) l'étourdit quelques secondes. Les joueurs cachés ne sont pas vus.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class StagehandMonster : NetworkBehaviour, IHittable, INoiseListener
    {
        public float walkSpeed = 1.5f;
        public float chaseSpeed = 3.7f;
        public float sightRange = 14f;
        public float sightAngle = 75f;
        public float hearingRange = 16f;
        public float hearingThreshold = 0.22f;
        public float attackDistance = 1.5f;
        public int damage = 34;
        public float attackCooldown = 1.6f;
        public float loseSightTime = 5f;
        public float searchTime = 10f;
        [Tooltip("Le joueur a changé d'étage : temps avant qu'il prenne les cordes, puis temps de la montée.")]
        public float ropeDelay = 2.5f, ropeTime = 3.5f;

        [Header("Corps")]
        public PosedRig rig;
        public GameObject visual;
        public AudioSource voice;

        public readonly NetworkVariable<StagehandState> State = new();

        public static StagehandMonster Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        NavMeshAgent _agent;
        NaturalMover _mover;
        LevelLayout _layout;
        PlayerNetwork _target;
        Vector3 _searchCenter, _ropeTo;
        float _timer, _sight, _lastSeen, _attackReady, _offFloor;
        int _patrol;
        PlayerNetwork _prey;
        float _listening, _hitAt = -1f, _swingEnd, _ropesUp = -1f;
        const float ClimbTime = 1f; // les cordes le hissent (fiche « Cordes »)

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            NoiseSystem.Register(this);
            _agent.enabled = true;
            _agent.Warp(transform.position);
            _patrol = Random.Range(0, 100);
            NextPatrol();
        }

        public override void OnNetworkDespawn()
        {
            if (Instance == this) Instance = null;
            NoiseSystem.Unregister(this);
        }

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || !_agent.enabled || noise.loudness < hearingThreshold) return;
            if (State.Value is StagehandState.Chasse or StagehandState.Cordes or StagehandState.Etourdi) return;
            if ((noise.position - transform.position).sqrMagnitude > hearingRange * hearingRange) return;
            // À travers un plancher, il n'entend que les gros bruits (et il y va par les cordes).
            if (Mathf.Abs(noise.position.y - transform.position.y) > 2.5f)
            {
                if (noise.loudness < 0.7f) return;
                TakeRopes(noise.position);
                return;
            }
            _searchCenter = noise.position;
            _timer = searchTime;
            if (State.Value == StagehandState.Ronde)
            {
                // Il s'arrête net et penche l'oreille vers le plancher (2 s) avant d'y aller : le joueur a le temps de filer.
                State.Value = StagehandState.Enquete;
                _listening = 2f;
                _timer += 2f;
                _agent.isStopped = true;
                GestureRpc(false);
                return;
            }
            if (_listening <= 0f) Go(StagehandState.Enquete, noise.position, walkSpeed * 1.6f);
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer || State.Value == StagehandState.Cordes) return;
            State.Value = StagehandState.Etourdi;
            _listening = 0f;
            _hitAt = -1f; // le coup en cours est coupé
            _timer = weapon == ItemType.Epee ? 4f : 2.5f;
            _agent.isStopped = true;
            GruntRpc();
        }

        void Update()
        {
            if (!IsSpawned) return;
            UpdateBody();
            if (!IsServer || _layout == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;
            if (State.Value != StagehandState.Cordes && !_agent.enabled) return;

            switch (State.Value)
            {
                case StagehandState.Ronde:
                    if (LookForPrey()) break;
                    if (Arrived()) NextPatrol();
                    break;
                case StagehandState.Enquete:
                    _timer -= Time.deltaTime;
                    if (LookForPrey()) break;
                    if (_listening > 0f)
                    {
                        _listening -= Time.deltaTime;
                        if (_listening <= 0f) Go(StagehandState.Enquete, _searchCenter, walkSpeed * 1.6f);
                        break;
                    }
                    if (_timer <= 0f) { NextPatrol(); break; }
                    if (Arrived()) Wander();
                    break;
                case StagehandState.Chasse:
                    Chase();
                    break;
                case StagehandState.Cordes:
                    _timer -= Time.deltaTime;
                    if (_ropesUp > 0f && Time.time >= _ropesUp)
                    {
                        // Hissé hors de vue : il passe dans la cage.
                        _ropesUp = -1f;
                        var shaft = _layout.lift.transform.position;
                        transform.position = new Vector3(shaft.x - 1.6f, -500f, shaft.z);
                    }
                    if (_timer <= 0f) Land();
                    break;
                case StagehandState.Etourdi:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) { _searchCenter = transform.position; _timer = searchTime; Go(StagehandState.Enquete, transform.position, walkSpeed); }
                    break;
            }
        }

        bool LookForPrey()
        {
            _sight -= Time.deltaTime;
            if (_sight > 0f) return false;
            _sight = 0.3f;
            var seen = Vision.Closest(transform.position + Vector3.up * 1.8f, transform.forward, sightRange, sightAngle);
            if (seen == null || seen.IsHidden) return false;
            _target = seen;
            _lastSeen = Time.time;
            _offFloor = 0f;
            GruntRpc();
            _listening = 0f;
            Go(StagehandState.Chasse, seen.transform.position, chaseSpeed);
            return true;
        }

        void Chase()
        {
            // Pendant son coup : arrêté, il suit sa cible du regard jusqu'à l'impact (élan bien visible, on peut reculer).
            if (Time.time < _swingEnd)
            {
                _agent.isStopped = true;
                if (_prey == null) return;
                var away = _prey.transform.position - transform.position;
                _mover.Face = Quaternion.LookRotation(Flat(away));
                if (_hitAt < 0f || Time.time < _hitAt) return;
                _hitAt = -1f;
                away.y = 0f;
                if (!_prey.IsDead && !_prey.IsHidden && away.magnitude < attackDistance + 0.6f)
                    _prey.TakeDamage(damage, "le crochet du Machiniste", transform.position + Vector3.up * 1.4f);
                return;
            }
            if (_target == null || _target.IsDead || _target.IsHidden || Time.time - _lastSeen > loseSightTime)
            {
                _target = null;
                _searchCenter = transform.position;
                _timer = searchTime;
                Go(StagehandState.Enquete, transform.position, walkSpeed);
                return;
            }
            var to = _target.transform.position - transform.position;
            // Le joueur a changé d'étage : il prend les cordes de la cage.
            if (Mathf.Abs(to.y) > 2.5f)
            {
                _offFloor += Time.deltaTime;
                _agent.isStopped = true;
                _mover.Face = Quaternion.LookRotation(Flat(to));
                if (_offFloor > ropeDelay) TakeRopes(_target.transform.position);
                return;
            }
            _offFloor = 0f;
            if (Vision.CanSee(transform.position + Vector3.up * 1.8f, transform.forward, _target, sightRange, 120f)) _lastSeen = Time.time;
            _agent.isStopped = false;
            _mover.Face = null;
            _agent.speed = chaseSpeed * _mover.Pace;
            _agent.SetDestination(_target.transform.position);
            to.y = 0f;
            if (to.magnitude > attackDistance || Time.time < _attackReady) return;
            _attackReady = Time.time + attackCooldown;
            _prey = _target;
            _hitAt = Time.time + Mathf.Max(0.2f, rig != null ? rig.Impact("Crochet") : 0.58f);
            _swingEnd = _hitAt + 0.42f;
            GestureRpc(true);
        }

        /// <summary>Il grimpe dans la cage du monte-charge et redescend (ou monte) à l'étage du bruit.</summary>
        void TakeRopes(Vector3 toward)
        {
            if (_layout.lift == null) return;
            var shaft = _layout.lift.transform.position;
            var landing = new Vector3(shaft.x - 2.6f, toward.y, shaft.z);
            if (!NavMesh.SamplePosition(landing, out var hit, 3f, NavMesh.AllAreas) || Mathf.Abs(hit.position.y - toward.y) > 1.5f) return;
            _ropeTo = hit.position;
            _searchCenter = toward;
            State.Value = StagehandState.Cordes;
            _timer = ropeTime;
            RopesRpc(transform.position, _ropeTo);
            _agent.enabled = false;
            _mover.enabled = false;
            _ropesUp = Time.time + ClimbTime;
            _hitAt = -1f;
            _swingEnd = 0f;
        }

        void Land()
        {
            transform.position = _ropeTo;
            _agent.enabled = true;
            _agent.Warp(_ropeTo);
            _mover.enabled = true;
            if (_target != null && !_target.IsDead && !_target.IsHidden && Mathf.Abs(_target.transform.position.y - _ropeTo.y) < 2.5f)
            {
                _lastSeen = Time.time;
                _offFloor = 0f;
                Go(StagehandState.Chasse, _target.transform.position, chaseSpeed);
            }
            else
            {
                _target = null;
                _timer = searchTime;
                Go(StagehandState.Enquete, _searchCenter, walkSpeed * 1.6f);
            }
        }

        void NextPatrol()
        {
            var points = _layout.patrolPoints;
            if (points == null || points.Length == 0) { Wander(); return; }
            var p = points[_patrol++ % points.Length];
            if (p == null) return;
            // Pas à travers les planchers : si le point de ronde est à un autre étage, il prend l'escalier (le NavMesh).
            Go(StagehandState.Ronde, p.position, walkSpeed);
            if (Random.value < 0.35f) _mover.LookAround();
        }

        void Wander()
        {
            for (int k = 0; k < 6; k++)
            {
                var p = _searchCenter + new Vector3(Random.Range(-5f, 5f), 0f, Random.Range(-5f, 5f));
                if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) continue;
                if (Mathf.Abs(hit.position.y - _searchCenter.y) > 1.5f) continue;
                Go(State.Value == StagehandState.Ronde ? StagehandState.Ronde : StagehandState.Enquete, hit.position, walkSpeed);
                if (Random.value < 0.4f) _mover.LookAround();
                return;
            }
        }

        bool Arrived() => !_agent.pathPending && _agent.remainingDistance < 0.6f;

        void Go(StagehandState state, Vector3 destination, float speed)
        {
            State.Value = state;
            if (!_agent.enabled) return;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.001f ? Vector3.forward : v;
        }

        // ------------------------------------------------------------------
        // Sons et corps (tous les clients)
        // ------------------------------------------------------------------

        float _crashAt = -1f, _hoisted = -10f;

        [Rpc(SendTo.Everyone)]
        void GruntRpc()
        {
            if (ProceduralAudio.PlayMonster("Machiniste_Sac", transform.position + Vector3.up * 1.9f, 0.9f, 2f, 22f)) return;
            if (voice != null) voice.PlayOneShot(CostumeSounds.Sandbag(), 0.9f);
        }

        [Rpc(SendTo.Everyone)]
        void GestureRpc(bool swing)
        {
            if (rig != null) rig.Play(swing ? "Crochet" : "Ecoute");
            if (!swing) return;
            float impact = rig != null ? rig.Impact("Crochet") : 0.58f;
            // Dans le son, le crochet cogne à 0,38 s.
            if (!ProceduralAudio.PlayMonster("Machiniste_Crochet", transform.position + Vector3.up * 1.4f, 1f, 2f, 26f, Mathf.Max(0f, impact - 0.38f))) _crashAt = Time.time + impact;
        }

        [Rpc(SendTo.Everyone)]
        void RopesRpc(Vector3 from, Vector3 to)
        {
            if (rig != null) rig.Play("Cordes");
            _hoisted = Time.time;
            // Le grincement des cordes dans la cage : on l'entend aux deux étages.
            if (!ProceduralAudio.PlayMonster("Machiniste_Corde", from + Vector3.up * 2f, 1f, 3f, 36f)) AudioSource.PlayClipAtPoint(CostumeSounds.Winch(), from, 1f);
            if (!ProceduralAudio.PlayMonster("Machiniste_Corde", to + Vector3.up * 2f, 1f, 3f, 36f)) AudioSource.PlayClipAtPoint(CostumeSounds.Creak(), to, 1f);
        }

        void UpdateBody()
        {
            var state = State.Value;
            // Pris par les cordes : on le voit monter pendant une seconde, puis il n'est plus là.
            bool hidden = state == StagehandState.Cordes && Time.time > _hoisted + ClimbTime - 0.05f;
            if (visual != null && visual.activeSelf == hidden) visual.SetActive(!hidden);
            UpdateLoops(state, hidden);
            if (_crashAt > 0f && Time.time >= _crashAt)
            {
                _crashAt = -1f;
                if (voice != null && state == StagehandState.Chasse) voice.PlayOneShot(CostumeSounds.Crash(), 0.5f);
            }
            if (rig == null || hidden) return;
            if (state == StagehandState.Etourdi && rig.Gesture != null) rig.StopGesture();
            rig.Drive(state == StagehandState.Chasse ? "Chasse" : "Marche", state == StagehandState.Etourdi ? "Etourdi" : null,
                state is StagehandState.Etourdi or StagehandState.Cordes);
            // Un pas lourd : le plancher résonne par en dessous.
            if (rig.StepNow()) ProceduralAudio.PlayMonster("Machiniste_Pas", transform.position, state == StagehandState.Chasse ? 1f : 0.75f, 2f, 24f);
        }

        AudioSource _sand, _breath;

        /// <summary>Le sable qui coule de son sac quand il bouge ; son souffle dans la toile, plus fort quand il cherche.</summary>
        void UpdateLoops(StagehandState state, bool hidden)
        {
            if (_sand == null) _sand = ProceduralAudio.MonsterLoop(transform, "Machiniste_Sable", 1.2f, 12f);
            if (_breath == null) _breath = ProceduralAudio.MonsterLoop(transform, "Machiniste_Souffle", 1.5f, 15f);
            bool moving = rig != null && rig.Speed > 0.3f;
            if (_sand != null) _sand.volume = Mathf.MoveTowards(_sand.volume, hidden || !moving ? 0f : 0.35f, Time.deltaTime * 2f);
            float breath = hidden ? 0f : state switch { StagehandState.Chasse => 0.8f, StagehandState.Enquete => 0.5f, _ => 0.25f };
            if (_breath != null) _breath.volume = Mathf.MoveTowards(_breath.volume, breath, Time.deltaTime * 2f);
        }
    }
}
