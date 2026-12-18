using System.Collections.Generic;
using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum PassengerState : byte { Assis, Eveille, Sortie, Ecoute, Traque, Retour, Etourdi }

    /// <summary>
    /// Un Passager (Level 6) : un des 11 clients disparus en 1957, assis dans sa voiture depuis, tête baissée.
    /// - Une lampe braquée sur lui : au bout de 2 s il relève la tête, au bout de 4 s il sort.
    /// - Ouvrir sa boîte à gants ou son coffre le fait sortir tout de suite.
    /// - Dehors, il est aveugle : il suit les bruits (pas, objets qui tombent, voix). Marcher accroupi suffit à l'éviter.
    /// - Il frappe fort ; au bout de 40 s sans rien entendre, il retourne s'asseoir dans sa voiture.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class PassengerMonster : NetworkBehaviour, INoiseListener, IHittable
    {
        public float walkSpeed = 1.1f;
        public float chaseSpeed = 3.3f;
        [Tooltip("Un bruit de force 1 s'entend à cette distance (0,25 : quatre fois moins loin).")]
        public float hearingRange = 30f;
        public float attackDistance = 1.4f;
        public int damage = 34;
        public float attackCooldown = 1.6f;
        [Tooltip("Sans rien entendre pendant ce temps, il retourne dans sa voiture.")]
        public float calmDelay = 40f;
        [Tooltip("Secondes de lampe pour qu'il relève la tête, puis pour qu'il sorte.")]
        public float wakeTime = 2f, exitTime = 4f;
        public float flashlightRange = 14f, flashlightAngle = 16f;

        public MonsterFigure figure;
        public AudioSource voice;

        public readonly NetworkVariable<int> CarIndex = new(-1);
        public readonly NetworkVariable<PassengerState> State = new(PassengerState.Assis);

        public static readonly List<PassengerMonster> All = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        NavMeshAgent _agent;
        NaturalMover _mover;
        ParkedCar _car;
        float _lit, _timer, _calm, _lastAttack = -10f, _lastHeard = -10f;
        Vector3 _goal;
        bool _hasGoal;
        float _listenSoundAt;

        public bool IsSeated => State.Value is PassengerState.Assis or PassengerState.Eveille or PassengerState.Sortie;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            All.Add(this);
            // 11 clients différents avec 2 modèles : homme ou femme selon la voiture, manteau ou robe teinté.
            if (figure != null)
            {
                var rnd = new System.Random(CarIndex.Value * 7919 + 13);
                float k = 0.78f + (float)rnd.NextDouble() * 0.4f;
                var tint = new Color(k * (0.9f + 0.2f * (float)rnd.NextDouble()), k * (0.9f + 0.2f * (float)rnd.NextDouble()), k * (0.9f + 0.2f * (float)rnd.NextDouble()));
                figure.SelectVariant(CarIndex.Value, tint);
            }
            if (!IsServer) return;
            NoiseSystem.Register(this);
            _agent.enabled = false; // assis dans la voiture
        }

        public override void OnNetworkDespawn()
        {
            All.Remove(this);
            NoiseSystem.Unregister(this);
        }

        ParkedCar Car => _car != null ? _car : _car = ParkedCar.Get(CarIndex.Value);

        /// <summary>Quelqu'un ouvre un rangement de cette voiture : son Passager sort tout de suite.</summary>
        public static void WakeInCar(int carIndex)
        {
            foreach (var p in All)
                if (p != null && p.IsServer && p.CarIndex.Value == carIndex && p.State.Value is PassengerState.Assis or PassengerState.Eveille)
                    p.GetOut(true);
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer || IsSeated) return;
            State.Value = PassengerState.Etourdi;
            _timer = weapon == ItemType.Epee ? 4f : 2f;
            if (_agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;
        }

        void GetOut(bool startled)
        {
            State.Value = PassengerState.Sortie;
            _timer = startled ? 0.6f : 1.2f;
            var car = Car;
            if (car != null && GameManager.Instance != null) GameManager.Instance.CarDoorRpc(car.index, 3f);
            // Il sait à peu près d'où vient le dérangement : le joueur le plus proche.
            var near = ClosestPlayer(transform.position, 25f);
            _hasGoal = near != null;
            if (near != null) _goal = near.transform.position;
            GroanRpc(true);
        }

        public void OnNoise(NoiseEvent noise)
        {
            if (!IsServer || IsSeated || State.Value == PassengerState.Etourdi) return;
            float range = hearingRange * noise.loudness;
            if ((noise.position - transform.position).sqrMagnitude > range * range) return;
            _goal = noise.position;
            _hasGoal = true;
            _calm = calmDelay;
            _lastHeard = Time.time;
            // Il tend l'oreille (pas à chaque bruit de pas : une fois toutes les 5 s au plus).
            if (Time.time >= _listenSoundAt) { _listenSoundAt = Time.time + 5f; ListenRpc(); }
            Go(PassengerState.Traque, _goal, noise.loudness >= 0.45f ? chaseSpeed : walkSpeed * 1.7f);
        }

        void Go(PassengerState state, Vector3 destination, float speed)
        {
            State.Value = state;
            if (!_agent.enabled || !_agent.isOnNavMesh) return;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _mover.Face = null;
            _agent.SetDestination(destination);
        }

        bool Arrived => _agent.enabled && _agent.isOnNavMesh && !_agent.pathPending && _agent.remainingDistance < 0.6f;

        void Update()
        {
            if (!IsSpawned) return;
            UpdateBody();
            if (!IsServer) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;

            switch (State.Value)
            {
                case PassengerState.Assis:
                case PassengerState.Eveille:
                    bool lit = IsLitByFlashlight();
                    _lit = Mathf.Max(0f, _lit + (lit ? Time.deltaTime : -Time.deltaTime * 0.5f));
                    if (_lit >= exitTime) { GetOut(false); break; }
                    var wanted = _lit >= wakeTime ? PassengerState.Eveille : PassengerState.Assis;
                    if (State.Value != wanted)
                    {
                        State.Value = wanted;
                        if (wanted == PassengerState.Eveille) GroanRpc(false);
                    }
                    break;
                case PassengerState.Sortie:
                    _timer -= Time.deltaTime;
                    if (_timer > 0f) break;
                    var car = Car;
                    var exit = car != null && car.exitPoint != null ? car.exitPoint.position : transform.position;
                    if (NavMesh.SamplePosition(exit, out var hit, 2.5f, NavMesh.AllAreas)) exit = hit.position;
                    transform.position = exit;
                    _agent.enabled = true;
                    _agent.Warp(exit);
                    _calm = calmDelay;
                    if (_hasGoal) Go(PassengerState.Traque, _goal, walkSpeed * 1.7f);
                    else Listen();
                    break;
                case PassengerState.Ecoute:
                    _mover.LookAround();
                    _calm -= Time.deltaTime;
                    if (_calm <= 0f) GoHome();
                    TryAttack();
                    break;
                case PassengerState.Traque:
                    _calm -= Time.deltaTime;
                    TryAttack();
                    if (Arrived) Listen();
                    break;
                case PassengerState.Retour:
                    if (!Arrived) break;
                    SitDown();
                    break;
                case PassengerState.Etourdi:
                    _timer -= Time.deltaTime;
                    if (_timer <= 0f) Listen();
                    break;
            }
        }

        void Listen()
        {
            State.Value = PassengerState.Ecoute;
            if (_agent.enabled && _agent.isOnNavMesh) _agent.isStopped = true;
            // Arrivé devant une cachette où quelqu'un retient son souffle : il n'entend plus rien, il ne s'éternise pas.
            foreach (var p in PlayerNetwork.All.Values)
                if (!p.IsDead && p.IsHidden && (p.transform.position - transform.position).sqrMagnitude < 6f * 6f)
                {
                    _calm = Mathf.Min(_calm, 5f);
                    break;
                }
        }

        void GoHome()
        {
            var car = Car;
            if (car == null || car.exitPoint == null) { _calm = calmDelay; return; }
            Go(PassengerState.Retour, car.exitPoint.position, walkSpeed);
        }

        void SitDown()
        {
            var car = Car;
            _agent.enabled = false;
            if (car != null && car.seat != null)
            {
                transform.SetPositionAndRotation(car.seat.position, car.seat.rotation);
                if (GameManager.Instance != null) GameManager.Instance.CarDoorRpc(car.index, 1.5f);
            }
            _lit = 0f;
            State.Value = PassengerState.Assis;
            SitRpc();
        }

        /// <summary>Il frappe un joueur tout près qu'il vient d'entendre (ou qui le bouscule).</summary>
        void TryAttack()
        {
            if (Time.time - _lastAttack < attackCooldown) return;
            var target = ClosestPlayer(transform.position, attackDistance);
            if (target == null) return;
            bool heard = Time.time - _lastHeard < 4f || (target.transform.position - transform.position).sqrMagnitude < 0.9f * 0.9f;
            if (!heard) return;
            _lastAttack = Time.time;
            _mover.Face = Quaternion.LookRotation(Flat(target.transform.position - transform.position));
            target.TakeDamage(damage, "un Passager", transform.position);
            StrikeRpc();
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
        }

        static PlayerNetwork ClosestPlayer(Vector3 from, float range)
        {
            PlayerNetwork best = null;
            float bestD = range * range;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.IsHidden) continue;
                float d = (p.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = p; }
            }
            return best;
        }

        /// <summary>Un joueur braque sa lampe sur lui à travers la vitre (la carrosserie ne compte pas comme un mur).</summary>
        bool IsLitByFlashlight()
        {
            var head = transform.position + Vector3.up * 0.9f;
            var car = Car;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || !p.FlashlightOn.Value || p.cameraRoot == null) continue;
                var eye = p.cameraRoot.position;
                var to = head - eye;
                float distance = to.magnitude;
                if (distance > flashlightRange || distance < 0.01f) continue;
                if (Vector3.Angle(p.cameraRoot.forward, to) > flashlightAngle) continue;
                var hits = Physics.RaycastAll(eye, to / distance, distance, ~0, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                foreach (var h in hits)
                {
                    var t = h.collider.transform;
                    if (t.IsChildOf(transform) || t.IsChildOf(p.transform) || (car != null && t.IsChildOf(car.transform))) continue;
                    blocked = true;
                    break;
                }
                if (!blocked) return true;
            }
            return false;
        }

        [Rpc(SendTo.Everyone)]
        void GroanRpc(bool loud)
        {
            // Sorti : le gond grince puis la portière claque (1,75 s). Réveillé : les vertèbres du cou craquent.
            if (ProceduralAudio.PlayMonster(loud ? "Passager_Portiere" : "Passager_Cou", transform.position + Vector3.up, loud ? 1f : 0.85f, 1.5f, loud ? 32f : 16f)) return;
            if (voice == null) return;
            voice.pitch = Random.Range(0.55f, 0.7f);
            voice.PlayOneShot(loud ? ProceduralAudio.Scream() : ProceduralAudio.Heartbeat(), loud ? 0.45f : 0.6f);
        }

        [Rpc(SendTo.Everyone)]
        void ListenRpc() => ProceduralAudio.PlayMonster("Passager_Ecoute", transform.position + Vector3.up * 1.6f, 0.8f, 1.5f, 18f);

        [Rpc(SendTo.Everyone)]
        void SitRpc() => ProceduralAudio.PlayMonster("Passager_Rassoit", transform.position + Vector3.up, 0.9f, 1.5f, 20f);

        [Rpc(SendTo.Everyone)]
        void StrikeRpc()
        {
            if (figure != null) figure.Strike();
            if (ProceduralAudio.PlayMonster("Passager_Frappe", transform.position + Vector3.up * 1.3f, 1f, 1.5f, 24f)) return;
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Clang(), 0.5f);
        }

        bool _bodyPlaced;

        /// <summary>Pose (tous les clients) : assis tête basse, tête relevée, debout qui marche à l'aveugle.</summary>
        void UpdateBody()
        {
            if (figure == null) return;
            var state = State.Value;
            bool seated = state is PassengerState.Assis or PassengerState.Eveille or PassengerState.Sortie;
            if (figure.body != null)
            {
                // Il se redresse (ou se rassoit) en une demi-seconde, en même temps que le fondu de la pose.
                var seat = seated ? new Vector3(0f, -0.5f, 0f) : Vector3.zero;
                figure.body.localPosition = _bodyPlaced ? Vector3.MoveTowards(figure.body.localPosition, seat, Time.deltaTime * 1.1f) : seat;
                // Dehors : la tête penchée, comme s'il écoutait.
                figure.body.localRotation = Quaternion.RotateTowards(figure.body.localRotation, seated ? Quaternion.identity : Quaternion.Euler(6f, 0f, 0f), Time.deltaTime * 15f);
                _bodyPlaced = true;
            }
            var pose = seated ? RigPose.Passager : figure.Speed > 0.15f ? RigPose.Marche : RigPose.Debout;
            // Tête sur la poitrine depuis 1957 ; à la lumière, elle se relève lentement (2 s). Dehors : penchée sur
            // le côté, comme s'il écoutait, et une main tendue devant lui pour tâter.
            float pitch = state == PassengerState.Assis ? 48f : seated ? 0f : 10f;
            float roll = seated ? 0f : 20f;
            figure.headPitch = Mathf.MoveTowards(figure.headPitch, pitch, 24f * Time.deltaTime);
            figure.headRoll = Mathf.MoveTowards(figure.headRoll, roll, 30f * Time.deltaTime);
            figure.Drive(pose, (int)state);
            if (state == PassengerState.Eveille)
            {
                var local = PlayerNetwork.Local;
                if (local != null) figure.Look(local.transform.position + Vector3.up * 1.6f, Mathf.InverseLerp(30f, 0f, figure.headPitch));
            }
            if (!seated && figure.animator == null && figure.rig != null) figure.rig.HoldForward(0.75f, 12f);
            // Ses semelles traînent sur le béton : on l'entend approcher.
            if (!seated && state != PassengerState.Etourdi && figure.StepNow(0.6f, 0.3f))
                ProceduralAudio.PlayMonster("Passager_Pas", transform.position, state == PassengerState.Traque ? 0.8f : 0.6f, 1.5f, 20f);
        }
    }
}
