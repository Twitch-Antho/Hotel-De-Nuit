using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum GuardState : byte { Poste, Ronde, Enquete, Poursuite, Retour, Etourdi, Reparation }

    /// <summary>
    /// Garde de la sécurité (Level 4). L'un fait des rondes dans le couloir, l'autre surveille les écrans.
    /// - Une caméra filme un joueur : le garde le plus proche va voir sur place et fouille.
    /// - Il voit lui-même un joueur (par exemple entrer dans une chambre) : il fonce sur lui.
    /// - Alarme générale (un humain a crié) : les deux gardes savent où est le joueur recherché et le traquent.
    /// S'il l'attrape, le joueur est assommé et se réveille au spawn, les mains vides.
    /// Les joueurs cachés (placard, sous un lit) ne sont pas vus.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class GuardMonster : NetworkBehaviour, IHittable
    {
        public float walkSpeed = 1.3f;
        public float chaseSpeed = 3.9f;
        public float sightRange = 15f;
        public float sightAngle = 75f;
        public float catchDistance = 1.3f;
        public float searchTime = 6f;
        public float loseSightTime = 5f;

        [Header("Visuel et sons")]
        public AudioSource voice;
        public AudioSource steps;
        [Tooltip("Petite lampe torche du garde, allumée quand il cherche.")]
        public Light torch;
        [Tooltip("Lanterne à huile tenue haut : elle balaie et sert de champ de vision (Level 4, livrée de 1957).")]
        public GuardLantern lantern;
        [Tooltip("Corps articulé (marche, lanterne levée, frapper à une porte).")]
        public HumanRig rig;

        /// <summary>Vrai : il fait des rondes ; faux : il reste devant les écrans (réglé à l'apparition).</summary>
        [HideInInspector] public bool patrols;

        public readonly NetworkVariable<GuardState> State = new(GuardState.Poste);

        public static readonly List<GuardMonster> All = new();

        /// <summary>Le garde chargé de remettre le générateur en route (serveur), ou null.</summary>
        public static GuardMonster Repairer { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            All.Clear();
            Repairer = null;
        }

        /// <summary>Le générateur vient d'être coupé : le garde le plus proche (pas en pleine poursuite) ira le relancer.</summary>
        public static void AssignRepair()
        {
            var layout = LevelLayout.Instance;
            if (layout == null || layout.generatorPoint == null) return;
            GuardMonster best = null;
            float bestDistance = float.MaxValue;
            foreach (var g in All)
            {
                if (g == null || !g.IsServer) continue;
                float d = (g.transform.position - layout.generatorPoint.position).sqrMagnitude;
                if (g.State.Value == GuardState.Poursuite) d += 10000f; // on préfère un garde libre
                if (d < bestDistance) { bestDistance = d; best = g; }
            }
            Repairer = best;
            if (best != null) best._repairTimer = -1f;
        }

        float _repairTimer = -1f;

        NavMeshAgent _agent;
        LevelLayout _layout;
        PlayerNetwork _target;
        Vector3 _lastKnown;
        float _timer, _sightTimer, _lastSeen;
        int _patrolIndex;
        bool _started;
        Vector3 _lastPosition;

        NaturalMover _mover;
        float _pause;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
            if (_mover == null) _mover = gameObject.AddComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            _lastPosition = transform.position;
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _agent.enabled = true;
            _agent.Warp(transform.position);
        }

        public override void OnNetworkDespawn() => All.Remove(this);

        /// <summary>Envoie le garde libre le plus proche fouiller un endroit (filmé par une caméra).</summary>
        public static void SendClosestToInvestigate(Vector3 position, int count = 1)
        {
            var free = new List<GuardMonster>();
            foreach (var g in All)
                if (g != null && g.IsServer && g.State.Value is not (GuardState.Poursuite or GuardState.Etourdi)) free.Add(g);
            free.Sort((a, b) => (a.transform.position - position).sqrMagnitude.CompareTo((b.transform.position - position).sqrMagnitude));
            for (int i = 0; i < free.Count && i < count; i++) free[i].Investigate(position);
        }

        /// <summary>Un client a signalé un intrus dans sa chambre : tous les gardes y vont et la fouillent longuement.</summary>
        public static void SendAllToSearch(Vector3 roomCenter)
        {
            foreach (var g in All)
            {
                if (g == null || !g.IsServer || g.State.Value is GuardState.Poursuite or GuardState.Etourdi) continue;
                g.Investigate(roomCenter, 12f);
            }
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            State.Value = GuardState.Etourdi;
            _timer = weapon == ItemType.Epee ? 4f : 2f;
            _agent.isStopped = true;
            // Il a vu qui l'a frappé : alarme.
            // Il a vu qui l'a frappé : alarme (et frapper un garde rend suspect, même dans le couloir).
            if (PlayerNetwork.All.TryGetValue(attackerClientId, out var attacker) && GameManager.Instance != null)
            {
                GameManager.Instance.MarkSuspect(attacker);
                GameManager.Instance.RaiseAlarm(attacker);
            }
        }

        void Go(GuardState state, Vector3 destination, float speed)
        {
            if (state != GuardState.Ronde) { CloseAjarDoor(); Aim.Value = Vector3.zero; Gesture.Value = 0; }
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            // Démarrage tranquille en ronde, vif quand il fonce sur quelqu'un.
            _agent.acceleration = state is GuardState.Poursuite or GuardState.Enquete ? 7f : 2.5f;
            _mover.Face = null;
            _pause = 0f;
            _agent.SetDestination(destination);
        }

        void Investigate(Vector3 position, float duration = -1f)
        {
            _lastKnown = position;
            _timer = duration > 0f ? duration : searchTime;
            Go(GuardState.Enquete, position, chaseSpeed * 0.75f);
        }

        bool Arrived => !_agent.pathPending && _agent.remainingDistance < 0.5f;

        void Update()
        {
            if (!IsSpawned) return;
            UpdateFeedback();
            if (!IsServer || !_agent.enabled || _layout == null) return;
            if (!_started)
            {
                _started = true;
                if (patrols) NextPatrolPoint(); else GoToPost();
            }

            var gm = GameManager.Instance;
            if (State.Value == GuardState.Etourdi)
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f) GoToPost();
                return;
            }

            // Alarme générale : il sait où est le joueur recherché. Il ne l'attaque que s'il est entré dans une chambre ;
            // sinon il va simplement voir ce qui se passe là-bas.
            if (gm != null && gm.Alarm.Value && gm.AlarmTarget != null && !gm.AlarmTarget.IsHidden)
            {
                if (gm.IsSuspect(gm.AlarmTarget))
                {
                    _target = gm.AlarmTarget;
                    _lastSeen = Time.time;
                    if (State.Value != GuardState.Poursuite) Go(GuardState.Poursuite, _target.transform.position, chaseSpeed);
                }
                else if (State.Value is GuardState.Poste or GuardState.Ronde or GuardState.Retour)
                    Investigate(gm.AlarmTarget.transform.position);
            }

            LookForPlayers(gm);

            // Générateur coupé : le garde désigné va le remettre en route dès qu'il est libre.
            if (gm != null && gm.CamerasOn.Value && Repairer == this) Repairer = null;
            if (gm != null && !gm.CamerasOn.Value && Repairer == this && _layout.generatorPoint != null
                && State.Value is GuardState.Poste or GuardState.Ronde or GuardState.Retour)
            {
                _repairTimer = -1f;
                Go(GuardState.Reparation, _layout.generatorPoint.position, walkSpeed * 1.6f);
            }

            switch (State.Value)
            {
                case GuardState.Reparation:
                    if (gm == null || gm.CamerasOn.Value) { GoBack(); break; }
                    if (!Arrived) break;
                    if (_repairTimer < 0f) _repairTimer = Random.Range(20f, 25f);
                    _agent.isStopped = true;
                    _mover.Face = _layout.generatorPoint.rotation;
                    _repairTimer -= Time.deltaTime;
                    if (_repairTimer <= 0f)
                    {
                        gm.RestoreGenerator();
                        Repairer = null;
                        GoBack();
                    }
                    break;
                case GuardState.Poste:
                    if (Arrived && _layout.guardPost != null) _mover.Face = _layout.guardPost.rotation;
                    break;
                case GuardState.Ronde:
                    if (_route.Count > 0) { TickRoute(); break; }
                    if (!Arrived) break;
                    // Au bout de chaque bout de ronde, il s'arrête quelques secondes et jette un œil autour de lui.
                    if (_pause <= 0f) _pause = Random.Range(1.5f, 4f);
                    _agent.isStopped = true;
                    _mover.LookAround();
                    _pause -= Time.deltaTime;
                    if (_pause <= 0.01f) NextPatrolPoint();
                    break;
                case GuardState.Enquete:
                    if (Arrived)
                    {
                        _agent.isStopped = true;
                        _mover.LookAround(); // il regarde autour de lui, par à-coups
                        _timer -= Time.deltaTime;
                        if (_timer <= 0f) GoBack();
                    }
                    break;
                case GuardState.Poursuite:
                    Chase(gm);
                    break;
                case GuardState.Retour:
                    if (Arrived)
                    {
                        if (patrols) NextPatrolPoint(); else GoToPost();
                    }
                    break;
            }
        }

        void LookForPlayers(GameManager gm)
        {
            _sightTimer -= Time.deltaTime;
            if (_sightTimer > 0f) return;
            _sightTimer = 0.2f;
            // Il voit ce que sa lanterne éclaire (et, tout près, il entend respirer : 1,5 m).
            PlayerNetwork seen = null;
            if (lantern != null)
            {
                foreach (var p in PlayerNetwork.All.Values)
                {
                    if (p == null || p.IsDead || p.IsHidden) continue;
                    var flat = p.transform.position - transform.position;
                    flat.y = 0f;
                    if (flat.magnitude < 1.5f || lantern.CanSee(p)) { seen = p; break; }
                }
            }
            else seen = Vision.Closest(transform.position + Vector3.up * 1.7f, transform.forward, sightRange, sightAngle);
            // Un joueur qui n'est pas entré dans une chambre ne l'intéresse pas.
            if (seen == null || gm == null || !gm.IsSuspect(seen)) return;
            _target = seen;
            _lastSeen = Time.time;
            _lastKnown = seen.transform.position;
            if (gm != null) gm.RefreshAlarm(seen);
            if (State.Value != GuardState.Poursuite)
            {
                ShoutRpc();
                Go(GuardState.Poursuite, seen.transform.position, chaseSpeed);
            }
        }

        void Chase(GameManager gm)
        {
            bool alarmTarget = gm != null && gm.Alarm.Value && gm.AlarmTarget == _target;
            if (_target == null || _target.IsDead || (!alarmTarget && Time.time - _lastSeen > loseSightTime) || _target.IsHidden
                || gm == null || !gm.IsSuspect(_target))
            {
                // Perdu de vue : il fouille le dernier endroit où il l'a vu.
                var spot = _target != null && !_target.IsDead ? _lastKnown : transform.position;
                _target = null;
                Investigate(spot);
                return;
            }
            _lastKnown = _target.transform.position;
            _agent.speed = chaseSpeed * _mover.Pace;
            _agent.SetDestination(_lastKnown);
            var flat = _target.transform.position - transform.position;
            flat.y = 0f;
            if (flat.magnitude > catchDistance) return;
            if (gm != null && gm.IsSuspect(_target)) { gm.KnockOutPlayer(_target); GrabRpc(); }
            _target = null;
            GoBack();
        }

        void GoBack()
        {
            if (patrols) NextPatrolPoint();
            else if (_layout.guardPost != null) Go(GuardState.Retour, _layout.guardPost.position, walkSpeed);
        }

        void GoToPost()
        {
            if (_layout.guardPost == null) { NextPatrolPoint(); return; }
            Go(GuardState.Poste, _layout.guardPost.position, walkSpeed);
        }

        void NextPatrolPoint()
        {
            if (_layout.guardPatrolPoints != null && _layout.guardPatrolPoints.Length >= 2) { ResumeRoute(); return; }
            var points = _layout.guardPatrolPoints;
            if (points == null || points.Length == 0) { GoToPost(); return; }
            _patrolIndex = (_patrolIndex + 1) % points.Length;
            Go(GuardState.Ronde, points[_patrolIndex].position, walkSpeed);
        }


        // ------------------------------------------------------------------
        // Ronde avec des intentions (schéma de patrouille de Claude Design) : il ralentit avant chaque action,
        // éclaire un coin de couloir AVANT de tourner, frappe à une porte sur deux, l'entrouvre, éclaire le lit,
        // la referme ; à chaque tour, une porte de plus tirée au hasard. Bout du couloir : il regarde autour de lui.
        // ------------------------------------------------------------------

        enum PatrolAction : byte { Passer, RegarderAutour, VerifierPorte, CoinDeCouloir }

        struct RouteStep
        {
            public Vector3 position, forward, light;
            public PatrolAction action;
            public int door;
            public bool optional;
        }

        /// <summary>Ce que fait le garde à l'arrêt (clients : bras qui frappe, lanterne baissée).</summary>
        public readonly NetworkVariable<byte> Gesture = new(0); // 0 rien, 1 frappe, 2 éclaire
        /// <summary>Point que la lanterne vise (zéro : balayage normal).</summary>
        public readonly NetworkVariable<Vector3> Aim = new(Vector3.zero);

        readonly List<RouteStep> _route = new();
        int _step, _phase, _extraDoor = -1, _ajarDoor = -1;
        float _routeTimer;
        bool _stepArrived;

        void BuildRoute()
        {
            _route.Clear();
            var points = _layout.guardPatrolPoints;
            if (points == null || points.Length < 2) return;
            var doors = _layout.doors;
            var lies = _layout.humanBedLies;
            var used = new HashSet<int>();
            int n = points.Length;
            for (int i = 0; i < n; i++)
            {
                Vector3 a = points[i].position, b = points[(i + 1) % n].position, prev = points[(i - 1 + n) % n].position;
                Vector3 dirIn = Flat(a - prev), dirOut = Flat(b - a);
                float turn = Vector3.Angle(dirIn, dirOut);
                _route.Add(new RouteStep
                {
                    position = a,
                    forward = dirOut,
                    action = turn > 135f ? PatrolAction.RegarderAutour : turn > 40f ? PatrolAction.CoinDeCouloir : PatrolAction.Passer,
                    door = -1,
                });
                if (doors == null) continue;
                float length = new Vector2(b.x - a.x, b.z - a.z).magnitude;
                var found = new List<(float t, int door)>();
                for (int d = 0; d < doors.Length; d++)
                {
                    if (doors[d] == null || used.Contains(d)) continue;
                    var rel = doors[d].Center - a;
                    rel.y = 0f;
                    float t = Vector3.Dot(rel, dirOut);
                    float lateral = (rel - dirOut * t).magnitude;
                    if (t < 1.2f || t > length - 1.2f || lateral > 3.2f) continue;
                    found.Add((t, d));
                }
                found.Sort((x, y) => x.t.CompareTo(y.t));
                foreach (var (t, d) in found)
                {
                    used.Add(d);
                    var center = doors[d].Center;
                    // Le lit derrière cette porte (l'oreiller) : c'est ce qu'il éclaire.
                    Vector3 light = center + (center - (a + dirOut * t)).normalized * 3f;
                    if (lies != null)
                    {
                        float best = 9f * 9f;
                        foreach (var lie in lies)
                        {
                            if (lie == null) continue;
                            var pillow = lie.position + lie.forward * 1.5f + Vector3.up * 0.1f;
                            float dd = (pillow - center).sqrMagnitude;
                            if (dd < best) { best = dd; light = pillow; }
                        }
                    }
                    _route.Add(new RouteStep
                    {
                        position = a + dirOut * t,
                        forward = Flat(center - (a + dirOut * t)),
                        light = light,
                        action = PatrolAction.VerifierPorte,
                        door = d,
                        optional = used.Count % 2 == 0, // une porte sur deux seulement
                    });
                }
            }
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v.normalized : Vector3.forward;
        }

        /// <summary>(Re)part en ronde depuis le point de la route le plus proche.</summary>
        void ResumeRoute()
        {
            if (_route.Count == 0) BuildRoute();
            if (_route.Count == 0) { GoToPost(); return; }
            int best = 0;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < _route.Count; i++)
            {
                float d = (_route[i].position - transform.position).sqrMagnitude;
                if (d < bestDistance) { bestDistance = d; best = i; }
            }
            GoStep(best);
        }

        void GoStep(int index)
        {
            _step = index;
            // Début d'un tour : une porte « en plus », tirée au hasard parmi celles qu'il saute d'habitude.
            if (index == 0)
            {
                var optional = new List<int>();
                foreach (var s in _route) if (s.action == PatrolAction.VerifierPorte && s.optional) optional.Add(s.door);
                _extraDoor = optional.Count > 0 ? optional[Random.Range(0, optional.Count)] : -1;
            }
            _phase = 0;
            _routeTimer = 0f;
            _stepArrived = false;
            Go(GuardState.Ronde, _route[index].position, walkSpeed);
        }

        void NextStep() => GoStep((_step + 1) % _route.Count);

        void TickRoute()
        {
            if (_route.Count == 0) return;
            var s = _route[_step];
            if (s.action == PatrolAction.VerifierPorte && s.optional && s.door != _extraDoor) { NextStep(); return; }
            if (!_stepArrived)
            {
                if (_agent.pathPending) return;
                float remaining = _agent.remainingDistance;
                // Il ralentit en approchant d'un point d'action (pas de freinage sec).
                if (s.action != PatrolAction.Passer)
                    _agent.speed = Mathf.Lerp(walkSpeed * 0.45f, walkSpeed, Mathf.Clamp01(remaining / 1.5f)) * _mover.Pace;
                if (remaining > 0.4f) return;
                _stepArrived = true;
                if (s.action == PatrolAction.Passer) { NextStep(); return; }
                _agent.isStopped = true;
            }
            _routeTimer += Time.deltaTime;
            var head = transform.position + Vector3.up * 1.2f;
            switch (s.action)
            {
                case PatrolAction.CoinDeCouloir:
                    // La lanterne entre d'abord dans le nouveau couloir, le corps suit.
                    Aim.Value = head + s.forward * 6f;
                    if (_routeTimer > 0.35f) _mover.Face = Quaternion.LookRotation(s.forward);
                    if (_routeTimer > 1.1f) { Aim.Value = Vector3.zero; NextStep(); }
                    break;
                case PatrolAction.RegarderAutour:
                {
                    float u = _routeTimer / 3.2f;
                    float angle = u < 0.4f ? Mathf.Lerp(0f, -70f, u / 0.4f) : u < 0.8f ? Mathf.Lerp(-70f, 70f, (u - 0.4f) / 0.4f) : Mathf.Lerp(70f, 0f, (u - 0.8f) / 0.2f);
                    var dir = Quaternion.Euler(0f, angle, 0f) * s.forward;
                    Aim.Value = head + dir * 5f;
                    _mover.Face = Quaternion.LookRotation(Vector3.Slerp(s.forward, dir, 0.4f));
                    if (u >= 1f) { Aim.Value = Vector3.zero; NextStep(); }
                    break;
                }
                case PatrolAction.VerifierPorte:
                    _mover.Face = Quaternion.LookRotation(s.forward);
                    var gm = GameManager.Instance;
                    switch (_phase)
                    {
                        case 0: // face à la porte, il frappe deux coups
                            Aim.Value = _layout.doors[s.door].Center + Vector3.up * 1.2f;
                            if (_routeTimer >= 0.5f) { Gesture.Value = 1; KnockRpc(_layout.doors[s.door].Center + Vector3.up * 1.3f); _phase = 1; _routeTimer = 0f; }
                            break;
                        case 1: // il attend une réponse... puis entrouvre
                            if (_routeTimer >= 1.2f)
                            {
                                Gesture.Value = 2;
                                if (gm != null && !gm.OpenDoors.Contains(s.door)) { gm.SetDoorAjar(s.door, true); _ajarDoor = s.door; }
                                _phase = 2;
                                _routeTimer = 0f;
                            }
                            break;
                        case 2: // il éclaire le lit
                            if (_routeTimer > 0.5f) Aim.Value = s.light;
                            if (_routeTimer >= 2.8f) { CloseAjarDoor(); Aim.Value = Vector3.zero; Gesture.Value = 0; _phase = 3; _routeTimer = 0f; }
                            break;
                        default: // il referme calmement et repart
                            if (_routeTimer >= 0.6f) NextStep();
                            break;
                    }
                    break;
            }
        }

        void CloseAjarDoor()
        {
            if (_ajarDoor < 0) return;
            GameManager.Instance?.SetDoorAjar(_ajarDoor, false);
            _ajarDoor = -1;
        }

        [Rpc(SendTo.Everyone)]
        void KnockRpc(Vector3 at)
        {
            ProceduralAudio.PlayVaried(ProceduralAudio.Knock(), at, 1f, 2f, 26f);
        }

        // ------------------------------------------------------------------
        // Rendu (tous les clients) : corps articulé, lanterne levée qui balaie, bras qui frappe, clés qui tintent.
        // ------------------------------------------------------------------

        float _walked;
        int _stepsHeard;
        bool _stepped;

        void UpdateBody(float speed, float moved)
        {
            var state = State.Value;
            if (lantern != null)
            {
                lantern.SetMode(state switch
                {
                    GuardState.Etourdi => GuardLantern.Mode.Eteinte,
                    GuardState.Poursuite => GuardLantern.Mode.Poursuite,
                    GuardState.Enquete => GuardLantern.Mode.Enquete,
                    _ => Gesture.Value != 0 || Aim.Value != Vector3.zero ? GuardLantern.Mode.Inspection : GuardLantern.Mode.Patrouille,
                });
                lantern.PointAt(Aim.Value != Vector3.zero ? Aim.Value : null);
            }
            if (rig == null) return;
            rig.Animate(speed > 0.15f ? RigPose.Marche : RigPose.Debout, speed, moved);
            // La lanterne tenue haut, bras droit levé (plus bas quand il court).
            rig.HoldForward(1f, state == GuardState.Poursuite ? 10f : -28f);
            // Étourdi : plié en deux, la main gauche sur le képi (la droite garde la lanterne).
            rig.Daze(state == GuardState.Etourdi ? 1f : 0f, false);
            // Il frappe à la porte : deux coups du poing gauche.
            if (Gesture.Value == 1 && rig.shoulderL != null && rig.elbowL != null)
            {
                _walked += Time.deltaTime;
                float knock = Mathf.Max(0f, Mathf.Sin(Mathf.Min(_walked, 0.68f) * Mathf.PI * 2f / 0.34f));
                rig.shoulderL.localRotation *= Quaternion.Euler(-70f - knock * 12f, 0f, 0f);
                rig.elbowL.localRotation *= Quaternion.Euler(-60f + knock * 25f, 0f, 0f);
            }
            else _walked = 0f;
            // On voit où il regarde : sa tête suit la lanterne.
            if (lantern != null && state != GuardState.Etourdi) rig.LookAt(lantern.AimPoint, 0.85f);
            // Le trousseau de clés tinte à chaque pas : on l'entend avant de le voir.
            _stepped = rig.StepCount != _stepsHeard;
            _stepsHeard = rig.StepCount;
            if (_stepped && steps != null && speed > 0.3f && speed < 20f)
                ProceduralAudio.PlayVaried(ProceduralAudio.KeyJingle(), transform.position + Vector3.up * 0.95f, speed > 2.5f ? 0.45f : 0.3f, 2f, 22f);
        }

        [Rpc(SendTo.Everyone)]
        void GrabRpc()
        {
            if (rig != null) rig.Strike(); // il se jette sur lui
            ProceduralAudio.PlayMonster("Garde_Matraque", transform.position + Vector3.up * 1.4f, 1f, 2f, 20f);
        }

        [Rpc(SendTo.Everyone)]
        void ShoutRpc()
        {
            // « Hé ! » ou le sifflet à roulette.
            if (ProceduralAudio.PlayMonster("Garde_Alerte", transform.position + Vector3.up * 1.6f, 1f, 4f, 36f)) return;
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.9f);
        }

        float _nextRun, _nextRadio = -1f, _nextLantern, _nextSearch;

        /// <summary>La lanterne qui grince, le talkie, la fouille, la course : on le suit à l'oreille.</summary>
        void UpdateSounds(GuardState state, float speed)
        {
            float now = Time.time;
            var chest = transform.position + Vector3.up * 1.3f;
            if (_nextRadio < 0f) _nextRadio = now + Random.Range(6f, 25f); // les deux gardes ne parlent pas ensemble
            if (state == GuardState.Etourdi) return;
            if (speed > 2.5f && speed < 20f && now > _nextRun) { _nextRun = now + 0.95f; ProceduralAudio.PlayMonster("Garde_Course", transform.position + Vector3.up * 0.3f, 0.9f, 2.5f, 30f); }
            if (lantern != null && speed > 0.3f && speed < 2.5f && now > _nextLantern) { _nextLantern = now + Random.Range(2.2f, 3.6f); ProceduralAudio.PlayMonster("Garde_Lanterne", chest, 0.45f, 1.5f, 16f); }
            if ((state is GuardState.Ronde or GuardState.Poste or GuardState.Retour) && now > _nextRadio) { _nextRadio = now + Random.Range(22f, 45f); ProceduralAudio.PlayMonster("Garde_Radio", chest, 0.6f, 1.5f, 18f); }
            if (state == GuardState.Enquete && speed < 0.3f && now > _nextSearch) { _nextSearch = now + Random.Range(2.6f, 4f); ProceduralAudio.PlayMonster("Garde_Fouille", chest, 0.8f, 1.5f, 18f); }
        }

        /// <summary>Lampe allumée quand il cherche ou poursuit, pas lourds (tous les clients).</summary>
        void UpdateFeedback()
        {
            var state = State.Value;
            if (torch != null) torch.enabled = state is GuardState.Enquete or GuardState.Poursuite;
            var delta = transform.position - _lastPosition;
            delta.y = 0f;
            float speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
            _lastPosition = transform.position;
            UpdateBody(speed, delta.magnitude);
            UpdateSounds(state, speed);
            // Le bruit tombe pile quand un pied se pose.
            if (steps == null || !_stepped || speed < 0.3f || speed > 20f) return;
            // En courant, le son contient déjà les foulées et le souffle (UpdateSounds).
            if (speed > 2.5f && ProceduralAudio.MonsterClip("Garde_Course") != null) return;
            if (ProceduralAudio.PlayMonster("Garde_Pas", transform.position, 0.75f, 2f, 24f)) return;
            var clips = ProceduralAudio.RunSteps();
            steps.pitch = Random.Range(0.8f, 0.95f);
            steps.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.5f);
        }
    }
}
