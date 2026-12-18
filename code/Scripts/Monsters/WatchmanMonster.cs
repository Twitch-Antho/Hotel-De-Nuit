using HotelDeNuit.Game;
using HotelDeNuit.Player;
using HotelDeNuit.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace HotelDeNuit.Monsters
{
    public enum WatchmanState : byte { Fige, Rode, Chasse, Etourdi }

    /// <summary>
    /// Le Gardien du parking (Level 6), en uniforme de 1957, sa lampe éteinte à la main.
    /// Il ne se déplace que dans le noir : dans une zone dont les néons sont éteints (ou sur les rampes,
    /// seulement éclairées par les veilleuses). À la lumière des néons, il s'arrête net, figé en plein pas.
    /// La lampe des joueurs ne l'arrête pas : elle sert seulement à le voir. Rallumer les néons le repousse.
    /// Figé à la lumière depuis un moment et sans personne pour le regarder, il « réapparaît » ailleurs, dans le noir.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(NaturalMover))]
    public class WatchmanMonster : NetworkBehaviour, IHittable
    {
        public float walkSpeed = 1.9f;
        public float chaseSpeed = 4.1f;
        [Tooltip("Il sent les joueurs qui sont dans le noir jusqu'à cette distance.")]
        public float senseRange = 26f;
        public float attackDistance = 1.5f;
        public int damage = 45;
        public float attackCooldown = 1.4f;
        [Tooltip("Figé à la lumière, sans être regardé pendant ce temps : il réapparaît ailleurs dans le noir.")]
        public float relocateDelay = 7f;

        public MonsterFigure figure;
        public AudioSource voice;
        public AudioSource steps;

        public readonly NetworkVariable<WatchmanState> State = new(WatchmanState.Fige);

        NavMeshAgent _agent;
        NaturalMover _mover;
        LevelLayout _layout;
        PlayerNetwork _target;
        WatchmanState _heardState = WatchmanState.Fige;
        float _freezeSoundAt, _lampSoundAt;
        float _think, _frozenUnseen, _lastAttack = -10f, _timer;

        void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _mover = GetComponent<NaturalMover>();
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            _layout = LevelLayout.Instance;
            _agent.enabled = true;
            _agent.Warp(transform.position);
        }

        public void OnHit(ItemType weapon, ulong attackerClientId)
        {
            if (!IsServer) return;
            State.Value = WatchmanState.Etourdi;
            _timer = weapon == ItemType.Epee ? 3f : 1.5f;
            _agent.isStopped = true;
        }

        bool InDark(Vector3 position) => NeonZone.IsDark(position + Vector3.up * 1f);

        void Update()
        {
            if (!IsSpawned) return;
            UpdateBody();
            if (!IsServer || !_agent.enabled || !_agent.isOnNavMesh || _layout == null) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.Phase.Value != GamePhase.Exploration) return;

            if (State.Value == WatchmanState.Etourdi)
            {
                _timer -= Time.deltaTime;
                if (_timer <= 0f) State.Value = WatchmanState.Fige;
                return;
            }

            // Un pas de plus le ferait entrer dans la lumière : il s'arrête net.
            var ahead = transform.position + _agent.velocity * 0.3f;
            if (!InDark(transform.position) || (State.Value != WatchmanState.Fige && !InDark(ahead)))
            {
                Freeze();
                _frozenUnseen = IsWatched() ? 0f : _frozenUnseen + Time.deltaTime;
                if (_frozenUnseen >= relocateDelay) Relocate();
                // Figé au bord de la lumière, il reste dangereux pour qui s'approche trop.
                TryAttack();
                if (!InDark(transform.position)) return;
            }
            _frozenUnseen = 0f;

            _think -= Time.deltaTime;
            if (_think <= 0f)
            {
                _think = 0.3f;
                _target = FindPrey();
                if (_target != null) Go(WatchmanState.Chasse, _target.transform.position, chaseSpeed);
                else if (State.Value != WatchmanState.Rode || (!_agent.pathPending && _agent.remainingDistance < 0.8f))
                {
                    var point = RandomDarkPoint(false);
                    if (point.HasValue) Go(WatchmanState.Rode, point.Value, walkSpeed);
                    else Freeze();
                }
            }
            TryAttack();
        }

        void Freeze()
        {
            if (State.Value != WatchmanState.Fige) State.Value = WatchmanState.Fige;
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
        }

        void Go(WatchmanState state, Vector3 destination, float speed)
        {
            State.Value = state;
            _agent.isStopped = false;
            _agent.speed = speed * _mover.Pace;
            _agent.SetDestination(destination);
        }

        /// <summary>Le joueur le plus proche qui est dans le noir (ou tout près de lui).</summary>
        PlayerNetwork FindPrey()
        {
            PlayerNetwork best = null;
            float bestD = senseRange * senseRange;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.IsHidden) continue;
                float d = (p.transform.position - transform.position).sqrMagnitude;
                if (d > bestD) continue;
                if (!InDark(p.transform.position) && d > 3f * 3f) continue;
                if (Mathf.Abs(p.transform.position.y - transform.position.y) > 2.5f && d > 6f * 6f) continue; // un autre niveau
                bestD = d;
                best = p;
            }
            return best;
        }

        void TryAttack()
        {
            if (Time.time - _lastAttack < attackCooldown) return;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.IsHidden) continue;
                var flat = p.transform.position - transform.position;
                if (Mathf.Abs(flat.y) > 1.5f) continue;
                flat.y = 0f;
                if (flat.magnitude > attackDistance) continue;
                _lastAttack = Time.time;
                if (flat.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(flat);
                p.TakeDamage(damage, "le Gardien", transform.position);
                StrikeRpc();
                return;
            }
        }

        /// <summary>Un joueur le voit (à moins de 25 m, sans mur entre eux).</summary>
        bool IsWatched()
        {
            var chest = transform.position + Vector3.up * 1.5f;
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.cameraRoot == null) continue;
                var eye = p.cameraRoot.position;
                var to = chest - eye;
                if (to.magnitude > 25f || Vector3.Angle(p.cameraRoot.forward, to) > 50f) continue;
                if (Physics.Raycast(eye, to.normalized, out var hit, to.magnitude, ~0, QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(p.transform)) continue;
                return true;
            }
            return false;
        }

        /// <summary>Un point des allées, dans le noir ; « hidden » : qu'aucun joueur ne voit.</summary>
        Vector3? RandomDarkPoint(bool hidden)
        {
            var points = _layout.parkingPatrolPoints;
            if (points == null || points.Length == 0) return null;
            int start = Random.Range(0, points.Length);
            for (int k = 0; k < points.Length; k++)
            {
                var p = points[(start + k) % points.Length];
                if (p == null || !InDark(p.position)) continue;
                if (hidden && SeenByAnyone(p.position + Vector3.up * 1.5f)) continue;
                return p.position;
            }
            return null;
        }

        static bool SeenByAnyone(Vector3 point)
        {
            foreach (var p in PlayerNetwork.All.Values)
            {
                if (p.IsDead || p.cameraRoot == null) continue;
                var to = point - p.cameraRoot.position;
                if (to.magnitude < 10f) return true;
                if (to.magnitude > 30f) continue;
                if (!Physics.Raycast(p.cameraRoot.position, to.normalized, to.magnitude, ~0, QueryTriggerInteraction.Ignore)) return true;
            }
            return false;
        }

        void Relocate()
        {
            _frozenUnseen = 0f;
            var point = RandomDarkPoint(true);
            if (!point.HasValue) return;
            _agent.Warp(point.Value);
            State.Value = WatchmanState.Rode;
            _think = 0f;
            ReappearRpc(point.Value);
        }

        [Rpc(SendTo.Everyone)]
        void ReappearRpc(Vector3 at) => ProceduralAudio.PlayMonster("Gardien_Reapparait", at + Vector3.up, 0.9f, 2f, 30f);

        [Rpc(SendTo.Everyone)]
        void StrikeRpc()
        {
            if (figure != null) figure.Strike();
            if (ProceduralAudio.PlayMonster("Gardien_Attrape", transform.position + Vector3.up * 1.4f, 1f, 2f, 28f)) return;
            if (voice != null) voice.PlayOneShot(ProceduralAudio.Stinger(), 0.8f);
        }

        /// <summary>Tous les clients : figé = plus aucun mouvement (même pas la respiration) ; sinon il marche, raide.</summary>
        void UpdateBody()
        {
            if (figure == null) return;
            var state = State.Value;
            // Lumière : arrêt net dans la pose exacte, sans transition. Noir : il repart d'un coup, saccadé
            // comme une vieille pellicule qui saute (12 images par seconde).
            figure.frozen = state == WatchmanState.Fige;
            figure.jerkyFps = 12f;
            figure.Drive(figure.Speed > 0.2f ? RigPose.Marche : RigPose.Debout, (int)state);
            if (state != _heardState)
            {
                // Arrêt net à la lumière (au bord d'une zone il hésite : pas plus d'une fois toutes les 4 s).
                if (state == WatchmanState.Fige && _heardState is WatchmanState.Rode or WatchmanState.Chasse && Time.time >= _freezeSoundAt)
                {
                    _freezeSoundAt = Time.time + 4f;
                    ProceduralAudio.PlayMonster("Gardien_Fige", transform.position + Vector3.up * 1.2f, 0.9f, 2f, 26f);
                }
                _heardState = state;
            }
            // Dans le noir, il essaie sans cesse d'allumer sa vieille lampe.
            if (state == WatchmanState.Rode && Time.time >= _lampSoundAt)
            {
                if (_lampSoundAt > 0f) ProceduralAudio.PlayMonster("Gardien_Lampe", transform.position + Vector3.up * 1.1f, 0.8f, 1.5f, 22f);
                _lampSoundAt = Time.time + Random.Range(5f, 11f);
            }
            if (steps == null || state == WatchmanState.Fige || !figure.StepNow(0.5f, 0.28f)) return;
            if (ProceduralAudio.PlayMonster("Gardien_Pas", transform.position, state == WatchmanState.Chasse ? 0.9f : 0.7f, 2f, 26f)) return;
            var clips = ProceduralAudio.RunSteps();
            steps.pitch = Random.Range(0.7f, 0.8f);
            steps.PlayOneShot(clips[Random.Range(0, clips.Length)], 0.55f);
        }
    }
}
