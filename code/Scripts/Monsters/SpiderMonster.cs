using System.Collections.Generic;
using System.Linq;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum SpiderState : byte { Patrouille, Poursuite, Attaque, Fuite }

    /// <summary>
    /// L'Araignée du plafond : se déplace uniquement au plafond (elle suit les chemins
    /// du NavMesh, mais accrochée en hauteur). Elle patrouille au hasard ; si un joueur
    /// entre dans son cône de vision (vers le bas), elle le poursuit par le plafond,
    /// se laisse tomber sur lui au bout de son fil, puis remonte.
    /// Elle abandonne si elle perd le joueur de vue quelques secondes.
    /// Une lampe allumée se voit de plus loin. Un coup d'épée ou de bâton la fait fuir.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class SpiderMonster : NetworkBehaviour, INoiseListener, IHittable
    {
        [Header("Plafond")]
        [Tooltip("Hauteur où l'araignée est accrochée (juste sous le plafond).")]
        public float ceilingHeight = 3.15f;
        [Tooltip("Hauteur où elle descend pour attaquer.")]
        public float attackHeight = 1.2f;
        public float dropSpeed = 6f;
        public float climbSpeed = 4f;

        [Header("Vitesses")]
        public float patrolSpeed = 1.8f;
        public float chaseSpeed = 4.2f;
        public float fleeSpeed = 6f;

        [Header("Vision (cône vers le bas)")]
        public float sightRange = 10f;
        public float sightAngle = 75f;
        [Tooltip("Une lampe allumée se repère de plus loin.")]
        public float flashlightSightRange = 15f;
        public float flashlightSightAngle = 85f;
        [Tooltip("Secondes sans voir le joueur avant d'abandonner.")]
        public float loseSightTime = 4f;

        [Header("Attaque")]
        public float attackReach = 1.1f;
        public int attackDamage = 50;
        public float attackCooldown = 2.5f;
        public float attackHold = 0.6f;

        [Header("Ouïe (va voir les gros bruits)")]
        public float hearingRange = 14f;
        public float hearingThreshold = 0.6f;

        [Header("Tour de l'hôtel")]
        [Tooltip("Nombre de pièces visitées avant de repartir par le salon du piano.")]
        public int lapPoints = 8;

        [Header("Fuite après un coup")]
        public float fleeDuration = 8f;

        [Header("Visuel et sons")]
        public Transform thread;
        public AudioSource skitterSource;

        public readonly NetworkVariable<SpiderState> State = new(SpiderState.Patrouille);

        NavMeshAgent _agent;
        LevelLayout _layout;
        PlayerNetwork _target;
        float _lastSeen;
        float _nextAttack;
        float _attackTimer;
        bool _hasStruck;
        float _fleeTimer;
        float _sightTimer;
        float _repathTimer;
        float _freeze;
        Vector3 _lastPosition;
        readonly Queue<Vector3> _lap = new();
        bool _leaving;

        [Header("À l'affût (aile cachée du Level 8)")]
        [Tooltip("Bruit qui la réveille quand elle est à l'affût dans sa pièce.")]
        public float denHearing = 0.4f;
        [Tooltip("Juste en dessous d'elle, marcher debout suffit (accroupi : rien).")]
        public float denHearingNear = 0.22f;
        public float denNear = 4f;
        MineWing _den; // elle ne quitte pas les archives : immobile au plafond, elle ne réagit qu'au bruit
        int _nest;
        float _rest;

        bool InDen(Vector3 p) => _den == null || _den.archives.Contains(p);

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            skitterSource.clip = ProceduralAudio.Skitter();
            skitterSource.loop = true;
            skitterSource.volume = 0f;
            // Atténuation naturelle (forte de près, qui s'effondre avec la distance) ; les murs font le reste (RoomFactor).
            skitterSource.rolloffMode = AudioRolloffMode.Logarithmic;
            skitterSource.minDistance = 2f;
            skitterSource.maxDistance = 22f;
            ProceduralAudio.Fade(skitterSource);
        }

        float _roomFactor = 1f, _nextRoomCheck;

        /// <summary>
        /// On l'entend bien dans sa pièce et la pièce d'à côté ; plus loin, à travers plusieurs murs, presque plus.
        /// </summary>
        float RoomFactor()
        {
            if (Time.time < _nextRoomCheck) return _roomFactor;
            _nextRoomCheck = Time.time + 0.25f;
            var layout = LevelLayout.Instance;
            var cam = Camera.main;
            if (layout == null || layout.rooms == null || cam == null) return _roomFactor = 1f;
            var me = cam.transform.position;
            int mine = layout.RoomAt(new Vector3(me.x, 1f, me.z));
            int hers = layout.RoomAt(new Vector3(transform.position.x, 1f, transform.position.z));
            if (mine < 0 || hers < 0 || mine == hers) return _roomFactor = 1f;
            var a = layout.rooms[mine].bounds;
            var b = layout.rooms[hers].bounds;
            a.Expand(new Vector3(0.8f, 100f, 0.8f));
            return _roomFactor = a.Intersects(b) ? 0.75f : 0.2f;
        }

        public override void OnNetworkSpawn()
        {
            _lastPosition = transform.position;
            skitterSource.Play();
            State.OnValueChanged += OnStateChanged;
            if (!IsServer) return;

            _layout = LevelLayout.Instance;
            NoiseSystem.Register(this);
            var floor = transform.position;
            _agent.enabled = true;
            _agent.baseOffset = ceilingHeight;
            _agent.Warp(floor);
            // Un tour de l'hôtel au hasard, puis elle repart par le salon du piano.
            _den = _layout.wing;
            if (_den == null)
                foreach (var p in _layout.patrolPoints.OrderBy(_ => Random.value).Take(lapPoints)) _lap.Enqueue(p.position);
            GoToRandomPatrolPoint();
        }

        public override void OnNetworkDespawn()
        {
            State.OnValueChanged -= OnStateChanged;
            if (IsServer) NoiseSystem.Unregister(this);
        }

        // ------------------------------------------------------------------
        // Comportement (serveur)
        // ------------------------------------------------------------------

        void Update()
        {
            if (!IsSpawned) return;
            UpdateVisuals();
            if (!IsServer || !_agent.enabled) return;

            _sightTimer -= Time.deltaTime;
            if (_sightTimer <= 0f)
            {
                _sightTimer = 0.2f;
                LookForPlayers();
            }

            switch (State.Value)
            {
                case SpiderState.Patrouille:
                    MoveHeight(ceilingHeight, climbSpeed);
                    _agent.isStopped = false;
                    _agent.speed = patrolSpeed;
                    if (!_agent.pathPending && _agent.remainingDistance < 0.5f)
                    {
                        if (_den != null && (_rest -= Time.deltaTime) > 0f) break; // elle ne bouge pas, elle écoute
                        if (_leaving) LeaveHotel();
                        else GoToRandomPatrolPoint();
                    }
                    break;

                case SpiderState.Poursuite:
                    Chase();
                    break;

                case SpiderState.Attaque:
                    Attack();
                    break;

                case SpiderState.Fuite:
                    MoveHeight(ceilingHeight, climbSpeed * 2f);
                    _agent.isStopped = false;
                    _agent.speed = fleeSpeed;
                    _fleeTimer -= Time.deltaTime;
                    if (_fleeTimer <= 0f)
                    {
                        State.Value = SpiderState.Patrouille;
                        GoToRandomPatrolPoint();
                    }
                    break;
            }
        }

        /// <summary>Elle a repéré quelqu'un : elle se fige net un instant (on sait qu'elle a vu), puis elle fonce.</summary>
        void Spot()
        {
            _freeze = 0.45f;
            State.Value = SpiderState.Poursuite;
        }

        void Chase()
        {
            MoveHeight(ceilingHeight, climbSpeed);
            if (_freeze > 0f)
            {
                _freeze -= Time.deltaTime;
                _agent.isStopped = true;
                _agent.velocity = Vector3.zero;
                _lastSeen = Time.time;
                return;
            }
            if (_target == null || _target.IsDead || Time.time - _lastSeen > loseSightTime || !InDen(_target.transform.position))
            {
                // Perdu de vue : elle remonte et reprend sa patrouille.
                _target = null;
                State.Value = SpiderState.Patrouille;
                GoToRandomPatrolPoint();
                return;
            }

            _agent.isStopped = false;
            _agent.speed = chaseSpeed;
            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = 0.2f;
                _agent.SetDestination(_target.transform.position);
            }

            if (FlatDistance(_target) < attackReach && Time.time >= _nextAttack && _agent.baseOffset > ceilingHeight - 0.2f)
            {
                State.Value = SpiderState.Attaque;
                _attackTimer = 0f;
                _hasStruck = false;
            }
        }

        void Attack()
        {
            _agent.isStopped = true;
            if (!_hasStruck)
            {
                // Elle se laisse tomber au bout de son fil...
                MoveHeight(attackHeight, dropSpeed);
                if (Mathf.Abs(_agent.baseOffset - attackHeight) < 0.01f)
                {
                    _hasStruck = true;
                    _attackTimer = 0f;
                    if (_target != null && !_target.IsDead && !_target.IsHidden && FlatDistance(_target) < attackReach * 1.6f)
                        _target.TakeDamage(attackDamage, "l'Araignée du plafond");
                }
                return;
            }

            // ... puis remonte et reprend la poursuite.
            _attackTimer += Time.deltaTime;
            if (_attackTimer < attackHold) return;
            _nextAttack = Time.time + attackCooldown;
            if (_target != null && !_target.IsDead) State.Value = SpiderState.Poursuite;
            else
            {
                State.Value = SpiderState.Patrouille;
                GoToRandomPatrolPoint();
            }
        }

        void LookForPlayers()
        {
            if (State.Value != SpiderState.Patrouille && State.Value != SpiderState.Poursuite) return;

            if (_target != null && !_target.IsDead && CanSee(_target))
            {
                _lastSeen = Time.time;
                return;
            }

            var seen = PlayerNetwork.All.Values
                .Where(p => !p.IsDead && CanSee(p))
                .OrderBy(p => Vector3.Distance(p.transform.position, transform.position))
                .FirstOrDefault();
            if (seen == null) return;

            _target = seen;
            _lastSeen = Time.time;
            if (State.Value == SpiderState.Patrouille) Spot();
        }

        bool CanSee(PlayerNetwork player)
        {
            if (player.IsHidden || !InDen(player.transform.position)) return false; // caché dans une armoire
            if (_den != null && State.Value == SpiderState.Patrouille) return false; // à l'affût : seul le bruit la réveille
            var eye = transform.position + Vector3.down * 0.3f;
            var head = player.cameraRoot.position;
            var toPlayer = head - eye;
            float distance = toPlayer.magnitude;

            bool lamp = player.FlashlightOn.Value;
            if (distance > (lamp ? flashlightSightRange : sightRange)) return false;
            if (Vector3.Angle(Vector3.down, toPlayer) > (lamp ? flashlightSightAngle : sightAngle)) return false;

            if (Physics.Raycast(eye, toPlayer / distance, out var hit, distance, ~0, QueryTriggerInteraction.Ignore))
                return hit.collider.transform.IsChildOf(player.transform);
            return true;
        }

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || State.Value != SpiderState.Patrouille) return;
            if (_den != null)
            {
                var flat = noise.position - transform.position;
                flat.y = 0f;
                if (noise.loudness < (flat.magnitude < denNear ? denHearingNear : denHearing) || !InDen(noise.position)) return;
                if (!PlayerNetwork.All.TryGetValue(noise.sourceClientId, out var loud) || loud.IsDead || loud.IsHidden) return;
                _target = loud;
                _lastSeen = Time.time;
                Spot();
                return;
            }
            if (noise.loudness < hearingThreshold) return;
            if (Vector3.Distance(noise.position, transform.position) > hearingRange) return;
            _agent.SetDestination(noise.position); // elle va voir d'où vient le bruit
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            // Repoussée : elle fuit au plafond, loin de celui qui l'a frappée.
            State.Value = SpiderState.Fuite;
            _fleeTimer = weapon == ItemType.Epee ? fleeDuration * 1.5f : fleeDuration;
            _target = null;

            Vector3 from = PlayerNetwork.All.TryGetValue(attackerClientId, out var attacker) ? attacker.transform.position : transform.position;
            var farthest = (_den != null ? _den.spiderNests : _layout.patrolPoints).OrderByDescending(p => Vector3.Distance(p.position, from)).First();
            _agent.isStopped = false;
            _agent.SetDestination(farthest.position);
        }

        /// <summary>Prochaine étape du tour de l'hôtel ; le tour fini, elle part vers le salon du piano.</summary>
        void GoToRandomPatrolPoint()
        {
            if (_den != null)
            {
                // Elle change de coin de plafond de temps en temps : on entend ses pattes, puis plus rien.
                _nest = (_nest + Random.Range(1, _den.spiderNests.Length)) % _den.spiderNests.Length;
                _rest = Random.Range(12f, 20f);
                _agent.SetDestination(_den.spiderNests[_nest].position);
                return;
            }
            if (_lap.Count > 0)
            {
                _agent.SetDestination(_lap.Dequeue());
                return;
            }
            _leaving = true;
            _agent.SetDestination(_layout.pianoSeat.position);
        }

        void LeaveHotel()
        {
            if (GameManager.Instance != null) GameManager.Instance.OnSpiderLeft(NetworkObject);
        }

        void MoveHeight(float target, float speed)
        {
            _agent.baseOffset = Mathf.MoveTowards(_agent.baseOffset, target, speed * Time.deltaTime);
        }

        float FlatDistance(PlayerNetwork player)
        {
            var d = player.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        // ------------------------------------------------------------------
        // Visuels et sons (tout le monde)
        // ------------------------------------------------------------------

        float _dropFrom;
        AudioSource _ceilingLoop;

        /// <summary>Où elle en est de sa chute au bout du fil (0 au plafond, 1 sur le joueur).</summary>
        public float Drop01 { get; private set; }
        /// <summary>Depuis quand elle mord (s) ; négatif : elle ne mord pas.</summary>
        public float BiteTime { get; private set; } = -1f;

        void OnStateChanged(SpiderState previous, SpiderState current)
        {
            float room = RoomFactor();
            var at = transform.position + Vector3.down * 0.3f;
            BiteTime = -1f;
            Drop01 = 0f;
            switch (current)
            {
                case SpiderState.Poursuite when previous == SpiderState.Patrouille: ProceduralAudio.PlayMonster("Araignee_Alerte", at, room, 2f, 24f); break;
                case SpiderState.Attaque:
                    _dropFrom = transform.position.y;
                    // Dans le son, le fil claque à 1,1 s : on saute le début pour qu'il claque à la fin de la chute.
                    ProceduralAudio.PlayMonster("Araignee_Fil", at, room, 2f, 20f, 0f, Mathf.Max(0f, 1.1f - (ceilingHeight - attackHeight) / dropSpeed));
                    break;
                case SpiderState.Fuite: ProceduralAudio.PlayMonster("Araignee_Fuite", at, room, 2f, 26f); break;
            }
            if (previous == SpiderState.Attaque && current != SpiderState.Fuite) ProceduralAudio.PlayMonster("Araignee_Remonte", at, room * 0.8f, 2f, 18f);
        }

        void UpdateVisuals()
        {
            if (State.Value == SpiderState.Attaque)
            {
                Drop01 = Mathf.Clamp01((_dropFrom - transform.position.y) / Mathf.Max(0.1f, ceilingHeight - attackHeight));
                if (BiteTime >= 0f) BiteTime += Time.deltaTime;
                else if (Drop01 > 0.97f)
                {
                    BiteTime = 0f;
                    ProceduralAudio.PlayMonster("Araignee_Morsure", transform.position + Vector3.down * 0.5f, 1f, 2f, 18f);
                }
            }
            // Le fil qui la relie au plafond quand elle descend.
            float drop = Mathf.Max(0f, ceilingHeight - transform.position.y);
            if (thread != null)
            {
                thread.gameObject.SetActive(drop > 0.05f);
                thread.localScale = new Vector3(0.015f, drop, 0.015f);
                thread.localPosition = Vector3.up * (drop / 2f);
            }

            float speed = (transform.position - _lastPosition).magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastPosition = transform.position;
            skitterSource.volume = Mathf.MoveTowards(skitterSource.volume, Mathf.Clamp01(speed / 3f) * 0.4f * RoomFactor(), Time.deltaTime * 3f);
            // En patrouille : elle gratte le plafond, et des miettes de plâtre tombent. Immobile, on n'entend rien.
            if (_ceilingLoop == null)
            {
                _ceilingLoop = ProceduralAudio.MonsterLoop(transform, "Araignee_Plafond", 1.5f, 16f);
                if (_ceilingLoop != null) _ceilingLoop.transform.localPosition = Vector3.zero;
            }
            if (_ceilingLoop != null)
                _ceilingLoop.volume = Mathf.MoveTowards(_ceilingLoop.volume, State.Value == SpiderState.Patrouille && speed > 0.2f && speed < 20f ? 0.55f * RoomFactor() : 0f, Time.deltaTime * 2f);
            skitterSource.pitch = 0.8f + Mathf.Clamp01(speed / 5f) * 0.6f;
        }
    }
}
